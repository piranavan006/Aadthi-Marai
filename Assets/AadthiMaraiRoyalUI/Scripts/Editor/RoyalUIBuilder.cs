#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace AadthiMarai.Royal {
public static class RoyalUIBuilder {
 const string Root="Assets/AadthiMaraiRoyalUI";
 static RoyalUI ui; static TMP_FontAsset font;
 static Color gold=new Color(.80f,.61f,.30f), ink=new Color(.18f,.105f,.045f), pale=new Color(.94f,.82f,.56f);
 static Sprite palm,wood,serpent,banner,temple,portrait,glow;
 static RectTransform Rect(string n,Transform parent,float x,float y,float w,float h) {
  var g=new GameObject(n,typeof(RectTransform));g.transform.SetParent(parent,false);
  var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
 }
 static UnityEngine.UI.Image Img(string n,Transform p,float x,float y,float w,float h,Color c,Sprite sprite=null) {
  var r=Rect(n,p,x,y,w,h);var im=r.gameObject.AddComponent<UnityEngine.UI.Image>();im.color=c;im.sprite=sprite;im.raycastTarget=false;return im;
 }
 static TMP_Text Txt(string n,Transform p,string value,float x,float y,float w,float h,float size,Color c,bool center=true) {
  var r=Rect(n,p,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=c;t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Ellipsis;t.gameObject.AddComponent<RoyalIndicText>();return t;
 }
 static TMP_Text L(string key,Transform p,float x,float y,float w,float h,float size=26, bool center=true) {return Txt("L_"+key,p,ui.T(key),x,y,w,h,size,ink,center);}
 static UnityEngine.UI.Button Btn(string n,string key,Transform p,float x,float y,float w=350,float h=66) {
  var rim=Img(n,p,x,y,w,h,gold,wood);rim.raycastTarget=true;
  Img("WoodInset",rim.transform,0,0,w-5,h-5,new Color(.24f,.16f,.075f),wood);
  Img("UpperEngraving",rim.transform,0,h/2-9,w-34,1,gold);
  Img("LowerEngraving",rim.transform,0,-h/2+9,w-34,1,new Color(.48f,.33f,.13f));
  Txt("LeftRivet",rim.transform,"*",-w/2+22,0,26,30,14,gold);
  Txt("RightRivet",rim.transform,"*",w/2-22,0,26,30,14,gold);
  var t=L(key,rim.transform,0,0,w-70,h-14,24);t.color=pale;
  var b=rim.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=rim;var cs=b.colors;cs.highlightedColor=new Color(1,.86f,.57f);cs.pressedColor=new Color(.7f,.52f,.23f);cs.selectedColor=cs.highlightedColor;cs.fadeDuration=.12f;b.colors=cs;rim.gameObject.AddComponent<RoyalHover>();
  return b;
 }
 static TMP_InputField Input(string n,string placeholder,Transform p,float y,bool number=false) {
  var frame=Img(n,p,0,y,850,64,new Color(.38f,.26f,.115f),wood);frame.raycastTarget=true;
  Img("InputLeaf",frame.transform,0,0,844,58,new Color(.87f,.73f,.47f),palm);
  var viewport=Rect("TextArea",frame.transform,0,0,800,54);viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
  var text=Txt("InputText",viewport,"",0,0,790,52,28,ink,false);text.richText=false;
  var hint=L(placeholder,viewport,0,0,790,52,26,false);hint.color=new Color(.38f,.29f,.18f);
  var input=frame.gameObject.AddComponent<TMP_InputField>();input.textViewport=viewport;input.textComponent=(TextMeshProUGUI)text;input.placeholder=hint;input.characterLimit=number?3:24;input.contentType=number?TMP_InputField.ContentType.IntegerNumber:TMP_InputField.ContentType.Standard;input.lineType=TMP_InputField.LineType.SingleLine;input.selectionColor=new Color(.6f,.4f,.1f,.35f);return input;
 }
 static TMP_Dropdown Dropdown(string n,Transform p,float x,float y,float w=260) {
  var im=Img(n,p,x,y,w,54,new Color(.28f,.19f,.095f),wood);im.raycastTarget=true;
  var caption=Txt("Caption",im.transform,"English", -12,0,w-48,48,24,pale);Txt("Arrow",im.transform,"v",w/2-22,0,30,40,25,gold);
  var d=im.gameObject.AddComponent<TMP_Dropdown>();d.targetGraphic=im;d.captionText=(TextMeshProUGUI)caption;
  var template=Rect("Template",im.transform,0,-118,w,168);template.anchorMin=template.anchorMax=new Vector2(.5f,0);template.pivot=new Vector2(.5f,1);template.anchoredPosition=new Vector2(0,-4);
  var bg=template.gameObject.AddComponent<UnityEngine.UI.Image>();bg.color=new Color(.24f,.17f,.08f);
  var sr=template.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();sr.horizontal=false;
  var vp=Rect("Viewport",template,0,0,w,168);vp.anchorMin=Vector2.zero;vp.anchorMax=Vector2.one;vp.offsetMin=vp.offsetMax=Vector2.zero;vp.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
  var content=Rect("Content",vp,0,0,w,168);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(0,56);
  var item=Img("Item",content,0,0,w,56,new Color(.38f,.27f,.12f));var ir=(RectTransform)item.transform;ir.anchorMin=new Vector2(0,.5f);ir.anchorMax=new Vector2(1,.5f);ir.sizeDelta=new Vector2(0,56);item.raycastTarget=true;
  var toggle=item.gameObject.AddComponent<UnityEngine.UI.Toggle>();toggle.targetGraphic=item;
  var mark=Img("Check",item.transform,-w/2+17,0,7,7,gold);toggle.graphic=mark;
  var itemText=Txt("ItemLabel",item.transform,"English",8,0,w-44,52,23,pale);
  d.template=template;d.itemText=(TextMeshProUGUI)itemText;d.options=new System.Collections.Generic.List<TMP_Dropdown.OptionData>{new TMP_Dropdown.OptionData("English"),new TMP_Dropdown.OptionData("தமிழ் (Tamil)"),new TMP_Dropdown.OptionData("සිංහල (Sinhala)")};
  sr.viewport=vp;sr.content=content;template.gameObject.SetActive(false);d.RefreshShownValue();return d;
 }
 static UnityEngine.UI.Slider Slider(string n,string key,Transform p,float y,float value) {
  var row=Rect(n+"Row",p,0,y,860,90);L(key,row,-245,16,365,42,27,false);Txt("Value",row,Mathf.RoundToInt(value*100)+"%",390,16,90,42,24,ink);
  var r=Rect(n,row,0,-25,850,32);var s=r.gameObject.AddComponent<UnityEngine.UI.Slider>();
  Img("Track",r,0,0,850,7,new Color(.34f,.25f,.11f)).raycastTarget=true;
  var fillArea=Rect("FillArea",r,0,0,850,7);var fill=Img("Fill",fillArea,0,0,850,7,gold);var fr=(RectTransform)fill.transform;fr.anchorMin=Vector2.zero;fr.anchorMax=Vector2.one;fr.offsetMin=fr.offsetMax=Vector2.zero;
  var handleArea=Rect("HandleArea",r,0,0,850,32);var handle=Img("Handle",handleArea,0,0,22,32,new Color(.95f,.76f,.39f),wood);handle.raycastTarget=true;s.fillRect=fr;s.handleRect=(RectTransform)handle.transform;s.targetGraphic=handle;s.minValue=0;s.maxValue=1;s.value=value;return s;
 }
 static GameObject Page(string name) {var r=Rect(name,ui.transform,0,-25,1080,750);r.gameObject.AddComponent<CanvasGroup>();r.gameObject.AddComponent<RoyalReveal>();return r.gameObject;}
 static void Heading(Transform p,string key){L(key,p,0,300,980,88,32);Img("HeadingLine",p,0,245,820,2,new Color(.4f,.28f,.12f));}
 static Sprite Texture(string name,int w,int h,Func<int,int,Color> paint) {
  var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);var c=new Color[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)c[y*w+x]=paint(x,y);tex.SetPixels(c);tex.Apply();string path=Root+"/Art/"+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
 }
 static float Noise(int x,int y){return Mathf.Repeat(Mathf.Sin(x*127.1f+y*311.7f)*43758.54f,1);}
 static void Art() {
  palm=Texture("PalmLeaf_ProceduralPlaceholder",768,512,(x,y)=>{
   float edge=Mathf.Min(Mathf.Min(x,767-x),Mathf.Min(y,511-y));
   float n=Noise(x,y),fiber=Mathf.Sin(y*2.8f+x*.025f)*.022f+Mathf.Sin(y*.38f)*.026f;
   float v=.82f+fiber+(n-.5f)*.065f-Mathf.Exp(-edge/22)*.20f;
   if(y%69<3)v-=.17f;if((x<20||x>748)&&y%69>27&&y%69<38)v-=.4f;
   float alpha=edge<3+Noise(y,0)*4?0:1;return new Color(v,v*.82f,v*.52f,alpha);
  });
  wood=Texture("CarvedWood_ProceduralPlaceholder",512,128,(x,y)=>{float n=Noise(x,y)*.06f+Mathf.Sin(y*.6f+Mathf.Sin(x*.02f)*2)*.04f;return new Color(.8f+n,.74f+n,.62f+n);});
  glow=Texture("OilLampGlow",128,128,(x,y)=>{float r=Vector2.Distance(new Vector2(x,y),new Vector2(64,64))/64;return new Color(1,.52f,.13f,Mathf.Pow(Mathf.Clamp01(1-r),3)*.8f);});
  serpent=Texture("SerpentGuardian_ProceduralPlaceholder",256,1024,(x,y)=>{
   float t=y/1024f,cx=128+Mathf.Sin(t*12)*48;float width=19+9*t;
   bool body=Mathf.Abs(x-cx)<width&&t>.04f&&t<.83f;
   float hoodX=(x-126)/72f,hoodY=(y-864)/118f;bool hood=hoodX*hoodX+hoodY*hoodY<1&&y>778;
   bool head=((x-127)*(x-127)/1000f+(y-904)*(y-904)/2900f)<1;
   if(!body&&!hood&&!head)return Color.clear;
   float shade=.5f+Mathf.Sin((x-cx)/width*2)*.17f+Noise(x,y)*.08f;
   if(body&&((y/12+(x/9)%2)%2==0)&&x%10<2)shade-=.17f;
   if(hood&&!head&&x%12<2)shade-=.12f;
   if(head&&Mathf.Abs(y-919)<4&&(Mathf.Abs(x-112)<5||Mathf.Abs(x-142)<5))return new Color(1,.7f,.2f);
   return new Color(shade*.85f,shade*.65f,shade*.34f);
  });
  banner=Texture("FictionalTigerBanner_ProceduralPlaceholder",192,256,(x,y)=>{
   if(y<25+Mathf.Abs(x-96)*.26f)return Color.clear;
   bool edge=x<8||x>183||y>247;Color c=edge?gold:new Color(.32f+Noise(x,y)*.035f,.065f,.045f);
   float fx=(x-96)/49f,fy=(y-150)/49f;
   bool face=fx*fx+fy*fy<1,ears=(Mathf.Abs(x-62)<16||Mathf.Abs(x-130)<16)&&Mathf.Abs(y-194)<15;
   if(face||ears){c=gold;if((Mathf.Abs(x-78)<5||Mathf.Abs(x-113)<5)&&Mathf.Abs(y-157)<4)c=ink;if(Mathf.Abs(x-96)<8&&Mathf.Abs(y-131)<7)c=ink;if(Mathf.Abs(y-(175-Mathf.Abs(x-96)*.38f))<4)c=ink;}
   return c;
  });
  portrait=Texture("ExplorerSilhouette_Placeholder",256,320,(x,y)=>{
   bool head=(x-128)*(x-128)+(y-224)*(y-224)<34*34;
   bool torso=(x-128)*(x-128)/5800f+(y-91)*(y-91)/7800f<1;
   bool hat=y>236&&y<247&&x>70&&x<186;
   return head||torso||hat?new Color(.21f,.25f,.19f):Color.clear;
  });
  temple=Texture("TempleAtmosphere_ProceduralPlaceholder",960,540,(x,y)=>{
   float edge=Vector2.Distance(new Vector2(x/960f,y/540f),new Vector2(.5f,.52f));float mist=Mathf.Exp(-edge*3)*.08f;
   Color c=new Color(.035f+mist,.07f+mist,.058f+mist*.7f);c+=new Color(Noise(x,y)*.008f,Noise(x,y)*.009f,0);
   bool pillars=(x>90&&x<142||x>818&&x<870)&&y<435;
   bool arch=y>425&&y<452&&x>58&&x<902;
   bool steps=y<120&&Mathf.Abs(x-480)<(340-y*.8f);
   bool tower=y>145&&y<410&&Mathf.Abs(x-480)<(412-y)*.55f+80;
   if(pillars||arch)c=new Color(.055f,.075f,.055f)*(1+(x%29)/100f);
   if(steps)c=new Color(.07f,.08f,.065f)*(1+(y%15)/70f);
   if(tower)c=Color.Lerp(c,new Color(.11f,.12f,.08f),.55f);
   if(tower&&y%36<5)c*=.63f;return c;
  });
 }
 static TMP_FontAsset MakeFont(string name,string path,int face,string chars) {
  var f=TMP_FontAsset.CreateFontAsset(path,face,48,6,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048);
  if(!f)throw new Exception("Cannot create font "+path);
  f.name=name;f.isMultiAtlasTexturesEnabled=true;
  string missing;f.TryAddCharacters(chars,out missing);
  f.atlasPopulationMode=AtlasPopulationMode.Static;
  AssetDatabase.CreateAsset(f,Root+"/Fonts/"+name+".asset");
  if(f.material)AssetDatabase.AddObjectToAsset(f.material,f);
  foreach(var atlas in f.atlasTextures)if(atlas)AssetDatabase.AddObjectToAsset(atlas,f);
  EditorUtility.SetDirty(f);return f;
 }
 public static string Build() {
  if(Application.isPlaying)throw new Exception("Stop Play Mode before building.");
  if(File.Exists(Root+"/Scenes/RoyalManuscriptUI.unity"))throw new Exception("Royal UI already exists. Existing scene preserved.");
  string stamp=DateTime.Now.ToString("yyyyMMdd_HHmmss");
  Directory.CreateDirectory(Root+"/Backups/"+stamp);Directory.CreateDirectory(Root+"/Scenes");Directory.CreateDirectory(Root+"/Prefabs");Directory.CreateDirectory(Root+"/Art");Directory.CreateDirectory(Root+"/Fonts");
  var old=SceneManager.GetActiveScene();
  if(!string.IsNullOrEmpty(old.path))EditorSceneManager.SaveScene(old,Root+"/Backups/"+stamp+"/"+old.name+".unity",true);
  File.Copy("ProjectSettings/EditorBuildSettings.asset",Root+"/Backups/"+stamp+"/EditorBuildSettings.asset.backup",true);
  if(File.Exists(Root+"/Scenes/RoyalManuscriptUI.unity"))throw new Exception("Royal UI already exists; refusing to overwrite.");
  Art();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var cameraObject=new GameObject("RoyalUICamera",typeof(Camera),typeof(AudioListener));cameraObject.tag="MainCamera";var camera=cameraObject.GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.015f,.025f,.02f);camera.cullingMask=0;cameraObject.transform.position=new Vector3(0,0,-10);
  var root=new GameObject("AadthiMaraiRoyalUI",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster),typeof(RoyalUI));
  ui=root.GetComponent<RoyalUI>();
  string chars=ui.AllCharacters();
  font=MakeFont("RoyalLatinComplete","C:/Windows/Fonts/times.ttf",0,new string(chars.Where(c=>c<0xB80).Distinct().ToArray())+"◆⌄");
  var indic=MakeFont("RoyalIndicGlyphsComplete","C:/Windows/Fonts/Nirmala.ttc",0,new string(Enumerable.Range(0xB80,128).Concat(Enumerable.Range(0xD80,128)).Select(n=>(char)n).Concat(chars.Where(c=>c>=0xB80)).Distinct().ToArray()));
  font.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{indic};ui.font=font;
  var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
  var scaler=root.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
  var atmosphere=Rect("Atmosphere",root.transform,0,0,1920,1080);
  Img("TempleBackdrop",atmosphere,0,0,1920,1080,Color.white,temple);
  for(int i=0;i<2;i++){float x=i==0?-795:795;Img("OilLampHalo"+i,atmosphere,x,-140,440,590,new Color(1,.65f,.25f,.75f),glow);Img("OilLamp"+i,atmosphere,x,-160,70,12,gold,wood);Img("Flame"+i,atmosphere,x,-133,28,55,new Color(1,.8f,.35f),glow);}
  var random=new System.Random(417);for(int i=0;i<38;i++){var dust=Img("Dust"+i,atmosphere,random.Next(-920,920),random.Next(-500,500),3,3,new Color(.85f,.68f,.33f,.24f),glow);var drift=dust.gameObject.AddComponent<RoyalDrift>();drift.phase=i;drift.amount=12;drift.speed=.14f;}
  var manuscript=Rect("Manuscript",root.transform,0,-15,1180,950);
  Img("ManuscriptShadow",manuscript,14,-16,1210,962,new Color(0,0,0,.5f),palm);
  Img("PalmLeafManuscript",manuscript,0,0,1180,940,Color.white,palm);
  Img("TopWoodBinding",manuscript,0,458,1210,34,new Color(.33f,.23f,.10f),wood);
  Img("BottomWoodBinding",manuscript,0,-458,1210,34,new Color(.33f,.23f,.10f),wood);
  for(int side=-1;side<=1;side+=2){Img("BindingThread"+side,manuscript,side*540,0,4,914,new Color(.30f,.19f,.065f));var snake=Img(side==-1?"LeftSnakeGuardian":"RightSnakeGuardian",root.transform,side*692,-2,235,900,Color.white,serpent);if(side==1)snake.transform.localScale=new Vector3(-1,1,1);var dr=snake.gameObject.AddComponent<RoyalDrift>();dr.phase=side;dr.amount=2;dr.speed=.5f;}
  var flag=Img("RoyalFlag_FictionalTiger_Placeholder",root.transform,855,376,122,164,Color.white,banner);var flagR=(RectTransform)flag.transform;flagR.anchorMin=flagR.anchorMax=flagR.pivot=new Vector2(1,1);flagR.anchoredPosition=new Vector2(-45,-38);flag.gameObject.AddComponent<RoyalDrift>().amount=1;
  L("chapter",manuscript,0,404,950,42,19);L("artNote",root.transform,0,-515,1400,26,16).color=new Color(.69f,.61f,.39f);
  ui.home=Page("Home");var home=ui.home.transform;
  L("logo",home,0,298,900,28,14);
  Txt("TitlePlaceholderEnglish",home,"AADTHI MARAI",0,211,930,100,78,ink);
  Txt("TitlePlaceholderTamil",home,"ஆதி மறை",0,112,900,100,61,ink);
  Txt("Subtitle",home,"THE HIDDEN LEGACY",0,36,820,50,26,new Color(.32f,.22f,.095f));
  Btn("PlayButton","play",home,0,-68,480,72);Btn("HomeGuideButton","how",home,0,-157,480,72);Btn("SettingsButton","settings",home,0,-246,480,72);Btn("ExitButton","exit",home,0,-335,480,72);
  ui.profile=Page("Profile");var profile=ui.profile.transform;Heading(profile,"identity");
  ui.profileId=Txt("PlayerId",profile,"Player ID: AM-…",-180,199,520,54,23,ink,false);
  ui.profileLanguage=Dropdown("ProfileLanguage",profile,308,199,280);
  L("nickname",profile,0,132,900,85,26,false);ui.nickname=Input("NicknameInput","nicknameHint",profile,51);
  L("age",profile,0,-25,900,58,28,false);ui.age=Input("AgeInput","ageHint",profile,-91,true);
  ui.error=Txt("ProfileValidation",profile,"",0,-161,900,65,22,new Color(.48f,.08f,.035f));
  L("privacy",profile,0,-231,900,62,20);
  Btn("ProfileBack","back",profile,-304,-327,280);Btn("ProfileContinue","continue",profile,270,-327,350);
  ui.characters=Page("Characters");var cp=ui.characters.transform;Heading(cp,"explorer");
  for(int i=0;i<2;i++){
   float x=i==0?-240:240;var card=Img(i==0?"MaleCard":"FemaleCard",cp,x,-5,440,440,new Color(.35f,.27f,.13f),wood);
   if(i==0)ui.maleBorder=card;else ui.femaleBorder=card;
   Img("StoneInset",card.transform,0,0,430,430,new Color(.61f,.53f,.35f),palm);
   L(i==0?"male":"female",card.transform,0,169,400,56,30);
   Img("CharacterPreview_PLACEHOLDER",card.transform,0,13,150,190,Color.white,portrait);
   L("missingCharacter",card.transform,0,-108,380,76,19);
   Btn(i==0?"MaleSelect":"FemaleSelect","select",card.transform,0,-179,350,57);
  }
  ui.selectionMessage=Txt("SelectionStatus",cp,"",0,-258,900,48,22,ink);
  Btn("CharacterBack","back",cp,-304,-327,280);Btn("CharacterConfirm","confirm",cp,270,-327,350);
  ui.guide=Page("Guide");var gp=ui.guide.transform;Heading(gp,"kingGuide");
  var scrollRoot=Rect("InstructionsScroll",gp,0,1,940,430);var scroll=scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.horizontal=false;scroll.scrollSensitivity=40;
  var viewport=Rect("Viewport",scrollRoot,0,0,940,430);viewport.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(0,0,0,.015f);viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
  var content=Rect("Content",viewport,0,0,922,700);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(-18,0);
  var layout=content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();layout.spacing=9;layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childControlWidth=true;layout.childForceExpandWidth=true;layout.padding=new RectOffset(8,8,8,8);
  var fitter=content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();fitter.verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
  string[] keys={"W / A / S / D","Left Shift + WASD","Space","F","1","2","3","R","C + Shift"};
  string[] actions={"walk","run","jump","interact","torch","gun","hands","reload","slide"};
  for(int i=0;i<keys.Length;i++){var row=Img("Control_"+actions[i],content,0,0,900,66,new Color(.92f,.84f,.63f),palm);row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight=68;Txt("ControlKey",row.transform,keys[i],-270,0,325,55,23,ink,false);L(actions[i],row.transform,45,0,300,55,25,false);L("planned",row.transform,334,0,190,55,18);}
  scroll.viewport=viewport;scroll.content=content;
  // Visible scrollbar and mouse/touch drag support.
  var bar=Img("ScrollBar",scrollRoot,465,0,8,430,new Color(.37f,.27f,.13f,.4f));var sb=bar.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();var handle=Img("Handle",bar.transform,0,0,8,80,gold);bar.raycastTarget=true;handle.raycastTarget=true;sb.handleRect=(RectTransform)handle.transform;sb.targetGraphic=handle;sb.direction=UnityEngine.UI.Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=sb;
  ui.guideNote=L("controlNote",gp,0,-254,920,66,20);
  Btn("GuideBack","back",gp,-304,-327,280);var cont=Btn("GuideContinue","continue",gp,270,-327,350);cont.GetComponentsInChildren<TMP_Text>().First(t=>t.name=="L_continue").name="GuideContinueLabel";
  ui.settings=Page("Settings");var sp=ui.settings.transform;Heading(sp,"settings");
  L("language",sp,-240,180,400,55,29,false);ui.settingsLanguage=Dropdown("SettingsLanguage",sp,245,180,350);
  ui.master=Slider("MasterSlider","master",sp,76,.8f);ui.music=Slider("MusicSlider","music",sp,-40,.65f);ui.effects=Slider("EffectsSlider","effects",sp,-156,.8f);
  L("settingsNote",sp,0,-258,900,58,21);Btn("SettingsBack","back",sp,0,-337,320);
  ui.hud=Rect("GameplayProfileHUD",root.transform,0,0,650,160).gameObject;var hr=(RectTransform)ui.hud.transform;hr.anchorMin=hr.anchorMax=hr.pivot=new Vector2(0,1);hr.anchoredPosition=new Vector2(24,-22);
  var hudBg=Img("HudLeaf",ui.hud.transform,0,0,650,160,new Color(.77f,.67f,.44f,.94f),palm);
  Img("PortraitPlaceholder",ui.hud.transform,-270,2,65,90,Color.white,portrait);
  ui.hudName=Txt("HudNickname",ui.hud.transform,"Explorer",7,36,460,46,27,ink,false);
  ui.hudId=Txt("HudPlayerId",ui.hud.transform,"Player ID: AM-…",-70,-16,330,48,18,ink,false);
  ui.hudLanguage=Dropdown("HudLanguage",ui.hud.transform,208,-17,210);
  ui.demo=Page("Preview");var dp=ui.demo.transform;Img("PreviewLeaf",dp,0,0,1100,600,Color.white,palm);L("previewTitle",dp,0,195,960,90,39);L("previewBody",dp,0,10,900,250,29);Btn("ReturnHome","return",dp,0,-211,460);
  var exit=Rect("Exit",root.transform,0,-25,1050,700);Img("ExitLeaf",exit,0,0,1050,700,Color.white,palm);L("exitTitle",exit,0,200,920,100,40);L("exitBody",exit,0,70,920,100,28);Txt("ExitStatus",exit,"",0,-40,900,90,23,ink);Btn("CancelExit","cancel",exit,-235,-230,380);Btn("ConfirmExit","exit",exit,235,-230,380);
  var audio=new GameObject("RoyalAudio");audio.transform.SetParent(root.transform,false);ui.musicSource=audio.AddComponent<AudioSource>();ui.musicSource.loop=true;ui.musicSource.playOnAwake=false;ui.effectsSource=audio.AddComponent<AudioSource>();ui.effectsSource.playOnAwake=false;
  var events=new GameObject("RoyalEventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));events.transform.SetParent(root.transform,false);
  foreach(var p in new[]{ui.profile,ui.characters,ui.guide,ui.settings,ui.hud,ui.demo,exit.gameObject})p.SetActive(false);
  ui.home.SetActive(true);
  // Full root prefab retains inspector-editable images, panels, inputs, and integration slots.
  PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/RoyalUIRoot.prefab");
  var button=ui.Find<UnityEngine.UI.Button>("PlayButton");PrefabUtility.SaveAsPrefabAsset(button.gameObject,Root+"/Prefabs/RoyalButton.prefab");
  EditorSceneManager.SaveScene(scene,Root+"/Scenes/RoyalManuscriptUI.unity");
  AssetDatabase.SaveAssets();
  return "Created RoyalManuscriptUI with "+root.GetComponentsInChildren<TMP_Text>(true).Length+" TMP labels. Original scene backed up at "+Root+"/Backups/"+stamp;
 }
}
}
#endif
