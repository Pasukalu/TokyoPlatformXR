import * as T from 'three'
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'
import { obstacles } from './parts'

const slots = ['map','normalMap','roughnessMap','metalnessMap','aoMap','emissiveMap','alphaMap','lightMap','bumpMap','displacementMap','envMap'] as const
const state = window as unknown as { __wp05Chunk:(name:string,b64:string,first:boolean,last:boolean)=>Promise<void>; __wp05Done?:string; __wp05Error?:string }
const notes=new Set<string>()
function textureInfo(t:T.Texture){
  const img=t.image as {width?:number;height?:number}|null|undefined
  return { name:t.name, uuid:t.uuid, type:t.constructor.name, colorSpace:t.colorSpace, width:img?.width??null,height:img?.height??null, wrapS:t.wrapS,wrapT:t.wrapT,flipY:t.flipY,channel:t.channel,offset:t.offset.toArray(),repeat:t.repeat.toArray(),rotation:t.rotation,center:t.center.toArray() }
}
function materialInfo(m:T.MeshStandardMaterial){
  const textures:Record<string,unknown>={}
  for(const k of slots){ const t=m[k]; if(t) textures[k]=textureInfo(t) }
  return { uuid:m.uuid,name:m.name,type:m.type,colorLinear:m.color.toArray(), roughness:m.roughness,metalness:m.metalness,emissiveLinear:m.emissive.toArray(),emissiveIntensity:m.emissiveIntensity,opacity:m.opacity,transparent:m.transparent,alphaTest:m.alphaTest,side:m.side,vertexColors:m.vertexColors,depthWrite:m.depthWrite,normalScale:m.normalScale.toArray(),finish:m.userData.finish??null,textures }
}
type Role='color'|'normal'|'roughness'|'ao'|'metalness'|'emissive'|'alpha'
type SourceIndex=Record<string,{color?:string;normal?:string;roughness?:string;ao?:string}>
let sourceIndex:Promise<SourceIndex>|undefined
const loadedTextures=new Map<string,Promise<T.Texture>>()
const textureLoader=new T.TextureLoader()
const conversionNotes=new Set<string>()
async function neutralTexture(t:T.Texture,role:Role):Promise<T.Texture>{
  if(!(t instanceof T.CompressedTexture)){
    if(t instanceof T.CanvasTexture) return t
    throw Error(`Unsupported texture type ${t.constructor.name} in ${role}: ${t.name}`)
  }
  const key=t.uuid+'/'+role
  if(!loadedTextures.has(key))loadedTextures.set(key,(async()=>{
    const index=await (sourceIndex??=fetch(import.meta.env.BASE_URL+'wp04-source/index.json').then(r=>{
      if(!r.ok)throw Error('WP04A source index missing')
      return r.json()
    }))
    const name=t.name.replace(/-normal$/,'')
    const kind=role==='emissive'?'color':role
    const entry=index[name]
    const file=entry?.[kind as keyof NonNullable<SourceIndex[string]>]
    if(!file)throw Error(`No neutral source for ${t.name} role ${role}`)
    const imageTexture=await textureLoader.loadAsync(import.meta.env.BASE_URL+'wp04-source/'+file)
    let result:T.Texture=imageTexture
    // Original scripts/textures.py packs the green channel of the source mask
    // into BC7 alpha. Split it back out for standard glTF texture semantics.
    if(role==='roughness'||role==='ao'){
      const c=document.createElement('canvas')
      c.width=imageTexture.image.width;c.height=imageTexture.image.height
      const ctx=c.getContext('2d')!
      ctx.drawImage(imageTexture.image,0,0)
      const pixels=ctx.getImageData(0,0,c.width,c.height)
      for(let i=0;i<pixels.data.length;i+=4){
        const g=pixels.data[i+1];pixels.data[i]=g;pixels.data[i+1]=g;pixels.data[i+2]=g;pixels.data[i+3]=255
      }
      ctx.putImageData(pixels,0,0)
      result=new T.CanvasTexture(c)
      imageTexture.dispose()
    }
    result.name=`neutral_${name}_${role}`
    result.colorSpace=role==='color'||role==='emissive'?T.SRGBColorSpace:T.NoColorSpace
    // The upstream offline BCn encoder reverses rows before compression.
    // Conventional source images are top-left and need Three's normal flipY.
    result.flipY=true
    result.wrapS=t.wrapS;result.wrapT=t.wrapT;result.channel=t.channel
    result.offset.copy(t.offset);result.repeat.copy(t.repeat);result.center.copy(t.center)
    result.rotation=t.rotation;result.anisotropy=t.anisotropy
    result.needsUpdate=true
    conversionNotes.add(`${t.name}/${role} -> ${file}`)
    return result
  })())
  return loadedTextures.get(key)!
}
async function materialForProbe(m:T.MeshStandardMaterial,era:'2026'|'2126',instanceColor:number[]|null){
  const a=new T.MeshStandardMaterial({color:m.color,roughness:m.roughness,metalness:m.metalness,
    emissive:m.emissive,emissiveIntensity:m.emissiveIntensity,opacity:m.opacity,transparent:m.transparent,
    alphaTest:m.alphaTest,side:m.side,vertexColors:m.vertexColors,aoMapIntensity:m.aoMapIntensity,
    normalScale:m.normalScale.clone()})
  a.name='wp04_'+m.uuid
  // Match model.ts futureModel's static emissive remapping without touching raw.
  if(era==='2126'&&!m.userData.organic){
    if(m.emissiveIntensity>1.8&&m.emissiveMap)a.color.multiplyScalar(.038)
    if(m.emissiveIntensity>1&&!m.map)a.color.setHex(0x8e8b79)
    a.emissiveIntensity=0
  }
  if(instanceColor)a.color.multiply(new T.Color().fromArray(instanceColor))
  if(m.map)a.map=await neutralTexture(m.map,'color')
  if(m.normalMap)a.normalMap=await neutralTexture(m.normalMap,'normal')
  if(m.roughnessMap)a.roughnessMap=await neutralTexture(m.roughnessMap,'roughness')
  if(m.aoMap)a.aoMap=await neutralTexture(m.aoMap,'ao')
  if(m.metalnessMap)a.metalnessMap=await neutralTexture(m.metalnessMap,'metalness')
  if(m.emissiveMap&&(era==='2026'||m.userData.organic))a.emissiveMap=await neutralTexture(m.emissiveMap,'emissive')
  if(m.alphaMap)throw Error(`Separate alphaMap requires explicit bake: ${m.uuid}`)
  if(m.side===T.BackSide)throw Error(`BackSide material requires explicit winding conversion: ${m.uuid}`)
  // glTF core has no bump slot and three's GLTFExporter ignores it anyway.
  // The only upstream user is railsArt.ts's brushed metal plate, which takes
  // its height from its own colour map at bumpScale 0.00035. Record the drop
  // explicitly instead of failing the whole export; that material still
  // exports its base colour map, metalness and roughness.
  if(m.bumpMap)notes.add(`Bump map dropped (no glTF core equivalent): material ${m.name||m.uuid} bumpScale=${m.bumpScale}; base colour map retained`)
  if(m.lightMap||m.displacementMap||m.envMap)throw Error(`Unsupported explicit map on ${m.uuid}`)
  if(m.transparent)notes.add('BLEND material: source depthWrite/renderOrder cannot be represented in core glTF')
  if(m.transparent&&m.alphaTest>0)notes.add('Material has both transparent and alphaTest; verify alpha mode visually')
  await normalizeMaterial(a)
  return a
}
function worldGeometry(mesh:T.Mesh,matrix:T.Matrix4){
  const g=mesh.geometry.clone() as T.BufferGeometry
  g.userData={}
  if(!g.getAttribute('normal'))g.computeVertexNormals()
  g.applyMatrix4(matrix)
  // A reflection changes orientation; restore triangle winding and tangent handedness.
  if(matrix.determinant()<0){
    const n=g.getAttribute('position').count
    if(!g.index)g.setIndex(Array.from({length:n},(_,i)=>i))
    const idx=g.index!
    for(let i=0;i+2<idx.count;i+=3){const b=idx.getX(i+1);idx.setX(i+1,idx.getX(i+2));idx.setX(i+2,b)}
    const tangent=g.getAttribute('tangent')
    if(tangent)for(let i=0;i<tangent.count;i++)tangent.setW(i,-tangent.getW(i))
  }
  g.computeBoundingBox()
  return g
}

