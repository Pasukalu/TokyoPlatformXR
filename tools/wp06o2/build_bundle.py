# -*- coding: utf-8 -*-
import hashlib,json,os,re,sys,zipfile,glob
from datetime import datetime
from pathlib import Path
from PIL import Image
ROOT=Path(r"E:\TokyoPlatformXR"); L=ROOT/"logs/WP-06O-2"; B=L/"bundle"
OUT_ZIP=ROOT/"reports/WP-06O-2-review-bundle.zip"; OUT_SHA=Path(str(OUT_ZIP)+".sha256"); OUT_VERIFY=ROOT/"reports/WP-06O-2-review-bundle.verify.json"; ARC="WP-06O-2-review-bundle"
for d in ("01-report","02-extraction","03-pico","04-vrc","05-evidence","06-screenshots","07-rollback"):
    (B/d).mkdir(parents=True,exist_ok=True)
def sha(p):
    h=hashlib.sha256()
    with open(p,"rb") as f:
        for c in iter(lambda:f.read(1<<20),b""):h.update(c)
    return h.hexdigest()
# VRC generated assets manifest (not zipped due size)
vrc=ROOT/"vrc-world-test/Assets/TokyoPlatform/WP06O2"
assets=[]
for p in sorted(vrc.rglob("*")):
    if p.is_file():
        assets.append({"path":str(p.relative_to(ROOT)).replace("\\","/"),"bytes":p.stat().st_size,"sha256":sha(p)})
(L/"vrc/generated-assets.json").write_text(json.dumps({"files":assets,"count":len(assets),"bytes":sum(a["bytes"] for a in assets)},ensure_ascii=False,indent=2),encoding="utf-8")
# 压缩截图
SHOTS=[("shots/o2-2026-idle.png","o2-2026-idle.png"),("shots/o2-2126-idle.png","o2-2126-idle.png"),
 ("shots/o2-view-01.png","o2-view-01.png"),("shots/o2-view-02.png","o2-view-02.png"),("shots/o2-view-03.png","o2-view-03.png"),
 ("shots/o2-view-04.png","o2-view-04.png"),("shots/o2-view-05.png","o2-view-05.png"),("shots/o2-view-06.png","o2-view-06.png"),
 ("shots/o2-menu.png","o2-menu.png"),("shots/o2-held.png","o2-held.png"),("shots/o2-seated.png","o2-seated.png"),("shots/o2-moving.png","o2-moving.png"),
 ("vrc/probe.png","vrc-probe.png"),("shots/before-pico-01.png","before-pico-01.png"),("shots/before-pico-03.png","before-pico-03.png")]
for rel,arc in SHOTS:
    src=L/rel
    if not src.exists(): continue
    im=Image.open(src).convert("RGB")
    if im.width>1400: im=im.resize((1400,round(im.height*1400/im.width)),Image.LANCZOS)
    im.save(B/"06-screenshots"/arc,"PNG",optimize=True)
SPEC=[]
def add(cat,arc,src):
    SPEC.append((cat,arc,Path(src)))
# report/docs
add("01-report","reports/WP-06O-2-report.md",ROOT/"reports/WP-06O-2-report.md")
add("01-report","logs/test-results.json",L/"test-results.json")
add("01-report","STATUS.md",ROOT/"STATUS.md")
add("01-report","AGENTS.md",ROOT/"AGENTS.md")
add("01-report","docs/ROADMAP.md",ROOT/"docs/ROADMAP.md")
add("01-report","docs/WP-06O-IMPLEMENTATION.md",ROOT/"docs/WP-06O-IMPLEMENTATION.md")
# extraction
add("02-extraction","tools/wp06o2/tactile-instances.json",ROOT/"tools/wp06o2/tactile-instances.json")
for p in (ROOT/"tools/wp06o2").glob("*.py"):
    add("02-extraction",f"tools/wp06o2/{p.name}",p)
add("02-extraction","logs/glb-stats.txt",L/"glb-stats.txt")
# PICO experiment source
add("03-pico","runtime/TactileInstances.kt",ROOT/"research/WP-06O-2-worktree/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/TactileInstances.kt")
add("03-pico","runtime/WorldSceneController.patch.py",ROOT/"tools/wp06o2/patch_controller2.py")
add("03-pico","item-parent-guard.patch",L/"item-parent-guard.patch")
add("03-pico","ItemSystem.kt.before",L/"ItemSystem.kt.before")
add("03-pico","ItemSystem.kt.fixed",L/"ItemSystem.kt.fixed")
add("03-pico","formal-apk-info.txt",L/"formal-apk-info.txt")
# VRC
for rel,arc in [("WP06O2Probe.cs","WP06O2Probe.cs"),("WP06O2/Probe.unity","Probe.unity"),("WP06O2/Probe.mat","Probe.mat")]:
    p=ROOT/"vrc-world-test/Assets/TokyoPlatform"/rel
    if p.exists(): add("04-vrc",arc,p)
