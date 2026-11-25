#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AadthiMarai.Royal {
public static class RoyalOnboardingBuilder {
 const string Root="Assets/AadthiMaraiRoyalUI";
 static RoyalUI ui;static RoyalAccountFlow flow;
 static Color Ink=new Color(.13f,.075f,.028f),Gold=new Color(.94f,.70f,.29f),Ivory=new Color(1,.91f,.65f);
 static RectTransform R(string name,Transform p,float x,float y,float w,float h){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(p,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;}
 static void Set(Component c,float x,float y,float w,float h){var r=(RectTransform)c.transform;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
 static TMP_Text Text(string name,Transform p,string value,float x,float y,float w,float h,float size,Color c){var r=R(name,p,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=ui.font;t.fontStyle=FontStyles.Bold;t.fontSize=size;t.color=c;t.text=value;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;t.gameObject.AddComponent<RoyalIndicText>();return t;}
 static TMP_Text A(string key,Transform p,float x,float y,float w,float h,float size=28){return Text("A_"+key,p,flow.Translate(key),x,y,w,h,size,Ink);}
 static UnityEngine.UI.Button Button(string name,string label,Transform p,float x,float y,float w,float h,bool red=false,bool local=true){
  var original=ui.Find<UnityEngine.UI.Button>(red?"ProfileContinue":"ProfileBack");
  var b=UnityEngine.Object.Instantiate(original.gameObject,p,false).GetComponent<UnityEngine.UI.Button>();b.name=name;Set(b,x,y,w,h);StyleButton(b,label,w,h,red,local);return b;
 }
 static void StyleButton(UnityEngine.UI.Button b,string label,float w,float h,bool red,bool local=true){
  foreach(var image in b.GetComponentsInChildren<UnityEngine.UI.Image>(true)){
   if(image.name=="ReferenceMenuIcon")image.gameObject.SetActive(false);
   if(image.name=="ReferenceRedInset"){image.gameObject.SetActive(red);Set(image,0,0,w*.79f,h*.64f);}
  }
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){
   if(t.name=="LeftRivet"||t.name=="RightRivet")continue;
   t.name=(local?"A_":"L_")+label;t.text=local?flow.Translate(label):ui.T(label);t.color=Ivory;t.fontStyle=FontStyles.Bold;t.fontSize=h>=95?32:29;Set(t,0,0,w-90,h-15);
  }
 }
 static TMP_Dropdown Dropdown(string name,Transform p,float x,float y,float w=255,float h=60){
  var d=UnityEngine.Object.Instantiate(ui.profileLanguage.gameObject,p,false).GetComponent<TMP_Dropdown>();d.name=name;Set(d,x,y,w,h);
  Set(d.captionText,-12,0,w-54,h-6);d.captionText.fontSize=25;
  var arrow=d.transform.Find("Arrow");if(arrow)Set(arrow,w/2-27,0,24,h-10);
  d.template.sizeDelta=new Vector2(w,168);d.template.gameObject.SetActive(false);
  var sr=d.template.GetComponent<UnityEngine.UI.ScrollRect>();if(sr)sr.scrollSensitivity=48;
  Set(d.itemText,8,0,w-50,52);d.itemText.fontSize=24;return d;
 }
 static GameObject Page(string name){var r=R(name,ui.transform,0,0,1280,780);r.gameObject.AddComponent<CanvasGroup>();r.gameObject.AddComponent<RoyalReveal>();return r.gameObject;}
 static void Heading(string key,Transform p){A(key,p,0,178,1100,72,38);var line=R("OnboardingHeadingLine",p,0,130,930,2).gameObject.AddComponent<UnityEngine.UI.Image>();line.color=new Color(.47f,.25f,.07f,.65f);line.raycastTarget=false;}
 public static string Apply(){
  if(Application.isPlaying)throw new Exception("Stop Play Mode before editing onboarding.");
  ui=UnityEngine.Object.FindFirstObjectByType<RoyalUI>();if(!ui)throw new Exception("Royal UI not found.");
  if(ui.GetComponent<RoyalAccountFlow>())throw new Exception("Onboarding already exists; existing scene preserved.");
  flow=ui.gameObject.AddComponent<RoyalAccountFlow>();flow.ui=ui;flow.social=ui.gameObject.AddComponent<RoyalSocialAuth>();
  flow.accountPage=Page("Account");Heading("accountTitle",flow.accountPage.transform);
  var ap=flow.accountPage.transform;A("accountIntro",ap,-130,88,700,55,27);flow.accountLanguage=Dropdown("AccountLanguage",ap,382,88,242,56);
  flow.googleButton=Button("GoogleAccountButton","google",ap,0,4,680,104);
  flow.facebookButton=Button("FacebookAccountButton","facebook",ap,0,-126,680,104);
  flow.guestButton=Button("GuestAccountButton","guest",ap,0,-256,680,104,true);
  Text("GoogleMark",flow.googleButton.transform,"G",-272,0,44,58,39,new Color(.3f,.58f,.95f));
  Text("FacebookMark",flow.facebookButton.transform,"f",-272,0,44,58,42,new Color(.35f,.6f,1));
  foreach(var b in new[]{flow.googleButton,flow.facebookButton})foreach(var t in b.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.name.StartsWith("A_")))Set(t,28,0,530,86);
  flow.accountStatus=Text("AccountStatus",ap,flow.Translate("guestNote"),0,-344,1000,66,22,Ink);
  Button("AccountExitButton","exit",ap,0,-426,300,65,false,false);
  flow.cancelSignInButton=Button("CancelSocialSignIn","cancel",ap,0,-426,430,68,false,false);flow.cancelSignInButton.gameObject.SetActive(false);
  // Existing profile panel becomes the dedicated name screen.
  var np=ui.profile.transform;
  var heading=np.Find("L_identity").GetComponent<TMP_Text>();heading.name="A_nameTitle";heading.text=flow.Translate("nameTitle");heading.fontSize=40;Set(heading,0,168,1050,68);
  var lineName=np.Find("HeadingLine");if(lineName)Set(lineName,0,125,930,2);
  Set(ui.profileId,-205,83,510,48);Set(ui.profileLanguage,320,83,265,55);
  var prompt=np.Find("L_nickname").GetComponent<TMP_Text>();prompt.name="A_namePrompt";prompt.text=flow.Translate("namePrompt");prompt.fontSize=31;Set(prompt,0,-2,1020,80);
  var hint=ui.nickname.placeholder as TMP_Text;hint.name="A_nameHint";hint.text=flow.Translate("nameHint");
  Set(ui.nickname,0,-99,820,80);ui.nickname.textViewport.sizeDelta=new Vector2(660,68);ui.nickname.textComponent.rectTransform.sizeDelta=new Vector2(650,66);hint.rectTransform.sizeDelta=new Vector2(650,66);
  flow.nameStatus=ui.error;Set(ui.error,0,-166,930,58);ui.error.fontSize=23;
  foreach(var name in new[]{"L_age","AgeInput","L_privacy"}){var child=np.Find(name);if(child)child.gameObject.SetActive(false);}
  A("namePrivacy",np,0,-213,950,43,19);
  var back=ui.Find<UnityEngine.UI.Button>("ProfileBack");Set(back,-320,-272,320,76);StyleButton(back,"back",320,76,false,false);
  var next=ui.Find<UnityEngine.UI.Button>("ProfileContinue");Set(next,285,-272,430,82);StyleButton(next,"next",430,82,true);
  // Date-of-birth page, preserving the reference parchment and gold dropdowns.
  flow.agePage=Page("AgeSetup");var age=flow.agePage.transform;Heading("ageTitle",age);
  flow.ageId=Text("AgePlayerId",age,ui.T("id")+ui.playerId,-205,88,510,48,25,Ink);
  flow.ageLanguage=Dropdown("AgeLanguage",age,320,88,265,55);
  A("agePrompt",age,0,3,1040,76,32);
  A("day",age,-270,-66,200,36,25);A("month",age,0,-66,200,36,25);A("year",age,270,-66,200,36,25);
  flow.day=Dropdown("BirthDay",age,-270,-126,210,76);flow.month=Dropdown("BirthMonth",age,0,-126,210,76);flow.year=Dropdown("BirthYear",age,270,-126,210,76);
  flow.day.ClearOptions();flow.day.AddOptions(new System.Collections.Generic.List<string>{"Day"});flow.month.ClearOptions();flow.month.AddOptions(new System.Collections.Generic.List<string>{"Month"});flow.year.ClearOptions();flow.year.AddOptions(new System.Collections.Generic.List<string>{"Year"});
  flow.computedAge=Text("ComputedAge",age,"",0,-207,900,52,28,Ink);
  flow.ageStatus=Text("AgeStatus",age,"",0,-267,940,62,23,new Color(.46f,.04f,.02f));
  A("agePrivacy",age,0,-331,860,64,19);
  Button("AgeBackButton","back",age,-320,-420,320,76,false,false);Button("AgeCompleteButton","finishSetup",age,285,-420,460,82,true);
  // Account management stays in Settings, after onboarding.
  var settingsBack=ui.Find<UnityEngine.UI.Button>("SettingsBack");Set(settingsBack,-300,-420,360,80);
  StyleButton(settingsBack,"back",360,80,false,false);
  Button("ManageAccountButton","manageAccount",ui.settings.transform,270,-420,470,80);
  flow.accountSummary=Text("AccountSummary",ui.home.transform,"",-720,470,420,48,22,new Color(1,.81f,.40f));flow.accountSummary.gameObject.SetActive(false);
  flow.homeStatus=Text("HomeAdventureStatus",ui.home.transform,"",0,-482,1100,68,24,new Color(1,.69f,.35f));
  // A modal loading overlay; it is not another onboarding step.
  flow.loadingPage=R("AdventureLoading",ui.transform,0,0,1920,1080).gameObject;
  var shade=flow.loadingPage.AddComponent<UnityEngine.UI.Image>();shade.color=new Color(.015f,.025f,.018f,.96f);shade.raycastTarget=true;
  var sourceLogo=ui.Find<UnityEngine.UI.Image>("ReferenceBrandLogo");var image=R("LoadingLogo",flow.loadingPage.transform,0,160,480,234).gameObject.AddComponent<UnityEngine.UI.Image>();image.sprite=sourceLogo.sprite;image.color=Color.white;image.raycastTarget=false;
  A("loading",flow.loadingPage.transform,0,-42,1100,100,34).color=Gold;flow.loadingPage.SetActive(false);
  flow.nameStatus.color=new Color(.46f,.04f,.02f);
  ui.home.SetActive(false);ui.profile.SetActive(false);ui.characters.SetActive(false);ui.guide.SetActive(false);ui.settings.SetActive(false);ui.demo.SetActive(false);ui.hud.SetActive(false);ui.Find<RectTransform>("Exit").gameObject.SetActive(false);
  flow.agePage.SetActive(false);flow.accountPage.SetActive(true);ui.currentScreen="Account";
  ui.RefreshText();ui.GetComponent<ReferenceUIStyle>().ApplyScreen();flow.RefreshVisibleText();
  PrefabUtility.SaveAsPrefabAsset(ui.gameObject,Root+"/Prefabs/RoyalUIRoot.prefab");
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  return "Account first, separate name and DOB pages, returning-player menu, direct Play, and provider integration slots created.";
 }
}
}
#endif

