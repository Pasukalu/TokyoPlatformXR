from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\research\WP-06O-2-worktree\app\src\main\java\com\pasukalu\tokyoplatformxr\runtime\WorldSceneController.kt")
s=p.read_text(encoding="utf-8")
def sub(a,b):
    global s
    assert s.count(a)==1,(a,s.count(a)); s=s.replace(a,b,1)
sub('                "o2_view" -> o2View(intent.getIntExtra("v",1))',
'''                "o2_view" -> try { o2View(intent.getIntExtra("v",1)) } catch (t: Throwable) { Log.e("O2TEST", "VIEW_FAIL", t) }''')
sub("        if (stageRoot == null) return\n        frameTickCount += 1","        if (stageRoot == null) return\n        if (Meter.mode == \"view\") return\n        frameTickCount += 1")
sub("        val pose = headPoseProvider.latestPose ?: return\n        val reverse","        val pose = headPoseProvider.latestPose ?: return\n        Meter.mode = \"view\"\n        val reverse")
s=s.replace('        Log.i("O2TEST", "VIEW $index origin=$origin " + (tactile?.stats() ?: "none"))','        Log.i("O2TEST", "VIEW $index origin=$origin " + (tactile?.stats() ?: "none"))')
p.write_text(s,encoding="utf-8")
print("view patched")
