using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class CompactTempleJungle {
 const string Dir="Assets/Temple/CompactJungle/";
 const string Root="COMPACT TEMPLE JUNGLE • shaded perimeter and hanging vines";
 static readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
 static Transform root;
 static int trees,ferns,roots,vines;
 static List<Vector3> vineV=new List<Vector3>();static List<int> vineT=new List<int>();
 static List<Vector3> leavesV=new List<Vector3>();static List<int> leavesT=new List<int>();
 static Bounds Bounds(GameObject g){var rr=g.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 static bool Vegetation(Renderer r){return r.sharedMaterials.Any(m=>m&&AssetDatabase.GetAssetPath(m).StartsWith("Assets/FreeScans/"));}
 static Material Theme(Material source){if(materials.TryGetValue(source,out var known))return known;var m=new Material(source);m.name=source.name+" • shaded jungle";
  string n=source.name.ToLowerInvariant();bool foliage=n.Contains("leaves")||n.Contains("branches")||n.Contains("fern");
  m.SetColor("_BaseColor",foliage?new Color(.52f,.65f,.52f):n.Contains("rock")?new Color(.63f,.65f,.57f):new Color(.50f,.43f,.35f));m.SetFloat("_Smoothness",foliage?.10f:.05f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,Dir+m.name.Replace(" • ","_")+".mat");materials[source]=m;return m;}
 static GameObject Plant(GameObject source,Vector3 p,float height,string name,bool keepMaterials=false){var g=Object.Instantiate(source,root);g.name=name;var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);g.transform.RotateAround(p,Vector3.up,UnityEngine.Random.Range(0,360));if(!keepMaterials)foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>materials.ContainsValue(m)?m:Theme(m)).ToArray();return g;}
 static void MeshObject(string name,List<Vector3> v,List<int> t,Material mat){if(v.Count==0)return;var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Dir+name+".asset");var g=new GameObject(name);g.transform.SetParent(root,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;}
 static void Tube(Vector3 top,float length,float phase){int start=vineV.Count,segments=9,sides=6;for(int y=0;y<=segments;y++){float f=y/(float)segments;var c=top+new Vector3(Mathf.Sin(f*4+phase)*.4f,-length*f,Mathf.Cos(f*5+phase)*.3f);float radius=Mathf.Lerp(.075f,.026f,f);for(int s=0;s<sides;s++){float a=s*Mathf.PI*2/sides;vineV.Add(c+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));if(y<segments){int i=start+y*sides+s,j=start+y*sides+(s+1)%sides;vineT.AddRange(new[]{i,j,i+sides,j,j+sides,i+sides});}}}vines++;}
 static void Leaf(Vector3 p){int k=leavesV.Count;float a=UnityEngine.Random.Range(0,Mathf.PI*2),size=UnityEngine.Random.Range(.13f,.28f);var q=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);foreach(var v in new[]{new Vector3(0,.013f,-1),new Vector3(-.4f,0,-.2f),new Vector3(-.34f,0,.5f),new Vector3(0,.018f,1),new Vector3(.34f,0,.5f),new Vector3(.4f,0,-.2f),new Vector3(0,.03f,0)})leavesV.Add(p+q*v*size);for(int i=0;i<6;i++)leavesT.AddRange(new[]{k+6,k+i,k+(i+1)%6});}
 public static string BlendGroundAndUnderstory(){
  if(Application.isPlaying)throw new Exception("Stop Play first");root=GameObject.Find(Root).transform;if(root.Find("Layered compact understory"))return "Already blended";
  var groundNames=new[]{"Jungle earth with terrain collision","Additional jungle ground patch","Connecting jungle ground strip"};
  var all=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();var protectedItems=all.Where(c=>!c.transform.IsChildOf(root)&&!(c is Renderer&&groundNames.Contains(c.name))).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var ground=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Forest leaf litter.mat");int groundCount=0;foreach(var r in Object.FindObjectsByType<Renderer>().Where(r=>groundNames.Contains(r.name))){r.sharedMaterial=ground;groundCount++;}
  var treesSource=root.Cast<Transform>().Where(t=>t.name=="Perimeter canopy • compact jungle").ToArray();var group=new GameObject("Layered compact understory").transform;group.SetParent(root,false);UnityEngine.Random.InitState(8126);int count=0;
  Vector3[] outline={new Vector3(-710,0,-170),new Vector3(-450,0,-170),new Vector3(-450,0,-310),new Vector3(450,0,-310),new Vector3(450,0,-170),new Vector3(710,0,-170),new Vector3(710,0,710),new Vector3(210,0,710),new Vector3(210,0,1030),new Vector3(-210,0,1030),new Vector3(-210,0,710),new Vector3(-710,0,710)};
  for(int i=0;i<treesSource.Length;i+=2){var b=Bounds(treesSource[i].gameObject);var p=new Vector3(b.center.x,-.22f,b.center.z);float best=float.MaxValue;Vector3 outward=Vector3.zero,direction=Vector3.zero;
   for(int e=0;e<outline.Length;e++){var a=outline[e];var d=outline[(e+1)%outline.Length]-a;var closest=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);float distance=(p-closest).sqrMagnitude;if(distance<best){best=distance;direction=d.normalized;outward=Vector3.Cross(Vector3.up,direction);}}
   var at=p+outward*8+direction*UnityEngine.Random.Range(9,15);if(at.z<-300&&Mathf.Abs(at.x)<40)continue;
   var g=Plant(treesSource[i].gameObject,at,UnityEngine.Random.Range(21,29),"Compact lower-canopy tree",true);g.transform.SetParent(group,true);count++;
  }
  leavesV.Clear();leavesT.Clear();var scans=GameObject.Find("FREE CC0 • scanned jungle").transform;foreach(var t in scans.Cast<Transform>().Where(t=>t.name=="Scanned tropical canopy tree").Take(28)){var b=Bounds(t.gameObject);for(int i=0;i<90;i++)Leaf(new Vector3(b.center.x+UnityEngine.Random.Range(-11,11),-.17f,b.center.z+UnityEngine.Random.Range(-11,11)));}
  MeshObject("Entrance scattered dry leaves",leavesV,leavesT,AssetDatabase.LoadAssetAtPath<Material>(Dir+"Fallen brown leaves.mat"));
  var changes=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected components changed: "+string.Join(",",changes.Select(c=>c.Key.name)));
  PrefabUtility.SaveAsPrefabAsset(root.gameObject,Dir+"CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());string report="Added "+count+" lower-canopy trees within existing forest belt; brown leaf-litter material assigned only to "+groundCount+" ground renderers; 2520 scattered entrance leaves. Protected components="+protectedItems.Count+"; changes=0.";File.WriteAllText("../TempleStoneEvidence/CompactJungleBlendAudit.txt",report);return report;
 }
 public static string Build(){
  if(Application.isPlaying)throw new Exception("Stop Play mode first");if(GameObject.Find(Root))throw new Exception("Compact jungle already exists");Directory.CreateDirectory(Dir);materials.Clear();trees=ferns=roots=vines=0;vineV.Clear();vineT.Clear();leavesV.Clear();leavesT.Clear();
  var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();
  var protectedItems=original.Where(c=>!(c is Renderer r&&Vegetation(r))).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var existing=Object.FindObjectsByType<Renderer>().Where(Vegetation).ToArray();var scans=GameObject.Find("FREE CC0 • scanned jungle").transform;
  var canopy=scans.Cast<Transform>().Where(t=>t.name=="Scanned tropical canopy tree").Take(2).Select(t=>t.gameObject).ToArray();var fern=scans.Cast<Transform>().First(t=>t.name.StartsWith("fern_02")).gameObject;var rootModel=scans.Cast<Transform>().First(t=>t.name.StartsWith("root_cluster")).gameObject;var rock=scans.Cast<Transform>().First(t=>t.name.StartsWith("rock_moss")).gameObject;
  foreach(var r in existing)r.sharedMaterials=r.sharedMaterials.Select(m=>m&&AssetDatabase.GetAssetPath(m).StartsWith("Assets/FreeScans/")?Theme(m):m).ToArray();
  root=new GameObject(Root).transform;UnityEngine.Random.InitState(110226);
  var ground=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/SacredJungle/Damp jungle ground.mat")){name="Dark brown forest leaf litter"};ground.SetColor("_BaseColor",new Color(.48f,.43f,.34f));ground.SetFloat("_Scale",.32f);AssetDatabase.CreateAsset(ground,Dir+"Forest leaf litter.mat");
  var bark=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Hanging vine dark bark"};bark.SetColor("_BaseColor",new Color(.13f,.115f,.085f));bark.SetFloat("_Smoothness",.06f);AssetDatabase.CreateAsset(bark,Dir+"Hanging vine bark.mat");
  var litter=new Material(bark){name="Muted fallen brown leaves"};litter.SetColor("_BaseColor",new Color(.25f,.17f,.075f));litter.SetFloat("_Cull",0);AssetDatabase.CreateAsset(litter,Dir+"Fallen brown leaves.mat");
  // A narrow planted belt follows the existing temple precinct outline, not a separate forest map.
  Vector3[] outline={new Vector3(-710,0,-170),new Vector3(-450,0,-170),new Vector3(-450,0,-310),new Vector3(450,0,-310),new Vector3(450,0,-170),new Vector3(710,0,-170),new Vector3(710,0,710),new Vector3(210,0,710),new Vector3(210,0,1030),new Vector3(-210,0,1030),new Vector3(-210,0,710),new Vector3(-710,0,710)};
  var soilV=new List<Vector3>();var soilT=new List<int>();int index=0;
  for(int edge=0;edge<outline.Length;edge++){
   var a=outline[edge];var b=outline[(edge+1)%outline.Length];var direction=(b-a).normalized;var outward=Vector3.Cross(Vector3.up,direction);float distance=Vector3.Distance(a,b);int count=Mathf.CeilToInt(distance/32);
   for(int i=0;i<count;i++){
    var centre=Vector3.Lerp(a,b,(i+.5f)/count);bool entrance=centre.z<-300&&Mathf.Abs(centre.x)<36;
    if(entrance)continue;
    // Overlapping forest floor segments are slightly below existing paving/ground.
    int k=soilV.Count;float half=distance/count*.5f+1;
    foreach(var v in new[]{-direction*half-outward*3,direction*half-outward*3,direction*half+outward*39,-direction*half+outward*39})soilV.Add(centre+v+Vector3.down*.24f);soilT.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
    var p=centre+direction*UnityEngine.Random.Range(-5,5)+outward*UnityEngine.Random.Range(11,26);p.y=-.22f;
    float height=UnityEngine.Random.Range(31,46);var tree=Plant(canopy[index%2],p,height,"Perimeter canopy • compact jungle");trees++;
    var lod=tree.GetComponent<LODGroup>();if(lod){lod.SetLODs(new[]{new LOD(.014f,tree.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();}
    if(index%3==0){Plant(rootModel,p+outward*2, UnityEngine.Random.Range(2,4),"Exposed buttress roots");roots++;}
    if(index%5==0)Plant(rock,centre+outward*5+Vector3.down*.4f,UnityEngine.Random.Range(1.5f,3.5f),"Mossy forest edge stones");
    for(int f=0;f<4;f++){var fp=centre+direction*UnityEngine.Random.Range(-15,15)+outward*UnityEngine.Random.Range(3,32);fp.y=-.20f;Plant(fern,fp,UnityEngine.Random.Range(1.2f,2.6f),"Shaded perimeter fern");ferns++;}
    for(int j=0;j<4;j++){var top=p+new Vector3(UnityEngine.Random.Range(-7,7),height*UnityEngine.Random.Range(.35f,.62f),UnityEngine.Random.Range(-7,7));Tube(top,UnityEngine.Random.Range(5,11),index+j);}
    for(int j=0;j<18;j++){var lp=centre+direction*UnityEngine.Random.Range(-16,16)+outward*UnityEngine.Random.Range(2,36);lp.y=-.215f;Leaf(lp);}index++;
   }
  }
  // Small internal garden pockets give the same forest transition beside the central temple.
  foreach(float side in new[]{-1f,1f})for(int i=0;i<4;i++){
   var p=new Vector3(side*(340+i%2*12),-.19f,220+i*45);Plant(canopy[i%2],p,32+i%3*3,"Courtyard edge canopy");trees++;
   for(int f=0;f<7;f++){var fp=p+new Vector3(UnityEngine.Random.Range(-12,12),0,UnityEngine.Random.Range(-12,12));Plant(fern,fp,UnityEngine.Random.Range(1.2f,2.3f),"Courtyard pocket fern");ferns++;}
  }
  // Vines and epiphytic ferns around existing entrance trees; trunks and paths stay in place.
  foreach(var t in scans.Cast<Transform>().Where(t=>t.name=="Scanned tropical canopy tree").Take(28)){
   var b=Bounds(t.gameObject);var p=new Vector3(b.center.x,-.1f,b.center.z);for(int j=0;j<4;j++)Tube(p+new Vector3(UnityEngine.Random.Range(-6,6),UnityEngine.Random.Range(14,23),UnityEngine.Random.Range(-6,6)),UnityEngine.Random.Range(6,11),j+p.x);
   for(int j=0;j<3;j++){var fp=p+new Vector3(UnityEngine.Random.Range(-9,9),0,UnityEngine.Random.Range(-9,9));Plant(fern,fp,UnityEngine.Random.Range(1.5f,2.8f),"Deep green entrance understory");ferns++;}
  }
  MeshObject("Compact forest floor belt",soilV,soilT,ground);MeshObject("Hanging canopy vines",vineV,vineT,bark);MeshObject("Scattered dry leaf litter",leavesV,leavesT,litter);
  // Grounded support only under the new perimeter, so it remains compatible with future merged terrain.
  var floor=root.Find("Compact forest floor belt");floor.gameObject.AddComponent<MeshCollider>().sharedMesh=floor.GetComponent<MeshFilter>().sharedMesh;
  var changed=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key?kv.Key.name+" "+kv.Key.GetType().Name:"Missing protected component").ToArray();if(changed.Length>0)throw new Exception(string.Join("\n",changed));
  PrefabUtility.SaveAsPrefabAsset(root.gameObject,Dir+"CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  string report="Compact perimeter jungle belt: 39m maximum outward planting width; new canopy trees="+trees+"; new ferns="+ferns+"; roots="+roots+"; hanging vines="+vines+"; dry leaves="+(leavesV.Count/7)+". Retinted existing scanned vegetation renderers="+existing.Length+" using "+materials.Count+" separate material copies. Original transforms, temple architecture, six gopurams, battle remnants, quest, cameras, lighting and gameplay preserved: components checked="+protectedItems.Count+"; changes=0. Prefab saved at "+Dir+"CompactTempleJungle.prefab. Teammate scene files were not provided: visual theme matched to screenshot only; no actual teammate-scene merge performed.";
  File.WriteAllText("../TempleStoneEvidence/CompactJungleAudit.txt",report);return report;
 }
}

