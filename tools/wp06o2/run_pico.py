import subprocess,time,os,re,json,math
from pathlib import Path
ADB=r"E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe"
ROOT=Path(r"E:\TokyoPlatformXR"); OUT=ROOT/"logs"/"WP-06O-2"; RAW=OUT/"raw"; SHOTS=OUT/"shots"
for d in (RAW,SHOTS): d.mkdir(parents=True,exist_ok=True)
PKG="com.pasukalu.tokyoplatformxr.o2"; BASE="com.pasukalu.tokyoplatformxr"; ACT=PKG+"/com.pasukalu.tokyoplatformxr.platform.LaunchActivity"; ACTION=BASE+".WP06A1_CMD"
API=ROOT/"research/WP-06O-2-worktree"/"app"/"build"/"outputs"/"apk"/"debug"/"app-debug.apk"
def adb(*args,timeout=90):
    return subprocess.run([ADB,"-s","emulator-5554",*map(str,args)],capture_output=True,timeout=timeout,text=True,encoding="utf-8",errors="replace").stdout.strip()
def shell(s,timeout=90): return adb("shell",s,timeout=timeout)
def b(name,extras=""): shell(f"am broadcast -a {ACTION} -p {PKG} --es cmd {name} {extras}")
def shot(n):
    p=SHOTS/n
    with open(p,"wb") as f: subprocess.run([ADB,"-s","emulator-5554","exec-out","screencap","-p"],stdout=f,timeout=90)
    print("SHOT",n,os.path.getsize(p),flush=True)
def pss():
    t=shell(f"dumpsys meminfo {PKG}"); m=re.search(r"TOTAL PSS:\s+(\d+)\s+TOTAL RSS:\s+(\d+)",t)
    return (round(int(m.group(1))/1024,1),round(int(m.group(2))/1024,1)) if m else (None,None)
def measure(name,secs):
    adb("logcat","-c"); b("o1_begin",f"--es test {name}"); time.sleep(secs); b("o1_end"); time.sleep(0.8)
    log=adb("logcat","-d"); (RAW/(name+".log")).write_text(log,encoding="utf-8")
    samples=[]
    for line in log.splitlines():
        if "R6TEST" in line and (" S "+name+" ") in line:
            p=line.split(" S "+name+" ",1)
            for tok in p[1].split(";"):
                v=tok.split(",")
                if len(v)>=4:
                    try:samples.append(int(v[0]))
                    except:pass
    if samples:
        n=len(samples); hz=round(n*1e9/sum(samples),2); ss=sorted(samples)
        pct=lambda q: round(ss[min(n-1,max(0,math.ceil(q*n)-1))]/1e6,3)
        p50,p95,p99=pct(.5),pct(.95),pct(.99)
        mx=round(max(samples)/1e6,3); c50=sum(1 for x in samples if x>50e6); c100=sum(1 for x in samples if x>100e6)
    else: n=0;hz=p50=p95=p99=mx=None;c50=c100=0
    mem=pss(); print(name,{"n":n,"Hz":hz,"P50":p50,"P95":p95,"P99":p99,"max":mx,">50":c50,">100":c100,"PSS":mem[0]},flush=True)
    return {"n":n,"appHz":hz,"dtP50":p50,"dtP95":p95,"dtP99":p99,"dtMax":mx,"over50":c50,"over100":c100,"pssMiB":mem[0],"rssMiB":mem[1]}
def waitload(era,timeout=280):
    dl=time.time()+timeout
    while time.time()<dl:
        time.sleep(4); log=adb("logcat","-d","-s","WP06A1:I","AndroidRuntime:E")
        if f"LOAD_OK era={era}" in log: return [l for l in log.splitlines() if f"LOAD_OK era={era}" in l][-1]
        if "LOAD_FAIL" in log or "FATAL EXCEPTION" in log: return "FAIL"
    return "TIMEOUT"
print(adb("install","-r",str(API),timeout=180),flush=True)
shell(f"am force-stop {PKG}"); shell(f"am force-stop {BASE}"); shell(f"pm grant {PKG} com.picovr.permission.HAND_TRACKING")
adb("logcat","-c"); shell(f"am start -n {ACT}"); time.sleep(8)
for _ in range(3): shell("input keyevent KEYCODE_BACK"); time.sleep(0.6)
load=waitload(2026); print("LOAD",load,flush=True); time.sleep(8)
log=adb("logcat","-d"); (RAW/"startup.log").write_text(log,encoding="utf-8")
print("TACTILE",[l.strip() for l in log.splitlines() if "O2TEST" in l or "TACTILE" in l][:10],flush=True)
shot("o2-2026-idle.png")
res={"idle":[],"states":{}}
for i in range(1,4): res["idle"].append(measure(f"o2_idle_{i}",30))
# LOD 强制测量
for lvl in (0,1,2):
    b("o2_force_lod",f"--ei level {lvl}"); time.sleep(1); res["states"][f"lod{lvl}"]=measure(f"o2_lod{lvl}",10)
# 六个固定机位
for v in (1,2,3,4):
    b("o2_view",f"--ei v {v}"); time.sleep(2); shot(f"o2-view-{v:02d}.png")
# 2026 菜单/拾取/座椅烟雾
b("menu_open"); time.sleep(1); shot("o2-menu.png"); b("menu_close"); time.sleep(0.5)
b("item_pickup"); time.sleep(1); shot("o2-held.png"); b("item_drop"); time.sleep(0.5)
b("sit","--es seat seat_2026_north_west"); time.sleep(1); shot("o2-seated.png"); b("stand"); time.sleep(0.5)
# 移动 30s
b("test_move","--ef fwd 1 --ei durMs 30000"); res["states"]["moving"]=measure("o2_moving",30); b("test_stop_move"); time.sleep(0.5); shot("o2-moving.png")
# 2126
b("switch_era","--ei era 2126"); time.sleep(2); load2126=waitload(2126); print("LOAD2126",load2126,flush=True); time.sleep(7)
shot("o2-2126-idle.png")
for v in (5,6):
    b("o2_view",f"--ei v {v}"); time.sleep(2); shot(f"o2-view-{v:02d}.png")
res["states"]["era2126"]=measure("o2_2126",30)
(OUT/"summary.json").write_text(json.dumps(res,ensure_ascii=False,indent=2),encoding="utf-8")
log=adb("logcat","-d"); (OUT/"functional.log").write_text((json.dumps(res,ensure_ascii=False,indent=2)+"\n"+load+"\n"+load2126+"\n"+log),encoding="utf-8")
print(json.dumps(res,ensure_ascii=False,indent=2),flush=True)
