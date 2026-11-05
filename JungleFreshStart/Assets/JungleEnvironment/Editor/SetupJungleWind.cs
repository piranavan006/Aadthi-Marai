using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SetupJungleWind
{
 public static string Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");
 var shader=Shader.Find("Jungle/WindTrees");if(shader==null)throw new Exception("Wind shader missing");
 foreach(var error in ShaderUtil.GetShaderMessages(shader))if(error.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)throw new Exception(error.message);
 var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,"Assets/JungleEnvironment/JungleSanctuary_BeforeTreeWind.unity",true);
 const string folder="Assets/JungleEnvironment/TreeWind";System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();
 var materialMap=new Dictionary<Material,Material>();var seen=new HashSet<GameObject>();int renderers=0;
 foreach(var name in new[]{"01 - Canopy and ancient trees","Shadowfen dense canopy","Dreadwood twisted trees","Dense expanded ancient tree canopy","Additional density in original Dreadwood","Rootbound dense giant trees","Rootbound dense shadow canopy","Nightfall dense layered trees","Dense trees reclaiming the old village"}){
  var group=GameObject.Find(name);if(group==null)continue;
  foreach(Transform tree in group.transform){if(!tree.gameObject.activeInHierarchy||tree.name.ToLowerInvariant().Contains("fern")||!seen.Add(tree.gameObject))continue;
   foreach(var renderer in tree.GetComponentsInChildren<MeshRenderer>()){
    var mats=renderer.sharedMaterials;
    for(int i=0;i<mats.Length;i++){var source=mats[i];if(source==null)continue;if(source.shader==shader)continue;if(!materialMap.TryGetValue(source,out var wind)){wind=new Material(source);wind.name=source.name+" - wind";wind.shader=shader;wind.enableInstancing=true;wind.SetShaderPassEnabled("MotionVectors",false);AssetDatabase.CreateAsset(wind,folder+"/WindMaterial"+materialMap.Count+".mat");materialMap.Add(source,wind);}mats[i]=wind;}
    renderer.sharedMaterials=mats;
    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)&~StaticEditorFlags.BatchingStatic);
    renderers++;
   }
   var controller=tree.GetComponent<JungleTreeWind>();if(controller==null)controller=tree.gameObject.AddComponent<JungleTreeWind>();controller.swayStrength=Mathf.Clamp(.25f+tree.GetComponentsInChildren<Renderer>().Length*.025f,.3f,.55f);controller.Configure();EditorUtility.SetDirty(controller);
  }
 }
 foreach(SceneView view in SceneView.sceneViews){view.sceneViewState.alwaysRefresh=true;view.Repaint();}
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Wind saved on "+seen.Count+" trees / "+renderers+" mesh renderers, "+materialMap.Count+" preserved material variants. Shared deformation in lighting, shadow and depth passes.";
 }
}
