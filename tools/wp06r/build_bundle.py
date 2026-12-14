# -*- coding: utf-8 -*-
"""WP-06R 审查包构建：继承 Astra 成果 + 本轮收尾；排除大型资产/APK/完整 worktree/全量 raw。"""
import hashlib, json, os, re, shutil, sys, zipfile, glob
from datetime import datetime
from PIL import Image

ROOT = r"E:\TokyoPlatformXR"
L = os.path.join(ROOT, "logs", "WP-06R")
B = os.path.join(L, "bundle")
SHOTS_SRC = os.path.join(L, "shots")
SHOTS_OUT = os.path.join(B, "logs", "WP-06R", "shots")
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06R-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06R-review-bundle.verify.json")
ARC = "WP-06R-review-bundle"
PICO_SRC = os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr")
VRC = os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform")
WP06R = os.path.join(VRC, "WP06R")

os.makedirs(SHOTS_OUT, exist_ok=True)
for d in ("01-docs", "02-tools", "03-pico", "04-vrc", "05-evidence", "06-rollback", "07-manifest"):
    os.makedirs(os.path.join(B, d), exist_ok=True)

# 1) 截图：保留原文件名/相对路径，缩放到最大 1280 宽，PNG 优化
for p in sorted(glob.glob(os.path.join(SHOTS_SRC, "*.png"))):
    name = os.path.basename(p)
    im = Image.open(p).convert("RGB")
    if im.width > 1280:
        h = round(im.height * 1280 / im.width)
        im = im.resize((1280, h), Image.LANCZOS)
    im.save(os.path.join(SHOTS_OUT, name), "PNG", optimize=True)

SPEC = []
def add(cat, arc, src):
    SPEC.append((cat, arc, src))

# 文档
for f in ("RENDERING-ARCHITECTURE.md","ORIGINAL-RENDERING-ANALYSIS.md","RENDERING-CAPABILITY-MATRIX.md",
          "PERFORMANCE-BASELINE.md","VISUAL-QUALITY-STANDARD.md",
          "WP-06O-TASK.md","WP-07A-TASK.md","WP-08-TASK.md",
          "WP-06O-IMPLEMENTATION.md","WP-07A-IMPLEMENTATION.md","WP-08-IMPLEMENTATION.md","ROADMAP.md"):
    add("01-docs", f"docs/{f}", os.path.join(ROOT,"docs",f))
for f in ("STATUS.md","AGENTS.md"):
    add("01-docs", f, os.path.join(ROOT,f))
for f in ("WP-06R-report.md","WP-06R-handover.md","WP-06R-visual.html"):
    add("01-docs", f"reports/{f}", os.path.join(ROOT,"reports",f))

# 工具
for p in sorted(glob.glob(os.path.join(ROOT,"tools","wp06r","*"))):
    if os.path.isfile(p):
        add("02-tools", "tools/wp06r/"+os.path.basename(p), p)

