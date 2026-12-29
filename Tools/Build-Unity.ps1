<#
.SYNOPSIS
  Automated Unity 6 LTS setup, EditMode/PlayMode test runner, and Windows x64 Release builder for Toto 快跑 (TOTO RUN).
.EXAMPLE
  .\Tools\Build-Unity.ps1
  .\Tools\Build-Unity.ps1 -UnityPath "C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe"
#>
param(
    [string]$UnityPath = "",
    [switch]$RegenerateAssets,
    [switch]$SkipTests,
    [switch]$SkipZip
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$LogDir = Join-Path $ProjectRoot "Logs"
New-Item -ItemType Directory -Force $LogDir | Out-Null

function Find-UnityEditor {
    if ($UnityPath -and (Test-Path $UnityPath)) { return $UnityPath }
    $roots = @(
        "C:\Program Files\Unity\Hub\Editor",
        "C:\Program Files",
        "D:\Unity\Hub\Editor",
        "E:\Unity\Hub\Editor",
        "D:\Unity",
        "E:\Unity"
    )
    $found = @()
    foreach ($r in $roots) {
        if (-not (Test-Path $r)) { continue }
        if ($r -eq "C:\Program Files") {
            $uDirs = Get-ChildItem -Path $r -Directory -Filter "Unity*" -ErrorAction SilentlyContinue
            foreach ($ud in $uDirs) {
                $found += Get-ChildItem -Path $ud.FullName -Filter "Unity.exe" -Recurse -Depth 3 -ErrorAction SilentlyContinue
            }
        } else {
            $found += Get-ChildItem -Path $r -Filter "Unity.exe" -Recurse -Depth 3 -ErrorAction SilentlyContinue
        }
    }
    $found = $found | Sort-Object FullName -Unique -Descending
    foreach ($e in $found) {
        if ($e.FullName -match "6000\.0") { return $e.FullName }
    }
    foreach ($e in $found) {
        if ($e.FullName -match "6000\.") { return $e.FullName }
    }
    if ($found) { return $found[0].FullName }
    return $null
}

$unity = Find-UnityEditor
if (-not $unity) {
    Write-Error "Unity 6 LTS Editor (Unity.exe) not found. Please install Unity Hub + Unity 6 LTS (with Windows Build Support) or pass -UnityPath."
    exit 1
}
Write-Host "Using Unity Editor: $unity" -ForegroundColor Cyan

function Invoke-Unity {
    param([string[]]$ArgList, [string]$StepName)
    $quoted = foreach ($arg in $ArgList) { '"' + $arg + '"' }
    $p = Start-Process -FilePath $unity -ArgumentList $quoted -WindowStyle Hidden -PassThru
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { throw "$StepName failed with exit code $($p.ExitCode)!" }
}

if ($RegenerateAssets) {
# Step 1: Setup all scenes, AnimatorController, Prefabs, and URP Pipeline Asset
Write-Host "[1/4] Setting up assets, scenes & PlayerSettings..." -ForegroundColor Yellow
Invoke-Unity @("-batchmode","-quit","-projectPath",$ProjectRoot,"-executeMethod","Toto.Editor.TotoBuildPipeline.SetupAll","-logFile",(Join-Path $LogDir "unity_setup.log")) "SetupAll"

# Step 2: Capture Unity 3D top-down blockout screenshot (requires graphics context)
Write-Host "[2/4] Validating references and rendering the art gallery..." -ForegroundColor Yellow
Invoke-Unity @("-batchmode","-quit","-projectPath",$ProjectRoot,"-executeMethod","Toto.Editor.ArtBake.Gallery","-logFile",(Join-Path $LogDir "unity_capture.log")) "CaptureBlockoutTopDown"

}

# Step 3: Run Unity Test Framework EditMode & PlayMode tests
if (-not $SkipTests) {
    Write-Host "[3/4] Running Unity EditMode & PlayMode tests..." -ForegroundColor Yellow
    Invoke-Unity @("-batchmode","-projectPath",$ProjectRoot,"-runTests","-testPlatform","EditMode","-testResults",(Join-Path $LogDir "TestResults_EditMode.xml"),"-logFile",(Join-Path $LogDir "unity_test_edit.log")) "EditModeTests"
    Invoke-Unity @("-batchmode","-projectPath",$ProjectRoot,"-runTests","-testPlatform","PlayMode","-testResults",(Join-Path $LogDir "TestResults_PlayMode.xml"),"-logFile",(Join-Path $LogDir "unity_test_play.log")) "PlayModeTests"
}

# Step 4: Build Windows x64 Release
Write-Host "[4/4] Building Windows x64 Release -> Builds\Win64\TotoRun.exe ..." -ForegroundColor Yellow
Invoke-Unity @("-batchmode","-quit","-projectPath",$ProjectRoot,"-executeMethod","Toto.Editor.TotoBuildPipeline.BuildWindowsRelease","-logFile",(Join-Path $LogDir "unity_build_win64.log")) "BuildWindowsRelease"

$exe = Join-Path $ProjectRoot "Builds\Win64\TotoRun.exe"
if (-not (Test-Path $exe)) { throw "Expected executable missing: $exe" }
Write-Host "BUILD SUCCEEDED: $exe" -ForegroundColor Green

if (-not $SkipZip) {
    & python (Join-Path $PSScriptRoot "Art/archive.py") --game
    if ($LASTEXITCODE) { throw "Windows ZIP verification failed" }
}
