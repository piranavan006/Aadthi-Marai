using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static class UpgradeJungle
{
 const string Root="Assets/JungleEnvironment";
 public static readonly Vector2[][] Routes={
 new[]{new Vector2(-9,-44),new Vector2(-10,-31),new Vector2(-9,-20),new Vector2(-6,-7),new Vector2(-7,8),new Vector2(-8,23),new Vector2(-2,31),new Vector2(1,34)},
 new[]{new Vector2(-6,-7),new Vector2(-17,1),new Vector2(-23,15),new Vector2(-19,29),new Vector2(-8,23)},
 new[]{new Vector2(-7,8),new Vector2(-1,9),new Vector2(5,10),new Vector2(12,12),new Vector2(20,22),new Vector2(15,34),new Vector2(1,34)},
 new[]{new Vector2(-17,1),new Vector2(-17,-12),new Vector2(-9,-20)},
 new[]{new Vector2(-8,23),new Vector2(-15,40),new Vector2(-26,44)} };
 static float RiverX(float z)=>5+Mathf.Sin(z*.065f)*2.5f;
 public static float PathDistance(Vector2 p){float min=1000;foreach(var route in Routes)for(int i=0;i<route.Length-1;i++){Vector2 a=route[i],d=route[i+1]-a;float u=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);min=Mathf.Min(min,Vector2.Distance(p,a+d*u));}return min;}
 static Mesh SaveMesh(string name,List<Vector3> v,List<int> t,List<Vector2> uv){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Root+"/Meshes/"+name+".asset");return m;}
 static GameObject Surface(string name,Mesh mesh,Material material,Transform parent){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return go;}
 static void Water(Transform parent)
 {
  var old=GameObject.Find("04 - River waterfall and spray");if(old!=null)Object.DestroyImmediate(old);
  var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/River.mat");mat.SetColor("_BaseColor",new Color(.025f,.12f,.105f));mat.SetColor("_ShallowColor",new Color(.17f,.29f,.19f));EditorUtility.SetDirty(mat);
  var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
  for(int i=0;i<=180;i++){float z=-50+i*.5f;float pool=Mathf.Exp(-Mathf.Pow((z-35)/5,2));float width=2.75f+Mathf.Sin(z*.31f)*.22f+pool*3;for(int j=0;j<=8;j++){float u=j/8f;v.Add(new Vector3(RiverX(z)+(u*2-1)*width,.58f,z));uv.Add(new Vector2(u,z*.1f));}if(i<180)for(int j=0;j<8;j++){int k=i*9+j;t.AddRange(new[]{k,k+9,k+1,k+1,k+9,k+10});}}
  Surface("River - depth refraction and reflected canopy",SaveMesh("NaturalRiver",v,t,uv),mat,parent);
  var falls=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Waterfall.mat");falls.SetColor("_FoamColor",new Color(.88f,.93f,.89f));EditorUtility.SetDirty(falls);
  for(int layer=0;layer<3;layer++){
   v=new List<Vector3>();t=new List<int>();uv=new List<Vector2>();
   for(int y=0;y<=36;y++)for(int x=0;x<=12;x++){float u=x/12f,w=y/36f;float spread=Mathf.Lerp(3.1f,2.4f,w);v.Add(new Vector3(RiverX(38)+(u-.5f)*spread+(layer-1)*1.05f+Mathf.Sin(w*7+layer)*.15f,.63f+w*14.6f,39.7f-Mathf.Pow(1-w,2)*3.2f+layer*.14f));uv.Add(new Vector2(u,w));if(x<12&&y<36){int k=y*13+x;t.AddRange(new[]{k,k+13,k+1,k+1,k+13,k+14});}}
   Surface("Waterfall curtain "+(layer+1),SaveMesh("FallingWaterLayer"+layer,v,t,uv),falls,parent);
  }
  var foam=new Material(mat);foam.name="ImpactFoam";foam.SetFloat("_Waterfall",2);AssetDatabase.CreateAsset(foam,Root+"/Materials/ImpactFoam.mat");v=new List<Vector3>();t=new List<int>();uv=new List<Vector2>();
  for(int z=0;z<2;z++)for(int x=0;x<2;x++){v.Add(new Vector3(RiverX(36)+(x-.5f)*10,.62f,35+(z-.5f)*7));uv.Add(new Vector2(x,z));}t.AddRange(new[]{0,2,1,1,2,3});Surface("Impact foam and circulating eddies",SaveMesh("ImpactFoam",v,t,uv),foam,parent);
  var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);tex.name="SoftSpray";for(int y=0;y<64;y++)for(int x=0;x<64;x++){float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;tex.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),2)));}tex.Apply();AssetDatabase.CreateAsset(tex,Root+"/Materials/SoftSpray.asset");
  var mistMat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));mistMat.name="Soft waterfall spray";mistMat.SetTexture("_BaseMap",tex);mistMat.SetFloat("_Surface",1);mistMat.SetFloat("_Blend",0);mistMat.SetFloat("_SrcBlend",5);mistMat.SetFloat("_DstBlend",10);mistMat.SetFloat("_ZWrite",0);mistMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mistMat.EnableKeyword("_ALPHABLEND_ON");mistMat.renderQueue=3000;AssetDatabase.CreateAsset(mistMat,Root+"/Materials/SoftMist.mat");
  for(int type=0;type<2;type++){
   var go=new GameObject(type==0?"Waterfall fine mist":"Waterfall impact droplets",typeof(ParticleSystem));go.transform.SetParent(parent);go.transform.position=new Vector3(RiverX(36),1,36);go.transform.rotation=Quaternion.Euler(-90,0,0);var ps=go.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.duration=5;main.loop=true;main.prewarm=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=type==0?3.4f:1.4f;main.startSpeed=type==0?.5f:2.8f;main.startSize=type==0?2.4f:.07f;main.gravityModifier=type==0?-.015f:.65f;main.startColor=type==0?new Color(.77f,.86f,.79f,.16f):new Color(.8f,.9f,.85f,.5f);main.maxParticles=type==0?100:400;
   var emission=ps.emission;emission.rateOverTime=type==0?22:180;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=32;shape.radius=type==0?2.5f:1.8f;var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});fade.color=gradient;go.GetComponent<ParticleSystemRenderer>().sharedMaterial=mistMat;ps.Play();
  }
  var probe=new GameObject("River canopy reflection probe",typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();probe.transform.SetParent(parent);probe.transform.position=new Vector3(5,4,6);probe.size=new Vector3(60,32,100);probe.center=new Vector3(0,5,0);probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.AllFacesAtOnce;probe.resolution=128;probe.boxProjection=true;probe.nearClipPlane=.3f;probe.farClipPlane=110;probe.RenderProbe();
 }
 static void Bridge(Transform parent)
 {
  var bridge=new GameObject("River crossing - timber footbridge");bridge.transform.SetParent(parent);var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/TreeBark.mat");Vector3 a=new Vector3(-1,1.6f,9),b=new Vector3(12,1.6f,12);Quaternion rotation=Quaternion.LookRotation(b-a);float length=Vector3.Distance(a,b);
  for(int i=0;i<=35;i++){var plank=GameObject.CreatePrimitive(PrimitiveType.Cube);plank.name="Timber deck plank";plank.transform.SetParent(bridge.transform);float u=i/35f;var p=Vector3.Lerp(a,b,u);p.y=1.25f+Mathf.Sin(u*Mathf.PI)*.12f;plank.transform.position=p;plank.transform.rotation=rotation*Quaternion.Euler(0,0,Mathf.Sin(i*3.8f)*1.2f);plank.transform.localScale=new Vector3(2.5f,.16f,length/35f*.93f);plank.GetComponent<Renderer>().sharedMaterial=mat;}
  for(int s=-1;s<=1;s+=2)for(int i=0;i<7;i++){var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.name="Bridge railing post";post.transform.SetParent(bridge.transform);post.transform.position=Vector3.Lerp(a,b,i/6f)+rotation*new Vector3(s*1.27f,.3f,0);post.transform.localScale=new Vector3(.12f,.55f,.12f);post.GetComponent<Renderer>().sharedMaterial=mat;}
  foreach(int s in new[]{-1,1}){var rail=GameObject.CreatePrimitive(PrimitiveType.Cube);rail.name="Bridge handrail";rail.transform.SetParent(bridge.transform);rail.transform.position=(a+b)*.5f+rotation*new Vector3(s*1.27f,.8f,0);rail.transform.rotation=rotation;rail.transform.localScale=new Vector3(.09f,.09f,length);rail.GetComponent<Renderer>().sharedMaterial=mat;}
 }
 public static void Apply()
 {
  if(GameObject.Find("06 - Branching trail network")!=null)throw new Exception("Upgrade already applied; edit existing routes.");
  var terrain=Object.FindFirstObjectByType<Terrain>();var original=terrain.terrainData;var data=Object.Instantiate(original);data.name="BranchingJungleTerrain";AssetDatabase.CreateAsset(data,Root+"/Terrain/BranchingJungleTerrain.asset");
  int res=data.heightmapResolution;float[,] heights=data.GetHeights(0,0,res,res);var position=terrain.transform.position;
  for(int z=0;z<res;z++)for(int x=0;x<res;x++){
   float wx=position.x+x/(float)(res-1)*data.size.x,wz=position.z+z/(float)(res-1)*data.size.z;float old=heights[z,x]*data.size.y;float pool=Mathf.Exp(-Mathf.Pow((wz-35)/5,2));float width=2.75f+Mathf.Sin(wz*.31f)*.22f+pool*3;
   float bank=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(wx-RiverX(wz))-(width-.4f))/1.4f));float path=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((PathDistance(new Vector2(wx,wz))-1.1f)/1.4f));float h=Mathf.Lerp(old,1.05f,path*.85f);heights[z,x]=Mathf.Lerp(h,.025f+Mathf.PerlinNoise(wx*.9f,wz*.9f)*.06f,bank)/data.size.y;
  }
  data.SetHeights(0,0,heights);int ar=data.alphamapResolution;float[,,] alpha=data.GetAlphamaps(0,0,ar,ar);
  for(int z=0;z<ar;z++)for(int x=0;x<ar;x++){float wx=position.x+x/(float)(ar-1)*data.size.x,wz=position.z+z/(float)(ar-1)*data.size.z;float jitter=(Mathf.PerlinNoise(wx*.9f+91,wz*.9f)-.5f)*.5f;float path=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((PathDistance(new Vector2(wx,wz))+jitter-1.05f)/1.2f));float cliff=Mathf.Clamp01((Mathf.Abs(wx)-27)/15)*.75f;alpha[z,x,1]=path;alpha[z,x,2]=cliff*(1-path);alpha[z,x,0]=1-alpha[z,x,1]-alpha[z,x,2];}
  data.SetAlphamaps(0,0,alpha);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
  var network=new GameObject("06 - Branching trail network");
  for(int r=0;r<Routes.Length;r++){var route=new GameObject(new[]{"Main trail - entry to waterfall","Western jungle loop","River crossing and eastern loop","Southern shortcut","Exploration trail to overlook"}[r]);route.transform.SetParent(network.transform);foreach(var p in Routes[r]){var marker=new GameObject("Trail waypoint");marker.transform.SetParent(route.transform);marker.transform.position=new Vector3(p.x,terrain.SampleHeight(new Vector3(p.x,0,p.y))+.1f,p.y);}}
  foreach(var name in new[]{"01 - Canopy and ancient trees","02 - Ferns broadleaves and understory","03 - Mossy rocks and waterfall cliff"}){
   var group=GameObject.Find(name);if(group==null)continue;var remove=new List<GameObject>();foreach(Transform child in group.transform){var p=child.position;float distance=PathDistance(new Vector2(p.x,p.z));if(distance<(name.StartsWith("01")?2.9f:name.StartsWith("02")?2.55f:2.3f)&&!child.name.Contains("cliff")){remove.Add(child.gameObject);continue;}float previous=original.GetInterpolatedHeight((p.x-position.x)/data.size.x,(p.z-position.z)/data.size.z);float current=data.GetInterpolatedHeight((p.x-position.x)/data.size.x,(p.z-position.z)/data.size.z);child.position+=Vector3.up*(current-previous);}foreach(var go in remove)Object.DestroyImmediate(go);
  }
  var waterRoot=new GameObject("04 - Natural river waterfall and reflections");Water(waterRoot.transform);Bridge(network.transform);
  var cam=Camera.main;var cd=cam.GetUniversalAdditionalCameraData();cd.requiresDepthTexture=true;cd.requiresColorTexture=true;var urp=UniversalRenderPipeline.asset;urp.supportsCameraDepthTexture=true;urp.supportsCameraOpaqueTexture=true;EditorUtility.SetDirty(urp);
  cam.transform.position=new Vector3(-7.5f,3.2f,-18);cam.transform.LookAt(new Vector3(-8,1.5f,2));cam.fieldOfView=67;
  var view=new GameObject("Waterfall showcase camera",typeof(Camera)).GetComponent<Camera>();view.transform.position=new Vector3(-1.5f,2.2f,23);view.transform.LookAt(new Vector3(RiverX(38),7,39));view.fieldOfView=60;view.nearClipPlane=.1f;view.farClipPlane=150;view.enabled=false;view.allowHDR=true;var extra=view.GetUniversalAdditionalCameraData();extra.renderPostProcessing=true;extra.requiresDepthTexture=true;extra.requiresColorTexture=true;
  EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);EditorSceneManager.SaveScene(terrain.gameObject.scene);Debug.Log("Natural water and five connected jungle routes saved.");
 }
}
