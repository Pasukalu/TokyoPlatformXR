import * as T from 'three'
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js'

type Pick = { mesh:T.Mesh; matrix:T.Matrix4; category:string; distance:number; instance?:number }
const enabled = new URLSearchParams(location.search).has('wp04')
const slots = ['map','normalMap','roughnessMap','metalnessMap','aoMap','emissiveMap','alphaMap','lightMap','bumpMap','displacementMap','envMap'] as const
const target = new T.Vector3(0,0,0)
const limits:Record<string,number> = { floor:2, ballast:2, track:3, canvas:4, paint:6, instance:16 }
const state = window as unknown as { __wp04Save:(name:string,base64:string)=>Promise<void>; __wp04Done?:string[] }
function textureInfo(t:T.Texture){
  // three 0.187 types a bare Texture as Texture<unknown>; at runtime image is
  // CompressedTextureImageData ({width,height}) for BCn maps or an HTMLImageElement/canvas.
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
  if(m.alphaMap)a.alphaMap=await neutralTexture(m.alphaMap,'alpha')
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
function classify(m:T.MeshStandardMaterial,center:T.Vector3){
  if(m.map instanceof T.CanvasTexture)return 'canvas'
  if(m.map?.name==='ballast')return 'ballast'
  if(m.map?.name?.includes('concrete') || m.map?.name?.includes('asphalt'))return 'floor'
  if(!m.map && m.metalness>.3 && Math.abs(center.x)>4 && center.y<-.5)return 'track'
  if(!m.map)return 'paint'
  return null
}
function bytes64(bytes:Uint8Array){ let s=''; for(let i=0;i<bytes.length;i+=16384)s+=String.fromCharCode(...bytes.subarray(i,i+16384));return btoa(s) }
export async function wp04Probe(root:T.Group,era:'2026'|'2126'){
  if(!enabled)return
  root.updateMatrixWorld(true)
  const buckets:Record<string,Pick[]>={floor:[],ballast:[],track:[],canvas:[],paint:[],instance:[]}
  const counts:Record<string,number>={mesh:0,instancedMesh:0,instanceTotal:0,unsupported:0,oversize:0}
  function add(p:Pick){ const arr=buckets[p.category]; arr.push(p);arr.sort((a,b)=>a.distance-b.distance); if(arr.length>limits[p.category])arr.pop() }
  const local=new T.Matrix4(), center=new T.Vector3(), size=new T.Vector3()
  root.traverseVisible(o=>{
    if(!(o instanceof T.Mesh))return
    counts.mesh++
    if(!(o.material instanceof T.MeshStandardMaterial)||!o.geometry.getAttribute('position')){counts.unsupported++;return}
    const g=o.geometry as T.BufferGeometry
    if(g.getAttribute('position').count>120000){counts.oversize++;return}
    if(!g.boundingBox)g.computeBoundingBox()
    if(!g.boundingBox||g.boundingBox.isEmpty())return
    const box=g.boundingBox
    if(o instanceof T.InstancedMesh){
      counts.instancedMesh++;counts.instanceTotal+=o.count
      for(let i=0;i<o.count;i++){
        o.getMatrixAt(i,local)
        const matrix=new T.Matrix4().multiplyMatrices(o.matrixWorld,local)
        box.getCenter(center).applyMatrix4(matrix)
        if(Math.abs(center.x)>12||Math.abs(center.z)>8||Math.abs(center.y)>8)continue
        add({mesh:o,matrix,category:'instance',distance:center.distanceToSquared(target),instance:i})
      }
      return
    }
    const bounds=box.clone().applyMatrix4(o.matrixWorld)
    bounds.getCenter(center);bounds.getSize(size)
    if(Math.abs(center.x)>12||Math.abs(center.z)>15||Math.abs(center.y)>8)return
    const category=classify(o.material,center)
    if(!category)return
    add({mesh:o,matrix:o.matrixWorld.clone(),category,distance:center.distanceToSquared(target)})
  })
  const group=new T.Group();group.name='TokyoPlatform_'+era+'_WP04A_sample'
  const records:unknown[]=[];const materials:Record<string,unknown>={};const clones=new Map<string,T.MeshStandardMaterial>()
  for(const p of Object.values(buckets).flat()){
    const source=p.mesh.material as T.MeshStandardMaterial
    const g=worldGeometry(p.mesh,p.matrix)
    let instanceColor:number[]|null=null
    if(p.instance!==undefined&&p.mesh instanceof T.InstancedMesh&&p.mesh.instanceColor){const c=new T.Color();p.mesh.getColorAt(p.instance,c);instanceColor=c.toArray()}
    const materialKey=source.uuid+'/'+(instanceColor?.join(',')??'none')
    let m=clones.get(materialKey)
    if(!m){m=await materialForProbe(source,era,instanceColor);clones.set(materialKey,m);materials[source.uuid]=materialInfo(source)}
    const mesh=new T.Mesh(g,m);mesh.name=`${p.category}_${records.length}`;group.add(mesh)
    records.push({name:mesh.name,category:p.category,sourceName:p.mesh.name,sourceUUID:p.mesh.uuid,sourceMaterial:source.uuid,exportMaterialKey:materialKey,instance:p.instance??null,instanceColor,sourceWorldMatrix:p.matrix.toArray(),determinant:p.matrix.determinant(),vertices:g.getAttribute('position').count,indices:g.index?.count??null,bounds:{min:g.boundingBox!.min.toArray(),max:g.boundingBox!.max.toArray()}})
  }
  if(!records.length)throw new Error('WP04A: no sample meshes selected')
  const manifest={schema:1,era,coordinateSystem:'Three.js right handed, Y up; world transforms baked into GLB vertices',counts,selected:Object.fromEntries(Object.entries(buckets).map(([k,v])=>[k,v.length])),records,materials,textureConversions:[...conversionNotes],limitations:['Sample only; long source meshes are not clipped to the sample area','Neutral JPG sources approximate BCn compression; HDR and custom shaders not exported','Instance tint applied to material color; material sharing may differ','2126 static emissive remapping approximated; no weather, water, post-batch vegetation or dynamic objects','No collision, baked lighting, Unity import or fidelity validation']}
  const result=await new GLTFExporter().parseAsync(group,{binary:true,onlyVisible:true,maxTextureSize:2048})
  if(!(result instanceof ArrayBuffer))throw new Error('WP04A: GLB expected')
  await state.__wp04Save(`${era}-sample.glb`,bytes64(new Uint8Array(result)))
  await state.__wp04Save(`${era}-manifest.json`,bytes64(new TextEncoder().encode(JSON.stringify(manifest,null,2))))
  for(const child of group.children)(child as T.Mesh).geometry.dispose()
  for(const m of clones.values())m.dispose()
  ;(state.__wp04Done??=[]).push(era)
}
