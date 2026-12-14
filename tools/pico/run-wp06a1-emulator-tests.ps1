# WP-06A-1 PICO Emulator 自动化全流程验收脚本（显式绑定 emulator-* 序列号，绝不影响真机）
$ErrorActionPreference = "Stop"

$adb = "E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe"
$pkg = "com.pasukalu.tokyoplatformxr"
$act = "$pkg/.platform.LaunchActivity"
$sampleApk = "E:\TokyoPlatformXR\backups\WP-06A-1-pre\apk\sample-wp02-app-debug.apk"
$fullApk = "E:\TokyoPlatformXR\pico-spatial\app\build\outputs\apk\debug\app-debug.apk"
$logDir = "E:\TokyoPlatformXR\logs\WP-06A-1"
$shotDir = "$logDir\screenshots"
New-Item -ItemType Directory -Force -Path $logDir, $shotDir | Out-Null

function Get-EmulatorSerial {
    $lines = @(& $adb devices 2>&1)
    foreach ($l in $lines) {
        if ($l -match '^(emulator-\d+)\s+device\b') { return $Matches[1] }
    }
    return $null
}

Write-Host "[TEST] Waiting for PICO Emulator ADB device & boot_completed..."
$serial = $null
for ($i = 0; $i -lt 45; $i++) {
    $serial = Get-EmulatorSerial
    if ($serial) {
        $boot = (& $adb -s $serial shell getprop sys.boot_completed 2>&1 | Out-String).Trim()
        if ($boot -eq "1") { break }
    }
    Start-Sleep -Seconds 2
}
if (-not $serial) { throw "No emulator-* device online!" }
Write-Host "[TEST] Target emulator serial: $serial (boot_completed=1)"
# Wait extra 8s for PICO Spatial Home / spatialEngine to settle
Start-Sleep -Seconds 8

function Capture-Shot($name) {
    $out = Join-Path $shotDir $name
    & $adb -s $serial exec-out screencap -p > $null # warmup check not needed; use cmd /c for exact binary redirect in PS5.1
    cmd /c "`"$adb`" -s $serial exec-out screencap -p > `"$out`""
    $sz = (Get-Item $out).Length
    Write-Host "[SHOT] $name ($sz bytes)"
    return $sz
}

function Get-MemSummary {
    $raw = (& $adb -s $serial shell dumpsys meminfo $pkg 2>&1 | Out-String)
    $pss = 0
    if ($raw -match 'TOTAL PSS:\s+(\d+)') { $pss = [int]$Matches[1] }
    elseif ($raw -match 'TOTAL\s+(\d+)') { $pss = [int]$Matches[1] }
    $gfx = 0
    if ($raw -match 'Graphics:\s+(\d+)') { $gfx = [int]$Matches[1] }
    $nat = 0
    if ($raw -match 'Native Heap:\s+(\d+)') { $nat = [int]$Matches[1] }
    return [PSCustomObject]@{
        TotalPssMB = [math]::Round($pss / 1024.0, 1)
        NativeHeapMB = [math]::Round($nat / 1024.0, 1)
        GraphicsMB = [math]::Round($gfx / 1024.0, 1)
    }
}

function Wait-LogPattern($tag, $pattern, $timeoutSec) {
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $dump = (& $adb -s $serial logcat -d -s "${tag}:I" "AndroidRuntime:E" 2>&1 | Out-String)
        $m = [regex]::Match($dump, $pattern)
        if ($m.Success) { return $m.Value }
        if ($dump -match "FATAL EXCEPTION|Process.*has died|OutOfMemoryError") {
            return "CRASH_OR_OOM"
        }
        Start-Sleep -Seconds 2
    }
    return "TIMEOUT"
}

$results = [ordered]@{
    serial = $serial
    startedAt = (Get-Date).ToString("o")
    sampleRegression = $null
    full2026Load = $null
    full2126Load = $null
    consecutiveSwitches = @()
    failureRecovery = $null
    pauseResume = $null
    exitRelaunch = $null
}

