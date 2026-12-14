[CmdletBinding()]
param([ValidateSet('Assemble','Wire','Play','Apk','Export')][string]$Step='Play',[ValidatePattern('^[a-z0-9-]+$')][string]$Tag='run',
      [string]$Method='',[switch]$KeepAlive)
$ErrorActionPreference='Stop'
$here = (Resolve-Path "$PSScriptRoot/..").Path
$repo = (Resolve-Path "$here/..").Path
$logs = "$repo\logs\UNITY-XR"
[void][IO.Directory]::CreateDirectory($logs)
$unity='E:\Program Files\Unity 6000.3.25f1\Editor\Unity.exe'
$env:PICO_HOME='E:\XR-Dev\PICO'
$env:GRADLE_USER_HOME='E:\XR-Dev\gradle'
$env:JAVA_HOME='E:\XR-Dev\Memento-Android\Java\jdk-17.0.21.1+2'
$env:ANDROID_HOME='E:\XR-Dev\Memento-Android\SDK'
$env:ANDROID_SDK_ROOT=$env:ANDROID_HOME
$env:ANDROID_NDK_ROOT="$env:ANDROID_HOME\ndk\27.2.12479018"
$env:Path="$env:JAVA_HOME\bin;$env:Path"
$entry=@{Assemble='StationAssembly.Assemble';Wire='KoenjiBuild.Wire';Play='PlayCheck.Start';Apk='KoenjiBuild.Apk';Export='KoenjiBuild.Export'}
$log="$logs\$Tag-$(if($Method){'Method'}else{$Step}).log"
$method = if($Method){$Method}else{"Koenji.Editor."+$entry[$Step]}
$params=@('-batchmode','-force-d3d11','-buildTarget','Android','-projectPath',$here,'-logFile',$log,'-executeMethod',$method)
if(!$KeepAlive -and ($Method -or $Step -ne 'Play')){$params+='-quit'}
$job=Start-Process -WindowStyle Hidden -PassThru -FilePath $unity -ArgumentList $params
while(!$job.HasExited){ Start-Sleep -Seconds 2 }
Select-String -LiteralPath $log -Pattern '^KOENJI |error CS|Shader error|BuildFailedException|^Exception:'|Select-Object -Last 14 -ExpandProperty Line
if($job.ExitCode -ne 0){throw "Unity $Step 失败 ($($job.ExitCode))，日志 $log"}
if($Step -eq 'Play' -and !$Method -and !(Select-String -LiteralPath $log -Pattern '^KOENJI PLAY OK' -Quiet)){throw "未完成播放验证。见 $log"}
