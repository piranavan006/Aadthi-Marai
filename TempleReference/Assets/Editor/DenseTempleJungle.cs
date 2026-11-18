using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class DenseTempleJungle {
 const string Dir="Assets/Temple/CompactJungle/";
 const string Root="COMPACT TEMPLE JUNGLE • shaded perimeter and hanging vines";
 static Bounds Bounds(GameObject g){var rr=g.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 static GameObject Place(GameObject source,Transform parent,Vector3 p,float height,string name){var g=Object.Instantiate(source,parent);g.name=name;var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);g.transform.RotateAround(p,Vector3.up,UnityEngine.Random.Range(0,360));return g;}
 static bool Architecture(Transform t){var n=t.root.name;return n.StartsWith("NEW SACRED")||n.StartsWith("ENTERABLE")||n.StartsWith("ADDED TEMPLE")||n.StartsWith("GRAND TEMPLE")||n.StartsWith("SIX GOPURAM");}
 static GameObject Template(string id){var source=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"DenseModels/"+id+"_dense.fbx");var g=Object.Instantiate(source);g.name="Temporary reduced canopy template";foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>{var name=m.name.Replace(" (Instance)","");var match=AssetDatabase.LoadAssetAtPath<Material>(Dir+name+"_URP_shaded jungle.mat");if(!match)throw new Exception("Missing shaded material for "+name);return match;}).ToArray();return g;}
 public static string FillFrontGroves(){
  if(Application.isPlaying)throw new Exception("Stop Play first");var jungle=GameObject.Find(Root).transform;if(jungle.Find("Dense foreground groves • clear central approach"))return "Already planted";
  var protectedItems=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c&&!c.transform.IsChildOf(jungle)).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var group=new GameObject("Dense foreground groves • clear central approach").transform;group.SetParent(jungle,false);var templates=new[]{Template("island_tree_01"),Template("island_tree_02")};UnityEngine.Random.InitState(7194);int count=0;
  var occupied=Object.FindObjectsByType<Renderer>().Where(r=>Architecture(r.transform)&&r.bounds.size.y>4&&r.bounds.size.x>4&&r.bounds.size.z>4).Select(r=>r.bounds).ToArray();
  bool Clear(Vector3 p){foreach(var b in occupied)if(p.x>b.min.x-8&&p.x<b.max.x+8&&p.z>b.min.z-8&&p.z<b.max.z+8)return false;for(int i=0;i<14;i++){var war=new Vector3((i%2==0?-1:1)*(75+i%4*44),0,-155-(i/4)*33);if(new Vector2(p.x-war.x,p.z-war.z).sqrMagnitude<196)return false;}return true;}
  foreach(float side in new[]{-1f,1f})for(int x=130;x<=390;x+=23)for(int z=-276;z<=-90;z+=25){var p=new Vector3(side*x+UnityEngine.Random.Range(-6,6),-.19f,z+UnityEngine.Random.Range(-6,6));if(!Clear(p))continue;var g=Place(templates[count%2],group,p,UnityEngine.Random.Range(30,45),"Dense forecourt canopy");var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();count++;}
  foreach(var t in templates)Object.DestroyImmediate(t);var changes=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected scene changed");
  PrefabUtility.SaveAsPrefabAsset(jungle.gameObject,Dir+"CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());string report="Additional foreground grove trees="+count+". Existing temple grounds only; central approach stays 260m wide between the new grove starts. No added colliders. Architecture and chariot clearances excluded. Protected outside-jungle components="+protectedItems.Count+"; changes=0.";File.WriteAllText("../TempleStoneEvidence/DenseForegroundAudit.txt",report);return report;
 }
 public static string Build(){
  if(Application.isPlaying)throw new Exception("Stop Play mode first");var jungle=GameObject.Find(Root).transform;if(jungle.Find("DENSE CANOPY INFILL • within existing jungle belt"))throw new Exception("Dense infill already exists");
  var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c&&!c.transform.IsChildOf(jungle)).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var existing=jungle.Cast<Transform>().Where(t=>t.name=="Perimeter canopy • compact jungle").ToArray();var group=new GameObject("DENSE CANOPY INFILL • within existing jungle belt").transform;group.SetParent(jungle,false);UnityEngine.Random.InitState(241102);
  var source=new[]{Template("island_tree_01"),Template("island_tree_02")};int perimeter=0,inner=0,ferns=0;
  var occupied=Object.FindObjectsByType<Renderer>().Where(r=>Architecture(r.transform)&&r.bounds.size.y>4&&r.bounds.size.x>4&&r.bounds.size.z>4).Select(r=>r.bounds).ToArray();
  bool Clear(Vector3 p){if(Mathf.Abs(p.x)<34&&p.z<205)return false;foreach(var b in occupied)if(p.x>b.min.x-7&&p.x<b.max.x+7&&p.z>b.min.z-7&&p.z<b.max.z+7)return false;for(int i=0;i<14;i++){var war=new Vector3((i%2==0?-1:1)*(75+i%4*44),0,-155-(i/4)*33);if((new Vector2(p.x-war.x,p.z-war.z)).sqrMagnitude<144)return false;}return true;}
  GameObject Tree(Vector3 p,float h,string name,int i){var g=Place(source[i%2],group,p,h,name);var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();return g;}
  Vector3[] outline={new Vector3(-710,0,-170),new Vector3(-450,0,-170),new Vector3(-450,0,-310),new Vector3(450,0,-310),new Vector3(450,0,-170),new Vector3(710,0,-170),new Vector3(710,0,710),new Vector3(210,0,710),new Vector3(210,0,1030),new Vector3(-210,0,1030),new Vector3(-210,0,710),new Vector3(-710,0,710)};
  foreach(var t in existing){var b=Bounds(t.gameObject);var p=new Vector3(b.center.x,-.22f,b.center.z);float best=float.MaxValue;Vector3 outward=Vector3.zero,direction=Vector3.zero,edgePoint=Vector3.zero;
   for(int e=0;e<outline.Length;e++){var a=outline[e];var d=outline[(e+1)%outline.Length]-a;var c=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);float distance=(p-c).sqrMagnitude;if(distance<best){best=distance;direction=d.normalized;outward=Vector3.Cross(Vector3.up,direction);edgePoint=c;}}
   foreach(int row in new[]{0,1}){var at=edgePoint+direction*(row==0?-10:10)+outward*UnityEngine.Random.Range(row==0?5:25,row==0?13:35);at.y=-.22f;if(at.z<-292&&Mathf.Abs(at.x)<40)continue;if(!Clear(at))continue;Tree(at,UnityEngine.Random.Range(row==0?28:34,row==0?42:48),"Dense perimeter canopy layer",perimeter++);}
  }
  var scans=GameObject.Find("FREE CC0 • scanned jungle").transform;var anchors=scans.Cast<Transform>().Where(t=>t.name=="Scanned tropical canopy tree").ToArray();var fern=scans.Cast<Transform>().First(t=>t.name.StartsWith("fern_02")).gameObject;
  for(int i=0;i<anchors.Length;i++){var b=Bounds(anchors[i].gameObject);for(int j=0;j<2;j++){var p=new Vector3(b.center.x+UnityEngine.Random.Range(-15,15),-.19f,b.center.z+UnityEngine.Random.Range(-15,15));if(!Clear(p))continue;Tree(p,UnityEngine.Random.Range(24,43),"Dense temple-edge grove",inner++);for(int f=0;f<2;f++){var fp=p+new Vector3(UnityEngine.Random.Range(-5,5),0,UnityEngine.Random.Range(-5,5));if(Clear(fp)){Place(fern,group,fp,UnityEngine.Random.Range(1.4f,2.8f),"Dense grove fern");ferns++;}}}}
  int[] reduced=source.Select(s=>s.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount)).ToArray();foreach(var s in source)Object.DestroyImmediate(s);
  var changes=original.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected components changed: "+string.Join(",",changes.Select(c=>c.Key.name)));
  PrefabUtility.SaveAsPrefabAsset(jungle.gameObject,Dir+"CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());string report="Added "+perimeter+" perimeter trees + "+inner+" inner temple-edge trees = "+(perimeter+inner)+" new trees, and "+ferns+" fern groups. New infill uses reduced copies with vertex counts "+string.Join(",",reduced)+". Planted inside the existing narrow jungle belt and existing inner groves; no boundary expansion. Entrance, architecture and battle-prop clearances checked before placement. Protected components outside jungle="+original.Count+"; changes=0. Prefab refreshed.";File.WriteAllText("../TempleStoneEvidence/DenseJungleAudit.txt",report);return report;
 }
}
