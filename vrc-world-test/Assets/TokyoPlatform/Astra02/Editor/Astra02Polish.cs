using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TokyoPlatform.Udon;
public static class Astra02Polish {
 public static void Run(){
  var sc=EditorSceneManager.OpenScene("Assets/TokyoPlatform/Astra02Candidate/Candidate.unity");
  var c=Object.FindObjectOfType<TokyoEraController>();
  if(!c||!c.era2126Root) throw new System.Exception("era root missing");
  var shader=Shader.Find("Standard");
  var matPath="Assets/TokyoPlatform/Astra02Candidate/FAST01_Puddle.mat";
  var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
  if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}
  mat.SetColor("_Color",new Color(.08f,.18f,.20f,.72f));
  mat.SetFloat("_Metallic",.15f); mat.SetFloat("_Glossiness",.96f);
  mat.SetFloat("_Mode",3f); mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
  mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); mat.SetInt("_ZWrite",0);
  mat.DisableKeyword("_ALPHATEST_ON"); mat.EnableKeyword("_ALPHABLEND_ON"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
  mat.renderQueue=3000; EditorUtility.SetDirty(mat);
  var old=GameObject.Find("FAST01_2126_Puddle"); if(old) Object.DestroyImmediate(old);
  var go=GameObject.CreatePrimitive(PrimitiveType.Plane); go.name="FAST01_2126_Puddle";
  var col=go.GetComponent<Collider>(); if(col) Object.DestroyImmediate(col);
  go.transform.SetParent(c.era2126Root.transform,false);
  go.transform.localPosition=new Vector3(2.15f,.012f,12.7f);
  go.transform.localRotation=Quaternion.identity;
  go.transform.localScale=new Vector3(3.2f,1f,2.2f);
  var r=go.GetComponent<Renderer>(); r.sharedMaterial=mat; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows=false;
  AssetDatabase.SaveAssets();
  if(!EditorSceneManager.SaveScene(sc,"Assets/TokyoPlatform/Astra02Candidate/Candidate.unity")) throw new System.Exception("save failed");
  Debug.Log("FAST01 POLISH OK puddle");
 }
}
