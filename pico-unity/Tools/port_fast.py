"""将 FAST-01 静态场景和交互实体转成纯 Unity XR。拒绝在源工程写入。"""
import re, json, hashlib, collections, shutil
from pathlib import Path
pr=Path(__file__).resolve().parents[1]
root=pr.parent
a=root/'research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform'
arch=root/'builds/FAST-01/vrc-source/Candidate.unity'
assert hashlib.sha256(arch.read_bytes()).hexdigest()=='7da298f7be74a28181303ee8df38e61d777822a1c53a74c168992e2193007762'
s=arch.read_text(encoding='utf-8-sig')
out=pr/'Assets/StationData'
assert pr.name=='pico-unity' and not (out/'Base.unity').exists(), '已迁移。重新生成须用干净的独立工程。'
DOC=re.compile(r'(?m)^--- !u!(\d+) &(-?\d+)( stripped)?\n([\s\S]*?)(?=^--- !u!|\Z)')
docs={i:(k,h or '',b) for k,i,h,b in DOC.findall(s)}
def ref(b,k):
 m=re.search(r'  '+k+r': \{fileID: (-?\d+)',b);return m[1] if m else '0'
names={i:re.search(r'  m_Name: (.*)',b)[1] for i,(k,h,b) in docs.items() if k=='1'}
t={i:(ref(b,'m_GameObject'),ref(b,'m_Father'))for i,(k,h,b) in docs.items() if k=='4'}
def path(i):
 if i not in t:return ''
 o,p=t[i]; return (path(p)+'/'+names.get(o,'STRIP')).lstrip('/')

meta={}
for p in a.rglob('*.meta'):
    m=re.search('^guid: ([0-9a-f]+)',p.read_text(encoding='utf-8-sig'),re.M)
    if m:meta[m[1]]=p.with_suffix('')
live={i:b for k,i,h,b in DOC.findall((a/'Astra02Candidate/Candidate.unity').read_text(encoding='utf-8-sig')) if k=='23'}
keep=set()
for i,(o,p) in t.items():
    q=path(i)
    if o=='0' or q in ['WorldRoot','DirectionalLight_Sun'] or q.startswith(('WorldRoot/Era20','WorldRoot/Era21','WorldRoot/SharedInteraction','WorldRoot/SpawnAndRecovery')):
        # 旧的 Udon / VRChat 说明板不迁入头显。交互托盘与按钮模型单独保留。
        if '/LocalGuideSideBoard' not in q:keep.update((i,o))
for i,(k,h,b) in docs.items():
    if k in ('1001','1660057539','29','104','157','196') or (k in ('23','33','65','108') and ref(b,'m_GameObject') in keep):keep.add(i)
def clean(m):return m[0] if m[1] in keep else ''
data=['%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n']
overrides={}
for i,(k,h,b) in docs.items():
    if i not in keep:continue
    if k in ('4','1','1660057539'):
        b=re.sub(r'(?m)^  - (?:component: )?\{fileID: (-?\d+)\}\n',clean,b)
        b=re.sub(r'm_Children:\n  m_',r'm_Children: []\n  m_',b)
        b=re.sub(r'm_Layer: \d+','m_Layer: 0',b)
        b=re.sub(r'm_TagString: .+','m_TagString: Untagged',b)
    if k=='23' and i in live:
        # 独立道具恢复原本专属的表盘/纸张材质，车站覆盖来自快照。
        b=re.sub(r'  m_Materials:\n(?:  - .*\n)+',re.search(r'  m_Materials:\n(?:  - .*\n)+',live[i])[0],b)
    if k=='1001':
        def override(m):
            meshid,pref,material=m.groups()
            overrides.setdefault(pref,{})[meshid]=material
            return ''
        b=re.sub(r'    - target: \{fileID: (-?\d+), guid: (\w+),\s+type: 3\}\n      propertyPath: m_Materials.Array.data\[0\]\n      value: *\n      objectReference: \{fileID: 2100000, guid: (\w+), type: 2\}\n',override,b)
    if k=='104':b=re.sub(r'm_SkyboxMaterial: .*','m_SkyboxMaterial: {fileID: 0}',b)
    data.append(f'--- !u!{k} &{i}{h}\n'+b)
scene=''.join(data)
assert sum(map(len,overrides.values()))==11669
assert not re.search(r'\bVRC|Udon|m_Script:',scene)
refs=lambda b:set(re.findall(r'guid: ([0-9a-f]{32})',b)) - {'0000000000000000f000000000000000','0000000000000000e000000000000000'}
pending=refs(scene)
files={}
for pref,slots in overrides.items():
    text=meta[pref].read_text(encoding='utf-8-sig')
    def slot(m):
        k=m[2]
        if k not in slots:return m[0]
        return m[1]+slots.pop(k)
    text=re.sub(r'(--- !u!23 &(-?\d+)\nMeshRenderer:\n(?:(?!^---).)*?m_Materials:\n  - \{fileID: 2100000, guid: )\w{32}',slot,text,flags=re.S|re.M)
    assert not slots,len(slots)
    files[meta[pref]]=text
    pending.update(refs(text))
for p in [*a.glob('Materials/TokyoSky*.mat'),*a.rglob('*.wav'),*a.glob('Astra02/Shaders/*.cginc')]:files[p]=None
seen=set()
while pending:
    g=pending.pop()
    if g in seen:continue
    seen.add(g)
    if g not in meta:raise KeyError((g, [s for s in scene.splitlines() if g in s][:2]))
    p=meta[g]
    if p in files:continue
    assert p.suffix in ('.mat','.asset','.shader','.png','.wav'),p
    files[p]=None
    if p.suffix=='.mat':pending.update(refs(p.read_text(encoding='utf-8-sig')))
counts=collections.Counter(str(p.suffix) for p in files)
print('依赖已闭合',counts,flush=True)
for p,text in files.items():
    d=out/p.relative_to(a)
    d.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(str(p)+'.meta',str(d)+'.meta')
    if text:d.write_text(text,encoding='utf-8')
    elif not d.is_file() or d.stat().st_size!=p.stat().st_size:shutil.copyfile(p,d)
(out/'Base.unity').write_text(scene,encoding='utf-8')
(pr/'Tools/port.json').write_text(json.dumps(dict(sha256=hashlib.sha256(arch.read_bytes()).hexdigest(),count=counts,stationMaterials=11669,sceneComponents=collections.Counter(k for i,(k,h,b) in docs.items() if i in keep)),indent=2))
print('迁移完成')

