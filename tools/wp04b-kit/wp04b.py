"""WP-04B: constrained static GLB pilot (WP-04A sample format only).
No input overwrite. Uses Pillow for PNG; no graphics API, network, or editor.
"""
import argparse, collections, copy, hashlib, io, json, math, struct
from pathlib import Path
from PIL import Image


def require(ok, msg):
    if not ok: raise ValueError(msg)

def load(path):
    raw=path.read_bytes(); magic,ver,size=struct.unpack_from('<4sII',raw)
    require((magic,ver,size)==(b'glTF',2,len(raw)), 'Invalid GLB header')
    n,tag=struct.unpack_from('<I4s',raw,12); require(tag==b'JSON','No JSON chunk')
    d=json.loads(raw[20:20+n]); size,tag=struct.unpack_from('<I4s',raw,20+n)
    require(tag==b'BIN\0' and 28+n+size==len(raw),'Unexpected chunks')
    require(len(d['buffers'])==1 and 'uri' not in d['buffers'][0], 'Embedded buffer required')
    b=raw[28+n:]; views=[]
    for v in d['bufferViews']:
        off=v.get('byteOffset',0); end=off+v['byteLength']
        require(v['buffer']==0 and 0<=off<=end<=len(b),'Buffer view out of range')
        views.append(b[off:end])
    return d,views

def save(path,d,views):
    blob=bytearray()
    for v,data in zip(d['bufferViews'],views):
        blob.extend(b'\0'*(-len(blob)%4)); v['byteOffset']=len(blob); v['byteLength']=len(data); blob.extend(data)
    d['buffers'][0]['byteLength']=len(blob); blob.extend(b'\0'*(-len(blob)%4))
    j=json.dumps(d,ensure_ascii=False,separators=(',',':'),allow_nan=False).encode(); j+=b' '*(-len(j)%4)
    path.write_bytes(struct.pack('<4sII',b'glTF',2,28+len(j)+len(blob))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(blob),b'BIN\0')+blob)

def clamp(x): return min(1,max(0,x))
def srgb_decode(x): return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def srgb_encode(x): return 12.92*x if x<=.0031308 else 1.055*x**(1/2.4)-.055

def image_for(d,views,i):
    im=d['images'][i]; require(im.get('mimeType')=='image/png','Only embedded PNG supported')
    return Image.open(io.BytesIO(views[im['bufferView']])).convert('RGBA')

def put_image(d,views,i,im):
    # Exact RGB preservation when alpha is fully opaque.
    if im.getchannel('A').getextrema()==(255,255): im=im.convert('RGB')
    out=io.BytesIO(); im.save(out,format='PNG',compress_level=6)
    views[d['images'][i]['bufferView']]=out.getvalue()

def bake_unique(d,views,info,fn):
    t=info['index']; image=d['textures'][t]['source']; im=image_for(d,views,image)
    # Clone image/texture before baking to avoid mutating shared semantic slots.
    oldv=d['images'][image]['bufferView']; v=len(views); views.append(views[oldv]); d['bufferViews'].append(copy.deepcopy(d['bufferViews'][oldv]))
    newim=copy.deepcopy(d['images'][image]); newim['bufferView']=v; i=len(d['images']); d['images'].append(newim)
    tex=copy.deepcopy(d['textures'][t]); tex['source']=i; info['index']=len(d['textures']); d['textures'].append(tex)
    put_image(d,views,i,fn(im))

def fix_materials(d,views):
    changes=[]
    for i,m in enumerate(d['materials']):
        p=m.get('pbrMetallicRoughness',{}); c=p.get('baseColorFactor',[1]*4)
        if any(not 0<=x<=1 for x in c):
            require(len(c)==4 and all(math.isfinite(x) and x>=0 for x in c) and c[3]<=1 and 'baseColorTexture' in p,'Unsupported out-of-range baseColor')
            def bake(im):
                bands=im.split(); luts=[[round(255*srgb_encode(clamp(srgb_decode(v/255)*f))) for v in range(256)] for f in c[:3]]
                return Image.merge('RGBA',tuple(bands[j].point(luts[j]) for j in range(3))+(bands[3],))
            bake_unique(d,views,p['baseColorTexture'],bake); p['baseColorFactor']=[1,1,1,c[3]]
            changes.append({'material':i,'baseColorFactor_before':c,'method':'sRGB decode, linear multiply, clip, sRGB encode; alpha unchanged'})
        r=p.get('roughnessFactor',1)
        if not 0<=r<=1:
            require(math.isfinite(r) and r>=0 and 'metallicRoughnessTexture' in p,'Unsupported out-of-range roughness')
            def bake_r(im):
                rr,g,b,a=im.split(); return Image.merge('RGBA',(rr,g.point([round(255*clamp(v/255*r)) for v in range(256)]),b,a))
            bake_unique(d,views,p['metallicRoughnessTexture'],bake_r); p['roughnessFactor']=1
            changes.append({'material':i,'roughnessFactor_before':r,'method':'multiply G and clip; other channels unchanged'})
        require(0<=p.get('metallicFactor',1)<=1,'Unsupported metallicFactor')
    return changes