# PICO 有效源码修改与证据
for rel in ("content/HomeStage.kt","ui/SpatialMenu.kt","runtime/WorldSceneController.kt"):
    add("03-pico", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/"+rel, os.path.join(PICO_SRC,rel))
add("03-pico", "logs/evidence/interaction.patch", os.path.join(L,"evidence","interaction.patch"))
add("03-pico", "logs/evidence/scope.json", os.path.join(L,"evidence","scope.json"))
add("03-pico", "logs/evidence/apk-rebuild-wp06r.txt", os.path.join(L,"evidence","apk-rebuild-wp06r.txt"))

# VRChat 实验源码（不打包 8MB 光场/3.6MB 场景/200 材质）
for rel in ("Editor/WP06RProbe.cs","WP06R/Station.shader","WP06R/StationField.cginc"):
    add("04-vrc", "vrc-world-test/Assets/TokyoPlatform/"+rel, os.path.join(VRC,rel))
add("04-vrc", "logs/evidence/unity-build.log", os.path.join(L,"evidence","unity-build.log"))

# Evidence 全部小文件
for p in sorted(glob.glob(os.path.join(L,"evidence","*"))):
    if os.path.isfile(p) and os.path.getsize(p) < 500_000:
        add("05-evidence", "logs/WP-06R/evidence/"+os.path.basename(p), p)

# 关键 raw 证据（不含全量 logcat/trace/Unity 日志）
raw_keep = [
 "native-error.log","native.log","native-out.log","mcp.log","gradle-fixes.log","gradle-cards.log",
 "fullrun.txt","boot3.txt","cards.txt","sdk.log","sdk-first.log","unity-first.jsonl",
 "pack-raw.log","pack-astc.log","original.log",
]
for name in raw_keep:
    p=os.path.join(L,"raw",name)
    if os.path.isfile(p): add("05-evidence","logs/WP-06R/raw/"+name,p)
for name in ("init.json","inventory.json","add_asset_to_scene.json","analyze_scene_performance.json",
             "get_editor_capabilities.json","get_material_capabilities.json","get_pack_status.json",
             "material_list_templates.json","pack_project.json","list_project_scenes.json",
             "editor.log.head","editor.log.mcp.log"):
    p=os.path.join(L,"raw","editor",name)
    if os.path.isfile(p): add("05-evidence","logs/WP-06R/raw/editor/"+name,p)

# 回滚/对比
for name in ("HomeStage.kt","SpatialMenu.kt","WorldSceneController.kt","STATUS.md","ROADMAP.md","before.json"):
    p=os.path.join(L,"rollback",name)
    if os.path.isfile(p): add("06-rollback","logs/WP-06R/rollback/"+name,p)

# 截图（所有 36 张）
for p in sorted(glob.glob(os.path.join(SHOTS_OUT,"*.png"))):
    add("07-manifest", "logs/WP-06R/shots/"+os.path.basename(p), p)

# 大资产哈希（不打包，写入 MANIFEST）
large = []
for p in (os.path.join(WP06R,"F2026.asset"), os.path.join(WP06R,"F2126.asset"),
          os.path.join(WP06R,"Probe.unity")):
    if os.path.isfile(p):
        h=hashlib.sha256()
        with open(p,"rb") as f:
            for c in iter(lambda:f.read(1<<20),b""): h.update(c)
        large.append({"path":os.path.relpath(p,ROOT).replace("\\","/"),"bytes":os.path.getsize(p),"sha256":h.hexdigest(),
                      "reason":"实验场景/3D 光场二进制资产，体积大；工程内保留，可由 WP06RProbe.cs 重建"})
for p in (os.path.join(ROOT,"pico-spatial","app","build","outputs","apk","debug","app-debug.apk"),
          os.path.join(ROOT,"pico-spatial","app","build","outputs","apk","release","app-release-unsigned.apk")):
    if os.path.isfile(p):
        large.append({"path":os.path.relpath(p,ROOT).replace("\\","/"),"bytes":os.path.getsize(p),"reason":"APK 不纳入审查包"})
for d in ("a2","a3"):
    p=os.path.join(ROOT,"research","WP-06R-worktree",d)
    if os.path.isdir(p):
        large.append({"path":f"research/WP-06R-worktree/{d}","bytes":None,"reason":"A2/A3 完整工程副本（约 1.9 GB/份），保留本地作复现；不纳入包"})

SECRET_PATTERNS=[re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),
 re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),
 re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),
 re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----")]
TEXT_EXT={".md",".json",".py",".ps1",".kt",".kts",".toml",".xml",".log",".txt",".cs",".cginc",".shader",".mjs",".html",".jsonl",".csv"}

def sha256(p):
    h=hashlib.sha256()
    with open(p,"rb") as f:
        for c in iter(lambda:f.read(1<<20),b""): h.update(c)
    return h.hexdigest()

