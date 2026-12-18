#Requires -Version 7
param([string]$Unity='E:/Program Files/Unity 6000.3.25f1/Editor/Unity.exe',
      [switch]$Build,[switch]$InputOnly,[switch]$Grove)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$dest=Join-Path $root ('logs/V55/run-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $dest | Out-Null
$env:V55_SESSION=[guid]::NewGuid().ToString('N')
function Invoke-StationEditor([string]$Name,[string]$Method,[string]$Options,[string]$Evidence){
    $log=Join-Path $dest "$Name.log"
    $line="-batchmode -force-d3d11 -projectPath `"$root/pico-unity`" -executeMethod Koenji.Editor.$Method $Options -logFile `"$log`""
    $process=Start-Process -FilePath $Unity -ArgumentList $line -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if($process.ExitCode -or !(Select-String -LiteralPath $log -Pattern $Evidence)) {throw "Check $log"}
    Write-Host "OK $Name"
}
if(!$InputOnly) {
    foreach($phase in 1..6) {
        $end=if($phase%3) {'^V55PROOF exit archived'} else {'^V55PROOF COLD ORDER PASS'}
        Invoke-StationEditor "cold$phase" 'V55Proof.Run' "-v55phase $phase" $end
    }
    Invoke-StationEditor 'play' 'V55Art.Regression' '' '^KOENJI PLAY OK'
}
Invoke-StationEditor 'input' 'V55InputProof.Run' '' '^V55INPUT PASS'
if(!(Select-String -LiteralPath "$dest/input.log" -Pattern '^V55LESSON PASS 10') -or
   !(Select-String -LiteralPath "$dest/input.log" -Pattern '^V55GESTURE PASS simulated only')){ throw 'Incomplete hand proof' }
if($Build){
    Invoke-StationEditor 'art' 'V55Art.Prepare' '-quit' '^V55ART final'
    Invoke-StationEditor 'bake' 'V55Art.BakeTrees' '-quit' '^V55GROVE near='
    Invoke-StationEditor 'apk' 'KoenjiBuild.ApkV55' '-quit' '^KOENJI ANDROID Succeeded.*errors=0'
}
if($Grove) {
    Invoke-StationEditor 'grove' 'V55Art.Grove' '' '^KOENJI PLAY OK'
    if(!(Select-String -LiteralPath "$dest/grove.log" -Pattern '^GROVE ready ')){throw 'Grove did not load'}
}
