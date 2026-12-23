$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$outDir = Join-Path $rootDir "dist\test"
$outExe = Join-Path $outDir "HotEdgesCoreTests.exe"

New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$csc = @(
    "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\Roslyn\csc.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (!$csc) {
    throw "Roslyn csc.exe not found."
}

$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$sources = @(
    Get-ChildItem -Path (Join-Path $rootDir "src\HotEdgesCore") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
    Get-ChildItem -Path (Join-Path $rootDir "tests\HotEdgesCoreTests") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
)

& $csc /nologo /target:exe /platform:x64 /langversion:latest /utf8output /debug+ `
    "/out:$outExe" `
    "/r:$fxDir\System.dll" `
    "/r:$fxDir\System.Core.dll" `
    "/r:$fxDir\System.Runtime.Serialization.dll" `
    @sources

if ($LASTEXITCODE -ne 0) {
    throw "Test build failed with exit code $LASTEXITCODE"
}

& $outExe
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE"
}
