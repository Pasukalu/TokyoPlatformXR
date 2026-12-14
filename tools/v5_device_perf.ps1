param(
    [Parameter(Mandatory=$true)][string]$LogDir,
    [string]$OutCsv = ""
)
# Summarise PICO real-device V5PERF + system PxrMetric (CPU/GPU/temperature) + battery from captured logcat files.
$ErrorActionPreference = 'SilentlyContinue'
$rows = @()
foreach ($f in Get-ChildItem -Path $LogDir -Filter '*.log' | Sort-Object Name) {
    $lines = Get-Content $f.FullName -Encoding utf8
    $perf = $lines | Select-String -Pattern 'V5PERF ' | ForEach-Object { $_.Line }
    $pxr = $lines | Select-String -Pattern 'PxrMetric:.*Pkg=com\.pasukalu\.tokyoplatform\.xr' | Select-Object -Last 3 | ForEach-Object { $_.Line }
    $lastPxr = $pxr | Select-Object -Last 1
    $cpu = ''; $gpu = ''; $gpuPct = ''; $temp = ''; $sysFps = ''
    if ($lastPxr) {
        if ($lastPxr -match 'FPS=(\d+)/(\d+)') { $sysFps = "$($Matches[1])/$($Matches[2])" }
        if ($lastPxr -match 'FrmCpu=([\d.]+)ms') { $cpu = $Matches[1] }
        if ($lastPxr -match 'FrmGpu=([\d.]+)ms') { $gpu = $Matches[1] }
        if ($lastPxr -match 'GPU=(\d+)%') { $gpuPct = $Matches[1] }
        if ($lastPxr -match 'GPUTemp=([\d.]+)C') { $temp = $Matches[1] }
    }
    foreach ($p in $perf) {
        $h = [ordered]@{}
        if ($p -match 'V5PERF n=(\d+) mode=(\d+)\(([^)]*)\)(.*)') {
            $h['log'] = $f.BaseName; $h['n'] = $Matches[1]; $h['mode'] = $Matches[2]; $h['quality'] = $Matches[3]
            foreach ($m in [regex]::Matches($Matches[4], '(\w+)=([^\s]+)')) { $h[$m.Groups[1].Value] = $m.Groups[2].Value }
        }
        $h['pxr_cpuMs'] = $cpu; $h['pxr_gpuMs'] = $gpu; $h['pxr_gpuPct'] = $gpuPct; $h['pxr_tempC'] = $temp; $h['pxr_fps'] = $sysFps
        $rows += [pscustomobject]$h
    }
}
if ($rows.Count -eq 0) { Write-Host 'No V5PERF rows found'; exit 1 }
if (-not $OutCsv) { $OutCsv = Join-Path $LogDir 'perf.csv' }
$rows | Export-Csv -Path $OutCsv -NoTypeInformation -Encoding UTF8
$rows | Group-Object log | ForEach-Object {
    $g = $_.Group
    $fps = $g | ForEach-Object { [double]$_.fps } | Measure-Object -Minimum -Maximum -Average
    $p95 = $g | ForEach-Object { [double]$_.p95Ms } | Measure-Object -Average
    $drops = $g | ForEach-Object { [int]$_.drops } | Measure-Object -Sum
    $last = $g | Select-Object -Last 1
    [pscustomobject]@{
        run = $_.Name
        quality = $last.quality
        windows = $g.Count
        fps_avg = [math]::Round($fps.Average, 1)
        fps_min = $fps.Minimum
        fps_max = $fps.Maximum
        p95_avg = [math]::Round($p95.Average, 2)
        drops = $drops.Sum
        scale = $last.scale
        ffr = $last.ffr
        pxr_cpuMs = $last.pxr_cpuMs
        pxr_gpuMs = $last.pxr_gpuMs
        pxr_gpuPct = $last.pxr_gpuPct
        pxr_tempC = $last.pxr_tempC
        pxr_fps = $last.pxr_fps
    }
} | Format-Table -AutoSize
Write-Host "CSV: $OutCsv"
