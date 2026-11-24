using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class MergeJungleTrails
{
 const string Folder="Assets/JungleEnvironment/Shadowfen";
 static float Distance(Vector2 p)=>Mathf.Min(UpgradeJungle.PathDistance(p),Mathf.Min(BuildShadowfen.Distance(p,BuildShadowfen.Links),BuildShadowfen.Distance(p,BuildShadowfen.Routes)));
 public static string Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");
  if(GameObject.Find("10 - Unified jungle trails")!=null)throw new Exception("Already merged");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,"Assets/JungleEnvironment/JungleSanctuary_BeforeTrailMerge.unity",true);
  var east=GameObject.Find("Jungle Terrain - winding trail and river banks").GetComponent<Terrain>();var west=GameObject.Find("Shadowfen Terrain - connected western extension").GetComponent<Terrain>();
  var eastLayers=east.terrainData.terrainLayers;var westLayers=west.terrainData.terrainLayers;
  var trail=Object.Instantiate(eastLayers[1]);trail.name="Continuous jungle earth trail";trail.tileSize=new Vector2(4,4);AssetDatabase.CreateAsset(trail,Folder+"/UnifiedTrail.terrainlayer");
  var layers=new[]{eastLayers[0],trail,eastLayers[2],westLayers[0]};
  foreach(var terrain in new[]{east,west})
  {
   var source=terrain.terrainData;var data=Object.Instantiate(source);data.name=terrain==east?"MergedEasternJungle":"MergedWesternJungle";AssetDatabase.CreateAsset(data,Folder+"/"+data.name+".asset");data.terrainLayers=layers;
   int r=data.alphamapResolution;var alpha=new float[r,r,4];
   for(int z=0;z<r;z++)for(int x=0;x<r;x++)
   {
    float wx=terrain.transform.position.x+x/(float)(r-1)*data.size.x,wz=terrain.transform.position.z+z/(float)(r-1)*data.size.z;
    float dark=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-66,-35,wx));float d=Distance(new Vector2(wx,wz));float noise=(Mathf.PerlinNoise(wx*.8f+90,wz*.8f)-.5f)*.28f;
    float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,2.65f,d+noise));float rock=terrain==east?Mathf.Clamp01((Mathf.Abs(wx)-27)/15)*.5f:0;rock*=1-Mathf.Clamp01((-wx-30)/8);
    alpha[z,x,1]=path;alpha[z,x,2]=rock*(1-path);alpha[z,x,0]=(1-path)*(1-rock)*(1-dark);alpha[z,x,3]=(1-path)*(1-rock)*dark;
   }
   data.SetAlphamaps(0,0,alpha);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.Flush();EditorUtility.SetDirty(data);
  }
  west.SetNeighbors(null,null,east,null);east.SetNeighbors(west,null,null,null);
  var root=new GameObject("10 - Unified jungle trails");var hidden=new GameObject("Vegetation moved off walking corridors");hidden.transform.SetParent(root.transform);hidden.SetActive(false);int cleared=0;
  foreach(var name in new[]{"01 - Canopy and ancient trees","02 - Ferns broadleaves and understory","Shadowfen dense canopy","Shadowfen dense understory"})
  {
   var group=GameObject.Find(name);if(group==null)continue;var move=new List<Transform>();bool tree=name.Contains("Canopy")||name.Contains("canopy");foreach(Transform child in group.transform){var p=child.position;if(Distance(new Vector2(p.x,p.z))<(tree?4.3f:3.1f))move.Add(child);}foreach(var child in move){child.SetParent(hidden.transform,true);cleared++;}
  }
  // Fade the canopy colour gradually across the meeting point.
  foreach(var name in new[]{"01 - Canopy and ancient trees","Shadowfen dense canopy","02 - Ferns broadleaves and understory","Shadowfen dense understory"})
  {
   var group=GameObject.Find(name);if(group==null)continue;foreach(Transform child in group.transform){float x=child.position.x;if(x< -68||x> -32)continue;float shade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-32,-68,x));foreach(var renderer in child.GetComponentsInChildren<Renderer>()){var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);var mat=renderer.sharedMaterial;if(mat!=null&&mat.HasProperty("_BaseColor")){var c=mat.GetColor("_BaseColor");block.SetColor("_BaseColor",c*Color.Lerp(Color.white,new Color(.8f,.88f,.9f),shade));renderer.SetPropertyBlock(block);}}}
  }
  var camera=GameObject.Find("Trail network overview camera").GetComponent<Camera>();camera.transform.position=new Vector3(-40,140,10);camera.transform.rotation=Quaternion.Euler(90,0,0);camera.orthographic=true;camera.orthographicSize=66;camera.farClipPlane=350;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(-45,1,15),Quaternion.Euler(58,0,0),100);
  return "Merged terrain paint; widened all trails; cleared "+cleared+" vegetation objects. "+BuildShadowfen.ValidateConnections();
 }
}
