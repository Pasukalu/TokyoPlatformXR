param(
    [int]$WaitMinutes = 15,
    [int]$LongRunMinutes = 6,
    [string]$OutDir = "E:\TokyoPlatformXR\logs\V5\v54_suite"
)
# V5.4 Tide Post + Grove real-device suite: 2026, 2126 grove 0/1, Tide sea route, Auto, walk+transit, 6-min longrun.
$ErrorActionPreference = 'Continue'
$adb = 'E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe'
$dev = 'PB3110MGLC070182B'; $pkg = 'com.pasukalu.tokyoplatform.xr'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$log = Join-Path $OutDir 'suite.log'
function W($m) { $s = "{0:HH:mm:ss} {1}" -f (Get-Date), $m; Write-Host $s; Add-Content -Path $log -Value $s -Encoding utf8 }
function Foreground { $top = & $adb -s $dev shell dumpsys activity activities 2>&1 | Select-String 'topResumedActivity' | Select-Object -First 1; return ($top -and $top.Line -match 'pasukalu') }
function WakeTry { & $adb -s $dev shell input keyevent KEYCODE_WAKEUP 2>&1 | Out-Null; & $adb -s $dev shell svc power stayon true 2>&1 | Out-Null }
function ClearGuardian {
    $top = & $adb -s $dev shell dumpsys activity activities 2>&1 | Select-String 'topResumedActivity' | Select-Object -First 1
    if ($top -and $top.Line -notmatch 'pasukalu') { & $adb -s $dev shell am force-stop com.pvr.seethrough.setting 2>&1 | Out-Null; Start-Sleep 2 }
}
function Launch($extras, [int]$timeout = 30) {
    & $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null; Start-Sleep 1
    & $adb -s $dev logcat -c 2>&1 | Out-Null
    & $adb -s $dev shell am start -n "$pkg/com.unity3d.player.UnityPlayerActivity" @extras 2>&1 | Out-Null
    for ($i = 0; $i -lt $timeout; $i += 3) {
        Start-Sleep 3
        if (Foreground) { if (& $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY') { return $true } }
        else { & $adb -s $dev shell input keyevent KEYCODE_BACK 2>&1 | Out-Null; ClearGuardian }
    }
    return $false
}
function RunSnap($name, $extras, $secs) {
    $ok = $false
    for ($a = 0; $a -lt 3; $a++) {
        WakeTry; ClearGuardian; if (Launch $extras) { $ok = $true; break }; W "launch retry $($a + 1) for $name"; Start-Sleep 6
    }
    if (-not $ok) { W "SKIP ${name}: device not interactive"; return }
    Start-Sleep -Seconds $secs
    $out = & $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY|V5PERF|V5AUTO|V5PROBE|V5CULL|V5TEST|V5TIDE|V5ECHO|V5START|GROVE|TIDE|PxrMetric:.*Pkg=com.pasukalu'
    if ($out) { $out | ForEach-Object { $_.Line } | Set-Content (Join-Path $OutDir "$name.log") -Encoding utf8 }
    W "captured $name (${secs}s, lines=$(@($out).Count))"
}

$deadline = (Get-Date).AddMinutes($WaitMinutes); $ready = $false
while ((Get-Date) -lt $deadline) {
    WakeTry; ClearGuardian
    if (Launch @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5diag', '1')) { $ready = $true; break }
    W 'headset not ready; waiting 20s...'; Start-Sleep 20
}
if (-not $ready) { W 'ABORT: headset never became interactive'; exit 2 }
W 'HEADSET READY'
RunSnap '2026_comfort' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5diag', '1') 26
RunSnap '2126_grove0' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--ei', 'v5diag', '1') 26
RunSnap '2126_grove1' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--ei', 'v5diag', '1', '--ei', 'v5grove', '1') 26
RunSnap 'tide_sea' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5era', '2126', '--ei', 'v5diag', '1', '--ei', 'v5tide', '1') 58
RunSnap 'auto_2026' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '0', '--ei', 'v5diag', '1') 46
RunSnap 'walktransit_65s' @('--ei', 'v5skipstart', '1', '--ei', 'v5skiptutorial', '1', '--ei', 'v5quality', '1', '--ei', 'v5diag', '1', '--ei', 'v5testwalk', '1', '--ei', 'v5testtransit', '1') 65
& $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null; Start-Sleep 2
W "starting longrun ${LongRunMinutes} min"
& "$PSScriptRoot\v5_longrun.ps1" -Minutes $LongRunMinutes -OutDir (Join-Path $OutDir 'longrun') -Extras "--ei v5skipstart 1 --ei v5skiptutorial 1 --ei v5diag 1 --ei v5testwalk 1 --ei v5testtransit 1" *> (Join-Path $OutDir 'longrun-console.txt')
W 'longrun finished'
& $adb -s $dev shell pm clear $pkg 2>&1 | Out-Null
W 'SUITE DONE (app data cleared for first-run)'
