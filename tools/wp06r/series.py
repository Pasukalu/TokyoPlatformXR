"""A3 正反序消融、真机位与独立材质卡。仅对隔离的调试 APK 发包。"""
import bench as b
import time,sys,re
def metrics(name):
    out=b.adb('logcat','-d','-s','PxrMetric:I')
    f=b.ev/(name+'.log')
    stamps=[s[0:18] for s in f.read_text().splitlines() if 'BEGIN ' in s or 'END ' in s]
    assert len(stamps)==2,stamps
    lines=[s for s in out.splitlines() if stamps[0]<=s[:18]<=stamps[1] and 'FPS=' in s and 'Pkg=com.pico.spatial.runtime,' in s]
    (b.ev/(name+'.pxr')).write_text('\n'.join(lines)+'\n')
def pair(mode,name,secs=8):
    b.cmd('r_mode','--es test '+mode)
    b.sample(name,secs);metrics(name)
def views(ids):
    for i in ids:
        b.cmd('r_view','--ei v '+str(i));time.sleep(1.65)
        b.shot('pico-%02d'%i)
def normal():
    b.cmd('menu_close')
    for n in range(2):
        modes=['base','none','nohover','noray','noitems','quiet','move']
        for m in (modes if n==0 else modes[::-1]):pair(m,'a3_'+m+str(n))
    b.cmd('r_mode','--es test base')
    b.cmd('menu_open');time.sleep(2)
    for i,m in enumerate(['base','noray','noray','base']):
        pair(m,'a3_open'+m+str(i))
    b.cmd('menu_close');b.cmd('r_mode','--es test base')
    pair('base','a3_base2')
    b.diagnostics('series')
def visual():
    views([1,2,3,4])
    b.cmd('r_mode','--es test base')
    b.cmd('switch_era','--ei era 2126')
    time.sleep(5);b.waitload(2126);views([5,6])
    b.diagnostics('views')
def chart():
    b.cmd('r_view','--ei v 1')
    for m in ['ref','emit','muted','reset','hdr']:
        b.cmd('r_chart','--es test '+m);time.sleep(2)
        print(b.trace().splitlines()[-1],flush=True)
        b.shot('chart-'+m)
    b.diagnostics('chart')
def boot(flag):
    b.stop()
    time.sleep(2)
    b.start(3,False,flag)
    b.cmd('menu_close')
    b.shot('boot-'+flag)
    for i in range(3):pair('base','a3_'+flag+str(i),9)
    b.diagnostics(flag)
if __name__=='__main__':
    b.setup(3)
    for arg in sys.argv[1:]:
        if arg=='normal':normal()
        elif arg=='views':visual()
        elif arg=='chart':chart()
        elif arg=='wait':b.waitload(2026)
        elif arg=='stop':b.stop()
        else:boot(arg)
