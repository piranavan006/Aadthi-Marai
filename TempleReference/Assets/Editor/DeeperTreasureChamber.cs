using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using Object=UnityEngine.Object;
public static class DeeperTreasureChamber {
 public static string Apply(){
  var h=Object.FindAnyObjectByType<TempleTreasureHunt>();if(Application.isPlaying)throw new Exception("Stop Play mode before editing");if(h.deeperTreasureChamber)return "Already moved";
  var preserved=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g!=h.gameObject).SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToDictionary(c=>c,EditorJsonUtility.ToJson);
  var root=new GameObject("Inner treasury • passage beyond the old vault").transform;root.SetParent(h.transform,false);
  var source=h.transform.Find("Vault western wall").gameObject;
  var floor=h.transform.Find("Hidden vault raised foundation").gameObject;
  GameObject Box(string name,Vector3 position,Vector3 scale,bool ground=false){var g=Object.Instantiate(ground?floor:source,root);g.name=name;g.transform.position=position;g.transform.localScale=scale;return g;}
  // Open only the quest vault's west wall; original temple masonry stays intact.
  source.transform.position=new Vector3(133,10.5f,217);source.transform.localScale=new Vector3(2,9,34);
  Box("Old vault west doorway rear jamb",new Vector3(133,10.5f,247),new Vector3(2,9,6));
  Box("Old vault west doorway lintel",new Vector3(133,13.5f,239),new Vector3(2,3,10));
  Box("Inner treasury connecting passage floor",new Vector3(126,3,239),new Vector3(16,6,10),true);
  foreach(float z in new[]{234f,244f})Box("Inner passage weathered side wall",new Vector3(126,10.5f,z),new Vector3(14,9,1));
  Box("Inner passage roof",new Vector3(126,15.5f,239),new Vector3(16,1,11));
  Box("Inner treasury foundation",new Vector3(107,3,241),new Vector3(28,6,28),true);
  Box("Inner treasury west wall",new Vector3(94,10.5f,241),new Vector3(2,9,28));
  foreach(float z in new[]{228f,254f})Box("Inner treasury end wall",new Vector3(107,10.5f,z),new Vector3(28,9,2));
  Box("Inner treasury doorway front jamb",new Vector3(120,10.5f,231),new Vector3(2,9,8));
  Box("Inner treasury doorway rear jamb",new Vector3(120,10.5f,249),new Vector3(2,9,12));
  Box("Inner treasury doorway lintel",new Vector3(120,13.5f,239),new Vector3(2,3,8));
  Box("Inner treasury roof",new Vector3(107,15.5f,241),new Vector3(28,1,28));
  Vector3 delta=new Vector3(-43,0,8);
  foreach(var t in new[]{h.chest.transform,h.transform.Find("Hidden treasure stone plinth"),h.treasureLight.transform,h.transform.Find("Alcove reflected lamp light"),h.transform.Find("Treasure alcove standing lamps")})t.position+=delta;
  var detail=h.transform.Find("Vault wall detailing");var emblem=detail.Find("Ancient sun emblem above treasure alcove");emblem.position=new Vector3(104,11.5f,252.8f);
  foreach(var x in new[]{97f,116f})foreach(var t in detail.Cast<Transform>().Where(t=>Mathf.Abs(t.position.x-137)<.01f).ToArray()){var g=Object.Instantiate(t.gameObject,root);g.transform.position=t.position+new Vector3(x-137,0,5.5f);}
  var lamp=h.transform.Cast<Transform>().First(t=>t.name=="Route oil lamp • warm guide light"&&t.position.z>200);
  foreach(var p in new[]{new Vector3(138,6.1f,241),new Vector3(125,6.1f,241),new Vector3(116,6.1f,232)}){var g=Object.Instantiate(lamp.gameObject,root);g.name="Inner treasury guiding oil lamp";g.transform.position=p;}
  h.deeperTreasureChamber=true;h.inscription.message+="\n\nBeyond the broken wall, follow the lamps west through the narrow passage. The hoard waits in the rear chamber.";
  EditorUtility.SetDirty(h);EditorUtility.SetDirty(h.inscription);
  Physics.SyncTransforms();
  string changes=string.Join("\n",preserved.Where(kv=>!kv.Key||EditorJsonUtility.ToJson(kv.Key)!=kv.Value).Select(kv=>kv.Key?kv.Key.name+" "+kv.Key.GetType().Name:"Missing original"));if(changes.Length>0)throw new Exception("Outside quest changes: "+changes);
  string report="Chest moved from (147,6.3,239) to "+h.chest.transform.position+"; added about 50m of walkable passage with two turns to a rear treasury. Lamps, plinth, sun emblem, interaction and hint route updated. Preserved outside-quest components="+preserved.Count+"; changes=0.";
  File.WriteAllText("../TempleStoneEvidence/DeeperTreasureAudit.txt",report);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return report;
 }
}
