# Runs the actual pipeline script on an isolated fixture; replaces only the Unity
# process launch. No SDK login, real save, scene or player is involved.
param([string]$Pipeline = (Join-Path $PSScriptRoot '../hoshikujira.ps1'))
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('hoshi-qa-test-' + [guid]::NewGuid().ToString('N'))
$slotName = 'QA_0123456789abcdef0123456789abcdef'
$oldSlot = 'QA_fedcba9876543210fedcba9876543210'
function Assert([bool]$value, [string]$message) { if (-not $value) { throw $message } }
function Get-Process { param($Name,$ErrorAction) }
function Start-Process {
    param($FilePath,$ArgumentList,[switch]$NoNewWindow,[switch]$PassThru,[switch]$Wait)
    if ($env:HK_DEST) {
        New-Item -ItemType Directory -Force -Path $env:HK_DEST | Out-Null
        Set-Content -LiteralPath (Join-Path $env:HK_DEST 'Hoshikujira.vrcw') -Value 'fixture'
    }
    switch ($kind) {
        'Missing'  { }
        'Empty'    { [IO.File]::WriteAllText((Join-Path $env:HK_LOG 'slot.txt'),'') }
        'Invalid'  { Set-Content -LiteralPath (Join-Path $env:HK_LOG 'slot.txt') -Value "../$oldSlot.unity" }
        default    { Set-Content -LiteralPath (Join-Path $env:HK_LOG 'slot.txt') -Value "Assets/Hoshikujira/$slotName.unity" }
    }
    [pscustomobject]@{ExitCode=0}
}
try {
    foreach ($kind in 'Sim','QAExport','KeepQA','Missing','Empty','Invalid') {
        $repo = Join-Path $root $kind
        $scripts = Join-Path $repo 'tools'
        $assets = Join-Path $repo 'vrc-world-test/Assets/Hoshikujira'
        $data = Join-Path $repo 'vrc-world-test/ClientSimStorage/PlayerData'
        New-Item -ItemType Directory -Force -Path $scripts,$assets,$data | Out-Null
        Copy-Item -LiteralPath $Pipeline -Destination (Join-Path $scripts 'hoshikujira.ps1')
        $unity = Join-Path $repo 'Dummy Unity.exe'
        Set-Content -LiteralPath $unity -Value 'not executable'
        $owned = @((Join-Path $assets "$slotName.unity"),(Join-Path $assets "$slotName.unity.meta"),
                   (Join-Path $data "PlayerData_1_${slotName}.json"),(Join-Path $data "PlayerData_2_${slotName}.json"))
        $other = @((Join-Path $assets "$oldSlot.unity"),(Join-Path $assets "$oldSlot.unity.meta"),
                   (Join-Path $assets "$slotName.unity.bak"),(Join-Path $data "PlayerData_1_${oldSlot}.json"),
                   (Join-Path $data "PlayerData_1_${slotName}_other.json"),(Join-Path $data 'PlayerData_1_Hoshikujira.json'))
        foreach ($path in $owned+$other) { Set-Content -LiteralPath $path -Value ([IO.Path]::GetFileName($path)) }
        $params = @{Stage='Sim';UnityPath=$unity}
        if ($kind -eq 'QAExport') { $params.Stage='QAExport';$params.Dest='build' }
        if ($kind -eq 'KeepQA') { $params.KeepQA=$true }
        & (Join-Path $scripts 'hoshikujira.ps1') @params | Out-Null
        foreach ($path in $other) { Assert ((Get-Content -LiteralPath $path) -ceq [IO.Path]::GetFileName($path)) "Touched foreign file: $path" }
        $moves = $kind -in 'Sim','QAExport'
        foreach ($path in $owned) {
            if ($moves) {
                Assert (-not (Test-Path -LiteralPath $path)) "Slot file not archived: $path"
                $matches = @(Get-ChildItem (Join-Path $repo 'backups') -Recurse -File | Where-Object Name -ceq ([IO.Path]::GetFileName($path)))
                Assert ($matches.Count -eq 1) "Missing backup: $path"
                Assert ((Get-Content -LiteralPath $matches[0].FullName) -ceq [IO.Path]::GetFileName($path)) "Backup changed: $path"
            } else { Assert (Test-Path -LiteralPath $path) "Unexpected move: $path" }
        }
        Write-Output "PASS $kind"
    }
} finally {
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
