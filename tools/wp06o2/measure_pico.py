import subprocess,time,os,re,json,math
from pathlib import Path
ADB=r"E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe"
ROOT=Path(r"E:\TokyoPlatformXR"); OUT=ROOT/"logs"/"WP-06O-2"; RAW=OUT/"raw"; SHOTS=OUT/"shots"
PKG="com.pasukalu.tokyoplatformxr.o2"; BASE="com.pasukalu.tokyoplatformxr"; ACTION=BASE+".WP06A1_CMD"
def adb(*args,timeout=120):
    return subprocess.run([ADB,"-s","emulator-5554",*map(str,args)],capture_output=True,timeout=timeout,text=True,encoding="utf-8",errors="replace").stdout.strip()
def shell(s,timeout=120): return adb("shell",s,timeout=timeout)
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
        r={"n":n,"appHz":hz,"dtP50":pct(.5),"dtP95":pct(.95),"dtP99":pct(.99),"dtMax":round(max(samples)/1e6,3),
           "over50":sum(1 for x in samples if x>50e6),"over100":sum(1 for x in samples if x>100e6)}
    else:r={"n":0,"appHz":None,"dtP50":None,"dtP95":None,"dtP99":None,"dtMax":None,"over50":0,"over100":0}
    mem=pss(); r["pssMiB"]=mem[0]; r["rssMiB"]=mem[1]
    print(name,r,flush=True); return r
def waitload(era,timeout=300):
    dl=time.time()+timeout
    while time.time()<dl:
        time.sleep(4); log=adb("logcat","-d","-s","WP06A1:I","AndroidRuntime:E")
        if f"LOAD_OK era={era}" in log: return [l for l in log.splitlines() if f"LOAD_OK era={era}" in l][-1]
        if "LOAD_FAIL" in log or "FATAL EXCEPTION" in log: return "FAIL"
    return "TIMEOUT"
load=waitload(2026); print("LOAD",load,flush=True); time.sleep(8)
log=adb("logcat","-d"); (RAW/"startup-sample.log").write_text(log,encoding="utf-8")
print("TACTILE",[l.strip() for l in log.splitlines() if "TACTILE" in l or "O2TEST" in l][-10:],flush=True)
shot("o2-2026-idle.png")
res={"idle":[],"states":{}}
for i in range(1,4): res["idle"].append(measure(f"o2_idle_{i}",30))
# interactions
b("menu_open"); time.sleep(1); shot("o2-menu.png"); b("menu_close"); time.sleep(0.5)
b("item_pickup"); time.sleep(1); shot("o2-held.png"); b("item_drop"); time.sleep(0.5)
b("sit","--es seat seat_2026_north_west"); time.sleep(1); shot("o2-seated.png"); b("stand"); time.sleep(0.5)
b("reset_spawn"); time.sleep(0.5)
# views 1-4
for v in (1,2,3,4):
    b("o2_view",f"--ei v {v}"); time.sleep(2); shot(f"o2-view-{v:02d}.png")
b("reset_spawn"); time.sleep(0.5)
# movement 30s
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
