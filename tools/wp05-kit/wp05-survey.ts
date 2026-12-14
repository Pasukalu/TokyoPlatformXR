import * as T from 'three'

// WP-05 read-only scene survey. Traverses the raw (unbatched) scene and records
// asset statistics only. It exports nothing, converts nothing and modifies nothing.
const enabled = new URLSearchParams(location.search).has('wp05')
const state = window as unknown as {
  __wp05Save: (name: string, json: string) => Promise<void>
  __wp05Done?: string[]
}

const slots = ['map', 'normalMap', 'roughnessMap', 'metalnessMap', 'aoMap', 'emissiveMap', 'alphaMap', 'lightMap'] as const
type Slot = (typeof slots)[number]
const SPAN_M = 32
const OVERSIZE_VERTS = 120000

function texInfo(t: T.Texture) {
  const img = t.image as { width?: number; height?: number } | null | undefined
  return {
    uuid: t.uuid, name: t.name, type: t.constructor.name, colorSpace: t.colorSpace,
    width: img?.width ?? null, height: img?.height ?? null,
    flipY: t.flipY, wrapS: t.wrapS, wrapT: t.wrapT, channel: t.channel,
    repeat: t.repeat.toArray(), offset: t.offset.toArray(), rotation: t.rotation,
  }
}

function materialTags(m: T.Material, textures: string[]): string[] {
  const tags: string[] = []
  const any = m as unknown as Record<string, unknown>
  if (!(m instanceof T.MeshStandardMaterial)) tags.push('customShader')
  if (textures.length) tags.push('textured')
  else tags.push('untextured')
  if (any.transparent === true) tags.push('transparent')
  if (typeof any.alphaTest === 'number' && (any.alphaTest as number) > 0) tags.push('alphaTest')
  if (any.side === T.DoubleSide) tags.push('doubleSide')
  if (any.vertexColors === true) tags.push('vertexColors')
  if (typeof any.opacity === 'number' && (any.opacity as number) < 1) tags.push('partialOpacity')
  const ud = (m.userData ?? {}) as Record<string, unknown>
  if (ud.finish === 'paint') tags.push('paint')
  if (ud.organic) tags.push('organic')
  if (m instanceof T.MeshStandardMaterial && m.emissiveIntensity > 0) tags.push('emissive')
  return tags
}

