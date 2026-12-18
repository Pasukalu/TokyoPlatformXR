#Requires -Version 7
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Device,
    [switch]$FirstTrip,
    [ValidateSet('Install','Hands','Verify','Walk','Grove')][string]$Mode='Hands',
    [ValidateRange(0,7200)][int]$ObserveSeconds=0,
    [int]$Slot=(Get-Random -Minimum 10000 -Maximum 10000000),
    [string]$Adb='E:/XR-Dev/PICO/sdk/6.3/emulator/system-images/platform-tools/adb.exe'
)
$ErrorActionPreference='Stop'
$pkg='com.pasukalu.tokyoplatform.xr'
$expected=if($FirstTrip){'5.5.1'}else{'5.5.0'}
$code=if($FirstTrip){551}else{550}
$apkName=if($FirstTrip){'Koenji-XR-V5.5.1.apk'}else{'Koenji-XR-V5.5.apk'}
$apk=Join-Path $PSScriptRoot "../builds/UNITY-XR/$apkName"
$dir=Join-Path $PSScriptRoot ('../logs/V55/device-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $dir | Out-Null
function Invoke-Headset {
    $result=& $Adb -s $Device @args 2>&1
    if($LASTEXITCODE -ne 0) { throw ($result -join ' ') }
    return $result
}
$inventory=pico-cli device list --format json | ConvertFrom-Json
$target=@($inventory.data.devices | Where-Object { $_.id -eq $Device -and $_.state -eq 'device' -and $_.type -eq 'real-device' })
if($target.Count -ne 1 -or (Invoke-Headset shell getprop ro.product.model) -ne 'B3110') {throw 'Expected authorized Space Pro hardware'}
if($Slot -lt 1 -or $Slot -gt 2000000000) {throw 'A positive, dedicated QA slot is required'}
& $Adb -s $Device shell pidof $pkg | Out-Null
if($LASTEXITCODE -eq 0) {throw 'Exit the running game normally before starting QA'}
if($Mode -eq 'Install') {
    $install=Invoke-Headset install -r $apk
    if(($install -join ' ') -notmatch '\bSuccess\b') { throw 'Update failed' }
}
$version=Invoke-Headset shell dumpsys package $pkg | Select-String 'versionName=|versionCode='
$version | Set-Content "$dir/version.txt"
if(($version -join ' ') -notmatch "versionCode=$code\b" -or ($version -join ' ') -notmatch "versionName=$([regex]::Escape($expected))(?:\s|$)") { throw "Expected $expected / $code" }
@("model=$(Invoke-Headset shell getprop ro.product.model)",
  "build=$(Invoke-Headset shell getprop ro.build.display.id)",
  "android=$(Invoke-Headset shell getprop ro.build.version.release)",
  "incremental=$(Invoke-Headset shell getprop ro.build.version.incremental)") | Set-Content "$dir/firmware.txt"
if($Mode -eq 'Install') {return}
function Test-Foreground {
    return [bool](Invoke-Headset shell dumpsys activity activities | Select-String "topResumedActivity=.*$([regex]::Escape($pkg))/")
}
function Start-Scenario([string]$Name,[int]$Number,[string[]]$Extras) {
    if((Invoke-Headset shell dumpsys power | Out-String) -notmatch 'mWakefulness=Awake') {throw 'Headset is asleep'}
    $script:receipt="$dir/$Name.log"
    Write-Host "Launching $Name in QA slot $Number"
    $launchLog=Join-Path $dir "$Name-launch.txt"
    try {
        $launch=Invoke-Headset shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" --ei v55slot $Number @Extras
        $launch | Set-Content -LiteralPath $launchLog
    } catch {
        $_.Exception.Message | Set-Content -LiteralPath $launchLog
        throw
    }
    if(($launch -join ' ') -match 'Warning:|Error:') { throw 'Cannot establish fresh isolated task' }
    Start-Sleep 2
    $script:processId=([string](Invoke-Headset shell pidof $pkg)).Trim()
    if($script:processId -notmatch '^[0-9]+$') {throw 'Missing process'}
}
function Read-Scenario {
    if(!(Test-Foreground)) {
        $power=Invoke-Headset shell dumpsys power | Select-String 'mWakefulness=' | Select-Object -First 1
        throw "Lost foreground. $power. Collection incomplete."
    }
    if(([string](Invoke-Headset shell pidof $pkg)).Trim() -ne $script:processId) {throw 'Changed process. Collection incomplete.'}
    $events=Invoke-Headset logcat -d -v threadtime "--pid=$script:processId" -s Unity:I | Select-String 'V55|V5TUTORIAL|V5PERF|V5READY|V5INPUT|V5RESUME|V5POSTURE|V5TEST|KOENJI ERA|GROVE|Exception' | ForEach-Object {$_.Line}
    $events | Set-Content $script:receipt
    return $events -join [Environment]::NewLine
}
function Wait-Scenario([string]$Pattern,[int]$MaxSeconds) {
    $until=(Get-Date).AddSeconds($MaxSeconds)
    do {
        Start-Sleep 2
        $result=Read-Scenario
        if($result -match 'V55TEST FAIL|V55SAVE write failed|V55TEST unlock|Exception:') {throw "QA error in $script:receipt"}
        if($result -match $Pattern -and $result -match 'V55LOAD .*isolated=True') {return}
    }while((Get-Date) -lt $until)
    throw "Missing $Pattern in $script:receipt"
}
function Stop-Scenario {
    if((Read-Scenario) -notmatch 'V55LOAD .*isolated=True') {throw 'Refusing to stop an unverified session'}
    Invoke-Headset shell am force-stop $pkg | Out-Null
    Start-Sleep 1
}
# No pm clear, logcat clear, system setting changes or interaction with boundary overlays.
if($Mode -eq 'Hands') {
    $phase='launch'
    $verifiedSeconds=0
    try {
        Start-Scenario 'hands' $Slot @()
        $phase='isolation'
        Wait-Scenario 'V5READY' 35
        Write-Output "Isolated manual play active. QA slot $Slot"
        if($ObserveSeconds -gt 0) {
            $phase='observe'
            $session=[Diagnostics.Stopwatch]::StartNew()
            $seen=[System.Collections.Generic.HashSet[string]]::new()
            do {
                $window=Read-Scenario
                $verifiedSeconds=$session.Elapsed.TotalSeconds
                foreach($line in ($window -split '\r?\n')){
                    if($line -and $seen.Add($line)){ Add-Content -LiteralPath "$dir/events.log" -Value $line }
                }
                if($window -match 'V55SAVE write failed|Exception:'){throw 'Check events.log before continuing'}
                $sec=[math]::Round($verifiedSeconds,2)
                $battery=(Invoke-Headset shell dumpsys battery | Select-String 'level:|temperature:') -join ' '
                "$sec s $battery" | Add-Content "$dir/temperature.txt"
                if($verifiedSeconds -lt $ObserveSeconds){ Start-Sleep -Seconds 5 }
            } while($verifiedSeconds -lt $ObserveSeconds)
            $events=Get-Content -LiteralPath "$dir/events.log"
            $totals=foreach($name in 'V55CLICK','V55MISS','V55MENU','V55ACTION Take','V55ACTION Drop','V55POSE','V55SAVE','V5PERF') {
                [pscustomobject]@{Name=$name; ObservedLogLines=@($events | Select-String -SimpleMatch $name).Count}
            }
            $totals | Export-Csv "$dir/counts.csv"
            [pscustomobject]@{Seconds=$verifiedSeconds; Requested=$ObserveSeconds; Slot=$Slot; ForegroundChecked=$true;
                 Scope='Log events only. Label misses and accidental actions against player intent.'} |
                 ConvertTo-Json | Set-Content "$dir/observed.json"
        }
    } catch {
        [pscustomobject]@{Status='INCOMPLETE'; Phase=$phase; Slot=$Slot; Requested=$ObserveSeconds
            LastCheckedSeconds=$verifiedSeconds; Reason=$_.Exception.Message} |
            ConvertTo-Json | Set-Content "$dir/incomplete.json"
        throw
    }
} elseif($Mode -eq 'Verify') {
    foreach($first in 1,2) {
        $mask=0
        foreach($route in $first,(3-$first)) {
            $mask=$mask -bor $route
            Start-Scenario "play-$first-$route" ($Slot+$first) @('--ei','v5tide',"$route",'--ei','v5era','2126')
            Wait-Scenario "V55TEST PASS stage=1 route=$route archived=$mask" 85
            Stop-Scenario
            Start-Scenario "resume-$first-$route" ($Slot+$first) @('--ei','v5autostart','1')
            Wait-Scenario "V55RESTORE version=6 stage=1 reply=$route archived=$mask echoes=1023 heard=True ending=True era=2126" 35
            Stop-Scenario
        }
    }
} else {
    $runs=if($Mode -eq 'Walk') {@(0)} else {@(0,1)}
    foreach($variant in $runs) {
        $flags=@('--ei','v5skipstart','1','--ei','v5skiptutorial','1','--ei','v5quality','1','--ei','v5grove',"$variant")
        if($Mode -eq 'Walk') { $flags+=@('--ei','v5testwalk','1','--ei','v5testtransit','1') }
        else { $flags+=@('--ei','v5era','2126') }
        Start-Scenario "$Mode-$variant" ($Slot+10+$variant) $flags
        Wait-Scenario 'V5READY' 35
        $seconds=if($Mode -eq 'Walk'){365}else{45}
        $timer=[Diagnostics.Stopwatch]::StartNew()
        while($timer.Elapsed.TotalSeconds -lt $seconds) {
            Start-Sleep 5
            if(!(Test-Foreground)) {throw 'Foreground lost. Sample invalid.'}
            Invoke-Headset shell dumpsys battery | Select-String 'level:|temperature:' | Add-Content "$dir/$Mode-$variant-thermal.txt"
        }
        $sample=Read-Scenario
        Invoke-Headset shell dumpsys meminfo $pkg | Select-String 'TOTAL PSS|Graphics|Native Heap' | Set-Content "$dir/$Mode-$variant-memory.txt"
        Invoke-Headset logcat -d -v threadtime -s PxrMetric:I | Select-String "Pkg=$pkg," | Set-Content "$dir/$Mode-$variant-runtime.txt"
        if($sample -notmatch 'V5PERF') {throw 'No frame windows'}
        Stop-Scenario
    }
}
