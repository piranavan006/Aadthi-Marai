#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
namespace AadthiMarai.Royal {
public static class RoyalQuietRedesign {
 const string Root="Assets/AadthiMaraiRoyalUI";
 const string Art=Root+"/Art/Quiet";
 static RoyalUI ui;
 static Color Ink=new Color(.13f,.12f,.095f), Bronze=new Color(.46f,.36f,.22f), Ivory=new Color(.9f,.85f,.73f);
 static Sprite leaf,wood,seal,shade,glow;
 static RectTransform R(string n,Transform p,float x,float y,float w,float h) {
  var g=new GameObject(n,typeof(RectTransform));g.transform.SetParent(p,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
 }
 static UnityEngine.UI.Image I(string n,Transform p,float x,float y,float w,float h,Color c,Sprite s=null){
  var r=R(n,p,x,y,w,h);var im=r.gameObject.AddComponent<UnityEngine.UI.Image>();im.raycastTarget=false;im.color=c;im.sprite=s;return im;
 }
 static void Rect(Component c,float x,float y,float w,float h){var r=(RectTransform)c.transform;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static Sprite Paint(string name,int w,int h,Func<int,int,Color> color) {
  string path=Art+"/"+name+".png";var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var pixels=new Color[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=color(x,y);t.SetPixels(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
  var import=(TextureImporter)AssetImporter.GetAtPath(path);import.textureType=TextureImporterType.Sprite;import.spriteImportMode=SpriteImportMode.Single;import.mipmapEnabled=false;import.alphaIsTransparency=true;import.maxTextureSize=2048;import.textureCompression=TextureImporterCompression.Uncompressed;import.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
 }
 static void Artwork() {
  leaf=Paint("MutedPalmLeaf",1024,1024,(x,y)=>{
   float distance=Mathf.Min(x-6-Mathf.PerlinNoise(y*.041f,7)*7,1015-x-Mathf.PerlinNoise(y*.045f,11)*7);
   distance=Mathf.Min(distance,Mathf.Min(y-5-Mathf.PerlinNoise(x*.043f,0)*6,1016-y-Mathf.PerlinNoise(x*.033f,3)*6));
   if(distance<0)return Color.clear;
   float fiber=(Mathf.PerlinNoise(x*.009f,y*1.7f)-.5f)*.017f;
   float aging=(Mathf.PerlinNoise(x*.006f,y*.008f)-.5f)*.044f;
   float edge=Mathf.Exp(-distance/17)*.16f;
   float seam=y%128<2?.035f:0;
   Color c=new Color(.73f+fiber+aging-edge-seam,.665f+fiber+aging-edge-seam,.53f+fiber+aging-edge-seam);
   int row=y%128;
   if((x-31)*(x-31)+(row-64)*(row-64)<18||(x-992)*(x-992)+(row-64)*(row-64)<18)c=new Color(.27f,.235f,.17f);
   return c;
  });
  wood=Paint("QuietWoodGrain",512,128,(x,y)=>{float n=(Mathf.PerlinNoise(x*.015f,y*.22f)-.5f)*.045f;return new Color(.98f+n,.97f+n,.94f+n);});
  seal=Paint("AbstractRoyalSeal",256,256,(x,y)=>{
   float dx=x-127.5f,dy=y-127.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
   bool rings=Mathf.Abs(r-108)<2||Mathf.Abs(r-98)<.8f;
   float diamond=Mathf.Abs(dx)+Mathf.Abs(dy);bool motif=Mathf.Abs(diamond-69)<2||Mathf.Abs(diamond-43)<1.5f;
   bool center=Mathf.Abs(dx)<3&&Mathf.Abs(dy)<3;
   return rings||motif||center?new Color(.67f,.54f,.34f,.8f):Color.clear;
  });
  shade=Paint("SoftVignette",256,144,(x,y)=>{float nx=(x-127.5f)/127.5f,ny=(y-71.5f)/71.5f;return new Color(.005f,.012f,.01f,Mathf.Clamp01(Mathf.Pow(nx*nx*.6f+ny*ny*.4f,1.7f))*.72f);});
  glow=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/OilLampGlow.png");
 }
 static Material Mat(string n,Color c,Texture2D texture=null,float metallic=0,float smooth=.15f) {
  var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=n;mat.SetColor("_BaseColor",c);mat.SetFloat("_Metallic",metallic);mat.SetFloat("_Smoothness",smooth);if(texture){mat.SetTexture("_BaseMap",texture);mat.mainTextureScale=new Vector2(1,2);}
  AssetDatabase.CreateAsset(mat,Art+"/"+n+".mat");return mat;
 }
 static GameObject Block(string n,PrimitiveType primitive,Transform p,Vector3 position,Vector3 scale,Material material) {
  var g=GameObject.CreatePrimitive(primitive);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=position;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;
  var collider=g.GetComponent<Collider>();if(collider)UnityEngine.Object.DestroyImmediate(collider);return g;
 }
 static void Temple() {
  if(GameObject.Find("RoyalTempleAtmosphere"))throw new Exception("Atmosphere already exists; edit it rather than rebuilding.");
  var root=new GameObject("RoyalTempleAtmosphere");
  var stoneSprite=Paint("WeatheredStone",512,512,(x,y)=>{
   float n=Mathf.PerlinNoise(x*.035f,y*.035f)*.13f+Mathf.PerlinNoise(x*.18f,y*.18f)*.025f;
   float vein=Mathf.Abs(Mathf.PerlinNoise(x*.009f,y*.019f)-.5f)<.014f?.045f:0;
   return new Color(.48f+n-vein,.51f+n-vein,.47f+n-vein);
  });
  var stone=Mat("TempleStone",new Color(.42f,.46f,.42f),stoneSprite.texture);
  var cut=Mat("TempleCutStone",new Color(.30f,.34f,.31f),stoneSprite.texture);
  var floor=Mat("TempleFloor",new Color(.20f,.24f,.22f),stoneSprite.texture,0,.25f);
  var bronze=Mat("LampBronze",new Color(.26f,.18f,.085f),null,.7f,.32f);
  var flame=Mat("LampFlame",new Color(1,.54f,.16f));flame.EnableKeyword("_EMISSION");flame.SetColor("_EmissionColor",new Color(2.6f,1.1f,.23f));EditorUtility.SetDirty(flame);
  for(int row=0;row<4;row++) {
   float z=1+row*6;
   for(int side=-1;side<=1;side+=2){
    float x=side*7.1f;var pillar=new GameObject("Pillar_"+row+"_"+side);pillar.transform.SetParent(root.transform,false);pillar.transform.localPosition=new Vector3(x,0,z);
    Block("Plinth",PrimitiveType.Cube,pillar.transform,new Vector3(0,.22f,0),new Vector3(2.1f,.44f,2.1f),cut);
    Block("SteppedFoot",PrimitiveType.Cube,pillar.transform,new Vector3(0,.53f,0),new Vector3(1.7f,.22f,1.7f),stone);
    Block("Column",PrimitiveType.Cube,pillar.transform,new Vector3(0,3.8f,0),new Vector3(1.22f,6.4f,1.22f),stone);
    Block("Capital",PrimitiveType.Cube,pillar.transform,new Vector3(0,7.12f,0),new Vector3(1.85f,.4f,1.85f),cut);
    Block("CapitalCrown",PrimitiveType.Cube,pillar.transform,new Vector3(0,7.43f,0),new Vector3(2.15f,.23f,2.1f),stone);
    for(int band=0;band<3;band++)Block("Collar"+band,PrimitiveType.Cube,pillar.transform,new Vector3(0,.85f+band*2.85f,0),new Vector3(1.36f,.12f,1.36f),cut);
    for(int flute=0;flute<3;flute++)Block("CarvedRecess"+flute,PrimitiveType.Cube,pillar.transform,new Vector3((flute-1)*.29f,3.75f,-.618f),new Vector3(.035f,4.6f,.012f),cut);
   }
   Block("StoneLintel"+row,PrimitiveType.Cube,root.transform,new Vector3(0,7.7f,z),new Vector3(16.5f,.45f,1.8f),cut);
  }
  for(int x=-4;x<=4;x++)for(int z=-2;z<12;z++)Block("FloorSlab",PrimitiveType.Cube,root.transform,new Vector3(x*2.25f,-.1f,z*2.25f),new Vector3(2.22f,.18f,2.22f),floor);
  Block("RearSanctumWall",PrimitiveType.Cube,root.transform,new Vector3(0,4.2f,27),new Vector3(18,8.5f,.5f),stone);
  Block("RearDoorRecess",PrimitiveType.Cube,root.transform,new Vector3(0,3.0f,26.65f),new Vector3(3.7f,6,.3f),cut);
  for(int side=-1;side<=1;side+=2) {
   float x=side*6.35f;var lamp=new GameObject(side<0?"LeftOilLamp":"RightOilLamp");lamp.transform.SetParent(root.transform,false);lamp.transform.localPosition=new Vector3(x,0,-1);
   Block("LampFoot",PrimitiveType.Cylinder,lamp.transform,new Vector3(0,.10f,0),new Vector3(.75f,.1f,.75f),bronze);
   Block("LampStem",PrimitiveType.Cylinder,lamp.transform,new Vector3(0,.65f,0),new Vector3(.095f,.55f,.095f),bronze);
   Block("OilBasin",PrimitiveType.Sphere,lamp.transform,new Vector3(0,1.26f,0),new Vector3(.7f,.12f,.7f),bronze);
   Block("Flame",PrimitiveType.Sphere,lamp.transform,new Vector3(0,1.45f,0),new Vector3(.065f,.26f,.065f),flame);
   var light=new GameObject("WarmLampLight",typeof(Light));light.transform.SetParent(lamp.transform,false);light.transform.localPosition=new Vector3(0,1.55f,-.08f);var l=light.GetComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.59f,.25f);l.intensity=11;l.range=9;l.shadows=LightShadows.Soft;
  }
  var camera=Camera.main;camera.cullingMask=~0;camera.transform.position=new Vector3(0,3.5f,-12);camera.transform.LookAt(new Vector3(0,3.15f,10));camera.fieldOfView=46;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.012f,.025f,.021f);camera.farClipPlane=70;camera.allowHDR=true;
  var data=camera.GetComponent<UniversalAdditionalCameraData>();if(!data)data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
  var volumeObject=new GameObject("TempleAtmosphereVolume",typeof(Volume));volumeObject.transform.SetParent(root.transform,false);var volume=volumeObject.GetComponent<Volume>();volume.isGlobal=true;volume.priority=5;
  var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="QuietTempleAtmosphere";AssetDatabase.CreateAsset(profile,Art+"/QuietTempleAtmosphere.asset");
  var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.28f);bloom.threshold.Override(1.2f);bloom.scatter.Override(.55f);AssetDatabase.AddObjectToAsset(bloom,profile);
  var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.25f);vignette.smoothness.Override(.75f);AssetDatabase.AddObjectToAsset(vignette,profile);
  volume.sharedProfile=profile;
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.15f,.20f,.175f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.023f,.039f,.032f);RenderSettings.fogStartDistance=9;RenderSettings.fogEndDistance=42;
  var key=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);if(key){key.intensity=.32f;key.color=new Color(.52f,.65f,.59f);key.transform.rotation=Quaternion.Euler(48,-24,0);key.shadows=LightShadows.Soft;}
  PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/QuietTempleAtmosphere.prefab");
 }
 static void Button(UnityEngine.UI.Button b) {
  var r=(RectTransform)b.transform;float w=r.sizeDelta.x,h=r.sizeDelta.y;
  var rim=b.GetComponent<UnityEngine.UI.Image>();rim.sprite=wood;rim.color=Bronze;
  foreach(var im in b.GetComponentsInChildren<UnityEngine.UI.Image>(true)){
   if(im.name=="WoodInset"){im.sprite=wood;im.color=new Color(.12f,.105f,.077f);((RectTransform)im.transform).sizeDelta=new Vector2(w-2.5f,h-2.5f);}
   if(im.name=="UpperEngraving"||im.name=="LowerEngraving")im.gameObject.SetActive(false);
  }
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)) {
   if(t.name=="LeftRivet"||t.name=="RightRivet"){t.gameObject.SetActive(false);continue;}
   t.color=Ivory;var tr=t.rectTransform;tr.sizeDelta=new Vector2(w-32,h-9);tr.anchoredPosition=Vector2.zero;t.fontSize=22;
  }
  var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.92f,.77f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.74f,.63f,.43f);colors.fadeDuration=.16f;b.colors=colors;
 }
 static void Manuscript() {
  var manuscript=ui.Find<RectTransform>("Manuscript");Rect(manuscript,0,-15,1100,920);
  var paper=ui.Find<UnityEngine.UI.Image>("PalmLeafManuscript");paper.sprite=leaf;paper.color=Color.white;Rect(paper,0,0,1080,884);
  var shadow=ui.Find<UnityEngine.UI.Image>("ManuscriptShadow");shadow.sprite=leaf;shadow.color=new Color(0,0,0,.34f);Rect(shadow,9,-12,1110,906);
  foreach(var n in new[]{"TopWoodBinding","BottomWoodBinding"})ui.Find<RectTransform>(n).gameObject.SetActive(false);
  foreach(var t in manuscript.GetComponentsInChildren<RectTransform>(true))if(t.name.StartsWith("BindingThread")){Rect(t,t.name.EndsWith("-1")?-506:506,0,1.6f,861);t.GetComponent<UnityEngine.UI.Image>().color=new Color(.3f,.24f,.15f,.5f);}
  for(int side=-1;side<=1;side+=2)for(int top=-1;top<=1;top+=2) {
   I("BronzeCornerH",manuscript,side*475,top*417,38,1.2f,new Color(.45f,.34f,.18f,.55f));
   I("BronzeCornerV",manuscript,side*494,top*398,1.2f,38,new Color(.45f,.34f,.18f,.55f));
  }
  var chapter=ui.Find<TMP_Text>("L_chapter");chapter.fontSize=15;chapter.color=new Color(.34f,.285f,.19f);Rect(chapter,0,391,880,28);
  // A small abstract engraving, not an official game logo.
  I("ManuscriptEngraving",manuscript,0,313,38,38,new Color(.5f,.38f,.2f,.6f),seal);
  ui.Find<TMP_Text>("L_logo").gameObject.SetActive(false);ui.Find<TMP_Text>("L_artNote").gameObject.SetActive(false);
  var en=ui.Find<TMP_Text>("TitlePlaceholderEnglish");en.fontSize=61;en.characterSpacing=3;Rect(en,0,214,950,96);
  var ta=ui.Find<TMP_Text>("TitlePlaceholderTamil");ta.fontSize=50;Rect(ta,0,125,880,88);
  var sub=ui.Find<TMP_Text>("Subtitle");sub.fontSize=19;sub.characterSpacing=4;sub.color=new Color(.33f,.28f,.19f);Rect(sub,0,53,800,42);
  int index=0;foreach(var n in new[]{"PlayButton","HomeGuideButton","SettingsButton","ExitButton"}){var b=ui.Find<UnityEngine.UI.Button>(n);Rect(b,0,-52-index*80,428,62);index++;}
 }
 public static string Apply() {
  if(Application.isPlaying)throw new Exception("Stop Play Mode first.");
  if(GameObject.Find("RoyalTempleAtmosphere"))throw new Exception("Quiet redesign already applied; existing scene preserved.");
  ui=UnityEngine.Object.FindFirstObjectByType<RoyalUI>();if(!ui)throw new Exception("Royal UI not found.");
  Directory.CreateDirectory(Art);AssetDatabase.Refresh();
  Artwork();
  var retired=R("RetiredDecorations",ui.transform,0,0,1,1);retired.gameObject.SetActive(false);
  foreach(var n in new[]{"LeftSnakeGuardian","RightSnakeGuardian","RoyalFlag_FictionalTiger_Placeholder"}){var t=ui.Find<RectTransform>(n);if(t){t.SetParent(retired,true);t.gameObject.SetActive(false);}}
  var atmosphere=ui.Find<RectTransform>("Atmosphere");
  foreach(var im in atmosphere.GetComponentsInChildren<UnityEngine.UI.Image>(true))if(!im.name.StartsWith("Dust"))im.gameObject.SetActive(false);
  foreach(var im in atmosphere.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(t=>t.name.StartsWith("Dust"))) {im.color=new Color(.74f,.65f,.42f,.13f);if(int.Parse(im.name.Substring(4))%2==0)im.gameObject.SetActive(false);}
  // Smooth optical haze and edge shading are separate overlays, not flattened interface art.
  for(int side=-1;side<=1;side+=2)I("SoftLampHaze",atmosphere,side*770,-160,380,460,new Color(.75f,.5f,.24f,.11f),glow);
  var v=I("CinematicEdgeShade",atmosphere,0,0,1920,1080,Color.white,shade);v.transform.SetAsLastSibling();
  Temple();
  foreach(var im in ui.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
   if(im.sprite&&im.sprite.name=="PalmLeaf_ProceduralPlaceholder"){im.sprite=leaf;im.color=Color.white;}
   if(im.sprite&&im.sprite.name=="CarvedWood_ProceduralPlaceholder"){im.sprite=wood;}
  }
  foreach(var t in ui.GetComponentsInChildren<TMP_Text>(true))t.color=Ink;
  Manuscript();
  foreach(var b in ui.GetComponentsInChildren<UnityEngine.UI.Button>(true))Button(b);
  foreach(var t in new[]{ui.profile,ui.characters,ui.guide,ui.settings})foreach(var text in t.GetComponentsInChildren<TMP_Text>(true))if(text.name=="L_identity"||text.name=="L_explorer"||text.name=="L_kingGuide"||text.name=="L_settings"){text.fontSize=29;text.characterSpacing=.5f;}
  ui.error.color=new Color(.40f,.10f,.07f);
  foreach(var input in new[]{ui.nickname,ui.age}){
   input.GetComponent<UnityEngine.UI.Image>().color=Bronze;
   var leafImage=input.transform.Find("InputLeaf").GetComponent<UnityEngine.UI.Image>();leafImage.sprite=leaf;leafImage.color=new Color(.88f,.86f,.78f);
   input.textComponent.color=Ink;input.placeholder.color=new Color(.34f,.31f,.23f);input.caretColor=Ink;
  }
  foreach(var dropdown in new[]{ui.profileLanguage,ui.settingsLanguage,ui.hudLanguage}) {
   dropdown.GetComponent<UnityEngine.UI.Image>().color=new Color(.16f,.145f,.11f);dropdown.captionText.color=Ivory;
   dropdown.itemText.color=Ivory;var bg=dropdown.template.GetComponent<UnityEngine.UI.Image>();bg.color=new Color(.17f,.16f,.12f);
   var item=dropdown.template.GetComponentInChildren<UnityEngine.UI.Toggle>(true);item.GetComponent<UnityEngine.UI.Image>().color=new Color(.24f,.22f,.16f);
   var arrow=dropdown.transform.Find("Arrow").GetComponent<TMP_Text>();arrow.color=Ivory;
  }
  foreach(var slider in new[]{ui.master,ui.music,ui.effects}){
   slider.transform.Find("Track").GetComponent<UnityEngine.UI.Image>().color=new Color(.29f,.26f,.18f,.6f);
   slider.fillRect.GetComponent<UnityEngine.UI.Image>().color=Bronze;
   slider.handleRect.GetComponent<UnityEngine.UI.Image>().color=new Color(.50f,.39f,.22f);
  }
  foreach(var n in new[]{"MaleCard","FemaleCard"}) {
   var card=ui.Find<UnityEngine.UI.Image>(n);card.color=Bronze;var inset=card.transform.Find("StoneInset").GetComponent<UnityEngine.UI.Image>();inset.sprite=leaf;inset.color=new Color(.88f,.88f,.83f);
  }
  foreach(var row in ui.guide.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i.name.StartsWith("Control_"))){row.sprite=leaf;row.color=new Color(.92f,.93f,.89f);}
  var hudImage=ui.Find<UnityEngine.UI.Image>("HudLeaf");hudImage.sprite=leaf;hudImage.color=new Color(.80f,.83f,.77f,.94f);
  var sealImage=I("QuietRoyalSeal",ui.transform,0,0,72,72,Color.white,seal);var sealRect=(RectTransform)sealImage.transform;sealRect.anchorMin=sealRect.anchorMax=sealRect.pivot=new Vector2(1,1);sealRect.anchoredPosition=new Vector2(-58,-46);
  // Remove any old orphaned procedural-text images; each shaping component recreates only its own transient overlay.
  foreach(var image in ui.GetComponentsInChildren<UnityEngine.UI.RawImage>(true).Where(i=>i.name=="IndicShaping"&&i.texture==null).ToArray())UnityEngine.Object.DestroyImmediate(image.gameObject);
  ui.language=0;ui.home.SetActive(true);foreach(var p in new[]{ui.profile,ui.characters,ui.guide,ui.settings,ui.hud,ui.demo,ui.Find<RectTransform>("Exit").gameObject})p.SetActive(false);
  PrefabUtility.SaveAsPrefabAsset(ui.gameObject,Root+"/Prefabs/RoyalUIRoot.prefab");
  PrefabUtility.SaveAsPrefabAsset(ui.Find<UnityEngine.UI.Button>("PlayButton").gameObject,Root+"/Prefabs/RoyalButton.prefab");
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  return "Updated existing UI with quiet manuscript, separate geometric seal and editable 3D temple atmosphere.";
 }
}
}
#endif
