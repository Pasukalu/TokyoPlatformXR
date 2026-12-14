"""仅从本机原始记录提取白名单字段。禁止直接打包 raw/。"""
from pathlib import Path
from hashlib import sha256
from difflib import unified_diff
import json,re,subprocess
L=Path('logs/WP-06R');E=L/'evidence';R=L/'raw';B=L/'rollback'
def lines(f):
    b=(R/f).read_bytes()
    return b.decode('utf-16' if b[:2]==b'\xff\xfe' else 'utf-8-sig','replace').splitlines()
def save(f,s): (E/f).write_text(s.rstrip()+'\n',encoding='utf8')
def structured(f,d): save(f,json.dumps(d,ensure_ascii=False,indent=2))
def digest(f):return sha256(f.read_bytes()).hexdigest()
def filtered(f,p):return [s for s in lines(f) if re.search(p,s) and len(s)<460]
unity=filtered('unity.log',r'^R6 (?:device|era|persistent|reopened|build|shader)|^Total compressed size|^Bundle Name: scene|^\s+[\d.]+ (?:kb|mb).*WP06R/(?:F20|F21|Station.shader)|^Compressed shader .TokyoPlatform/WP06R/Station|d3d11 \(total internal programs: 228|^Batchmode quit|^Exiting batchmode|^Aborting batchmode')
unity+=filtered('sdk.log',r'Unity 版本|已打开场景|LayersSetup|OnVRCSDKBuildRequested|VRCWorldAssetExporter|RunExportSceneResource|本地世界构建通过')
save('unity-build.log','\n'.join(unity))
save('original.log','\n'.join(s for s in lines('original.log') if len(s)<180 and re.match(r"^(\d\d \[|\s+\d+,|  'ANGLE|\])",s)))
a=[]
for n in ['gradle2','gradle3','gradle-cards','gradle-fixes']:
    a+=[n]+filtered(n+'.log',r'BUILD SUCCESSFUL|^> Task :app:(assembleDebug|compileDebugKotlin|compileReleaseKotlin|packageDebug)\b|^.+actionable tasks')
save('gradle.log','\n'.join(a))
a=set()
for f in list(R.glob('*-trace.txt'))+[R/'bench2.txt',R/'fullrun.txt',R/'cards.txt']:
    a.update(s for s in filtered(f.name,r'LOAD_(?:START|OK) era=|R6TEST.*(?:MODE |VIEW |CHART|MATERIAL|KEY |INSTANCES|CARDS)') if re.match('^12-14 ',s))
save('pico-actions.log','\n'.join(sorted(a)))
save('android-counters.log','\n'.join(m+' '+str(filtered(m+'-gfx.txt','Total frames rendered'))+' SurfaceFlinger --latency '+str(lines(m+'-sf.txt')[:1]) for m in ['a2','a3']))
def obj(name):return json.loads('\n'.join(lines('editor/'+name+'.json')))
def message(name):
    s=obj(name)['result']['content'][0]['text']
    return json.loads(s[s.index('{'):])
m=message('get_material_capabilities');v=message('analyze_scene_performance')
info=dict(server=obj('init')['result']['serverInfo'],tools=obj('inventory'),support=m['feature_support'],limitations=m['limitations'],nodes=m['stable_shadergraph']['node_count'],geometry=v['dimensions']['geometry']['summary'],pack=message('get_pack_status'),bytes=Path('research/WP-06R-worktree/editor/r6.bundle').stat().st_size)
structured('xbird-live.json',info)
save('native-error.log','\n'.join(filtered('native.log',r'(?i)sqlite.*(?:21|misuse)')[-3:]))
p=Path('pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr');diff=[];hashes={}
for name in ['content/HomeStage.kt','ui/SpatialMenu.kt','runtime/WorldSceneController.kt']:
    f=p/name;old=B/f.name
    hashes[f.as_posix()]={'before':digest(old),'after':digest(f)}
    diff.extend(unified_diff(old.read_text('utf-8-sig').splitlines(True),f.read_text('utf-8-sig').splitlines(True),'a/'+f.as_posix(),'b/'+f.as_posix()))
save('interaction.patch',''.join(diff))
sc=Path('vrc-world-test/Assets/TokyoPlatform/Scenes/TokyoPlatformXR.unity')
hashes[sc.as_posix()]={'before':json.loads((B/'before.json').read_text('utf-8-sig'))[0]['Hash'].lower(),'after':digest(sc)}
assert hashes[sc.as_posix()]['before']==hashes[sc.as_posix()]['after']
up=['git','-C','upstream/tokyo-platform']
hashes['upstream']={'sha':subprocess.check_output(up+['rev-parse','HEAD']).decode().strip(),'clean':not subprocess.check_output(up+['status','--porcelain'])}
assert hashes['upstream']=={'sha':'77e10dba6e52ea762614c1d0130e032cb2667e5c','clean':True}
structured('scope.json',hashes)
print(len(a),len(unity),info['server'],len(info['tools']),info['nodes'],info['geometry'],info['bytes'])
