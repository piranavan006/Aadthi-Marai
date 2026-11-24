using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random=UnityEngine.Random;
using Object=UnityEngine.Object;

public static class BuildShadowfen
{
 const string Root="Assets/JungleEnvironment";
 const string Folder=Root+"/Shadowfen";
 public static readonly Vector2[][] Links={
 new[]{new Vector2(-26,44),new Vector2(-35,43),new Vector2(-42,36),new Vector2(-50,32)},
 new[]{new Vector2(-17,1),new Vector2(-31,-5),new Vector2(-40,-12),new Vector2(-50,-12)}};
 public static readonly Vector2[][] Routes={
 new[]{new Vector2(-50,32),new Vector2(-65,28),new Vector2(-76,18),new Vector2(-88,25),new Vector2(-106,32),new Vector2(-120,22)},
 new[]{new Vector2(-65,28),new Vector2(-74,42),new Vector2(-91,48),new Vector2(-109,40),new Vector2(-106,32)},
 new[]{new Vector2(-76,18),new Vector2(-72,0),new Vector2(-58,-10),new Vector2(-50,-12)},
 new[]{new Vector2(-72,0),new Vector2(-91,-9),new Vector2(-109,0),new Vector2(-111,18),new Vector2(-106,32)},
 new[]{new Vector2(-88,25),new Vector2(-94,9),new Vector2(-109,0)}};
 static Terrain original,darkTerrain;
 static Material bark,leaves,plants,stone,wood;
 static Transform root,trees,undergrowth,details;
 static int meshIndex;
 public static float Distance(Vector2 p,Vector2[][] routes){float nearest=10000;foreach(var route in routes)for(int i=0;i<route.Length-1;i++){var d=route[i+1]-route[i];float u=Mathf.Clamp01(Vector2.Dot(p-route[i],d)/d.sqrMagnitude);nearest=Mathf.Min(nearest,Vector2.Distance(p,route[i]+d*u));}return nearest;}
 static float Creek(float z)=>-98+Mathf.Sin(z*.085f)*4;
 static float Path(Vector2 p)=>Mathf.Min(Distance(p,Routes),Distance(p,Links));
 static float H(float x,float z){var t=x< -50?darkTerrain:original;return t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;}
 static Material Clone(string source,string name,Color tint){var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+source+".mat"));mat.name=name;mat.color*=tint;AssetDatabase.CreateAsset(mat,Folder+"/"+name+".mat");return mat;}
 static Mesh Mesh(string name,List<Vector3> v,List<int> t,List<Vector2> uv){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Folder+"/"+name+meshIndex+++".asset");return m;}
 static GameObject Surface(string name,Mesh mesh,Material mat,Transform parent){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;return go;}
 static Mesh Tube(Vector3[] p,float radius){var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();for(int i=0;i<p.Length;i++){var axis=(p[Mathf.Min(i+1,p.Length-1)]-p[Mathf.Max(0,i-1)]).normalized;var a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;var b=Vector3.Cross(axis,a);for(int j=0;j<=8;j++){float angle=j*Mathf.PI*2/8;v.Add(p[i]+(a*Mathf.Cos(angle)+b*Mathf.Sin(angle))*radius*Mathf.Lerp(1,.25f,i/(float)(p.Length-1)));uv.Add(new Vector2(j/8f,i*.5f));}}for(int i=0;i<p.Length-1;i++)for(int j=0;j<8;j++){int k=i*9+j;t.AddRange(new[]{k,k+9,k+1,k+1,k+9,k+10});}return Mesh("TwistedBranch",v,t,uv);}
 static Texture2D GroundTexture(string name,bool trail){var tex=new Texture2D(256,256,TextureFormat.RGB24,true);var rng=new System.Random(174);for(int y=0;y<256;y++)for(int x=0;x<256;x++){float n=Mathf.PerlinNoise(x*.045f,y*.045f)*.65f+(float)rng.NextDouble()*.35f;var c=trail?Color.Lerp(new Color(.075f,.09f,.09f),new Color(.22f,.24f,.22f),n):Color.Lerp(new Color(.025f,.055f,.045f),new Color(.10f,.16f,.11f),n);if(rng.NextDouble()<.025)c*=1.7f;tex.SetPixel(x,y,c);}tex.Apply();AssetDatabase.CreateAsset(tex,Folder+"/"+name+".asset");return tex;}
 static void TerrainAndConnections()
 {
  TerrainData old=original.terrainData;var connected=Object.Instantiate(old);AssetDatabase.CreateAsset(connected,Folder+"/OriginalTerrainWithConnections.asset");int r=connected.heightmapResolution;var heights=connected.GetHeights(0,0,r,r);var origin=original.transform.position;
  for(int z=0;z<r;z++)for(int x=0;x<r;x++){float wx=origin.x+x/(float)(r-1)*connected.size.x,wz=origin.z+z/(float)(r-1)*connected.size.z;float d=Distance(new Vector2(wx,wz),Links);float amount=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((d-1.5f)/2));heights[z,x]=Mathf.Lerp(heights[z,x],1.15f/connected.size.y,amount);}
  connected.SetHeights(0,0,heights);int ar=connected.alphamapResolution;var paint=connected.GetAlphamaps(0,0,ar,ar);
  for(int z=0;z<ar;z++)for(int x=0;x<ar;x++){float wx=origin.x+x/(float)(ar-1)*connected.size.x,wz=origin.z+z/(float)(ar-1)*connected.size.z;float trail=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Distance(new Vector2(wx,wz),Links)-1.25f)/1.3f));if(trail>0){paint[z,x,1]=Mathf.Max(paint[z,x,1],trail);paint[z,x,2]*=1-trail;paint[z,x,0]=1-paint[z,x,1]-paint[z,x,2];}}
  connected.SetAlphamaps(0,0,paint);original.terrainData=connected;original.GetComponent<TerrainCollider>().terrainData=connected;EditorUtility.SetDirty(connected);
  // Remove obstacles only in the two approach corridors.
  foreach(var name in new[]{"01 - Canopy and ancient trees","02 - Ferns broadleaves and understory","03 - Mossy rocks and waterfall cliff"}){var group=GameObject.Find(name);if(group==null)continue;var remove=new List<GameObject>();foreach(Transform child in group.transform){var p=child.position;if(Distance(new Vector2(p.x,p.z),Links)<(name.StartsWith("01")?3.2f:2.7f)){remove.Add(child.gameObject);continue;}float prior=old.GetInterpolatedHeight((p.x-origin.x)/old.size.x,(p.z-origin.z)/old.size.z);float now=connected.GetInterpolatedHeight((p.x-origin.x)/connected.size.x,(p.z-origin.z)/connected.size.z);child.position+=Vector3.up*(now-prior);}foreach(var go in remove)Object.DestroyImmediate(go);}
  var data=new TerrainData{heightmapResolution=257,alphamapResolution=256,size=new Vector3(80,24,120)};heights=new float[257,257];
  for(int z=0;z<257;z++)for(int x=0;x<257;x++){float wx=-130+x/256f*80,wz=-50+z/256f*120;float noise=Mathf.PerlinNoise((wx+200)*.055f,(wz+150)*.055f);float h=1.2f+noise*2.6f;h+=Mathf.Pow(Mathf.Clamp01((-wx-116)/14),2)*5;float path=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Path(new Vector2(wx,wz))-1.25f)/1.8f));h=Mathf.Lerp(h,1.15f,path);float creek=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(wx-Creek(wz))-1.6f)/1.8f));if(wz> -28&&wz<44)h=Mathf.Lerp(h,.10f,creek*(1-path));float seam=connected.GetInterpolatedHeight(0,z/256f);h=Mathf.Lerp(h,seam,Mathf.SmoothStep(0,1,Mathf.Clamp01((wx+58)/8)));heights[z,x]=h/24;}
  data.SetHeights(0,0,heights);var layers=new List<TerrainLayer>();foreach(bool trail in new[]{false,true}){var layer=new TerrainLayer{diffuseTexture=GroundTexture(trail?"WetTrail":"DarkMoss",trail),tileSize=new Vector2(3,3),smoothness=trail?.22f:.06f};AssetDatabase.CreateAsset(layer,Folder+"/"+(trail?"WetTrail":"DarkMoss")+".terrainlayer");layers.Add(layer);}data.terrainLayers=layers.ToArray();var alpha=new float[256,256,2];for(int z=0;z<256;z++)for(int x=0;x<256;x++){float wx=-130+x/255f*80,wz=-50+z/255f*120;float d=Path(new Vector2(wx,wz))+(Mathf.PerlinNoise(wx*1.1f,wz*1.1f)-.5f)*.35f;alpha[z,x,1]=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((d-1.1f)/1.3f));alpha[z,x,0]=1-alpha[z,x,1];}data.SetAlphamaps(0,0,alpha);AssetDatabase.CreateAsset(data,Folder+"/ShadowfenTerrain.asset");
  var terrainObject=Terrain.CreateTerrainGameObject(data);terrainObject.name="Shadowfen Terrain - connected western extension";terrainObject.transform.SetParent(root);terrainObject.transform.position=new Vector3(-130,0,-50);darkTerrain=terrainObject.GetComponent<Terrain>();darkTerrain.materialTemplate=original.materialTemplate;darkTerrain.heightmapPixelError=4;darkTerrain.SetNeighbors(null,null,original,null);original.SetNeighbors(darkTerrain,null,null,null);
 }
 static void Tree(float x,float z,float height)
 {
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Source/ForestTree.fbx");var go=(GameObject)PrefabUtility.InstantiatePrefab(source);go.name="Shadowfen canopy tree";go.transform.SetParent(trees);float scale=height/14.84f;go.transform.localScale=Vector3.one*scale;go.transform.position=new Vector3(x,H(x,z),z);go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=Array.ConvertAll(renderer.sharedMaterials,m=>renderer.name.Contains("Front")?leaves:bark);var collider=go.AddComponent<CapsuleCollider>();collider.height=height/scale;collider.radius=.55f/scale;collider.center=new Vector3(0,height/(2*scale),0);
 }
 static void Vegetation()
 {
  Random.InitState(9087);for(int i=0;i<150;i++){float x=Random.Range(-126f,-53f),z=Random.Range(-43f,63f);if(Path(new Vector2(x,z))<3.2f||Mathf.Abs(x-Creek(z))<3.4f)continue;Tree(x,z,Random.Range(17f,25f));}
  var fern=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/Fern_0.asset");var broad=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/Broadleaf_2.asset");
  for(int i=0;i<550;i++){float x=Random.Range(-127f,-52f),z=Random.Range(-44f,64f);if(Path(new Vector2(x,z))<2.5f||Mathf.Abs(x-Creek(z))<2.1f)continue;var go=Surface(i%3==0?"Glossy dark broadleaf":"Shadow fern",i%3==0?broad:fern,plants,undergrowth);go.transform.position=new Vector3(x,H(x,z),z);go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);go.transform.localScale=Vector3.one*Random.Range(.55f,1.65f);}
  for(int i=0;i<24;i++){float z=Random.Range(-28f,50f),x=Random.Range(-121f,-58f);if(Path(new Vector2(x,z))<3)continue;float y=H(x,z);var points=new Vector3[15];for(int j=0;j<15;j++){float u=j/14f;points[j]=new Vector3(x+Mathf.Sin(u*7+i)*.6f,y+2+u*13,z+Mathf.Sin(u*4)*.5f);}Surface("Hanging twisted liana",Tube(points,.065f),wood,details);}
  foreach(var center in new[]{new Vector2(-66,28),new Vector2(-89,24),new Vector2(-73,1)}){float y=H(center.x,center.y);var points=new Vector3[17];for(int j=0;j<17;j++){float u=j/16f;points[j]=new Vector3(center.x-7+u*14,y+5.1f+Mathf.Sin(u*Mathf.PI)*2,center.y+Mathf.Sin(u*4)*1.4f);}Surface("Ancient interlocking canopy arch",Tube(points,.65f),bark,details);}
  var meshes=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Source/JungleRocks.fbx").GetComponentsInChildren<MeshFilter>();for(int i=0;i<70;i++){float z=Random.Range(-30f,50f),x=Random.Range(-123f,-56f);if(Path(new Vector2(x,z))<2.8f)continue;var source=meshes[i%meshes.Length].sharedMesh;var go=Surface("Wet mossy boulder",source,stone,details);float scale=Random.Range(.7f,2.2f)/Mathf.Max(source.bounds.size.x,source.bounds.size.z);go.transform.localScale=Vector3.one*scale;go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);go.transform.position=new Vector3(x,H(x,z),z)-go.transform.rotation*(source.bounds.center*scale)+Vector3.up*.2f;go.AddComponent<MeshCollider>().sharedMesh=source;}
 }
 static void SwampAndHazards()
 {
  var material=new Material(AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/River.mat"));material.SetColor("_BaseColor",new Color(.012f,.035f,.03f));material.SetColor("_ShallowColor",new Color(.04f,.10f,.075f));AssetDatabase.CreateAsset(material,Folder+"/DarkSwampWater.mat");var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
  for(int i=0;i<=144;i++){float z=-28+i*.5f;for(int j=0;j<=6;j++){float u=j/6f;v.Add(new Vector3(Creek(z)+(u*2-1)*(2+Mathf.Sin(z*.13f)*.3f),.43f,z));uv.Add(new Vector2(u,z*.1f));}if(i<144)for(int j=0;j<6;j++){int k=i*7+j;t.AddRange(new[]{k,k+7,k+1,k+1,k+7,k+8});}}Surface("Shadowfen winding swamp stream",Mesh("SwampStream",v,t,uv),material,details);
  // Thorn ambushes sit beside the trail, leaving room to evade them.
  var spike=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/SharpenedSpike.asset");
  foreach(var p in new[]{new Vector2(-63,25),new Vector2(-78,43),new Vector2(-112,34),new Vector2(-74,4),new Vector2(-106,-2),new Vector2(-95,12)}){var patch=new GameObject("Shadowfen thorn ambush");patch.transform.SetParent(details);patch.transform.position=new Vector3(p.x,H(p.x,p.y),p.y);for(int i=0;i<14;i++){var thorn=Surface("Jagged bramble thorn",spike,wood,patch.transform);thorn.transform.localPosition=new Vector3(Mathf.Sin(i*2.4f)*.8f,0,Mathf.Cos(i*2.4f)*.8f);thorn.transform.localRotation=Quaternion.Euler(Mathf.Sin(i)*22,i*34,Mathf.Cos(i)*22);thorn.transform.localScale=new Vector3(1,Random.Range(.6f,1.3f),1);}var box=patch.AddComponent<BoxCollider>();box.isTrigger=true;box.center=Vector3.up*.55f;box.size=new Vector3(2,1.2f,2);patch.AddComponent<JungleHazard>().damage=18;var body=patch.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
 }
 static void Atmosphere()
 {
  var profile=ScriptableObject.CreateInstance<VolumeProfile>();var grade=profile.Add<ColorAdjustments>();grade.postExposure.Override(-.85f);grade.colorFilter.Override(new Color(.65f,.83f,1));grade.saturation.Override(-22);grade.contrast.Override(12);var vignette=profile.Add<Vignette>();vignette.intensity.Override(.29f);vignette.smoothness.Override(.55f);AssetDatabase.CreateAsset(profile,Folder+"/ShadowfenAtmosphere.asset");foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
  var zone=new GameObject("Local dark atmosphere - blends at forest entrances",typeof(Volume),typeof(BoxCollider));zone.transform.SetParent(root);zone.transform.position=new Vector3(-91,10,10);var box=zone.GetComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(76,42,112);var volume=zone.GetComponent<Volume>();volume.isGlobal=false;volume.priority=25;volume.blendDistance=10;volume.sharedProfile=profile;
  var fog=new Material(Shader.Find("Jungle/BoundedShadowfenMist"));fog.SetColor("_FogColor",new Color(.16f,.29f,.35f));fog.SetFloat("_Density",.042f);AssetDatabase.CreateAsset(fog,Folder+"/BoundedBlueMist.mat");var fogObject=GameObject.CreatePrimitive(PrimitiveType.Cube);fogObject.name="Local drifting height mist - Shadowfen bounds";fogObject.transform.SetParent(root);fogObject.transform.position=new Vector3(-90,14,10);fogObject.transform.localScale=new Vector3(80,30,120);Object.DestroyImmediate(fogObject.GetComponent<Collider>());fogObject.GetComponent<Renderer>().sharedMaterial=fog;fogObject.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;fogObject.GetComponent<Renderer>().receiveShadows=false;
  foreach(var p in new[]{new Vector3(-73,16,25),new Vector3(-99,17,19),new Vector3(-106,15,-3)}){var light=new GameObject("Cold canopy moonlight",typeof(Light)).GetComponent<Light>();light.transform.SetParent(root);light.transform.position=p;light.transform.rotation=Quaternion.Euler(72,-30,0);light.type=LightType.Spot;light.color=new Color(.35f,.64f,.85f);light.intensity=9;light.range=27;light.spotAngle=49;light.shadows=LightShadows.Soft;}
 }
 public static void Build()
 {
  if(GameObject.Find("08 - Shadowfen dark jungle extension")!=null)throw new Exception("Shadowfen already exists; edit the existing extension.");
  if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode before extending the scene.");
  original=Object.FindFirstObjectByType<Terrain>();if(original==null)throw new Exception("Original jungle terrain missing.");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,Root+"/JungleSanctuary_BeforeShadowfen.unity",true);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();meshIndex=0;
  root=new GameObject("08 - Shadowfen dark jungle extension").transform;trees=new GameObject("Shadowfen dense canopy").transform;trees.SetParent(root);undergrowth=new GameObject("Shadowfen dense understory").transform;undergrowth.SetParent(root);details=new GameObject("Shadowfen stream vines rocks and hazards").transform;details.SetParent(root);
  bark=Clone("TreeBark","ShadowBark",new Color(.43f,.52f,.55f));leaves=Clone("CanopyLeaves","ShadowCanopy",new Color(.52f,.66f,.64f));plants=Clone("UnderstoryGreen","ShadowUnderstory",new Color(.52f,.68f,.65f));stone=Clone("MossyRock","ShadowStone",new Color(.5f,.61f,.61f));wood=Clone("Vines","ShadowVines",new Color(.56f,.65f,.65f));
  TerrainAndConnections();Vegetation();SwampAndHazards();Atmosphere();
  var routes=new GameObject("Shadowfen connected path graph");routes.transform.SetParent(root);int id=0;foreach(var route in Links){var group=new GameObject("Existing jungle connector "+ ++id);group.transform.SetParent(routes.transform);foreach(var p in route){var marker=new GameObject("Connector waypoint");marker.transform.SetParent(group.transform);marker.transform.position=new Vector3(p.x,H(p.x,p.y)+.1f,p.y);}}
  id=0;foreach(var route in Routes){var group=new GameObject("Shadowfen branch "+ ++id);group.transform.SetParent(routes.transform);foreach(var p in route){var marker=new GameObject("Trail waypoint");marker.transform.SetParent(group.transform);marker.transform.position=new Vector3(p.x,H(p.x,p.y)+.1f,p.y);}}
  var camera=new GameObject("Shadowfen preview camera",typeof(Camera)).GetComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(-62,H(-62,29)+1.8f,29);camera.transform.LookAt(new Vector3(-81,2.7f,19));camera.fieldOfView=64;camera.nearClipPlane=.1f;camera.farClipPlane=145;camera.allowHDR=true;var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.requiresDepthTexture=true;data.requiresColorTexture=true;data.volumeLayerMask=1;data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Selection.activeGameObject=root.gameObject;
  if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(camera.transform.position+camera.transform.forward*13,camera.transform.rotation,13);
  Debug.Log("Shadowfen saved: western jungle extension, two original-jungle connections, five linked branches, swamp, local blue mist and six hazard patches.");
 }
 public static string ValidateConnections()
 {
  var graph=new Dictionary<Vector2,List<Vector2>>();
  Action<Vector2[][]> add=routes=>{foreach(var route in routes)for(int i=0;i<route.Length-1;i++){if(!graph.ContainsKey(route[i]))graph[route[i]]=new List<Vector2>();if(!graph.ContainsKey(route[i+1]))graph[route[i+1]]=new List<Vector2>();graph[route[i]].Add(route[i+1]);graph[route[i+1]].Add(route[i]);}};
  add(UpgradeJungle.Routes);add(Links);add(Routes);var visited=new HashSet<Vector2>();var queue=new Queue<Vector2>();queue.Enqueue(UpgradeJungle.Routes[0][0]);while(queue.Count>0){var p=queue.Dequeue();if(!visited.Add(p))continue;foreach(var next in graph[p])queue.Enqueue(next);}foreach(var route in Routes)foreach(var p in route)if(!visited.Contains(p))throw new Exception("Disconnected new trail: "+p);
  var west=GameObject.Find("Shadowfen Terrain - connected western extension").GetComponent<Terrain>();var east=GameObject.Find("Jungle Terrain - winding trail and river banks").GetComponent<Terrain>();float seam=0;for(int i=0;i<=256;i++)seam=Mathf.Max(seam,Mathf.Abs(west.terrainData.GetInterpolatedHeight(1,i/256f)-east.terrainData.GetInterpolatedHeight(0,i/256f)));if(seam>.002f)throw new Exception("Terrain seam exceeds tolerance: "+seam);
  foreach(var terrain in new[]{west,east})if(terrain.GetComponent<TerrainCollider>().terrainData!=terrain.terrainData)throw new Exception("Terrain collision data mismatch");
  Physics.SyncTransforms();int samples=0;foreach(var route in Links)for(int i=0;i<route.Length-1;i++){int steps=Mathf.CeilToInt(Vector2.Distance(route[i],route[i+1]));for(int j=0;j<=steps;j++){var p=Vector2.Lerp(route[i],route[i+1],j/(float)steps);if(!Physics.Raycast(new Vector3(p.x,5,p.y),Vector3.down,out var hit,8,~0,QueryTriggerInteraction.Ignore)||!(hit.collider is TerrainCollider))throw new Exception("Connector obstructed or missing terrain at "+p);samples++;}}
  if(GameObject.Find("River crossing - timber footbridge").transform.childCount!=52)throw new Exception("Original bridge changed");if(Object.FindObjectsByType<JungleCrocodile>(FindObjectsSortMode.None).Length!=7)throw new Exception("Original crocodile count changed");
  return "PASS: "+visited.Count+" reachable route nodes; "+samples+" connector collision samples; seam="+seam+"m; bridge and seven crocodiles intact";
 }
}
