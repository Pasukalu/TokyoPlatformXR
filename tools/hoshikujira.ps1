param(
    [string]$Stage = 'Compose,Stills,Proof,Sim',
    [string]$Tag = '',
    [string]$Dest = '',
    [string]$Slot = '',
    [switch]$KeepQA
)

# 星鯨楽堂 | The Whale Song Pavilion — deterministic editor pipeline.
# Each stage runs in its own Unity batch. One Unity at a time, no upload, no push.
#   pwsh -File tools/hoshikujira.ps1                       # Compose, Stills, Proof, Sim
#   pwsh -File tools/hoshikujira.ps1 -Stage Export -Dest builds/Hoshikujira/release01
#   pwsh -File tools/hoshikujira.ps1 -Stage TestDuo -Slot <sha256 of the exported world>
# The client stages (Test*) need a signed-in VRChat SDK and stop with exit code 6 otherwise.

$ErrorActionPreference = 'Stop'
$allowed = 'Compose','Stills','Proof','Sim','Inspect','Export','QAExport','TestDesktop','TestDuo','TestJoin','TestVR'
$stages = $Stage -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
foreach ($s in $stages) { if ($s -notin $allowed) { throw "Unknown stage '$s'. Use one or more of: $($allowed -join ', ')" } }
$repo = Split-Path -Parent $PSScriptRoot
$unity = 'D:/Program Files/Unity 2022.3.22f1c1/Editor/Unity.exe'
$project = Join-Path $repo 'research/ASTRA-02-worktree/vrc-world-test'
if (-not (Test-Path $project)) { $project = Join-Path $repo 'vrc-world-test' }
$assets = Join-Path $project 'Assets/Hoshikujira'
$logs = Join-Path $repo 'logs/Hoshikujira'
$backups = Join-Path $repo 'backups/Hoshikujira'
$needsDest = $stages | Where-Object { $_ -in @('Export','QAExport') }

if ($needsDest -and [string]::IsNullOrWhiteSpace($Dest)) { throw 'Export and QAExport need -Dest (a folder that does not exist yet)' }
if (($stages | Where-Object { $_ -like 'Test*' }) -and $Slot.Length -ne 64) { throw 'Client stages need -Slot with the SHA256 of the exported world' }
if (-not (Test-Path $unity)) { throw "Unity editor not found: $unity" }
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Unity is already running; this script never runs two editors' }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
foreach ($s in $stages) {
    $name = if ([string]::IsNullOrWhiteSpace($Tag)) { "$s-$stamp" } else { "$s-$Tag" }
    $logDir = Join-Path $logs $name
    if (Test-Path $logDir) { throw "Log folder already exists, pick another -Tag: $logDir" }
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null

    $env:HK_LOG = $logDir
    $env:HK_DEST = if ($s -in @('Export','QAExport')) { [System.IO.Path]::GetFullPath((Join-Path $repo $Dest)) } else { '' }
    $env:HK_SLOT = $Slot
    $env:HK_MODE = ''
    if ($env:HK_DEST -and (Test-Path $env:HK_DEST)) { throw "Output folder already exists: $($env:HK_DEST)" }

    $cli = @('-batchmode','-force-d3d11','-projectPath',$project,'-executeMethod',"Hoshi.Studio.$s",'-logFile',(Join-Path $logDir 'unity.log'))
    if ($s -notin @('Sim','Export','QAExport','TestDesktop','TestDuo','TestJoin','TestVR')) { $cli += '-quit' }
    Set-Content -Path (Join-Path $logDir 'command.txt') -Value "$unity $($cli -join ' ')" -Encoding UTF8

    Write-Output "== $s -> $logDir"
    $p = Start-Process -FilePath $unity -ArgumentList $cli -NoNewWindow -PassThru -Wait
    $code = $p.ExitCode
    Set-Content -Path (Join-Path $logDir 'exit.txt') -Value $code -Encoding UTF8

    $log = Join-Path $logDir 'unity.log'
    if (Test-Path $log) {
        Select-String -Path $log -Pattern '^HOSHI ' | Select-Object -Last 14 | ForEach-Object { $_.Line }
    }
    Write-Output "== $s exit=$code"

    if ($s -in @('Export','QAExport') -and $code -eq 0) {
        $world = Join-Path $env:HK_DEST 'Hoshikujira.vrcw'
        $sha = (Get-FileHash $world -Algorithm SHA256).Hash
        Set-Content -Path "$world.sha256" -Value "$sha  Hoshikujira.vrcw" -Encoding ASCII
        Write-Output "world=$world bytes=$((Get-Item $world).Length) sha256=$sha"
    }

    if ($s -in @('Sim','QAExport') -and -not $KeepQA) {
        $qa = Get-ChildItem $assets -Filter 'QA_*.unity*' -File -ErrorAction SilentlyContinue
        if ($qa) {
            $keep = Join-Path $backups "QA-$stamp"
            New-Item -ItemType Directory -Force -Path $keep | Out-Null
            foreach ($f in $qa) {
                $hash = (Get-FileHash $f.FullName -Algorithm SHA256).Hash
                Move-Item $f.FullName (Join-Path $keep $f.Name) -Force
                Write-Output "archived $($f.Name) sha256=$hash"
            }
        }
        $stored = Join-Path $project 'ClientSimStorage/PlayerData'
        Get-ChildItem $stored -Filter 'PlayerData_*_QA_*.json' -File -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
    }

    if ($code -eq 6) {
        Write-Output 'Client test deferred: the VRChat SDK is not signed in. Sign in, then repeat this stage.'
        continue
    }
    if ($code -ne 0) { throw "$s failed with exit code $code (see $logDir)" }
}
