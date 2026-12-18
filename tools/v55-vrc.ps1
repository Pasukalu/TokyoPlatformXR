#Requires -Version 7
# No default build. Validate an existing receipt or explicitly export to a new directory.
[CmdletBinding(SupportsShouldProcess,DefaultParameterSetName='Check')]
param(
    [Parameter(ParameterSetName='Check',Mandatory)][string]$Result,
    [Parameter(ParameterSetName='Check',Mandatory)][string]$Artifact,
    [Parameter(ParameterSetName='Export',Mandatory)][switch]$Export,
    [Parameter(ParameterSetName='Export')][string]$Unity='D:/Program Files/Unity 2022.3.22f1c1/Editor/Unity.exe',
    [string]$ExpectedHash
)
$ErrorActionPreference='Stop'
$scene='Assets/Tide/TideCandidate.unity'
if($PSCmdlet.ParameterSetName -eq 'Export'){
    if(!$Export){throw 'Explicit -Export required'}
    $root=(Resolve-Path "$PSScriptRoot/..").Path
    $project="$root/research/ASTRA-02-worktree/vrc-world-test"
    if(!(Test-Path -LiteralPath "$project/$scene") -or !(Test-Path -LiteralPath $Unity)){throw 'Missing project or editor'}
    if(Test-Path "$project/Temp/UnityLockfile"){throw 'Project in use'}
    $dest="$root/builds/V5-VRC/candidates/$(Get-Date -Format 'yyyyMMdd-HHmmss-fff')"
    $Artifact="$dest/TokyoPlatform-V5.5.vrcw"
    $Result="$dest/result.log"
    if(!$PSCmdlet.ShouldProcess($Artifact,'Export local TideCandidate')){return}
    New-Item -ItemType Directory -Path $dest | Out-Null
    $argsLine='-batchmode -force-d3d11 -projectPath "{0}" -executeMethod TideBuild.Run -tideScene "{1}" -astraOut "{2}" -astraLog "{3}" -logFile "{4}"' -f $project,$scene,$Artifact,$Result,"$dest/editor.log"
    $proc=Start-Process -FilePath $Unity -ArgumentList $argsLine -PassThru -WindowStyle Hidden
    $proc.WaitForExit()
    if($proc.ExitCode){throw "Unity exit $($proc.ExitCode). See $dest/editor.log"}
}
$file=Get-Item -LiteralPath $Artifact
$log=Get-Content -LiteralPath $Result
if(!$file.Length -or $file.Extension -ne '.vrcw' -or ($log -match 'COPY FAILED') -or
   !($log -match 'RunExportSceneResource=True') -or !($log -match 'EXIT 0 ') -or
   @($log -match 'build start scene=').Count -ne 1 -or !($log -match ('scene='+[regex]::Escape($scene)+'$'))){
    throw 'Unconfirmed scene, copy or exit status'
}
$copies=@($log -match '^COPIED ')
if($copies.Count -ne 1 -or $copies[0] -notmatch '^COPIED (.+) (\d+) bytes$' -or
   [IO.Path]::GetFullPath($Matches[1]) -ne $file.FullName -or [long]$Matches[2] -ne $file.Length){
    throw 'Artifact path or length does not match receipt'
}
$sha=(Get-FileHash -LiteralPath $file.FullName).Hash
if($ExpectedHash -and $sha -ne $ExpectedHash){throw 'Unexpected SHA-256'}
[pscustomobject]@{Scene=$scene; File=$file.Name; Bytes=$file.Length; SHA256=$sha; ExpectedHashChecked=[bool]$ExpectedHash}