add("04-vrc","probe.jsonl",L/"vrc/probe.jsonl")
add("04-vrc","sdk-o2.log",L/"vrc/sdk-o2.log")
add("04-vrc","generated-assets.json",L/"vrc/generated-assets.json")
add("04-vrc","unity-probe3.log",L/"vrc/unity-probe3.log")
# evidence
for rel in ["movement-longtail.json","final_pico_summary.json","summary.json","final_pico.log","functional.log","view_movement.log","view2126.log","startup-sample.log","raw/o2_idle_1.log","raw/o2_idle_2.log","raw/o2_idle_3.log","raw/o2_moving.log"]:
    p=L/rel
    if p.exists(): add("05-evidence",rel.replace("\\","/"),p)
# screenshots
for p in sorted((B/"06-screenshots").glob("*.png")):
    add("06-screenshots",p.name,p)
# rollback
add("07-rollback","backup-manifest.json",ROOT/"backups/WP-06O-2-pre/backup-manifest.json")
add("07-rollback","README.md",L/"rollback-readme.md") if (L/"rollback-readme.md").exists() else None
SECRET=[re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----")]
TEXT={".md",".json",".py",".ps1",".kt",".kts",".xml",".log",".txt",".cs",".cginc",".shader",".mjs",".html",".jsonl",".csv"}
entries=[];missing=[];secrets=[];scanned=0
for cat,arc,src in SPEC:
    if src is None: continue
    if not src.is_file(): missing.append(str(src)); continue
    if src.suffix.lower() in TEXT:
        scanned+=1; txt=src.read_text(encoding="utf-8",errors="replace")
        for pat in SECRET:
            if pat.search(txt): secrets.append(arc); break
    entries.append({"category":cat,"path":arc,"sizeBytes":src.stat().st_size,"sha256":sha(src),"src":src})
if secrets: print("SECRET",secrets); sys.exit(2)
fl=["# WP-06O-2 审查包文件清单\n","> 实验/样板阶段：18,300 实例提取、PICO 两区域样板、VRChat Editor 探针、移动负结果。","> 排除：GLB（460 MB）、PICO APK（503 MB）、research worktree（约 500 MB）、VRChat 生成网格资产（309.5 MB）、全量 Unity log。\n"]
for e in entries: fl.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")
manifest={"bundle":ARC,"generatedAt":datetime.now().isoformat(timespec="seconds"),"task":"WP-06O-2",
 "fileCount":len(entries),"upstream":"77e10dba6e52ea762614c1d0130e032cb2667e5c",
 "status":"partial: extraction + samples complete; production integration blocked by PICO movement 3.29 Hz; VRChat editor probe built; long geometry partition not implemented",
 "results":{"instances":18300,"triangles_baked":732000,"pico_idle_hz":60.0,"pico_moving_hz":3.294,"moving_p95_ms":481.653,"moving_max_ms":506.899,
            "vrc_full_lod_renderers":84,"vrc_full_lod_triangles":1464000,"vrc_build_pass":True},
 "excluded":["GLB 2026/2126 originals/no-stud","PICO APK","research worktree","VRChat WP06O2 generated meshes/materials (309.5 MB, manifest in generated-assets.json)","full Unity logs","credentials"],
 "files":[{k:v for k,v in e.items() if k!="src"} for e in entries]}
with zipfile.ZipFile(OUT_ZIP,"w",compression=zipfile.ZIP_DEFLATED,compresslevel=6) as zf:
    for e in entries: zf.write(e["src"],f"{ARC}/{e['path']}")
    zf.writestr(f"{ARC}/FILE-LIST.md","\n".join(fl)+"\n"); zf.writestr(f"{ARC}/MANIFEST.json",json.dumps(manifest,ensure_ascii=False,indent=2))
with zipfile.ZipFile(OUT_ZIP,"r") as zf: bad=zf.testzip(); count=len(zf.namelist())
zsha=sha(OUT_ZIP); zbytes=OUT_ZIP.stat().st_size
OUT_SHA.write_text(f"{zsha}  WP-06O-2-review-bundle.zip\n",encoding="utf-8")
verify={"ok":bad is None and not missing and not secrets,"testzip":"OK" if bad is None else bad,"entriesInZip":count,"missing":missing,"textScanned":scanned,"secretHits":secrets,"zipPath":str(OUT_ZIP),"zipBytes":zbytes,"zipMB":round(zbytes/1048576,2),"zipSha256":zsha}
OUT_VERIFY.write_text(json.dumps(verify,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps(verify,ensure_ascii=False,indent=2))
sys.exit(0 if verify["ok"] else 1)
