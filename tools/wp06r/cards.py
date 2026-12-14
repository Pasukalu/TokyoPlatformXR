"""只读复制地面三张 PNG，合成独立 GLB 控制板和原生实例行。不修改原车站。"""
from pathlib import Path
from PIL import Image
import json,struct,io,copy
t=Path(__file__).parent
assets=Path('research/WP-06R-worktree/a3/app/src/main/assets')
src=Path('pico-spatial/app/src/main/assets/models/2026-static.glb').open('rb');src.seek(12)
n=struct.unpack('<II',src.read(8))[0]; j=json.loads(src.read(n)); start=src.tell()+8
gl=dict(asset=dict(version='2.0'),scenes=[dict(nodes=[0])],scene=0,nodes=[dict(mesh=0)],meshes=[dict(primitives=[])],materials=[],accessors=[],images=[],textures=[],bufferViews=[],extensionsUsed=['KHR_materials_emissive_strength','KHR_materials_unlit'])
raw=bytearray()
def blob(b):
    off=len(raw);raw.extend(b);raw.extend(b'\0'*(-len(raw)%4))
    gl['bufferViews'].append(dict(buffer=0,byteOffset=off,byteLength=len(b)))
    return len(gl['bufferViews'])-1
def data(v,typ,k=5126,box=False):
    a=dict(bufferView=blob(struct.pack('<'+('f' if k==5126 else 'H')*len(v),*v)),componentType=k,type=typ,count=len(v)//(int(typ[-1]) if typ!='SCALAR' else 1))
    if box:a.update(min=[min(v[r::3]) for r in range(3)],max=[max(v[r::3]) for r in range(3)])
    gl['accessors'].append(a);return len(gl['accessors'])-1
def tex(b):
    gl['images'].append(dict(bufferView=blob(b),mimeType='image/png'));i=len(gl['textures']);gl['textures'].append(dict(source=i));return dict(index=i)
def grey(k):
    buf=io.BytesIO();Image.new('RGB',(16,16),(k,k,k)).save(buf,'PNG');return tex(buf.getvalue())
def orig(i):
    id=j['textures'][i]['source'];bv=j['bufferViews'][j['images'][id]['bufferView']];src.seek(start+bv['byteOffset']);return tex(src.read(bv['byteLength']))
g=grey(118);black=grey(0);diff,norm,mr=[orig(i) for i in (4,5,6)]
field=json.loads(Path('logs/WP-06R/evidence/field.json').read_text())
idx=data([0,1,2,0,2,3],'SCALAR',5123)
uv=data([0,1,1,1,1,0,0,0],'VEC2')
colors=data([.18,.18,.18,1]*4,'VEC4')
def panel(row,col,mat,vc=False,tan=False,up=False):
    x=(col-2.5)*.225;y=(1.5-row)*.212
    pts=[a for dx,dy in ((-1,-1),(1,-1),(1,1),(-1,1)) for a in (x+dx*.100,y+dy*.095,-1.43)]
    attr=dict(POSITION=data(pts,'VEC3',box=True),NORMAL=data(([0,1,0] if up else [0,0,1])*4,'VEC3'),TEXCOORD_0=uv)
    if tan:attr['TANGENT']=data([1,0,0,-1]*4,'VEC4')
    if vc:attr['COLOR_0']=colors
    mat['name']='r%dc%d'%(row+1,col+1)
    gl['meshes'][0]['primitives'].append(dict(attributes=attr,indices=idx,material=len(gl['materials'])))
    gl['materials'].append(mat)
def base(v=.18):
    return dict(pbrMetallicRoughness=dict(baseColorFactor=[v,v,v,1],roughnessFactor=.68,metallicFactor=0))
for i in range(6):
    mat=base(1 if i in [1,2] else .18)
    if i==1:mat['pbrMetallicRoughness']['baseColorTexture']=g
    if i in [3,4]:
        mat['emissiveFactor']=[.18]*3
        mat['extensions']=dict(KHR_materials_emissive_strength=dict(emissiveStrength=i-3))
    if i==5:mat['extensions']=dict(KHR_materials_unlit={})
    panel(0,i,mat,vc=i==2)
for i in range(6):
    mat=base();p=mat['pbrMetallicRoughness']
    p['baseColorFactor']=[.50288646,.68668531,1,1];p['baseColorTexture']=diff
    if i not in [1,3]:mat['normalTexture']=dict(**norm,scale=.6)
    if i not in [2,3]:p['metallicRoughnessTexture']=mr
    if i==5:mat['extensions']=dict(KHR_materials_unlit={})
    panel(1,i,mat,tan=i==4)
for i in range(6):
    mat=base()
    if i in (1,2):mat['occlusionTexture']=dict(**black,strength=1 if i==1 else 0)
    if i==3:mat['pbrMetallicRoughness']['metallicFactor']=1
    if i==4:mat['pbrMetallicRoughness']['roughnessFactor']=.05
    if i==5:mat['doubleSided']=True
    panel(2,i,mat)
for i in range(6):
    mat=base()
    if i>0:
        era='daylight' if i<=3 else 'afterlight'
        point=(i-1)%3 if i<=3 else (0 if i==4 else 2)
        vals=field[era]['samples'][point]['EoverPi']
        mat['emissiveFactor']=[.18*v*(1 if i<=3 else 1.28) for v in vals]
    panel(3,i,mat,up=True)
gl['buffers']=[dict(byteLength=len(raw))]
s=json.dumps(gl,separators=(',',':')).encode();s+=b' '*(-len(s)%4)
b=struct.pack('<4sIIII',b'glTF',2,28+len(s)+len(raw),len(s),0x4e4f534a)+s+struct.pack('<II',len(raw),0x004e4942)+raw
(assets/'models/r6.glb').write_bytes(b)
Path('logs/WP-06R/evidence/cards-layout.json').write_text(json.dumps(gl,indent=1))
def patch(f,a,b):
    p=assets.parent/'java/com/pasukalu/tokyoplatformxr/runtime'/f
    s=p.read_text('utf8')
    if b in s:return
    assert s.count(a)==1,a
    p.write_text(s.replace(a,b),encoding='utf8')
patch('AssetManager.kt','val uri = era.assetUriFor(tier)','val uri = "asset://models/r6.glb"')
patch('WorldSceneController.kt','"r_view" -> rView(intent.getIntExtra("v",1))','''"r_view" -> rView(intent.getIntExtra("v",1))
                "r_cards" -> {
                    val p=headPoseProvider.latestPose ?: return
                    Meter.mode="view"
                    hudEntity?.enabled=false;fallbackMenuEntity?.enabled=false
                    worldRoot!!.components[TransformComponent::class.java]?.apply{ setPosition(p.position); setQuaternion(p.rotation) }
                    runCatching{chart.instances(stageRoot!!,p.position,p.rotation)}.onFailure{Log.e("R6TEST","INST_FAIL $it")}
                    Log.i("R6TEST","CARDS $p")
                }
                "r_light" -> {
                    val on=intent.getIntExtra("v",1)==1
                    assetManager.activeSunEntity?.enabled=on
                    Log.i("R6TEST","KEY $on")
                }''')
patch('Chart.kt','    fun show(stage:', '''    fun instances(stage:Entity,pos:Vector3,rot:Quat){
        val m=UnlitMaterial.create(BlendingMode.OPAQUE);res.add(m)
        m.setBaseColor(Color4(.95f,.66f,.12f,1f))
        val sphere=MeshResource.createSphere(.028f);res.add(sphere)
        val row=MeshInstancesResource.create("test_studs",(0..7).map{i->
            MeshInstancesResource.Instance("r$i",com.pico.spatial.core.math.Transform(
                Vector3((i-3.5f)*.118f,-.49f,-1.43f),EulerAngles(0f,0f,0f),Vector3(1f,1f,1f)))
        })
        res.add(row)
        val e=Entity();root=e
        e.components.set(TransformComponent(pos,rot,Vector3(1f,1f,1f)))
        val model=ModelComponent(sphere,m);model.meshInstances=row
        e.components.set(model);stage.addChild(e)
        Log.i("R6TEST","INSTANCES 8")
    }
    fun show(stage:''')
print('cards GLB',len(b))