entries=[]; missing=[]; secret_hits=[]; scanned=0
for cat,arc,src in SPEC:
    if not os.path.isfile(src): missing.append(src); continue
    if os.path.splitext(src)[1].lower() in TEXT_EXT:
        scanned+=1
        try: txt=open(src,encoding="utf-8",errors="replace").read()
        except Exception: txt=""
        for pat in SECRET_PATTERNS:
            if pat.search(txt):
                secret_hits.append({"path":arc}); break
    entries.append({"category":cat,"path":arc,"sizeBytes":os.path.getsize(src),"sha256":sha256(src),"src":src})
if secret_hits:
    print("SECRET",secret_hits); sys.exit(2)

file_list=["# WP-06R 审查包文件清单\n",
 "> 继承 Astra 成果；截图已缩放至最大 1280 宽以控制包体，路径与离线对照页一致。",
 "> 排除：APK、8MB 级 3D 光场资产、3.6MB 实验场景、200 个实验材质、完整 worktree、全量 raw logcat/Unity 日志。\n"]
for e in entries:
    file_list.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")
manifest={
 "bundle":ARC,
 "generatedAt":datetime.now().isoformat(timespec="seconds"),
 "generatedBy":"续接 Agent（继承 GPT-6.3 Astra；未重跑已完成实验）",
 "fileCount":len(entries),
 "upstream":{"sha":"77e10dba6e52ea762614c1d0130e032cb2667e5c","clean":True},
 "sourceHashes":{
   "pico":{rel:sha256(os.path.join(PICO_SRC,rel)) for rel in ("content/HomeStage.kt","ui/SpatialMenu.kt","runtime/WorldSceneController.kt")},
   "vrcProbe":{rel:sha256(os.path.join(VRC,rel)) for rel in ("Editor/WP06RProbe.cs","WP06R/Station.shader","WP06R/StationField.cginc")}
 },
 "apkRebuild":open(os.path.join(L,"evidence","apk-rebuild-wp06r.txt"),encoding="utf-8").read().strip() if os.path.exists(os.path.join(L,"evidence","apk-rebuild-wp06r.txt")) else "",
 "excludedLargeArtifacts":large,
 "excluded":[
   "APK（502.87 MB debug / 495.72 MB release）",
   "pico-spatial/app/src/main/assets/models/*.glb（198–263 MB）",
   "research/WP-06R-worktree/a2|a3 完整工程副本（约 3.8 GB）",
   "logs/WP-06R/raw 全量 logcat/gfx/trace/Unity 日志与 873 KB editor.log",
   "VRChat WP06R 的 200 个实验材质、Probe.unity、F2026/F2126.asset（哈希见 excludedLargeArtifacts）",
   "账号凭据、Token 与 MCP auth_token"
 ],
 "files":[{k:v for k,v in e.items() if k!="src"} for e in entries]
}
with zipfile.ZipFile(OUT_ZIP,"w",compression=zipfile.ZIP_DEFLATED,compresslevel=6) as zf:
    for e in entries:
        zf.write(e["src"], f"{ARC}/{e['path']}")
    zf.writestr(f"{ARC}/FILE-LIST.md","\n".join(file_list)+"\n")
    zf.writestr(f"{ARC}/MANIFEST.json",json.dumps(manifest,ensure_ascii=False,indent=2))
with zipfile.ZipFile(OUT_ZIP,"r") as zf:
    bad=zf.testzip(); count=len(zf.namelist())
zsha=sha256(OUT_ZIP); zbytes=os.path.getsize(OUT_ZIP)
open(OUT_SHA,"w",encoding="utf-8").write(f"{zsha}  WP-06R-review-bundle.zip\n")
verify={"ok":bad is None and not missing and not secret_hits,"testzip":"OK" if bad is None else bad,
        "entriesInZip":count,"missing":missing,"textScanned":scanned,"secretHits":secret_hits,
        "zipPath":OUT_ZIP,"zipBytes":zbytes,"zipMB":round(zbytes/1048576,2),"zipSha256":zsha}
open(OUT_VERIFY,"w",encoding="utf-8").write(json.dumps(verify,ensure_ascii=False,indent=2))
print(json.dumps(verify,ensure_ascii=False,indent=2))
sys.exit(0 if verify["ok"] else 1)