// Bake over-range factors into neutral textures rather than clipping the factor alone.
// All color math is linear; alpha and the other packed channels remain unchanged.
function bakedTexture(t:T.Texture, transform:(d:Uint8ClampedArray)=>void){
  const img=t.image as CanvasImageSource & {width:number;height:number}
  const c=document.createElement('canvas');c.width=img.width;c.height=img.height
  const ctx=c.getContext('2d')!;ctx.drawImage(img,0,0);const data=ctx.getImageData(0,0,c.width,c.height)
  transform(data.data);ctx.putImageData(data,0,0)
  const result=t.clone();result.source=new T.Source(c);result.needsUpdate=true;return result
}
const sat=(x:number)=>Math.max(0,Math.min(1,x))
const decode=(x:number)=>x<=.04045?x/12.92:Math.pow((x+.055)/1.055,2.4)
const encode=(x:number)=>x<=.0031308?12.92*x:1.055*Math.pow(x,1/2.4)-.055
async function normalizeMaterial(m:T.MeshStandardMaterial){
  const factors=m.color.toArray()
  if(factors.some(x=>!Number.isFinite(x)||x<0))throw Error('Invalid base color '+m.name)
  if(factors.some(x=>x>1)){
    if(m.map){m.map=bakedTexture(m.map,d=>{for(let i=0;i<d.length;i+=4)for(let k=0;k<3;k++)d[i+k]=Math.round(255*encode(sat(decode(d[i+k]/255)*factors[k]))) });m.color.setRGB(1,1,1);notes.add('Over-range baseColor baked into texture')}
    else {m.color.setRGB(...factors.map(sat) as [number,number,number]);notes.add('Over-range untextured baseColor clamped; compare reference')}
  }
  if(!Number.isFinite(m.roughness)||m.roughness<0)throw Error('Invalid roughness '+m.name)
  if(m.roughness>1){const r=m.roughness;if(m.roughnessMap){const same=m.roughnessMap===m.metalnessMap;m.roughnessMap=bakedTexture(m.roughnessMap,d=>{for(let i=1;i<d.length;i+=4)d[i]=Math.round(255*sat(d[i]/255*r))});if(same)m.metalnessMap=m.roughnessMap;notes.add('Over-range roughness baked into green channel')}else notes.add('Over-range constant roughness clamped');m.roughness=1}
  if(!Number.isFinite(m.metalness)||m.metalness<0||m.metalness>1)throw Error('Unsupported metallic factor '+m.name)
}
const CELL=32,MAX_VERTS=60000
const keys=['position','normal','uv','uv1','uv2','uv3','color','tangent']
function values(a:T.BufferAttribute|T.InterleavedBufferAttribute,i:number,k:number){return k===0?a.getX(i):k===1?a.getY(i):k===2?a.getZ(i):a.getW(i)}
function normalizeGeometry(g:T.BufferGeometry, m:T.MeshStandardMaterial){
  const n=g.getAttribute('position').count
  if(g.drawRange.start!==0||g.drawRange.count!==Infinity)throw Error('Unexpected raw drawRange')
  if(Object.keys(g.morphAttributes).length)throw Error('Unexpected morph geometry')
  for(const k of Object.keys(g.attributes)){
    if(!keys.includes(k))throw Error('Unexpected attribute '+k)
    if(k==='color'&&!m.vertexColors){g.deleteAttribute(k);continue}
    const a=g.getAttribute(k);const arr=new Float32Array(n*a.itemSize)
    if(a.count!==n||a.itemSize>4)throw Error('Invalid attribute '+k)
    for(let i=0;i<n;i++)for(let j=0;j<a.itemSize;j++){
      let v=values(a,i,j);if(!Number.isFinite(v))throw Error('Non-finite '+k)
      if(k==='color'&&(v<0||v>1)){v=sat(v);notes.add('Out-of-range vertex colors clamped to glTF range')}
      arr[i*a.itemSize+j]=v
    }
    g.setAttribute(k,new T.BufferAttribute(arr,a.itemSize))
  }
  if(!g.index)g.setIndex(n<=65535?new T.BufferAttribute(Uint16Array.from({length:n},(_,i)=>i),1):new T.BufferAttribute(Uint32Array.from({length:n},(_,i)=>i),1))
  const ix=g.index!;if(ix.count%3)throw Error('Non-triangle index count')
  for(let i=0;i<ix.count;i++){const a=ix.getX(i);if(a<0||a>=n||!Number.isInteger(a))throw Error('Invalid index')}
  g.clearGroups();g.computeBoundingBox();return g
}
function cellOf(x:number,z:number){return `${Math.floor(x/CELL)}_${Math.floor(z/CELL)}`}
function cellFor(g:T.BufferGeometry){const b=g.boundingBox!;const c=cellOf(b.min.x,b.min.z);return c===cellOf(b.max.x,b.max.z)?c:'span'}
// Reindex selected triangles without interpolating or changing any vertex attribute.
// A crossing triangle is NOT clipped. The bounds of its output chunk remain exact.
function pieces(g:T.BufferGeometry, force:boolean){
  const n=g.getAttribute('position').count, ix=g.index!, p=g.getAttribute('position')
  if(!force&&n<=MAX_VERTS)return [{g,cell:cellFor(g)}]
  const byCell=new Map<string,number[]>()
  for(let i=0;i<ix.count;i+=3){const a=ix.getX(i),b=ix.getX(i+1),c=ix.getX(i+2);const cell=cellOf((p.getX(a)+p.getX(b)+p.getX(c))/3,(p.getZ(a)+p.getZ(b)+p.getZ(c))/3);let q=byCell.get(cell);if(!q){q=[];byCell.set(cell,q)}q.push(a,b,c)}
  const out:{g:T.BufferGeometry;cell:string}[]=[]
  for(const [cell,ids] of byCell){
    let map=new Map<number,number>(), originals:number[]=[], indices:number[]=[]
    const flush=()=>{if(!indices.length)return;const h=new T.BufferGeometry();for(const k of Object.keys(g.attributes)){const a=g.getAttribute(k), arr=new Float32Array(originals.length*a.itemSize);for(let i=0;i<originals.length;i++)for(let j=0;j<a.itemSize;j++)arr[i*a.itemSize+j]=values(a,originals[i],j);h.setAttribute(k,new T.BufferAttribute(arr,a.itemSize))}h.setIndex(new T.BufferAttribute(new Uint16Array(indices),1));h.computeBoundingBox();out.push({g:h,cell:cellFor(h)==='span'?'span':cell});map=new Map();originals=[];indices=[]}
    for(let i=0;i<ids.length;i+=3){if(originals.length+3>MAX_VERTS)flush();for(let k=0;k<3;k++){const old=ids[i+k];let v=map.get(old);if(v===undefined){v=originals.length;map.set(old,v);originals.push(old)}indices.push(v)}}flush()
  }
  g.dispose();return out
}
function bytes64(bytes:Uint8Array){let s='';for(let i=0;i<bytes.length;i+=16384)s+=String.fromCharCode(...bytes.subarray(i,i+16384));return btoa(s)}
async function save(name:string,bytes:Uint8Array){const chunk=512*1024;for(let i=0;i<bytes.length;i+=chunk)await state.__wp05Chunk(name,bytes64(bytes.subarray(i,i+chunk)),i===0,i+chunk>=bytes.length)}
export const wp05Era=new URLSearchParams(location.search).get('wp05')
export async function wp05Export(root:T.Group,era:'2026'|'2126'){
 if(wp05Era!==era)return
 try{
  root.updateMatrixWorld(true)
  const source:T.Mesh[]=[];root.traverseVisible(o=>{if(o instanceof T.Mesh)source.push(o)})
  const group=new T.Group();group.name='TokyoPlatform_'+era+'_static'
  const mats=new Map<string,T.MeshStandardMaterial>(),materialRecords:Record<string,unknown>={}
  const counts={sourceMeshes:source.length,instances:0,sourceTriangles:0,outputTriangles:0,outputVertices:0,outputMeshes:0,transparentSources:0,splitSources:0,spanningOutputs:0}
  type Batch={geos:T.BufferGeometry[];material:T.MeshStandardMaterial;vertices:number;cell:string}
  const batches=new Map<string,Batch>();let serial=0
  const emit=(g:T.BufferGeometry,m:T.MeshStandardMaterial,cell:string)=>{const mesh=new T.Mesh(g,m);mesh.name=`${cell}_${serial++}`;group.add(mesh);counts.outputMeshes++;counts.outputTriangles+=g.index!.count/3;counts.outputVertices+=g.getAttribute('position').count;if(cell==='span')counts.spanningOutputs++}
  const flush=(key:string,b:Batch)=>{if(!b.geos.length)return;const g=b.geos.length===1?b.geos[0]:mergeGeometries(b.geos,false);if(!g)throw Error('Merge failed '+key);if(b.geos.length>1)for(const old of b.geos)old.dispose();emit(g,b.material,b.cell);b.geos=[];b.vertices=0}
  for(let si=0;si<source.length;si++){
   const o=source[si];if(!(o.material instanceof T.MeshStandardMaterial)||!o.geometry.getAttribute('position'))throw Error('Unsupported raw mesh '+o.name)
   const mat=o.material;const inst=o instanceof T.InstancedMesh;const total=inst?o.count:1
   if(inst)counts.instances+=total
   if(mat.transparent)counts.transparentSources++
   for(let i=0;i<total;i++){
    const matrix=o.matrixWorld.clone();let tint:number[]|null=null
    if(o instanceof T.InstancedMesh){const local=new T.Matrix4();o.getMatrixAt(i,local);matrix.multiply(local);if(o.instanceColor){const c=new T.Color();o.getColorAt(i,c);tint=c.toArray()}}
    const key=mat.uuid+'/'+(tint?.join(',')??'none');let m=mats.get(key)
    if(!m){m=await materialForProbe(mat,era,tint);m.name='wp05_mat_'+mats.size;mats.set(key,m);materialRecords[m.name]={source:materialInfo(mat),instanceColor:tint,exportColor:m.color.toArray(),exportRoughness:m.roughness,exportEmissive:m.emissiveIntensity}}
    const g=normalizeGeometry(worldGeometry(o,matrix),m);counts.sourceTriangles+=g.index!.count/3
    const span=cellFor(g)==='span';const split=g.getAttribute('position').count>MAX_VERTS||(!mat.transparent&&span&&g.index!.count/3>=256)
    if(split)counts.splitSources++
    for(const part of pieces(g,split)){
     const h=part.g,cell=part.cell,n=h.getAttribute('position').count
     // Blended objects and boundary-spanning pieces are isolated, not reordered into material batches.
     if(mat.transparent||cell==='span'){emit(h,m,cell);continue}
     const signature=Object.keys(h.attributes).sort().map(k=>k+':'+h.getAttribute(k).itemSize).join(',');const bk=cell+'|'+key+'|'+signature
     let b=batches.get(bk);if(!b){b={geos:[],material:m,vertices:0,cell};batches.set(bk,b)}
     if(b.vertices+n>MAX_VERTS)flush(bk,b);b.geos.push(h);b.vertices+=n
    }
   }
   if(si%512===0){console.log(`WP05 ${era} ${si}/${source.length}`);await new Promise(r=>setTimeout(r,0))}
  }
  for(const [k,b] of batches)flush(k,b)
  if(counts.sourceTriangles!==counts.outputTriangles)throw Error('Triangle conservation failed')
  const manifest={schema:1,era,counts,cellMeters:CELL,maxBatchVertices:MAX_VERTS,materialRecords,notes:[...notes],textureConversions:[...conversionNotes],spawn:{x:2.36,z:10.26,sourceEyeHeight:1.564},walkBounds:{x:[-3.433,3.433],z:[-53.34,53.34]},obstacles:obstacles.map(o=>({...o})),limitations:['Static raw geometry only; no train, runtime water, pond plants, sky, baked indirect lighting, weather, postprocessing or dynamic particles','Dense spans split by triangle centroid, not clipped; sparse spans retained','No runtime tangents/LOD/texture GPU compression; BLEND depth ordering differs','Expanded static studs included; no device performance assertion','Material UUID is session-local, not cross-era asset identity']}
  const result=await new GLTFExporter().parseAsync(group,{binary:true,onlyVisible:true,maxTextureSize:4096});if(!(result instanceof ArrayBuffer))throw Error('Expected GLB')
  await save(`${era}-static.glb`,new Uint8Array(result));await save(`${era}-manifest.json`,new TextEncoder().encode(JSON.stringify(manifest,null,2)))
  for(const child of group.children)(child as T.Mesh).geometry.dispose();for(const m of mats.values())m.dispose()
  state.__wp05Done=era
 }catch(e){state.__wp05Error=String(e);throw e}
}
