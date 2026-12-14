"""只改 pico-unity 内的 shader 副本，强制从 FAST-01 原文件重建，避免重复插入。"""
from pathlib import Path
p=Path(__file__).resolve().parents[1]
src=p.parent/'research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Astra02/Shaders'
dst=p/'Assets/StationData/Astra02/Shaders'
def write(name,s):
    (dst/name).write_text(s,encoding='utf-8')
def read(name):return (src/name).read_text(encoding='utf-8-sig')
n='StationField.cginc'
s=read(n).replace('sampler3D _StationField;', '''sampler3D _StationField;
float4 _TPEvent,_TPWave;''')
s=s.replace('g.indirect.diffuse=indirect*s.Occlusion;', '''g.indirect.diffuse=indirect*s.Occlusion*lerp(half3(1,1,1),half3(.105,.17,.265),_TPEvent.x);
    g.indirect.specular*=1.-.81*_TPEvent.x;''')
write(n,s)
n='StationSurface.cginc'
s=read(n).replace('struct Input {','''void Leaves(inout appdata_full v){
    if(_LeafTransmission>.001){
        float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
        float gust=sin(w.z*.83+w.x*.39+_Time.y*1.34)+.42*sin(w.z*1.9+_Time.y*2.32);
        float reach=saturate(w.y*.64+.06)*(1.-.77*_TPEvent.x);
        v.vertex.xyz+=mul((float3x3)unity_WorldToObject,float3(.029,.006,.013)*gust*reach);
    }
}
struct Input {
    float3 worldPos;''')
s=s.replace('    o.Emission=tex2D(_EmissionMap,i.uv_MainTex).rgb*_EmissionColor.rgb;', '''    o.Emission=tex2D(_EmissionMap,i.uv_MainTex).rgb*_EmissionColor.rgb;
    if(_TPWave.w>0.0001){
        float3 wp=i.worldPos;
        float d=length(wp-float3(_TPWave.y,1.2,_TPEvent.w));
        d+=.38*sin(dot(wp,float3(1.6,4.2,2.1)))+.085*sin(wp.z*23.);
        float crest=saturate(1.-abs(d-_TPWave.w)*.63);
        o.Emission+=half3(.21,.63,.87)*crest*crest;
    }''')
write(n,s)
for variant in ['Cutout','Opaque','Transparent']:
    n='Station'+variant+'.shader'
    s=read(n).replace('exclude_path:deferred','exclude_path:deferred novertexlights nolightmap nodynlightmap')
    if variant=='Cutout':s=s.replace(' addshadow',' addshadow vertex:Leaves')
    write(n,s)

