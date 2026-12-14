import * as T from 'three'
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js'

type Pick = { mesh:T.Mesh; matrix:T.Matrix4; category:string; distance:number; instance?:number }
const enabled = new URLSearchParams(location.search).has('wp02')
const slots = ['map','normalMap','roughnessMap','metalnessMap','aoMap','emissiveMap','alphaMap','lightMap','bumpMap','displacementMap','envMap'] as const
const target = new T.Vector3(0,0,0)
const limits:Record<string,number> = { floor:2, track:3, canvas:4, paint:6, instance:16 }
const state = window as unknown as { __wp02Save:(name:string,base64:string)=>Promise<void>; __wp02Done?:string[] }
function textureInfo(t:T.Texture){
  const img=t.image
  return { name:t.name, uuid:t.uuid, type:t.constructor.name, colorSpace:t.colorSpace, width:img?.width??null,height:img?.height??null, wrapS:t.wrapS,wrapT:t.wrapT,flipY:t.flipY,channel:t.channel,offset:t.offset.toArray(),repeat:t.repeat.toArray(),rotation:t.rotation,center:t.center.toArray() }
}
function materialInfo(m:T.MeshStandardMaterial){
  const textures:Record<string,unknown>={}
  for(const k of slots){ const t=m[k]; if(t) textures[k]=textureInfo(t) }
  return { uuid:m.uuid,name:m.name,type:m.type,colorLinear:m.color.toArray(), roughness:m.roughness,metalness:m.metalness,emissiveLinear:m.emissive.toArray(),emissiveIntensity:m.emissiveIntensity,opacity:m.opacity,transparent:m.transparent,alphaTest:m.alphaTest,side:m.side,vertexColors:m.vertexColors,depthWrite:m.depthWrite,normalScale:m.normalScale.toArray(),finish:m.userData.finish??null,textures }
}
function materialForProbe(m:T.MeshStandardMaterial){
  // Only browser canvas maps are included in the GLB. Native BCn textures are recorded in JSON, not silently decoded.
  const a=new T.MeshStandardMaterial({ color:m.color,roughness:m.roughness,metalness:m.metalness,emissive:m.emissive,emissiveIntensity:m.emissiveIntensity,opacity:m.opacity,transparent:m.transparent,alphaTest:m.alphaTest,side:m.side,vertexColors:m.vertexColors })
  a.name='probe_'+m.uuid
  if(m.map instanceof T.CanvasTexture) a.map=m.map
  if(m.emissiveMap instanceof T.CanvasTexture) a.emissiveMap=m.emissiveMap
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
  if(m.map?.name==='ballast')return 'track'
  if(m.map?.name?.includes('concrete') || m.map?.name?.includes('asphalt'))return 'floor'
  if(!m.map && m.metalness>.3 && Math.abs(center.x)>4 && center.y<-.5)return 'track'
  if(!m.map)return 'paint'
  return null
}
function bytes64(bytes:Uint8Array){ let s=''; for(let i=0;i<bytes.length;i+=16384)s+=String.fromCharCode(...bytes.subarray(i,i+16384));return btoa(s) }
export async function wp02Probe(root:T.Group,era:'2026'|'2126'){
  if(!enabled)return
  root.updateMatrixWorld(true)
  const buckets:Record<string,Pick[]>={floor:[],track:[],canvas:[],paint:[],instance:[]}
  const counts:Record<string,number>={mesh:0,instancedMesh:0,instanceTotal:0,unsupported:0,oversize:0}
  function add(p:Pick){ const arr=buckets[p.category]; arr.push(p);arr.sort((a,b)=>a.distance-b.distance); if(arr.length>limits[p.category])arr.pop() }
  const local=new T.Matrix4(), center=new T.Vector3(), size=new T.Vector3()
  root.traverseVisible(o=>{
    if(!(o instanceof T.Mesh))return
    counts.mesh++
    if(!(o.material instanceof T.MeshStandardMaterial)||!o.geometry.getAttribute('position')){counts.unsupported++;return}
    const g=o.geometry as T.BufferGeometry
    if(g.getAttribute('position').count>30000){counts.oversize++;return}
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
  const group=new T.Group();group.name='TokyoPlatform_'+era+'_WP02_sample'
  const records:unknown[]=[];const materials:Record<string,unknown>={};const clones=new Map<string,T.MeshStandardMaterial>()
  for(const p of Object.values(buckets).flat()){
    const source=p.mesh.material as T.MeshStandardMaterial
    const g=worldGeometry(p.mesh,p.matrix)
    let m=clones.get(source.uuid)
    if(!m){m=materialForProbe(source);clones.set(source.uuid,m);materials[source.uuid]=materialInfo(source)}
    // Preserve per-instance tint in the manifest. This sample does not multiply it into the GLB material.
    let instanceColor:number[]|null=null
    if(p.instance!==undefined&&p.mesh instanceof T.InstancedMesh&&p.mesh.instanceColor){const c=new T.Color();p.mesh.getColorAt(p.instance,c);instanceColor=c.toArray()}
    const mesh=new T.Mesh(g,m);mesh.name=`${p.category}_${records.length}`;group.add(mesh)
    records.push({name:mesh.name,category:p.category,sourceName:p.mesh.name,sourceUUID:p.mesh.uuid,sourceMaterial:source.uuid,instance:p.instance??null,instanceColor,sourceWorldMatrix:p.matrix.toArray(),determinant:p.matrix.determinant(),vertices:g.getAttribute('position').count,indices:g.index?.count??null,bounds:{min:g.boundingBox!.min.toArray(),max:g.boundingBox!.max.toArray()}})
  }
  if(!records.length)throw new Error('WP02: no sample meshes selected')
  const manifest={schema:1,era,coordinateSystem:'Three.js right handed, Y up; world transforms baked into GLB vertices',counts,selected:Object.fromEntries(Object.entries(buckets).map(([k,v])=>[k,v.length])),records,materials,limitations:['Sample only; long source meshes are not clipped to the sample area','BC5/BC6H/BC7, normal/roughness/AO and custom shaders are metadata only','Instance tint recorded but not baked','2126 sampled before batch and before final emissive remapping and weather shader; dynamic objects excluded','No collision, lighting, Unity import or fidelity validation']}
  const result=await new GLTFExporter().parseAsync(group,{binary:true,onlyVisible:true,maxTextureSize:1024})
  if(!(result instanceof ArrayBuffer))throw new Error('WP02: GLB expected')
  await state.__wp02Save(`${era}-sample.glb`,bytes64(new Uint8Array(result)))
  await state.__wp02Save(`${era}-manifest.json`,bytes64(new TextEncoder().encode(JSON.stringify(manifest,null,2))))
  for(const child of group.children)(child as T.Mesh).geometry.dispose()
  for(const m of clones.values())m.dispose()
  ;(state.__wp02Done??=[]).push(era)
}
