using UnityEngine;
using UnityEditor;
using System.Linq;
using Object=UnityEngine.Object;
public static class TreasureVaultPolish {
 public static string Apply(){
  var h=Object.FindAnyObjectByType<TempleTreasureHunt>();
  foreach(var t in h.sunKey.transform.Cast<Transform>().Where(t=>t.name=="Stone key pedestal"||t.name=="Eroded pedestal cap").ToArray())t.SetParent(h.transform,true);
  foreach(var t in h.treasureLight.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
  h.treasureLight.name="Treasure glow • revealed hoard";h.treasureLight.transform.position=new Vector3(147,8.2f,239);
  if(h.transform.Find("Vault wall detailing"))return "Vault details already present";
  var root=new GameObject("Vault wall detailing").transform;root.SetParent(h.transform,false);
  var mesh=Object.FindObjectsByType<MeshFilter>().First(f=>f.name=="Ancient ring-carved granite pillar").sharedMesh;
  var stone=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"02 Dark grey weathered stone.mat");
  var edge=AssetDatabase.LoadAssetAtPath<Material>(TempleStoneRefresh.Dir+"06 Eroded stone mouldings.mat");
  foreach(float x in new[]{137f,157f,177f,183f}){
   var g=new GameObject("Vault carved wall pillar");g.transform.SetParent(root,false);g.transform.localPosition=new Vector3(x,6.5f,247);g.transform.localScale=new Vector3(.8f,7.5f,.8f);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=stone;
   foreach(float y in new[]{6.45f,14.2f}){var cap=GameObject.CreatePrimitive(PrimitiveType.Cube);cap.name="Vault column moulding";cap.transform.SetParent(root,false);cap.transform.localPosition=new Vector3(x,y,247);cap.transform.localScale=new Vector3(2.6f,.5f,2.1f);cap.GetComponent<Renderer>().sharedMaterial=edge;Object.DestroyImmediate(cap.GetComponent<Collider>());}
  }
  var source=h.inscription.transform.Find("Ancient sun-seal motif");var motif=Object.Instantiate(source.gameObject,root);motif.name="Ancient sun emblem above treasure alcove";motif.transform.localPosition=new Vector3(147,11.5f,247.75f);motif.transform.localRotation=Quaternion.identity;motif.transform.localScale=Vector3.one*1.6f;
  return "Removed floating lamp model from treasure glow; added non-blocking carved vault pillars and sun emblem";
 }
}

