using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
public static class TreasureDiscoveryHelp {
 static void Prop(string name,Transform parent,Vector3 pos,Vector3 scale,Material material,PrimitiveType kind){var g=GameObject.CreatePrimitive(kind);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(g.GetComponent<Collider>());}
 public static string Add(){
  var h=Object.FindAnyObjectByType<TempleTreasureHunt>();var canvas=h.objectiveText.canvas;
  if(!h.routeHintText){var go=new GameObject("Optional clue direction hint",typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(canvas.transform,false);r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,82);r.sizeDelta=new Vector2(1120,34);var text=go.AddComponent<TextMeshProUGUI>();text.font=h.objectiveText.font;text.fontSize=21;text.color=new Color(.96f,.86f,.64f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.text="[H] Show clue direction";h.routeHintText=text;}
  foreach(var t in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))if(t.name=="Controls"&&!t.text.Contains("H hint"))t.text=t.text.Replace("F torch","F torch   •   H hint");
  var bronze=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/TreasureHunt/Ancient treasure bronze.mat");var flame=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/TreasureHunt/Warm guiding oil flame.mat");
  if(!h.transform.Find("Treasure alcove standing lamps")){var group=new GameObject("Treasure alcove standing lamps").transform;group.SetParent(h.transform,false);foreach(var p in new[]{new Vector3(143,6.1f,236),new Vector3(151,6.1f,241)}){var lamp=new GameObject("Standing oil lamp • visible closed chest").transform;lamp.SetParent(group,false);lamp.localPosition=p;Prop("Bronze lamp base",lamp,new Vector3(0,.12f,0),new Vector3(.65f,.2f,.65f),bronze,PrimitiveType.Sphere);Prop("Bronze lamp stem",lamp,new Vector3(0,.8f,0),new Vector3(.12f,.67f,.12f),bronze,PrimitiveType.Cylinder);Prop("Bronze oil bowl",lamp,new Vector3(0,1.5f,0),new Vector3(.65f,.16f,.65f),bronze,PrimitiveType.Sphere);Prop("Oil flame",lamp,new Vector3(0,1.72f,0),new Vector3(.1f,.28f,.1f),flame,PrimitiveType.Sphere);var glow=new GameObject("Warm chest visibility light").transform;glow.SetParent(lamp,false);glow.localPosition=new Vector3(0,1.9f,0);var light=glow.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.65f,.3f);light.intensity=8;light.range=14;light.shadows=LightShadows.None;}}
  if(!h.transform.Find("Alcove reflected lamp light")){var t=new GameObject("Alcove reflected lamp light").transform;t.SetParent(h.transform,false);t.localPosition=new Vector3(147,8.4f,236.5f);var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.76f,.49f);l.intensity=4;l.range=8;l.shadows=LightShadows.None;}
  EditorUtility.SetDirty(h);EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return "Added optional H clue guidance and two standing oil lamps so the closed chest is visible.";
 }
}

