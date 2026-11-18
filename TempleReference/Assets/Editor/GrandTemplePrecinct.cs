using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;
public static class GrandTemplePrecinct {
 const string RootName="GRAND TEMPLE CITY • five outer precincts";
 const string Dir="Assets/Temple/GrandPrecinct/";
 class Module {public Mesh mesh,collision;public Material[] mats;}
 static Transform parent;
 static Mesh unit;
 static Material ground,stone,edge;
 static List<GameObject> buildings;
 static Component[] Components(){return UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();}
 static Mesh Combine(IEnumerable<CombineInstance> source,string name){var m=new Mesh(){name=name,indexFormat=IndexFormat.UInt32};m.CombineMeshes(source.ToArray(),true,true);m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+name+".asset");return m;}
 static Module Prepare(Transform source,int index){
  var filters=source.GetComponentsInChildren<MeshFilter>();
  var groups=new Dictionary<Material,List<CombineInstance>>();var collision=new List<CombineInstance>();
  foreach(var f in filters){var r=f.GetComponent<Renderer>();if(!r||!r.enabled||!f.sharedMesh)continue;var matrix=source.worldToLocalMatrix*f.transform.localToWorldMatrix;
   for(int s=0;s<f.sharedMesh.subMeshCount;s++){var material=r.sharedMaterials[Math.Min(s,r.sharedMaterials.Length-1)];if(!groups.ContainsKey(material))groups[material]=new List<CombineInstance>();groups[material].Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=matrix});}
   if(f.GetComponent<Collider>()&&source.InverseTransformPoint(r.bounds.center).y<30)collision.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=0,transform=matrix});
  }
  var pieces=groups.Select((g,i)=>new CombineInstance{mesh=Combine(g.Value,"Module"+index+"_Material"+i),transform=Matrix4x4.identity}).ToArray();
  var mesh=new Mesh(){name="Module"+index+"_Batched",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces,false,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Dir+mesh.name+".asset");
  return new Module{mesh=mesh,collision=Combine(collision,"Module"+index+"_WalkableCollision"),mats=groups.Keys.ToArray()};
 }
 static GameObject Box(string name,Vector3 at,Vector3 size,Material mat,bool collision=true){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localScale=size;g.AddComponent<MeshFilter>().sharedMesh=unit;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collision)g.AddComponent<BoxCollider>();return g;}
 static GameObject Building(Module module,string name,Vector3 at,float scale=1){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localScale=Vector3.one*scale;g.AddComponent<MeshFilter>().sharedMesh=module.mesh;g.AddComponent<MeshRenderer>().sharedMaterials=module.mats;g.AddComponent<MeshCollider>().sharedMesh=module.collision;buildings.Add(g);return g;}
 static void Stairs(Vector3 p,bool reverse=false){for(int i=0;i<9;i++)Box("New hall entrance step",p+new Vector3(0,.1f+i*.1f,(reverse?-1:1)*i*1.1f),new Vector3(16,.2f+i*.2f,1.2f),stone);}
 static void District(int n,Vector3 at,Module[] shrines,Module hall,GameObject[] trees){
  var outer=parent;var g=new GameObject(new[]{"Southwest","Southeast","Northwest","Northeast","Northern"}[n]+" temple precinct");g.transform.SetParent(parent,false);g.transform.localPosition=at;parent=g.transform;
  Box("Additional jungle ground patch",new Vector3(0,-1.05f,0),new Vector3(380,1.6f,420),ground);
  for(int z=-1;z<=1;z+=2)Box("Outer temple stone courtyard",new Vector3(0,.04f,z*55),new Vector3(240,.3f,48),stone);
  for(int row=0;row<2;row++)for(int col=0;col<2;col++){
   int style=(n+row*2+col)%shrines.Length;float scale=1+(n%3)*.045f;
   Building(shrines[style],"Tower sanctuary "+(row*2+col+1)+" • open porch and interior",new Vector3(col==0?-80:80,0,row==0?-80:80),scale);
  }
  Building(hall,"Grand pillared assembly hall",Vector3.zero,1.1f);
  Building(hall,"Outer gateway mandapam",new Vector3(0,0,-150));
  Stairs(new Vector3(0,0,-173));Stairs(new Vector3(0,0,-127),true);
  Stairs(new Vector3(0,0,-25));Stairs(new Vector3(0,0,25),true);
  for(int i=0;i<50;i++)Box("Precinct processional paving",new Vector3(0,.06f,-195+i*8),new Vector3(20,.32f,7.9f),stone);
  for(int i=0;i<8;i++){
   var tree=Object.Instantiate(trees[(n*8+i)%trees.Length],parent);tree.name="Additional scanned perimeter tree";
   float x=(i%2==0?-1:1)*168,z=-175+(i/2)*116;
   tree.transform.localPosition=new Vector3(x,-.2f,z);tree.transform.localRotation=Quaternion.AngleAxis((i*47+n*31)%360,Vector3.up)*trees[(n*8+i)%trees.Length].transform.rotation;
   var rr=tree.GetComponentsInChildren<Renderer>();var bounds=rr[0].bounds;foreach(var r in rr)bounds.Encapsulate(r.bounds);var target=parent.TransformPoint(new Vector3(x,-.2f,z));tree.transform.position+=target-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
  }
  parent=outer;
 }
 static void Road(Vector3 a,Vector3 b){
  var d=b-a;float length=d.magnitude;var centre=(a+b)*.5f;var soil=Box("Connecting jungle ground strip",centre+new Vector3(0,-1.05f,0),new Vector3(42,1.6f,length+6),ground);soil.transform.rotation=Quaternion.LookRotation(d);
  int count=Mathf.CeilToInt(length/8);for(int i=0;i<=count;i++){var p=Vector3.Lerp(a,b,i/(float)count);var g=Box("Connecting stone processional causeway",p+Vector3.up*.06f,new Vector3(20,.32f,8.1f),stone);g.transform.rotation=Quaternion.LookRotation(d);}
 }
 public static string Build(){
  if(GameObject.Find(RootName))throw new Exception("Grand precinct already exists. Refusing to duplicate.");
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
  var previous=Components().ToDictionary(c=>c,EditorJsonUtility.ToJson);
  unit=Object.FindObjectsByType<MeshFilter>().First(f=>f.sharedMesh&&f.sharedMesh.name.StartsWith("Beveled_")).sharedMesh;
  ground=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/SacredJungle/Damp jungle ground.mat");stone=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"01 Aged grey ashlar.mat");edge=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"06 Eroded stone mouldings.mat");
  var annex=GameObject.Find("ADDED TEMPLE PRECINCT • eight sanctuaries and two cloisters").transform;
  var sources=annex.Cast<Transform>().Where(t=>t.name.StartsWith("Temple sanctuary")).ToArray();
  var modules=new[]{Prepare(sources[0],0),Prepare(sources[1],1),Prepare(sources[4],2),Prepare(sources[7],3)};
  var hall=Prepare(annex.Find("West pillared stone cloister"),4);
  var trees=GameObject.Find("FREE CC0 • scanned jungle").transform.Cast<Transform>().Where(t=>t.name.Contains("canopy tree")).Select(t=>t.gameObject).ToArray();
  parent=new GameObject(RootName).transform;buildings=new List<GameObject>();
  var positions=new[]{new Vector3(-520,0,40),new Vector3(520,0,40),new Vector3(-520,0,500),new Vector3(520,0,500),new Vector3(0,0,820)};
  for(int i=0;i<positions.Length;i++)District(i,positions[i],modules,hall,trees);
  Road(new Vector3(-130,0,-110),new Vector3(-520,0,-110));Road(new Vector3(130,0,-110),new Vector3(520,0,-110));
  Road(new Vector3(-520,0,210),new Vector3(-520,0,350));Road(new Vector3(520,0,210),new Vector3(520,0,350));
  Road(new Vector3(-520,0,650),new Vector3(520,0,650));Road(new Vector3(0,0,475),new Vector3(0,0,1015));
  var changes=previous.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key?kv.Key.name+" "+kv.Key.GetType().Name:"Missing object").ToArray();
  var bounds=new Bounds(buildings[0].GetComponent<Renderer>().bounds.center,Vector3.zero);foreach(var b in buildings)bounds.Encapsulate(b.GetComponent<Renderer>().bounds);
  string report="Added 5 outer precincts; 20 tower sanctuaries; 10 pillared halls; 40 scanned perimeter trees.\nNew architectural bounds: "+bounds.size+"; centre "+bounds.center+".\nOriginal components audited: "+previous.Count+".\nOriginal component changes: "+changes.Length+"\n"+string.Join("\n",changes)+"\nAll new temple modules use shared batched meshes, with intact open doorways and separate walkable collision meshes. Existing scene objects, materials, lighting, cameras and gameplay scripts were not modified.";
  Directory.CreateDirectory(TempleStoneRefresh.Evidence);File.WriteAllText(TempleStoneRefresh.Evidence+"GrandPrecinctAudit.txt",report);
  if(changes.Length>0)throw new Exception(report);
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return report;
 }
}

