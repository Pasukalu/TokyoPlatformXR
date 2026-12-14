<#
.SYNOPSIS
    以进程级 NVIDIA 独显 Vulkan ICD 启动 PICO 官方模拟器（RTX 5080 原生渲染路径）。
.DESCRIPTION
    对应 WP-06E-R2。基于 WP-06E 已验证的官方启动参数，将渲染设备显式绑定到 NVIDIA
    独立显卡，同时保持与 AMD 备用脚本 (start-emulator-amd.ps1) 相同的安全防护：
    - 启动前检测已有活跃模拟器进程，绝不删除运行中进程持有的 AVD 锁文件。
    - 处理 ADB 冲突前先检测现有 ADB 连接；存在物理设备时绝不无条件 kill-server。
    - 自动定位 NVIDIA Vulkan ICD（按 nvoglv64.dll 文件版本取最新，兼容多版本 DriverStore 残留）。
    - 仅在当前子进程作用域内设置 VK_DRIVER_FILES / VK_ICD_FILENAMES，不修改全局环境变量或注册表。
    - 官方推荐参数：-gpu angle_indirect；不改变 AVD、不重建用户数据。
    - 自动保存模拟器完整日志与本次 GPU/驱动快照到 LogDir。
    注意：若 NVIDIA 路径出现三维黑屏，本脚本仅证明"能以 NVIDIA 启动"，不代表渲染正常；
    是否可用必须以实际截图与 logcat 证据判定（见 reports/WP-06E-R2-report.md）。
#>
[CmdletBinding()]
param(
    [string]$AvdName = "Pico_Emulator_6_3",
    [string]$PicoSdkRoot = "E:\XR-Dev\PICO\sdk",
    [string]$AvdHome = "C:\Users\admin\.pico\avd",
    [string]$LogDir = "E:\TokyoPlatformXR\logs\pico-nvidia",
    [string]$FeatureFlags = "GuestAngle,GuestUsesAngle,VulkanNativeSwapchain",
    [switch]$ForceRestartAdb,
    [switch]$DisableThirdPartyVulkanLayers
)

$ErrorActionPreference = "Stop"

# 1. 安全检查：确认没有正在运行的模拟器实例，防止破坏活跃锁
$activeEmu = @(Get-Process -Name "qemu-system-x86_64", "emulator" -ErrorAction SilentlyContinue)
if ($activeEmu.Count -gt 0) {
    $pids = ($activeEmu | ForEach-Object { "$($_.ProcessName)($($_.Id))" }) -join ", "
    throw "检测到已有正在运行的模拟器进程：$pids。为防止破坏活跃 AVD 锁，已中止启动；请先通过 pico-cli emulator stop 关闭现有实例。"
}

# 2. 定位 NVIDIA Vulkan ICD：DriverStore 中可能存在多个历史版本，按 nvoglv64.dll 文件版本取最新
$nvCandidates = @(
    Get-ChildItem -Path "C:\Windows\System32\DriverStore\FileRepository" -Recurse -Filter "nv-vk64.json" -ErrorAction SilentlyContinue |
        ForEach-Object {
            $dll = Join-Path $_.DirectoryName "nvoglv64.dll"
            $ver = $null
            if (Test-Path -LiteralPath $dll) { $ver = (Get-Item -LiteralPath $dll).VersionInfo.FileVersion }
            [pscustomobject]@{ Json = $_.FullName; Dll = $dll; DllVersion = $ver; LastWrite = $_.LastWriteTime }
        } |
        Where-Object { $_.DllVersion } |
        Sort-Object -Property @{ Expression = { try { [version]($_.DllVersion -replace '[^0-9\.]', '') } catch { [version]'0.0.0.0' } }; Descending = $true }
)
if ($nvCandidates.Count -eq 0) {
    throw "未在 DriverStore 中找到有效的 nv-vk64.json / nvoglv64.dll，请确认 NVIDIA 驱动已正确安装。"
}
$nvIcd = $nvCandidates[0].Json

$nvDriver = (nvidia-smi --query-gpu=driver_version --format=csv,noheader 2>$null | Select-Object -First 1)
if (-not $nvDriver) { $nvDriver = "unknown" }

# 3. 校验官方模拟器、系统镜像与 AVD 路径
$emuExe = Join-Path $PicoSdkRoot "6.3\emulator\emulator.exe"
$emuSysImages = Join-Path $PicoSdkRoot "6.3\emulator\system-images"
$emuSysDir = Join-Path $emuSysImages "system-images"
$emuAdb = Join-Path $emuSysImages "platform-tools\adb.exe"
$avdDir = Join-Path $AvdHome "$AvdName.avd"
$avdIni = Join-Path $AvdHome "$AvdName.ini"

foreach ($req in @($emuExe, $emuSysDir, $emuAdb, $avdDir, $avdIni)) {
    if (-not (Test-Path -LiteralPath $req)) {
        throw "缺少必要路径：$req"
    }
}

# 4. 准备日志目录
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$ts = Get-Date -Format "yyyyMMdd-HHmmss"
$logFile = Join-Path $LogDir "emulator-nvidia-$ts.log"
$metaFile = Join-Path $LogDir "emulator-nvidia-$ts.meta.json"

