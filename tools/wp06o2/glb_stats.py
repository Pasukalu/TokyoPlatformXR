import json,struct
from pathlib import Path
for f,mat in [(r"E:\TokyoPlatformXR\pico-spatial\app\src\main\assets\models\2026-static.glb",16),(r"E:\TokyoPlatformXR\tools\wp06o2\2026-static-nostuds.glb",16),(r"E:\TokyoPlatformXR\pico-spatial\app\src\main\assets\models\2126-static.glb",16),(r"E:\TokyoPlatformXR\tools\wp06o2\2126-static-nostuds.glb",16)]:
 b=Path(f).read_bytes(); jlen=struct.unpack_from("<I",b,12)[0]; g=json.loads(b[20:20+jlen].decode("utf-8","replace")); acc=g["accessors"]; meshes=g["meshes"]; nodes=g["nodes"]
 tris=0; refs=0
 for n in nodes:
  mi=n.get("mesh")
  if mi is None: continue
  for prim in meshes[mi]["primitives"]:
   if prim.get("material")==mat:
    idx=prim.get("indices"); tris+=acc[idx]["count"]//3; refs+=1
 print(Path(f).name,tris,"prims",refs)
