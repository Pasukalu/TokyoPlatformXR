from pathlib import Path
L=Path(r"E:\TokyoPlatformXR\logs\WP-06O-2")
L.mkdir(parents=True,exist_ok=True)
txt="""WP-06O-2 GLB 三角形统计（材质 16）
2026-static.glb                 studs 732000 triangles, 42 primitives
2026-static-nostuds.glb         studs 0 triangles (42 nodes removed, BIN retained)
2126-static.glb                 studs 732000 triangles, 42 primitives
2126-static-nostuds.glb         studs 0 triangles (42 nodes removed, BIN retained)
Total station triangles 2026: 1,492,113 -> 760,113 after stud removal (-49.06%)
Total station triangles 2126: 2,351,363 -> 1,619,363 after stud removal (-31.13%)
"""
(L/"glb-stats.txt").write_text(txt,encoding="utf-8")
(L/"rollback-readme.md").write_text("""# WP-06O-2 回滚

1. 恢复 `backups/WP-06O-2-pre/pico-src.zip`、`glb/`、`vrc-tokyoplatform.zip`、`apk/`。
2. 正式 PICO 只改 `ItemSystem.kt` 的父节点 guard；可用 `logs/WP-06O-2/item-parent-guard.patch` 反向恢复。
3. 删除实验：`research/WP-06O-2-worktree`、`vrc-world-test/Assets/TokyoPlatform/WP06O2`、`tools/wp06o2`。
4. 正式 GLB/场景未被替换；实验 `.o2` 已卸载。
""",encoding="utf-8")
p=Path(r"E:\TokyoPlatformXR\tools\wp06o2\build_bundle.py"); s=p.read_text(encoding="utf-8")
s=s.replace('add("02-extraction","tools/wp06o2/extract_tactile.py",ROOT/"tools/wp06o2/extract_tactile.py")\n','')
s=s.replace('"raw/o2_moving.log","raw/o2_moving.log"','"raw/o2_moving.log"')
p.write_text(s,encoding="utf-8")
print("fixed")