# ---- 1. Sample APK Regression ----
Write-Host "[TEST 1] Sample APK Regression..."
& $adb -s $serial shell am force-stop $pkg 2>&1 | Out-Null
& $adb -s $serial logcat -c
& $adb -s $serial install -r -d $sampleApk 2>&1 | Out-Null
& $adb -s $serial shell am start -n $act 2>&1 | Out-Null
$r1 = Wait-LogPattern "WP03S_GLB" "LOAD_OK era=2026.*" 45
Start-Sleep -Seconds 3
Capture-Shot "01-sample-regression.png" | Out-Null
$m1 = Get-MemSummary
$results.sampleRegression = @{ match = $r1; mem = $m1 }
Write-Host "[TEST 1 RESULT] $r1 | PSS=$($m1.TotalPssMB) MB"
& $adb -s $serial shell am force-stop $pkg 2>&1 | Out-Null
Start-Sleep -Seconds 2

# ---- 2. Install & Launch WP-06A-1 Full-Station APK (Default 2026 Full) ----
Write-Host "[TEST 2] Installing WP-06A-1 Full-Station APK (502 MB)..."
$tInst = Measure-Command { & $adb -s $serial install -r $fullApk 2>&1 | Out-Null }
Write-Host ("[TEST 2] APK install finished in " + [math]::Round($tInst.TotalSeconds, 1) + "s")
& $adb -s $serial logcat -c
& $adb -s $serial shell am start -n $act 2>&1 | Out-Null
$r2 = Wait-LogPattern "WP06A1" "LOAD_OK era=2026 tier=full seq=1[^\r\n]*" 180
Start-Sleep -Seconds 10
Capture-Shot "02-full-2026-with-panel.png" | Out-Null
$m2 = Get-MemSummary
# Capture unobstructed 2026 station
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd panel_visible --ez visible false 2>&1 | Out-Null
Start-Sleep -Seconds 3
Capture-Shot "03-full-2026-clean.png" | Out-Null
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd panel_visible --ez visible true 2>&1 | Out-Null
Start-Sleep -Seconds 2
$results.full2026Load = @{ installSeconds = [math]::Round($tInst.TotalSeconds, 1); match = $r2; mem = $m2 }
Write-Host "[TEST 2 RESULT] $r2 | PSS=$($m2.TotalPssMB) MB | GL=$($m2.GraphicsMB) MB"

if ($r2 -notmatch "^LOAD_OK") {
    (& $adb -s $serial logcat -d 2>&1) | Out-File "$logDir\logcat-wp06a1.log" -Encoding utf8
    $results | ConvertTo-Json -Depth 6 | Out-File "$logDir\emulator-test-results.json" -Encoding utf8
    Write-Host "[ABORT] Full 2026 failed to load ($r2). Saved logcat for diagnosis."
    exit 0
}

# ---- 3. Switch to Full 2126 (263.3 MB, ~151s on AMD iGPU emulator -> allow 240s) ----
Write-Host "[TEST 3] Switching 2026 -> 2126 (Full 263.3 MB)..."
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd switch_era --ei era 2126 2>&1 | Out-Null
$r3 = Wait-LogPattern "WP06A1" "LOAD_OK era=2126 tier=full seq=2[^\r\n]*" 240
Start-Sleep -Seconds 10
Capture-Shot "04-full-2126-with-panel.png" | Out-Null
$m3 = Get-MemSummary
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd panel_visible --ez visible false 2>&1 | Out-Null
Start-Sleep -Seconds 3
Capture-Shot "05-full-2126-clean.png" | Out-Null
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd panel_visible --ez visible true 2>&1 | Out-Null
Start-Sleep -Seconds 2
$results.full2126Load = @{ match = $r3; mem = $m3 }
Write-Host "[TEST 3 RESULT] $r3 | PSS=$($m3.TotalPssMB) MB | GL=$($m3.GraphicsMB) MB"

