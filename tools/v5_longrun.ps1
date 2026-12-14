param(
    [int]$Minutes = 5,
    [string]$Extras = "--ei v5skipstart 1 --ei v5skiptutorial 1 --ei v5diag 1 --ei v5testwalk 1 --ei v5testtransit 1",
    [string]$OutDir = "E:\TokyoPlatformXR\logs\V5\longrun"
)
# PICO real-device long-run capture (V5.1): 2026 Comfort default, continuous walk + full 2026<->2126 transit.
# Requires the headset to be worn / display interactive (PICO VrGuardian blocks otherwise).
# Writes filtered V5PERF/V5AUTO/V5TEST/PxrMetric lines + battery samples; does NOT copy full logcat.
$ErrorActionPreference = 'Continue'
$adb = 'E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe'
$dev = 'PB3110MGLC070182B'; $pkg = 'com.pasukalu.tokyoplatform.xr'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
Get-ChildItem $OutDir -Filter 'longrun-*' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
& $adb -s $dev shell input keyevent KEYCODE_WAKEUP 2>&1 | Out-Null
& $adb -s $dev shell svc power stayon true 2>&1 | Out-Null
& $adb -s $dev shell am force-stop $pkg 2>&1 | Out-Null
Start-Sleep 1
& $adb -s $dev logcat -c 2>&1 | Out-Null
$extraArgs = $Extras -split ' '
& $adb -s $dev shell am start -n "$pkg/com.unity3d.player.UnityPlayerActivity" @extraArgs 2>&1 | Out-Null
$ready = $false
for ($i = 0; $i -lt 8; $i++) {
    Start-Sleep 4
    $top = & $adb -s $dev shell dumpsys activity activities 2>&1 | Select-String 'topResumedActivity' | Select-Object -First 1
    if ($top -and $top.Line -match 'pasukalu') {
        $chk = & $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY'
        if ($chk) { $ready = $true; break }
    } else {
        & $adb -s $dev shell input keyevent KEYCODE_BACK 2>&1 | Out-Null
        & $adb -s $dev shell am force-stop com.pvr.seethrough.setting 2>&1 | Out-Null
        Start-Sleep 2
    }
}
if (-not $ready) {
    Write-Host 'WARN: V5READY not observed; headset may be unworn / guardian blocking. Continuing capture anyway.'
}
$start = Get-Date
$battery0 = (& $adb -s $dev shell dumpsys battery 2>&1 | Select-String 'level:|temperature:|voltage:' | ForEach-Object { $_.Line.Trim() }) -join ' | '
$meta = @("start=$($start.ToString('yyyy-MM-dd HH:mm:ss'))", "minutes=$Minutes", "extras=$Extras", "ready=$ready", "battery_before=$battery0")
$batteryLog = @("t=0 $battery0")
$i = 0
while (((Get-Date) - $start).TotalMinutes -lt $Minutes) {
    $i++
    Start-Sleep -Seconds 30
    $lines = & $adb -s $dev logcat -d 2>&1 | Select-String 'V5READY|V5PERF|V5AUTO|V5TEST|V5DIAG|V5RESUME|V5AUTOSAVE|V5TRANSIT|V5START|PxrMetric:.*Pkg=com.pasukalu|FATAL|KOENJI READY'
    $lines | ForEach-Object { $_.Line } | Set-Content (Join-Path $OutDir ("longrun-{0:000}.log" -f $i)) -Encoding utf8
    & $adb -s $dev logcat -c 2>&1 | Out-Null
    $bat = (& $adb -s $dev shell dumpsys battery 2>&1 | Select-String 'level:|temperature:|voltage:' | ForEach-Object { $_.Line.Trim() }) -join ' | '
    $batteryLog += ("t={0}m {1}" -f [math]::Round(((Get-Date) - $start).TotalMinutes, 1), $bat)
    Write-Host ("sample {0} at {1:HH:mm:ss} :: {2}" -f $i, (Get-Date), $bat)
}
$b1 = (& $adb -s $dev shell dumpsys battery 2>&1 | Select-String 'level:|temperature:|voltage:' | ForEach-Object { $_.Line.Trim() }) -join ' | '
$batteryLog += "battery_after=$b1"
$meta += "battery_after=$b1"
$meta | Set-Content (Join-Path $OutDir 'metadata.txt') -Encoding utf8
$batteryLog | Set-Content (Join-Path $OutDir 'battery.txt') -Encoding utf8
& $adb -s $dev shell svc power stayon false 2>&1 | Out-Null
Write-Host '=== summary ==='
& "$PSScriptRoot\v5_device_perf.ps1" -LogDir $OutDir
