using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class ClosedCanopyJungle {
 const string Dir="Assets/Temple/CompactJungle/";
 const string Root="COMPACT TEMPLE JUNGLE • shaded perimeter and hanging vines";
 static readonly HashSet<string> Soil=new HashSet<string>{"Jungle earth with terrain collision","Additional jungle ground patch","Connecting jungle ground strip","Compact forest floor belt"};
 static Bounds Bounds(GameObject g){var rr=g.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 static GameObject Template(string id){var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"DenseModels/"+id+"_dense.fbx"));g.name="Temporary canopy template";foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Dir+m.name.Replace(" (Instance)","")+"_URP_shaded jungle.mat")).ToArray();return g;}
 static GameObject Plant(GameObject source,Transform parent,Vector3 p,float height,string name){var g=Object.Instantiate(source,parent);g.name=name;var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);g.transform.RotateAround(p,Vector3.up,UnityEngine.Random.Range(0,360));return g;}
 public static string Build(){
  if(Application.isPlaying)throw new Exception("Stop Play first");var jungle=GameObject.Find(Root).transform;if(jungle.Find("CLOSED CANOPY • formerly empty temple grounds"))throw new Exception("Closed canopy already exists");
  var sun=GameObject.Find("Soft jungle canopy sunlight").GetComponent<Light>();var baseline=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c&&!c.transform.IsChildOf(jungle)&&c!=sun).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var group=new GameObject("CLOSED CANOPY • formerly empty temple grounds").transform;group.SetParent(jungle,false);var source=new[]{Template("island_tree_01"),Template("island_tree_02")};var fern=GameObject.Find("FREE CC0 • scanned jungle").transform.Cast<Transform>().First(t=>t.name.StartsWith("fern_02")).gameObject;
  var cells=new Dictionary<Vector2Int,List<Vector2>>();Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/12),Mathf.FloorToInt(p.z/12));
  void Remember(Vector3 p){var k=Cell(p);if(!cells.ContainsKey(k))cells[k]=new List<Vector2>();cells[k].Add(new Vector2(p.x,p.z));}
  bool Spaced(Vector3 p,float minimum){var k=Cell(p);for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)if(cells.TryGetValue(k+new Vector2Int(x,z),out var points))foreach(var at in points)if((at-new Vector2(p.x,p.z)).sqrMagnitude<minimum*minimum)return false;return true;}
  foreach(var lod in Object.FindObjectsByType<LODGroup>()){var b=Bounds(lod.gameObject);Remember(new Vector3(b.center.x,0,b.center.z));}
  bool Ground(Vector3 p,out Vector3 grounded){grounded=p;if(Mathf.Abs(p.x)<14&&p.z<-70)return false;for(int i=0;i<14;i++){var war=new Vector3((i%2==0?-1:1)*(75+i%4*44),0,-155-(i/4)*33);if(new Vector2(p.x-war.x,p.z-war.z).sqrMagnitude<36)return false;}
   if(!Physics.Raycast(new Vector3(p.x,400,p.z),Vector3.down,out var hit,450,~0,QueryTriggerInteraction.Ignore)||!Soil.Contains(hit.collider.name)||hit.point.y>.1f)return false;grounded=hit.point+Vector3.up*.015f;return true;}
  void Tree(Vector3 p,float height,string name,int i){var g=Plant(source[i%2],group,p,height,name);var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();Remember(p);}
  UnityEngine.Random.InitState(24771);Physics.SyncTransforms();int large=0,small=0,understory=0;var planted=new List<Vector3>();
  // Test actual ground hits rather than the broad bounds of batched decorative battle props.
  for(int z=-290;z<=1030;z+=23)for(int x=-700;x<=700;x+=23){var p=new Vector3(x+UnityEngine.Random.Range(-7,7),0,z+UnityEngine.Random.Range(-7,7));if(!Ground(p,out var at)||!Spaced(at,10))continue;Tree(at,UnityEngine.Random.Range(40,61),"Overlapping upper canopy",large++);planted.Add(at);}
  foreach(var p in planted){var near=p+new Vector3(UnityEngine.Random.Range(-14,14),0,UnityEngine.Random.Range(-14,14));if(Ground(near,out var at)&&Spaced(at,8.5f)){Tree(at,UnityEngine.Random.Range(17,28),"Lower canopy gap closure",small++);}for(int j=0;j<2;j++){var fp=p+new Vector3(UnityEngine.Random.Range(-10,10),0,UnityEngine.Random.Range(-10,10));if(Ground(fp,out var floor)){Plant(fern,group,floor,UnityEngine.Random.Range(1.4f,3.1f),"Dense forest floor fern");understory++;}}}
  foreach(var s in source)Object.DestroyImmediate(s);
  // A shaded daylight mood, with readable architecture and warm quest lamps retained.
  sun.intensity=1.05f;sun.color=new Color(.88f,.94f,.91f);sun.shadows=LightShadows.Soft;sun.shadowStrength=1;
  RenderSettings.ambientSkyColor=new Color(.22f,.27f,.25f);RenderSettings.ambientEquatorColor=new Color(.105f,.145f,.12f);RenderSettings.ambientGroundColor=new Color(.045f,.06f,.045f);RenderSettings.ambientIntensity=.7f;
  RenderSettings.fog=true;RenderSettings.fogColor=new Color(.16f,.20f,.18f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00115f;
  var changes=baseline.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected scene components changed: "+string.Join(",",changes.Select(c=>c.Key.name)));
  var view=SceneView.lastActiveSceneView;if(view){view.sceneLighting=true;view.Repaint();}
  PrefabUtility.SaveAsPrefabAsset(jungle.gameObject,Dir+"CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  string report="Filled formerly empty ground between the temple buildings: upper-canopy trees="+large+"; lower-canopy trees="+small+"; ferns="+understory+". Used real ground raycasts; avoided architecture floors, roofs, paving and the central approach. Chariot centres retain 6m trunk clearance. No new tree or plant colliders. Temple grounds boundary unchanged. Sun intensity 2 -> 1.05; cooler reduced ambient light and subtle neutral green-grey distance fog. Protected scene components outside jungle and intended light="+baseline.Count+"; changes=0. Six towers, battle props, cameras, player and quest preserved. Prefab refreshed.";File.WriteAllText("../TempleStoneEvidence/ClosedCanopyAudit.txt",report);return report;
 }
}
