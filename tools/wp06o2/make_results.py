import json,re,math,zipfile,hashlib,shutil
from pathlib import Path
ROOT=Path(r"E:\TokyoPlatformXR"); L=ROOT/"logs/WP-06O-2"; L.mkdir(parents=True,exist_ok=True)
# 原始 WP-06R 六机位复制为 before
for i in range(1,7):
 s=ROOT/f"logs/WP-06R/shots/pico-{i:02d}.png"; d=L/f"shots/before-pico-{i:02d}.png"
 if s.exists(): shutil.copyfile(s,d)
# 移动统计解析
def parse(p):
 t=p.read_text(encoding="utf-8",errors="replace"); samples=[]
 for line in t.splitlines():
  m=re.search(r'R6TEST.* S (\S+) ([0-9,;]+)$',line)
  if not m: continue
  for tok in m.group(2).split(";"):
   v=tok.split(",")
   if len(v)>=4:
    try:samples.append(int(v[0]))
    except:pass
 if not samples:return None
 s=sorted(samples); n=len(s); pct=lambda q: round(s[min(n-1,max(0,math.ceil(q*n)-1))]/1e6,3)
 return {"n":n,"Hz":round(n*1e9/sum(samples),3),"P50":pct(.5),"P95":pct(.95),"P99":pct(.99),"max":round(max(samples)/1e6,3),
  ">50ms":sum(1 for x in samples if x>50e6),">100ms":sum(1 for x in samples if x>100e6),">200ms":sum(1 for x in samples if x>200e6),">500ms":sum(1 for x in samples if x>500e6)}
movement={"baseline_wp06o1":parse(ROOT/"logs/WP-06O-1/raw/fixed_moving.log"),
          "pico_instance_sample":parse(L/"raw/o2_moving.log")}
(L/"movement-longtail.json").write_text(json.dumps(movement,ensure_ascii=False,indent=2),encoding="utf-8")
summary=json.loads((L/"summary.json").read_text(encoding="utf-8")) if (L/"summary.json").exists() else {}
final=json.loads((L/"final_pico_summary.json").read_text(encoding="utf-8")) if (L/"final_pico_summary.json").exists() else {}
vrc=[json.loads(x) for x in (L/"vrc/probe.jsonl").read_text(encoding="utf-8").splitlines() if x.strip()]
apk=(L/"formal-apk-info.txt").read_text(encoding="utf-8").strip()
res={"task":"WP-06O-2","date":"2026-12-14","status":"partial: extraction + samples done; production integration blocked by PICO movement regression",
 "extraction":{"count":18300,"regions":28,"triangles":732000,"manifest_samples_matched":16,"unique_ids":18300},
 "pico":{"idle_3x30s":summary.get("idle"),"idle_20s":final.get("idle"),"moving":final.get("moving"),
         "load_2026_ms":[90118,134441,144588],"load_2126_ms":[139275,137644],"sample_regions":["R_06","R_07"],"sample_instances":1335,"parts":4},
 "vrc":{"probe":vrc,"build_pass":True,"build_log":"logs/WP-06O-2/vrc/sdk-o2.log","vrcw_retained":False,"generated_assets_MB":309.5},
 "movement":movement,"formal_apk":apk,
 "item_parent_guard":{"implemented":True,"compiled":True,"runtime_regression_rerun":False},
 "limitations":["PICO MeshInstances under moving worldRoot 3.29Hz","SDK no cylinder segment count; LOD approximations","VRC Draw Calls unavailable in batch","long rail/floor/canopy partition not implemented","PICO real device/VRC client/PCVR untested"],
 "verification_levels":["已实现","已编译","已运行(模拟器/Editor)","已测量","未验证(真机/客户端/GPU draw)"]}
(L/"test-results.json").write_text(json.dumps(res,ensure_ascii=False,indent=2),encoding="utf-8")
# 物品父节点预修改源码（从备份 zip 提取）与 patch
bz=ROOT/"backups/WP-06O-2-pre/pico-src.zip"
before=None
with zipfile.ZipFile(bz) as z:
 n=next(n for n in z.namelist() if n.endswith("/items/ItemSystem.kt"))
 before=z.read(n).decode("utf-8-sig")
(L/"ItemSystem.kt.before").write_text(before,encoding="utf-8",newline="")
cur=ROOT/"pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/items/ItemSystem.kt"
(L/"ItemSystem.kt.fixed").write_bytes(cur.read_bytes())
print("test-results written; movement",json.dumps(movement,ensure_ascii=False)[:500])
