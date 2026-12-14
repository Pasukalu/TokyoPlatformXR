# 由 make_pico.py 在隔离工程执行，基于 A3 归档还原同版 UI。
import json,math,struct
s=(t/'Chart.kt').read_text('utf-8')
write('runtime/Chart.kt',s)
# 构造 256×128 Radiance RGBE 软天光与高亮窗，保留 >1 辐亮度。
with (app/'src/main/assets/sky/r6.hdr').open('wb') as fout:
    fout.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 128 +X 256\n')
    for y in range(128):
        fout.write(bytes([2,2,1,0]))
        row=[]
        for x in range(256):
            col=(5.,3.,1.) if 30<x<50 and y<45 else ((.12,.24,.48) if y<65 else (.06,.04,.02))
            e=math.frexp(max(col))[1]
            row.append([int(a*256/2**e) for a in col]+[e+128])
        for j in range(4):
            for x in range(0,256,64):fout.write(bytes([64]+[px[j] for px in row[x:x+64]]))
launch='platform/LaunchActivity.kt'
# 此实验不使用手部追踪。保留权限声明，测试子包不申请也不授予该权限，Provider 仍按原流程报告无权限。
write(launch,sub(read(launch),'        runCatching {\n            requestPermissions(', '        if (!com.pasukalu.tokyoplatformxr.BuildConfig.DEBUG) runCatching {\n            requestPermissions('))
views=json.loads((t/'views.json').read_text(encoding='utf8'))
poses=''
for v0 in views:
    p=v0['p'];x,y,z=[a-b for a,b in zip(v0['q'],p)]
    pitch=math.atan2(y,math.hypot(x,z));yaw=math.atan2(-x,-z)
    poses+=f'''            {int(v0["id"])} -> floatArrayOf({p[0]}f,{p[1]}f,{p[2]}f,{pitch}f,{yaw}f)\n'''
cmd+='''
                "r_mode" -> {
                    val m=intent.getStringExtra("test")?:"base"
                    registry.variant(m)
                    Meter.mode=m
                    applyPlayerAnchorToWorldRoot()
                    Log.i("R6TEST","MODE $m items="+items.statusText()+" n="+registry.size+" hud="+settings.perfHudEnabled+" boot="+rBoot)
                }
                "r_view" -> rView(intent.getIntExtra("v",1))
                "r_chart" -> runCatching {
                    val p=headPoseProvider.latestPose!!
                    chart.show(stageRoot!!,p.position,p.rotation)
                    chart.update(stageRoot!!,intent.getStringExtra("test")?:"ref")
                }.onFailure { Log.e("R6TEST","CHART_FAIL "+it.toString()) }
'''
c=sub(c,'    fun attachScene(','''    val rBoot = runCatching{java.io.File(appContext.filesDir,"r6boot").readText().trim()}.getOrDefault("normal")
    private val chart=Chart()
    private fun rView(index:Int){
        val a=when(index){
'''+poses+'''            else -> return
        }
        val pose=headPoseProvider.latestPose ?: return
        val reverse=Quat(Vector3(1f,0f,0f),-a[3]).times(Quat(Vector3(0f,1f,0f),-a[4]))
        val q=pose.rotation.times(reverse)
        val d=q.rotateVector(Vector3(a[0],a[1],a[2]))
        val hp=pose.position
        val origin=Vector3(hp.x-d.x,hp.y-d.y,hp.z-d.z)
        Meter.mode="view"
        hudEntity?.enabled=false;fallbackMenuEntity?.enabled=false;controlPanelEntity?.enabled=false
        worldRoot!!.components[TransformComponent::class.java]?.apply{setPosition(origin);setQuaternion(q)}
        Log.i("R6TEST","VIEW $index hmd=$hp rot="+pose.rotation+" root=$origin")
    }

    fun attachScene(''')
