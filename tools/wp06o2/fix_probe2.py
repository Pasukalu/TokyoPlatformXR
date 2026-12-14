from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\vrc-world-test\Assets\TokyoPlatform\Editor\WP06O2Probe.cs")
s=p.read_text(encoding="utf-8")
s=s.replace("var m=new Mesh{name=name};m.CombineMeshes","var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.CombineMeshes")
p.write_text(s,encoding="utf-8")
print("patched index format")
