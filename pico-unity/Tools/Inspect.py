"""只读检查本地 Android 包里的实际清单、架构、原生库与签名。"""
from pathlib import Path
import os, subprocess, hashlib, json, zipfile, re
root=Path(__file__).resolve().parents[2]
apk=root/'builds/UNITY-XR/Koenji-XR.apk'
tools=Path(r'E:\XR-Dev\Memento-Android\SDK\build-tools\36.0.0')
java=Path(r'E:\XR-Dev\Memento-Android\Java\jdk-17.0.21.1+2\bin\java.exe')
log=root/'logs/UNITY-XR'
def run(*args):
    return subprocess.check_output(args,encoding='utf8',errors='replace')
with zipfile.ZipFile(apk) as z:
    entries=z.namelist()
    native=[x for x in entries if x.startswith('lib/') and x.endswith('.so')]
    abi=sorted({x.split('/')[1]for x in native})
    assert abi==['arm64-v8a'],abi
    for name in ['libunity.so','libil2cpp.so','libPxrPlatform.so','libopenxr_loader.so']:
        assert 'lib/arm64-v8a/'+name in native,name
badging=run(tools/'aapt.exe','dump','badging',apk)
xml=run(tools/'aapt.exe','dump','xmltree',apk,'AndroidManifest.xml')
signature=run(java,'-jar',tools/'lib/apksigner.jar','verify','--verbose',apk)
pkg=re.search("package: name='([^']+)'",badging)[1]
assert pkg=='com.pasukalu.tokyoplatform.xr'
sdk=int(re.search("targetSdkVersion:'([0-9]+)'",badging)[1])
assert sdk in (35,36),sdk
out=dict(package=pkg,target=sdk,activity=re.findall("launchable-activity: name='([^']+)'",badging),abi=abi,
        libs=native,manifest=[x.strip() for x in xml.splitlines() if re.search('picovr|pico\\.|openxr|handtracking|hand_tracking|pvr\\.',x,re.I)],
        signature=signature.splitlines(),bytes=apk.stat().st_size,sha256=hashlib.sha256(apk.read_bytes()).hexdigest())
(log/'package.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf-8')
print(pkg,sdk,abi,out['activity'],out['bytes'],out['sha256'])

