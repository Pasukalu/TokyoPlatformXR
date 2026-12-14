[CmdletBinding()]
param([switch]$LeaveRunning)
$ErrorActionPreference='Continue'
$repo=(Resolve-Path "$PSScriptRoot/../..").Path
$log="$repo\logs\UNITY-XR"
$apk="$repo\builds\UNITY-XR\Koenji-XR.apk"
$pkg='com.pasukalu.tokyoplatform.xr'
$avd='Pico_Emulator_6_3'
$env:PICO_HOME='E:\XR-Dev\PICO'
$env:ANDROID_HOME='E:\XR-Dev\PICO\sdk\6.3\emulator\system-images'
$env:ANDROID_SDK_ROOT=$env:ANDROID_HOME
$env:ANDROID_AVD_HOME='C:\Users\admin\.pico\avd'
$adb="$env:ANDROID_HOME\platform-tools\adb.exe"
$env:Path="$env:ANDROID_HOME\platform-tools;$env:Path"
$env:JAVA_HOME='E:\XR-Dev\Memento-Android\Java\jdk-17.0.21.1+2'
$started=$false
$id=''
if(Test-Path "$repo\pico-unity\Temp\UnityLockfile"){throw '请等本项目的 Unity 批处理完全退出'}
if(Get-Process -Name 'qemu-system-x86_64','qemu-system-x86_64-headless','emulator' -ErrorAction SilentlyContinue){throw '保留已运行的模拟器，未替换前台。'}
$prov=Get-Content "$log\package.json" -Raw|ConvertFrom-Json
if($prov.package -ne $pkg -or $prov.sha256 -ne (Get-FileHash -LiteralPath $apk).Hash){throw 'APK 与本地验证记录不一致，请先运行 Tools/Inspect.py'}
$results=[ordered]@{avd=$avd; package=$pkg; apk=$prov.sha256; boot=$false; runtime=$false; installed=$false; ready=$false}
function Write-ProbeResult {
  $results|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$log\emulator-result.json" -Encoding utf8
}
function Get-GuestProperty([string]$Key) {return ((& $adb -s $id shell getprop $Key) -join '').Trim()}
try{
  $launcher=Start-Process -FilePath 'pwsh' -WindowStyle Hidden -PassThru -ArgumentList @('-NoProfile','-File',"$repo\tools\pico\start-emulator-nvidia.ps1",'-AvdName',$avd,'-LogDir',"$log\nvidia") -RedirectStandardOutput "$log\emu-start.txt" -RedirectStandardError "$log\emu-stderr.txt"
  for($i=0;$i -lt 65;$i++){
    Start-Sleep -Seconds 2
    if($launcher.HasExited){throw 'NVIDIA 启动脚本已退出，检查 emu-stderr.txt'}
    $devs=@(& $adb devices |Where-Object {$_ -match '^emulator-\d+\s+device$'})
    if(!$id -and $devs.Count -eq 1){
      $serial=($devs[0] -split '\s+')[0]
      if((& $adb -s $serial emu avd name|Select-Object -First 1).Trim() -eq $avd){$id=$serial;$started=$true}
    }
    if($id -and (Get-GuestProperty 'sys.boot_completed') -eq '1'){break}
  }
  if(!$id -or (Get-GuestProperty 'sys.boot_completed') -ne '1'){throw '未确认目标 AVD 完成引导，停止测试'}
  $results.boot=$true
  $results.abi=Get-GuestProperty 'ro.product.cpu.abilist'
  $results.bridge=Get-GuestProperty 'ro.dalvik.vm.native.bridge'
  $results.system=Get-GuestProperty 'ro.build.version.release'
  $results.api=Get-GuestProperty 'ro.build.version.sdk'
  Write-ProbeResult
  pico-cli emulator status --format json > "$log\emu-live.json"
  pico-cli device list --format json > "$log\emu-target.json"
  if((pico-cli shell getprop sys.boot_completed --device $id|Out-String).Trim() -notmatch '1'){throw 'CLI 未确认启动状态'}
  $results.runtime=$true
  if($results.abi.Split(',') -notcontains 'arm64-v8a'){
    $results.stopReason='系统 ABI 清单不含 arm64-v8a，不安装不兼容包。';return
  }
  & $adb -s $id shell am force-stop $pkg
  & $adb -s $id install -r -g $apk > "$log\install.txt" 2>&1
  if($LASTEXITCODE -ne 0){throw 'adb install -r -g 失败，见 install.txt'}
  & $adb -s $id shell pm grant $pkg com.picovr.permission.HAND_TRACKING
  $results.installed=$true
  $begin=(& $adb -s $id shell 'date +%s').Trim()
  & $adb -s $id logcat -c
  pico-cli app launch $pkg --device $id --format json > "$log\launch.json"
  if($LASTEXITCODE -ne 0){throw '启动失败，见 launch.json'}
  for($i=0;$i -lt 45;$i++){
    Start-Sleep -Seconds 3
    $procId=((& $adb -s $id shell pidof $pkg) -join '').Trim()
    if($procId -notmatch '^\d+$'){if($i -gt 4){break};continue}
    $lines=& $adb -s $id logcat -d --pid=$procId -t 900
    if($lines -match 'KOENJI READY'){
      $results.ready=$true
      $lines|Select-String -Pattern 'KOENJI |AndroidRuntime|FATAL|NullReferenceException|Unable to initialize|XRDisplaySubsystem|PXR_Loader'|ForEach-Object Line|Set-Content "$log\game.log"
      Start-Sleep -Seconds 6
      pico-cli capture screenshot --replace --device $id --out "$repo\builds\UNITY-XR\emulator.png" > "$log\capture.txt"
      pico-cli capture screenshot --replace --spatial --size 1920x1080 --device $id --out "$repo\builds\UNITY-XR\emulator-spatial.png" >> "$log\capture.txt" 2>&1
      break
    }
  }
  & $adb -s $id logcat -d -T "$begin.000" | Select-String 'com\.pasukalu\.tokyoplatform\.xr|KOENJI |libPxrPlatform|PXR_Loader|Unity' |ForEach-Object Line|Select-Object -Last 150 | Set-Content "$log\launch.log"
  if(!$results.ready){$results.stopReason='未观察到 KOENJI READY，检查启动日志。'}
}
catch{$results.stopReason=$_.Exception.Message;throw}
finally{
  Write-ProbeResult
  if($started -and !$LeaveRunning){
    pico-cli emulator stop --avd $avd --adb-device $id --yes --format json > "$log\emu-stop.json"
    if($LASTEXITCODE -ne 0 -and ((& $adb -s $id emu avd name|Select-Object -First 1) -eq $avd)){& $adb -s $id emu kill}
  }
  $results|ConvertTo-Json -Depth 4
}
