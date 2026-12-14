"""Independent structural and count audit; not a replacement for Khronos Validator."""
import argparse, json, struct, math, hashlib
from pathlib import Path

def require(ok,msg):
    if not ok: raise ValueError(msg)
def audit(path,manifest=None):
    with path.open('rb') as f:
        magic,version,total=struct.unpack('<4sII',f.read(12)); require(magic==b'glTF' and version==2 and total==path.stat().st_size,'GLB header')
        n,kind=struct.unpack('<I4s',f.read(8));require(kind==b'JSON','JSON chunk');d=json.loads(f.read(n))
        size,kind=struct.unpack('<I4s',f.read(8));require(kind==b'BIN\0' and f.tell()+size==total,'BIN chunk');base=f.tell()
        require(len(d['buffers'])==1 and d['buffers'][0]['byteLength']<=size,'Embedded buffer')
        views=d['bufferViews'];accessors=d['accessors']
        for v in views:
            start=v.get('byteOffset',0);require(v['buffer']==0 and 0<=start<=start+v['byteLength']<=size,'Buffer view range')
        def read_accessor(i):
            a=accessors[i];require('sparse' not in a and 'bufferView' in a,'Unsupported sparse accessor');v=views[a['bufferView']];fmt={5120:'b',5121:'B',5122:'h',5123:'H',5125:'I',5126:'f'}[a['componentType']];k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']];s=struct.calcsize('<'+fmt*k);stride=v.get('byteStride',s);off=a.get('byteOffset',0);count=a['count'];require(count>0 and off>=0 and stride>=s and off+(count-1)*stride+s<=v['byteLength'],'Accessor range');f.seek(base+v.get('byteOffset',0)+off);raw=f.read((count-1)*stride+s);return a,raw,stride,struct.Struct('<'+fmt*k)
        tri=verts=prims=0; modes={}; maxv=0; normal_no_tangent=0
        for m in d.get('meshes',[]):
            for p in m['primitives']:
                require(p.get('mode',4)==4,'Nontriangle primitive');prims+=1;attrs=p['attributes'];require('POSITION' in attrs and 'NORMAL' in attrs,'Missing position/normal');n=accessors[attrs['POSITION']]['count'];verts+=n;maxv=max(maxv,n)
                for k,i in attrs.items():
                    a,raw,stride,fmt=read_accessor(i);require(a['count']==n,'Attribute count mismatch '+k)
                    if a['componentType']==5126:
                        require(all(math.isfinite(x) for at in range(n) for x in fmt.unpack_from(raw,at*stride)),'Nonfinite '+k)
                if 'indices' in p:
                    a,raw,stride,fmt=read_accessor(p['indices']);require(a['type']=='SCALAR' and a['componentType'] in (5121,5123,5125),'Index accessor');ni=a['count'];require(all(fmt.unpack_from(raw,i*stride)[0]<n for i in range(ni)),'Out-of-range index')
                else:ni=n
                require(ni%3==0,'Triangle count');tri+=ni//3
                mat=d['materials'][p['material']];mode=mat.get('alphaMode','OPAQUE');modes[mode]=modes.get(mode,0)+1
                if 'normalTexture' in mat and 'TANGENT' not in attrs:normal_no_tangent+=1
        for m in d.get('materials',[]):
            p=m.get('pbrMetallicRoughness',{});require(all(0<=x<=1 for x in p.get('baseColorFactor',[1]*4)) and 0<=p.get('roughnessFactor',1)<=1 and 0<=p.get('metallicFactor',1)<=1,'Material out of range')
        if manifest:
            counts=json.loads(manifest.read_text(encoding='utf-8'))['counts'];require(counts['sourceTriangles']==counts['outputTriangles']==tri,'Triangle conservation mismatch');require(counts['outputMeshes']==prims and counts['outputVertices']==verts,'Exporter manifest mismatch')
    with path.open('rb') as f: sha=hashlib.file_digest(f,'sha256').hexdigest()
    return {'file':path.name,'bytes':total,'sha256':sha,'triangles':tri,'vertices':verts,'primitives':prims,'maxPrimitiveVertices':maxv,'materials':len(d.get('materials',[])),'images':len(d.get('images',[])),'alphaModes':modes,'normalMappedWithoutTangent':normal_no_tangent,'manifestCountCheck':bool(manifest),'status':'structural checks passed; not independent visual/runtime validation'}
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('glb',type=Path);p.add_argument('--manifest',type=Path);p.add_argument('--report',type=Path);a=p.parse_args();r=audit(a.glb,a.manifest);s=json.dumps(r,ensure_ascii=False,indent=2);print(s)
    if a.report:a.report.write_text(s+'\n',encoding='utf-8')
