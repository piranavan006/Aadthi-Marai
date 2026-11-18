using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class JungleCliffFinish
{
 public static void Apply()
 {
  var group=GameObject.Find("03 - Mossy rocks and waterfall cliff").transform;var remove=new List<GameObject>();foreach(Transform child in group)if(child.name=="Waterfall cliff")remove.Add(child.gameObject);foreach(var go in remove)Object.DestroyImmediate(go);
  var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();const int cols=41,rows=33;
  for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
   float u=x/(float)(cols-1),w=y/(float)(rows-1);float wx=7+(u-.5f)*22;float height=15.8f+Mathf.PerlinNoise(u*7,8)*1.8f;float wy=w*height;float strata=Mathf.Sin(w*28+u*2)*.22f;float n=Mathf.PerlinNoise(u*10,w*9)*2.4f+Mathf.PerlinNoise(u*31,w*29)*.55f;
   v.Add(new Vector3(wx+Mathf.Sin(w*16+u*5)*.2f,wy,42+n+strata));uv.Add(new Vector2(wx*.22f,wy*.22f));
   if(x<cols-1&&y<rows-1){int k=y*cols+x;triangles.AddRange(new[]{k,k+cols,k+1,k+1,k+cols,k+cols+1});}
  }
  var mesh=new Mesh{name="Continuous eroded waterfall escarpment"};mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,"Assets/JungleEnvironment/Meshes/WaterfallEscarpment.asset");
  var cliff=new GameObject("Continuous eroded rock escarpment",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));cliff.transform.SetParent(group);cliff.GetComponent<MeshFilter>().sharedMesh=mesh;cliff.GetComponent<MeshCollider>().sharedMesh=mesh;cliff.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/JungleEnvironment/Materials/MossyRock.mat");
  var overview=new GameObject("Trail network overview camera",typeof(Camera)).GetComponent<Camera>();overview.enabled=false;overview.orthographic=true;overview.orthographicSize=51;overview.transform.position=new Vector3(-2,95,5);overview.transform.rotation=Quaternion.Euler(90,0,0);overview.nearClipPlane=.1f;overview.farClipPlane=150;
  EditorSceneManager.MarkSceneDirty(cliff.scene);EditorSceneManager.SaveScene(cliff.scene);AssetDatabase.SaveAssets();
 }
}