Write-Host "[PICO-NVIDIA] NVIDIA 驱动    : $nvDriver"
Write-Host "[PICO-NVIDIA] nvoglv64 版本  : $($nvCandidates[0].DllVersion)"
Write-Host "[PICO-NVIDIA] NVIDIA ICD     : $nvIcd"
Write-Host "[PICO-NVIDIA] Emulator ADB   : $emuAdb"
Write-Host "[PICO-NVIDIA] AVD            : $avdDir"
Write-Host "[PICO-NVIDIA] Log File       : $logFile"

# 5. 安全检测现有 ADB 连接：若检测到物理 Android/PICO 设备在线，不无条件中断
$runningAdb = @(Get-Process -Name "adb" -ErrorAction SilentlyContinue)
$shouldKillAdb = $false
if ($runningAdb.Count -gt 0) {
    $sysAdb = Get-Command adb -ErrorAction SilentlyContinue
    $probeExe = if ($sysAdb) { $sysAdb.Source } else { $emuAdb }
    $devOut = @(& $probeExe devices 2>&1 | Out-String) -split "`r?`n"
    $physicalDevs = @($devOut | Where-Object { $_ -match '^\S+\s+(device|unauthorized|offline)\b' -and $_ -notmatch '^emulator-\d+' })
    if ($physicalDevs.Count -gt 0 -and -not $ForceRestartAdb) {
        Write-Warning "[PICO-NVIDIA] 检测到现有物理调试设备连接：$($physicalDevs -join '; ')。按安全规范不自动执行 adb kill-server；如需强制切换至模拟器自带 ADB 34.0.5，请先断开物理设备或显式传入 -ForceRestartAdb。"
    } else {
        $nonEmuAdb = @($runningAdb | Where-Object { $_.Path -and ($_.Path -ne $emuAdb) })
        if ($nonEmuAdb.Count -gt 0 -or $ForceRestartAdb) { $shouldKillAdb = $true }
    }
}
if ($shouldKillAdb) {
    Write-Host "[PICO-NVIDIA] 无物理设备占用，切换至模拟器自带 ADB 34.0.5..."
    & $emuAdb kill-server 2>&1 | Out-Null
}
& $emuAdb version

# 6. 已确认无活跃模拟器进程后，才安全清理残留过期锁文件
$staleLocks = @((Join-Path $avdDir "multiinstance.lock"), (Join-Path $avdDir "hardware-qemu.ini.lock")) |
    Where-Object { Test-Path -LiteralPath $_ }
if ($staleLocks.Count -gt 0) {
    Write-Host "[PICO-NVIDIA] 清理已确认无活跃进程持有的残留锁：$($staleLocks -join ', ')"
    Remove-Item $staleLocks -Recurse -Force -ErrorAction SilentlyContinue
}

# 7. 仅在本进程/子进程内注入环境变量（退出后自动失效，不影响系统/Unity/VRChat）
$env:VK_DRIVER_FILES = $nvIcd
$env:VK_ICD_FILENAMES = $nvIcd
$env:ANDROID_AVD_HOME = $AvdHome
$env:ANDROID_SDK_ROOT = $emuSysImages
$env:PATH = "$(Split-Path $emuAdb -Parent);$env:PATH"
if ($DisableThirdPartyVulkanLayers) {
    $env:VK_LOADER_LAYERS_DISABLE = "VK_LAYER_OBS_HOOK,VK_LAYER_GAMEPP,VK_LAYER_EOS_Overlay,VK_LAYER_VALVE_steam_overlay,VK_LAYER_VALVE_steam_fossilize,VK_LAYER_ROCKSTAR_GAMES_social_club,VK_LAYER_NV_present"
    Write-Host "[PICO-NVIDIA] 已进程级禁用第三方 Vulkan 注入层（可逆）"
}

# 8. 记录 GPU/驱动快照（用于报告证据）
$meta = [ordered]@{
    timestamp        = (Get-Date).ToString("o")
    nvidiaDriver     = $nvDriver
    nvidiaIcd        = $nvIcd
    nvoglv64Version  = $nvCandidates[0].DllVersion
    avdName          = $AvdName
    avdDir           = $avdDir
    emulatorExe      = $emuExe
    gpuMode          = "angle_indirect"
    featureFlags     = $FeatureFlags
    envVK_DRIVER_FILES = $env:VK_DRIVER_FILES
    logFile          = $logFile
}
$meta | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $metaFile -Encoding utf8

# 9. 以官方参数启动（阻塞至模拟器退出；输出同时写日志）
Write-Host "[PICO-NVIDIA] Launching $AvdName with -gpu angle_indirect ..."
& $emuExe -feature $FeatureFlags -allow-host-audio -writable-system -avd $AvdName -gpu angle_indirect -sysdir $emuSysDir *>&1 |
    Tee-Object -FilePath $logFile

# 10. 退出后给出实际渲染设备摘要（便于脚本化验收）
$sel = Select-String -Path $logFile -Pattern 'Selecting Vulkan device:.*' -ErrorAction SilentlyContinue |
    Select-Object -Last 1 -ExpandProperty Line
Write-Host "[PICO-NVIDIA] 实际渲染设备记录: $sel"
if ($sel -and $sel -notmatch 'NVIDIA') {
    Write-Warning "[PICO-NVIDIA] 警告：日志中的 Vulkan 设备不是 NVIDIA，请检查 VK_DRIVER_FILES 是否被外部覆盖。"
}
