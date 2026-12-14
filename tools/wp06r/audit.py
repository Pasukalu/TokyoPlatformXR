"""只读解析 GLB / manifest、计算线性色与纹理共享量、独立复算三维光场与二维表示。"""
from pathlib import Path
from hashlib import sha256
from collections import Counter
import json,struct,math,io,random
from PIL import Image,ImageStat
R=Path('logs/WP-06R/evidence')
src=Path('pico-spatial/app/src/main/assets/models')
def save(n,x):
    (R/(n+'.json')).write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
def decode(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def assets(y):
    manifest=json.loads((src/(y+'-full-manifest.json')).read_text('utf-8-sig'))
    f=(src/(y+'-static.glb')).open('rb')
    assert f.read(4)==b'glTF'
    f.seek(12);n=struct.unpack('<II',f.read(8))[0];j=json.loads(f.read(n));start=f.tell()+8
    imgs={};info=[];records={}
    for i,m in enumerate(j['images']):
        bv=j['bufferViews'][m['bufferView']]
        f.seek(start+bv.get('byteOffset',0));raw=f.read(bv['byteLength'])
        im=Image.open(io.BytesIO(raw))
        sig=sha256(raw).hexdigest()
        imgs[sig]=(len(raw),im.width*im.height*4)
        info.append(dict(id=i,w=im.width,h=im.height,sha=sig,mode=im.mode,bytes=len(raw)))
        if i not in [q.get('source') for q in j['textures']]:continue
    def px(i):
        id=j['textures'][i]['source'];bv=j['bufferViews'][j['images'][id]['bufferView']]
        f.seek(start+bv.get('byteOffset',0));im=Image.open(io.BytesIO(f.read(bv['byteLength']))).convert('RGB')
        s=ImageStat.Stat(im);hist=im.histogram()
        linear=[sum(decode(k/255)*hist[256*ch+k] for k in range(256))/(im.width*im.height) for ch in range(3)]
        return dict(encodedMean=s.mean,median=s.median,extrema=s.extrema,linearMean=linear)
    counts=Counter();fields=manifest['materialRecords'];mats=j['materials']
    for m in mats:
        p=m.get('pbrMetallicRoughness',{}); nm=m.get('name')
        srcmat=fields[nm]['source']
        for key in ('normalTexture','occlusionTexture','emissiveTexture'):counts[key]+=int(key in m)
        for key in ('baseColorTexture','metallicRoughnessTexture'):counts[key]+=int(key in p)
        counts['doubleSided']+=int(m.get('doubleSided',False));counts[m.get('alphaMode','OPAQUE')]+=1
        counts['zeroStrengthNonzeroEmitter']+=int(m.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',1)==0 and max(m.get('emissiveFactor',[0]))>0)
        counts['sourceColorOver1']+=int(max(srcmat['colorLinear'])>1);counts['sourceRoughOver1']+=int(srcmat['roughness']>1)
        if srcmat.get('finish') in ('floor','edge'):
            rec=dict(material=m,original={k:srcmat[k] for k in ('finish','roughness','metalness','colorLinear','normalScale')})
            for key in ('normalTexture','occlusionTexture','baseColorTexture','metallicRoughnessTexture'):
                slot=m.get(key,p.get(key))
                if slot:rec[key]=px(slot['index'])
            if 'baseColorTexture' in rec:
                rgb=[x*y for x,y in zip(rec['baseColorTexture']['linearMean'],p.get('baseColorFactor',[1]*4))]
                rec['linearAlbedo']=rgb;rec['linearY']=sum(a*b for a,b in zip(rgb,[.2126,.7152,.0722]))
            records[nm]=rec
    att=Counter();primitives=0
    for mesh in j['meshes']:
        for p in mesh['primitives']:
            att.update(p['attributes'].keys());primitives+=1
    save('glb-'+y,dict(geom=manifest['counts'],primitives=primitives,attributes=att,materials=len(mats),slots=counts,detailed=records,images=len(info),uniqueImages=len(imgs),imageBytes=sum(r[0] for r in imgs.values()),rgba8=sum(r[1] for r in imgs.values()),notes=manifest['notes'],exts=j.get('extensionsUsed',[])))
    return imgs
a,b=assets('2026'),assets('2126')
save('shared',dict(count=len(a.keys()&b.keys()),embeddedBytes=sum(a[k][0] for k in a.keys()&b.keys()),rgba8Bytes=sum(a[k][1] for k in a.keys()&b.keys())))
def sat(x):return max(0,min(x,1))
def smooth(a,b,x):
    v=sat((x-a)/(b-a));return (3-2*v)*v*v
def probe(data,p,n,atlas=False):
    uv=[max(0,min(m,(x+.185*k-o)*2)) for x,k,o,m in zip(p,n,(-7.75,-.75,-55.75),(31,11,223))]
    ix,iy,iz=map(int,uv);fx,fy,fz=[q-int(q) for q in uv];out=[0.]*3
    for dim,k in enumerate(n):
        if not k:continue
        face=2*dim+int(k<0)
        for z,zf in [(iz,1-fz),(min(iz+1,223),fz)]:
            for y,yf in [(iy,1-fy),(min(iy+1,11),fy)]:
                for x,xf in [(ix,1-fx),(min(ix+1,31),fx)]:
                    off=((z//8*12+y)*1536+z%8*192+face*32+x) if atlas else ((z*12+y)*192+face*32+x)
                    col=struct.unpack_from('<3e',data,off*8)
                    for ch in range(3):out[ch]+=k*k*zf*yf*xf*col[ch]
    x,y,z=p
    w=sat(smooth(6.4,8,abs(x))+smooth(51,56,abs(z))+smooth(3.9,5,y)+smooth(.3,1.8,-y))
    return [v*(1-w)+w*(lo+(hi-lo)*(.5*n[1]+.5)) for v,lo,hi in zip(out,(.125,.098,.082),(.48,.57,.73))]
def check(name):
    data=Path('upstream/tokyo-platform/public/'+name+'.bin').read_bytes()
    assert len(data)==4128768
    low=1e9;high=-1;bad=0
    for r,g,b,a in struct.iter_unpack('<4e',data):
        assert a==1;bad+=int(not math.isfinite(r+g+b));low=min(low,r,g,b);high=max(high,r,g,b)
    atlas=bytearray(len(data));stride=192*8
    for z in range(224):
        for y in range(12):
            k=(z*12+y)*stride;target=((z//8*12+y)*8+z%8)*stride
            atlas[target:target+stride]=data[k:k+stride]
    rng=random.Random(601);err=0.
    for i in range(4096):
        p=[rng.uniform(-8,8),rng.uniform(-1,5),rng.uniform(-56,56)]
        n=[rng.uniform(-1,1) for _ in range(3)];n=[k/math.hypot(*n) for k in n]
        err=max(err,max(abs(x-y) for x,y in zip(probe(data,p,n),probe(atlas,p,n,True))))
    assert err<1e-6 and bad==0
    return dict(sha=sha256(data).hexdigest(),bytes=len(data),rgbMin=low,rgbMax=high,nonfinite=bad,atlasTests=4096,maxAbsError=err,samples=[dict(p=p,n=n,EoverPi=probe(data,p,n)) for p,n in [((2.36,0,10.26),(0,1,0)),((3.18,0,9.05),(0,1,0)),((0,3.8,15),(0,-1,0)),((0,2.5,4),(0,0,1)),((0,1.5,0),(1,0,0))]])
save('field',{n:check(n) for n in ['daylight','afterlight']})
mcp=json.loads(Path('logs/WP-06E-R2/editor-gui7/tools-list.json').read_text('utf-8-sig'))
save('xbird-inventory',dict(source='WP-06E-R2/editor-gui7/tools-list.json',count=len(mcp),selected=[v['name'] for v in mcp if any(k in v['name'] for k in ['material','shader','bundle','performance','texture','scene_graph'])]))

