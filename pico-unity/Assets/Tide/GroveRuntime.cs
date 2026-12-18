using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Koenji {
public sealed partial class StationGame {
    // Device A/B via the existing launch-extra mechanism. Never replace source meshes or High.
    GroveTiles grove;
    HashSet<Renderer> groveParents=new HashSet<Renderer>();
    MeshRenderer[] groves;
    Renderer[] branches;
    MeshFilter[] filters;
    bool[] far;
    int groveShown;
    int GroveShown => groveShown;
    void PrepareGrove(){
#if UNITY_EDITOR
        if(!UnityEditor.SessionState.GetBool("Koenji.Tide.GroveProof",false))return;
#else
        if(!store.Isolated || LaunchInt("v5grove")!=1)return;
#endif
        grove=Resources.Load<GroveTiles>("TideGrove");
        if(!grove || !grove.canopy || grove.sections.Length!=grove.parents.Length)return;
        var map=new Dictionary<string,Renderer>();
        foreach(var r in fastCutoutRenderers)if(r && r.transform.IsChildOf(ruins.transform))map[r.name]=r;
        for(int i=0;i<grove.sections.Length;i++)
            if(!grove.sections[i] || !map.ContainsKey(grove.parents[i])) { Debug.LogWarning("GROVE asset mismatch");return; }
        filters=new MeshFilter[grove.sections.Length];far=new bool[filters.Length];
        groves=new MeshRenderer[grove.sections.Length];branches=new Renderer[groves.Length];
        for(int i=0;i<groves.Length;i++){
            var parent=map[grove.parents[i]]; groveParents.Add(parent);branches[i]=parent;
            var obj=new GameObject("TideGrove"+i);obj.transform.SetParent(parent.transform,false);
            obj.layer=parent.gameObject.layer;filters[i]=obj.AddComponent<MeshFilter>();filters[i].sharedMesh=grove.sections[i];
            var r=obj.AddComponent<MeshRenderer>();r.enabled=false;r.sharedMaterial=parent.sharedMaterial;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            groves[i]=r;
        }
        Debug.Log("GROVE ready "+groves.Length);
    }
    void TickGrove(Vector3 eye){
        groveShown=0;
        if(groves==null)return;
        for(int i=0;i<groves.Length;i++) {
            var r=groves[i];
            // Evaluate distance using the full mesh so topology swaps cannot move the threshold.
            var a=grove.sections[i].bounds;
            var local=filters[i].transform.InverseTransformPoint(eye); local.y=a.center.y;
            float d=a.SqrDistance(local);
            bool show=fastMaterials && cullCutoutDist>0 && d<cullCutoutDist*cullCutoutDist;
            if(show)groveShown++;
            if(r.enabled!=show)r.enabled=show;
            if(!show)continue;
            // Hysteresis prevents material flutter when a player rocks near a boundary.
            bool remote=d>(far[i]?256f:324f);
            if(far[i]!=remote) {
                far[i]=remote;
                bool hasFar=grove.distant!=null && grove.distant.Length==groves.Length && grove.distant[i];
                filters[i].sharedMesh=remote && hasFar?grove.distant[i]:grove.sections[i];
            }
            var chosen=remote?grove.canopy:branches[i].sharedMaterial;
            if(r.sharedMaterial!=chosen)r.sharedMaterial=chosen;
        }
    }
}
}
