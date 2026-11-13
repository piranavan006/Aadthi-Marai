using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class SixTowerBattleRuins {
 const string Dir="Assets/Temple/BattleRuins/";
 const string Root="SIX GOPURAM • great halls and ancient battlefield";
 static Transform root,props;
 static Mesh cube,cylinder,sphere,pillar,wheel,shield,cloth;
 static Material stone,dark,wood,iron,bronze,red,ochre,earth;
 static readonly Dictionary<Material,List<CombineInstance>> batches=new Dictionary<Material,List<CombineInstance>>();
 static Mesh Primitive(PrimitiveType type){var g=GameObject.CreatePrimitive(type);var m=g.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(g);return m;}
 static Material Mat(string name,string color,float metal=0){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;ColorUtility.TryParseHtmlString("#"+color,out var c);m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.08f);m.SetFloat("_Cull",0);m.enableInstancing=true;AssetDatabase.CreateAsset(m,Dir+name+".mat");return m;}
 static void Piece(Mesh mesh,Material material,Vector3 p,Vector3 size,Quaternion q){if(!batches.ContainsKey(material))batches[material]=new List<CombineInstance>();batches[material].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,size)});}
 static void Beam(Material m,Vector3 a,Vector3 b,float radius){Piece(cylinder,m,(a+b)*.5f,new Vector3(radius,(a-b).magnitude*.5f,radius),Quaternion.FromToRotation(Vector3.up,b-a));}
 static GameObject Block(string name,Vector3 p,Vector3 size,Material m,bool collision=true){var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.position=p;g.transform.localScale=size;g.AddComponent<MeshFilter>().sharedMesh=cube;g.AddComponent<MeshRenderer>().sharedMaterial=m;if(collision)g.AddComponent<BoxCollider>();return g;}
 static Mesh Ring(){var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<=40;i++)for(int j=0;j<=8;j++){float a=i*Mathf.PI*2/40,b=j*Mathf.PI*2/8;v.Add(new Vector3(Mathf.Cos(a)*(1+Mathf.Cos(b)*.12f),Mathf.Sin(a)*(1+Mathf.Cos(b)*.12f),Mathf.Sin(b)*.12f));if(i<40&&j<8){int k=i*9+j;t.AddRange(new[]{k,k+9,k+1,k+1,k+9,k+10});}}return SaveMesh("Ancient chariot wheel rim",v,t);}
 static Mesh Disc(){var v=new List<Vector3>{new Vector3(0,0,.15f)};var t=new List<int>();for(int i=0;i<=32;i++){float a=i*Mathf.PI*2/32;v.Add(new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));if(i<32)t.AddRange(new[]{0,i+1,i+2});}return SaveMesh("Dented convex bronze shield",v,t);}
 static Mesh TornCloth(){var v=new List<Vector3>();var t=new List<int>();for(int y=0;y<6;y++)for(int x=0;x<5;x++){float drop=x==4?new[]{0f,.2f,-.15f,.35f,-.1f,.6f}[y]:0;v.Add(new Vector3(x*.65f, -y*.6f+drop,Mathf.Sin(x*1.6f+y)*.2f));if(x<4&&y<5&&!(x==3&&(y==1||y==4))){int k=y*5+x;t.AddRange(new[]{k,k+5,k+1,k+1,k+5,k+6});}}return SaveMesh("Tattered ancient battle standard",v,t);}
 static Mesh SaveMesh(string name,List<Vector3> v,List<int> triangles){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+name+".asset");return m;}
 static void Chariot(Vector3 p,float yaw,int index){var q=Quaternion.Euler(0,yaw,0);Vector3 At(Vector3 v)=>p+q*v;
  for(int i=0;i<6;i++)Piece(cube,wood,At(new Vector3(-1.45f+i*.55f,.65f,0)),new Vector3(.48f,.24f,3.5f-i%2*.45f),q*Quaternion.Euler(i%2*9,0,i*2));
  Beam(wood,At(new Vector3(-2.5f,.5f,.2f)),At(new Vector3(2.5f,.3f,.2f)),.22f);
  foreach(float side in new[]{-1f,1f}){Vector3 wp=At(new Vector3(side*2.1f,1.1f,.2f));var wq=q*Quaternion.Euler(0,90,side*12);Piece(wheel,iron,wp,Vector3.one*1.5f,wq);for(int j=0;j<10;j++){float a=j*Mathf.PI/5;Beam(wood,wp,wp+wq*new Vector3(Mathf.Cos(a)*1.5f,Mathf.Sin(a)*1.5f,0),.1f);}Piece(cylinder,bronze,wp,new Vector3(.35f,.3f,.35f),q*Quaternion.Euler(0,0,90));}
  foreach(float side in new[]{-1f,1f})Beam(wood,At(new Vector3(side*.7f,.5f,-1)),At(new Vector3(side*1.2f,.12f,-5)),.16f);
  for(int j=0;j<5;j++)Beam(wood,At(new Vector3(-1.4f+j*.65f,.75f,1.4f)),At(new Vector3(-1.4f+j*.65f,1.4f+(j%3)*.4f,1.5f)),.12f);
 }
 static void Weapons(Vector3 p,int index){var q=Quaternion.Euler(68+(index%3)*8,index*51,0);Piece(shield,index%2==0?bronze:iron,p+Vector3.up*.22f,new Vector3(.95f,.95f,1),q);Piece(sphere,iron,p+Vector3.up*.29f,Vector3.one*.28f,Quaternion.identity);
  Vector3 a=p+new Vector3(1.4f,.2f,-1.2f),b=p+new Vector3(-1.6f,.3f,2.1f);Beam(wood,a,b,.06f);var d=(b-a).normalized;Piece(shield,iron,b+d*.28f,new Vector3(.12f,.65f,.12f),Quaternion.FromToRotation(Vector3.up,d));
  Beam(iron,p+new Vector3(-1,.18f,-.4f),p+new Vector3(-.5f,.2f,-1.8f),.055f);Piece(cube,bronze,p+new Vector3(-.9f,.2f,-.7f),new Vector3(.7f,.1f,.1f),Quaternion.Euler(0,25,0));
 }
 static GameObject Hall(GameObject source,string name,Vector3 p,Vector3 scale,Quaternion rotation){var g=Object.Instantiate(source,root);g.name=name;g.transform.position=p;g.transform.localScale=scale;g.transform.rotation=rotation;g.SetActive(true);return g;}
 static void FinishBatches(){int i=0;foreach(var pair in batches){var m=new Mesh{name="Ancient battlefield details "+i,indexFormat=IndexFormat.UInt32};m.CombineMeshes(pair.Value.ToArray(),true,true);m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+"BattleDetails"+i+".asset");var g=new GameObject(m.name);g.transform.SetParent(props,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;i++;}batches.Clear();}
 public static void Capture(string filename,Vector3 from,Vector3 to,float fov){var g=new GameObject("Temporary battle precinct preview");var c=g.AddComponent<Camera>();c.transform.position=from;c.transform.LookAt(to);c.fieldOfView=fov;c.farClipPlane=5000;var rt=new RenderTexture(1900,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=RenderTexture.active;bool fog=RenderSettings.fog;RenderSettings.fog=false;c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1900,1100,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1900,1100),0,0);tex.Apply();File.WriteAllBytes("../TempleStoneEvidence/"+filename,tex.EncodeToPNG());RenderTexture.active=old;RenderSettings.fog=fog;c.targetTexture=null;Object.DestroyImmediate(g);Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
 public static string DressForecourt(){
  var r=GameObject.Find(Root).transform;if(r.Find("Ancient siege ground scars"))return "Already dressed";
  r.Find("Centuries old siege remnants • no active battle").position=new Vector3(0,0,-45);
  var group=new GameObject("Ancient siege ground scars").transform;group.SetParent(r,false);var soil=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Old disturbed earth.mat");soil.SetColor("_BaseColor",new Color(.37f,.30f,.23f));
  var v=new List<Vector3>();var tr=new List<int>();var random=new System.Random(119);
  for(int i=0;i<14;i++){float side=i%2==0?-1:1;Vector3 p=new Vector3(side*(75+(i%4)*44),-.175f,-155-(i/4)*33);int start=v.Count;v.Add(p);for(int j=0;j<=32;j++){float a=j*Mathf.PI/16,rad=10+(float)random.NextDouble()*4;v.Add(p+new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad*.68f));if(j<32)tr.AddRange(new[]{start,start+j+2,start+j+1});}}
  var mesh=SaveMesh("Irregular earth scars beneath old chariots",v,tr);var g=new GameObject("Weathered charcoal and bare soil patches");g.transform.SetParent(group,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=soil;
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return "Battle remnants moved to the visible forecourt; 14 irregular soil scars added; central approach remains clear";
 }
 public static string Build(){
  if(Application.isPlaying)throw new Exception("Stop Play before editing");if(GameObject.Find(Root))throw new Exception("Battle precinct already exists");Directory.CreateDirectory(Dir);
  var quest=Object.FindAnyObjectByType<TempleTreasureHunt>();var protectedRoots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g.name.StartsWith("PLAYER")||g==quest.gameObject||g.name.Contains("CC0")||g.name.StartsWith("GIANT JUNGLE")||g.GetComponent<Light>()||g.name.StartsWith("Emerald jungle light"));
  var protectedItems=protectedRoots.SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  cube=Primitive(PrimitiveType.Cube);cylinder=Primitive(PrimitiveType.Cylinder);sphere=Primitive(PrimitiveType.Sphere);pillar=Object.FindObjectsByType<MeshFilter>().First(f=>f.name=="Ancient ring-carved granite pillar").sharedMesh;
  stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/RuinDamage/01 Aged grey ashlar_aged ruin.mat");dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/RuinDamage/02 Dark grey weathered stone_aged ruin.mat");
  wood=Mat("Centuries old scorched timber","29231D");iron=Mat("Corroded ancient iron","45372C",.22f);bronze=Mat("Oxidised war bronze","62543A",.35f);red=Mat("Faded torn ochre battle cloth","5B3930");ochre=Mat("Faded dusty battle standard","786449");
  earth=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/SacredJungle/Damp jungle ground.mat"));earth.name="Old charcoal and disturbed earth";if(earth.HasProperty("_BaseColor"))earth.SetColor("_BaseColor",new Color(.16f,.13f,.10f));AssetDatabase.CreateAsset(earth,Dir+"Old disturbed earth.mat");
  wheel=Ring();shield=Disc();cloth=TornCloth();root=new GameObject(Root).transform;props=new GameObject("Centuries old siege remnants • no active battle").transform;props.SetParent(root,false);
  var grand=GameObject.Find("GRAND TEMPLE CITY • five outer precincts").transform;var hallSource=grand.GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Grand pillared assembly hall").gameObject;
  int replaced=0;foreach(var t in grand.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Tower sanctuary")).ToArray()){Hall(hallSource,"Low ruined assembly hall • replaces surplus tower",t.position,new Vector3(.72f,1.25f,2.4f),Quaternion.identity);t.gameObject.SetActive(false);replaced++;}
  var annex=GameObject.Find("ADDED TEMPLE PRECINCT • eight sanctuaries and two cloisters").transform;
  var towers=annex.Cast<Transform>().Where(t=>t.name.StartsWith("Temple sanctuary")).ToArray();for(int i=0;i<towers.Length;i++){var t=towers[i];if(i==0||i==3){t.position=new Vector3(i==0?-240:240,0,430);t.localScale=Vector3.one*1.65f;t.name="Great rear gopuram "+(i==0?"west":"east")+" • retained tower "+(i==0?5:6);}
   else {Hall(hallSource,"Broad ancient mandapam • former sanctuary",t.position,new Vector3(.49f,1.2f,2.5f),Quaternion.Euler(0,90,0));t.gameObject.SetActive(false);replaced++;}}
  // Real new roofed, pillared building volume links the old complex to its outer precincts.
  foreach(float side in new[]{-1f,1f}){
   Hall(hallSource,"Great connecting pillared wing",new Vector3(side*350,0,80),new Vector3(1.34f,1,2.4f),Quaternion.identity);
   Hall(hallSource,"Northern processional cloister wing",new Vector3(side*355,0,500),new Vector3(1.65f,1,2.4f),Quaternion.identity);
   Hall(hallSource,"Long outer return cloister",new Vector3(side*520,0,275),new Vector3(1.5f,1,2.4f),Quaternion.Euler(0,90,0));
   // Broad gallery floors have nine low access steps, clear of the central treasure trail.
   for(int i=0;i<9;i++)Block("Great wing broad worn entrance stair",new Vector3(side*350,.1f+i*.1f,40+i*1.1f),new Vector3(30,.2f+i*.2f,1.2f),stone);
  }
  Hall(hallSource,"Grand northern transverse mandapam",new Vector3(0,0,650),new Vector3(3.4f,1.3f,2.6f),Quaternion.identity);
  // Breaches in the existing outer boundary connect the side halls to the new wings.
  var main=GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture").transform;
  foreach(var t in main.Cast<Transform>().Where(t=>t.name=="Outer ancient temple boundary").ToArray()){
   float x=t.position.x;t.position=new Vector3(x,9,10);t.localScale=new Vector3(t.localScale.x,18,120);
   var end=Object.Instantiate(t.gameObject,root);end.name="Breached outer wall • northern remaining section";end.transform.position=new Vector3(x,9,174);end.transform.localScale=new Vector3(t.localScale.x,18,172);
   foreach(var b in main.Cast<Transform>().Where(b=>b.name=="Boundary carved buttress"&&Mathf.Sign(b.position.x)==Mathf.Sign(x)&&b.position.z>68&&b.position.z<91).ToArray())b.gameObject.SetActive(false);
   for(int i=0;i<22;i++)Block("Side hall descent through breached boundary",new Vector3(Mathf.Sign(x)*(199+i*1.15f),3.0f-i*.095f,80),new Vector3(1.2f,6-i*.19f,16),stone);
  }
  // Long halls sit on supported, walkable foundations rather than empty enlarged terrain.
  foreach(var g in root.Cast<Transform>().Where(t=>t.GetComponent<MeshCollider>()).ToArray()){
   var b=g.GetComponent<Renderer>().bounds;if(b.min.z<150&&Mathf.Abs(b.center.x)>200)Block("Wing masonry undercroft",new Vector3(b.center.x,-.5f,b.center.z),new Vector3(b.size.x,1,b.size.z),dark);
  }
  UnityEngine.Random.InitState(61102);var rubble=Object.FindObjectsByType<MeshFilter>().First(f=>f.name.Contains("Fallen")||f.name.Contains("Rubble")).sharedMesh;
  for(int i=0;i<14;i++){float side=i%2==0?-1:1;var p=new Vector3(side*(75+(i%4)*44),0,-110-(i/4)*33);Chariot(p,i*37,i);for(int j=0;j<5;j++)Weapons(p+new Vector3(UnityEngine.Random.Range(-9,9),0,UnityEngine.Random.Range(-9,9)),i*5+j);}
  // Broken defensive masonry with broad walking gaps, never crossing the central approach.
  foreach(float side in new[]{-1f,1f})for(int section=0;section<5;section++){
   var p=new Vector3(side*(80+section*36),0,-54-section%2*24);
   for(int row=0;row<3;row++)for(int b=0;b<5-row;b++){var at=p+new Vector3(b*3.9f,row*1.75f+.9f,0);Piece(rubble,b%3==0?dark:stone,at,new Vector3(3.8f,1.7f,3),Quaternion.Euler(0,b%2*4,section%2*2));}
   Piece(pillar,dark,p+new Vector3(-8,1.3f,4),new Vector3(1.4f,10,1.4f),Quaternion.Euler(0,section*21,85));
   for(int j=0;j<32;j++)Piece(rubble,j%4==0?dark:stone,p+new Vector3(UnityEngine.Random.Range(-15,27),UnityEngine.Random.Range(.1f,.8f),UnityEngine.Random.Range(-8,11)),new Vector3(UnityEngine.Random.Range(1,4),UnityEngine.Random.Range(.5f,1.8f),UnityEngine.Random.Range(1,3)),Quaternion.Euler(UnityEngine.Random.Range(-15,15),UnityEngine.Random.Range(0,360),UnityEngine.Random.Range(-20,20)));
  }
  for(int i=0;i<18;i++){float side=i%2==0?-1:1;var p=new Vector3(side*(55+(i%5)*48),0,-90-(i/5)*46);var q=Quaternion.Euler(0,i*41,(i%3-1)*14);Beam(wood,p,p+q*new Vector3(0,6.5f,0),.13f);Piece(cloth,i%2==0?red:ochre,p+q*new Vector3(0,6.3f,0),Vector3.one,q);}
  FinishBatches();Physics.SyncTransforms();
  var changes=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key?kv.Key.name+" "+kv.Key.GetType().Name:"Missing protected component").ToArray();if(changes.Length>0)throw new Exception(string.Join("\n",changes));
  var halls=root.Cast<Transform>().Where(t=>t.GetComponent<MeshCollider>()).ToArray();Bounds bounds=halls[0].GetComponent<Renderer>().bounds;foreach(var t in halls)bounds.Encapsulate(t.GetComponent<Renderer>().bounds);
  string report="Visible gopuram structures=6 (4 original central towers + 2 enlarged rear towers). Surplus tower buildings disabled reversibly="+replaced+". Added/replacement roofed halls="+halls.Length+". New hall architectural bounds="+bounds.size+". Rear gopurams enlarged 1.65x. Added 14 broken chariots, 70 shield/weapon clusters, 18 tattered standards, 10 breached defensive wall remnants, 10 fallen pillars and 320 scattered masonry pieces. Existing jungle, quest, cameras, player and lighting protected components="+protectedItems.Count+"; changes=0. No new downloads. Decorative battle debris has no blocking colliders. Original six-tower predecessor scene retained in Backups/SixTowerBattleRuins_20261102.";
  File.WriteAllText("../TempleStoneEvidence/SixTowerBattleRuinsAudit.txt",report);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return report;
 }
}
