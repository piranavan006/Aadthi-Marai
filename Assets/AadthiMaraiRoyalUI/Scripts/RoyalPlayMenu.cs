using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace AadthiMarai.Royal {
public sealed class RoyalPlayMenu : MonoBehaviour {
 public RoyalUI ui;
 public RoyalAccountFlow account;
 public GameObject page,newGameConfirmation;
 public UnityEngine.UI.Button continueButton,newGameButton,backButton,confirmNewButton,cancelNewButton;
 public TMP_Text status;
 bool initialized;
 string statusKey="";
 readonly Dictionary<string,string[]> phrases=new Dictionary<string,string[]> {
 {"continueAdventure",new[]{"CONTINUE","தொடரவும்","ඉදිරියට යන්න"}},
 {"newAdventure",new[]{"NEW GAME","புதிய விளையாட்டு","නව ක්‍රීඩාව"}},
 {"noAdventureSave",new[]{"No saved adventure yet. Choose NEW GAME to begin.","சேமித்த பயணம் இன்னும் இல்லை. தொடங்க புதிய விளையாட்டைத் தேர்ந்தெடுக்கவும்.","තවම සුරැකි ගමනක් නැත. ආරම්භ කිරීමට නව ක්‍රීඩාව තෝරන්න."}},
 {"replaceAdventureTitle",new[]{"BEGIN A NEW JOURNEY?","புதிய பயணத்தைத் தொடங்கவா?","නව ගමනක් අරඹන්නද?"}},
 {"replaceAdventureBody",new[]{"Your current adventure progress will be replaced. Your profile and settings will be kept.","தற்போதைய பயண முன்னேற்றம் மாற்றப்படும். உங்கள் விவரமும் அமைப்புகளும் பாதுகாக்கப்படும்.","වත්මන් ගමනේ ප්‍රගතිය ප්‍රතිස්ථාපනය වේ. ඔබේ පැතිකඩ සහ සැකසුම් සුරැකේ."}},
 {"savedLevelUnavailable",new[]{"The saved adventure level is not available in this build.","சேமித்த பயணத்தின் நிலை இந்தப் பதிப்பில் இல்லை.","සුරැකි ගමනේ මට්ටම මෙම අනුවාදයේ නොමැත."}}
 };
 public string Translate(string key){return phrases.TryGetValue(key,out var p)?p[Mathf.Clamp(ui?ui.language:0,0,2)]:key;}
 public string ExtraCharacters(){var s="";foreach(var p in phrases.Values)foreach(var t in p)s+=t;return s;}
 public void Initialize(){
  if(initialized)return;initialized=true;
  // The play page now has only NEW GAME and BACK; preserve existing saves until NEW GAME is confirmed.
  if(continueButton)continueButton.gameObject.SetActive(false);
  if(newGameButton){var r=(RectTransform)newGameButton.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-45f);}
  if(backButton){var r=(RectTransform)backButton.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-178f);}
  newGameButton.onClick.AddListener(NewAdventure);backButton.onClick.AddListener(()=>{statusKey="";ui.Show("Home");});
  confirmNewButton.onClick.AddListener(StartNewAdventure);cancelNewButton.onClick.AddListener(Open);RefreshText();
 }
 bool CanEnter(){
  if(account&&account.IsOnboarded)return true;
  if(account)ui.Show(account.GuardScreen("Home"));return false;
 }
 public void Open(){
  if(!CanEnter())return;statusKey="";ui.Show("PlayOptions");
 }
 public void ContinueAdventure(){
  if(!CanEnter())return;
  if(!RoyalAdventureSaveStore.TryLoad(ui.playerId,out var save)){statusKey="noAdventureSave";ui.Show("PlayOptions");return;}
  Launch(RoyalAdventureLaunchMode.Continue,save.scene,save.checkpointJson);
 }
 public void NewAdventure(){
  if(!CanEnter())return;
  if(RoyalAdventureSaveStore.TryLoad(ui.playerId,out var save)){statusKey="";ui.Show("NewGameConfirm");}
  else StartNewAdventure();
 }
 public void StartNewAdventure(){if(CanEnter())Launch(RoyalAdventureLaunchMode.NewGame,ui.gameplayScene,null);}
 void Launch(RoyalAdventureLaunchMode mode,string scene,string payload){
  statusKey="";
  if(string.IsNullOrWhiteSpace(scene)||!Application.CanStreamedLevelBeLoaded(scene)){
   statusKey=mode==RoyalAdventureLaunchMode.Continue?"savedLevelUnavailable":"adventureUnavailable";ui.Show("PlayOptions");return;
  }
  RoyalAdventureSession.PendingLaunch=new RoyalAdventureLaunch(mode,ui.playerId,scene,payload);
  ui.LoadAdventureDirectly(scene);
 }
 public void HandleSceneLoaded(Scene scene){
  var request=RoyalAdventureSession.PendingLaunch;
  if(request!=null&&request.Mode==RoyalAdventureLaunchMode.NewGame&&(request.Scene==scene.name||request.Scene==scene.path)){
   TempleGuardianMission.ResetAdventureProgress();
   RoyalAdventureSaveStore.Clear(request.PlayerId);
  }
 }
 public void HandleLoadFailed(){
  RoyalAdventureSession.PendingLaunch=null;statusKey="adventureUnavailable";ui.Show("PlayOptions");
 }
 public void RefreshText(){
  if(!ui)return;
  foreach(var t in GetComponentsInChildren<TMP_Text>(true))if(t.name.StartsWith("P_"))t.text=Translate(t.name.Substring(2));
  bool hasSave=RoyalAdventureSaveStore.TryLoad(ui.playerId,out var data);
  if(continueButton){
   continueButton.interactable=hasSave;
   foreach(var t in continueButton.GetComponentsInChildren<TMP_Text>(true))if(t.name=="P_continueAdventure")t.color=hasSave?new Color(1,.91f,.65f):new Color(.66f,.62f,.52f);
  }
  if(status)status.text=!string.IsNullOrEmpty(statusKey)?(statusKey=="adventureUnavailable"?ui.T(statusKey):Translate(statusKey)):"";
 }
 void OnDestroy(){RoyalAdventureSession.PendingLaunch=null;}
}
}

