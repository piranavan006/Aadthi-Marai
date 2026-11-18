using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class BuildJungleWind {
 const string Dir="Assets/Temple/CompactJungle/Wind/";
 public static string GenerateShader(){
  Directory.CreateDirectory(Dir);var package=Directory.GetDirectories("Library/PackageCache","com.unity.render-pipelines.universal@*").First(p=>File.Exists(p+"/Shaders/Lit.shader"));
  var input=File.ReadAllText(package+"/Shaders/LitInput.hlsl");input=input.Replace("UNITY_TEXTURE_STREAMING_DEBUG_VARS;","float _PlantWindHeight;\nfloat _PlantWindAmplitude;\nfloat _PlantFlutter;\nfloat _PlantRootY;\nUNITY_TEXTURE_STREAMING_DEBUG_VARS;");File.WriteAllText(Dir+"JungleWindLitInput.hlsl",input);
  var shader=File.ReadAllText(package+"/Shaders/Lit.shader").Replace("Shader \"Universal Render Pipeline/Lit\"","Shader \"Temple/Jungle Wind Lit\"");shader=shader.Replace("// Specular vs Metallic workflow","_PlantWindHeight(\"Wind bend height\",Float)=32\n_PlantWindAmplitude(\"Wind amplitude metres\",Float)=0.5\n_PlantFlutter(\"Leaf flutter metres\",Float)=0.08\n_PlantRootY(\"Fixed ground height\",Float)=-0.2\n// Specular vs Metallic workflow");shader=shader.Replace("Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl","JungleWindLitInput.hlsl");
  string[] includes={"LitForwardPass.hlsl","ShadowCasterPass.hlsl","LitGBufferPass.hlsl","DepthOnlyPass.hlsl","LitDepthNormalsPass.hlsl"};string[] vertices={"LitPassVertex","ShadowPassVertex","LitGBufferPassVertex","DepthOnlyVertex","DepthNormalsVertex"};
  for(int i=0;i<includes.Length;i++){string vertex=vertices[i],custom="TempleWind_"+vertex,original="TempleOriginal_"+vertex,position=i==3?"position":"positionOS";string line="#include \"Packages/com.unity.render-pipelines.universal/Shaders/"+includes[i]+"\"";string wrapper="#include \"JungleWindDeformation.hlsl\"\n#define "+vertex+" "+original+"\n"+line+"\n#undef "+vertex+"\nVaryings "+custom+"(Attributes input) { UNITY_SETUP_INSTANCE_ID(input); input."+position+".xyz=TempleWindPositionOS(input."+position+".xyz); return "+original+"(input); }";shader=shader.Replace("#pragma vertex "+vertex,"#pragma vertex "+custom).Replace(line,wrapper);}
  File.WriteAllText(Dir+"JungleWindLit.shader",shader);AssetDatabase.Refresh();return "Generated wind-aware URP Lit forward, deferred, shadow and depth passes";
 }
 static bool Eligible(Material m){if(!m)return false;string path=AssetDatabase.GetAssetPath(m),name=m.name.ToLowerInvariant();return (path.StartsWith("Assets/Temple/CompactJungle/")||path.StartsWith("Assets/FreeScans/"))&&(name.StartsWith("island_tree")||name.StartsWith("fern_02"));}
 public static string Apply(){
  if(Application.isPlaying)throw new Exception("Stop Play first");if(Object.FindAnyObjectByType<TempleJungleWind>())throw new Exception("Wind controller already exists");var shader=Shader.Find("Temple/Jungle Wind Lit");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Wind shader not ready or has errors");
  var jungle=GameObject.Find("COMPACT TEMPLE JUNGLE • shaded perimeter and hanging vines").transform;var renderers=Object.FindObjectsByType<Renderer>().Where(r=>r.sharedMaterials.Any(Eligible)).ToArray();
  var protectedItems=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c&&c!=jungle&&!(c is Renderer r&&renderers.Contains(r))).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var source=renderers.SelectMany(r=>r.sharedMaterials).Where(Eligible).Distinct().ToArray();var map=new Dictionary<Material,Material>();foreach(var src in source){var m=new Material(src);m.name=src.name+" • wind";m.shader=shader;bool fern=src.name.Contains("fern"),leaf=src.name.Contains("leaves")||src.name.Contains("branches");m.SetFloat("_PlantWindHeight",fern?1.8f:32);m.SetFloat("_PlantWindAmplitude",fern?.18f:.56f);m.SetFloat("_PlantFlutter",fern?.035f:leaf?.075f:0);m.SetFloat("_PlantRootY",-.2f);m.enableInstancing=true;m.SetShaderPassEnabled("MotionVectors",false);m.SetShaderPassEnabled("XRMotionVectors",false);AssetDatabase.CreateAsset(m,Dir+m.name.Replace(" • ","_")+".mat");map[src]=m;}
  foreach(var r in renderers){r.sharedMaterials=r.sharedMaterials.Select(m=>m&&map.TryGetValue(m,out var replacement)?replacement:m).ToArray();EditorUtility.SetDirty(r);}
  var go=new GameObject("JUNGLE WIND • canopy sway and leaf flutter");go.transform.SetParent(jungle,false);go.AddComponent<TempleJungleWind>();
  var changes=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected component changes: "+string.Join(",",changes.Select(c=>c.Key.name)));
  PrefabUtility.SaveAsPrefabAsset(jungle.gameObject,"Assets/Temple/CompactJungle/CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());string report="GPU wind material copies="+map.Count+"; active tree/fern renderers="+renderers.Length+". One global wind controller; stable ground-weighted trunks, slow canopy sway, asynchronous gusts, leaf flutter and lighter fern sway. Forward/GBuffer/shadow/depth/depth-normal deformation matched. Original materials, meshes, transforms, architecture, quest, cameras, lights and collision preserved. Protected components="+protectedItems.Count+"; changes=0. Prefab refreshed.";File.WriteAllText("../TempleStoneEvidence/JungleWindAudit.txt",report);return report;
 }
}
