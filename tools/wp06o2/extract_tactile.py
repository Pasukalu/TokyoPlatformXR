# -*- coding: utf-8 -*-
"""从上游 deck.ts 的 tactile() 精确生成 18,300 个盲道凸点，并生成去凸点 GLB。"""
import json,struct,hashlib,math
from pathlib import Path
ROOT=Path(r"E:\TokyoPlatformXR"); OUT=ROOT/"tools"/"wp06o2"; OUT.mkdir(parents=True,exist_ok=True)
models=ROOT/"pico-spatial/app/src/main/assets/models"
instances=[]; regions={}

def add(side, plate, a, b, x, y, z, kind):
    zc=int(math.floor((z+54.0)/8.0)); zc=max(0,min(13,zc))
    rid=f"{side}_{zc:02d}"
    r=regions.setdefault(rid,{"id":rid,"side":side,"zCell":zc,"zMin":-54+8*zc,"zMax":-46+8*zc,"count":0,"minZ":z,"maxZ":z,"minX":x,"maxX":x})
    r["count"]+=1; r["minZ"]=min(r["minZ"],z); r["maxZ"]=max(r["maxZ"],z); r["minX"]=min(r["minX"],x); r["maxX"]=max(r["maxX"],x)
    instances.append({"id":f"stud_{side}_{kind}{plate:03d}_{a+2}{b+2}","side":side,"region":rid,"kind":kind,"plate":plate,
        "a":a,"b":b,"position":[round(x,6),round(y,6),round(z,6)],"rotation":[0,0,0],"scale":[1,1,1],
        "eraScope":"cross_era","material":{"2026":"wp05_mat_39","2126":"wp05_mat_42","pico":"tactile_yellow"}})

for sign,side in ((-1,"L"),(1,"R")):
    for i in range(360):
        z=-53.85+i*0.3
        for a in range(-2,3):
            for b in range(-2,3):
                add(side,i,a,b,3.18*sign+a*0.054,0.0097,z+b*0.054,"row")
    for zi,z in enumerate((-11.25,-11.55)):
        for xi,x in enumerate((0.15,0.45,0.75)):
            for a in range(-2,3):
                for b in range(-2,3):
                    add(side,zi*3+xi,a,b,sign*x+a*0.054,0.0097,z+b*0.054,"extra")
print("instances",len(instances),"unique ids",len({i['id'] for i in instances}))
assert len(instances)==18300 and len({i['id'] for i in instances})==18300
man=json.loads((models/"2026-manifest.json").read_text(encoding="utf-8"))
pos={(round(i["position"][0],5),round(i["position"][1],5),round(i["position"][2],5)):i for i in instances}
checked=0; fails=[]
for r in man["records"]:
    if r.get("category")!="instance": continue
    m=r["sourceWorldMatrix"]; p=(round(m[12],5),round(m[13],5),round(m[14],5)); checked+=1
    if p not in pos: fails.append((r["name"],p))
print("manifest instance samples",checked,"fails",fails[:5]); assert not fails
xs=[i["position"][0] for i in instances]; ys=[i["position"][1] for i in instances]; zs=[i["position"][2] for i in instances]
print("bounds",(min(xs),max(xs)),(min(ys),max(ys)),(min(zs),max(zs)))
data={"schema":1,"source":"upstream/tokyo-platform/src/deck.ts tactile()","upstreamCommit":"77e10dba6e52ea762614c1d0130e032cb2667e5c",
 "coordinateSystem":"Three.js right-handed station space; PICO GLB baked world coordinates","count":18300,
 "triangleBudget":{"triangles":732000,"perStud":40,"note":"18,300 × 40 = 732,000, matches baked material triangle count"},
 "regions":sorted(regions.values(),key=lambda r:(r["side"],r["zCell"])),
 "lod":{"sides":[10,6,4],"nearMeters":7.52,"farMeters":22.47,"hysteresis":0.10,"source":"visibility.ts: size=projection[5]/distance; >.23=10, >.077=6 else 4; PICO center-eye distance"},
 "instances":instances}
raw=json.dumps(data,ensure_ascii=False,separators=(",",":")); (OUT/"tactile-instances.json").write_text(raw,encoding="utf-8")
print("json bytes",len(raw.encode()),"regions",len(regions),"region counts",[r["count"] for r in data["regions"]])

def strip_glb(src,dst,stud_mat):
    b=src.read_bytes(); jlen=struct.unpack_from("<I",b,12)[0]; js=b[20:20+jlen]; bin_off=20+jlen
    blen,btype=struct.unpack_from("<II",b,bin_off); bin_data=b[bin_off+8:bin_off+8+blen]
    g=json.loads(js.decode("utf-8"))
    stud_meshes={mi for mi,m in enumerate(g["meshes"]) if any(p.get("material")==stud_mat for p in m.get("primitives",[]))}
    removed={ni for ni,n in enumerate(g["nodes"]) if n.get("mesh") in stud_meshes}
    scene=g["scenes"][g.get("scene",0)]
    scene["nodes"]=[n for n in scene["nodes"] if n not in removed]
    for ni in removed: g["nodes"][ni].pop("mesh",None)
    g.setdefault("extras",{})["wp06o2"]={"studMaterial":stud_mat,"removedNodes":len(removed),"removedTriangles":732000}
    newjs=json.dumps(g,ensure_ascii=False,separators=(",",":")).encode(); newjs+=b" "*((-len(newjs))%4)
    out=(struct.pack("<III",0x46546C67,2,12+8+len(newjs)+8+len(bin_data))+
         struct.pack("<II",len(newjs),0x4E4F534A)+newjs+struct.pack("<II",len(bin_data),0x004E4942)+bin_data)
    dst.write_bytes(out); print(dst.name,"orig",len(b),"new",len(out),"removed nodes",len(removed))
strip_glb(models/"2026-static.glb",OUT/"2026-static-nostuds.glb",16)
strip_glb(models/"2126-static.glb",OUT/"2126-static-nostuds.glb",16)
