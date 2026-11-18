using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
public static class FreeJungleScans {
 const string Base="Assets/FreeScans/";
 static Material Mat(string id,string name) {
  string dir=Base+id+"/textures/",path=Base+id+"/"+name+"_URP.mat";
  var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
  var files=Directory.GetFiles(dir);var diffuse=files.FirstOrDefault(p=>p.Contains(name+"_diff_")&&!p.EndsWith(".meta"));
  if(diffuse!=null){
   string alpha=files.FirstOrDefault(p=>p.Contains(name+"_alpha_")&&!p.EndsWith(".meta"));
   if(alpha!=null){
    foreach(var p in new[]{diffuse,alpha}){var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.isReadable=true;ti.SaveAndReimport();}
    var d=AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse);var a=AssetDatabase.LoadAssetAtPath<Texture2D>(alpha);var pixels=d.GetPixels();
    for(int y=0;y<d.height;y++)for(int x=0;x<d.width;x++)pixels[y*d.width+x].a=a.GetPixelBilinear((x+.5f)/d.width,(y+.5f)/d.height).r;
    var tex=new Texture2D(d.width,d.height,TextureFormat.RGBA32,false);tex.SetPixels(pixels);tex.Apply();string packed=Base+id+"/"+name+"_cutout.png";File.WriteAllBytes(packed,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(packed);diffuse=packed;
   }
   mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse));
  }
  var normal=files.FirstOrDefault(p=>p.Contains(name+"_nor_gl_")&&!p.EndsWith(".meta"));
  if(normal!=null){var ti=(TextureImporter)AssetImporter.GetAtPath(normal);ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");}
  bool cut=name.Contains("leaves")||name.Contains("branches")||id=="fern_02";
  mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.12f);mat.SetFloat("_Cull",cut?0:2);mat.SetFloat("_AlphaClip",cut?1:0);mat.SetFloat("_Cutoff",.38f);if(cut){mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;}mat.enableInstancing=true;EditorUtility.SetDirty(mat);return mat;
 }
 static GameObject Prepare(string id,bool game=false){
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Base+id+"/"+id+(game?"_game":"")+".fbx");
  var obj=Object.Instantiate(source);obj.name=id;var mats=new System.Collections.Generic.Dictionary<string,Material>();
  foreach(var r in obj.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>{string n=m.name.Replace(" (Instance)","");if(!mats.ContainsKey(n))mats[n]=Mat(id,n);return mats[n];}).ToArray();return obj;
 }
 static Bounds Bounds(GameObject obj){var rr=obj.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 static GameObject Place(GameObject template,Transform parent,Vector3 pos,float height){var o=Object.Instantiate(template,parent);var b=Bounds(o);o.transform.localScale*=height/b.size.y;b=Bounds(o);o.transform.position+=pos-new Vector3(b.center.x,b.min.y,b.center.z);o.transform.RotateAround(pos,Vector3.up,Random.Range(0,360));return o;}
 public static string Install(){
  Random.InitState(928);var previous=GameObject.Find("FREE CC0 • scanned jungle");if(previous)Object.DestroyImmediate(previous);
  var root=new GameObject("FREE CC0 • scanned jungle").transform;
  var old=GameObject.Find("GIANT JUNGLE • dense canopy roots and lianas");if(old)old.SetActive(false);
  foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(r.name=="Near-path lush fern")r.gameObject.SetActive(false);
  var t1=Prepare("island_tree_01",true);var t2=Prepare("island_tree_02",true);var fern=Prepare("fern_02");var rock=Prepare("rock_moss_set_01");var roots=Prepare("root_cluster_01");var trunk=Prepare("dead_tree_trunk");
  int count=0;
  for(int i=0;i<105;i++){
   float x,z;if(i<28){x=(i%2==0?-1:1)*Random.Range(70f,110f);z=Random.Range(-190f,-75f);}else{x=(i%2==0?-1:1)*Random.Range(230f,350f);z=Random.Range(-90f,330f);}
   var o=Place(i%2==0?t1:t2,root,new Vector3(x,-.1f,z),Random.Range(32f,60f));o.name="Scanned tropical canopy tree";var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.008f,o.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();count++;
  }
  for(int i=0;i<300;i++){float x=(i%2==0?-1:1)*Random.Range(13f,90f),z=Random.Range(-190f,-73f);Place(fern,root,new Vector3(x,0,z),Random.Range(1.2f,3.4f));}
  for(int i=0;i<65;i++){float x=(i%2==0?-1:1)*Random.Range(16f,115f),z=Random.Range(-180f,-74f);Place(rock,root,new Vector3(x,-.3f,z),Random.Range(1f,4f));}
  for(int i=0;i<18;i++){float side=i%2==0?-1:1;Place(roots,root,new Vector3(side*Random.Range(25f,85f),0,Random.Range(-180f,-80f)),Random.Range(2f,5f));}

  foreach(var o in new[]{t1,t2,fern,rock,roots,trunk})Object.DestroyImmediate(o);
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return "Imported CC0 scanned trees, roots, deadwood, mossy rocks and ferns. Trees: "+count;
 }
}