c=sub(c,'devTickCount = frameTickCount','''if(Meter.mode=="view")return
        if(Meter.mode!="quiet" || frameTickCount%60L==0L) devTickCount = frameTickCount
        if(Meter.mode=="move"){
            val t=System.nanoTime()
            val pos=playerAnchor.worldPosition
            val z=.17f*sin((t%3000000000L)*2.0943951e-9).toFloat()
            worldRoot?.components[TransformComponent::class.java]?.apply{
                setPosition(Vector3(-pos.x,-pos.y,-pos.z+z))
                setQuaternion(Quat(Vector3(0f,1f,0f),0f));setScaleVector(Vector3(1f,1f,1f))
            }
            Meter.nativeNs+=System.nanoTime()-t
        }''')
c=sub(c,'        scanHover(controllerData, handData, hmdPose)','''        if(Meter.mode!="noray")scanHover(controllerData, handData, hmdPose)''')
c=sub(c,'    fun dispose() {','    fun dispose() {\n        chart.close(stageRoot)')
c=sub(c,'        val panel = controlPanelEntity ?: return\n        if (!panel.valid) return\n        val wantVisible','        val panel = controlPanelEntity\n        val wantVisible')
c=sub(c,'if (panel.enabled != wantVisible) panel.enabled = wantVisible','if (panel!=null && panel.valid && panel.enabled != wantVisible) panel.enabled = wantVisible')
c=sub(c,'        val hud = hudEntity ?: return\n        val fallback','        val fallback')
c=sub(c,'        if (!hud.valid) return','        val hud = hudEntity ?: return\n        if (!hud.valid) return')
c=sub(c,'            facilities?.attach(wRoot)','            if (rBoot!="bare") facilities?.attach(wRoot)')
c=sub(c,'            items.attachInitialItems(currentEra)','            if(rBoot!="bare")items.attachInitialItems(currentEra)')
c=sub(c,'                items.onEraChanged(targetEra)','                if(rBoot!="bare")items.onEraChanged(targetEra)')
h=sub(h,'            AttachmentPanel(\n                id = MENU_PANEL_ID','            if(controller.rBoot!="nomenu") AttachmentPanel(\n                id = MENU_PANEL_ID')
h=sub(h,'            AttachmentPanel(\n                id = PERF_HUD_ID','            if(controller.rBoot!="nohud") AttachmentPanel(\n                id = PERF_HUD_ID')
for field,flag in [('MENU_PANEL_ID','nomenu'),('PERF_HUD_ID','nohud')]:
    h=sub(h,f'attachments.entity({field})',f'if(controller.rBoot=="{flag}")null else attachments.entity({field})')
for marker in ['if (settings.menuOpen || settings.devPanelOpen)', 'if (!settings.menuOpen && !settings.photoHideHints)', 'if (settings.perfHudEnabled && !settings.photoHideHints && !settings.menuOpen)']:
    h=sub(h,marker,'androidx.compose.runtime.SideEffect { com.pasukalu.tokyoplatformxr.runtime.Meter.side++ }\n                '+marker)
reg=read('runtime/InteractionRegistry.kt')
reg=sub(reg,'        val hits = scene.rayCast(','        Meter.rays++\n        val hits = scene.rayCast(')
reg=sub(reg,'    fun clear() {','''    private var snapshot:Map<Long,Boolean>?=null
    private var hoverOff=false
    fun variant(key:String){
        if(snapshot==null)snapshot=byEntityId.mapValues { it.value.entity.selfEnabled }
        val remove=key=="nohover"
        for((id,e) in byEntityId){
            if(!e.entity.valid)continue
            e.entity.enabled=(snapshot?.get(id)?:false) && key!="none" && !(key=="noitems" && e.kind==InteractableKind.ITEM)
            if(e.kind!=InteractableKind.ITEM && remove!=hoverOff){
                if(remove)e.entity.components.remove(HoverEffectComponent::class.java)
                else e.entity.components.set(HoverEffectComponent())
            }
        }
        hoverOff=remove
    }
    fun clear() {''')
write('runtime/InteractionRegistry.kt',reg)
