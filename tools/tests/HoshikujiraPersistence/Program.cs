// Run: dotnet run --project tools/tests/HoshikujiraPersistence/Regressions.csproj
// Exercise the real room and the physical key's Interact entry point against test doubles.
using System;
using System.Reflection;
using Hoshi;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

internal static class Program
{
    const string Settings="Hoshi.Settings", Visited="Hoshi.Visited";
    static HKRoom NewRoom(bool start=true)
    {
        PlayerData.Values.Clear();PlayerData.reads=PlayerData.writes=0;Time.time=1;
        var r=new HKRoom {sound=new HKSound(),conductor=new HKConductor(),whale=new Transform(),calves=new Transform(),
            train=new Transform(),orrery=new Transform(),record=new Transform(),prize=new Transform(),crank=new Transform(),
            wheels=new[]{new Transform(),new Transform(),new Transform()},mirror=new GameObject(),souvenir=new GameObject(),
            expensive=new[]{new GameObject()},labels=new[]{new GameObject()},portrait=new Light()};
        if(start)Invoke(r,"Start");
        return r;
    }
    static void Invoke(HKRoom r,string method){typeof(HKRoom).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(r,null);}
    static void Restore(HKRoom r){r.OnPlayerRestored(Networking.LocalPlayer);}
    static void Tap(HKRoom r,int code){new HKKey{room=r,code=code}.Interact();}
    static int Packed(HKRoom r){return r.language|r.volume<<2|r.detail<<4|(r.calm?64:0)|(r.photo?128:0);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void NoEarlyIO(){Check(PlayerData.reads==0&&PlayerData.writes==0,"PlayerData touched before local restoration");}
    static void LateOrRemote()
    {
        var r=NewRoom();Time.time=45;Invoke(r,"Update");
        r.OnPlayerRestored(null);r.OnPlayerRestored(new VRCPlayerApi());
        NoEarlyIO();
        PlayerData.Values[Settings]=2|8|16|64|128;
        Restore(r);Check(Packed(r)==218&&r.sound.level==2&&r.lite&&!r.labels[0].activeSelf,"late restore not applied to scene");
        int reads=PlayerData.reads;Restore(r);Check(reads==PlayerData.reads&&PlayerData.writes==0,"duplicate event");
    }
    static void VisitOnly()
    {
        foreach(object invalid in new object[]{null,-1,256,3,12,48,"bad"}){
            var r=NewRoom();PlayerData.Values[Visited]=true;
            if(invalid!=null)PlayerData.Values[Settings]=invalid;
            Restore(r);Invoke(r,"Update");
            Check(r.visited&&r.guide==-1&&Packed(r)==0&&PlayerData.writes==0,"settings must not gate visit restore");
        }
    }
    static void BeforeStart()
    {
        var r=NewRoom(false);PlayerData.Values[Settings]=2|8|16|64|128;
        Restore(r);Invoke(r,"Start");
        Check(Packed(r)==218&&r.sound.level==2&&r.lite&&!r.labels[0].activeSelf,"pre-Start restore");
    }
    static void EarlyInput()
    {
        var r=NewRoom();Time.time=45;Tap(r,5);Tap(r,7);NoEarlyIO();
        Check(r.volume==1&&r.sound.level==1&&r.calm,"controls not immediately applied");
        PlayerData.Values[Settings]=2|8|16|128;PlayerData.Values[Visited]=true;
        Restore(r);
        Check(Packed(r)==214&&(int)PlayerData.Values[Settings]==214,"untouched settings lost or early choices lost");
        Check(r.visited&&r.sound.level==1&&r.lite&&!r.labels[0].activeSelf&&PlayerData.writes==1,"merged settings not applied once");
        Tap(r,4);Check(r.language==0&&PlayerData.writes==2&&(int)PlayerData.Values[Settings]==212,"normal post-restore write");
    }
    static void EarlyVisit()
    {
        foreach(bool already in new[]{false,true}){
            var r=NewRoom();Time.time=30;r.conductor.flight=true;Invoke(r,"Update");
            Check(r.visited&&r.guide==-1,"local completion delayed");NoEarlyIO();
            if(already)PlayerData.Values[Visited]=true;
            Restore(r);Check((bool)PlayerData.Values[Visited]&&PlayerData.writes==(already?0:1),"early completion was not merged");
        }
    }
    static void FreshVisit()
    {
        var r=NewRoom();Restore(r);Check(PlayerData.writes==0,"empty save created on join");
        Time.time=30;r.conductor.flight=true;Invoke(r,"Update");Invoke(r,"Update");
        Check(r.visited&&PlayerData.writes==1&&(bool)PlayerData.Values[Visited],"late completion must save only once");
    }
    static void AllEarlyControlMasks()
    {
        for(int selected=0;selected<32;selected++){
            var r=NewRoom();
            int mask=0;int[] masks={3,12,48,64,128};
            for(int i=0;i<5;i++)if((selected&(1<<i))!=0){Tap(r,4+i);mask|=masks[i];}
            NoEarlyIO();int expected=(218&~mask)|(Packed(r)&mask);
            PlayerData.Values[Settings]=218;Restore(r);
            Check(Packed(r)==expected&&(int)PlayerData.Values[Settings]==expected&&PlayerData.writes==(mask==0?0:1),"combination "+selected);
        }
    }
    static void EarlyMirror()
    {
        var r=NewRoom();Tap(r,9);NoEarlyIO();
        PlayerData.Values[Settings]=2|8|16|128;Restore(r);
        Check(r.mirror.activeSelf&&r.detail==0&&(int)PlayerData.Values[Settings]==138,"mirror should keep full detail, not reset other choices");
    }
    static int Main(){
        int failures=0;
        foreach(Action test in new Action[]{LateOrRemote,VisitOnly,BeforeStart,EarlyInput,EarlyVisit,FreshVisit,AllEarlyControlMasks,EarlyMirror})
            try{test();Console.WriteLine("PASS "+test.Method.Name);}catch(Exception e){Console.Error.WriteLine("FAIL "+test.Method.Name+": "+e.Message);failures++;}
        return failures==0?0:1;
    }
}
