<#
.SYNOPSIS
    以进程级 AMD 核显 Vulkan ICD 启动 PICO Spatial Editor 6.3.8 与 XBird-MCP（低负载开发与功能诊断专用）。
.DESCRIPTION
    复现 WP-06E 已验证方案，并具备 WP-06B-2 安全防护：
    - 启动前检测是否已有活跃 Spatial Editor 进程，避免误触锁冲突。
    - 自动定位系统真实 AMD Vulkan ICD (amd-vulkan64.json)。
    - 仅在当前子进程作用域内设置 VK_DRIVER_FILES / VK_ICD_FILENAMES，不修改任何全局环境变量或注册表。
    - 复用现有 PICO CLI 与 Spatial Editor 6.3.8，支持 --headless / --no-headless 与日志落盘。
    - 不影响 Unity、VRChat 及其他 NVIDIA 应用。
    注意：AMD 核显不满足 PICO 官方推荐 GPU 规格，仅用于低负载开发与功能测试，不代表正式画质与性能验收。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ProjectPath,
    [switch]$CreateProject,
    [string]$ProjectName = "TokyoPlatformXR",
    [switch]$Gui,
    [int]$WaitTimeout = 45,
    [string]$LogDir = "E:\TokyoPlatformXR\logs\pico-amd"
)

$ErrorActionPreference = "Stop"

# 1. 检测是否已有运行中的 Spatial Editor 进程
$activeEditor = @(Get-Process -Name "Spatial Editor" -ErrorAction SilentlyContinue)
if ($activeEditor.Count -gt 0) {
    $pids = ($activeEditor | ForEach-Object { $_.Id }) -join ", "
    Write-Warning "[PICO-AMD] 检测到已有运行中的 Spatial Editor 进程（PID: $pids），请确认是否需先执行 pico-cli editor stop。"
}

# 2. 自动确认真实 AMD Vulkan ICD 文件路径
$amdIcd = Get-ChildItem -Path "C:\Windows\System32\DriverStore\FileRepository" -Recurse -Filter "amd-vulkan64.json" -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $amdIcd -or -not (Test-Path -LiteralPath $amdIcd)) {
    throw "未在 DriverStore 中找到有效的 amd-vulkan64.json，请确认 AMD 核显驱动已启用。"
}

# 3. 定位 PICO CLI
$picoCli = "C:\Users\admin\AppData\Local\Programs\PicoCLI\pico-cli.cmd"
if (-not (Test-Path -LiteralPath $picoCli)) {
    $cmd = Get-Command pico-cli -ErrorAction SilentlyContinue
    if ($cmd) { $picoCli = $cmd.Source } else { throw "未找到 pico-cli，请确认 PICO CLI 已安装。" }
}

# 4. 准备日志目录
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$ts = Get-Date -Format "yyyyMMdd-HHmmss"
$logFile = Join-Path $LogDir "editor-amd-$ts.log"

# 5. 仅在当前进程内注入环境变量（退出后自动失效，不影响系统/Unity/VRChat）
$env:VK_DRIVER_FILES = $amdIcd
$env:VK_ICD_FILENAMES = $amdIcd

$argsList = @("editor", "start")
if ($CreateProject) {
    $argsList += @("--create-project", $ProjectPath, "--project-name", $ProjectName)
} else {
    $argsList += @("--project", $ProjectPath)
}
if ($Gui) {
    $argsList += "--no-headless"
} else {
    $argsList += "--headless"
}
$argsList += @("--wait-timeout", "$WaitTimeout", "--log-file", $logFile)

Write-Host "[PICO-AMD] AMD Vulkan ICD : $amdIcd"
Write-Host "[PICO-AMD] Log File       : $logFile"
Write-Host "[PICO-AMD] Command        : $picoCli $($argsList -join ' ')"
& $picoCli @argsList