# ---- 4. Consecutive Switches (seq=2 is switch #1; run 4 more full switches -> total 5 consecutive full-station switches!) ----
$seqNum = 2
$targets = @(2026, 2126, 2026, 2126)
foreach ($era in $targets) {
    $seqNum++
    $waitSec = if ($era -eq 2126) { 240 } else { 180 }
    Write-Host "[TEST 4] Consecutive Switch seq=$seqNum -> era=$era (timeout=${waitSec}s)..."
    & $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd switch_era --ei era $era 2>&1 | Out-Null
    $rSw = Wait-LogPattern "WP06A1" "LOAD_OK era=$era tier=full seq=$seqNum[^\r\n]*" $waitSec
    Start-Sleep -Seconds 3
    $mSw = Get-MemSummary
    $results.consecutiveSwitches += @{ seq = $seqNum; targetEra = $era; match = $rSw; mem = $mSw }
    Write-Host "[TEST 4 seq=$seqNum] $rSw | PSS=$($mSw.TotalPssMB) MB | GL=$($mSw.GraphicsMB) MB"
    if ($rSw -notmatch "^LOAD_OK") { break }
}

# ---- 5. Load Failure Recovery Test ----
$seqNum++
Write-Host "[TEST 5] Simulated Load Failure & Recovery (seq=$seqNum)..."
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd simulate_fail --ei era 2026 2>&1 | Out-Null
$rFail = Wait-LogPattern "WP06A1" "LOAD_FAIL era=2026[^\r\n]*" 30
Start-Sleep -Seconds 3
Capture-Shot "06-load-fail-recovery-ui.png" | Out-Null
$seqNum++
& $adb -s $serial shell am broadcast -a "$pkg.WP06A1_CMD" --es cmd fallback_sample 2>&1 | Out-Null
$rRecSample = Wait-LogPattern "WP06A1" "LOAD_OK era=2026 tier=sample[^\r\n]*" 45
Start-Sleep -Seconds 3
Capture-Shot "07-sample-fallback-recovered.png" | Out-Null
$results.failureRecovery = @{ failDetected = $rFail; sampleRecovered = $rRecSample }
Write-Host "[TEST 5 RESULT] fail=$rFail | sampleRec=$rRecSample"

# ---- 6. Pause & Resume Test ----
Write-Host "[TEST 6] Pause & Resume..."
& $adb -s $serial shell input keyevent KEYCODE_HOME 2>&1 | Out-Null
$rPause = Wait-LogPattern "WP06A1" "LIFECYCLE_PAUSE[^\r\n]*" 15
Start-Sleep -Seconds 3
& $adb -s $serial shell am start -n $act 2>&1 | Out-Null
$rResume = Wait-LogPattern "WP06A1" "LIFECYCLE_RESUME[^\r\n]*" 20
Start-Sleep -Seconds 2
$mRes = Get-MemSummary
$results.pauseResume = @{ pause = $rPause; resume = $rResume; memAfterResume = $mRes }
Write-Host "[TEST 6 RESULT] pause=$rPause | resume=$rResume | PSS=$($mRes.TotalPssMB) MB"

# ---- 7. App Exit & Cold Relaunch ----
Write-Host "[TEST 7] App Exit & Cold Relaunch..."
& $adb -s $serial shell am force-stop $pkg 2>&1 | Out-Null
Start-Sleep -Seconds 3
& $adb -s $serial logcat -c
& $adb -s $serial shell am start -n $act 2>&1 | Out-Null
$rRelaunch = Wait-LogPattern "WP06A1" "LOAD_OK era=2026 tier=full seq=1[^\r\n]*" 180
Start-Sleep -Seconds 6
$mRel = Get-MemSummary
$results.exitRelaunch = @{ match = $rRelaunch; mem = $mRel }
Write-Host "[TEST 7 RESULT] $rRelaunch | PSS=$($mRel.TotalPssMB) MB"

# Dump full WP06A1 logcat & results JSON
(& $adb -s $serial logcat -d -s "WP06A1:I" "WP03S_GLB:I" "AndroidRuntime:E" 2>&1) | Out-File "$logDir\logcat-wp06a1.log" -Encoding utf8
$results.finishedAt = (Get-Date).ToString("o")
$results | ConvertTo-Json -Depth 6 | Out-File "$logDir\emulator-test-results.json" -Encoding utf8
Write-Host "[DONE] All WP-06A-1 emulator tests completed!"
