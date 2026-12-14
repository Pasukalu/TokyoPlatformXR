<#
.SYNOPSIS
    以进程级 NVIDIA 独显 Vulkan ICD 启动 PICO Spatial Editor 6.3.8 与 XBird-MCP（RTX 5080 原生渲染路径）。
.DESCRIPTION
    对应 WP-06E-R2。与 AMD 备用脚本 (start-editor-amd.ps1) 保持相同的安全防护，
    并将渲染设备显式绑定到 NVIDIA 独立显卡：
    - 启动前检测是否已有活跃 Spatial Editor 进程，避免误触单实例锁冲突。
    - 自动定位 NVIDIA Vulkan ICD（按 nvoglv64.dll 文件版本取最新）。
    - 仅在当前子进程作用域内设置 VK_DRIVER_FILES / VK_ICD_FILENAMES，不修改任何全局环境变量或注册表。
    - 复用现有 PICO CLI 与 Spatial Editor 6.3.8；支持 -Gui 显示三维视口（--no-headless）。
    - 自动保存编辑器与 MCP 日志到 LogDir。
.PARAMETER Gui
    切换为 --no-headless：显示 Spatial Editor 主窗口与三维视口（用于人工核验视口渲染）。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ProjectPath,
    [switch]$CreateProject,
    [string]$ProjectName = "TokyoPlatformXR",
    [switch]$Gui,
    [int]$WaitTimeout = 60,
    [string]$LogDir = "E:\TokyoPlatformXR\logs\pico-nvidia"
)

$ErrorActionPreference = "Stop"

# 1. 检测是否已有运行中的 Spatial Editor 进程（单实例/端口锁）
$activeEditor = @(Get-Process -Name "Spatial Editor" -ErrorAction SilentlyContinue)
if ($activeEditor.Count -gt 0) {
    $pids = ($activeEditor | ForEach-Object { $_.Id }) -join ", "
    Write-Warning "[PICO-EDITOR-NVIDIA] 检测到已有运行中的 Spatial Editor 进程（PID: $pids），请确认是否需先执行 pico-cli editor stop。"
}

# 2. 定位 NVIDIA Vulkan ICD（多版本 DriverStore 中按 nvoglv64.dll 版本取最新）
$nvCandidates = @(
    Get-ChildItem -Path "C:\Windows\System32\DriverStore\FileRepository" -Recurse -Filter "nv-vk64.json" -ErrorAction SilentlyContinue |
        ForEach-Object {
            $dll = Join-Path $_.DirectoryName "nvoglv64.dll"
            $ver = $null
            if (Test-Path -LiteralPath $dll) { $ver = (Get-Item -LiteralPath $dll).VersionInfo.FileVersion }
            [pscustomobject]@{ Json = $_.FullName; DllVersion = $ver }
        } |
        Where-Object { $_.DllVersion } |
        Sort-Object -Property @{ Expression = { try { [version]($_.DllVersion -replace '[^0-9\.]', '') } catch { [version]'0.0.0.0' } }; Descending = $true }
)
if ($nvCandidates.Count -eq 0) {
    throw "未在 DriverStore 中找到有效的 nv-vk64.json / nvoglv64.dll，请确认 NVIDIA 驱动已正确安装。"
}
$nvIcd = $nvCandidates[0].Json

# 3. 定位 PICO CLI
$picoCli = "C:\Users\admin\AppData\Local\Programs\PicoCLI\pico-cli.cmd"
if (-not (Test-Path -LiteralPath $picoCli)) {
    $cmd = Get-Command pico-cli -ErrorAction SilentlyContinue
    if ($cmd) { $picoCli = $cmd.Source } else { throw "未找到 pico-cli，请确认 PICO CLI 已安装。" }
}

# 4. 校验工程路径（使用已有工程时必须存在，避免误建空目录）
if (-not $CreateProject) {
    if (-not (Test-Path -LiteralPath $ProjectPath)) {
        throw "工程路径不存在：$ProjectPath。如需新建请显式传入 -CreateProject。"
    }
}

# 5. 准备日志目录
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$ts = Get-Date -Format "yyyyMMdd-HHmmss"
$logFile = Join-Path $LogDir "editor-nvidia-$ts.log"

# 6. 仅在本进程/子进程内注入环境变量（退出后自动失效，不影响 Unity/VRChat/其他 NVIDIA 应用）
$env:VK_DRIVER_FILES = $nvIcd
$env:VK_ICD_FILENAMES = $nvIcd

$argsList = @("editor", "start")
if ($CreateProject) {
    $argsList += @("--create-project", $ProjectPath, "--project-name", $ProjectName)
} else {
    $argsList += @("--project", $ProjectPath)
}
if ($Gui) { $argsList += "--no-headless" } else { $argsList += "--headless" }
$argsList += @("--wait-timeout", "$WaitTimeout", "--log-file", $logFile)

Write-Host "[PICO-EDITOR-NVIDIA] nvoglv64 版本 : $($nvCandidates[0].DllVersion)"
Write-Host "[PICO-EDITOR-NVIDIA] NVIDIA ICD     : $nvIcd"
Write-Host "[PICO-EDITOR-NVIDIA] Log File       : $logFile"
Write-Host "[PICO-EDITOR-NVIDIA] Command        : $picoCli $($argsList -join ' ')"
& $picoCli @argsList
