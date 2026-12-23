param(
    [ValidateSet("debug", "release")]
    [string]$Configuration = "release"
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$distDir = Join-Path $rootDir "dist"
$outExe = Join-Path $distDir "HotEdges.exe"
$iconPath = Join-Path $rootDir "Resources\AppIcon.ico"
$manifestPath = Join-Path $rootDir "Resources\app.manifest"

if (!(Test-Path $iconPath)) {
    & (Join-Path $scriptDir "generate-icon.ps1")
}

New-Item -ItemType Directory -Force -Path $distDir | Out-Null

function Find-RoslynCsc {
    $candidates = @(
        "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\Roslyn\csc.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -find "MSBuild\**\Roslyn\csc.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) { return $found }
    }
    throw "Roslyn csc.exe not found. Please install Visual Studio 2022 Build Tools."
}

$csc = Find-RoslynCsc
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fxDir "WPF"

$sources = @(
    Get-ChildItem -Path (Join-Path $rootDir "src\HotEdgesCore") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
    Get-ChildItem -Path (Join-Path $rootDir "src\HotEdgesApp") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/langversion:latest",
    "/utf8output",
    "/out:$outExe",
    "/win32icon:$iconPath",
    "/win32manifest:$manifestPath",
    "/r:$fxDir\System.dll",
    "/r:$fxDir\System.Core.dll",
    "/r:$fxDir\System.Drawing.dll",
    "/r:$fxDir\System.Runtime.Serialization.dll",
    "/r:$fxDir\System.Windows.Forms.dll",
    "/r:$fxDir\System.Xaml.dll",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\WindowsBase.dll"
)

if ($Configuration -eq "release") {
    $argsList += "/optimize+"
} else {
    $argsList += "/debug+"
}

$argsList += $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Output "Built $outExe ($Configuration)"