def compact_textures(d):
    # WP04A uses only core material slots and emissive-strength extension.
    infos=[]
    for m in d['materials']:
        require(set(m.get('extensions',{}))<= {'KHR_materials_emissive_strength'},'Unsupported material extension')
        for k in ('normalTexture','occlusionTexture','emissiveTexture'):
            if k in m: infos.append(m[k])
        for k in ('baseColorTexture','metallicRoughnessTexture'):
            if k in m.get('pbrMetallicRoughness',{}): infos.append(m['pbrMetallicRoughness'][k])
    ts=sorted({v['index'] for v in infos}); remap={old:new for new,old in enumerate(ts)}
    for v in infos:v['index']=remap[v['index']]
    d['textures']=[d['textures'][i] for i in ts]
    ims=sorted({t['source'] for t in d['textures']}); remap={old:new for new,old in enumerate(ims)}
    for t in d['textures']: t['source']=remap[t['source']]
    d['images']=[d['images'][i] for i in ims]

def resize_surfaces(d,views,limit):
    result=[]
    if limit==0:return result
    # No resampling of normals: leave full-resolution normal maps for this pilot.
    # Preserve sign/Canvas textures, alpha and UV transforms. Resize only known neutral surface color/mask maps.
    by_image=collections.defaultdict(list)
    for t in d['textures']:by_image[t['source']].append(t.get('name',''))
    for i,names in by_image.items():
        if not all(n.startswith('neutral_') and n.endswith(('_color','_roughness','_ao')) for n in names):continue
        im=image_for(d,views,i); old=im.size
        if max(old)<=limit:continue
        im.thumbnail((limit,limit),Image.Resampling.LANCZOS); put_image(d,views,i,im)
        result.append({'image':i,'names':names,'before':old,'after':im.size})
    return result

