param([string]$EditorDir = 'C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..\..").Path
$mono = Join-Path $EditorDir 'Data\MonoBleedingEdge'
$runtime = Join-Path $mono 'bin\mono.exe'
$compiler = Join-Path $mono 'lib\mono\msbuild\Current\bin\Roslyn\csc.exe'
$out = Join-Path $root 'Logs\Merge'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$sources = Get-ChildItem -LiteralPath "$root\Assets\_Toto\Scripts" -File -Recurse -Filter '*.cs' |
    Where-Object { Select-String -LiteralPath $_.FullName -Pattern 'namespace Toto\.Sim' -Quiet } |
    Select-Object -ExpandProperty FullName
& $runtime $compiler /nologo /target:exe /optimize+ "/out:$out\MergedSim.exe" "$PSScriptRoot\SimTests.cs" $sources
if ($LASTEXITCODE) { throw "Simulation compilation failed ($LASTEXITCODE)" }
$previousEncoding = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    & $runtime "$out\MergedSim.exe" $root | Set-Content -LiteralPath "$out\MergedSim.txt" -Encoding UTF8
    $code = $LASTEXITCODE
    Select-String -Pattern '\[FAIL\]|Summary:' -LiteralPath "$out\MergedSim.txt"
    if ($code) { throw "Simulation failed ($code)" }
} finally {
    [Console]::OutputEncoding = $previousEncoding
}
