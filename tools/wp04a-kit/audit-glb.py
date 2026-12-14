"""Read-only GLB pilot audit. No third-party packages."""
import json, struct, sys
from pathlib import Path

def audit(p):
    data=p.read_bytes()
    if len(data)<20: raise ValueError("short GLB")
    magic,version,total=struct.unpack_from("<4sII",data)
    if (magic,version,total)!=(b"glTF",2,len(data)): raise ValueError("invalid header")
    n,typ=struct.unpack_from("<I4s",data,12)
    if typ!=b"JSON" or 20+n>len(data): raise ValueError("invalid JSON chunk")
    doc=json.loads(data[20:20+n])
    mats=doc.get("materials",[])
    refs=doc.get("textures",[])
    counts=dict(baseColor=0,normal=0,roughMetal=0,ao=0,emissive=0)
    for m in mats:
        pbr=m.get("pbrMetallicRoughness",{})
        for role,info in [
            ("baseColor",pbr.get("baseColorTexture")),("normal",m.get("normalTexture")),
            ("roughMetal",pbr.get("metallicRoughnessTexture")),("ao",m.get("occlusionTexture")),
            ("emissive",m.get("emissiveTexture"))]:
            if info is not None:
                if not 0<=info["index"]<len(refs): raise ValueError("texture index out of range")
                counts[role]+=1
    return dict(file=str(p),bytes=len(data),nodes=len(doc.get("nodes",[])),meshes=len(doc.get("meshes",[])),
                materials=len(mats),images=len(doc.get("images",[])),textureSlots=counts,
                texturedPilotPass=all(counts[k]>0 for k in ("baseColor","normal","roughMetal","ao")))

if __name__=="__main__":
    results=[audit(Path(x)) for x in sys.argv[1:]]
    if not results: raise SystemExit("Supply GLB paths")
    print(json.dumps(results,indent=2))
    sys.exit(0 if all(x["texturedPilotPass"] for x in results) else 2)
