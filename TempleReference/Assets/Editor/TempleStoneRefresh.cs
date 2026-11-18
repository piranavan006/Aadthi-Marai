#pragma warning disable 0618
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Object=UnityEngine.Object;
public static class TempleStoneRefresh {
 public const string Dir="Assets/Temple/WeatheredStone/";
 public const string Evidence="../TempleStoneEvidence/";
 static Dictionary<string,string> baseline;
 static Dictionary<string,string> untouchedMaterials;
 static string environment;
 static Material[] stones;
 static Material trim,moss,recess;
 static string[] eligible={"Ancient mossy carved stone","Weathered carved granite trim","Thick moss on temple ledges","Deep aged architectural recess"};
 static bool Architecture(Renderer r){return (r.transform.root.name.StartsWith("NEW SACRED JUNGLE TEMPLE")||r.transform.root.name.StartsWith("ENTERABLE TEMPLE"))&&r.name!="Jungle rock escarpment";}
 static Component[] Components(){return UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();}
 static string State(Component c){string json=EditorJsonUtility.ToJson(c);return c is Renderer?Regex.Replace(json,"\"m_Materials\":\\[.*?\\]","\"m_Materials\":[]"):json;}
 public static string Begin(){
  Directory.CreateDirectory(Evidence);
  baseline=Components().ToDictionary(c=>c.GetEntityId().ToString(),State);
  untouchedMaterials=Components().OfType<Renderer>().Where(r=>!Architecture(r)).ToDictionary(r=>r.GetEntityId().ToString(),r=>string.Join("|",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"null")));
  environment=RenderSettings.fogColor+"|"+RenderSettings.fogDensity+"|"+RenderSettings.ambientSkyColor+"|"+RenderSettings.ambientEquatorColor+"|"+RenderSettings.ambientGroundColor;
  Capture("Before_CurrentAngle.png",true);
  File.WriteAllText(Evidence+"Diagnosis.txt","Scene View: "+SceneView.lastActiveSceneView.cameraMode+"\nFog: "+RenderSettings.fogColor+" density="+RenderSettings.fogDensity+"\nAmbient sky: "+RenderSettings.ambientSkyColor+"\nOriginal main stone: mossy_rock_Diffuse + green tint (0.66,0.72,0.59).\nOriginal trim tint (0.70,0.71,0.60). Normal Shaded mode already active. No selection/debug tint caused the green.\n");
  return "Baseline recorded: "+baseline.Count+" components, "+untouchedMaterials.Count+" protected renderers";
 }
 static Color Hex(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
 static Material Material(string name,string hex,string scan,float scale,float joints,float mossAmount){
  string path=Dir+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find("Temple/Weathered Archaeological Stone"));AssetDatabase.CreateAsset(m,path);}
  string source="Assets/Temple/Photographic/";
  m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(source+scan+"_Diffuse.jpg"));
  m.SetTexture("_NormalTex",AssetDatabase.LoadAssetAtPath<Texture2D>(source+scan+"_nor_gl.jpg"));
  m.SetTexture("_ArmTex",AssetDatabase.LoadAssetAtPath<Texture2D>(source+scan+"_arm.jpg"));
  m.SetColor("_BaseColor",Hex(hex));m.SetFloat("_Scale",scale);m.SetFloat("_NormalStrength",.58f);m.SetFloat("_BlockStrength",joints);m.SetFloat("_MossAmount",mossAmount);m.SetFloat("_SmoothnessCap",.16f);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
 }
 static void Materials(){
  stones=new[]{Material("01 Aged grey ashlar","68645D","rock_surface",.42f,.65f,.035f),Material("02 Dark grey weathered stone","494842","rock_surface",.39f,.55f,.025f),Material("03 Brown grey aged stone","756A60","rock_surface",.44f,.55f,.03f),Material("04 Neutral grey masonry","625F59","old_stone_wall",.065f,.15f,.025f),Material("05 Charcoal aged blocks","55524C","rock_surface",.41f,.6f,.02f)};
  trim=Material("06 Eroded stone mouldings","92897C","rock_surface",.55f,.12f,.015f);
  moss=Material("07 Sparsely mossed ledge stone","68645D","rock_surface",.46f,.38f,.14f);
  recess=Material("08 Deep charcoal stone recess","302F2B","old_stone_wall",.35f,.15f,.01f);
 }
 public static string Apply(){
  if(baseline==null)throw new Exception("Record baseline before applying materials.");Materials();
  var rows=new List<string>{"GameObject path,Original material,Replacement material"};int changed=0;
  foreach(var r in Components().OfType<Renderer>().Where(Architecture)){
   var ms=r.sharedMaterials;bool edit=false;int seed=0;foreach(char c in r.name)seed=(seed*31+c)&0x7fffffff;seed=(seed+(int)Mathf.Abs(r.transform.position.x*113+r.transform.position.z*43+r.transform.position.y*17))&0x7fffffff;
   for(int i=0;i<ms.Length;i++){
    if(!ms[i]||!eligible.Contains(ms[i].name))continue;string old=ms[i].name;
    if(old==eligible[3])ms[i]=recess;
    else if(old==eligible[2])ms[i]=moss;
    else if(old==eligible[1])ms[i]=seed%5==0?trim:stones[seed%stones.Length];
    else ms[i]=stones[seed%stones.Length];
    if(ms[i]==stones[3]&&(r.name.ToLower().Contains("pillar")||r.name.ToLower().Contains("pilaster")||r.name.ToLower().Contains("column")))ms[i]=stones[0];
    rows.Add("\""+PathOf(r.transform)+"\",\""+old+"\",\""+ms[i].name+"\"");edit=true;
   }
   if(edit){r.sharedMaterials=ms;EditorUtility.SetDirty(r);changed++;}
  }
  File.WriteAllLines(Evidence+"ArchitecturalMaterialChanges.csv",rows);
  var view=SceneView.lastActiveSceneView;view.cameraMode=SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);view.sceneLighting=true;view.sceneViewState.showFog=false;view.Repaint();
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  Capture("After_CurrentAngle.png",false);
  return "Architectural renderers updated: "+changed;
 }
 static string PathOf(Transform t){return t.parent?PathOf(t.parent)+"/"+t.name:t.name;}
 public static void Capture(string name,bool fog){
  var view=SceneView.lastActiveSceneView;
  var go=new GameObject("Temporary verification camera"){hideFlags=HideFlags.HideAndDontSave};var c=go.AddComponent<Camera>();c.CopyFrom(view.camera);c.transform.SetPositionAndRotation(view.camera.transform.position,view.camera.transform.rotation);c.enabled=false;
  var rt=new RenderTexture(1900,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;var fogState=RenderSettings.fog;
  try{RenderSettings.fog=fog;c.targetTexture=rt;c.aspect=1.9f;c.Render();RenderTexture.active=rt;var t=new Texture2D(1900,1000,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1900,1000),0,0);t.Apply();File.WriteAllBytes(Evidence+name,t.EncodeToPNG());Object.DestroyImmediate(t);}
  finally{RenderSettings.fog=fogState;RenderTexture.active=previous;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
 }
 public static string Audit(){
  var all=Components().ToDictionary(c=>c.GetEntityId().ToString());var mismatches=new List<string>();
  foreach(var kv in baseline){if(!all.TryGetValue(kv.Key,out var c))mismatches.Add("Missing original component "+kv.Key);else if(State(c)!=kv.Value)mismatches.Add("Changed protected state: "+PathOf(c.transform)+" "+c.GetType().Name);}
  foreach(var kv in untouchedMaterials){if(all.TryGetValue(kv.Key,out var c)&&c is Renderer r){var current=string.Join("|",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"null"));if(current!=kv.Value)mismatches.Add("Changed environment material: "+PathOf(r.transform));}}
  string now=RenderSettings.fogColor+"|"+RenderSettings.fogDensity+"|"+RenderSettings.ambientSkyColor+"|"+RenderSettings.ambientEquatorColor+"|"+RenderSettings.ambientGroundColor;if(now!=environment)mismatches.Add("Environment lighting/fog changed");
  string report="Original components verified: "+baseline.Count+"\nProtected environment renderers verified: "+untouchedMaterials.Count+"\nDifferences outside architectural material slots: "+mismatches.Count+"\n"+string.Join("\n",mismatches);
  File.WriteAllText(Evidence+"PreservationAudit.txt",report);return report;
 }
}


