# Build Signal Chain Lab VR for Windows x64.
# Usage (from repo root, PowerShell):
#   .\scripts\build-windows.ps1
# Optional:
#   $env:UNITY_EDITOR = "C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$project = Join-Path $repoRoot "SignalChainLabVR"
$unity = $env:UNITY_EDITOR
if (-not $unity) {
    $unity = "C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"
}
if (-not (Test-Path $unity)) {
    throw "Unity editor not found at $unity. Set UNITY_EDITOR to your Unity 6 editor path."
}

$outDir = Join-Path $project "Builds\Windows"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$exe = Join-Path $outDir "SignalChainLabVR.exe"
$log = Join-Path $project "Builds\windows-build.log"

& $unity -batchmode -nographics -quit `
    -projectPath $project `
    -executeMethod SignalChainLabVR.Editor.WindowsPlayerBuild.BuildWindows `
    -buildOutput $exe `
    -logFile $log

if ($LASTEXITCODE -ne 0) {
    throw "Unity build failed with exit code $LASTEXITCODE. See $log"
}

Write-Host "Built $exe"
