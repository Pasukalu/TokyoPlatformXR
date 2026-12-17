param(
    [string]$Head = '',
    [string]$StageLogs = 'Compose-v1a,Stills-v1a,Proof-v1a,Sim-v1a,Export-release01,TestDesktop-release01,TestDuo-release01,TestVR-release01',
    [string]$Task = 'HOSHIKUJIRA-V1'
)

# Review bundle for 星鯨楽堂. Deterministic: fixed include list, manifest with lengths and
# SHA-256 for every entry except the manifest itself, external checksum and a verify file.
# World packages, large binary sources, caches, raw logs, backups and player data stay out.
#   pwsh -File tools/hoshikujira-bundle.ps1 -Head <mirror commit>

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$world = 'research/ASTRA-02-worktree/vrc-world-test/Assets/Hoshikujira'
$stills = @('Arrival','Floor','Sea','Night','Intro','IntroGuide','Mixer','MixerAuto','Conductor','Plan')
$frames = @('PhotoOff','Japanese','English','Ready','FifthNote','Between','Tutti','Close','Zenith','Dawn')
$docs = @('STATUS.md','docs/ASSET-LICENSES.md',"handover/$Task.md","reports/$Task-report.md")
$staging = Join-Path 'E:\XR-Dev' ("hoshikujira-bundle-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$zip = Join-Path $repo "reports/$Task-review-bundle.zip"

if (Test-Path $zip) { throw "Bundle already exists: $zip" }
if (-not (Test-Path 'E:\XR-Dev')) { New-Item -ItemType Directory -Force -Path 'E:\XR-Dev' | Out-Null }
New-Item -ItemType Directory -Force -Path $staging | Out-Null
trap { Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue; break }
$logs = $StageLogs -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }

function Add-File([string]$relative) {
    $source = Join-Path $repo $relative
    if (-not (Test-Path $source -PathType Leaf)) { throw "Missing source file: $relative" }
    $target = Join-Path $staging ($relative -replace '\\','/')
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
    Copy-Item $source $target -Force
}

# Source increment: scripts, shaders, the scene, Udon program assets, small materials and
# every .meta (import settings are the evidence for the audio change).
Get-ChildItem (Join-Path $repo $world) -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($repo.Length + 1)
    $ext = $_.Extension.ToLowerInvariant()
    $keep = $ext -in @('.cs','.shader','.cginc','.unity','.meta') -or
            ($ext -eq '.asset' -and $_.Length -le 2MB)
    if ($keep) { Add-File $rel }
}
Add-File 'tools/hoshikujira.ps1'
Add-File 'tools/hoshikujira-bundle.ps1'
foreach ($d in $docs) { Add-File $d }

# Evidence: commands, exit codes, structured results, HOSHI log lines and selected frames.
foreach ($name in $logs) {
    $dir = Join-Path $repo "logs/Hoshikujira/$name"
    if (-not (Test-Path $dir)) { throw "Missing log folder: $name" }
    foreach ($f in @('command.txt','exit.txt','proof.json','sim.json','slot.txt','dependencies.txt','local-path.txt')) {
        if (Test-Path (Join-Path $dir $f)) { Add-File "logs/Hoshikujira/$name/$f" }
    }
    $log = Join-Path $dir 'unity.log'
    if (Test-Path $log) {
        $lines = Select-String -Path $log -Pattern '^(HOSHI |ClientSim )' | ForEach-Object { $_.Line }
        $out = Join-Path $staging "evidence/$name-hoshi.txt"
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $out) | Out-Null
        Set-Content -Path $out -Value $lines -Encoding UTF8
    }
    foreach ($s in $stills) { if (Test-Path (Join-Path $dir "$s.jpg")) { Add-File "logs/Hoshikujira/$name/$s.jpg" } }
    foreach ($f in $frames) { if (Test-Path (Join-Path $dir "$f.jpg")) { Add-File "logs/Hoshikujira/$name/$f.jpg" } }
}
$receipt = Join-Path $repo 'builds/Hoshikujira/release01/receipt.json'
if (Test-Path $receipt) {
    $out = Join-Path $staging 'evidence/release01-receipt.json'
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $out) | Out-Null
    Copy-Item $receipt $out -Force
}

