param(
    [int]$WaitMinutes = 18,
    [int]$LongRunMinutes = 6,
    [string]$OutDir = "E:\TokyoPlatformXR\logs\V5\final_suite"
)
# V5.1 final real-device performance suite. Waits for the PICO to be worn/awake, then runs:
# 2126 Comfort (fast shader+cutout/water+LOD), 2126 probes (water/cutout/opaque), 2026 Comfort,
# Auto 2026, Auto 2126, and a continuous long-run with walking + full era transit (>=5 min).
$ErrorActionPreference = 'Continue'
$adb = 'E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe'
$dev = 'PB3110MGLC070182B'; $pkg = 'com.pasukalu.tokyoplatform.xr'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$log = Join-Path $OutDir 'suite.log'
function W($m) { $s = "{0:HH:mm:ss} {1}" -f (Get-Date), $m; Write-Host $s; Add-Content -Path $log -Value $s -Encoding utf8 }

function Foreground {
    $top = & $adb -s $dev shell dumpsys activity activities 2>&1 | Select-String 'topResumedActivity' | Select-Object -First 1
    return ($top -and $top.Line -match 'pasukalu')
}
function WakeTry {
    & $adb -s $dev shell input keyevent KEYCODE_WAKEUP 2>&1 | Out-Null
    & $adb -s $dev shell svc power stayon true 2>&1 | Out-Null
}
function Launch($extras, [int]$timeout = 28) {
    & $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null
    Start-Sleep 1
    & $adb -s $dev logcat -c 2>&1 | Out-Null
    & $adb -s $dev shell am start -n "$pkg/com.unity3d.player.UnityPlayerActivity" @extras 2>&1 | Out-Null
    for ($i = 0; $i -lt $timeout; $i += 3) {
        Start-Sleep 3
        if (Foreground) {
            $chk = & $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY'
            if ($chk) { return $true }
        } else {
            & $adb -s $dev shell input keyevent KEYCODE_BACK 2>&1 | Out-Null
        }
    }
    return $false
}
function RunSnap($name, $extras, $secs) {
    for ($attempt = 0; $attempt -lt 2; $attempt++) {
        WakeTry
        $ok = Launch $extras
        if ($ok) { break }
        W "launch failed for $name (attempt $($attempt + 1)), waiting"
        Start-Sleep 8
    }
    if (-not $ok) { W "SKIP ${name}: device not interactive"; return $false }
    Start-Sleep -Seconds $secs
    & $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY|V5PERF|V5AUTO|V5PROBE|V5CULL|PxrMetric:.*Pkg=com.pasukalu|V5TEST' | ForEach-Object { $_.Line } | Set-Content (Join-Path $OutDir "$name.log") -Encoding utf8
    W "captured $name (${secs}s)"
    return $true
}

# wait for wearable/active headset
$deadline = (Get-Date).AddMinutes($WaitMinutes)
$ready = $false
while ((Get-Date) -lt $deadline) {
    WakeTry
    $ok = Launch @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126')
    if ($ok) { $ready = $true; break }
    W 'headset not ready (guardian/sleep); waiting 20s...'
    Start-Sleep 20
}
if (-not $ready) { W 'ABORT: headset never became interactive'; exit 2 }
W 'HEAD SET READY - starting suite'
Start-Sleep 3
& $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY|V5PERF' | ForEach-Object { $_.Line } | Set-Content (Join-Path $OutDir '2126_comfort_fastleaf_first.log') -Encoding utf8

# 1) 2126 Comfort (fast cutout/water/LOD)
$ok = RunSnap '2126_comfort_fastleaf' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126') 28
if ($ok) {
    # 2) probes on 2126
    RunSnap '2126_probe_water' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--es', 'v5probe', 'water') 20 | Out-Null
    RunSnap '2126_probe_cutout' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--es', 'v5probe', 'cutout') 20 | Out-Null
    RunSnap '2126_probe_opaque' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--es', 'v5probe', 'opaque') 18 | Out-Null
    RunSnap '2026_comfort_final' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1') 26 | Out-Null
    RunSnap 'auto_2026_final' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '0') 48 | Out-Null
    RunSnap 'auto_2126_final' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '0', '--ei', 'v5era', '2126') 48 | Out-Null
}

# 3) long-run: 6 min, continuous walking + full 2026->2126->2026 transit, Comfort
& $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null
Start-Sleep 2
W "starting longrun ${LongRunMinutes} min"
& "$PSScriptRoot\v5_longrun.ps1" -Minutes $LongRunMinutes -OutDir (Join-Path $OutDir 'longrun') -Extras "--ei v5skipstart 1 --ei v5skiptutorial 1 --ei v5diag 1 --ei v5testwalk 1 --ei v5testtransit 1" *> (Join-Path $OutDir 'longrun-console.txt')
W 'longrun finished'
# 4) start gate + tutorial/save/voice quick check (resets tutorial; app data cleared afterward by operator if needed)
RunSnap 'start_tutorial_final' @('--ei', 'v5resettutorial', '1', '--ei', 'v5autostart', '1') 40 | Out-Null
& $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null
W 'SUITE DONE'
