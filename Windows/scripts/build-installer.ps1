param(
    [string]$Version = "1.1.1"
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$distDir = Join-Path $rootDir "dist"

# 1. Build HotEdges.exe (release)
& (Join-Path $scriptDir "build.ps1") -Configuration release

$appExe = Join-Path $distDir "HotEdges.exe"
$iconPath = Join-Path $rootDir "Resources\AppIcon.ico"
$manifestPath = Join-Path $rootDir "Resources\app.manifest"
$setupExe = Join-Path $distDir "HotEdges-v$Version-Windows-x64-Setup.exe"
$portableZip = Join-Path $distDir "HotEdges-v$Version-Windows-x64-Portable.zip"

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
    throw "Roslyn csc.exe not found."
}

$csc = Find-RoslynCsc
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fxDir "WPF"
$installerSources = @(
    Get-ChildItem -Path (Join-Path $rootDir "src\HotEdgesInstaller") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
)

# 2. Build self-contained Setup.exe with embedded HotEdges.exe
& $csc /nologo /target:winexe /platform:x64 /langversion:latest /utf8output /optimize+ `
    "/out:$setupExe" `
    "/win32icon:$iconPath" `
    "/win32manifest:$manifestPath" `
    "/resource:$appExe,HotEdges.exe" `
    "/r:$fxDir\System.dll" `
    "/r:$fxDir\System.Core.dll" `
    "/r:$fxDir\System.Drawing.dll" `
    "/r:$fxDir\System.Windows.Forms.dll" `
    "/r:$fxDir\System.Xaml.dll" `
    "/r:$wpfDir\PresentationCore.dll" `
    "/r:$wpfDir\PresentationFramework.dll" `
    "/r:$wpfDir\WindowsBase.dll" `
    @installerSources

if ($LASTEXITCODE -ne 0) {
    throw "Installer build failed with exit code $LASTEXITCODE"
}

# 3. Create Portable ZIP
$stageDir = Join-Path $distDir "portable_stage"
if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
Copy-Item $appExe (Join-Path $stageDir "HotEdges.exe")
Copy-Item (Join-Path $rootDir "README.md") (Join-Path $stageDir "README.md")

if (Test-Path $portableZip) { Remove-Item $portableZip -Force }
Compress-Archive -Path (Join-Path $stageDir "*") -DestinationPath $portableZip -CompressionLevel Optimal
Remove-Item $stageDir -Recurse -Force

Write-Output "Built installer: $setupExe"
Write-Output "Built portable : $portableZip"
