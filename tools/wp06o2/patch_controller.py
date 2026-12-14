import json,math
from pathlib import Path
W=Path(r"E:\TokyoPlatformXR\research\WP-06O-2-worktree"); P=W/"app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/WorldSceneController.kt"
s=P.read_text(encoding="utf-8")
def sub(a,b):
    global s
    assert s.count(a)==1,(a,s.count(a)); s=s.replace(a,b,1)
# field
sub("    private var facilities: Facilities? = null\n","    private var facilities: Facilities? = null\n    private var tactile: TactileInstances? = null\n")
# attach instances after item parent integration
sub("            items.attachInitialItems(currentEra, wRoot)\n            Log.i(\"O1TEST\",\"INITIAL \"+items.debugState())",
"""            items.attachInitialItems(currentEra, wRoot)
            Log.i("O1TEST","INITIAL "+items.debugState())
            tactile = TactileInstances(appContext)
            tactile?.attach(wRoot)
            Log.i("O2TEST","TACTILE_STATS " + (tactile?.stats() ?: "none"))""")
# frame tick
sub("        items.debugOnFrameTick()\n","        items.debugOnFrameTick()\n        tactile?.update(hmdPose?.position, playerAnchor)\n")
# dispose
sub("        runCatching { facilities?.dispose() }\n","        runCatching { facilities?.dispose() }\n        runCatching { tactile?.dispose() }\n")
# commands
sub('                "o1_orphan" -> o1Orphan()\n',
'''                "o1_orphan" -> o1Orphan()
                "o2_view" -> o2View(intent.getIntExtra("v",1))
                "o2_force_lod" -> { tactile?.forceLod(intent.getIntExtra("level",0)); Log.i("O2TEST","FORCE_LOD "+tactile?.stats()) }
                "o2_info" -> Log.i("O2TEST","INFO " + (tactile?.stats() ?: "none"))
''')
# view method
views=json.loads(Path(r"E:\TokyoPlatformXR\tools\wp06r\views.json").read_text(encoding="utf-8"))
lines=[]
for v in views:
    p=v["p"]; x,y,z=[a-b for a,b in zip(v["q"],p)]
    pitch=math.atan2(y,math.hypot(x,z)); yaw=math.atan2(-x,-z)
    lines.append(f'            {int(v["id"])} -> floatArrayOf({p[0]}f,{p[1]}f,{p[2]}f,{pitch}f,{yaw}f)')
method='''    private fun o2View(index: Int) {
        val a = when (index) {
'''+"\n".join(lines)+'''
            else -> return
        }
        val pose = headPoseProvider.latestPose ?: return
        val reverse = Quat(Vector3(1f, 0f, 0f), -a[3]).times(Quat(Vector3(0f, 1f, 0f), -a[4]))
        val q = pose.rotation.times(reverse)
        val d = q.rotateVector(Vector3(a[0], a[1], a[2]))
        val hp = pose.position
        val origin = Vector3(hp.x - d.x, hp.y - d.y, hp.z - d.z)
        hudEntity?.enabled = false
        fallbackMenuEntity?.enabled = false
        controlPanelEntity?.enabled = false
        worldRoot?.components[TransformComponent::class.java]?.apply {
            setPosition(origin)
            setQuaternion(q)
        }
        Log.i("O2TEST", "VIEW $index origin=$origin lod=" + (tactile?.stats() ?: "none"))
    }

    private fun o1ParentOnly() {'''
assert "    private fun o1ParentOnly() {" in s
s=s.replace("    private fun o1ParentOnly() {",method,1)
P.write_text(s,encoding="utf-8")
print("controller patched, views",len(views))
