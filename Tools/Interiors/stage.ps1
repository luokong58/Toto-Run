param([ValidateSet('Pilot','Bake','Build','EditMode','PlayMode','Review','Trial','RefreshBuild','TestAll')][string]$task='Build')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot\..\..").Path
$work="$root\Logs\MergedStage"
$logs="$root\Logs\Interiors"
$unity="C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force -Path $work,$logs | Out-Null
function Copy-DeltaTree([string]$source,[string]$destination){
    robocopy $source $destination /E /XO /NFL /NDL /NJH /NJS /NP /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8){throw "Copy failed $source"}
}
function Start-Review([string]$label) {
    $flags="-insideReview -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-d3d11 -logFile ""$logs\$label-player.log"""
    if($label -eq 'Pilot'){$flags+=' -pilot'}
    $build="$work\Builds\Win64"
    $bin=Start-Process -FilePath "$build\TotoRun.exe" -WorkingDirectory $build -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
    Write-Output "$label player exit $($bin.ExitCode)"
    if($bin.ExitCode -ne 0){throw "Windows QA failed $($bin.ExitCode)"}
    exit 0
}
if($task -eq 'Review'){Start-Review 'Full'}
if($task -eq 'Trial'){Start-Review 'Pilot'}
foreach($path in 'Assets','Packages','ProjectSettings'){Copy-DeltaTree "$root\$path" "$work\$path"}
$tasks=@($task)
if($task -eq 'TestAll'){$tasks=@('EditMode','PlayMode','RefreshBuild')}
foreach($label in $tasks){
    $log="$logs\stage-$label.log"
    $argsUnity="-batchmode -projectPath ""$work"" -logFile ""$log"""
    if($label -in 'EditMode','PlayMode'){
        $argsUnity+=" -runTests -testPlatform $label -testResults ""$logs\$label.xml"""
    }else{
        $method=if($label -eq 'Pilot'){'RefreshBuild'}else{$label}
        $argsUnity+=" -quit -executeMethod Toto.Editor.InteriorsBake.$method"
    }
    $proc=Start-Process -FilePath $unity -WorkingDirectory $work -ArgumentList $argsUnity -WindowStyle Hidden -PassThru -Wait
    Write-Output "$label exit $($proc.ExitCode)"
    if($proc.ExitCode -ne 0){Get-Content $log -Tail 8;exit $proc.ExitCode}
    if($label -in 'Bake','RefreshBuild','Pilot'){
        foreach($path in 'Resources\Interiors','Art\Interiors'){Copy-DeltaTree "$work\Assets\_Toto\$path" "$root\Assets\_Toto\$path"}
    }
}
if($task -eq 'Pilot'){Start-Review 'Pilot'}
if($task -in 'TestAll','RefreshBuild','Build'){Start-Review 'Full'}
