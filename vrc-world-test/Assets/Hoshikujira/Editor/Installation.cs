using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharp;
using UdonSharpEditor;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using TokyoPlatform.Udon;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Hoshi
{
    public partial class Studio
    {
        HKRoom room;
        HKSound sound;
        HKConductor conductor;
        readonly List<UdonSharpBehaviour> proxies=new List<UdonSharpBehaviour>();
        readonly Batch permanent=new Batch(),guides=new Batch(),lights=new Batch();
        readonly List<Transform> hints=new List<Transform>();
        readonly List<Transform> wheels=new List<Transform>();
        readonly List<Transform> volumes=new List<Transform>();
        readonly List<Transform> cheap=new List<Transform>();
        readonly List<Transform> anchors=new List<Transform>();
        static readonly string[] captions={
            "风弦琴  /  風  /  Harp", "月台钟  /  駅  /  Chime", "潮汐管风琴  /  潮  /  Organ",
            "合奏  /  鳴らす  /  Conduct", "中文  /  日本語  /  EN", "音量  /  Sound", "画质  /  画質  /  Detail",
            "舒缓  /  穏やか  /  Motion", "摄影  /  撮影  /  Photo", "合影  /  鏡  /  Mirror",
            "翻页  /  めくる  /  Read", "听旋律  /  聴く  /  Listen", "1  •  A", "2  •  B", "3  •  C♯", "4  •  D",
            "5  •  E", "6  •  F♯", "7  •  A"
        };
        T Behaviour<T>(Transform t) where T:UdonSharpBehaviour
        {
            T proxy=t.gameObject.AddUdonSharpComponent<T>();
            proxies.Add(proxy);return proxy;
        }
        static void Reach(UdonSharpBehaviour script,float reach)
        {
            var obj=new SerializedObject(UdonSharpEditorUtility.GetBackingUdonBehaviour(script));
            obj.FindProperty("proximity").floatValue=reach;
            obj.FindProperty("interactText").stringValue=script.InteractionText;
            obj.ApplyModifiedPropertiesWithoutUndo();
        }
        partial void Instruments();
        partial void Exhibits();
        partial void Lobby();
        partial void Memorabilia();
        HKKey Key(int code,Vector3 p,Vector3 size,float reach=2.75f)
        {
            var t=Place(artRoot,"Touch "+code.ToString("D2")+" "+captions[code],p);
            t.gameObject.layer=0;
            Collider(t,size,true);
            var key=Behaviour<HKKey>(t);key.room=room;key.code=code;
            key.InteractionText=captions[code];
            Reach(key,reach);
            return key;
        }
        void Plate(Vector3 p,float w,float h,int id,int mode=0,bool fixedArt=false,float tilt=0,bool frame=true)
        {
            Push(p,Quaternion.Euler(tilt,0,0));
            if(frame){
                Box(0,0,.031f,w+.077f,h+.077f,.054f,Ink,Glaze);
                foreach(int s in new[]{-1,1}){
                    Box(0,s*(h*.5f+.01f),.003f,w+.042f,.017f,.027f,Gold,Metal);
                    Box(s*(w*.5f+.01f),0,.003f,.018f,h+.022f,.027f,Gold,Metal);
                }
            }
            var batch=fixedArt?permanent:guides;
            int k=batch.pos.Count;
            for(int i=0;i<4;i++){
                float u=i==1||i==2?1:0,v=i>1?1:0;
                batch.Add(At(V((u-.5f)*w,(v-.5f)*h,0)),baseQ*-Z,U(u,v),C(White),U(id,mode));
            }
            batch.Quad(k,k+1,k+2,k+3);
            Pop();
        }
        void LampLens(Vector3 p,Vector3 radius,int index,int type,int rgb)
        {
            int start=b.pos.Count;int ti=b.idx.Count;
            Oval(p,radius,rgb,Light,12,8);
            int n=b.pos.Count-start;
            int baseIndex=lights.pos.Count;
            for(int j=start;j<start+n;j++)
                lights.Add(b.pos[j],b.normal[j],b.uv[j],b.tint[j],U(type,index));
            for(int j=ti;j<b.idx.Count;j++)lights.idx.Add(b.idx[j]-start+baseIndex);
            b.pos.RemoveRange(start,n);b.normal.RemoveRange(start,n);
            b.uv.RemoveRange(start,n);b.kind.RemoveRange(start,n);b.tint.RemoveRange(start,n);
            b.idx.RemoveRange(ti,b.idx.Count-ti);
        }
        void TriggerCap(int i,Vector3 p,float scale)
        {
            // The cap bulges into an isolated interaction box, ahead of the solid plinth.
            Push(p,Quaternion.Euler(32,0,0));
            int color=i<3?Lights[i]:Sun;
            Oval(Z*.034f,V(.273f,.202f,.137f)*scale,Ink,Glaze,24,11);
            Ring(-Z*.037f,X*(.253f*scale),Y*(.184f*scale),.022f,Gold,Metal,34);
            channel=i+1;
            Oval(-Z*.043f,V(.204f,.147f,.144f)*scale,color,Light,24,11);
            channel=0;
            Jewel(-Z*(.05f+.144f*scale),X*.087f*scale,Y*.114f*scale,Pearl,Light);
            Key(i,V(0,.061f,-.066f),V(.894f,.703f,.519f)*scale,3.13f);
            Pop();
        }
        Transform Wheel(Transform root,string name,Vector3 pos,float radius,int color,int spokes)
        {
            // All coordinates are local to the pin. Empty batch is required.
            Check(b.pos.Count==0,name+" has an unflushed body");
            var anchor=Place(root,name+" axis",pos);
            Push(Vector3.zero);
            baseP=O;baseQ=Quaternion.identity;
            Ring(O,X*radius,Y*radius,radius*.056f,Gold,Metal,36);
            Ring(O,X*(radius*.776f),Y*(radius*.776f),radius*.029f,color,Light,30,5);
            for(int i=0;i<spokes;i++){
                float a=i*Tau/spokes;
                var p=V(Cos(a)*radius,Sin(a)*radius,0);
                Rod(p*.17f,p,.013f,Gold,Metal,5);
                Jewel(p,p.normalized*radius*.139f,V(-p.y,p.x,0)*.08f,color);
            }
            Bead(O,radius*.168f,Gold,Metal);
            Pop();
            return Seal(name,brass,anchor,0,false);
        }
        void Seat(Vector3 p,float yaw,float width=1.8f)
        {
            Push(p,yaw);
            // Positive local Z is the seated player's line of sight.
            Box(0,.334f,0,width,.114f,.598f,Walnut,Wood);
            Box(0,.389f,0,width+.02f,.037f,.598f,Gold,Metal);
            Box(0,.449f,0,width-.018f,.102f,.557f,Lac,Glaze);
            Box(0,.742f,-.29f,width,.442f,.11f,Lac,Glaze);
            Box(0,.985f,-.298f,width+.051f,.069f,.136f,Gold,Metal);
            Box(0,.63f,-.217f,width,.038f,.029f,Gold,Metal);
            for(int i=0;i<13;i++){
                var a=V((i-6)*width/14,.803f,-.223f);
                Jewel(a,Y*.104f,X*.046f,i%3==0?Copper:Sea,Metal);
            }
            foreach(int k in new[]{-1,1}){
                float x=k*(width*.5f-.071f);
                Box(x,.19f,0,.092f,.38f,.471f,Ink,Glaze);
                Curve(V(x,.45f,.24f),V(x,.743f,.15f),V(x,.617f,-.119f),V(x,.81f,-.27f),.037f,Gold);
                var t=Place(artRoot,"Window seat",V(k*width*.221f,.516f,.051f));
                Collider(t,V(width*.448f,.39f,.63f),true,Y*.133f);
                var station=t.gameObject.AddComponent<VRC.SDK3.Components.VRCStation>();
                station.PlayerMobility=VRC.SDKBase.VRCStation.Mobility.Immobilize;
                station.seated=true;station.disableStationExit=false;station.canUseStationFromStation=false;
                station.stationEnterPlayerLocation=Node(t,"Sit");
                station.stationExitPlayerLocation=Node(t,"Stand",V(0,-.459f,.982f));
                var use=Behaviour<StationSeatController>(t);
                use.vrcStation=station;use.InteractionText="坐下  /  座る  /  Sit";Reach(use,2.46f);
            }
            Block("Bench",Y*.225f,V(width,.45f,.545f));
            Block("Backrest",V(0,.71f,-.287f),V(width,.578f,.131f));
            Pop();
        }
        void BindAudio()
        {
            AudioClip Clip(string s)=>Load<AudioClip>(s.Contains("/")?s:Dir+"Sound/"+s+".wav");
            AudioClip FromStation(string s)=>Clip(Tokyo+"Audio/"+s+".wav");
            AudioClip Record(string s)=>Clip(Tide+"Media/"+s+".wav");
            AudioSource Source(Transform owner,string title,Vector3 p,float near=0,float far=0,AudioClip clip=null,bool loop=false){
                var t=Node(owner,title,p);
                var a=t.gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;a.clip=clip;a.volume=0;
                a.dopplerLevel=0;a.priority=112;a.spatialBlend=far>0?1:0;
                var spatial=t.gameObject.AddComponent<VRCSpatialAudioSource>();
                a.spatialize=far>0;spatial.EnableSpatialization=far>0;
                if(far>0){
                    a.minDistance=near;a.maxDistance=far;
                    a.rolloffMode=AudioRolloffMode.Linear;
                    spatial.Near=near;spatial.Far=far;spatial.Gain=0;
                    spatial.UseAudioSourceVolumeCurve=false;
                }
                return a;
            }
            var bus=sound.transform;
            sound.wash=Source(bus,"Pacific",O,0,0,Clip("ebb"),true);
            sound.concert=Source(bus,"Fourth train",O);
            sound.call=Source(whale,"Bow",V(-5,.42f,0),11,67);
            sound.rolling=Source(train,"Traction",O,6,113,FromStation("train_wheel_loop"),true);
            sound.phonograph=Source(bus,"Shellac",V(-15.47f,1.86f,0),1.9f,7);
            sound.keys=Source(bus,"Key bed",O);
            sound.panel=Source(bus,"Foley",O);
            sound.layers=Enumerable.Range(0,6).Select(i=>Source(bus,"Crossfade "+i,O,0,0,null,true)).ToArray();
            sound.taps=Enumerable.Range(0,4).Select(j=>Source(bus,"Attack "+j,volumes[j].position,2.9f,19)).ToArray();
            sound.notes=Enumerable.Range(0,7).Select(i=>Clip("note"+i)).ToArray();
            sound.touch=Enumerable.Range(0,4).Select(i=>Clip("touch"+i)).ToArray();
            sound.cylinders=Enumerable.Range(0,9).Select(i=>Clip("cylinder"+i)).ToArray();
            sound.suite=new[]{Clip("dusk"),Clip("dawn")};
            sound.sounding=new[]{Clip("sounding0"),Clip("sounding1")};
            sound.stories=new[]{Record("mio"),Record("aoi"),Record("rail"),Record("return"),FromStation("koenji_melody")};
            sound.click=FromStation("sfx_ui_click");
            sound.completed=Clip("recall");
            sound.legacy=FromStation("sfx_bell_shrine");
        }
        partial void Installation()
        {
            room=Behaviour<HKRoom>(Node(world,"Private listening"));
            sound=Behaviour<HKSound>(Node(world,"Orchestra"));
            conductor=Behaviour<HKConductor>(Node(world,"Network score"));
            room.conductor=conductor;room.sound=sound;
            room.whale=whale;room.calves=shoal;room.train=train;room.portrait=keyLight;
            Instruments();
            Exhibits();
            Lobby();
            Memorabilia();
            var glyphs=Finish("Letterpress","Legend","_Table","Lexicon","_Book","Record","_Intro","Overture",
                "_Crest","Marquee","_License","Imprint","_Photo",Tide+"Media/duet.png","_Faces",Tide+"Media/portraits.png");
            if(lights.pos.Count>0)Seal("Living lights",Finish("Resonance","Touch"),artRoot,.33f,false,lights);
            if(guides.pos.Count>0)hints.Add(Seal("Legends",glyphs,artRoot,0,false,guides));
            if(permanent.pos.Count>0)Seal("Museum print",glyphs,artRoot,0,false,permanent);
            BindAudio();
        }
        partial void Score()
        {
            room.labels=hints.Select(g=>g.gameObject).ToArray();
            foreach(var tr in world.GetComponentsInChildren<Transform>(true)){
                if(tr.name=="Water image")cheap.Add(tr);
            }
            cheap.Add(wisps);cheap.Add(flotilla);cheap.Add(shoal);
            room.expensive=cheap.Select(g=>g.gameObject).ToArray();
            room.wheels=wheels.ToArray();
            foreach(var proxy in proxies)
                UdonSharpEditorUtility.CopyProxyToUdon(proxy);
            Report("Bound Udon="+proxies.Count+" wheels="+wheels.Count+" sources="+world.GetComponentsInChildren<AudioSource>(true).Length);
        }
    }
}
