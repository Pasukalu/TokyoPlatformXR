import zipfile,json,hashlib
from pathlib import Path
ROOT=Path(r"E:\TokyoPlatformXR"); z=ROOT/"reports/WP-06O-2-review-bundle.zip"
v=json.loads((ROOT/"reports/WP-06O-2-review-bundle.verify.json").read_text(encoding="utf-8"))
with zipfile.ZipFile(z) as zf: internal=zf.read("WP-06O-2-review-bundle/FILE-LIST.md").decode()
head=f"""# WP-06O-2 文件清单与 SHA256

- 审查包：`reports/WP-06O-2-review-bundle.zip`
- 字节：{v['zipBytes']} B（{v['zipMB']} MiB）
- SHA256：`{v['zipSha256']}`
- 校验：`reports/WP-06O-2-review-bundle.verify.json`（ok={v['ok']}，entries={v['entriesInZip']}，missing={v['missing']}，secretHits={v['secretHits']}）
- 审查包内 `FILE-LIST.md` / `MANIFEST.json` 含全部 {v['entriesInZip']} 个条目的逐文件 SHA256。
- 排除：GLB、APK、research worktree、VRChat 生成网格资产（309.5 MB）、全量 Unity 日志、账号凭据。

## 顶层交付物

| 文件 | 字节 | SHA256 |
|---|---:|---|
"""
for rel in ("reports/WP-06O-2-report.md","reports/WP-06O-2-review-bundle.zip","STATUS.md","AGENTS.md","docs/ROADMAP.md",
            "tools/wp06o2/tactile-instances.json","tools/wp06o2/extract_tactile.py",
            "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/items/ItemSystem.kt",
            "vrc-world-test/Assets/TokyoPlatform/Editor/WP06O2Probe.cs",
            "vrc-world-test/Assets/TokyoPlatform/WP06O2/Probe.unity"):
    p=ROOT/rel
    if p.is_file():
        head+=f"| `{rel}` | {p.stat().st_size} | `{hashlib.sha256(p.read_bytes()).hexdigest()}` |\n"
head+="\n## 包内文件清单（与 ZIP 的 FILE-LIST.md 一致）\n\n"+"\n".join(internal.splitlines()[1:])+"\n"
(ROOT/"reports/WP-06O-2-FILE-LIST.md").write_text(head,encoding="utf-8")
print("external list",len(head))
