from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\research\WP-06O-2-worktree\app\src\main\java\com\pasukalu\tokyoplatformxr\runtime\TactileInstances.kt")
s=p.read_text(encoding="utf-8")
s=s.replace("        private const val CULL_METERS = 110f\n","        private const val CULL_METERS = 110f\n        // 样板阶段：只渲染两个相邻区域，避免在正式资产尚未完成分区前一次性替换整站。\n        private val SAMPLE_REGIONS = setOf(\"R_06\", \"R_07\")\n")
s=s.replace("            for ((regionId, all) in byRegion) {\n","            for ((regionId, all) in byRegion) {\n                if (regionId !in SAMPLE_REGIONS) continue\n")
s=s.replace('Log.i(TAG, "TACTILE_ATTACHED instances=$total regions=${byRegion.size} parts=${parts.size} ms=${(System.nanoTime() - t0) / 1_000_000} root=${root.id}")',
            'Log.i(TAG, "TACTILE_ATTACHED total=$total sampleRegions=${SAMPLE_REGIONS} instances=${parts.sumOf { it.resource.count }} parts=${parts.size} ms=${(System.nanoTime() - t0) / 1_000_000} root=${root.id}")')
p.write_text(s,encoding="utf-8")
print("sample regions patched")