# File list and manifest. The manifest records everything except itself.
$files = Get-ChildItem $staging -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($staging.Length + 1) -replace '\\','/'
    [pscustomobject]@{ path = $rel; bytes = $_.Length; sha256 = (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
} | Sort-Object path
$list = @("# $Task · 审查包文件清单", '',
    "从 reports/$Task-report.md 进入主报告。包含源码增量、文档、命令与退出码、结构化验证结果、",
    'HOSHI 日志摘录和筛选后的截图。不含世界包、大型二进制素材、原始日志、缓存、备份和玩家数据。', '',
    "MANIFEST.json 对除自身以外的 $($files.Count) 项记录文件长度及 SHA-256，verify.json 覆盖整个压缩包。", '')
$list += $files | ForEach-Object { "- $($_.path)" }
Set-Content -Path (Join-Path $staging "reports/$Task-FILE-LIST.md") -Value $list -Encoding UTF8

$files = Get-ChildItem $staging -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($staging.Length + 1) -replace '\\','/'
    [pscustomobject]@{ path = $rel; bytes = $_.Length; sha256 = (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
} | Sort-Object path
$manifest = [ordered]@{
    task = $Task; developer = 'Pasukalu'; branch = 'unity-xr-v5.5'; head = $Head
    verification = 'Editor batch only. VRChat client, PCVR, multiplayer and late join unverified.'
    files = $files
} | ConvertTo-Json -Depth 5
Set-Content -Path (Join-Path $staging "reports/$Task-MANIFEST.json") -Value $manifest -Encoding UTF8

# Bundle, then verify entry names, lengths and hashes against the manifest.
[System.IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $expected = Get-Content (Join-Path $staging "reports/$Task-MANIFEST.json") -Raw | ConvertFrom-Json
    $bad = @()
    foreach ($entry in $archive.Entries) {
        $name = $entry.FullName -replace '\\','/'
        if ($name -eq "reports/$Task-MANIFEST.json") { continue }
        $item = $expected.files | Where-Object { $_.path -eq $name }
        if (-not $item) { $bad += "unexpected $name"; continue }
        $stream = $entry.Open()
        $sha = [System.Security.Cryptography.SHA256]::Create()
        $hash = [System.BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')
        $stream.Dispose()
        if ($hash -ne $item.sha256 -or $entry.Length -ne $item.bytes) { $bad += "mismatch $name" }
    }
    $names = $archive.Entries | ForEach-Object { $_.FullName }
    $missing = $expected.files | Where-Object { $_.path -notin $names }
    foreach ($m in $missing) { $bad += "missing $($m.path)" }
    $forbidden = $archive.Entries | Where-Object {
        $_.FullName -match '(?i)(\.vrcw$|/Library/|/Sound/.*\.wav$|/Art/.*\.png$|unity\.log$|ClientSimStorage|/backups/)' -or
        ($_.Length -gt 2MB -and $_.FullName -match '(?i)\.asset$')
    } | ForEach-Object { $_.FullName }
    foreach ($f in $forbidden) { $bad += "excluded file present $f" }
    $zipSha = (Get-FileHash $zip -Algorithm SHA256).Hash
    $zipBytes = (Get-Item $zip).Length
    $ok = $bad.Count -eq 0
    $verify = [ordered]@{
        verified = $ok; sha256 = $zipSha; files = $names.Count; bytes = $zipBytes; source = $Head
        checked = 'entry names, lengths, SHA256 including manifest, exclusions'
        problems = $bad
    } | ConvertTo-Json -Depth 4
    Set-Content -Path "$zip.verify.json" -Value $verify -Encoding UTF8
    Set-Content -Path "$zip.sha256" -Value "$zipSha  $Task-review-bundle.zip" -Encoding ASCII
    Copy-Item (Join-Path $staging "reports/$Task-FILE-LIST.md") (Join-Path $repo "reports/$Task-FILE-LIST.md") -Force
    Copy-Item (Join-Path $staging "reports/$Task-MANIFEST.json") (Join-Path $repo "reports/$Task-MANIFEST.json") -Force
    Write-Output "bundle=$zip bytes=$zipBytes files=$($names.Count) sha256=$zipSha verified=$ok"
    foreach ($b in $bad) { Write-Output "PROBLEM $b" }
    if (-not $ok) { throw 'Bundle verification failed' }
}
finally {
    $archive.Dispose()
    Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
}
