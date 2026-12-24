// Standalone persistence regression fixture, never included in Unity Assets.
// Non-persistence SDK and rendering calls are inert; this is NOT a VRChat simulator.
using System;
using System.Collections.Generic;
using VRC.SDKBase;

namespace UdonSharp {
    public enum BehaviourSyncMode { None }
    public sealed class UdonBehaviourSyncModeAttribute : Attribute { public UdonBehaviourSyncModeAttribute(BehaviourSyncMode mode){} }
    public class UdonSharpBehaviour { public virtual void OnPlayerRestored(VRCPlayerApi p){} public virtual void Interact(){} }
}
namespace UnityEngine {
    public static class Time { public static float time, deltaTime=.016f; }
    public class GameObject { public bool activeSelf; public void SetActive(bool value){activeSelf=value;} }
    public class Transform { public Vector3 localPosition; public Quaternion localRotation; }
    public class AudioSource { public bool isPlaying; }
    public struct Color { public Color(float a,float b,float c){} public static Color Lerp(Color a,Color b,float t){return a;} }
    public class Light { public Color color; public float intensity; }
    public struct Quaternion {
        public static Quaternion Euler(float a,float b,float c){return new Quaternion();}
        public static Quaternion RotateTowards(Quaternion a,Quaternion b,float t){return a;}
        public static float Angle(Quaternion a,Quaternion b){return 0;}
    }
    public struct Vector3 {
        public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t){return a;}
    }
    public struct Vector4 { public Vector4(float a,float b,float c,float d){} }
    public static class Mathf {
        public const float PI=(float)Math.PI;
        public static float Clamp(float x,float a,float b){return Math.Min(b,Math.Max(a,x));}
        public static float Clamp01(float x){return Clamp(x,0,1);}
        public static float Min(float a,float b){return Math.Min(a,b);}
        public static float Max(float a,float b){return Math.Max(a,b);}
        public static float Sin(float t){return (float)Math.Sin(t);}
        public static float Cos(float t){return (float)Math.Cos(t);}
        public static float Exp(float t){return (float)Math.Exp(t);}
        public static float Repeat(float t,float n){return t%n;}
        public static float SmoothStep(float a,float b,float t){return a;}
        public static float MoveTowards(float a,float b,float step){return b;}
    }
    public static class Debug { public static void Log(string _){} }
}
namespace VRC.SDKBase {
    public class VRCPlayerApi {
        public bool isLocal; public enum TrackingDataType {Head}
        public struct TrackingData { public UnityEngine.Vector3 position; }
        public TrackingData GetTrackingData(TrackingDataType _){return new TrackingData();}
        public UnityEngine.Vector3 GetPosition(){return new UnityEngine.Vector3();}
        public bool IsUserInVR(){return false;} public static int GetPlayerCount(){return 1;}
    }
    public static class Networking {
        public static VRCPlayerApi LocalPlayer=new VRCPlayerApi{isLocal=true};
        public static double GetServerTimeInSeconds(){return UnityEngine.Time.time;} public static bool IsOwner(object x){return true;}
    }
    public static class Utilities { public static bool IsValid(object x){return x!=null;} }
    public static class VRCShader { public static int PropertyToID(string x){return 0;} public static void SetGlobalVector(int i,UnityEngine.Vector4 v){} }
}
namespace VRC.SDK3.Persistence {
    public static class PlayerData {
        public static Dictionary<string, object> Values=new Dictionary<string, object>();
        public static int reads,writes;
        public static bool HasKey(VRCPlayerApi p,string key){reads++;return Values.ContainsKey(key);}
        public static bool TryGetInt(VRCPlayerApi p,string key,out int val){
            reads++;object v;if(Values.TryGetValue(key,out v)&&v is int){val=(int)v;return true;}val=0;return false;
        }
        public static int GetInt(VRCPlayerApi p,string key){int v;TryGetInt(p,key,out v);return v;}
        public static bool GetBool(VRCPlayerApi p,string key){reads++;object v;return Values.TryGetValue(key,out v)&&v is bool&&(bool)v;}
        public static void SetInt(string key,int v){Values[key]=v;writes++;}
        public static void SetBool(string key,bool v){Values[key]=v;writes++;}
    }
}
namespace Hoshi {
    public class HKConductor {
        public int score,revision,flightZero,loopZero; public bool flight,night; public object gameObject;
        public float _Seconds(int zero){return UnityEngine.Time.time-zero;} public bool _Ready(){return false;} public void _Request(int c){}
    }
    public class HKSound {
        public int level; public UnityEngine.AudioSource phonograph=new UnityEngine.AudioSource();
        public void _Level(int v){level=v;} public void _Bell(){} public void _Note(int k){} public void _Page(int k){}
        public void _Reward(){} public void _Press(int i){}
        public void _Mix(int a,bool b,bool c,int d,float e,float f,float g){}
    }
}
