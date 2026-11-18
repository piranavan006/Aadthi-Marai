using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Object=UnityEngine.Object;
public static class TempleRuinDamage {
 const string Dir="Assets/Temple/RuinDamage/";
 const string RootName="ANCIENT RUIN DAMAGE • fallen masonry and surface fractures";
 static Transform props;
 static Material[] aged;
 static Material dark;
 static int serial;
 static bool Architecture(Transform t){string n=t.root.name;return n.StartsWith("NEW SACRED")||n.StartsWith("ENTERABLE TEMPLE")||n.StartsWith("ADDED TEMPLE PRECINCT");}
 static int Seed(Transform t){return Mathf.Abs(Mathf.RoundToInt(t.position.x*17+t.position.y*13+t.position.z*29))%10007;}
 static float Hash(int s){return Mathf.Abs(Mathf.Sin(s*12.9898f)*43758.5453f)%1;}
 static void BlockGeometry(List<Vector3> vertices,List<int> triangles,Vector3 size,Vector3 offset,int seed){
  int[] grid={Mathf.Clamp(Mathf.CeilToInt(size.x/2.5f),1,90),Mathf.Clamp(Mathf.CeilToInt(size.y/2.5f),1,32),Mathf.Clamp(Mathf.CeilToInt(size.z/2.5f),1,60)};Vector3 half=size*.5f;
  float amount=Mathf.Min(.26f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.22f);
  for(int a=0;a<3;a++)for(int side=-1;side<=1;side+=2){int u=(a+1)%3,w=(a+2)%3,start=vertices.Count;
   for(int j=0;j<=grid[w];j++)for(int i=0;i<=grid[u];i++){
    Vector3 p=Vector3.zero;p[a]=side*half[a];p[u]=Mathf.Lerp(-half[u],half[u],i/(float)grid[u]);p[w]=Mathf.Lerp(-half[w],half[w],j/(float)grid[w]);
    Vector3 d=half-new Vector3(Mathf.Abs(p.x),Mathf.Abs(p.y),Mathf.Abs(p.z));float second=d.x+d.y+d.z-Mathf.Min(d.x,Mathf.Min(d.y,d.z))-Mathf.Max(d.x,Mathf.Max(d.y,d.z));
    float noise=Mathf.PerlinNoise(p.x*.51f+p.y*.31f+seed,p.z*.59f+p.y*.13f+seed*.7f);float chip=amount*(.2f+.8f*noise)*Mathf.Clamp01(1-second/Mathf.Max(amount*2,.1f));
    for(int k=0;k<3;k++)p[k]-=Mathf.Sign(p[k])*chip*Mathf.Clamp01(1-d[k]/Mathf.Max(amount*2,.1f));vertices.Add(p+offset);
   }
   for(int j=0;j<grid[w];j++)for(int i=0;i<grid[u];i++){int k=start+j*(grid[u]+1)+i,r=k+1,up=k+grid[u]+1,ur=up+1;if(side>0)triangles.AddRange(new[]{k,r,ur,k,ur,up});else triangles.AddRange(new[]{k,ur,r,k,up,ur});}
  }
 }
 static Mesh BoxMesh(Vector3 size,int seed,bool ledge,bool roof){
  var v=new List<Vector3>();var tr=new List<int>();
  if(roof){int nx=4,nz=3;for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){if(Hash(seed+x*29+z*17)<.17f&&(x==0||x==nx-1||z==0||z==nz-1))continue;var piece=new Vector3(size.x/nx-.06f,size.y,size.z/nz-.06f);BlockGeometry(v,tr,piece,new Vector3((x+.5f)*size.x/nx-size.x*.5f,0,(z+.5f)*size.z/nz-size.z*.5f),seed+x+z*11);}}
  else if(ledge){int axis=size.x>=size.z?0:2;int n=Mathf.Clamp(Mathf.CeilToInt(size[axis]/7),3,40);for(int i=0;i<n;i++){if(i>0&&i<n-1&&Hash(seed+i*43)<.13f)continue;Vector3 piece=size;piece[axis]=size[axis]/n-.04f;Vector3 off=Vector3.zero;off[axis]=(i+.5f)*size[axis]/n-size[axis]*.5f;BlockGeometry(v,tr,piece,off,seed+i*19);}}
  else BlockGeometry(v,tr,size,Vector3.zero,seed);
  for(int i=0;i<v.Count;i++)v[i]=new Vector3(v[i].x/size.x,v[i].y/size.y,v[i].z/size.z);
  var m=new Mesh(){name="RuinedStone_"+serial,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+m.name+".asset");serial++;return m;
 }
 static Mesh Erode(Mesh source,Vector3 scale,int seed){var m=Object.Instantiate(source);m.name="ErodedPillar_"+serial;var v=m.vertices;var normal=m.normals;for(int i=0;i<v.Length;i++){var p=Vector3.Scale(v[i],scale);float erode=.10f*Mathf.PerlinNoise(p.y*.9f+seed,p.x*.8f+p.z*.6f+31);var n=normal.Length==v.Length?normal[i]:v[i].normalized;v[i]-=new Vector3(n.x*erode/scale.x,n.y*erode/scale.y,n.z*erode/scale.z);}m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+m.name+".asset");serial++;return m;}
 static Mesh Combine(Transform source,int id,out Material[] materials){var map=new Dictionary<Material,List<CombineInstance>>();foreach(var f in source.GetComponentsInChildren<MeshFilter>()){var r=f.GetComponent<Renderer>();if(!r||!r.enabled)continue;for(int sub=0;sub<f.sharedMesh.subMeshCount;sub++){var mat=r.sharedMaterials[Math.Min(sub,r.sharedMaterials.Length-1)];if(!map.ContainsKey(mat))map[mat]=new List<CombineInstance>();map[mat].Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=sub,transform=source.worldToLocalMatrix*f.transform.localToWorldMatrix});}}
  var pieces=new List<CombineInstance>();foreach(var kv in map){var m=new Mesh(){indexFormat=IndexFormat.UInt32};m.CombineMeshes(kv.Value.ToArray(),true,true);pieces.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});}
  var result=new Mesh(){name="RuinedBatchedModule"+id,indexFormat=IndexFormat.UInt32};result.CombineMeshes(pieces.ToArray(),false,true);result.RecalculateBounds();AssetDatabase.CreateAsset(result,Dir+result.name+".asset");foreach(var p in pieces)Object.DestroyImmediate(p.mesh);materials=map.Keys.ToArray();return result;
 }
 static GameObject Rubble(string name,Vector3 p,Vector3 size,int seed){var g=new GameObject(name);g.transform.SetParent(props,false);g.transform.position=p;g.transform.localScale=size;g.transform.rotation=Quaternion.Euler(seed%25-12,seed%360,seed%21-10);g.AddComponent<MeshFilter>().sharedMesh=BoxMesh(new Vector3(2,1,1.5f),seed,false,false);g.AddComponent<MeshRenderer>().sharedMaterial=aged[seed%5];return g;}
 static void Fracture(Vector3 start,int seed,float height){var v=new List<Vector3>();var tr=new List<int>();const int steps=10;for(int i=0;i<=steps;i++){float y=i*height/steps;float x=(Mathf.PerlinNoise(seed,i*.6f)-.5f)*1.2f;float width=.035f+Hash(seed+i)*.055f;v.Add(start+new Vector3(x-width,-y,0));v.Add(start+new Vector3(x+width,-y,.002f));if(i<steps){int k=i*2;tr.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}}
  var mesh=new Mesh(){name="MasonryFracture_"+serial++};mesh.SetVertices(v);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,Dir+mesh.name+".asset");var go=new GameObject("Narrow branching stone fracture");go.transform.SetParent(props,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=dark;
 }
 public static string Apply(){
  if(GameObject.Find(RootName))throw new Exception("Ruin damage already applied; refusing to compound damage.");Directory.CreateDirectory(Dir);
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();
  var protectedItems=all.Where(c=>c is Camera||c is JungleTempleExplorer||c is CharacterController||c.transform.root.name.StartsWith("FREE CC0")||c.transform.root.name.StartsWith("GIANT JUNGLE")||c.transform.root.name=="Jungle earth with terrain collision"||(c is Collider col&&col.bounds.max.y<8)).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var originals=AssetDatabase.FindAssets("t:Material",new[]{TempleStoneRefresh.Dir}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".mat")).OrderBy(p=>p).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();var remap=new Dictionary<Material,Material>();
  foreach(var original in originals){var m=new Material(original){name=original.name+" • aged ruin"};m.shader=Shader.Find("Temple/Ruined Archaeological Stone");m.SetFloat("_NormalStrength",.78f);m.SetFloat("_SmoothnessCap",.12f);AssetDatabase.CreateAsset(m,Dir+m.name.Replace(" • ","_")+".mat");remap[original]=m;}aged=originals.Select(m=>remap[m]).ToArray();dark=new Material(Shader.Find("Universal Render Pipeline/Lit"));dark.name="Dark recessed crack";dark.SetColor("_BaseColor",new Color(.055f,.051f,.045f));dark.SetFloat("_Smoothness",0);dark.SetFloat("_Cull",0);AssetDatabase.CreateAsset(dark,Dir+"Dark recessed crack.mat");
  props=new GameObject(RootName).transform;
  var variants=Enumerable.Range(0,8).Select(i=>BoxMesh(new Vector3(6,2,2.5f),i*71,false,false)).ToArray();int chipped=0,missing=0,ledges=0,roofs=0,pillars=0;
  foreach(var f in all.OfType<MeshFilter>().Where(f=>Architecture(f.transform))){var r=f.GetComponent<Renderer>();if(!r)continue;var materials=r.sharedMaterials;bool stone=false;for(int i=0;i<materials.Length;i++)if(materials[i]&&remap.ContainsKey(materials[i])){materials[i]=remap[materials[i]];stone=true;}if(!stone)continue;r.sharedMaterials=materials;
   string name=f.name;int seed=Seed(f.transform);Vector3 size=f.transform.lossyScale;
   if(name=="Individual weathered ashlar"){
    if(f.transform.position.y>35&&Hash(seed)<.045f){r.enabled=false;missing++;}
    else if(Hash(seed+9)<.72f){f.sharedMesh=variants[seed%variants.Length];chipped++;}
   }else if(name.Contains("cornice")||name=="Weathered projecting cornice"||name=="Moulded sanctuary plinth"||name=="Mandapam deeply moulded plinth"){
    f.sharedMesh=BoxMesh(size,seed,true,false);ledges++;
   }else if(name=="Ancient mandapam roof slab"||name=="Moss-covered roof layer"||name=="Pillared portico roof"){
    int roofSeed=Mathf.Abs(Mathf.RoundToInt(f.transform.position.x*3+f.transform.position.z*7));f.sharedMesh=BoxMesh(size,roofSeed,false,true);roofs++;
   }else if(name=="Massive tiered temple masonry"||name=="Great entrance gateway pier"||name=="Outer ancient temple boundary"||name=="Rear enclosure stone wall"){
    f.sharedMesh=BoxMesh(size,seed,false,false);chipped++;
   }else if(name=="Ancient ring-carved granite pillar"&&Hash(seed)<.36f){f.sharedMesh=Erode(f.sharedMesh,size,seed);pillars++;}
   else if((name=="Stone kalasha finial"||name=="Stone kalasha crest"||name=="Kudu carved jamb")&&Hash(seed)<.13f){r.enabled=false;missing++;}
  }
  var annex=GameObject.Find("ADDED TEMPLE PRECINCT • eight sanctuaries and two cloisters").transform;var shrines=annex.Cast<Transform>().Where(t=>t.name.StartsWith("Temple sanctuary")).ToArray();var sources=new[]{shrines[0],shrines[1],shrines[4],shrines[7],annex.Find("West pillared stone cloister")};var meshes=new Mesh[5];var mats=new Material[5][];for(int i=0;i<5;i++)meshes[i]=Combine(sources[i],i,out mats[i]);
  var grand=GameObject.Find("GRAND TEMPLE CITY • five outer precincts");int modules=0;foreach(var f in grand.GetComponentsInChildren<MeshFilter>()){if(!f.sharedMesh.name.StartsWith("Module")||!f.sharedMesh.name.EndsWith("_Batched"))continue;int id=int.Parse(f.sharedMesh.name.Substring(6,1));f.sharedMesh=meshes[id];f.GetComponent<Renderer>().sharedMaterials=mats[id];modules++;}
  UnityEngine.Random.InitState(811);for(int i=0;i<130;i++){float x=(i%2==0?-1:1)*UnityEngine.Random.Range(27f,103f),z=UnityEngine.Random.Range(-44f,-15f);float floor=z>-24?6:0;Vector3 size=new Vector3(UnityEngine.Random.Range(.8f,2.6f),UnityEngine.Random.Range(.4f,1.3f),UnityEngine.Random.Range(.7f,1.7f));Rubble("Fallen weathered temple masonry",new Vector3(x,floor+size.y*.45f,z),size,i*31+7);}
  var column=all.OfType<MeshFilter>().First(f=>f.name=="Ancient ring-carved granite pillar").sharedMesh;foreach(int side in new[]{-1,1}){var g=new GameObject("Collapsed carved pillar fragment");g.transform.SetParent(props,false);g.transform.position=new Vector3(side*63,7,-18);g.transform.rotation=Quaternion.Euler(0,side*24,82);g.transform.localScale=new Vector3(1.2f,8,1.2f);g.AddComponent<MeshFilter>().sharedMesh=column;g.AddComponent<MeshRenderer>().sharedMaterial=aged[2];}
  foreach(float x in new[]{-77f,-48f,-29f,29f,48f,77f})Fracture(new Vector3(x,36,-13.04f),Mathf.RoundToInt(x+90),UnityEngine.Random.Range(8f,17f));
  for(int tier=0;tier<6;tier++){float d=38-tier*3.8f,w=210-tier*22.05f,y=48+tier*8.5f;for(int j=0;j<3;j++)Fracture(new Vector3((j-1)*w*.26f,y+6.5f,-d*.5f-.04f),tier*13+j,5.2f);}
  var changes=protectedItems.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key?kv.Key.name+" "+kv.Key.GetType().Name:"Missing protected component").ToArray();string report="Chipped masonry="+chipped+"; broken cornices="+ledges+"; damaged roof slabs="+roofs+"; eroded pillars="+pillars+"; missing decorative/high masonry pieces="+missing+"; batched outer temples updated="+modules+".\nAdded 130 rubble pieces, 2 fallen pillar fragments and narrow stone fractures.\nProtected camera/player/environment/low route collider components="+protectedItems.Count+"; changes="+changes.Length+"\n"+string.Join("\n",changes)+"\nOriginal mesh assets and original stone materials were preserved; new damaged mesh/material copies are used. Walking-floor and existing collision geometry was retained.";
  File.WriteAllText(TempleStoneRefresh.Evidence+"RuinDamageAudit.txt",report);if(changes.Length>0)throw new Exception(report);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);return report;
 }
 [MenuItem("Temple/Show Treasure Chest")]
 public static void ShowChest(){var h=Object.FindAnyObjectByType<TempleTreasureHunt>();if(!h||!h.chest)throw new Exception("Treasure hunt chest was not found in the active scene.");Selection.activeGameObject=h.chest.gameObject;var v=SceneView.lastActiveSceneView;v.cameraMode=SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);v.sceneLighting=true;v.sceneViewState.showFog=false;v.LookAtDirect(h.chest.transform.position+Vector3.up*.8f,Quaternion.Euler(12,0,0),3.5f);v.Repaint();}
}
