#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace AadthiMarai.Royal {
public sealed class RoyalOnboardingPlayChecks:MonoBehaviour {
 const string Dir="Assets/AadthiMaraiRoyalUI/Verification/Onboarding";
 const string QaScene=Dir+"/RoyalOnboardingLoadTarget_QA.unity";
 [Serializable] public class Pref {public string key,value;public int kind;public bool exists;}
 [Serializable] public class Snapshot {public List<Pref> prefs=new List<Pref>();public string[] scenes;public bool[] enabled;public string testProfile;public string testPlayerId;}
 public List<string> results=new List<string>();
 public bool completed;
 public string failure;
 RoyalUI u;RoyalAccountFlow f;Snapshot saved;bool restored;
 readonly string[] keys={"AM.Royal.PlayerId","AM.Royal.Nickname","AM.Royal.Age","AM.Royal.BirthDate","AM.Royal.Character","AM.Royal.Language","AM.Royal.Master","AM.Royal.Music","AM.Royal.Effects","AM.Account.ActiveProvider","AM.Account.GuestId"};
 readonly int[] kinds={0,0,1,0,0,1,2,2,2,0,0};
 string originalScene;
 void SaveSnapshot(){
  saved=new Snapshot();
  for(int i=0;i<keys.Length;i++)saved.prefs.Add(new Pref{key=keys[i],kind=kinds[i],exists=PlayerPrefs.HasKey(keys[i]),value=kinds[i]==0?PlayerPrefs.GetString(keys[i],""):kinds[i]==1?PlayerPrefs.GetInt(keys[i]).ToString(CultureInfo.InvariantCulture):PlayerPrefs.GetFloat(keys[i]).ToString("R",CultureInfo.InvariantCulture)});
  saved.scenes=EditorBuildSettings.scenes.Select(s=>s.path).ToArray();saved.enabled=EditorBuildSettings.scenes.Select(s=>s.enabled).ToArray();
  string beforeQa=Dir+"/BeforeQaBuildSettings.json";if(saved.scenes.Contains(QaScene)&&File.Exists(beforeQa)){var build=JsonUtility.FromJson<Snapshot>(File.ReadAllText(beforeQa));saved.scenes=build.scenes;saved.enabled=build.enabled;}
  PersistSnapshot();
 }
 void PersistSnapshot(){Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/PreferenceSnapshot.json",JsonUtility.ToJson(saved,true));}
 void Restore(){
  if(restored||saved==null)return;restored=true;
  foreach(var p in saved.prefs){if(!p.exists)PlayerPrefs.DeleteKey(p.key);else if(p.kind==0)PlayerPrefs.SetString(p.key,p.value);else if(p.kind==1)PlayerPrefs.SetInt(p.key,int.Parse(p.value,CultureInfo.InvariantCulture));else PlayerPrefs.SetFloat(p.key,float.Parse(p.value,CultureInfo.InvariantCulture));}
  if(!string.IsNullOrEmpty(saved.testProfile))foreach(var suffix in new[]{".PlayerId",".Name",".NameComplete",".BirthDate",".Complete"})PlayerPrefs.DeleteKey(saved.testProfile+suffix);
  if(!string.IsNullOrEmpty(saved.testPlayerId))RoyalAdventureSaveStore.Clear(saved.testPlayerId);
  RoyalAdventureSession.PendingLaunch=null;
  EditorBuildSettings.scenes=saved.scenes.Select((p,i)=>new EditorBuildSettingsScene(p,saved.enabled[i])).ToArray();
  PlayerPrefs.Save();AudioListener.volume=PlayerPrefs.GetFloat("AM.Royal.Master",.8f);
  if(u){u.playerId=PlayerPrefs.GetString("AM.Royal.PlayerId","");u.language=PlayerPrefs.GetInt("AM.Royal.Language",0);u.nickname.SetTextWithoutNotify(PlayerPrefs.GetString("AM.Royal.Nickname",""));u.age.SetTextWithoutNotify(PlayerPrefs.GetInt("AM.Royal.Age",0).ToString());u.RefreshText();}
 }
 void OnDestroy(){Restore();}
 void Check(bool value,string label){results.Add((value?"PASS: ":"FAIL: ")+label);}
 bool Click(string name){
  var b=u.Find<UnityEngine.UI.Button>(name);if(!b||!b.isActiveAndEnabled||!b.interactable)return false;
  Canvas.ForceUpdateCanvases();var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,b.transform.position),button=PointerEventData.InputButton.Left};
  var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);if(hits.Count==0)return false;
  var target=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);if(target!=b.gameObject)return false;
  ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);return true;
 }
 IEnumerator Settle(){yield return new WaitForSecondsRealtime(.45f);Canvas.ForceUpdateCanvases();}
 IEnumerator Capture(string name){yield return Settle();ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");yield return new WaitForSecondsRealtime(.18f);}
 void Resolution(int width,int height){
  var asm=typeof(Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSize");var kind=asm.GetType("UnityEditor.GameViewSizeType");var sizes=asm.GetType("UnityEditor.GameViewSizes");
  var single=typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null,null);
  var group=sizes.GetMethod("GetGroup").Invoke(single,new object[]{0});
  group.GetType().GetMethod("AddCustomSize").Invoke(group,new object[]{Activator.CreateInstance(type,new object[]{Enum.ToObject(kind,1),width,height,"Royal onboarding QA "+width+"x"+height})});
  int n=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);var gt=asm.GetType("UnityEditor.GameView");
  gt.GetProperty("selectedSizeIndex",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(EditorWindow.GetWindow(gt),n-1,null);
 }
 bool ControlsInBounds(){
  Canvas.ForceUpdateCanvases();var corner=new Vector3[4];
  foreach(var control in u.GetComponentsInChildren<UnityEngine.UI.Selectable>()){
   if(!control.gameObject.activeInHierarchy||!control.isActiveAndEnabled)continue;
   ((RectTransform)control.transform).GetWorldCorners(corner);
   foreach(var c in corner){var p=RectTransformUtility.WorldToScreenPoint(null,c);if(p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)return false;}
  }
  return true;
 }
 public void Begin(){
  if(saved!=null)return;u=GetComponent<RoyalUI>();f=GetComponent<RoyalAccountFlow>();originalScene=SceneManager.GetActiveScene().path;
  SaveSnapshot();StartCoroutine(RunSafely());
 }
 IEnumerator RunSafely(){
  var run=Run();while(true){bool next;object value=null;try{next=run.MoveNext();if(next)value=run.Current;}catch(Exception e){failure=e.ToString();Check(false,"Unexpected test failure: "+e.Message);break;}if(!next)break;yield return value;}
  Restore();File.WriteAllLines(Dir+"/OnboardingChecks.txt",results);completed=true;
  Debug.Log("Royal onboarding checks: "+results.Count(r=>r.StartsWith("PASS"))+"/"+results.Count+"; preference/build settings restored.");
 }
 IEnumerator Run(){
  Application.runInBackground=true;Resolution(1920,1080);yield return Settle();
  PlayerPrefs.DeleteKey("AM.Account.ActiveProvider");PlayerPrefs.SetString("AM.Account.GuestId","AM-"+Guid.NewGuid().ToString("N").Substring(0,12).ToUpperInvariant());
  u.SetLanguage(0);f.ResumeSavedAccount();yield return Settle();
  Check(u.currentScreen=="Account"&&!u.home.activeSelf,"First launch opens account choice before Home");
  u.Show("Home");Check(u.currentScreen=="Account","Home is guarded before account setup");
  Check(ControlsInBounds(),"Account controls in bounds at 1920x1080");
  Check(Click("GoogleAccountButton"),"Google button is reachable");yield return Settle();
  Check(u.currentScreen=="Account"&&string.IsNullOrEmpty(f.CurrentIdentity)&&f.accountStatus.text==f.Translate("googleUnavailable"),"Unconfigured Google cannot create a false authenticated profile");
  Check(Click("FacebookAccountButton"),"Facebook button is reachable");yield return Settle();
  Check(u.currentScreen=="Account"&&string.IsNullOrEmpty(f.CurrentIdentity)&&f.accountStatus.text==f.Translate("facebookUnavailable"),"Unconfigured Facebook shows a useful message");
  f.ResumeSavedAccount();yield return Capture("Account1920");
  Check(Click("GuestAccountButton"),"Guest button is reachable");yield return Settle();
  saved.testProfile=f.CurrentProfilePrefix;saved.testPlayerId=u.playerId;PersistSnapshot();
  Check(u.currentScreen=="Profile"&&f.CurrentProvider=="Guest","Guest opens separate Name page");
  Check(f.Translate("namePrompt")=="King Cholan wants to know your name","Exact English name question");
  u.nickname.text="x";Check(Click("ProfileContinue"),"Name Next reachable");yield return Settle();
  Check(u.currentScreen=="Profile"&&f.nameStatus.text==f.Translate("nameError"),"Short name rejected clearly");
  u.nickname.text="Castro@";Click("ProfileContinue");yield return Settle();Check(u.currentScreen=="Profile","Unsupported name punctuation rejected");
  u.nickname.text="Castro";yield return Capture("Name1920");
  Check(ControlsInBounds(),"Name controls in bounds at 1920x1080");
  Click("ProfileContinue");yield return Settle();
  Check(u.currentScreen=="AgeSetup"&&PlayerPrefs.GetString(saved.testProfile+".Name")=="Castro","Name saved, Next opens Age page");
  Check(f.Translate("agePrompt")=="King Cholan wants to know your age","Exact English age question");
  Check(Click("AgeCompleteButton"),"Complete setup reachable");yield return Settle();
  Check(u.currentScreen=="AgeSetup"&&f.ageStatus.text==f.Translate("dobError"),"Incomplete date rejected clearly");
  var today=DateTime.Today;f.SelectDate(today.Day,today.Month,today.Year);Click("AgeCompleteButton");yield return Settle();
  Check(u.currentScreen=="AgeSetup"&&!f.IsOnboarded,"Date below one-year age cannot complete setup");
  f.SelectDate(29,2,2000);Check(f.day.value==29&&f.day.options.Count==30,"Leap-year February supports day 29");
  f.year.value=today.Year-2001+1;yield return null;Check(f.day.value==28&&f.day.options.Count==29,"Non-leap year safely clamps February to day 28");
  f.SelectDate(18,8,2000);yield return Capture("Age1920");
  Check(f.TryDate(out var birth,out var a)&&birth==new DateTime(2000,8,18)&&a==RoyalAccountFlow.CalculateAge(birth,today),"DOB computes age accurately");
  Check(ControlsInBounds(),"Age controls in bounds at 1920x1080");
  f.month.Show();yield return Settle();Check(f.month.transform.Find("Dropdown List")!=null,"DOB month dropdown opens");f.month.Hide();yield return Settle();
  for(int locale=1;locale<=2;locale++){
   f.ageLanguage.value=locale;yield return Settle();
   Check(u.Find<TMP_Text>("A_agePrompt").text==f.Translate("agePrompt"),"Age label immediately localized: "+locale);
   yield return Capture(locale==1?"AgeTamil1920":"AgeSinhala1920");
   Click("AgeBackButton");yield return Settle();Check(u.currentScreen=="Profile","Age Back returns to Name: "+locale);
   Check(u.Find<TMP_Text>("A_namePrompt").text==f.Translate("namePrompt"),"Name label immediately localized: "+locale);
   u.nickname.SetTextWithoutNotify(locale==1?"காஸ்ட்ரோ":"කැස්ට්‍රෝ");yield return Capture(locale==1?"NameTamil1920":"NameSinhala1920");
   Check(RoyalAccountFlow.IsValidName(u.nickname.text),"Indic player name accepted: "+locale);
   Check(u.nickname.textComponent.canvasRenderer.GetAlpha()==0&&u.nickname.textComponent.GetComponentsInChildren<TMP_SubMeshUI>(true).All(x=>x.canvasRenderer.GetAlpha()==0),"Native Indic input has no duplicate TMP glyph rendering: "+locale);
   u.nickname.SetTextWithoutNotify("Castro");Click("ProfileContinue");yield return Settle();
  }
  u.SetLanguage(0);f.SelectDate(18,8,2000);Click("AgeCompleteButton");yield return Settle();
  Check(f.IsOnboarded&&u.currentScreen=="Home"&&u.home.activeSelf,"Completed account opens the Main Menu");
  Check(PlayerPrefs.GetString(saved.testProfile+".BirthDate")=="2000-08-18"&&PlayerPrefs.GetInt(saved.testProfile+".Complete")==1,"DOB and onboarding state saved per account");
  Check(u.playerId.StartsWith("AM-")&&u.playerId==PlayerPrefs.GetString("AM.Royal.PlayerId"),"Local Player ID persists");
  yield return Capture("Home1920");
  Check(Click("PlayButton"),"Home Play reachable");yield return Settle();
  var menu=u.GetComponent<RoyalPlayMenu>();
  Check(u.currentScreen=="PlayOptions"&&!menu.continueButton.interactable,"Play opens CONTINUE / NEW GAME, with Continue disabled without a save");
  var brand=u.GetComponent<ReferenceUIStyle>();Check(brand.logo.sizeDelta==new Vector2(645,315)&&brand.logo.anchoredPosition==new Vector2(0,325),"Play options keeps exactly the Home branding size and position");
  Check(menu.continueButton.GetComponent<UnityEngine.UI.Image>().sprite==u.Find<UnityEngine.UI.Button>("PlayButton").GetComponent<UnityEngine.UI.Image>().sprite,"Continue reuses the identical gold button sprite");
  yield return Capture("PlayOptions1920");
  Check(Click("NewAdventureButton"),"New Game is reachable");yield return Settle();
  Check(u.currentScreen=="PlayOptions"&&menu.status.text==u.T("adventureUnavailable"),"Missing new-game level is reported on Play options");
  RoyalAdventureSaveStore.SaveCheckpoint(u.playerId,"QA_Saved_Level_Missing","{\"checkpoint\":\"qa_saved\"}");
  u.Show("PlayOptions");yield return Settle();Check(menu.continueButton.interactable,"Real checkpoint data enables Continue");
  Check(!RoyalAdventureSaveStore.TryLoad("AM-OTHER-QA-PLAYER",out var otherSave),"Adventure save is scoped to the player");
  Check(Click("ContinueAdventureButton"),"Continue is reachable with a saved checkpoint");yield return Settle();
  Check(u.currentScreen=="PlayOptions"&&menu.status.text==menu.Translate("savedLevelUnavailable"),"Unavailable saved level is reported without erasing progress");
  Click("NewAdventureButton");yield return Settle();Check(u.currentScreen=="NewGameConfirm","Existing save triggers new-game replacement confirmation");
  yield return Capture("NewGameConfirm1920");
  Click("CancelNewAdventure");yield return Settle();Check(u.currentScreen=="PlayOptions"&&RoyalAdventureSaveStore.TryLoad(u.playerId,out otherSave),"Cancel preserves the saved adventure");
  Click("NewAdventureButton");yield return Settle();Click("ConfirmNewAdventure");yield return Settle();
  Check(u.currentScreen=="PlayOptions"&&RoyalAdventureSaveStore.TryLoad(u.playerId,out otherSave),"Missing destination cannot erase a saved adventure");
  PlayerPrefs.SetString(RoyalAdventureSaveStore.StorageKey(u.playerId),"{broken json");u.Show("PlayOptions");yield return Settle();Check(!menu.continueButton.interactable,"Malformed checkpoint does not enable Continue");
  RoyalAdventureSaveStore.Clear(u.playerId);
  for(int locale=1;locale<=2;locale++){u.SetLanguage(locale);u.Show("PlayOptions");yield return Settle();Check(u.Find<TMP_Text>("P_newAdventure").text==menu.Translate("newAdventure")&&u.Find<TMP_Text>("P_continueAdventure").text==menu.Translate("continueAdventure"),"Continue/New Game localized: "+locale);yield return Capture(locale==1?"PlayOptionsTamil1920":"PlayOptionsSinhala1920");}
  Check(menu.ExtraCharacters().Where(c=>c>=0x0B80&&c<=0x0DFF).Distinct().All(c=>u.font.HasCharacter(c,true,false)),"Play menu Tamil/Sinhala glyph coverage");
  u.SetLanguage(0);menu.Open();yield return Settle();
  Check(Click("PlayOptionsBack"),"Play options Back is reachable");yield return Settle();Check(u.currentScreen=="Home","Play options Back returns Home");
  Click("HomeGuideButton");yield return Settle();Check(u.currentScreen=="Guide","How to Play still opens");
  var scroll=u.guide.GetComponentInChildren<UnityEngine.UI.ScrollRect>();Check(scroll.content.childCount==9,"Nine gameplay controls preserved");
  yield return Capture("Guide1920");Click("GuideBack");yield return Settle();Check(u.currentScreen=="Home","Guide Back returns to Main Menu");
  Click("SettingsButton");yield return Settle();u.master.value=.36f;u.music.value=.42f;u.effects.value=.61f;
  Check(Mathf.Approximately(PlayerPrefs.GetFloat("AM.Royal.Master"),.36f)&&Mathf.Approximately(PlayerPrefs.GetFloat("AM.Royal.Music"),.42f)&&Mathf.Approximately(PlayerPrefs.GetFloat("AM.Royal.Effects"),.61f),"Audio settings persist");
  yield return Capture("Settings1920");Click("SettingsBack");yield return Settle();
  var hover=u.Find<UnityEngine.UI.Button>("PlayButton");ExecuteEvents.Execute(hover.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler);yield return Settle();Check(hover.transform.localScale.x>1.01f,"Gold button hover animation remains");ExecuteEvents.Execute(hover.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerExitHandler);
  Click("ExitButton");yield return Settle();Check(u.currentScreen=="Exit","Exit dialog opens");Click("CancelExit");yield return Settle();Check(u.currentScreen=="Home","Exit Cancel returns Home");
  f.ResumeSavedAccount();yield return Settle();Check(f.IsOnboarded&&u.currentScreen=="Home"&&u.nickname.text=="Castro","Returning completed Guest skips onboarding");
  Click("SettingsButton");yield return Settle();Check(Click("ManageAccountButton"),"Change Account control reachable");yield return Settle();Check(u.currentScreen=="Account"&&!f.IsOnboarded,"Change Account returns to provider choice");
  f.accountLanguage.value=1;yield return Capture("AccountTamil1920");Check(u.Find<TMP_Text>("A_accountTitle").text==f.Translate("accountTitle"),"Account Tamil language updates");
  f.accountLanguage.value=2;yield return Capture("AccountSinhala1920");Check(u.Find<TMP_Text>("A_accountTitle").text==f.Translate("accountTitle"),"Account Sinhala language updates");
  u.SetLanguage(0);Click("GuestAccountButton");yield return Settle();Check(u.currentScreen=="Home"&&f.IsOnboarded,"Same Guest retains saved profile after account change");
  var chars=f.ExtraCharacters().Where(c=>c>=0x0B80&&c<=0x0DFF).Distinct().ToArray();
  Check(chars.All(c=>u.font.HasCharacter(c,true,false)),"TMP fallback covers all new Tamil and Sinhala phrase glyphs");
  Check(u.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,"No missing scripts");
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"Exactly one EventSystem before scene load");
  Resolution(1280,720);yield return Settle();
  foreach(var screen in new[]{"Home","PlayOptions","NewGameConfirm","Profile","AgeSetup","Settings","Guide","Account"}){
   u.Show(screen);yield return Settle();Check(ControlsInBounds(),screen+" controls in bounds at 1280x720");yield return Capture(screen+"1280");
  }
  u.Show("Home");Resolution(1920,1080);yield return Settle();
  // A clearly labeled QA target, never shipped or presented as gameplay.
  var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==QaScene))build.Add(new EditorBuildSettingsScene(QaScene,true));EditorBuildSettings.scenes=build.ToArray();
  u.gameplayScene="RoyalOnboardingLoadTarget_QA";Check(Click("PlayButton"),"Play choice opens before game loading");yield return Settle();
  Check(Click("NewAdventureButton"),"New Game launches the assigned scene");yield return null;
  Check(f.loadingPage.activeSelf,"Play shows a blocking loading overlay");
  float until=Time.realtimeSinceStartup+15;while(SceneManager.GetActiveScene().path!=QaScene&&Time.realtimeSinceStartup<until)yield return null;yield return Settle();
  Check(SceneManager.GetActiveScene().path==QaScene&&u.currentScreen=="Preview"&&u.hud.activeSelf&&!u.profile.activeSelf&&!u.characters.activeSelf&&!u.guide.activeSelf,"Play loads the assigned scene directly and displays HUD only");
  Check(!f.loadingPage.activeSelf&&!u.Find<RectTransform>("Atmosphere").gameObject.activeSelf,"Loading overlay and menu background close after scene load");
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"Gameplay EventSystem handoff avoids duplicate active systems");
  u.hudLanguage.value=1;yield return Settle();Check(u.language==1,"Gameplay HUD changes language");u.hudLanguage.value=2;yield return Settle();Check(u.language==2,"Gameplay HUD supports Sinhala");
  Check(RoyalAdventureSession.PendingLaunch!=null&&RoyalAdventureSession.PendingLaunch.Mode==RoyalAdventureLaunchMode.NewGame,"Gameplay receives a New Game launch request");
  string checkpointPayload="{\"checkpoint\":\"qa_entrance\",\"health\":82}";
  RoyalAdventureSaveStore.SaveCheckpoint(u.playerId,QaScene,checkpointPayload);
  u.Find<RectTransform>("Atmosphere").gameObject.SetActive(true);u.SetLanguage(0);u.Show("Home");yield return Settle();
  Click("PlayButton");yield return Settle();Check(menu.continueButton.interactable,"Continue enabled after gameplay writes a checkpoint");
  Click("ContinueAdventureButton");yield return Settle();while(f.loadingPage.activeSelf)yield return null;yield return Settle();
  Check(RoyalAdventureSession.PendingLaunch!=null&&RoyalAdventureSession.PendingLaunch.Mode==RoyalAdventureLaunchMode.Continue&&RoyalAdventureSession.PendingLaunch.CheckpointJson==checkpointPayload,"Continue loads the saved scene and passes exact checkpoint data to gameplay");
  Check(RoyalAdventureSaveStore.TryLoad(u.playerId,out var savedProgress)&&savedProgress.checkpointJson==checkpointPayload,"Continue preserves saved checkpoint");
  u.Find<RectTransform>("Atmosphere").gameObject.SetActive(true);u.Show("Home");yield return Settle();Click("PlayButton");yield return Settle();Click("NewAdventureButton");yield return Settle();
  Check(u.currentScreen=="NewGameConfirm","New Game asks before replacing the existing checkpoint");Click("ConfirmNewAdventure");yield return Settle();while(f.loadingPage.activeSelf)yield return null;yield return Settle();
  Check(!RoyalAdventureSaveStore.TryLoad(u.playerId,out savedProgress)&&RoyalAdventureSession.PendingLaunch.Mode==RoyalAdventureLaunchMode.NewGame,"Confirmed New Game clears only the adventure checkpoint after successful scene load");
  Check(PlayerPrefs.GetString("AM.Royal.Nickname")=="Castro"&&PlayerPrefs.GetInt("AM.Royal.Age")==RoyalAccountFlow.CalculateAge(new DateTime(2000,8,18),DateTime.Today),"New Game preserves player profile");
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"Repeated New Game/Continue scene loads retain one EventSystem");
  u.gameplayScene="";yield return Capture("QA_DirectLoadHUD");
 }
}
}
#endif