export async function wp05Survey(root: T.Group, era: '2026' | '2126') {
  if (!enabled) return
  root.updateMatrixWorld(true)

  const counts = {
    mesh: 0, instancedMesh: 0, instanceTotal: 0, multiMaterial: 0, customShaderMesh: 0,
    triangles: 0, vertices: 0, mirrored: 0, missingPosition: 0,
    spanningMeshes: 0, oversizedMeshes: 0,
  }
  const tagCounts: Record<string, number> = {}
  const materials = new Map<string, { info: Record<string, unknown>; uses: number; triangles: number; vertices: number }>()
  const textures = new Map<string, Record<string, unknown>>()
  const instanced: Record<string, unknown>[] = []
  const spanning: Record<string, unknown>[] = []
  const oversized: Record<string, unknown>[] = []
  const box = new T.Box3()
  const center = new T.Vector3()
  const size = new T.Vector3()

  root.traverseVisible((o) => {
    if (!(o instanceof T.Mesh)) return
    counts.mesh++
    const g = o.geometry as T.BufferGeometry
    const pos = g.getAttribute('position')
    if (!pos) { counts.missingPosition++; return }
    const vertices = pos.count
    const triangles = Math.floor((g.index ? g.index.count : vertices) / 3)
    counts.triangles += triangles
    counts.vertices += vertices

    const matList = Array.isArray(o.material) ? o.material : [o.material]
    if (Array.isArray(o.material)) counts.multiMaterial++

    if (!g.boundingBox) g.computeBoundingBox()
    if (g.boundingBox) {
      box.copy(g.boundingBox).applyMatrix4(o.matrixWorld)
      box.getCenter(center)
      box.getSize(size)
      const extent = Math.max(size.x, size.z)
      if (extent > SPAN_M) {
        counts.spanningMeshes++
        spanning.push({ name: o.name, extent, size: size.toArray(), center: center.toArray(), vertices, triangles, instanced: o instanceof T.InstancedMesh })
      }
    }
    if (vertices > OVERSIZE_VERTS) {
      counts.oversizedMeshes++
      oversized.push({ name: o.name, vertices, triangles, material: (matList[0] as T.Material)?.name, type: (matList[0] as T.Material)?.constructor?.name })
    }
    if (o.matrixWorld.determinant() < 0) counts.mirrored++

    if (o instanceof T.InstancedMesh) {
      counts.instancedMesh++
      counts.instanceTotal += o.count
      instanced.push({
        name: o.name, instances: o.count, vertices, triangles,
        hasInstanceColor: !!o.instanceColor,
        material: (matList[0] as T.Material)?.name,
        materialType: (matList[0] as T.Material)?.constructor?.name,
      })
    }

    for (const m of matList) {
      if (!m) continue
      const texNames: string[] = []
      const slotInfo: Record<string, unknown> = {}
      const any = m as unknown as Record<string, T.Texture | undefined>
      for (const k of slots) {
        const t = any[k]
        if (!t) continue
        texNames.push(t.name || t.uuid)
        slotInfo[k] = texInfo(t)
        if (!textures.has(t.uuid)) textures.set(t.uuid, { ...texInfo(t), usedBy: [] })
      }
      for (const k of Object.keys(slotInfo)) {
        const t = any[k as Slot]!
        const entry = textures.get(t.uuid)!
        const usedBy = entry.usedBy as string[]
        if (!usedBy.includes(m.uuid)) usedBy.push(m.uuid)
      }
      const tags = materialTags(m, texNames)
      for (const tag of tags) tagCounts[tag] = (tagCounts[tag] ?? 0) + 1
      if (!(m instanceof T.MeshStandardMaterial)) counts.customShaderMesh++

      let entry = materials.get(m.uuid)
      if (!entry) {
        const std = m instanceof T.MeshStandardMaterial
        entry = {
          info: {
            uuid: m.uuid, name: m.name, type: m.constructor.name, tags,
            color: std ? m.color.toArray() : null,
            roughness: std ? m.roughness : null,
            metalness: std ? m.metalness : null,
            emissiveIntensity: std ? m.emissiveIntensity : null,
            opacity: (m as unknown as { opacity?: number }).opacity ?? null,
            transparent: (m as unknown as { transparent?: boolean }).transparent ?? null,
            alphaTest: (m as unknown as { alphaTest?: number }).alphaTest ?? null,
            side: m.side, vertexColors: (m as unknown as { vertexColors?: boolean }).vertexColors ?? null,
            userData: m.userData ?? {},
            textureSlots: slotInfo,
          },
          uses: 0, triangles: 0, vertices: 0,
        }
        materials.set(m.uuid, entry)
      }
      entry.uses++
      entry.triangles += triangles
      entry.vertices += vertices
    }
  })

  spanning.sort((a, b) => (b.extent as number) - (a.extent as number))
  const report = {
    schema: 1,
    era,
    note: 'Read-only statistics of the raw unbatched scene; no asset conversion performed.',
    thresholds: { span_m: SPAN_M, oversize_vertices: OVERSIZE_VERTS },
    counts,
    tagCounts,
    materialCount: materials.size,
    textureCount: textures.size,
    materials: [...materials.values()].map((e) => ({ ...e.info, uses: e.uses, triangles: e.triangles, vertices: e.vertices })),
    textures: [...textures.values()],
    instancedMeshes: instanced,
    spanningMeshes: spanning.slice(0, 80),
    spanningMeshesTotal: spanning.length,
    oversizedMeshes: oversized,
  }
  await state.__wp05Save(`${era}-survey.json`, JSON.stringify(report))
  ;(state.__wp05Done ??= []).push(era)
}