CT={5120:('b',1),5121:('B',1),5122:('h',2),5123:('H',2),5125:('I',4),5126:('f',4)}
DIM={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def accessor(d,views,i):
    a=d['accessors'][i]; require('sparse' not in a and a['type'] in DIM,'Sparse/matrix accessor unsupported'); v=d['bufferViews'][a['bufferView']]; data=views[a['bufferView']]
    fmt,width=CT[a['componentType']]; n=DIM[a['type']]; item=width*n; stride=v.get('byteStride',item); off=a.get('byteOffset',0); count=a['count']
    require(count>0 and stride>=item and off+(count-1)*stride+item<=len(data),'Invalid accessor range')
    if stride==item: raw=data[off:off+count*item]
    else: raw=b''.join(data[off+j*stride:off+j*stride+item] for j in range(count))
    return a,raw,fmt*n

def rows(d,views,i):
    a,raw,fmt=accessor(d,views,i); return list(struct.iter_unpack('<'+fmt,raw))

def add_access(d,views,raw,template,count,mins,maxs,target):
    a={k:template[k] for k in ('componentType','type','normalized') if k in template}; a.update(bufferView=len(views),count=count,min=mins,max=maxs)
    d['bufferViews'].append({'buffer':0,'byteOffset':0,'byteLength':len(raw),'target':target}); views.append(raw); d['accessors'].append(a); return len(d['accessors'])-1

def ensure_indices(d,views):
    for m in d['meshes']:
        for p in m['primitives']:
            require(p.get('mode',4)==4,'Only triangles supported')
            if 'indices' not in p:
                n=d['accessors'][p['attributes']['POSITION']]['count'];require(n>0 and n%3==0,'Unindexed triangle count invalid')
                fmt='H' if n<=65535 else 'I';ct=5123 if fmt=='H' else 5125
                p['indices']=add_access(d,views,struct.pack('<'+fmt*n,*range(n)),{'componentType':ct,'type':'SCALAR'},n,[0],[n-1],34963)

def partition_batch(d,views,cell,maxverts):
    require(not any(k in d for k in ('animations','skins','cameras')), 'Static pilot only')
    require(len(d['scenes'])==1 and len(d['scenes'][0]['nodes'])==1,'One root required')
    root=d['nodes'][d['scenes'][0]['nodes'][0]]; require(set(root)<= {'name','children'},'Root must be identity')
    groups=collections.OrderedDict(); before=0; tri=0; spanning=[]
    for ni in root['children']:
        node=d['nodes'][ni]; require(set(node)<= {'name','mesh'},'Only flat world-baked mesh nodes supported')
        mesh=d['meshes'][node['mesh']]; require(len(mesh['primitives'])==1 and set(mesh)<= {'name','primitives'},'Single static primitive required')
        p=mesh['primitives'][0]; require(set(p)<= {'attributes','indices','mode','material'} and p.get('mode',4)==4 and 'indices' in p,'Indexed triangles only')
        attr=p['attributes']; pos=rows(d,views,attr['POSITION']); n=len(pos); before+=1
        require(all(math.isfinite(x) for row in pos for x in row),'Non-finite position')
        ix=[r[0] for r in rows(d,views,p['indices'])]; require(len(ix)%3==0 and all(isinstance(x,int) and 0<=x<n for x in ix),'Invalid triangle indices'); tri+=len(ix)//3
        lo=[min(x[k] for x in pos) for k in range(3)]; hi=[max(x[k] for x in pos) for k in range(3)]
        # Use X/Z cells, grid centred around origin; never assign a long mesh by centroid alone.
        l=tuple(math.floor((lo[k]+cell/2)/cell) for k in (0,2)); h=tuple(math.floor((hi[k]+cell/2-1e-7)/cell) for k in (0,2))
        sig=tuple((k,d['accessors'][i]['componentType'],d['accessors'][i]['type'],d['accessors'][i].get('normalized',False)) for k,i in sorted(attr.items()))
        mat=d['materials'][p['material']]; isolated=l!=h or mat.get('alphaMode','OPAQUE')=='BLEND' or n>maxverts
        if l!=h:spanning.append({'name':node.get('name'),'min':lo,'max':hi})
        key=('single',ni) if isolated else ('cell',l,p['material'],sig)
        # Split batch before vertex budget; single oversize source remains unchanged.
        if key[0]=='cell':
            base=key; part=0
            while base+(part,) in groups and sum(x[3] for x in groups[base+(part,)])+n>maxverts:part+=1
            key=base+(part,)
        groups.setdefault(key,[]).append((node,p,ix,n))
    newnodes=[{'name':root.get('name','Root'),'children':[]}]; newmeshes=[]; mapping=[]
    for key,items in groups.items():
        names=[x[0].get('name','') for x in items]; name=names[0] if len(items)==1 else f'cell_{key[1][0]}_{key[1][1]}_mat{key[2]}_part{key[-1]}'
        if len(items)==1: p=items[0][1]
        else:
            total=sum(x[3] for x in items); attrs={}
            for sem,acc in items[0][1]['attributes'].items():
                chunks=[]; mins=None; maxs=None
                for _,pr,_,n in items:
                    a,raw,fmt=accessor(d,views,pr['attributes'][sem]); require(a['count']==n,'Attribute vertex count mismatch'); chunks.append(raw)
                    for r in struct.iter_unpack('<'+fmt,raw):
                        require(all(math.isfinite(x) for x in r),'Non-finite attribute')
                        mins=list(r) if mins is None else [min(x,y) for x,y in zip(mins,r)]; maxs=list(r) if maxs is None else [max(x,y) for x,y in zip(maxs,r)]
                attrs[sem]=add_access(d,views,b''.join(chunks),d['accessors'][acc],total,mins,maxs,34962)
            ix=[]; off=0
            for _,_,idx,n in items: ix.extend(x+off for x in idx);off+=n
            fmt='H' if total<=65535 else 'I'; ct=5123 if fmt=='H' else 5125
            idx=add_access(d,views,struct.pack('<'+fmt*len(ix),*ix),{'componentType':ct,'type':'SCALAR'},len(ix),[min(ix)],[max(ix)],34963)
            p={'mode':4,'attributes':attrs,'indices':idx,'material':items[0][1]['material']}
        newnodes[0]['children'].append(len(newnodes)); newnodes.append({'name':name,'mesh':len(newmeshes)});newmeshes.append({'primitives':[p]})
        mapping.append({'output':name,'inputs':names})
    d['nodes']=newnodes;d['meshes']=newmeshes;d['scenes'][0]['nodes']=[0]
    return {'before_primitives':before,'after_primitives':len(newmeshes),'triangles':tri,'cell_m':cell,'vertex_budget':maxverts,'spanning_kept':spanning,'mapping':mapping}

def compact_geometry(d,views):
    prims=[p for m in d['meshes'] for p in m['primitives']]
    keep=sorted({i for p in prims for i in [p['indices'],*p['attributes'].values()]}); r={old:new for new,old in enumerate(keep)}
    for p in prims:p['indices']=r[p['indices']];p['attributes']={k:r[v] for k,v in p['attributes'].items()}
    d['accessors']=[d['accessors'][i] for i in keep]
    refs=d['accessors']+d['images']; keep=sorted({a['bufferView'] for a in refs});r={old:new for new,old in enumerate(keep)}
    for a in refs:a['bufferView']=r[a['bufferView']]
    d['bufferViews']=[d['bufferViews'][i] for i in keep];return [views[i] for i in keep]

def validate(d,views):
    tris=0; lo=[math.inf]*3; hi=[-math.inf]*3
    for m in d['materials']:
        p=m.get('pbrMetallicRoughness',{});require(all(0<=x<=1 for x in p.get('baseColorFactor',[1]*4)) and 0<=p.get('roughnessFactor',1)<=1 and 0<=p.get('metallicFactor',1)<=1,'Material range failure')
    for m in d['meshes']:
        for p in m['primitives']:
            ps=rows(d,views,p['attributes']['POSITION']);n=len(ps);ix=rows(d,views,p['indices']);require(len(ix)%3==0 and all(0<=r[0]<n for r in ix),'Index failure');tris+=len(ix)//3
            for a in p['attributes'].values():require(d['accessors'][a]['count']==n,'Vertex count failure')
            for k in range(3):lo[k]=min(lo[k],min(x[k] for x in ps));hi[k]=max(hi[k],max(x[k] for x in ps))
    return {'triangles':tris,'bounds':[lo,hi],'primitives':sum(len(m['primitives']) for m in d['meshes'])}

def triangle_signature(d,views):
    # Compare the full directed triangle multiset, including UV/normal/color bytes
    # and material index; batching must not change winding or attributes.
    counter=collections.Counter()
    for m in d['meshes']:
        for p in m['primitives']:
            blocks=[]
            for k,i in sorted(p['attributes'].items()):
                a,raw,fmt=accessor(d,views,i); stride=struct.calcsize('<'+fmt)
                blocks.append((k.encode(),raw,stride,str((a['componentType'],a['type'],a.get('normalized',False))).encode()))
            idx=[x[0] for x in rows(d,views,p['indices'])]
            for j in range(0,len(idx),3):
                h=hashlib.sha256(str(p['material']).encode()+b'|')
                for k,raw,stride,signature in blocks:
                    h.update(k+b'|'+signature+b'|')
                    for i in idx[j:j+3]:h.update(raw[i*stride:(i+1)*stride])
                counter[h.digest()]+=1
    return counter

def main():
    ap=argparse.ArgumentParser();ap.add_argument('input',type=Path);ap.add_argument('output',type=Path);ap.add_argument('--profile',choices=['pc','pico'],required=True);ap.add_argument('--cell',type=float,default=32);ap.add_argument('--no-batch',action='store_true');a=ap.parse_args()
    require(a.input.resolve()!=a.output.resolve() and not a.output.exists(),'Output must be a new file');require(a.cell>0,'Invalid grid')
    d,views=load(a.input);require(set(d.get('extensionsUsed',[]))<= {'KHR_materials_emissive_strength'},'Unexpected extension: WP04A-only pilot')
    ensure_indices(d,views);changes=fix_materials(d,views);compact_textures(d);resize=resize_surfaces(d,views,1024 if a.profile=='pico' else 0)
    before=validate(d,views); signature=triangle_signature(d,views); batch=None if a.no_batch else partition_batch(d,views,a.cell,60000);views=compact_geometry(d,views);after=validate(d,views)
    require(before['triangles']==after['triangles'] and before['bounds']==after['bounds'],'Geometry regression')
    a.output.parent.mkdir(parents=True,exist_ok=True);save(a.output,d,views)
    rd,rv=load(a.output);require(validate(rd,rv)==after,'Round-trip verification failed'); require(triangle_signature(rd,rv)==signature,'Triangle attribute/winding regression')
    report={'input':a.input.name,'output':a.output.name,'profile':a.profile,'input_bytes':a.input.stat().st_size,'output_bytes':a.output.stat().st_size,'input_sha256':hashlib.sha256(a.input.read_bytes()).hexdigest(),'output_sha256':hashlib.sha256(a.output.read_bytes()).hexdigest(),'material_changes':changes,'resized':resize,'before':before,'after':after,'batch':batch,'directed_triangle_attribute_multiset_equal':True,'limits':['WP04A flat world-baked triangle sample only','Not a Khronos validator or independent renderer','Long meshes retained; not true spatial clipping or runtime streaming','No tangent generation, collision, dynamic asset processing, GPU compression or runtime test','Material bake is a bounded approximation; compare visually']}
    a.output.with_suffix('.report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps({k:report[k] for k in ('output','profile','input_bytes','output_bytes','before','after')},ensure_ascii=False))
if __name__=='__main__':main()
