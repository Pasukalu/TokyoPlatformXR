from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\research\WP-06O-2-worktree\app\src\main\java\com\pasukalu\tokyoplatformxr\runtime\TactileInstances.kt")
s=p.read_text(encoding="utf-8")
a='''            val mesh10 = MeshResource.createCylinder(0.0115f, 0.0055f).also { meshes.add(it) }
            val mesh6 = MeshResource.createCone(0.0125f, 0.0055f).also { meshes.add(it) }
            val mesh4 = MeshResource.createBox(Vector3(0.022f, 0.0055f, 0.022f), 0f).also { meshes.add(it) }'''
b='''            val mesh10 = MeshResource.createCylinder(0.0115f, 0.0055f).also { meshes.add(it); it.toGlobal() }
            val mesh6 = MeshResource.createCone(0.0125f, 0.0055f).also { meshes.add(it); it.toGlobal() }
            val mesh4 = MeshResource.createBox(Vector3(0.022f, 0.0055f, 0.022f), 0f).also { meshes.add(it); it.toGlobal() }'''
assert a in s
s=s.replace(a,b)
p.write_text(s,encoding="utf-8")
print("toGlobal patched")
