using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class BuildJungleDanger
{
 const string Root="Assets/JungleEnvironment";
 static Material wood,spike,dark,skin,eye;
 static Transform danger;
 static Material Material(string name,Color color){var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;mat.color=color;mat.SetFloat("_Smoothness",.15f);mat.enableInstancing=true;AssetDatabase.CreateAsset(mat,Root+"/Materials/"+name+".mat");return mat;}
 static GameObject Primitive(string name,PrimitiveType type,Vector3 p,Vector3 size,Material material,Transform parent){var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,true);go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
 static void Beam(string name,Vector3 a,Vector3 b,float radius,Transform parent){var go=Primitive(name,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius*2,Vector3.Distance(a,b)*.5f,radius*2),wood,parent);go.transform.up=b-a;}
 static Mesh Cone()
 {
  var v=new List<Vector3>();var tri=new List<int>();for(int i=0;i<9;i++){float a=i*Mathf.PI*2/8;v.Add(new Vector3(Mathf.Cos(a)*.11f,0,Mathf.Sin(a)*.11f));v.Add(new Vector3(0,1,0));}for(int i=0;i<8;i++){int k=i*2;tri.AddRange(new[]{k,k+1,k+2});}var m=new Mesh{name="Jagged sharpened wood spike"};m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();AssetDatabase.CreateAsset(m,Root+"/Meshes/SharpenedSpike.asset");return m;
 }
 static void BreakBridge()
 {
  var bridge=GameObject.Find("River crossing - timber footbridge").transform;Vector3 a=new Vector3(-1,0,9),b=new Vector3(12,0,12),axis=(b-a).normalized;float length=Vector3.Distance(a,b);Vector3 midpoint=Vector3.Lerp(a,b,.565f);
  var remove=new List<GameObject>();foreach(Transform child in bridge){float along=Vector3.Dot(child.position-a,axis)/length;if(child.name=="Timber deck plank"&&along>.43f&&along<.69f)remove.Add(child.gameObject);if(child.name=="Bridge handrail")remove.Add(child.gameObject);if(child.name=="Bridge railing post"&&along>.43f&&along<.69f)remove.Add(child.gameObject);}foreach(var go in remove)Object.DestroyImmediate(go);
  var rotation=Quaternion.LookRotation(axis);
  foreach(int side in new[]{-1,1}){
   var offset=rotation*new Vector3(side*1.27f,2.4f,0);Beam("Snapped handrail - west half",a+offset,Vector3.Lerp(a,b,.43f)+offset,.055f,bridge);Beam("Snapped handrail - east half",Vector3.Lerp(a,b,.69f)+offset,b+offset,.055f,bridge);
  }
  int i=0;foreach(Transform plank in bridge){if(plank.name!="Timber deck plank")continue;float along=Vector3.Dot(plank.position-a,axis)/length;if(Mathf.Abs(along-.43f)<.06f||Mathf.Abs(along-.69f)<.06f){plank.rotation*=Quaternion.Euler(i%2==0?24:-18,0,i%2==0?8:-12);plank.position+=Vector3.down*.13f;}i++;}
  for(i=0;i<5;i++){var p=midpoint+new Vector3((i-2)*.35f,.52f,(i%2)*.7f);var debris=Primitive("Floating broken bridge timber",PrimitiveType.Cube,p,new Vector3(.14f,.10f,1.1f),wood,danger);debris.transform.rotation=Quaternion.Euler(3,i*37,5);Object.DestroyImmediate(debris.GetComponent<Collider>());}
  var gap=new GameObject("Open bridge gap - fall danger");gap.transform.SetParent(danger);gap.transform.position=new Vector3(midpoint.x,.35f,midpoint.z);gap.transform.rotation=rotation;var box=gap.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(3.2f,.9f,3.2f);gap.AddComponent<JungleHazard>().damage=55;var body=gap.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
 }
 static GameObject Crocodile(string name,Vector3 p,float length,bool lurker,float yaw)
 {
  var root=new GameObject(name);root.transform.SetParent(danger);root.transform.position=p;root.transform.rotation=Quaternion.Euler(0,yaw,0);
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Source/Crocodile_HighRes.fbx");var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.name="Crocodile visual";model.transform.SetParent(root.transform,false);model.transform.localScale=Vector3.one*(length/2.48f);
  foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=renderer.name.StartsWith("Eye")?eye:skin;
  var collider=root.AddComponent<CapsuleCollider>();collider.direction=2;collider.height=length;collider.radius=length*.12f;collider.center=new Vector3(0,.22f,0);collider.isTrigger=true;var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
  root.AddComponent<JungleHazard>().damage=lurker?50:35;var ai=root.AddComponent<JungleCrocodile>();ai.bridgeLurker=lurker;ai.patrolRadius=lurker?0:2.3f;ai.swimSpeed=lurker?.25f:.5f;ai.damage=lurker?50:35;
  return root;
 }
 public static void Apply()
 {
  if(GameObject.Find("07 - Broken crossing crocodiles and trail hazards")!=null)throw new Exception("Danger setup already exists.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,Root+"/JungleSanctuary_BeforeDanger.unity",true);
  danger=new GameObject("07 - Broken crossing crocodiles and trail hazards").transform;wood=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/TreeBark.mat");spike=Material("WeatheredSharpenedWood",new Color(.23f,.16f,.075f));dark=Material("PitDarkEarth",new Color(.065f,.055f,.035f));skin=Material("CrocodileWetSkin",new Color(.75f,.8f,.61f));skin.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Source/Crocodile_Color.jpg"));skin.SetFloat("_Smoothness",.48f);
  var normalPath=Root+"/Source/Crocodile_Normal.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(normalPath);importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();skin.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));skin.SetFloat("_BumpScale",.65f);skin.EnableKeyword("_NORMALMAP");eye=Material("CrocodileEyes",new Color(.63f,.48f,.10f));eye.SetFloat("_Smoothness",.8f);
  BreakBridge();Crocodile("Bridge guardian - large lurking crocodile",new Vector3(6.35f,.30f,10.7f),5.4f,true,0);
  foreach(float z in new[]{-34f,-19f,-3f,20f,28f,33f}){float x=5+Mathf.Sin(z*.065f)*2.5f;Crocodile("River crocodile - patrol "+z,new Vector3(x,.35f,z),3.5f+Mathf.Abs(Mathf.Sin(z))*.8f,false,z%2==0?0:180);}
  var terrain=Object.FindFirstObjectByType<Terrain>();var previous=terrain.terrainData;var data=Object.Instantiate(previous);data.name="DangerJungleTerrain";AssetDatabase.CreateAsset(data,Root+"/Terrain/DangerJungleTerrain.asset");int resolution=data.heightmapResolution;var heights=data.GetHeights(0,0,resolution,resolution);Vector3 origin=terrain.transform.position;
  var pits=new[]{new Vector2(-8.6f,-24),new Vector2(-20,9),new Vector2(18.2f,20),new Vector2(-17,-8),new Vector2(-18,41)};var spikeMesh=Cone();
  foreach(var point in pits){
   float ground=previous.GetInterpolatedHeight((point.x-origin.x)/data.size.x,(point.y-origin.z)/data.size.z);var pit=new GameObject("Spike pit - route hazard");pit.transform.SetParent(danger);pit.transform.position=new Vector3(point.x,ground,point.y);
   for(int z=0;z<resolution;z++)for(int x=0;x<resolution;x++){float wx=origin.x+x/(float)(resolution-1)*data.size.x,wz=origin.z+z/(float)(resolution-1)*data.size.z;float distance=Vector2.Distance(new Vector2(wx,wz),point);if(distance<1.6f){float blend=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((distance-.7f)/.9f));heights[z,x]=Mathf.Lerp(heights[z,x],.02f/data.size.y,blend);}}
   var bottom=Primitive("Pit shadow earth",PrimitiveType.Cylinder,new Vector3(point.x,.08f,point.y),new Vector3(2.2f,.06f,2.2f),dark,pit.transform);Object.DestroyImmediate(bottom.GetComponent<Collider>());
   for(int i=0;i<11;i++){float angle=i*2.4f,radius=i<8?.73f:.35f;var go=new GameObject("Sharpened stake",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(pit.transform);go.transform.position=new Vector3(point.x+Mathf.Cos(angle)*radius,.12f,point.y+Mathf.Sin(angle)*radius);go.transform.rotation=Quaternion.Euler(Mathf.Sin(i)*8,0,Mathf.Cos(i)*8);go.transform.localScale=new Vector3(1,Mathf.Lerp(.65f,1.05f,(i%4)/3f),1);go.GetComponent<MeshFilter>().sharedMesh=spikeMesh;go.GetComponent<MeshRenderer>().sharedMaterial=spike;}
   var trigger=pit.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=new Vector3(0,.4f-ground,0);trigger.size=new Vector3(2,1,2);pit.AddComponent<JungleHazard>().damage=45;var rigid=pit.AddComponent<Rigidbody>();rigid.isKinematic=true;rigid.useGravity=false;
   for(int s=-1;s<=1;s+=2){var p=new Vector3(point.x+s*1.5f,ground,point.y-1.5f);Beam("Broken warning stake",p,p+Vector3.up*1.1f,.055f,pit.transform);Beam("Warning cross",p+new Vector3(-.22f,.7f,0),p+new Vector3(.22f,.95f,0),.035f,pit.transform);}
  }
  data.SetHeights(0,0,heights);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
  foreach(var p in new[]{new Vector2(-12,-3),new Vector2(-23,21),new Vector2(19,30),new Vector2(-14,-15),new Vector2(-22,42)}){
   float y=terrain.SampleHeight(new Vector3(p.x,0,p.y));var bush=new GameObject("Thorn bramble - contact hazard");bush.transform.SetParent(danger);bush.transform.position=new Vector3(p.x,y,p.y);
   for(int i=0;i<7;i++){float angle=i*Mathf.PI*2/7;Vector3 end=bush.transform.position+new Vector3(Mathf.Cos(angle)*1.1f,.6f+Mathf.Sin(i)*.2f,Mathf.Sin(angle)*1.1f);Beam("Thorn branch",bush.transform.position,end,.045f,bush.transform);for(int j=1;j<4;j++){var go=new GameObject("Bramble thorn",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(bush.transform);go.transform.position=Vector3.Lerp(bush.transform.position,end,j/4f);go.transform.rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,35);go.transform.localScale=Vector3.one*.28f;go.GetComponent<MeshFilter>().sharedMesh=spikeMesh;go.GetComponent<MeshRenderer>().sharedMaterial=spike;}}
   var box=bush.AddComponent<BoxCollider>();box.isTrigger=true;box.center=Vector3.up*.4f;box.size=new Vector3(2,1,2);bush.AddComponent<JungleHazard>().damage=12;var rb=bush.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
  }
  var camera=new GameObject("Broken bridge danger camera",typeof(Camera)).GetComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(13,5,-.8f);camera.transform.LookAt(new Vector3(6.2f,.7f,11));camera.fieldOfView=58;camera.nearClipPlane=.1f;camera.farClipPlane=140;var cd=camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();cd.renderPostProcessing=true;cd.requiresDepthTexture=true;cd.requiresColorTexture=true;
  EditorUtility.SetDirty(data);EditorUtility.SetDirty(skin);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("Danger setup saved: broken bridge, seven crocodiles, five spike pits, five bramble hazards.");
 }
}
