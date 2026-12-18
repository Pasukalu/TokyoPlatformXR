using UnityEngine;
using UnityEditor;
using System.IO;

namespace Hoshi
{
    public partial class Studio
    {
        static partial void MoreStills(Camera cam)
        {
            FilmState(0,0,0,Vector4.zero,4);
            Shader.SetGlobalVector("_UdonHKDesk",new Vector4(-1,0,0,0));
            Shot(cam,LogDir+"/Bells",V(-.011f,1.54f,3.71f),V(0,1.27f,5.852f),71);
            Shot(cam,LogDir+"/Conductor",V(.11f,1.52f,-2.02f),V(0,1.01f,0),64);
            Shot(cam,LogDir+"/Intro",V(-.273f,1.54f,-10.617f),V(-2.022f,1.39f,-9.45f),59);
            Shot(cam,LogDir+"/Mixer",V(.28f,1.58f,-10.592f),V(2.029f,1.39f,-9.45f),59);
            // Evidence of the two new states: second step of a first visit and the
            // armed automatic detail. Both globals return to the idle value below.
            Shader.SetGlobalVector("_UdonHKGuide",new Vector4(1,0,0,0));
            Shader.SetGlobalVector("_UdonHKAuto",Vector4.one);
            Shot(cam,LogDir+"/IntroGuide",V(-.273f,1.54f,-10.617f),V(-2.022f,1.39f,-9.45f),59);
            Shot(cam,LogDir+"/MixerAuto",V(.28f,1.58f,-10.592f),V(2.029f,1.39f,-9.45f),59);
            Shader.SetGlobalVector("_UdonHKGuide",new Vector4(-1,0,0,0));
            Shader.SetGlobalVector("_UdonHKAuto",Vector4.zero);
            Shot(cam,LogDir+"/Photo",V(.18f,1.48f,-10.6f),V(0,1.43f,-14.72f),59);
            Shot(cam,LogDir+"/Harp",V(-2.956f,1.64f,.2f),V(-4.91f,1.23f,1.31f),69);
            Shot(cam,LogDir+"/Organ",V(2.95f,1.54f,.15f),V(4.89f,1.28f,1.31f),69);
            Shot(cam,LogDir+"/Book",V(-13.512f,2.115f,.02f),V(-15.391f,2.153f,.11f),63);
            Shot(cam,LogDir+"/Piano",V(13.46f,2.01f,-.12f),V(15.519f,1.861f,0),61);
            Shot(cam,LogDir+"/West",V(11.62f,2.18f,.44f),V(15,1.42f,.41f),70);
            Shot(cam,LogDir+"/Garden",V(6.58f,1.52f,3.89f),V(1.29f,1.78f,-4.15f),66);
            Shot(cam,LogDir+"/Rose",V(-5.7f,5.14f,-3.24f),V(.1f,.7f,1),69);
            Shot(cam,LogDir+"/Plan",V(.01f,33f,-.8f),Vector3.zero,61);
            Shot(cam,LogDir+"/Return",V(0,1.47f,12.1f),V(0,2.5f,0),62);
            FilmState(0,1,.25f,Vector4.one,6.5f);
            Shot(cam,LogDir+"/Pier",V(-.43f,1.51f,9.79f),V(-2.2f,5,27),62);
            Shot(cam,LogDir+"/Lounge",V(-11.58f,2.14f,-.17f),V(-15,1.87f,0),69);
        }
    }
}
