"""仅在 research 生成隔离的测试包。生产工程只读。"""
from pathlib import Path
from zipfile import ZipFile
import sys,shutil
t=Path(__file__).parent
src=Path('pico-spatial')
v=int(sys.argv[1]); assert v in (2,3)
out=Path('research/WP-06R-worktree')/('a'+str(v))
out.mkdir(exist_ok=True,parents=True)
for f in ['settings.gradle.kts','local.properties','build.gradle.kts','gradle.properties','gradlew.bat','gradlew']:
    shutil.copyfile(src/f,out/f)
shutil.copytree(src/'gradle',out/'gradle',dirs_exist_ok=True)
app=out/'app';app.mkdir(exist_ok=True)
if v==2:
    with ZipFile('backups/WP-06A-3-pre/pico-spatial-src-wp06a2.zip') as z:
        for i in z.infolist():
            if i.is_dir():continue
            dest=app/i.filename
            assert dest.resolve().is_relative_to(app.resolve())
            if dest.suffix=='.glb' and dest.exists() and dest.stat().st_size==i.file_size:continue
            z.extract(i,app)
    with ZipFile('reports/WP-06A-2-review-bundle.zip') as z:
        gradle=z.read(next(p for p in z.namelist() if p.endswith('/app/build.gradle.kts'))).decode('utf-8-sig')
else:
    shutil.copytree(src/'app/src',app/'src',dirs_exist_ok=True,ignore=lambda p,ns:[f for f in ns if f.endswith('.glb') and (app/'src'/Path(p).relative_to(src/'app/src')/f).exists()])
    gradle=(src/'app/build.gradle.kts').read_text(encoding='utf-8-sig')
gradle=gradle.replace('applicationId = "com.pasukalu.tokyoplatformxr"',f'applicationId = "com.pasukalu.tokyoplatformxr.r{v}"')
assert f'tokyoplatformxr.r{v}' in gradle
(app/'build.gradle.kts').write_text(gradle+'\ntasks.matching { it.name.contains("Release") }.configureEach { enabled = false }\n',encoding='utf-8')
base=app/'src/main/java/com/pasukalu/tokyoplatformxr'
if v==3:
    # 先恢复测量时保存的三份 UI 源码，再注入计时器。仅改动隔离副本。
    for name in ['content/HomeStage.kt','ui/SpatialMenu.kt','runtime/WorldSceneController.kt']:
        saved=Path('logs/WP-06R/rollback')/Path(name).name
        shutil.copyfile(saved,base/name)
def read(path):return (base/path).read_text(encoding='utf-8-sig')
def write(path,data):(base/path).write_text(data,encoding='utf-8')
def sub(c,a,b):
    assert c.count(a)==1,(a,c.count(a))
    return c.replace(a,b)
shutil.copyfile(t/'Meter.kt',base/'runtime/Meter.kt')
c=read('runtime/WorldSceneController.kt')
h=read('content/HomeStage.kt')
c=sub(c,'fun onFrameTick() {','''fun onFrameTick() {
        Meter.before()
        try { tickR() } finally { Meter.after() }
    }
    private fun tickR() {''')
h=sub(h,'fun HomeStage() {','''fun HomeStage() {
    androidx.compose.runtime.SideEffect { com.pasukalu.tokyoplatformxr.runtime.Meter.side++ }''')
cmd='''when (cmd) {
                "r_start" -> Meter.begin(intent.getStringExtra("test") ?: "base")
                "r_stop" -> Meter.stop()
'''
if v==3:
    exec((t/'a3.py').read_text(encoding='utf-8'))
c=sub(c,'when (cmd) {',cmd)
write('runtime/WorldSceneController.kt',c)
write('content/HomeStage.kt',h)
print('Prepared',out)
