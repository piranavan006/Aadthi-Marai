using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FixJungleBoundary
{
 const string Folder="Assets/JungleEnvironment/Shadowfen";
 static float Edge(float x,float z)=>Mathf.Min(Mathf.Min(x+130,50-x),Mathf.Min(z+50,70-z));
 public static void Apply()
 {
  if(GameObject.Find("09 - Grounded terrain boundary")!=null)throw new Exception("Boundary fix already applied.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,"Assets/JungleEnvironment/JungleSanctuary_BeforeBoundaryFix.unity",true);
  var terrains=UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);var prior=new Dictionary<Terrain,TerrainData>();
  foreach(var terrain in terrains){
   var old=terrain.terrainData;prior.Add(terrain,old);var data=UnityEngine.Object.Instantiate(old);data.name=terrain.name.StartsWith("Shadowfen")?"ShadowfenSoftBoundary":"JungleSoftBoundary";AssetDatabase.CreateAsset(data,Folder+"/"+data.name+".asset");int n=data.heightmapResolution;var heights=data.GetHeights(0,0,n,n);var origin=terrain.transform.position;
   for(int z=0;z<n;z++)for(int x=0;x<n;x++){float wx=origin.x+x/(float)(n-1)*data.size.x,wz=origin.z+z/(float)(n-1)*data.size.z;float distance=Edge(wx,wz);if(distance>=12)continue;float floor=.18f+Mathf.PerlinNoise((wx+200)*.06f,(wz+100)*.06f)*.18f;if(Mathf.Abs(wx-(5+Mathf.Sin(wz*.065f)*2.5f))<3.1f&&wz<41)floor=.035f;float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/12));heights[z,x]=Mathf.Lerp(floor/data.size.y,heights[z,x],blend);}
   data.SetHeights(0,0,heights);data.terrainLayers=old.terrainLayers;data.SetAlphamaps(0,0,old.GetAlphamaps(0,0,old.alphamapResolution,old.alphamapResolution));terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.basemapDistance=300;data.SetBaseMapDirty();terrain.Flush();EditorUtility.SetDirty(data);
  }
  // Move vegetation with the ground instead of leaving floating trees at the rim.
  foreach(var groupName in new[]{"01 - Canopy and ancient trees","02 - Ferns broadleaves and understory","03 - Mossy rocks and waterfall cliff","Shadowfen dense canopy","Shadowfen dense understory","Shadowfen stream vines rocks and hazards"}){
   var group=GameObject.Find(groupName);if(group==null)continue;
   foreach(Transform child in group.transform){var p=child.position;if(groupName.Contains("rocks")){var renderer=child.GetComponent<Renderer>();if(renderer!=null)p=renderer.bounds.center;}if(Edge(p.x,p.z)>=12)continue;Terrain terrain=null;foreach(var candidate in terrains)if(p.x>=candidate.transform.position.x&&p.x<=candidate.transform.position.x+candidate.terrainData.size.x&&p.z>=candidate.transform.position.z&&p.z<=candidate.transform.position.z+candidate.terrainData.size.z){terrain=candidate;break;}if(terrain==null)continue;float u=(p.x-terrain.transform.position.x)/terrain.terrainData.size.x,v=(p.z-terrain.transform.position.z)/terrain.terrainData.size.z;float difference=terrain.terrainData.GetInterpolatedHeight(u,v)-prior[terrain].GetInterpolatedHeight(u,v);child.position+=Vector3.up*difference;}
  }
  var root=new GameObject("09 - Grounded terrain boundary");var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name="Surrounding forest earth";material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/JungleEnvironment/Terrain/ForestFloor_MossAndLitter.asset"));material.color=new Color(.78f,.83f,.72f);material.SetTextureScale("_BaseMap",new Vector2(140,140));material.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(material,Folder+"/SurroundingGround.mat");
  var baseGround=GameObject.CreatePrimitive(PrimitiveType.Plane);baseGround.name="Surrounding ground - closes exposed underside";baseGround.transform.SetParent(root.transform);baseGround.transform.position=new Vector3(-40,-.18f,10);baseGround.transform.localScale=new Vector3(70,1,70);baseGround.GetComponent<Renderer>().sharedMaterial=material;
  // Close the small exposed terrain cross-section at the outer world perimeter.
  var vtx=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();Action<Vector3,Vector3> segment=(a,b)=>{int k=vtx.Count;vtx.Add(a);vtx.Add(b);vtx.Add(new Vector3(a.x,-.18f,a.z));vtx.Add(new Vector3(b.x,-.18f,b.z));uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});tris.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2,k+2,k+1,k,k+2,k+3,k+1});};
  foreach(var terrain in terrains){var d=terrain.terrainData;var o=terrain.transform.position;for(int i=0;i<128;i++){float u=i/128f,w=(i+1)/128f;foreach(int end in new[]{0,1}){float z=o.z+end*d.size.z;segment(new Vector3(o.x+u*d.size.x,d.GetInterpolatedHeight(u,end),z),new Vector3(o.x+w*d.size.x,d.GetInterpolatedHeight(w,end),z));}if(o.x< -100)segment(new Vector3(o.x,d.GetInterpolatedHeight(0,u),o.z+u*d.size.z),new Vector3(o.x,d.GetInterpolatedHeight(0,w),o.z+w*d.size.z));if(o.x> -100)segment(new Vector3(o.x+d.size.x,d.GetInterpolatedHeight(1,u),o.z+u*d.size.z),new Vector3(o.x+d.size.x,d.GetInterpolatedHeight(1,w),o.z+w*d.size.z));}}
  var mesh=new Mesh{name="Closed terrain rim"};mesh.SetVertices(vtx);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,Folder+"/ClosedTerrainRim.asset");var rim=new GameObject("Closed terrain rim",typeof(MeshFilter),typeof(MeshRenderer));rim.transform.SetParent(root.transform);rim.GetComponent<MeshFilter>().sharedMesh=mesh;rim.GetComponent<MeshRenderer>().sharedMaterial=material;
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}
