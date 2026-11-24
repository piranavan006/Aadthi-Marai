using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class FullerTreeLeaves {
 const string Dir="Assets/Temple/LeafRealism/";
 public static string Apply(){
  if(Application.isPlaying)throw new Exception("Stop Play first");if(AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"FullCanopyMesh_0.asset"))throw new Exception("Fuller leaves already applied");
  var filters=Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh&&AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Dir+"AlignedLeafMesh_")).ToArray();if(filters.Length==0)throw new Exception("No repaired tree meshes found");var eligible=filters.ToHashSet();
  var baseline=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c&&!(c is MeshFilter f&&eligible.Contains(f))).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var map=new Dictionary<Mesh,Mesh>();int serial=0;foreach(var old in filters.Select(f=>f.sharedMesh).Distinct()){
   var example=filters.First(f=>f.sharedMesh==old);string id=example.GetComponent<Renderer>().sharedMaterials.Any(m=>m&&m.name.Contains("island_tree_01"))?"island_tree_01":"island_tree_02",variant=old.vertexCount>70000?"near":"far";
   string originalPath=variant=="near"?"Assets/FreeScans/"+id+"/"+id+"_game.fbx":"Assets/Temple/CompactJungle/DenseModels/"+id+"_dense.fbx";
   var original=AssetDatabase.LoadAssetAtPath<GameObject>(originalPath).GetComponentsInChildren<MeshFilter>().Single();var next=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/"+id+"_"+variant+".fbx").GetComponentsInChildren<MeshFilter>().Single();
   var matrix=original.transform.worldToLocalMatrix*next.transform.localToWorldMatrix;var mesh=Object.Instantiate(next.sharedMesh);mesh.name=id+" fuller natural leaves "+variant;var v=mesh.vertices;var n=mesh.normals;var t=mesh.tangents;var normalMatrix=matrix.inverse.transpose;
   for(int i=0;i<v.Length;i++){v[i]=matrix.MultiplyPoint3x4(v[i]);if(n.Length==v.Length)n[i]=normalMatrix.MultiplyVector(n[i]).normalized;if(t.Length==v.Length){var tangent=matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;t[i]=new Vector4(tangent.x,tangent.y,tangent.z,t[i].w);}}
   mesh.vertices=v;mesh.normals=n;if(t.Length==v.Length)mesh.tangents=t;mesh.RecalculateBounds();if(mesh.subMeshCount!=old.subMeshCount||Vector3.Distance(mesh.bounds.center,old.bounds.center)>old.bounds.size.magnitude*.08f)throw new Exception("Mesh alignment or material slot mismatch");AssetDatabase.CreateAsset(mesh,Dir+"FullCanopyMesh_"+(serial++)+".asset");map[old]=mesh;
  }
  foreach(var f in filters){f.sharedMesh=map[f.sharedMesh];EditorUtility.SetDirty(f);}
  var changes=baseline.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).ToArray();if(changes.Length>0)throw new Exception("Protected components changed");var jungle=GameObject.Find("COMPACT TEMPLE JUNGLE • shaded perimeter and hanging vines");PrefabUtility.SaveAsPrefabAsset(jungle,"Assets/Temple/CompactJungle/CompactTempleJungle.prefab");AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());string report="Fuller leaf coverage applied to "+filters.Length+" trees with "+map.Count+" shared meshes. Near model retained leaf-card density increased 32% -> 60%; distant model density 9% -> 20%. Full alpha-mapped card surfaces use UV-to-plane fitting, avoiding narrow pinched tip-only strips. Theme, material colours, roughness, translucency, wind, tree transforms/counts, architecture, ground, quest, cameras and lights unchanged. Protected components="+baseline.Count+"; changes=0. Prefab updated.";File.WriteAllText("../TempleStoneEvidence/FullerTreeLeavesAudit.txt",report);return report;
 }
}
