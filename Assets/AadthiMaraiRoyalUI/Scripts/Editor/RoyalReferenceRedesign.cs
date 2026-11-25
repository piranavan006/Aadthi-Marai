#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
namespace AadthiMarai.Royal {
public static class RoyalReferenceRedesign {
 const string Root="Assets/AadthiMaraiRoyalUI";
 const string Art=Root+"/Art/Reference";
 static RoyalUI ui;static Sprite background,logo,paper,button,red;
 static Color Gold=new Color(.94f,.70f,.29f),Ivory=new Color(1,.91f,.65f),Ink=new Color(.13f,.075f,.028f);
 static RectTransform R(string n,Transform p,float x,float y,float w,float h){var g=new GameObject(n,typeof(RectTransform));g.transform.SetParent(p,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;}
 static void Set(Component c,float x,float y,float w,float h){var r=(RectTransform)c.transform;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static UnityEngine.UI.Image I(string n,Transform p,float x,float y,float w,float h,Color c,Sprite s=null){var r=R(n,p,x,y,w,h);var i=r.gameObject.AddComponent<UnityEngine.UI.Image>();i.sprite=s;i.color=c;i.raycastTarget=false;return i;}
 static TMP_Text Text(string n,Transform p,string value,float x,float y,float w,float h,float size,Color c){var r=R(n,p,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=ui.font;t.fontStyle=FontStyles.Bold;t.fontSize=size;t.text=value;t.color=c;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;t.gameObject.AddComponent<RoyalIndicText>();return t;}
 static Sprite Import(string n,bool trim=true){
  string path=Art+"/"+n+".png";var temp=new Texture2D(2,2);ImageConversion.LoadImage(temp,File.ReadAllBytes(path));var pixels=temp.GetPixels32();int w=temp.width,h=temp.height,x0=0,y0=0,x1=w-1,y1=h-1;
  if(trim){x0=w;y0=h;x1=0;y1=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a>12){x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x);y0=Mathf.Min(y0,y);y1=Mathf.Max(y1,y);}}
  UnityEngine.Object.DestroyImmediate(temp);
  var import=(TextureImporter)AssetImporter.GetAtPath(path);import.textureType=TextureImporterType.Sprite;import.alphaIsTransparency=true;import.mipmapEnabled=false;import.maxTextureSize=4096;import.textureCompression=TextureImporterCompression.Uncompressed;
  if(trim){
   import.spriteImportMode=SpriteImportMode.Multiple;
#pragma warning disable 618
   import.spritesheet=new[]{new SpriteMetaData{name=n,rect=new Rect(x0,y0,x1-x0+1,y1-y0+1),pivot=new Vector2(.5f,.5f),alignment=9}};
#pragma warning restore 618
  }else import.spriteImportMode=SpriteImportMode.Single;
  import.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
 }
 static Sprite Painted(string n,int w,int h,Func<float,float,Color> draw){
  var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var p=new Color[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)p[y*w+x]=draw(x/(float)(w-1),y/(float)(h-1));t.SetPixels(p);t.Apply();File.WriteAllBytes(Art+"/"+n+".png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(Art+"/"+n+".png");return Import(n,false);
 }
 static void Label(TMP_Text t,float size,Color c){t.fontStyle|=FontStyles.Bold;t.fontSize=size;t.color=c;t.characterSpacing=0;}
 static void Rebutton(UnityEngine.UI.Button b,float x,float y,float w,float h,bool primary=false){
  Set(b,x,y,w,h);var image=b.GetComponent<UnityEngine.UI.Image>();image.sprite=button;image.color=Color.white;image.raycastTarget=true;
  foreach(var old in b.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i!=image))old.gameObject.SetActive(false);
  if(primary){var fill=I("ReferenceRedInset",b.transform,0,0,w*.79f,h*.64f,Color.white,red);fill.transform.SetAsFirstSibling();}
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){
   if(t.name=="LeftRivet"||t.name=="RightRivet")continue;
   t.gameObject.SetActive(true);Label(t,h>95?36:29,Ivory);Set(t,0,0,w-85,h-15);
  }
  var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1,.95f,.78f);c.selectedColor=c.highlightedColor;c.pressedColor=new Color(.78f,.6f,.32f);c.fadeDuration=.13f;b.colors=c;
 }
 static void Frame(Transform p){
  Color gold=new Color(.85f,.61f,.22f,.95f);
  I("FrameTop",p,0,529,1900,2,gold);I("FrameBottom",p,0,-529,1900,2,gold);I("FrameLeft",p,-949,0,2,1058,gold);I("FrameRight",p,949,0,2,1058,gold);
  var corner=Painted("FrameCorner",128,128,(x,y)=>{float a=x*128,b=y*128;bool line=a>112&&b>24||b>112&&a>24;float r=Mathf.Sqrt((a-94)*(a-94)+(b-94)*(b-94));bool curl=Mathf.Abs(r-16)<2.3f&&a<111&&b<111;return line||curl?Color.white:Color.clear;});
  int k=0;foreach(var pos in new[]{new Vector2(925,505),new Vector2(-925,505),new Vector2(-925,-505),new Vector2(925,-505)}){var i=I("FrameCorner"+k,p,pos.x,pos.y,49,49,gold,corner);i.transform.localEulerAngles=new Vector3(0,0,k*90);k++;}
 }
 static void Icon(UnityEngine.UI.Button b,int kind){
  var s=Painted("MenuIcon"+kind,96,96,(x,y)=>{
   float dx=x-.5f,dy=y-.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
   bool mark=false;
   if(kind==0)mark=x>.30f&&x<.77f&&Mathf.Abs(dy)<(.77f-x)*.8f;
   if(kind==1)mark=(Mathf.Abs(Mathf.Abs(dx)-.31f)<.025f&&Mathf.Abs(dy)<.25f)||(Mathf.Abs(dy-.25f)<.025f&&Mathf.Abs(dx)<.31f)||(Mathf.Abs(dy+.25f)<.025f&&Mathf.Abs(dx)<.31f)||(Mathf.Abs(dx)<.018f&&Mathf.Abs(dy)<.25f)||((Mathf.Abs(dy-.09f)<.012f||Mathf.Abs(dy+.07f)<.012f)&&Mathf.Abs(dx)>.08f&&Mathf.Abs(dx)<.25f);
   if(kind==2){float a=Mathf.Atan2(dy,dx);mark=r>.14f&&r<.29f||(r>.24f&&r<.37f&&Mathf.Cos(a*8)>.4f);}
   if(kind==3)mark=(Mathf.Abs(r-.28f)<.035f&&!(dy>.15f&&Mathf.Abs(dx)<.15f))||(Mathf.Abs(dx)<.035f&&y>.53f&&y<.90f);
   return mark?Color.white:Color.clear;
  });
  I("ReferenceMenuIcon",b.transform,-205,0,55,55,Gold,s);
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.name.StartsWith("L_")))Set(t,35,0,440,80);
 }
 public static string Apply(){
  if(Application.isPlaying)throw new Exception("Stop Play Mode first.");
  ui=UnityEngine.Object.FindFirstObjectByType<RoyalUI>();if(!ui)throw new Exception("Royal UI missing.");
  if(ui.transform.Find("ReferenceBrandLogo"))throw new Exception("Reference redesign already applied; existing work preserved.");
  background=Import("Background",false);logo=Import("Logo");paper=Import("Panel");button=Import("Button");
  red=Painted("CrimsonButtonInset",512,80,(x,y)=>{
   float edge=Mathf.Min(x,1-x);if(edge<Mathf.Abs(y-.5f)*.065f)return Color.clear;float shine=Mathf.Exp(-Mathf.Pow((y-.67f)/.14f,2))*.12f;return new Color(.35f+shine,.012f+shine*.2f,.009f, .90f);
  });
  var temple=GameObject.Find("RoyalTempleAtmosphere");if(temple)temple.SetActive(false);
  Camera.main.cullingMask=0;Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing=false;
  var atmosphere=ui.Find<RectTransform>("Atmosphere");foreach(Transform child in atmosphere)if(!child.name.StartsWith("Dust"))child.gameObject.SetActive(false);
  var bg=I("ReferenceJungleBackground",atmosphere,0,0,1920,1080,Color.white,background);bg.transform.SetAsFirstSibling();
  foreach(var dust in atmosphere.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i.name.StartsWith("Dust")))dust.color=new Color(.95f,.75f,.35f,.10f);
  var frame=R("ReferenceGoldFrame",ui.transform,0,0,1920,1080);frame.SetSiblingIndex(atmosphere.GetSiblingIndex()+1);Frame(frame);
  foreach(var t in ui.GetComponentsInChildren<TMP_Text>(true)){
   if(t.name=="L_artNote"||t.name=="L_logo"||t.name=="L_chapter"||t.name=="TitlePlaceholderEnglish"||t.name=="TitlePlaceholderTamil"||t.name=="Subtitle"){t.gameObject.SetActive(false);continue;}
   if(t.name=="LeftRivet"||t.name=="RightRivet"||t.name=="Arrow")continue;
   Label(t,Mathf.Round(t.fontSize*1.12f),Ink);
  }
  foreach(var n in new[]{"QuietRoyalSeal","ManuscriptEngraving"}){var t=ui.Find<RectTransform>(n);if(t){t.name="Retired_"+n;t.gameObject.SetActive(false);}}
  var manuscript=ui.Find<RectTransform>("Manuscript");foreach(Transform child in manuscript)child.gameObject.SetActive(false);Set(manuscript,0,-90,1290,780);
  var main=ui.Find<UnityEngine.UI.Image>("PalmLeafManuscript");main.gameObject.SetActive(true);main.sprite=paper;main.color=Color.white;Set(main,0,0,1290,780);
  var shadow=ui.Find<UnityEngine.UI.Image>("ManuscriptShadow");shadow.gameObject.SetActive(true);shadow.sprite=paper;shadow.color=new Color(0,0,0,.55f);Set(shadow,8,-13,1310,798);shadow.transform.SetAsFirstSibling();
  foreach(var page in new[]{ui.home,ui.profile,ui.characters,ui.guide,ui.settings}){Set(page.transform,0,0,1280,780);foreach(var im in page.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i.name=="HeadingLine")){im.color=new Color(.47f,.25f,.07f,.65f);Set(im,0,130,930,2);}}
  var brand=I("ReferenceBrandLogo",ui.transform,0,325,645,315,Color.white,logo);brand.transform.SetSiblingIndex(ui.home.transform.GetSiblingIndex());
  var caption=Text("ReferenceBrandSubtitle",ui.transform,"THE HIDDEN LEGACY",0,137,850,42,27,Gold);caption.characterSpacing=5;caption.transform.SetSiblingIndex(brand.transform.GetSiblingIndex()+1);
  var style=ui.gameObject.AddComponent<ReferenceUIStyle>();style.ui=ui;style.logo=(RectTransform)brand.transform;style.subtitle=caption.rectTransform;
  int index=0;foreach(var name in new[]{"PlayButton","HomeGuideButton","SettingsButton","ExitButton"}){
   var b=ui.Find<UnityEngine.UI.Button>(name);Rebutton(b,0,18-index*134,650,112,index==0);Icon(b,index);index++;
  }
  // Profile keeps the existing local-only nickname/age/Player-ID flow.
  var profile=ui.profile.transform;var heading=ui.Find<TMP_Text>("L_identity");Label(heading,38,Ink);Set(heading,0,183,1100,76);
  Set(ui.profileId,-205,91,510,49);Label(ui.profileId,25,Ink);Set(ui.profileLanguage,320,91,265,55);
  var nickname=profile.Find("L_nickname").GetComponent<TMP_Text>();Label(nickname,29,Ink);Set(nickname,0,20,840,62);
  Set(ui.nickname,0,-45,820,66);var nickArea=ui.nickname.textViewport;nickArea.sizeDelta=new Vector2(770,58);ui.nickname.textComponent.rectTransform.sizeDelta=new Vector2(760,56);
  var age=profile.Find("L_age").GetComponent<TMP_Text>();Label(age,29,Ink);Set(age,0,-111,840,58);Set(ui.age,0,-174,820,66);ui.age.textViewport.sizeDelta=new Vector2(770,58);ui.age.textComponent.rectTransform.sizeDelta=new Vector2(760,56);
  Set(ui.error,0,-238,930,60);Label(ui.error,24,new Color(.46f,.04f,.02f));
  var privacy=profile.Find("L_privacy").GetComponent<TMP_Text>();Set(privacy,0,-298,990,54);Label(privacy,21,Ink);
  Rebutton(ui.Find<UnityEngine.UI.Button>("ProfileBack"),-340,-395,320,78);
  Rebutton(ui.Find<UnityEngine.UI.Button>("ProfileContinue"),285,-395,430,86,true);
  foreach(var input in new[]{ui.nickname,ui.age}){
   input.GetComponent<UnityEngine.UI.Image>().sprite=button;input.GetComponent<UnityEngine.UI.Image>().color=Color.white;
   input.transform.Find("InputLeaf").gameObject.SetActive(false);input.textComponent.color=Ivory;input.textComponent.fontStyle=FontStyles.Bold;input.textComponent.fontSize=31;input.placeholder.color=new Color(.79f,.68f,.46f);input.caretColor=Ivory;
  }
  foreach(var dropdown in new[]{ui.profileLanguage,ui.settingsLanguage,ui.hudLanguage}){
   dropdown.GetComponent<UnityEngine.UI.Image>().sprite=button;dropdown.GetComponent<UnityEngine.UI.Image>().color=Color.white;dropdown.captionText.color=Ivory;dropdown.captionText.fontStyle=FontStyles.Bold;dropdown.captionText.fontSize=25;
   dropdown.itemText.color=Ivory;dropdown.itemText.fontStyle=FontStyles.Bold;dropdown.itemText.fontSize=25;dropdown.template.GetComponent<UnityEngine.UI.Image>().color=new Color(.10f,.065f,.025f);
   dropdown.transform.Find("Arrow").GetComponent<TMP_Text>().color=Gold;
  }
  var cp=ui.characters.transform;heading=cp.Find("L_explorer").GetComponent<TMP_Text>();Label(heading,40,Ink);Set(heading,0,183,1050,75);
  foreach(var n in new[]{"MaleCard","FemaleCard"}){
   var card=ui.Find<UnityEngine.UI.Image>(n);Set(card,n=="MaleCard"?-245:245,-100,430,410);
   var inset=card.transform.Find("StoneInset").GetComponent<UnityEngine.UI.Image>();inset.sprite=paper;inset.color=new Color(.85f,.78f,.60f);Set(inset,0,0,426,406);
   var title=card.GetComponentsInChildren<TMP_Text>(true).First(t=>t.name=="L_male"||t.name=="L_female");Label(title,32,Ink);Set(title,0,155,390,52);
   var warn=card.transform.Find("L_missingCharacter").GetComponent<TMP_Text>();Set(warn,0,-98,380,64);Label(warn,21,Ink);
   Rebutton(card.GetComponentInChildren<UnityEngine.UI.Button>(true),0,-166,365,70);
  }
  Set(ui.selectionMessage,0,-334,1000,48);Label(ui.selectionMessage,24,Ink);
  Rebutton(ui.Find<UnityEngine.UI.Button>("CharacterBack"),-340,-415,320,78);Rebutton(ui.Find<UnityEngine.UI.Button>("CharacterConfirm"),285,-415,430,82,true);
  var gp=ui.guide.transform;heading=gp.Find("L_kingGuide").GetComponent<TMP_Text>();Label(heading,35,Ink);Set(heading,0,183,1100,75);
  var sr=ui.guide.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);Set(sr,0,-70,980,360);Set(sr.viewport,0,0,960,360);var bar=sr.verticalScrollbar;Set(bar,485,0,8,360);
  foreach(var row in sr.content.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i.name.StartsWith("Control_"))){row.sprite=paper;row.color=new Color(.93f,.88f,.73f);}
  Set(ui.guideNote,0,-300,1020,65);Label(ui.guideNote,22,Ink);
  Rebutton(ui.Find<UnityEngine.UI.Button>("GuideBack"),-340,-405,320,78);Rebutton(ui.Find<UnityEngine.UI.Button>("GuideContinue"),285,-405,430,82,true);
  var sp=ui.settings.transform;heading=sp.Find("L_settings").GetComponent<TMP_Text>();Label(heading,40,Ink);Set(heading,0,183,1050,75);
  var language=sp.Find("L_language").GetComponent<TMP_Text>();Set(language,-245,75,400,55);Label(language,32,Ink);Set(ui.settingsLanguage,245,75,350,60);
  Set(ui.master.transform.parent,0,-25,860,90);Set(ui.music.transform.parent,0,-145,860,90);Set(ui.effects.transform.parent,0,-265,860,90);
  foreach(var slider in new[]{ui.master,ui.music,ui.effects}){slider.fillRect.GetComponent<UnityEngine.UI.Image>().color=Gold;slider.handleRect.GetComponent<UnityEngine.UI.Image>().color=new Color(.67f,.40f,.12f);}
  var note=sp.Find("L_settingsNote").GetComponent<TMP_Text>();Set(note,0,-342,1020,55);Label(note,23,Ink);Rebutton(ui.Find<UnityEngine.UI.Button>("SettingsBack"),0,-420,390,80);
  // Keep the existing HUD small and unobtrusive.
  ui.Find<UnityEngine.UI.Image>("HudLeaf").sprite=paper;ui.Find<UnityEngine.UI.Image>("HudLeaf").color=new Color(.94f,.86f,.66f,.96f);
  ui.hudName.fontStyle=FontStyles.Bold;ui.hudName.fontSize=29;ui.hudName.color=Ink;ui.hudId.color=Ink;ui.hudId.fontSize=20;
  var preview=ui.Find<UnityEngine.UI.Image>("PreviewLeaf");preview.sprite=paper;preview.color=Color.white;Set(preview,0,-80,1240,700);
  Rebutton(ui.Find<UnityEngine.UI.Button>("ReturnHome"),0,-300,500,86,true);
  var ex=ui.Find<RectTransform>("Exit");var exitLeaf=ui.Find<UnityEngine.UI.Image>("ExitLeaf");exitLeaf.sprite=paper;exitLeaf.color=Color.white;Set(exitLeaf,0,0,1140,680);
  Rebutton(ui.Find<UnityEngine.UI.Button>("CancelExit"),-240,-230,390,85);Rebutton(ui.Find<UnityEngine.UI.Button>("ConfirmExit"),240,-230,390,85,true);
  var steps=R("ReferenceProgress",ui.transform,0,-510,900,44);style.progress=steps;
  I("ProgressLine",steps,0,12,660,2,new Color(.72f,.52f,.19f,.6f));
  for(int step=0;step<3;step++)Text("Step"+step,steps,(step+1).ToString(),(step-1)*300,0,280,44,22,Gold);
  ui.home.SetActive(true);foreach(var p in new[]{ui.profile,ui.characters,ui.guide,ui.settings,ui.hud,ui.demo,ex.gameObject})p.SetActive(false);
  style.ApplyScreen();
  PrefabUtility.SaveAsPrefabAsset(ui.gameObject,Root+"/Prefabs/RoyalUIRoot.prefab");PrefabUtility.SaveAsPrefabAsset(ui.Find<UnityEngine.UI.Button>("PlayButton").gameObject,Root+"/Prefabs/RoyalButton.prefab");
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  return "Applied reference jungle/logo/parchment/button art to the existing UI; bold larger text and local-only navigation retained.";
 }
}
}
#endif
