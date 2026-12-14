#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
WP-05 验收资料打包器（只读采集，不修改任何原始产物）

输入 : E:\\TokyoPlatformXR 下 WP-05 相关产物
输出 : E:\\TokyoPlatformXR\\reports\\WP-05-review-bundle.zip
       （若超过 100 MB，则渲染 PNG 单独打包为 WP-05-renders.zip）
       + WP-05-review-bundle.zip.sha256
       + WP-05-review-bundle.verify.json

行为：
  - 保留相对目录结构（相对 E:\\TokyoPlatformXR）
  - 按 SHA256 去重（零字节文件不参与去重）
  - 生成 MANIFEST.json / FILE-LIST.md / BUNDLE-README.md
  - 打包后做完整性验证：CRC 全量校验 + 逐条目 SHA256 复算比对
  - 不删除、不移动、不改写任何原始文件
"""

import difflib
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import zipfile
from datetime import datetime
from pathlib import Path

ROOT = Path(r"E:\TokyoPlatformXR")
REPORTS = ROOT / "reports"
OUT_ZIP = REPORTS / "WP-05-review-bundle.zip"
OUT_RENDERS = REPORTS / "WP-05-renders.zip"
KIT = ROOT / "tools" / "wp05-bundle-kit"
STAGING = KIT / "_staging"

SIZE_LIMIT = 100_000_000          # 100 MB（十进制，取较严口径）
GENERATED_RESERVE = 1_000_000     # 为包内生成文件预留的字节数
UPSTREAM_SHA = "77e10dba6e52ea762614c1d0130e032cb2667e5c"
STORED_EXT = {".png", ".jpg", ".jpeg", ".webp", ".gif"}

# --------------------------------------------------------------------------
# 采集规格：(category, group, [相对路径或通配])
#   group = "main"    主包
#   group = "renders" 原始渲染 PNG（超限时拆分到 WP-05-renders.zip）
# --------------------------------------------------------------------------
SPEC = [
    ("01-core-docs", "main", [
        "AGENTS.md",
        "STATUS.md",
        "reports/WP-05-report.md",
        "reports/WP-05-asset-analysis.md",
    ]),
    ("02-manifests", "main", [
        "reports/WP-05-full/2026/2026-manifest.json",
        "reports/WP-05-full/2126/2126-manifest.json",
        "reports/WP-05-full/2026/texture-index.json",
        "reports/WP-05-full/2126/texture-index.json",
        "reports/WP-05-full/2026/export-report.json",
        "reports/WP-05-full/2126/export-report.json",
        "reports/WP-05-full/2026/browser-errors.json",
        "reports/WP-05-full/2126/browser-errors.json",
        "reports/WP-05-survey/2026-survey.json",
        "reports/WP-05-survey/2126-survey.json",
        "reports/WP-05-survey/cross-era-comparison.json",
        "pico-spatial/app/src/main/assets/models/2026-manifest.json",
        "pico-spatial/app/src/main/assets/models/2126-manifest.json",
    ]),
    ("03-glb-audit", "main", [
        "reports/WP-05-full/2026/audit.json",
        "reports/WP-05-full/2126/audit.json",
        "reports/WP-05-full/2026/blender/blender-report.json",
        "reports/WP-05-full/2026/blender-corrected/blender-report.json",
        "reports/WP-05-full/2126/blender/blender-report.json",
    ]),
    ("04-khronos", "main", [
        "reports/WP-05-full/2026/khronos/2026.report.json",
        "reports/WP-05-full/2126/khronos/2126.report.json",
        "reports/WP-05-full/khronos-summary-2026.json",
        "reports/WP-05-full/khronos-summary-2126.json",
        "logs/WP-05/khronos-2026.log",
        "logs/WP-05/khronos-2126.log",
    ]),
    ("05-asset-partition-stats", "main", [
        "reports/WP-05-full/partition-stats.json",
    ]),
    ("06-material-conversion", "main", [
        "reports/WP-05-full/asset-missing-list.md",
        "reports/WP-05-full/material-conversion-issues.md",
    ]),
    ("07-blender-renders", "renders", [
        "reports/WP-05-full/2026/blender/*.png",
        "reports/WP-05-full/2026/blender-corrected/*.png",
        "reports/WP-05-full/2126/blender/*.png",
    ]),
    ("08-blender-previews", "main", [
        "logs/WP-05/preview/*.jpg",
        "logs/WP-05/preview2126/*.jpg",
        "logs/WP-05/2026-x07-city-far.black-attempt.png",
    ]),
    ("09-vrchat-sdk", "main", [
        "logs/WP-05/unity-vrc-world-attempt2.log",
        "logs/WP-05/unity-vrc-world-attempt3.log",
        "logs/WP-05/vrchat-official-index.json",
        "vrc-world-test/README.md",
        "vrc-world-test/package.json",
        "vrc-world-test/.gitignore",
        "vrc-world-test/Packages/manifest.json",
        "vrc-world-test/Packages/packages-lock.json",
        "vrc-world-test/Packages/vpm-manifest.json",
        "vrc-world-test/Packages/.gitignore",
        "vrc-world-test/ProjectSettings/ProjectVersion.txt",
        "vrc-world-test/ProjectSettings/XRPackageSettings.asset",
        "vrc-world-test/ProjectSettings/Packages/com.vrchat.base/settings.json",
        "vrc-world-test/Assets/**",
        "vrc-sdk-cache/com.vrchat.base/package.json",
        "vrc-sdk-cache/com.vrchat.worlds/package.json",
    ]),
    ("10-tools-source", "main", [
        "tools/wp05-full-kit/README.md",
        "tools/wp05-full-kit/audit-full.py",
        "tools/wp05-full-kit/audit-sample-2126-pc.json",
        "tools/wp05-full-kit/audit-sample-2126-pico.json",
        "tools/wp05-full-kit/run-wp05.mjs",
        "tools/wp05-full-kit/texture-sources-manifest.json",
        "tools/wp05-full-kit/wp05-export.ts",
        "tools/wp05-kit/run-wp05-survey.mjs",
        "tools/wp05-kit/wp05-survey.ts",
        "tools/wp05-blender-render.py",
        "tools/wp05-poses-2026.json",
        "tools/wp05-poses-2026-city.json",
        "tools/wp05-poses-2126.json",
        "tools/gltf-validator/package.json",
        "tools/gltf-validator/package-lock.json",
        "tools/gltf-validator/run-validate.js",
        "tools/gltf-validator/run-validate-wp05.js",
        "tools/wp05-bundle-kit/build-bundle.py",
        "logs/WP-05/attempt1-partial/wp05-export.ts.before",
    ]),
    ("11-error-logs", "main", [
        "logs/WP-05/run-2026.log",
        "logs/WP-05/run-2026-attempt2.log",
        "logs/WP-05/run-2126.log",
        "logs/WP-05/run-survey.log",
        "logs/WP-05/typecheck.log",
        "logs/WP-05/vite.log",
        "logs/WP-05/blender-2026.log",
        "logs/WP-05/blender-2026-city.log",
        "logs/WP-05/blender-2126.log",
        "logs/WP-05/attempt1-partial/run-2026.log",
        "logs/WP-05/attempt1-partial/browser-errors.json",
        "logs/WP-05/attempt1-partial/texture-index.json",
        "logs/WP-05/attempt1-partial/typecheck.log",
        "logs/WP-05/attempt1-partial/vite.log",
        "reports/WP-05-full/2026/typecheck.log",
        "reports/WP-05-full/2026/vite.log",
        "reports/WP-05-full/2126/typecheck.log",
        "reports/WP-05-full/2126/vite.log",
    ]),
    ("12-pico-project", "main", [
        "pico-spatial/AGENTS.md",
        "pico-spatial/PICO-SPATIAL-AGENTIC-TOOLS.AGENTS.md",
        "pico-spatial/.gitignore",
        "pico-spatial/build.gradle.kts",
        "pico-spatial/settings.gradle.kts",
        "pico-spatial/gradle.properties",
        "pico-spatial/gradle/libs.versions.toml",
        "pico-spatial/gradlew",
        "pico-spatial/gradlew.bat",
        "pico-spatial/local.properties",
        "pico-spatial/app/.gitignore",
        "pico-spatial/app/build.gradle.kts",
        "pico-spatial/app/proguard-rules.pro",
        "pico-spatial/app/src/main/AndroidManifest.xml",
        "pico-spatial/app/src/main/java/**",
        "pico-spatial/app/src/androidTest/**",
        "pico-spatial/app/src/test/**",
        "pico-spatial/app/src/main/res/values/*.xml",
        "pico-spatial/app/src/main/res/values-night/*.xml",
        "pico-spatial/app/src/main/res/xml/*.xml",
        "pico-spatial/app/src/main/res/mipmap-anydpi/*.xml",
    ]),
    ("13-context-prior-stages", "main", [
        "reports/WP-00-report.md",
        "reports/WP-00-environment.json",
        "reports/WP-01-report.md",
        "reports/WP-01-environment.json",
        "reports/WP-01-capture.json",
        "reports/WP-01-source-index.md",
        "reports/WP-02S-report.md",
        "reports/WP-02S-environment.json",
        "reports/WP-02-probe/2026-manifest.json",
        "reports/WP-02-probe/2126-manifest.json",
        "reports/WP-02-probe/browser-errors.json",
        "reports/WP-02-probe/probe-report.json",
        "reports/WP-02-probe/vite.log",
        "reports/WP-03S-report.md",
        "reports/WP-03S-disk-report.md",
        "reports/WP-04A-report.md",
        "reports/WP-04A-probe/2026-manifest.json",
        "reports/WP-04A-probe/2126-manifest.json",
        "reports/WP-04A-probe/browser-errors.json",
        "reports/WP-04A-probe/inspect-result.json",
        "reports/WP-04A-probe/probe-report.json",
        "reports/WP-04A-probe/renders/render-stats.json",
        "reports/WP-04A-probe/texture-check.json",
        "reports/WP-04A-probe/texture-index.json",
        "reports/WP-04A-probe/typecheck.log",
        "reports/WP-04A-probe/vite.log",
        "reports/WP-04B-report.md",
        "reports/WP-04B-probe/2026-pc.report.json",
        "reports/WP-04B-probe/2026-pico.report.json",
        "reports/WP-04B-probe/2126-pc.report.json",
        "reports/WP-04B-probe/2126-pico.report.json",
        "reports/WP-04B-probe/independent-verify.json",
        "reports/WP-04B-probe/khronos/*.json",
        "reports/WP-04B-probe/blender/*.json",
        "research/AGENTS.md",
        "research/DECISIONS.md",
        "research/STATUS.md",
        "research/VERIFIED.md",
    ]),
]

CATEGORY_LABELS = {
    "00-bundle-generated": "本包生成文件（导航 / 清单 / 补丁 / 脱敏副本）",
    "01-core-docs": "核心文档（约束 / 状态 / WP-05 报告）",
    "02-manifests": "场景 Manifest（两时代全部）",
    "03-glb-audit": "GLB 结构审计报告",
    "04-khronos": "Khronos glTF Validator 验证报告",
    "05-asset-partition-stats": "资产统计与分区合批统计",
    "06-material-conversion": "材质转换问题与资产缺失清单",
    "07-blender-renders": "Blender 实际渲染截图（原始 PNG）",
    "08-blender-previews": "Blender 渲染预览（JPG）与异常样张",
    "09-vrchat-sdk": "VRChat SDK 兼容性验证结果",
    "10-tools-source": "本阶段新增 / 修改的工具源码",
    "11-error-logs": "运行与错误日志",
    "12-pico-project": "PICO 工程当前 Kotlin 源码与 Gradle 配置",
    "13-context-prior-stages": "先前阶段脉络（上下文，非 WP-05 产物）",
}

# 采集时一律跳过的目录名
FORBIDDEN_DIRS = {
    "node_modules", ".gradle", ".kotlin", ".cxx", "Library", "Temp", "Obj",
    "build", ".git", "_staging", "vrc-upm-cache", ".cache",
}

# 明确记录在案的排除项（文件）
EXCLUDE_FILES = [
    ("reports/WP-05-full/2026/2026-static.glb", "大型 GLB 模型（2026 全量静态模型）"),
    ("reports/WP-05-full/2126/2126-static.glb", "大型 GLB 模型（2126 全量静态模型）"),
    ("reports/WP-04A-probe/2026-sample.glb", "大型 GLB 模型（WP-04A 采样）"),
    ("reports/WP-04A-probe/2126-sample.glb", "大型 GLB 模型（WP-04A 采样）"),
    ("reports/WP-04B-probe/2026-pc.glb", "大型 GLB 模型（WP-04B PC 合批）"),
    ("reports/WP-04B-probe/2026-pico.glb", "大型 GLB 模型（WP-04B PICO 合批）"),
    ("reports/WP-04B-probe/2126-pc.glb", "大型 GLB 模型（WP-04B PC 合批）"),
    ("reports/WP-04B-probe/2126-pico.glb", "大型 GLB 模型（WP-04B PICO 合批）"),
    ("pico-spatial/app/src/main/assets/models/2026-sample.glb", "GLB 模型（按“排除 GLB 模型”规则统一排除；体积仅 2.7 MB，可按需补入）"),
    ("pico-spatial/app/src/main/assets/models/2126-sample.glb", "GLB 模型（按“排除 GLB 模型”规则统一排除；体积仅 2.7 MB，可按需补入）"),
    ("pico-spatial/app/src/main/assets/box.usdz", "USDZ 模型资产（非验收资料）"),
    ("tools/UnitySetup64-2022.3.22f1.exe", "安装包（Unity 官方离线安装器）"),
    ("tools/node-v24.24.0-win-x64.zip", "安装包（Node 发行包）"),
    ("tools/python-3.12.10-amd64.exe", "安装包（Python 安装器）"),
    ("reports/WP-03S-source-bundle.zip", "既有压缩包（WP-03S 源码包，避免重复打包）"),
    ("pico-spatial/.pico-env.json", "含访问令牌 operationToken（包内已提供脱敏副本 .pico-env.redacted.json）"),
    ("vrc-world-test/ProjectSettings/ProjectSettings.asset", "含平台密钥字段（虽为空值，仍按凭据风险排除）"),
]

# 明确记录在案的排除项（目录）
EXCLUDE_DIRS = [
    ("pico-spatial/app/build", "APK 安装包与 Gradle 构建产物"),
    ("pico-spatial/.gradle", "Gradle 缓存"),
    ("pico-spatial/.kotlin", "Kotlin 编译缓存"),
    ("pico-spatial/.agents", "PICO SDK 参考文档树（非本阶段产物，体积大）"),
    ("vrc-upm-cache", "Unity 包管理器缓存"),
    ("vrc-sdk-cache", "官方 SDK 包完整内容（仅保留两个 package.json 作为版本证据）"),
    ("vrc-world-test/Library", "Unity Library 缓存"),
    ("vrc-world-test/Logs", "Unity 着色器编译日志（非必要错误日志）"),
    ("vrc-world-test/UserSettings", "Unity 本机用户设置"),
    ("upstream/tokyo-platform", "上游原始仓库（固定提交，未修改，按约定不纳入）"),
    ("research/wp02-probe-worktree", "上游工作树（含 node_modules 联接与大型纹理）"),
    ("research/wp04-probe-worktree", "上游工作树（含 node_modules 联接与大型纹理）"),
    ("research/wp05-survey-worktree", "上游工作树（含 node_modules 联接与大型纹理）"),
    ("research/wp05-full-2026", "上游工作树（改动已以补丁形式纳入 patches/）"),
    ("research/wp05-full-2126", "上游工作树（改动已以补丁形式纳入 patches/）"),
    ("research/wp05-full-2026/public/wp04-source", "大型原始纹理"),
    ("research/wp05-full-2126/public/wp04-source", "大型原始纹理"),
    ("tools/node-v24.24.0-win-x64", "工具链解压目录"),
    ("tools/uv-python", "工具链解压目录"),
    ("tools/wp04b-venv", "项目独立 Python 环境（含 Pillow）"),
    ("tools/gltf-validator/node_modules", "node_modules"),
]

# 明确记录在案的排除项（通配）
EXCLUDE_GLOBS = [
    ("reports/WP-04A-probe/renders/*.png", "先前阶段 three.js 渲染图（非 WP-05 产物；同目录 render-stats.json 已纳入）"),
    ("reports/WP-04B-probe/blender/*.png", "先前阶段 Blender 渲染图（非 WP-05 产物；同目录检查 JSON 已纳入）"),
    ("pico-spatial/app/src/main/res/drawable/*.png", "应用图标位图（与验收无关的二进制资源）"),
    ("pico-spatial/app/src/main/res/mipmap-*/*.png", "应用图标位图（与验收无关的二进制资源）"),
]

# 凭据特征扫描（值非空才算命中）
SECRET_PATTERNS = [
    r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}",
    r"(?i)client[_-]?secret\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}",
    r"(?i)access[_-]?token\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}",
    r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}",
    r"(?i)password\s*[:=]\s*[\"']?[^\s\"']{6,}",
    r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}={0,2}",
    r"-----BEGIN [A-Z ]*PRIVATE KEY-----",
]


# --------------------------------------------------------------------------
# 工具函数
# --------------------------------------------------------------------------
def sha256_file(p: Path) -> str:
    h = hashlib.sha256()
    with p.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def rel_posix(p: Path) -> str:
    return p.relative_to(ROOT).as_posix()


def is_forbidden(rel: str) -> bool:
    parts = rel.split("/")
    return any(part in FORBIDDEN_DIRS for part in parts[:-1])


def expand(spec: str):
    if spec.endswith("/**"):
        base = ROOT / spec[:-3]
        if not base.is_dir():
            return []
        return sorted(f for f in base.rglob("*") if f.is_file())
    if "*" in spec:
        return sorted(f for f in ROOT.glob(spec) if f.is_file())
    f = ROOT / spec
    return [f] if f.is_file() else []


def looks_textual(p: Path) -> bool:
    if p.suffix.lower() in {".png", ".jpg", ".jpeg", ".webp", ".gif", ".glb",
                            ".usdz", ".exe", ".zip", ".dll", ".so", ".apk"}:
        return False
    try:
        if p.stat().st_size > 4_000_000:
            return False
        with p.open("rb") as f:
            return b"\x00" not in f.read(4096)
    except OSError:
        return False


def scan_secrets(p: Path):
    hits = []
    try:
        text = p.read_text(encoding="utf-8", errors="replace")
    except OSError:
        return hits
    for pat in SECRET_PATTERNS:
        for m in re.finditer(pat, text):
            hits.append(pat)
            break
    return sorted(set(hits))


def dir_size(path: Path, budget_sec: float = 45.0):
    """返回 (字节数, 文件数, 是否完整)。超时则返回部分统计。"""
    total = 0
    count = 0
    t0 = time.time()
    truncated = False
    for dirpath, dirnames, filenames in os.walk(path):
        if time.time() - t0 > budget_sec:
            truncated = True
            break
        for name in filenames:
            fp = os.path.join(dirpath, name)
            try:
                if os.path.islink(fp):
                    continue
                total += os.path.getsize(fp)
                count += 1
            except OSError:
                pass
    return total, count, not truncated


def human(n: int) -> str:
    if n >= 1024 * 1024:
        return f"{n / 1024 / 1024:.2f} MB"
    if n >= 1024:
        return f"{n / 1024:.1f} KB"
    return f"{n} B"


# --------------------------------------------------------------------------
# 1. 生成派生文件（补丁 / 脱敏副本）
# --------------------------------------------------------------------------
def build_generated():
    STAGING.mkdir(parents=True, exist_ok=True)
    generated = []  # (arcname, staging_path, note)

    # 1a. wp05-export.ts 修改前后差异
    before = ROOT / "logs/WP-05/attempt1-partial/wp05-export.ts.before"
    after = ROOT / "tools/wp05-full-kit/wp05-export.ts"
    if before.is_file() and after.is_file():
        a = before.read_text(encoding="utf-8", errors="replace").splitlines(keepends=True)
        b = after.read_text(encoding="utf-8", errors="replace").splitlines(keepends=True)
        diff = "".join(difflib.unified_diff(
            a, b,
            fromfile="logs/WP-05/attempt1-partial/wp05-export.ts.before",
            tofile="tools/wp05-full-kit/wp05-export.ts",
            n=3,
        ))
        out = STAGING / "wp05-export.bumpMap.diff"
        out.write_text(diff, encoding="utf-8")
        generated.append(("patches/wp05-export.bumpMap.diff", out,
                          "WP-05 首轮失败（railsArt.ts bumpMap 不支持）与第二轮针对性修复的差异"))

    # 1b. 上游工作树改动（只读 git diff，不写回工作树）
    wt = ROOT / "research/wp05-full-2026"
    if wt.is_dir():
        try:
            r = subprocess.run(
                ["git", "-C", str(wt), "diff"],
                capture_output=True, text=True, encoding="utf-8",
                errors="replace", timeout=120,
            )
            if r.returncode == 0 and r.stdout.strip():
                out = STAGING / "upstream-wp05-worktree.diff"
                out.write_text(r.stdout, encoding="utf-8")
                generated.append(("patches/upstream-wp05-worktree.diff", out,
                                  "上游工作树中 src/main.ts、src/model.ts、vite.config.ts 的挂载改动"
                                  "（2026 与 2126 两个工作树 diff 内容一致）"))
        except Exception as exc:  # noqa: BLE001
            print(f"[warn] git diff 失败：{exc}")

    # 1c. 脱敏后的 .pico-env.json
    env = ROOT / "pico-spatial/.pico-env.json"
    if env.is_file():
        try:
            data = json.loads(env.read_text(encoding="utf-8"))
            if "operationToken" in data:
                data["operationToken"] = "***REDACTED***"
            out = STAGING / "pico-env.redacted.json"
            out.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
            generated.append(("pico-spatial/.pico-env.redacted.json", out,
                              "pico-spatial/.pico-env.json 的脱敏副本（operationToken 已抹除）"))
        except Exception as exc:  # noqa: BLE001
            print(f"[warn] 脱敏失败：{exc}")

    return generated


# --------------------------------------------------------------------------
# 2. 采集 + 去重 + 凭据扫描
# --------------------------------------------------------------------------
def collect():
    entries = []
    seen = {}
    dup_skipped = []
    secret_blocked = []
    missing = []

    for category, group, specs in SPEC:
        for spec in specs:
            files = expand(spec)
            if not files:
                missing.append(spec)
                continue
            for f in files:
                rel = rel_posix(f)
                if is_forbidden(rel):
                    continue
                size = f.stat().st_size
                digest = sha256_file(f)
                if size > 0:
                    if digest in seen:
                        dup_skipped.append({
                            "path": rel,
                            "duplicateOf": seen[digest],
                            "sha256": digest,
                            "sizeBytes": size,
                        })
                        continue
                    seen[digest] = rel
                if looks_textual(f):
                    hits = scan_secrets(f)
                    if hits:
                        secret_blocked.append({"path": rel, "patterns": hits})
                        continue
                entries.append({
                    "path": rel,
                    "src": f,
                    "category": category,
                    "group": group,
                    "sizeBytes": size,
                    "sha256": digest,
                    "mtime": datetime.fromtimestamp(f.stat().st_mtime).isoformat(timespec="seconds"),
                })
    return entries, dup_skipped, secret_blocked, missing


def collect_excluded():
    out = []
    for rel, reason in EXCLUDE_FILES:
        p = ROOT / rel
        if not p.is_file():
            continue
        out.append({
            "path": rel,
            "kind": "file",
            "sizeBytes": p.stat().st_size,
            "sha256": sha256_file(p),
            "reason": reason,
        })
    for rel, reason in EXCLUDE_DIRS:
        p = ROOT / rel
        if not p.is_dir():
            continue
        total, count, complete = dir_size(p)
        out.append({
            "path": rel,
            "kind": "directory",
            "sizeBytes": total,
            "fileCount": count,
            "sizeComplete": complete,
            "reason": reason,
        })
    for pattern, reason in EXCLUDE_GLOBS:
        files = sorted(f for f in ROOT.glob(pattern) if f.is_file())
        if not files:
            continue
        out.append({
            "path": pattern,
            "kind": "glob",
            "fileCount": len(files),
            "sizeBytes": sum(f.stat().st_size for f in files),
            "files": [
                {"path": rel_posix(f), "sizeBytes": f.stat().st_size,
                 "sha256": sha256_file(f)}
                for f in files
            ],
            "reason": reason,
        })
    return out


# --------------------------------------------------------------------------
# 3. 文档生成
# --------------------------------------------------------------------------
def build_readme(entries, render_entries, generated, dup_skipped, excluded, split):
    by_cat = {}
    for e in entries:
        by_cat.setdefault(e["category"], []).append(e)
    total_bytes = sum(e["sizeBytes"] for e in entries)

    lines = []
    lines.append("# WP-05 验收资料包（WP-05 Review Bundle）\n")
    lines.append(f"- 生成时间：{datetime.now().isoformat(timespec='seconds')}")
    lines.append("- 采集根目录：`E:\\TokyoPlatformXR`（包内路径均相对该目录）")
    lines.append(f"- 固定上游提交：`{UPSTREAM_SHA}`")
    lines.append(f"- 主包文件数：{len(entries)} 个采集文件 + {len(generated) + 3} 个包内生成文件")
    lines.append(f"- 主包采集字节合计：{human(total_bytes)}")
    if split:
        lines.append(f"- 渲染截图已拆分：原始 PNG {len(render_entries)} 个（"
                     f"{human(sum(e['sizeBytes'] for e in render_entries))}）位于 `WP-05-renders.zip`")
    else:
        lines.append("- 渲染截图未拆分：原始 PNG 与 JPG 预览均在本包内")
    lines.append("- 生成方式：`tools/wp05-bundle-kit/build-bundle.py`（只读采集，未修改任何原始产物）\n")
    lines.append("本包用途：供外部模型分析 WP-05 验收结果并制定下一阶段开发方案。"
                 "所有结论均取自包内报告与日志，本包未新增任何结论。\n")

    lines.append("## 一、建议阅读顺序\n")
    lines.append("| 顺序 | 文件 | 说明 |")
    lines.append("|---|---|---|")
    lines.append("| 1 | `AGENTS.md` | 全局约束：固定上游提交、不得改上游、不重做工具、不公开发布、每阶段停止 |")
    lines.append("| 2 | `STATUS.md` | 全项目阶段状态 |")
    lines.append("| 3 | `reports/WP-05-report.md` | WP-05 主报告（执行过程、两轮修复、已验证/未验证、下一阶段问题） |")
    lines.append("| 4 | `reports/WP-05-asset-analysis.md` | 资产构成分析（材质/顶点色/实例等） |")
    lines.append("| 5 | `reports/WP-05-full/partition-stats.json` | 分区合批、alpha 模式、属性布局、spawn/walkBounds |")
    lines.append("| 6 | `reports/WP-05-full/material-conversion-issues.md`、`asset-missing-list.md` | 材质转换问题与未导出资产 |")
    lines.append("| 7 | `reports/WP-05-full/<era>/audit.json`、`khronos/<era>.report.json` | 结构审计与 Khronos 独立验证 |")
    lines.append("| 8 | `logs/WP-05/unity-vrc-world-attempt3.log` | VRChat SDK 兼容性验证（成功轮） |")
    lines.append("| 9 | `pico-spatial/app/src/main/java/**` | PICO 工程当前 Kotlin 源码 |")
    lines.append("| 10 | `13-context-prior-stages`（`reports/WP-0*`） | 先前阶段脉络，用于理解历史决策 |\n")

    lines.append("## 二、WP-05 关键数据（摘自包内报告与 JSON，已逐项核对）\n")
    lines.append("| 项目 | 2026 | 2126 |")
    lines.append("|---|---|---|")
    lines.append("| GLB 字节 | 198,581,596 | 263,295,084 |")
    lines.append("| 三角形 | 1,492,113 | 2,351,363 |")
    lines.append("| 顶点 | 2,590,858 | 4,080,764 |")
    lines.append("| 输出图元 / 网格节点 | 4,595 | 7,074 |")
    lines.append("| 材质 | 208 | 235 |")
    lines.append("| 图像 / 纹理 | 82 | 78 |")
    lines.append("| 源网格 | 39,876 | 81,699 |")
    lines.append("| 实例 | 18,300 | 18,300 |")
    lines.append("| 透明源 | 213 | 235 |")
    lines.append("| 拆分源 | 11 | 17 |")
    lines.append("| 跨区网格 | 2,905 | 5,073 |")
    lines.append("| alpha 模式（O/B/M） | 4,269 / 213 / 113 | 5,178 / 235 / 1,661 |")
    lines.append("| 无切线的法线贴图图元 | 198 | 128 |")
    lines.append("| 含 COLOR_0 的图元 | 0 | 1,559 |")
    lines.append("| Khronos 错误 / 警告 | 0 / 198 | 0 / 143 |")
    lines.append("| Khronos 提示（info） | 3,245 | 4,171 |")
    lines.append("| Blender 实际渲染 | 11 张 | 14 张 |\n")
    lines.append("口径说明：三角形验收以转换器展开后的 `sourceTriangles == outputTriangles` 为准"
                 "（两时代均相等），而非旧统计。\n")

    lines.append("## 三、目录结构与分类\n")
    lines.append("| 分类目录标识 | 内容 | 文件数 | 字节 |")
    lines.append("|---|---|---|---|")
    for cat in sorted(by_cat):
        items = by_cat[cat]
        lines.append(f"| `{cat}` | {CATEGORY_LABELS.get(cat, cat)} | {len(items)} | "
                     f"{human(sum(i['sizeBytes'] for i in items))} |")
    lines.append(f"| `00-bundle-generated` | {CATEGORY_LABELS['00-bundle-generated']} | "
                 f"{len(generated) + 3} | — |\n")

    lines.append("## 四、VRChat SDK 兼容性验证结果\n")
    lines.append("- Unity：`2022.3.22f1c1`（`2022.3/china_unity/release`，中国版 c1）；"
                 "官方非 c1 版本未安装。")
    lines.append("- SDK：`com.vrchat.base` 3.10.7、`com.vrchat.worlds` 3.10.7"
                 "（来自官方索引发布包，SHA256 已校验）。")
    lines.append("- 工程：`vrc-world-test`（VCC 官方 World 模板，未经 VCC 创建；VCC 未能识别本机 Unity）。")
    lines.append("- 成功轮（attempt3）：包解析成功、2,001 个 VRChat 包资产导入完成、"
                 "`error CS` 0、`warning CS` 0、`return code 0`。")
    lines.append("- 失败轮（attempt2）：`return code 1`，本地包 `file:` 路径基准错误"
                 "（`vrc-world-test/vrc-sdk-cache/...` 找不到 package.json），修正为 `../../` 后成功。")
    lines.append("- 证据：`logs/WP-05/unity-vrc-world-attempt2.log`、`unity-vrc-world-attempt3.log`、"
                 "`vrc-world-test/Packages/manifest.json`、`vrc-world-test/ProjectSettings/ProjectVersion.txt`。\n")

    lines.append("## 五、已知问题与未验证项（摘自报告）\n")
    lines.append("- 2126 有 1,366 个三角形（0.058%）面法线与顶点法线平均值不一致，**未定位**；2026 为 0。")
    lines.append("- 453,120 顶点的超大植被网格**已导出**，拆为 15 个 ≤59,999 顶点分块；未做 LOD。")
    lines.append("- 未导出：池塘植物、河草、动态列车、鱼群、落叶、粒子、水体、天空、自定义光照、着色器注入。")
    lines.append("- 未验证：PICO 真机（ADB 为空）、PICO APK 运行、完整 GLB 导入 Unity/VRChat、"
                 "SDK Build & Test、GPU 性能、透明排序、Vibe Lab。")
    lines.append("- PICO APK 仍为旧样板，未放入完整 PC GLB。\n")

    lines.append("## 六、包含与排除规则\n")
    lines.append("包含：核心文档、两时代全部 manifest、GLB 审计、Khronos 报告、Blender 渲染截图与预览、"
                 "资产与分区统计、材质转换报告、VRChat SDK 验证结果、本阶段工具源码、必要错误日志、"
                 "PICO 工程 Kotlin 与 Gradle 配置。\n")
    lines.append("排除：大型 GLB 模型（含 PICO 两个 2.7 MB 采样 GLB 与 box.usdz）、APK 与构建产物、"
                 "node_modules、Gradle / Kotlin / Unity 缓存、安装包、重复文件（按 SHA256 去重）、"
                 "大型原始纹理、账号凭据与访问令牌。完整排除清单见 `MANIFEST.json` 的 `excluded` 字段。\n")
    lines.append(f"去重：共跳过 {len(dup_skipped)} 个内容完全相同的重复文件（零字节文件不参与去重），"
                 "明细见 `MANIFEST.json` 的 `duplicatesSkipped` 字段。\n")

    lines.append("## 七、完整性验证\n")
    lines.append("打包后已执行：① `ZipFile.testzip()` 全量 CRC 校验；② 逐条目重新计算 SHA256 并与 "
                 "`MANIFEST.json` 比对；③ 条目数与字节数核对。验证结果见包外 "
                 "`reports/WP-05-review-bundle.verify.json` 与 `WP-05-review-bundle.zip.sha256`。\n")

    lines.append("## 八、给分析者的提示\n")
    lines.append("- 包内路径保留相对目录结构，可直接对照 `E:\\TokyoPlatformXR` 复原。")
    lines.append("- `13-context-prior-stages` 属先前阶段脉络，非 WP-05 产物，用于理解历史决策与口径。")
    lines.append("- 大型 GLB 未纳入，但其字节数与 SHA256 记录在 `MANIFEST.json` 的 `excluded` 字段，"
                 "可据此向项目方索取。")
    lines.append("- 渲染原始 PNG 与 JPG 预览并存：JPG 预览体积小、便于快速浏览；PNG 为原始分辨率。")
    if split:
        lines.append(f"- 本包不含原始渲染 PNG；{len(render_entries)} 个 PNG 见同目录 `WP-05-renders.zip`。")
    return "\n".join(lines) + "\n"


def build_file_list(entries, generated):
    by_cat = {}
    for e in entries:
        by_cat.setdefault(e["category"], []).append(e)

    lines = ["# 文件清单（FILE-LIST）\n",
             f"生成时间：{datetime.now().isoformat(timespec='seconds')}",
             "- 采集根目录：`E:\\TokyoPlatformXR`",
             f"文件总数：{len(entries) + len(generated) + 3}"
             f"（采集 {len(entries)} + 本包生成 {len(generated) + 3}）\n"]

    for cat in sorted(by_cat):
        items = sorted(by_cat[cat], key=lambda x: x["path"])
        lines.append(f"## {cat} — {CATEGORY_LABELS.get(cat, cat)}（{len(items)} 个，"
                     f"{human(sum(i['sizeBytes'] for i in items))}）\n")
        lines.append("| 路径 | 字节 | SHA256（前 16 位） |")
        lines.append("|---|---|---|")
        for i in items:
            lines.append(f"| `{i['path']}` | {i['sizeBytes']:,} | `{i['sha256'][:16]}` |")
        lines.append("")

    lines.append(f"## 00-bundle-generated — {CATEGORY_LABELS['00-bundle-generated']}"
                 f"（{len(generated) + 3} 个）\n")
    lines.append("| 路径 | 说明 |")
    lines.append("|---|---|")
    for arc, _p, note in generated:
        lines.append(f"| `{arc}` | {note} |")
    lines.append("| `BUNDLE-README.md` | 本说明文件 |")
    lines.append("| `FILE-LIST.md` | 人类可读文件清单 |")
    lines.append("| `MANIFEST.json` | 机器可读清单（含 SHA256、排除项、去重记录） |")
    lines.append("")
    return "\n".join(lines) + "\n"


# --------------------------------------------------------------------------
# 4. 打包
# --------------------------------------------------------------------------
def write_zip(zip_path: Path, items):
    """items: [(arcname, source_path)]"""
    zip_path.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(zip_path, "w", allowZip64=True) as zf:
        for arc, src in items:
            zi = zipfile.ZipInfo(arc)
            st = src.stat()
            zi.date_time = time.localtime(st.st_mtime)[:6]
            zi.external_attr = 0o644 << 16
            ext = Path(arc).suffix.lower()
            if ext in STORED_EXT:
                zi.compress_type = zipfile.ZIP_STORED
                zf.writestr(zi, src.read_bytes())
            else:
                zi.compress_type = zipfile.ZIP_DEFLATED
                zf.writestr(zi, src.read_bytes(), compress_type=zipfile.ZIP_DEFLATED,
                            compresslevel=6)


def verify_zip(zip_path: Path, expected):
    """expected: {arcname: (sha256, size)}"""
    result = {
        "zip": zip_path.name,
        "zipBytes": zip_path.stat().st_size,
        "zipSha256": sha256_file(zip_path),
        "crcTestzip": None,
        "entryCount": 0,
        "expectedEntryCount": len(expected),
        "hashMismatch": [],
        "missingEntries": [],
        "unexpectedEntries": [],
        "sizeMismatch": [],
    }
    with zipfile.ZipFile(zip_path) as zf:
        bad = zf.testzip()
        result["crcTestzip"] = "OK" if bad is None else f"BAD:{bad}"
        names = zf.namelist()
        result["entryCount"] = len(names)
        for n in names:
            if n not in expected:
                result["unexpectedEntries"].append(n)
        for arc, (digest, size) in expected.items():
            if arc not in names:
                result["missingEntries"].append(arc)
                continue
            data = zf.read(arc)
            if len(data) != size:
                result["sizeMismatch"].append(arc)
            if hashlib.sha256(data).hexdigest() != digest:
                result["hashMismatch"].append(arc)
    result["ok"] = (
        result["crcTestzip"] == "OK"
        and not result["hashMismatch"]
        and not result["missingEntries"]
        and not result["unexpectedEntries"]
        and not result["sizeMismatch"]
        and result["entryCount"] == result["expectedEntryCount"]
    )
    return result


# --------------------------------------------------------------------------
# main
# --------------------------------------------------------------------------
def main():
    print("== WP-05 验收资料打包 ==")
    print(f"根目录：{ROOT}")
    if not ROOT.is_dir():
        print("根目录不存在，终止。")
        return 2

    if STAGING.exists():
        shutil.rmtree(STAGING)
    STAGING.mkdir(parents=True, exist_ok=True)

    generated = build_generated()
    print(f"派生文件：{len(generated)}")

    entries, dup_skipped, secret_blocked, missing = collect()
    print(f"采集文件：{len(entries)}；去重跳过：{len(dup_skipped)}；"
          f"凭据拦截：{len(secret_blocked)}；未命中规格：{len(missing)}")
    for m in missing:
        print(f"  [missing] {m}")
    for s in secret_blocked:
        print(f"  [secret-blocked] {s['path']} -> {s['patterns']}")

    excluded = collect_excluded()
    print(f"记录排除项：{len(excluded)}")

    total_raw = sum(e["sizeBytes"] for e in entries) + GENERATED_RESERVE
    split = total_raw > SIZE_LIMIT
    print(f"原始字节合计（含预留）：{human(total_raw)} -> "
          f"{'超过 100 MB，拆分渲染 PNG' if split else '未超过 100 MB，单包'}")

    if split:
        main_entries = [e for e in entries if e["group"] != "renders"]
        render_entries = [e for e in entries if e["group"] == "renders"]
    else:
        main_entries = list(entries)
        render_entries = []

    # 生成包内文档
    readme = STAGING / "BUNDLE-README.md"
    readme.write_text(
        build_readme(main_entries, render_entries, generated, dup_skipped, excluded, split),
        encoding="utf-8")
    file_list = STAGING / "FILE-LIST.md"
    file_list.write_text(build_file_list(main_entries, generated), encoding="utf-8")

    gen_docs = [
        ("BUNDLE-README.md", readme, "本说明文件"),
        ("FILE-LIST.md", file_list, "人类可读文件清单"),
    ]
    all_generated = [(arc, p, note) for arc, p, note in generated] + \
                    [(arc, p, note) for arc, p, note in gen_docs]

    manifest = {
        "bundle": OUT_ZIP.name,
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "root": str(ROOT),
        "upstreamCommit": UPSTREAM_SHA,
        "rendersSplit": split,
        "rendersBundle": OUT_RENDERS.name if split else None,
        "sizeLimitBytes": SIZE_LIMIT,
        "fileCount": len(main_entries) + len(all_generated) + 1,
        "collectedBytes": sum(e["sizeBytes"] for e in main_entries),
        "files": [
            {
                "path": e["path"],
                "category": e["category"],
                "sizeBytes": e["sizeBytes"],
                "sha256": e["sha256"],
                "mtime": e["mtime"],
            }
            for e in sorted(main_entries, key=lambda x: x["path"])
        ],
        "generatedFiles": [
            {"path": arc, "note": note} for arc, _p, note in all_generated
        ],
        "duplicatesSkipped": dup_skipped,
        "secretBlocked": secret_blocked,
        "specsNotFound": missing,
        "excluded": excluded,
    }
    manifest_path = STAGING / "MANIFEST.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2),
                             encoding="utf-8")

    # 主包
    items = [(e["path"], e["src"]) for e in main_entries]
    items += [(arc, p) for arc, p, _note in all_generated]
    items.append(("MANIFEST.json", manifest_path))
    expected = {e["path"]: (e["sha256"], e["sizeBytes"]) for e in main_entries}
    for arc, p, _n in all_generated:
        expected[arc] = (sha256_file(p), p.stat().st_size)
    expected["MANIFEST.json"] = (sha256_file(manifest_path), manifest_path.stat().st_size)

    write_zip(OUT_ZIP, items)
    print(f"主包已写出：{OUT_ZIP}（{human(OUT_ZIP.stat().st_size)}）")

    verify_main = verify_zip(OUT_ZIP, expected)
    print(f"主包验证：{'OK' if verify_main['ok'] else 'FAILED'} "
          f"（条目 {verify_main['entryCount']}/{verify_main['expectedEntryCount']}，"
          f"CRC {verify_main['crcTestzip']}）")

    verify_renders = None
    if split:
        ritems = [(e["path"], e["src"]) for e in render_entries]
        rmanifest = {
            "bundle": OUT_RENDERS.name,
            "generatedAt": datetime.now().isoformat(timespec="seconds"),
            "root": str(ROOT),
            "fileCount": len(render_entries),
            "files": [
                {"path": e["path"], "sizeBytes": e["sizeBytes"],
                 "sha256": e["sha256"], "mtime": e["mtime"]}
                for e in sorted(render_entries, key=lambda x: x["path"])
            ],
        }
        rm_path = STAGING / "RENDERS-MANIFEST.json"
        rm_path.write_text(json.dumps(rmanifest, ensure_ascii=False, indent=2),
                           encoding="utf-8")
        ritems.append(("RENDERS-MANIFEST.json", rm_path))
        rexpected = {e["path"]: (e["sha256"], e["sizeBytes"]) for e in render_entries}
        rexpected["RENDERS-MANIFEST.json"] = (sha256_file(rm_path), rm_path.stat().st_size)
        write_zip(OUT_RENDERS, ritems)
        print(f"渲染包已写出：{OUT_RENDERS}（{human(OUT_RENDERS.stat().st_size)}）")
        verify_renders = verify_zip(OUT_RENDERS, rexpected)
        print(f"渲染包验证：{'OK' if verify_renders['ok'] else 'FAILED'}")

    # 包外校验件
    OUT_ZIP.with_suffix(".zip.sha256").write_text(
        f"{sha256_file(OUT_ZIP)}  {OUT_ZIP.name}\n", encoding="utf-8")
    verify_doc = {
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "main": verify_main,
        "renders": verify_renders,
        "note": "CRC 由 ZipFile.testzip() 全量校验；SHA256 为逐条目解包复算后与 MANIFEST.json 比对。",
    }
    (REPORTS / "WP-05-review-bundle.verify.json").write_text(
        json.dumps(verify_doc, ensure_ascii=False, indent=2), encoding="utf-8")

    # 清理临时目录（仅本脚本生成的 staging，不触碰原始产物）
    shutil.rmtree(STAGING, ignore_errors=True)

    print("\n== 汇总 ==")
    print(f"主包      : {OUT_ZIP}")
    print(f"大小      : {human(OUT_ZIP.stat().st_size)}")
    print(f"SHA256    : {verify_main['zipSha256']}")
    print(f"条目数    : {verify_main['entryCount']}")
    print(f"验证结果  : {'OK' if verify_main['ok'] else 'FAILED'}")
    if verify_renders:
        print(f"渲染包    : {OUT_RENDERS}（{human(OUT_RENDERS.stat().st_size)}，"
              f"验证 {'OK' if verify_renders['ok'] else 'FAILED'}）")
    return 0 if (verify_main["ok"] and (verify_renders is None or verify_renders["ok"])) else 1


if __name__ == "__main__":
    sys.exit(main())
