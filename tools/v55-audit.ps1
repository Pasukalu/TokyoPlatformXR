#Requires -Version 7
# Read only. No headset, Unity, package configuration or network access.
[CmdletBinding()]
param([string]$Mirror='E:/TokyoPlatformXR-git',[string]$Session,[switch]$CheckBuilds)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$vrc='research/ASTRA-02-worktree/vrc-world-test'
function Read-ProjectJson($name) { Get-Content -LiteralPath "$root/$name" -Raw | ConvertFrom-Json }
function Get-SceneDiff($a,$b) {
    if(!(Test-Path -LiteralPath $b)){return 'Missing'}
    if((Get-FileHash $a).Hash -eq (Get-FileHash $b).Hash){return 'Equal'}
    # Compare only the unordered inventory separately. Never rewrite an SDK scene.
    $rx=[regex]'(?m)^  DynamicMaterials:\r?\n(?:  - \{fileID: 2100000, guid: [0-9a-f]+, type: 2\}\r?\n)+'
    $x=[IO.File]::ReadAllText($a);$y=[IO.File]::ReadAllText($b)
    if($rx.Matches($x).Count -eq 1 -and $rx.Matches($y).Count -eq 1 -and
        $rx.Replace($x,'') -ceq $rx.Replace($y,'') -and
        (($rx.Match($x).Value.Split([char]10) | Sort-Object) -join [char]10) -ceq
        (($rx.Match($y).Value.Split([char]10) | Sort-Object) -join [char]10)) {return 'DynamicMaterials order only'}
    return 'Different'
}
function Read-HandSession($dir) {
    $folder=(Resolve-Path -LiteralPath $dir).Path
    $source=@('recovered.log','events.log','hands.log') | Where-Object {Test-Path -LiteralPath "$folder/$_"} | Select-Object -First 1
    $lines=@(if($source){Get-Content -LiteralPath "$folder/$source"})
    $result='No complete foreground record'
    $last=$null
    if(Test-Path -LiteralPath "$folder/temperature.txt"){
        $temp=Get-Content -LiteralPath "$folder/temperature.txt" -Tail 1
        if($temp -match '^([0-9.,]+) s '){$last=$Matches[1]}
    }
    if(Test-Path -LiteralPath "$folder/incomplete.json"){
        $stop=Get-Content -LiteralPath "$folder/incomplete.json" -Raw|ConvertFrom-Json
        $result="Incomplete ($($stop.Phase)) $($stop.Reason)"
        $last=$stop.LastCheckedSeconds
    } elseif(Test-Path -LiteralPath "$folder/observed.json"){
        $record=Get-Content -LiteralPath "$folder/observed.json" -Raw|ConvertFrom-Json
        $last=$record.Seconds
        if($record.ForegroundChecked -eq $true -and $last -ge [Math]::Max(365,[double]$record.Requested) -and
          ($lines -match 'V55LOAD .*isolated=True') -and ($lines -match 'V5READY')){
            $result='Foreground duration met only'
        }
    }
    $windows=@(foreach($line in $lines){
        if($line -match 'V5PERF n=(\d+).*? fps=([\d.,]+).*? refresh=([\d.,]+).*? tutorial=(-?\d+) future=(\d+) gate=0'){
            [pscustomobject]@{Era=$Matches[5];Step=[int]$Matches[4];Fps=[double]$Matches[2].Replace(',','.');Hz=[double]$Matches[3].Replace(',','.')}
        }
    })
    $rates=@(foreach($group in $windows|Group-Object Era){
        $stats=$group.Group.Fps|Measure-Object -Average -Minimum -Maximum
        [ordered]@{Era=$group.Name;Windows=$group.Count;MeanFps=[math]::Round($stats.Average,1);MinFps=$stats.Minimum;MaxFps=$stats.Maximum
          BelowRefresh=@($group.Group|Where-Object {$_.Fps -lt $_.Hz}).Count}
    })
    [ordered]@{
        Log=$source;Foreground=$result;LastCheckedSeconds=$last;Gameplay=$rates
        HandClicks=@($lines -match 'V55CLICK source=hand').Count
        MissEvents=@($lines -match 'V55MISS ').Count
        CancelEvents=@($lines -match 'V55MISS .*cancelled=True').Count
        WristEntered=@($lines -match 'V55POSE None -> Wrist ').Count
        WristToMain=@($lines -match 'V55POSE Wrist -> None event=Main').Count
        FistTakes=@($lines -match 'V55ACTION Take').Count
        FistDrops=@($lines -match 'V55ACTION Drop').Count
        Step4In2126=@($windows|Where-Object {$_.Step -eq 4 -and $_.Era -eq '2126'}).Count
        SaveErrors=@($lines -match 'V55SAVE write failed').Count
    }
}
$tracked=git -C $Mirror ls-files -- 'pico-unity/Assets/Koenji/*.cs' 'pico-unity/Assets/Tide/*.cs' 'pico-unity/Assets/*.shader' 'pico-unity/Assets/*.cginc' 'vrc-world-test/Assets/Tide/*.cs' 'vrc-world-test/Assets/TokyoPlatform/*.cs'
if($LASTEXITCODE -or !$tracked){throw 'Cannot read mirror index'}
$changed=@(foreach($path in $tracked){
    $local="$root/"+($path -replace '^vrc-world-test/',"$vrc/")
    if(!(Test-Path -LiteralPath $local) -or (Get-FileHash $local).Hash -ne (Get-FileHash "$Mirror/$path").Hash){$path}
})
$packages=(Read-ProjectJson 'pico-unity/Packages/manifest.json').dependencies
$report=[ordered]@{
    Git=(git -C $Mirror status -sb);Commit=(git -C $Mirror rev-parse --short HEAD)
    TrackedSourceCount=$tracked.Count;SourceDifferences=$changed
    PicoUnity=(Get-Content "$root/pico-unity/ProjectSettings/ProjectVersion.txt" -First 1)
    PicoXR=(Read-ProjectJson 'pico-unity/Packages/com.bytedance.pico.xr/package.json').version
    XRI=$packages.'com.unity.xr.interaction.toolkit';XRHands=$packages.'com.unity.xr.hands'
    VrcUnity=(Get-Content "$root/$vrc/ProjectSettings/ProjectVersion.txt" -First 1)
    Worlds=(Read-ProjectJson "$vrc/../vrc-sdk-cache/com.vrchat.worlds/package.json").version
    Station=Get-SceneDiff "$root/pico-unity/Assets/Station.unity" "$Mirror/pico-unity/Assets/Station.unity"
    Tide=Get-SceneDiff "$root/$vrc/Assets/Tide/TideCandidate.unity" "$Mirror/vrc-world-test/Assets/Tide/TideCandidate.unity"
}
if($Session){$report.Hands=Read-HandSession $Session}
if($CheckBuilds){
    $reference=Get-Content "$root/reports/UNITY-XR-V5.5-report.md" -Raw
    $report.Builds=@(foreach($v in '5.4','5.5'){
        foreach($f in "builds/UNITY-XR/Koenji-XR-V$v.apk","builds/V5-VRC/TokyoPlatform-V$v.vrcw"){
            $hash=(Get-FileHash -LiteralPath "$root/$f").Hash
            [ordered]@{File=$f;MatchesReport=($reference -match ([regex]::Escape($f)+'[^\n]*'+$hash))}
        }
    })
}
$report|ConvertTo-Json -Depth 6
