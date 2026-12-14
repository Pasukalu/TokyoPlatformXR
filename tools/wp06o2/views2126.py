import subprocess,time,os,re
from pathlib import Path
ADB=r"E:\XR-Dev\PICO\sdk\6.3\emulator\system-images\platform-tools\adb.exe"
ROOT=Path(r"E:\TokyoPlatformXR"); OUT=ROOT/"logs"/"WP-06O-2"; SHOTS=OUT/"shots"
PKG="com.pasukalu.tokyoplatformxr.o2"; BASE="com.pasukalu.tokyoplatformxr"; ACTION=BASE+".WP06A1_CMD"
def adb(*args,timeout=120):
 return subprocess.run([ADB,"-s","emulator-5554",*map(str,args)],capture_output=True,timeout=timeout,text=True,encoding="utf-8",errors="replace").stdout.strip()
def shell(s,timeout=120):return adb("shell",s,timeout=timeout)
def b(n,e=""):shell(f"am broadcast -a {ACTION} -p {PKG} --es cmd {n} {e}")
def shot(n):
 p=SHOTS/n
 with open(p,"wb") as f:subprocess.run([ADB,"-s","emulator-5554","exec-out","screencap","-p"],stdout=f,timeout=90)
 print("SHOT",n,os.path.getsize(p),flush=True)
# 当前仍在 .o2
b("switch_era","--ei era 2126")
dl=time.time()+300; load="TIMEOUT"
while time.time()<dl:
 time.sleep(4); log=adb("logcat","-d","-s","WP06A1:I","AndroidRuntime:E")
 if "LOAD_OK era=2126" in log:
  load=[l for l in log.splitlines() if "LOAD_OK era=2126" in l][-1]; break
 if "LOAD_FAIL" in log or "FATAL EXCEPTION" in log: load="FAIL"; break
print("LOAD2126",load,flush=True)
time.sleep(7)
shot("o2-2126-idle.png")
for v in (5,6):
 b("o2_view",f"--ei v {v}"); time.sleep(2); shot(f"o2-view-{v:02d}.png")
log=adb("logcat","-d"); (OUT/"view2126.log").write_text(load+"\n"+log,encoding="utf-8")
# 恢复正式包：强制停实验包并卸载，启动生产包
shell(f"am force-stop {PKG}"); adb("uninstall",PKG,timeout=90)
shell(f"am force-stop {BASE}"); shell(f"am start -n {BASE}/com.pasukalu.tokyoplatformxr.platform.LaunchActivity")
print("PRODUCTION_RESTARTED",flush=True)
