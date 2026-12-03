using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
namespace AadthiMarai.Royal {
public class RoyalUI : MonoBehaviour {
 public TMP_FontAsset font;
 public string gameplayScene = "";
 public GameObject malePrefab, femalePrefab;
 public GameObject home, profile, characters, guide, settings, hud, demo;
 public TMP_InputField nickname, age;
 public TMP_Dropdown profileLanguage, settingsLanguage, hudLanguage;
 public UnityEngine.UI.Slider master, music, effects;
 public TMP_Text error, selectionMessage, profileId, hudId, hudName, guideNote;
 public UnityEngine.UI.Image maleBorder, femaleBorder;
 public AudioSource musicSource, effectsSource;
 public int language;
 public string selectedCharacter = "";
 public string playerId;
 public string currentScreen = "Home";
 public bool journey;
 string guideReturnScreen="Home";
 AudioClip paperFoldSound;
 bool updating;
 string errorKey = "";
 readonly Dictionary<string,string[]> words = new Dictionary<string,string[]> {
 {"play",new[]{"PLAY","விளையாடு","ක්‍රීඩා කරන්න"}},
 {"how",new[]{"HOW TO PLAY","விளையாடும் முறை","ක්‍රීඩා කරන ආකාරය"}},
 {"settings",new[]{"SETTINGS","அமைப்புகள்","සැකසුම්"}},
 {"exit",new[]{"EXIT","வெளியேறு","පිටවන්න"}},
 {"back",new[]{"BACK","பின்செல்","ආපසු"}},
 {"continue",new[]{"CONTINUE","தொடர்க","ඉදිරියට"}},
 {"identity",new[]{"THE KING REQUESTS YOUR IDENTITY","மன்னர் உங்களை அறிய விரும்புகிறார்","රජු ඔබව හඳුනා ගැනීමට කැමතියි"}},
 {"nickname",new[]{"King Cholan wants to know your nickname","சோழ மன்னர் உங்கள் புனைப்பெயரை அறிய விரும்புகிறார்","චෝළ රජු ඔබේ අන්වර්ථ නාමය දැනගැනීමට කැමතියි"}},
 {"age",new[]{"King Cholan wants to know your age","சோழ மன்னர் உங்கள் வயதை அறிய விரும்புகிறார்","චෝළ රජු ඔබේ වයස දැනගැනීමට කැමතියි"}},
 {"nicknameHint",new[]{"Your nickname...","உங்கள் புனைப்பெயர்...","ඔබේ අන්වර්ථ නාමය..."}},
 {"ageHint",new[]{"Your age...","உங்கள் வயස...","ඔබේ වයස..."}},
 {"privacy",new[]{"Saved on this device. Age is profile information, not verified proof of age.","இந்தச் சாதனத்தில் சேமிக்கப்படும். வயது விவரம் மட்டுமே; சரிபார்க்கப்பட்ட சான்றல்ல.","මෙම උපාංගයේ සුරැකේ. වයස පැතිකඩ තොරතුරක් පමණි; තහවුරු කළ සාක්ෂියක් නොවේ."}},
 {"explorer",new[]{"CHOOSE YOUR EXPLORER","உங்கள் பயணியைத் தேர்ந்தெடுக்கவும்","ඔබේ ගවේෂකයා තෝරන්න"}},
 {"male",new[]{"Male Explorer","ஆண் பயணி","පිරිමි ගවේෂකයා"}},
 {"female",new[]{"Female Explorer","பெண் பயணி","කාන්තා ගවේෂකයා"}},
 {"select",new[]{"SELECT PREVIEW","முன்னோட்டத்தைத் தேர்வு செய்","පෙරදසුන තෝරන්න"}},
 {"confirm",new[]{"CONFIRM","உறுதிசெய்","තහවුරු කරන්න"}},
 {"missingCharacter",new[]{"PREVIEW PLACEHOLDER • Character prefab not connected","முன்னோட்டம் மட்டும் • கதாபாத்திரம் இணைக்கப்படவில்லை","පෙරදසුන පමණි • චරිතය සම්බන්ධ කර නැත"}},
 {"selectFirst",new[]{"Choose an explorer preview before continuing.","தொடர ஒரு பயணியின் முன்னோட்டத்தைத் தேர்ந்தெடுக்கவும்.","ඉදිරියට යාමට ගවේෂක පෙරදසුනක් තෝරන්න."}},
 {"selected",new[]{"Selected preview: ","தேர்ந்தெடுத்த முன்னோட்டம்: ","තෝරාගත් පෙරදසුන: "}},
 {"kingGuide",new[]{"THE KING'S GUIDE TO YOUR JOURNEY","உங்கள் பயணத்திற்கான மன்னரின் வழிகாட்டி","ඔබේ ගමන සඳහා රජුගේ මාර්ගෝපදේශය"}},
 {"planned",new[]{"PLANNED","திட்டமிடப்பட்டது","සැලසුම් කර ඇත"}},
 {"available",new[]{"AVAILABLE","உள்ளது","පවතී"}},
 {"walk",new[]{"Walk","நட","ඇවිදින්න"}},
 {"run",new[]{"Run","ஓடு","දුවන්න"}},
 {"jump",new[]{"Jump","குதி","පනින්න"}},
 {"interact",new[]{"Interact","தொடர்புகொள்","අන්තර්ක්‍රියා කරන්න"}},
 {"torch",new[]{"Torch","கைவிளக்கு","විදුලි පන්දම"}},
 {"gun",new[]{"Gun","துப்பாக்கி","තුවක්කුව"}},
 {"hands",new[]{"Empty hands","வெறுங்கைகள்","හිස් අත්"}},
 {"reload",new[]{"Reload","மீண்டும் நிரப்பு","නැවත පුරවන්න"}},
 {"slide",new[]{"Slide","சறுக்கு","ලිස්සා යන්න"}},
 {"controlNote",new[]{"Some actions are available only near an object or after finding an item.","சில செயல்கள் பொருளின் அருகில் அல்லது பொருளைக் கண்ட பின் மட்டுமே கிடைக்கும்.","සමහර ක්‍රියා ලබා ගත හැක්කේ වස්තුවක් අසලදී හෝ භාණ්ඩයක් සොයාගත් පසුව පමණි."}},
 {"guideMove",new[]{"Move","நகர்வு","ගමන් කරන්න"}},
 {"guideLook",new[]{"Look around","சுற்றிப் பார்","වටපිට බලන්න"}},
 {"guideRun",new[]{"Run / toggle run","ஓடு / ஓட்டத்தை மாற்று","දුවන්න"}},
 {"guideSlide",new[]{"Slide while running","ஓடும்போது சறுக்கு","දුවන විට ලිස්සන්න"}},
 {"guideSword",new[]{"Draw / sheath katana","கத்தியை எடு / உறையிடு","කඩුව අදින්න / කොපුවට දමන්න"}},
  {"guideBlade",new[]{"Switch ancient blade (after finding it)","பழங்காலக் கத்திக்கு மாறு (கண்ட பின்)","පැරණි කඩුවට මාරු වන්න (සොයාගත් පසු)"}},
 {"guideAttack",new[]{"Attack with drawn katana","கத்தியால் தாக்கு","කඩුවෙන් පහර දෙන්න"}},
 {"guideMap",new[]{"Field map","வரைபடம்","සිතියම"}},
 {"guideBag",new[]{"Backpack","முதுகுப்பை","ගමන් මල්ල"}},
 {"guideHeal",new[]{"Use medkit","மருந்துப் பெட்டியைப் பயன்படுத்து","ප්‍රථමාධාර භාවිත කරන්න"}},
 {"guideNotes",new[]{"Field notes (in clue room)","குறிப்புகள் (தடய அறையில்)","සටහන් (ඉඟි කාමරයේදී)"}},
 {"guideTorch",new[]{"Take torch (near torch)","தீப்பந்தத்தை எடு (அருகில்)","පන්දම ගන්න (අසලදී)"}},
 {"guideSettings",new[]{"Settings / close menu","அமைப்புகள் / மெனுவை மூடு","සැකසුම් / මෙනුව වසන්න"}},
 {"start",new[]{"START GAME","விளையாட்டைத் தொடங்கு","ක්‍රීඩාව අරඹන්න"}},
 {"language",new[]{"Language","மொழி","භාෂාව"}},
 {"master",new[]{"Master Volume","முதன்மை ஒலி","ප්‍රධාන ශබ්දය"}},
 {"music",new[]{"Music Volume","இசை ஒலி","සංගීත ශබ්දය"}},
 {"effects",new[]{"Sound Effects Volume","ஒலி விளைவுகள்","ශබ්ද ප්‍රයෝග"}},
 {"settingsNote",new[]{"Changes are saved automatically on this device.","மாற்றங்கள் இந்தச் சாதனத்தில் தானாகச் சேமிக்கப்படும்.","වෙනස්කම් මෙම උපාංගයේ ස්වයංක්‍රීයව සුරැකේ."}},
 {"nicknameError",new[]{"Use a nickname with 2–24 letters or numbers. Spaces, _ and - are allowed.","2–24 எழுத்துகள் அல்லது எண்களுடன் புனைப்பெயர் எழுதவும். இடைவெளி, _ மற்றும் - பயன்படுத்தலாம்.","අකුරු හෝ ඉලක්කම් 2–24ක් යොදන්න. හිස්තැන්, _ සහ - භාවිත කළ හැක."}},
 {"ageError",new[]{"Enter a whole-number age between 1 and 120.","1 முதல் 120 வரை முழு எண்ணாக வயதை உள்ளிடவும்.","වයස 1 සිට 120 දක්වා පූර්ණ සංඛ්‍යාවක් ලෙස ඇතුළත් කරන්න."}},
 {"id",new[]{"Player ID: ","வீரர் ID: ","ක්‍රීඩක ID: "}},
 {"chapter",new[]{"CHAPTER I  /  THE FIRST FRAGMENT","அத்தியாயம் 1 / முதல் துண்டு","පළමු පරිච්ඡේදය / පළමු කොටස"}},
 {"archive",new[]{"A ROYAL RECORD • A JOURNEY YET UNTOLD","அரசப் பதிவு • தொடங்காத பயணம்","රාජකීය සටහනක් • තවමත් නොකියූ ගමනක්"}},
 {"artNote",new[]{"PROCEDURAL ART STUDY • FINAL ILLUSTRATIONS PENDING","தற்காலிக கலை வடிவம் • இறுதி ஓவியங்கள் தேவை","තාවකාලික කලාකෘති • අවසන් සිතුවම් අවශ්‍යයි"}},
 {"logo",new[]{"TITLE PLACEHOLDER / ADD OFFICIAL LOGO","தலைப்பு இடம் / அதிகாரப்பூர்வ சின்னம் சேர்க்கவும்","මාතෘකා ස්ථානය / නිල ලාංඡනය එක් කරන්න"}},
 {"previewTitle",new[]{"UI JOURNEY COMPLETE","UI பயணம் நிறைவடைந்தது","UI ගමන සම්පූර්ණයි"}},
 {"previewBody",new[]{"Gameplay is not connected in this UI-only project.\nThis is a HUD preview, not a playable level.\nAssign a gameplay scene and character prefabs on RoyalUI to enable the real journey.","இந்த UI திட்டத்தில் விளையாட்டு இணைக்கப்படவில்லை.\nஇது HUD முன்னோட்டம்; விளையாடக்கூடிய நிலை அல்ல.\nRoyalUI இல் விளையாட்டுக் காட்சியையும் கதாபாத்திரங்களையும் இணைக்கவும்.","මෙම UI ව්‍යාපෘතියට ක්‍රීඩාව සම්බන්ධ කර නැත.\nමෙය HUD පෙරදසුනකි; ක්‍රීඩා කළ හැකි මට්ටමක් නොවේ.\nRoyalUI වෙත ක්‍රීඩා දර්ශනය සහ චරිත සම්බන්ධ කරන්න."}},
 {"return",new[]{"RETURN TO HOME","முகப்புக்குத் திரும்பு","මුල් පිටුවට"}},
 {"exitTitle",new[]{"RETURN TO ACCOUNT?","கணக்குப் பக்கத்திற்குத் திரும்பவா?","ගිණුම් පිටුවට ආපසු යන්නද?"}},
 {"exitBody",new[]{"Return to account selection. Your profile stays on this device.","கணக்குத் தேர்வுக்குத் திரும்புங்கள். உங்கள் விவரம் இச்சாதனத்தில் இருக்கும்.","ගිණුම් තේරීමට යන්න. ඔබේ පැතිකඩ මෙම උපාංගයේ සුරැකේ."}},
 {"cancel",new[]{"CANCEL","ரத்துசெய்","අවලංගු කරන්න"}},
 {"exitEditor",new[]{"Exit requested. The Editor remains open; use Stop to leave Play Mode.","வெளியேறக் கோரப்பட்டது. Play Mode நிறுத்த Stop அழுத்தவும்.","පිටවීම ඉල්ලා ඇත. Play Mode අවසන් කිරීමට Stop ඔබන්න."}}
 };
 public string T(string key) { if(words.TryGetValue(key,out var w))return w[Mathf.Clamp(language,0,2)];var flow=GetComponent<RoyalAccountFlow>();return flow?flow.Translate(key):key; }
 public string AllCharacters() { return string.Join("",words.Values.SelectMany(x=>x))+"தமிழ்සිංහලABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:-_.,…•"; }
 public T Find<T>(string name) where T:Component { return GetComponentsInChildren<T>(true).FirstOrDefault(c=>c.name==name); }
 void Bind(string name,UnityEngine.Events.UnityAction action) { var b=Find<UnityEngine.UI.Button>(name); if(b) b.onClick.AddListener(action); }
 void Awake() {
  if(!GetComponent<RoyalMenuFire>())gameObject.AddComponent<RoyalMenuFire>();
  ConfigurePaperButtonSound();
  playerId=PlayerPrefs.GetString("AM.Royal.PlayerId","");
  if(string.IsNullOrEmpty(playerId)) { playerId="AM-"+Guid.NewGuid().ToString("N").Substring(0,12).ToUpperInvariant(); PlayerPrefs.SetString("AM.Royal.PlayerId",playerId); }
  language=Mathf.Clamp(PlayerPrefs.GetInt("AM.Royal.Language",0),0,2);
  nickname.SetTextWithoutNotify(PlayerPrefs.GetString("AM.Royal.Nickname",""));
  age.SetTextWithoutNotify(PlayerPrefs.GetInt("AM.Royal.Age",0)==0?"":PlayerPrefs.GetInt("AM.Royal.Age").ToString());
  selectedCharacter=PlayerPrefs.GetString("AM.Royal.Character","");
  Bind("PlayButton",()=>{var menu=GetComponent<RoyalPlayMenu>();if(menu)menu.NewAdventure();else StartJourney();});
  Bind("HomeGuideButton",()=>OpenGuide("Home"));
  Bind("SettingsButton",()=>Show("Settings"));
  Bind("ExitButton",()=>Show("Exit"));
  Bind("CancelExit",()=>Show("Home"));
  Bind("ConfirmExit",()=>{errorKey="";var flow=GetComponent<RoyalAccountFlow>();if(flow)flow.ChangeAccount();else Show("Home");});
  Bind("ProfileBack",()=>{var f=GetComponent<RoyalAccountFlow>();if(f)f.BackFromName();else Show("Home");}); Bind("ProfileContinue",()=>{var f=GetComponent<RoyalAccountFlow>();if(f)f.SubmitName();else SubmitProfile();});
  Bind("MaleSelect",()=>SelectCharacter("Male")); Bind("FemaleSelect",()=>SelectCharacter("Female"));
  Bind("CharacterBack",()=>Show("Profile"));
  Bind("CharacterConfirm",()=>{ if(string.IsNullOrEmpty(selectedCharacter)) {selectionMessage.text=T("selectFirst");return;} journey=true;Show("Guide");});
  Bind("GuideBack",()=>{journey=false;Show(guideReturnScreen);});
  Bind("GuideContinue",()=>{journey=false;Show(guideReturnScreen);});
  Bind("SettingsBack",()=>Show("Home")); Bind("ReturnHome",ReturnHome);
  foreach(var d in new[]{profileLanguage,settingsLanguage,hudLanguage}) if(d)d.onValueChanged.AddListener(SetLanguage);
  master.SetValueWithoutNotify(PlayerPrefs.GetFloat("AM.Royal.Master",.8f));
  music.SetValueWithoutNotify(PlayerPrefs.GetFloat("AM.Royal.Music",.65f));
  effects.SetValueWithoutNotify(PlayerPrefs.GetFloat("AM.Royal.Effects",.8f));
  master.onValueChanged.AddListener(v=>SaveAudio()); music.onValueChanged.AddListener(v=>SaveAudio()); effects.onValueChanged.AddListener(v=>SaveAudio());
  SaveAudio(); PlayerPrefs.Save(); ConfigureGuide(); RefreshText(); UpdateSelection();
  var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu)playMenu.Initialize();
  ConfigureOpeningMenu();
  bool hasCheckpoint=RoyalAdventureSaveStore.TryLoad(playerId,out var saved)&&RoyalAdventureCheckpoint.HasCompletedFirstPuzzle(saved.checkpointJson);
  Show(playMenu&&hasCheckpoint?"PlayOptions":"Home");
 }
 public void OpenGuide(string returnScreen){guideReturnScreen=returnScreen;journey=false;Show("Guide");}
 void ConfigurePaperButtonSound() {
  if(!effectsSource){effectsSource=gameObject.AddComponent<AudioSource>();effectsSource.playOnAwake=false;}
  effectsSource.spatialBlend=0f;
  const int rate=22050;const float duration=.42f;
  var samples=new float[(int)(rate*duration)];var random=new System.Random(4157);
  float smooth=0f,previous=0f;
  for(int i=0;i<samples.Length;i++){
   float t=(float)i/rate;
   float noise=(float)random.NextDouble()*2f-1f;
   smooth+=.22f*(noise-smooth);
   float grain=smooth-previous*.72f;previous=smooth;
   float fold=Mathf.Exp(-Mathf.Pow((t-.12f)/.075f,2f));
   float crease=Mathf.Exp(-Mathf.Pow((t-.255f)/.055f,2f));
   float edge=Mathf.Clamp01(t/.012f)*Mathf.Clamp01((duration-t)/.055f);
   float flutter=.72f+.28f*Mathf.Sin(t*110f)*Mathf.Sin(t*37f);
   samples[i]=Mathf.Clamp(grain*(fold*.6f+crease*.38f)*flutter*edge,-1f,1f);
  }
  paperFoldSound=AudioClip.Create("Menu paper fold",samples.Length,1,rate,false);
  paperFoldSound.SetData(samples,0);
  foreach(var button in GetComponentsInChildren<UnityEngine.UI.Button>(true))
   button.onClick.AddListener(PlayPaperButtonSound);
 }
 public void PlayPaperButtonSound(){if(effectsSource&&paperFoldSound)effectsSource.PlayOneShot(paperFoldSound,.85f);}
 void ConfigureOpeningMenu() {
  var play=Find<UnityEngine.UI.Button>("PlayButton");var how=Find<UnityEngine.UI.Button>("HomeGuideButton");
  if(play){play.gameObject.SetActive(true);var r=(RectTransform)play.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-25f);}
  if(how){how.gameObject.SetActive(true);var r=(RectTransform)how.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-159f);}
  foreach(var name in new[]{"SettingsButton","ExitButton"}){var button=Find<UnityEngine.UI.Button>(name);if(button)button.gameObject.SetActive(false);}
 }
 void ConfigureGuide() {
  if(!guide)return;
  var content=guide.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Content" && t.parent && t.parent.name=="Viewport");
  if(!content || content.childCount==0)return;
  var entries=AadthiControlsCatalog.Entries;
  while(content.childCount<entries.Length) { var row=Instantiate(content.GetChild(content.childCount-1).gameObject,content); row.name="Control_extra"+content.childCount; }
  for(int i=0;i<content.childCount;i++) {
   var row=content.GetChild(i);row.gameObject.SetActive(i<entries.Length);if(i>=entries.Length)continue;
   var texts=row.GetComponentsInChildren<TMP_Text>(true);
   var key=texts.FirstOrDefault(t=>t.name=="ControlKey");if(key){key.text=entries[i].key;key.rectTransform.sizeDelta=new Vector2(300,55);key.rectTransform.anchoredPosition=new Vector2(-260,0);key.enableAutoSizing=true;key.fontSizeMin=14;key.fontSizeMax=21;}
   var action=texts.FirstOrDefault(t=>t.name=="ControlAction" || (t.name.StartsWith("L_") && t.name!="L_planned" && t.name!="L_available"));if(action){action.name="ControlAction";action.text=entries[i].Description(language);action.rectTransform.sizeDelta=new Vector2(470,55);action.rectTransform.anchoredPosition=new Vector2(155,0);action.enableAutoSizing=true;action.fontSizeMin=15;action.fontSizeMax=23;}
   foreach(var status in texts.Where(t=>t.name=="L_planned" || t.name=="L_available"))status.gameObject.SetActive(false);
  }
 }
 void RefreshGuideLanguage(){
  if(!guide)return;
  var content=guide.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Content" && t.parent && t.parent.name=="Viewport");
  if(!content)return;
  for(int i=0;i<content.childCount && i<AadthiControlsCatalog.Entries.Length;i++){
   var action=content.GetChild(i).GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="ControlAction");
   if(action)action.text=AadthiControlsCatalog.Entries[i].Description(language);
  }
 }
 public void SetLanguage(int value) {if(updating)return; language=Mathf.Clamp(value,0,2);PlayerPrefs.SetInt("AM.Royal.Language",language); PlayerPrefs.Save();RefreshText();}
 public void RefreshText() {
  updating=true;
  foreach(var txt in GetComponentsInChildren<TMP_Text>(true)) if(txt.name.StartsWith("L_")) txt.text=T(txt.name.Substring(2));
  foreach(var d in new[]{profileLanguage,settingsLanguage,hudLanguage}) if(d) {d.SetValueWithoutNotify(language);d.RefreshShownValue();}
  if(profileId)profileId.text=T("id")+playerId;
  if(hudId)hudId.text=T("id")+playerId;
  if(hudName)hudName.text=PlayerPrefs.GetString("AM.Royal.Nickname","Explorer");
  if(error)error.text=string.IsNullOrEmpty(errorKey)?"":T(errorKey);
  var exitStatus=Find<TMP_Text>("ExitStatus");if(exitStatus)exitStatus.text=errorKey=="exitEditor"?T(errorKey):"";
  var guideButton=Find<TMP_Text>("GuideContinueLabel");if(guideButton)guideButton.text=T(journey?"start":"continue");
  if(selectionMessage)selectionMessage.text=string.IsNullOrEmpty(selectedCharacter)?"":T("selected")+T(selectedCharacter=="Male"?"male":"female");
  RefreshGuideLanguage();
  foreach(var shape in GetComponentsInChildren<RoyalIndicText>(true))shape.Refresh();
  updating=false;
  var setup=GetComponent<RoyalAccountFlow>();if(setup)setup.RefreshVisibleText();var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu)playMenu.RefreshText();
 }
 public void SubmitProfile() {
  string n=nickname.text.Trim(); int a;
  bool valid=n.Length>=2&&n.Length<=24&&n.Any(char.IsLetterOrDigit)&&n.All(c=>char.IsLetterOrDigit(c)||char.IsWhiteSpace(c)||System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.NonSpacingMark||System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.SpacingCombiningMark||c=='_'||c=='-');
  if(!valid){errorKey="nicknameError";RefreshText();return;}
  if(!int.TryParse(age.text,out a)||a<1||a>120){errorKey="ageError";RefreshText();return;}
  PlayerPrefs.SetString("AM.Royal.Nickname",n);PlayerPrefs.SetInt("AM.Royal.Age",a);PlayerPrefs.Save();errorKey="";RefreshText();Show("Characters");
 }
 public void SelectCharacter(string character) { selectedCharacter=character;PlayerPrefs.SetString("AM.Royal.Character",character);PlayerPrefs.Save();UpdateSelection();RefreshText(); }
 void UpdateSelection(){if(maleBorder)maleBorder.color=selectedCharacter=="Male"?new Color(1,.76f,.25f):new Color(.35f,.27f,.13f);if(femaleBorder)femaleBorder.color=selectedCharacter=="Female"?new Color(1,.76f,.25f):new Color(.35f,.27f,.13f);}
 public void Show(string screen) {
  var setup=GetComponent<RoyalAccountFlow>();if(setup&&setup.Initialized)screen=setup.GuardScreen(screen);
  currentScreen=screen;var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu){playMenu.page.SetActive(screen=="PlayOptions");playMenu.newGameConfirmation.SetActive(screen=="NewGameConfirm");}
  foreach(var p in new[]{home,profile,characters,guide,settings,demo})if(p)p.SetActive(p.name==screen);
  if(setup){if(setup.accountPage)setup.accountPage.SetActive(screen=="Account");if(setup.agePage)setup.agePage.SetActive(screen=="AgeSetup");if(setup.guestIdPage)setup.guestIdPage.SetActive(screen=="GuestId");}
  var ex=Find<RectTransform>("Exit");if(ex)ex.gameObject.SetActive(screen=="Exit");
  hud.SetActive(screen=="Preview");
  var seal=Find<RectTransform>("QuietRoyalSeal");if(seal)seal.gameObject.SetActive(screen!="Preview");
  var decor=Find<RectTransform>("Manuscript");if(decor)decor.gameObject.SetActive(screen!="Preview"&&screen!="Home"&&screen!="PlayOptions"&&screen!="NewGameConfirm");
  RefreshText();
  var active=new[]{home,profile,characters,guide,settings,demo,setup?setup.accountPage:null,setup?setup.guestIdPage:null,setup?setup.agePage:null,playMenu?playMenu.page:null,playMenu?playMenu.newGameConfirmation:null}.FirstOrDefault(p=>p&&p.activeSelf);
  if(active&&Application.isPlaying){var fade=active.GetComponent<RoyalReveal>();if(fade)fade.Begin();}
  if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
 }
 void SaveAudio() {
  AudioListener.volume=master.value;
  if(musicSource)musicSource.volume=music.value;
  if(effectsSource)effectsSource.volume=effects.value;
  PlayerPrefs.SetFloat("AM.Royal.Master",master.value);PlayerPrefs.SetFloat("AM.Royal.Music",music.value);PlayerPrefs.SetFloat("AM.Royal.Effects",effects.value);PlayerPrefs.Save();
  foreach(var s in new[]{master,music,effects}){var t=s.transform.parent.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x=>x.name=="Value");if(t)t.text=Mathf.RoundToInt(s.value*100)+"%";}
 }
 public void StartJourney() {
  var setup=GetComponent<RoyalAccountFlow>();if(setup){setup.Play();return;}
  GameObject chosen=selectedCharacter=="Male"?malePrefab:femalePrefab;
  if(!string.IsNullOrEmpty(gameplayScene)&&chosen&&Application.CanStreamedLevelBeLoaded(gameplayScene)) {
   DontDestroyOnLoad(gameObject); SceneManager.sceneLoaded+=OnJourneyLoaded; SceneManager.LoadScene(gameplayScene);
  } else Show("Preview");
 }

 Coroutine adventureLoading;
 UnityEngine.ThreadPriority previousLoadingPriority; bool changedLoadingPriority;
 void RestoreLoadingPriority(){if(changedLoadingPriority){Application.backgroundLoadingPriority=previousLoadingPriority;changedLoadingPriority=false;}}
 public void LoadAdventureDirectly(){LoadAdventureDirectly(gameplayScene);}
 public void LoadAdventureDirectly(string scene){if(adventureLoading==null)adventureLoading=StartCoroutine(LoadAdventure(scene));}
 IEnumerator LoadAdventure(string targetScene){
  var setup=GetComponent<RoyalAccountFlow>();if(setup)setup.SetLoading(true);
  yield return null;
  AsyncOperation operation=null;var menuEvents=Find<EventSystem>("RoyalEventSystem");if(menuEvents)menuEvents.gameObject.SetActive(false);
  try{
   DontDestroyOnLoad(gameObject);SceneManager.sceneLoaded-=OnJourneyLoaded;SceneManager.sceneLoaded+=OnJourneyLoaded;
   previousLoadingPriority=Application.backgroundLoadingPriority;changedLoadingPriority=true;Application.backgroundLoadingPriority=UnityEngine.ThreadPriority.High;
   operation=SceneManager.LoadSceneAsync(targetScene,LoadSceneMode.Single);
  }catch(Exception){SceneManager.sceneLoaded-=OnJourneyLoaded;}
  if(operation==null){RestoreLoadingPriority();if(menuEvents)menuEvents.gameObject.SetActive(true);if(setup){setup.SetLoading(false);setup.ReportAdventureUnavailable();}adventureLoading=null;yield break;}
  var loadingLabel=setup && setup.loadingPage ? setup.loadingPage.transform.Find("A_loading") : null;
  var loadingText=loadingLabel ? loadingLabel.GetComponent<TMP_Text>() : null;
  while(!operation.isDone){
   if(loadingText)loadingText.text=(setup?setup.Translate("loading"):"ENTERING THE JUNGLE...")+"\n"+Mathf.Clamp(Mathf.FloorToInt(operation.progress/.9f*99f),0,99)+"%";
   yield return null;
  }
  adventureLoading=null;
 }

 void OnJourneyLoaded(Scene scene,LoadSceneMode mode) {
  RestoreLoadingPriority();
  var setup=GetComponent<RoyalAccountFlow>();if(setup)setup.SetLoading(false);
  SceneManager.sceneLoaded-=OnJourneyLoaded;
  var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu)playMenu.HandleSceneLoaded(scene);
  // The adventure scene provides its own HUD and player controller.
  Destroy(gameObject);
 }
 void ReturnHome(){Show("Home");var bg=Find<RectTransform>("Atmosphere");if(bg)bg.gameObject.SetActive(true);}
 void OnDestroy(){RestoreLoadingPriority();SceneManager.sceneLoaded-=OnJourneyLoaded;if(paperFoldSound)Destroy(paperFoldSound);}
}

}
