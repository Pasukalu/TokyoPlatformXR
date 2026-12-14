"""仅运行包名带 .r2 / .r3 的独立实验。在已选定的官方模拟器上串行运行。"""
from pathlib import Path
from PIL import Image
import os,sys,subprocess,time,json,re,shutil
device='emulator-5554'
base='com.pasukalu.tokyoplatformxr'
log=Path('logs/WP-06R')
raw=log/'raw'
ev=log/'evidence'
def adb(*args,timeout=45):
    return subprocess.run(['adb','-s',device,*map(str,args)],check=True,stdout=subprocess.PIPE,timeout=timeout).stdout.decode('utf-8','replace').strip()
def shell(s):return adb('shell',s)
def gate():
    res=subprocess.run([shutil.which('pico-cli'),'device','list','--format','json'],capture_output=True,timeout=45)
    assert any(d['id']==device and d['type']=='emulator' and d['state']=='device' for d in json.loads(res.stdout)['data']['devices'])
    assert shell('getprop ro.kernel.qemu')=='1'
def setup(v):
    global pkg,version
    assert v in (2,3)
    pkg=base+'.r'+str(v);version=v
def trace():
    pid=shell('pidof '+pkg)
    assert pid.isnumeric(),('no pid',pkg)
    return adb('logcat','-d','--pid',pid,'-s','R6TEST:I','WP06A1:I','AndroidRuntime:E')
def cmd(name,extras=''):
    return shell(f'am broadcast -a {base}.WP06A1_CMD -p {pkg} --es cmd {name} '+extras)
def start(v,install=True,flag=''):
    setup(v);gate()
    if install:
        apk=Path(f'research/WP-06R-worktree/a{v}/app/build/outputs/apk/debug/app-debug.apk')
        assert apk.stat().st_size>450000000
        print(adb('install','-r',apk,timeout=140),flush=True)
    if v==3:
        assert flag in ('normal','nomenu','nohud','bare')
        adb('shell',f"run-as {pkg} sh -c 'mkdir -p files && echo {flag} > files/r6boot'")
    print(shell(f'am start -n {pkg}/{base}.platform.LaunchActivity'),flush=True)
    time.sleep(5)
    waitload(2026)
def waitload(y):
    for i in range(65):
        lines=trace().splitlines()
        ok=[s for s in lines if f'LOAD_OK era={y}' in s]
        if ok:
            print(ok[-1],flush=True);time.sleep(6);return
        if i%6==0:print(lines[-1:] or '...',flush=True)
        if any('LOAD_FAIL' in s for s in lines):raise RuntimeError(lines[-3:])
        time.sleep(5)
    raise TimeoutError('LOAD_OK')
def shot(name):
    gate()
    assert pkg in shell('dumpsys activity activities |grep topResumedActivity')
    dest=(log/'shots'/(name+'.png')).resolve()
    p=subprocess.run([shutil.which('pico-cli'),'capture','screenshot','--device',device,'--out',str(dest)],capture_output=True,timeout=55)
    if p.returncode: raise RuntimeError(p.stdout[-350:],p.stderr[-350:])
    with Image.open(dest) as im:
        assert im.format=='PNG';im.load();print(name,im.size,flush=True)
def sample(name,secs=10):
    time.sleep(2.5)
    cmd('r_start','--es test '+name)
    time.sleep(secs)
    cmd('r_stop')
    time.sleep(.35)
    tr=trace()
    lines=[s for s in tr.splitlines() if 'R6TEST' in s and (' '+name+' ' in s or s.endswith(' '+name))]
    assert any('END '+name+' ' in s for s in lines),('missing',name,tr[-400:])
    (ev/(name+'.log')).write_text('\n'.join(lines)+'\n',encoding='utf8')
    (ev/(name+'.xrt')).write_text(shell("dumpsys xrtruntime info_only | grep -E 'Compositor fps|Recommended view|main_app_package|STEREO_PROJECTION' |head -5"))
    mem=shell('dumpsys meminfo '+pkg)
    (ev/(name+'.mem')).write_text('\n'.join(q for q in mem.splitlines() if re.search(r'TOTAL|Graphics|GL mtrack|EGL mtrack|Native Heap|Java Heap',q)))
    print(lines[-1],flush=True)
def diagnostics(label):
    for kind,op in [('gfx','dumpsys gfxinfo '+pkg+' framestats'),('sf','dumpsys SurfaceFlinger --latency'),('render','dumpsys SurfaceFlinger |grep -m 1 GLES: || echo N_A'),('metrics','getprop graphics.gpu.profiler.support')]:
        (raw/(label+'-'+kind+'.txt')).write_text(shell(op),encoding='utf8')
    (raw/(label+'-trace.txt')).write_text(trace(),encoding='utf8')
def stop():
    assert pkg in (base+'.r2',base+'.r3')
    shell('am force-stop '+pkg)
if __name__=='__main__' and sys.argv[1]=='a2':
    start(2);cmd('panel_visible','--ez visible false')
    time.sleep(2)
    shot('a2-start')
    for i in range(3):sample('a2_'+str(i))
    out=adb('logcat','-d','-s','PxrMetric:I')
    (raw/'pxr2.txt').write_text('\n'.join(s for s in out.splitlines() if 'Pkg=com.pico.spatial.runtime,' in s),encoding='utf8')
    diagnostics('a2');stop()
