#Requires -Version 7
# Run the actual Hands script in an isolated folder against synthetic CLI and ADB responses.
$ErrorActionPreference='Stop'
$tools=(Resolve-Path "$PSScriptRoot/..").Path
$testRoot=Join-Path $tools "../logs/V55/audit/sim-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory "$testRoot/tools" | Out-Null
Copy-Item -LiteralPath "$tools/v55-device.ps1" -Destination "$testRoot/tools"
function pico-cli { '{"data":{"devices":[{"id":"SIM","state":"device","type":"real-device"}]}}' }
function Invoke-TestHeadset {
    $global:LASTEXITCODE=0
    $line=$args -join ' '
    switch -Regex ($line) {
        'shell getprop ro.product.model' {return 'B3110'}
        'shell getprop ' {return 'synthetic'}
        'shell pidof ' {
            if(!$state.launched){$global:LASTEXITCODE=1;return}
            if($case -eq 'changed' -and $state.reads -gt 0){return '99'}
            return '17'
        }
        'shell dumpsys package ' {
            if($case -eq 'candidate'){return 'versionCode=551 versionName=5.5.1'}
            return "versionCode=550 versionName=5.5.0"
        }
        'shell dumpsys power' {
            if($case -eq 'sleep' -and $state.reads -gt 1){return 'mWakefulness=Asleep'}
            return 'mWakefulness=Awake'
        }
        'shell am start ' {
            $state.launched=$true
            if($case -eq 'warning'){return 'Warning: reused existing task'}
            return 'Status: ok'
        }
        'shell dumpsys activity' {
            if($case -eq 'sleep' -and $state.reads -gt 1){return 'launcher'}
            return 'topResumedActivity=com.pasukalu.tokyoplatform.xr/com.unity3d.player.UnityPlayerActivity'
        }
        'shell dumpsys battery' {return 'level: 80'}
        'logcat -d' {
            $state.reads++
            return 'V55LOAD rev=0 isolated=True','V5READY','V55CLICK source=hand pointer=1 action=menu',"V5PERF n=$($state.reads) fps=71.0 refresh=90 tutorial=4 future=2126 gate=0"
        }
        default {throw "Unexpected operation $line"}
    }
}
foreach($case in 'warning','sleep','changed','complete','candidate','mismatch'){
    $state=@{launched=$false;reads=0}
    $failure=$null
    try {
        & "$testRoot/tools/v55-device.ps1" -FirstTrip:($case -in 'candidate','mismatch') -Device SIM -Adb Invoke-TestHeadset -Mode Hands -Slot 1234 -ObserveSeconds 1 | Out-Null
    } catch { $failure=$_.Exception.Message }
    $folder=(Get-ChildItem "$testRoot/logs/V55" -Directory -Filter 'device-*' | Sort-Object Name -Descending | Select-Object -First 1).FullName
    if($case -eq 'mismatch'){
        if($state.launched -or $failure -ne 'Expected 5.5.1 / 551'){throw 'Wrong version not rejected before launch'}
    } elseif($case -in 'complete','candidate'){
        if($failure){throw $failure}
        $done=Get-Content "$folder/observed.json" -Raw|ConvertFrom-Json
        if(!$done.ForegroundChecked -or $done.Seconds -lt 1 -or !(Select-String -LiteralPath "$folder/events.log" -SimpleMatch 'n=3')){throw 'Missing final sample'}
        $summary=& "$tools/v55-audit.ps1" -Session $folder | ConvertFrom-Json
        if($summary.Hands.HandClicks -ne 1 -or $summary.Hands.Foreground -ne 'No complete foreground record'){
            throw 'Duplicate input counted or short observation treated as 365 seconds'
        }
    } else {
        if(!$failure -or (Test-Path "$folder/observed.json")){throw "Unexpected completion $case"}
        $record=Get-Content "$folder/incomplete.json" -Raw | ConvertFrom-Json
        if($record.Status -ne 'INCOMPLETE' -or $record.Reason -ne $failure){throw $failure}
        if($case -eq 'warning' -and !(Select-String -LiteralPath "$folder/hands-launch.txt" -SimpleMatch 'reused existing task')){throw 'Warning lost'}
        if($case -eq 'sleep' -and ($record.Reason -notmatch 'Asleep' -or $record.LastCheckedSeconds -le 0)){throw $failure}
        if($case -eq 'changed' -and $record.Reason -notmatch 'Changed process'){throw $failure}
    }
    Write-Output "SIM PASS $case"
    Rename-Item -LiteralPath $folder -NewName $case
}
