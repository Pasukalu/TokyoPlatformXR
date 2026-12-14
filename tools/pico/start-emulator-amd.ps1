<#
.SYNOPSIS
    以进程级 AMD 核显 Vulkan ICD 启动 PICO 官方模拟器（低负载开发与功能诊断专用）。
.DESCRIPTION
    复现 WP-06E 已验证方案，并具备 WP-06B-2 安全防护：
    - 启动前检测是否已有活跃模拟器进程，绝不删除运行中进程持有的 AVD 锁文件。
    - 处理 ADB 冲突前先检测现有 ADB 连接，若存在非模拟器物理设备（如真机调试）则绝不无条件 kill-server。
    - 自动定位系统真实 AMD Vulkan ICD (amd-vulkan64.json)。
    - 仅在当前子进程作用域内设置 VK_DRIVER_FILES / VK_ICD_FILENAMES，不修改全局环境变量或注册表。
    - 不影响 Unity、VRChat 及其他 NVIDIA 应用。
    注意：AMD 核显不满足 PICO 官方推荐 GPU 规格，仅用于低负载开发与功能测试，不代表正式画质与性能验收。
#>
[CmdletBinding()]
param(
    [string]$AvdName = "Pico_Emulator_6_3",
    [string]$PicoSdkRoot = "E:\XR-Dev\PICO\sdk",
    [string]$AvdHome = "C:\Users\admin\.pico\avd",
    [string]$LogDir = "E:\TokyoPlatformXR\logs\pico-amd",
    [switch]$ForceRestartAdb
)

$ErrorActionPreference = "Stop"

# 1. 安全检查：确认没有正在运行的模拟器实例，防止破坏活跃锁
$activeEmu = @(Get-Process -Name "qemu-system-x86_64", "emulator" -ErrorAction SilentlyContinue)
if ($activeEmu.Count -gt 0) {
    $pids = ($activeEmu | ForEach-Object { "$($_.ProcessName)($($_.Id))" }) -join ", "
    throw "检测到已有正在运行的模拟器进程：$pids。为防止破坏活跃 AVD 锁，已中止启动；请先通过 pico-cli emulator stop 关闭现有实例。"
}

# 2. 自动确认真实 AMD Vulkan ICD 文件路径
$amdIcd = Get-ChildItem -Path "C:\Windows\System32\DriverStore\FileRepository" -Recurse -Filter "amd-vulkan64.json" -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $amdIcd -or -not (Test-Path -LiteralPath $amdIcd)) {
    throw "未在 DriverStore 中找到有效的 amd-vulkan64.json，请确认 AMD 核显驱动已启用。"
}

# 3. 校验现有官方模拟器与 AVD 路径
$emuExe = Join-Path $PicoSdkRoot "6.3\emulator\emulator.exe"
$emuSysImages = Join-Path $PicoSdkRoot "6.3\emulator\system-images"
$emuSysDir = Join-Path $emuSysImages "system-images"
$emuAdb = Join-Path $emuSysImages "platform-tools\adb.exe"
$avdDir = Join-Path $AvdHome "$AvdName.avd"

foreach ($req in @($emuExe, $emuSysDir, $emuAdb, $avdDir)) {
    if (-not (Test-Path -LiteralPath $req)) {
        throw "缺少必要路径：$req"
    }
}

# 4. 准备日志目录
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$ts = Get-Date -Format "yyyyMMdd-HHmmss"
$logFile = Join-Path $LogDir "emulator-amd-$ts.log"

# 5. 安全检测现有 ADB 连接：若检测到物理 Android/PICO 设备在线，不无条件中断
Write-Host "[PICO-AMD] AMD Vulkan ICD : $amdIcd"
Write-Host "[PICO-AMD] Emulator ADB   : $emuAdb"
$runningAdb = @(Get-Process -Name "adb" -ErrorAction SilentlyContinue)
$shouldKillAdb = $false
if ($runningAdb.Count -gt 0) {
    # 先尝试查询现有设备列表（优先用系统 PATH adb 避免触发版本不匹配自动重启）
    $sysAdb = Get-Command adb -ErrorAction SilentlyContinue
    $probeExe = if ($sysAdb) { $sysAdb.Source } else { $emuAdb }
    $devOut = @(& $probeExe devices 2>&1 | Out-String) -split "`r?`n"
    $physicalDevs = @($devOut | Where-Object { $_ -match '^\S+\s+(device|unauthorized|offline)\b' -and $_ -notmatch '^emulator-\d+' })
    if ($physicalDevs.Count -gt 0 -and -not $ForceRestartAdb) {
        Write-Warning "[PICO-AMD] 检测到现有物理调试设备连接：$($physicalDevs -join '; ')。按安全规范不自动执行 adb kill-server；如需强制切换至模拟器自带 ADB 34.0.5，请先断开物理设备或显式传入 -ForceRestartAdb。"
    } else {
        # 检查是否与模拟器自带 ADB 34.0.5 路径一致
        $nonEmuAdb = @($runningAdb | Where-Object { $_.Path -and ($_.Path -ne $emuAdb) })
        if ($nonEmuAdb.Count -gt 0 -or $ForceRestartAdb) {
            $shouldKillAdb = $true
        }
    }
}
if ($shouldKillAdb) {
    Write-Host "[PICO-AMD] 无物理设备占用，切换至模拟器自带 ADB 34.0.5..."
    & $emuAdb kill-server 2>&1 | Out-Null
}
& $emuAdb version

# 6. 已确认无活跃模拟器进程后，才安全清理残留过期锁文件
$staleLocks = @((Join-Path $avdDir "multiinstance.lock"), (Join-Path $avdDir "hardware-qemu.ini.lock")) |
    Where-Object { Test-Path -LiteralPath $_ }
if ($staleLocks.Count -gt 0) {
    Write-Host "[PICO-AMD] 清理已确认无活跃进程持有的残留锁：$($staleLocks -join ', ')"
    Remove-Item $staleLocks -Recurse -Force -ErrorAction SilentlyContinue
}

# 7. 仅在当前进程内注入环境变量（退出后自动失效，不影响系统/Unity/VRChat）
$env:VK_DRIVER_FILES = $amdIcd
$env:VK_ICD_FILENAMES = $amdIcd
$env:ANDROID_AVD_HOME = $AvdHome
$env:ANDROID_SDK_ROOT = $emuSysImages
$env:PATH = "$(Split-Path $emuAdb -Parent);$env:PATH"

Write-Host "[PICO-AMD] Launching $AvdName with -gpu angle_indirect (log: $logFile)"
& $emuExe -allow-host-audio -writable-system -avd $AvdName -gpu angle_indirect -sysdir $emuSysDir *>&1 | Tee-Object -FilePath $logFile
