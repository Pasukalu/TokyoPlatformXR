#Requires -Version 7
param([string]$Unity='E:/Program Files/Unity 6000.3.25f1/Editor/Unity.exe',
      [switch]$Build,[switch]$ScenesOnly)
$ErrorActionPreference='Stop'
if($Build -and $ScenesOnly){throw 'Run the full regression before building'}
if(Get-Process -Name Unity,blender,emulator -ErrorAction SilentlyContinue){throw 'Another editor or rendering process is running'}
$root=(Resolve-Path "$PSScriptRoot/..").Path
$dest=Join-Path $root ('logs/V55/first/run-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $dest | Out-Null
function Invoke-FirstTripEditor([string]$Name,[string]$Method,[string]$Evidence,[string]$Options=''){
    $log=Join-Path $dest "$Name.log"
    $env:V55_PROOF_DIR=Join-Path $dest $Name
    $line="-batchmode -force-d3d11 -projectPath `"$root/pico-unity`" -executeMethod Koenji.Editor.$Method $Options -logFile `"$log`""
    $process=Start-Process -FilePath $Unity -ArgumentList $line -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if($process.ExitCode -or !(Select-String -LiteralPath $log -Pattern $Evidence)){throw "Check $log"}
    Write-Host "OK $Name"
}
foreach($phase in 'normal','still','overlap','early','resume','completed'){
    if($phase -notin 'resume','completed'){$env:V55_SESSION=[guid]::NewGuid().ToString('N')}
    $env:FIRST_PHASE=$phase
    Invoke-FirstTripEditor $phase 'FirstTripProof.Run' "^V55FIRST PASS $phase"
}
if($ScenesOnly){return}
$env:V55_SESSION=[guid]::NewGuid().ToString('N')
foreach($phase in 1..6){
    $end=if($phase%3){'^V55PROOF exit archived'}else{'^V55PROOF COLD ORDER PASS'}
    Invoke-FirstTripEditor "cold$phase" 'V55Proof.Run' $end "-v55phase $phase"
}
Invoke-FirstTripEditor 'play' 'V55Art.Regression' '^KOENJI PLAY OK'
Invoke-FirstTripEditor 'input' 'V55InputProof.Run' '^V55INPUT PASS'
foreach($tag in 'V55LESSON PASS 10','V55GESTURE PASS simulated only','V55WRIST PASS'){
    if(!(Select-String -LiteralPath "$dest/input.log" -Pattern "^$tag")){throw "Missing $tag"}
}
if($Build){
    Invoke-FirstTripEditor 'apk' 'KoenjiBuild.ApkFirstTrip' '^KOENJI ANDROID Succeeded.*errors=0' '-quit'
}
