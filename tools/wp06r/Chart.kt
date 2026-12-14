package com.pasukalu.tokyoplatformxr.runtime
import android.graphics.Bitmap
import android.util.Log
import com.pico.spatial.core.ecs.*
import com.pico.spatial.core.ecs.resource.*
import com.pico.spatial.core.math.Color4
import com.pico.spatial.core.math.EulerAngles
import com.pico.spatial.core.math.Vector3
import com.pico.spatial.core.math.Quat

/** 同一球网格。上排线性灰，下排金属、中灰纹理、AO、法线、可变发光。仅调试副本。 */
class Chart {
    private val res=mutableListOf<AutoCloseable>()
    private var root:Entity?=null
    private var change:PhysicallyBasedMaterial?=null
    private var original:StageEnvironmentLightingComponent?=null
    private var observed:StageEnvironmentLightingComponent?=null
    private fun tex(pixel:Int, second:Int=pixel):TextureResource {
        val b=Bitmap.createBitmap(64,64,Bitmap.Config.ARGB_8888)
        for(y in 0..63) for(x in 0..63)b.setPixel(x,y,if((x/8+y/8)%2==0)pixel else second)
        val t=TextureResource.create(b);res.add(t);b.recycle();return t
    }
    fun show(stage:Entity,pos:Vector3,rot:Quat) {
        if(root!=null)return
        val g=Entity();root=g
        g.components.set(TransformComponent(pos,rot,Vector3(1f,1f,1f)))
        val sphere=MeshResource.createSphere(.103f);res.add(sphere)
        val back=MeshResource.createBox(Vector3(1.86f,.96f,.015f),0f);res.add(back)
        val bg=UnlitMaterial.create(BlendingMode.OPAQUE).apply{ setBaseColor(Color4(.065f,.065f,.065f,1f)) };res.add(bg)
        fun put(mesh:MeshResource,m:Material,x:Float,y:Float,z:Float){
            val e=Entity()
            e.components.set(TransformComponent(Vector3(x,y,z),EulerAngles(0f,0f,0f),Vector3(1f,1f,1f)))
            e.components.set(ModelComponent(mesh,m));g.addChild(e)
        }
        put(back,bg,0f,0f,-1.47f)
        val mid=tex(0xff767676.toInt())
        val checker=tex(0xff505050.toInt(),0xffaaaaaa.toInt())
        val normal=tex(0xff8080ff.toInt(),0xffbf80ee.toInt())
        for(j in 0..2) for(i in 0..5){
            val x=(i-2.5f)*.26f;val y=(1-j)*.26f
            val l=floatArrayOf(.018f,.04f,.09f,.18f,.42f,.75f)[i]
            val a=if(j==0)l else .18f
            val m=PhysicallyBasedMaterial.create(BlendingMode.OPAQUE)
            res.add(m)
            m.setBaseColor(Color4(a,a,a,1f));m.setRoughness(.65f);m.setMetallic(0f)
            if(j==1)when(i){
                0,1->{m.setMetallic(1f);m.setRoughness(if(i==0).12f else .8f)}
                2->{m.setBaseColor(Color4(1f,1f,1f,1f));m.setBaseColorTexture(mid)}
                3->m.setAmbientOcclusion(.12f)
                4->{m.setNormalTexture(normal);m.setBaseColorTexture(checker);m.setRoughnessTexture(checker)}
                5->{change=m;m.setEmissiveColor(Color4(0f,0f,0f,1f))}
            }
            if(j==2){
                val u=UnlitMaterial.create(BlendingMode.OPAQUE);res.add(u)
                u.setBaseColor(Color4(l,l,l,1f));put(sphere,u,x,y,-1.30f)
            }else put(sphere,m,x,y,-1.30f)
        }
        stage.addChild(g)
        original=stage.components[StageEnvironmentLightingComponent::class.java]
        Log.i("R6TEST","CHART rows=3 cols=6 exponent="+original?.intensityExponent)
    }
    fun update(stage:Entity,key:String) {
        val ibl=stage.components[StageEnvironmentLightingComponent::class.java]
        when(key){
            "emit"->change?.setEmissiveColor(Color4(.08f,.25f,.6f,1f))
            "muted"->ibl?.intensityExponent = -12f
            "reset"->ibl?.intensityExponent = 1.6f
            "hdr"->{
                val opt=ImageBasedLightingGenerationOption().apply{
                    name="wp06r_hdr";desiredCubemapFaceSize=128L;sampleQuality=ImageBasedLightingSampleQuality.FAST
                    textureEncoding=TextureEncoding.LINEAR
                }
                val t=TextureResource.load("sky/r6.hdr",LoadType.FROM_ASSETS,opt);res.add(t)
                val comp=StageEnvironmentLightingComponent(ImageBasedLightSource.Single(t),1.6f)
                stage.components.set(comp);observed=comp
            }
        }
        Log.i("R6TEST","MATERIAL $key exponent="+stage.components[StageEnvironmentLightingComponent::class.java]?.intensityExponent)
    }
    fun close(stage:Entity?){
        root?.let{if(it.valid)it.destroy(true)};root=null
        if(observed!=null && stage!=null) original?.let{stage.components.set(it)}
        res.reversed().forEach{runCatching{it.close()}};res.clear()
    }
}
