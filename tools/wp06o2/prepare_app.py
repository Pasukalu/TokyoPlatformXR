from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\research\WP-06O-2-worktree\app\build.gradle.kts")
s=p.read_text(encoding="utf-8-sig")
s=s.replace('applicationId = "com.pasukalu.tokyoplatformxr"','applicationId = "com.pasukalu.tokyoplatformxr.o2"')
s=s.replace('versionName = "0.6.3-wp06a3"','versionName = "0.6.3-wp06o2"')
p.write_text(s,encoding="utf-8")
print("appid/version patched")
