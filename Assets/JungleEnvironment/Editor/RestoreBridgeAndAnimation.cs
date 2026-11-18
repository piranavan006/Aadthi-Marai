using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class RestoreBridgeAndAnimation
{
 public static void Apply()
 {
  var current=SceneManager.GetActiveScene();var network=GameObject.Find("06 - Branching trail network").transform;
  var backup=EditorSceneManager.OpenScene("Assets/JungleEnvironment/JungleSanctuary_BeforeDanger.unity",OpenSceneMode.Additive);
  try{
   Transform source=null;foreach(var root in backup.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name=="River crossing - timber footbridge")source=t;
   if(source==null)throw new Exception("Original bridge missing from backup.");
   SceneManager.SetActiveScene(current);var old=network.Find("River crossing - timber footbridge");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
   var restored=UnityEngine.Object.Instantiate(source.gameObject);restored.name="River crossing - timber footbridge";SceneManager.MoveGameObjectToScene(restored,current);restored.transform.SetParent(network,true);
  }finally{EditorSceneManager.CloseScene(backup,true);SceneManager.SetActiveScene(current);}
  var danger=GameObject.Find("07 - Broken crossing crocodiles and trail hazards");if(danger!=null){var remove=new List<GameObject>();foreach(Transform child in danger.transform)if(child.name=="Open bridge gap - fall danger"||child.name=="Floating broken bridge timber")remove.Add(child.gameObject);foreach(var go in remove)UnityEngine.Object.DestroyImmediate(go);}
  var shader=Shader.Find("Jungle/AnimatedCrocodile");if(shader==null)throw new Exception("Swimming shader not compiled.");
  var skin=AssetDatabase.LoadAssetAtPath<Material>("Assets/JungleEnvironment/Materials/CrocodileWetSkin.mat");skin.shader=shader;EditorUtility.SetDirty(skin);
  foreach(var croc in UnityEngine.Object.FindObjectsByType<JungleCrocodile>(FindObjectsSortMode.None)){if(!croc.bridgeLurker){croc.swimSpeed=.9f;croc.patrolRadius=3.2f;}EditorUtility.SetDirty(croc);}
  var camera=GameObject.Find("Broken bridge danger camera");if(camera!=null)camera.name="Bridge crocodile camera";
  if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.sceneViewState.alwaysRefresh=true;
  UnityEngine.Application.runInBackground=SessionState.GetBool("DangerPreviousBackground",false);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(current);EditorSceneManager.SaveScene(current);
 }
}
