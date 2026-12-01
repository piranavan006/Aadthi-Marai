using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace AadthiMarai.Royal {
public sealed class RoyalPlayMenu : MonoBehaviour {
 public RoyalUI ui;
 public RoyalAccountFlow account;
 public GameObject page,newGameConfirmation;
 public Button continueButton,newGameButton,backButton,confirmNewButton,cancelNewButton;
 public TMP_Text status;
 bool initialized;
 string statusKey="",nameError="";
 TMP_InputField slotName;
 TMP_Text nameErrorText;
 RectTransform slotsContent;
 GameObject slotsView;
 GameObject slotDetails;
 TMP_Text detailsTitle,detailsBody,detailsDeleteLabel;
 string selectedSlot;
 readonly Dictionary<string,string[]> phrases=new Dictionary<string,string[]> {
 {"continueAdventure",new[]{"CONTINUE","தொடரவும்","ඉදිරියට යන්න"}},
 {"newAdventure",new[]{"NEW GAME","புதிய விளையாட்டு","නව ක්‍රීඩාව"}},
 {"noAdventureSave",new[]{"No saved adventure yet. Choose NEW GAME to begin.","சேமித்த பயணம் இன்னும் இல்லை.","තවම සුරැකි ගමනක් නැත."}},
 {"replaceAdventureTitle",new[]{"NAME YOUR NEW GAME","புதிய விளையாட்டுக்குப் பெயர் கொடுங்கள்","නව ක්‍රීඩාව නම් කරන්න"}},
 {"replaceAdventureBody",new[]{"Your other saved games will stay safe.","மற்ற சேமிப்புகள் பாதுகாப்பாக இருக்கும்.","ඔබේ අනෙකුත් සුරැකුම් ආරක්ෂිතයි."}},
 {"slotHint",new[]{"Enter a game name...","விளையாட்டின் பெயர்...","ක්‍රීඩාවේ නම..."}},
 {"slotInvalid",new[]{"Enter a name of 1–24 characters.","1–24 எழுத்துகளில் பெயர் எழுதவும்.","අකුරු 1–24 ක නමක් ඇතුළත් කරන්න."}},
 {"slotDuplicate",new[]{"A saved game already has this name.","இந்தப் பெயரில் ஒரு சேமிப்பு உள்ளது.","මෙම නමින් ක්‍රීඩාවක් දැනටමත් ඇත."}},
 {"solvedCount",new[]{"PUZZLES COMPLETED: ","முடித்த புதிர்கள்: ","සම්පූර්ණ කළ ප්‍රහේලිකා: "}},
 {"firstPuzzle",new[]{"First puzzle", "முதல் புதிர்", "පළමු ප්‍රහේලිකාව"}},
 {"gatePuzzle",new[]{"Temple gate", "கோயில் வாயில்", "දේවාල දොරටුව"}},
 {"roomPuzzle",new[]{"Clue chamber", "தடய அறை", "ඉඟි කාමරය"}},
 {"done",new[]{"Completed", "முடித்தது", "සම්පූර්ණයි"}},
 {"notDone",new[]{"Not completed", "முடிக்கவில்லை", "සම්පූර්ණ කර නැත"}},
 {"deleteSave",new[]{"DELETE ","நீக்கு ","මකන්න "}},
 {"closeDetails",new[]{"BACK","பின்செல்","ආපසු"}},
 {"savedLevelUnavailable",new[]{"The saved adventure level is not available in this build.","சேமித்த பயணத்தின் நிலை இந்தப் பதிப்பில் இல்லை.","සුරැකි මට්ටම මෙම අනුවාදයේ නොමැත."}},
 {"unsupportedSave",new[]{"This saved adventure cannot be restored in this version.","சேமித்த பயணத்தை இந்தப் பதிப்பில் தொடர முடியவில்லை.","මෙම සුරැකුම ප්‍රතිසාධනය කළ නොහැක."}}
 };
 public string Translate(string key){return phrases.TryGetValue(key,out var p)?p[Mathf.Clamp(ui?ui.language:0,0,2)]:key;}
 public string ExtraCharacters(){var s="";foreach(var p in phrases.Values)foreach(var t in p)s+=t;return s;}
 public void Initialize(){
  if(initialized)return;initialized=true;
  if(continueButton){((RectTransform)continueButton.transform).anchoredPosition=new Vector2(0,18);continueButton.onClick.AddListener(ContinueAdventure);}
  if(newGameButton){((RectTransform)newGameButton.transform).anchoredPosition=new Vector2(0,-116);newGameButton.onClick.AddListener(NewAdventure);}
  if(backButton){((RectTransform)backButton.transform).anchoredPosition=new Vector2(0,-250);foreach(var t in backButton.GetComponentsInChildren<TMP_Text>(true))if(t.name=="L_back"||t.name=="P_back"||t.name=="L_how"){t.name="L_how";t.text=ui.T("how");}backButton.onClick.AddListener(()=>{statusKey="";ui.OpenGuide("PlayOptions");});}
  if(confirmNewButton)confirmNewButton.onClick.AddListener(StartNewAdventure);
  if(cancelNewButton)cancelNewButton.onClick.AddListener(Open);
  RefreshText();
 }
 void BuildNameInput(){
  if(!ui.nickname||!newGameConfirmation)return;
  slotName=Instantiate(ui.nickname,newGameConfirmation.transform,false);slotName.name="NamedSaveInput";
  var r=(RectTransform)slotName.transform;r.anchoredPosition=new Vector2(0,-30);r.sizeDelta=new Vector2(720,80);
  slotName.characterLimit=24;slotName.contentType=TMP_InputField.ContentType.Standard;slotName.SetTextWithoutNotify("");
  slotName.onValueChanged.RemoveAllListeners();slotName.onEndEdit.RemoveAllListeners();slotName.onSubmit.RemoveAllListeners();
  slotName.onValueChanged.AddListener(_=>{nameError="";if(nameErrorText)nameErrorText.text="";});
  var label=slotName.placeholder as TMP_Text;if(label)label.name="NamedSavePlaceholder";
  var existing=newGameConfirmation.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="ExitStatus");
  if(existing){nameErrorText=existing;existing.name="NamedSaveError";existing.gameObject.SetActive(true);((RectTransform)existing.transform).anchoredPosition=new Vector2(0,-130);}
 }
 void BuildSlotsView(){
  slotsView=new GameObject("NamedSavedGames",typeof(RectTransform),typeof(ScrollRect));slotsView.transform.SetParent(page.transform,false);
  var root=(RectTransform)slotsView.transform;root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=new Vector2(0,-215);root.sizeDelta=new Vector2(700,96);
  var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D));viewport.transform.SetParent(root,false);viewport.GetComponent<Image>().color=Color.clear;
  var vr=(RectTransform)viewport.transform;vr.anchorMin=Vector2.zero;vr.anchorMax=Vector2.one;vr.offsetMin=vr.offsetMax=Vector2.zero;
  var content=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter));content.transform.SetParent(vr,false);slotsContent=(RectTransform)content.transform;
  slotsContent.anchorMin=new Vector2(0,1);slotsContent.anchorMax=Vector2.one;slotsContent.pivot=new Vector2(.5f,1);slotsContent.anchoredPosition=Vector2.zero;slotsContent.sizeDelta=Vector2.zero;
  var layout=content.GetComponent<VerticalLayoutGroup>();layout.childAlignment=TextAnchor.UpperCenter;layout.spacing=10;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
  content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
  var scroll=slotsView.GetComponent<ScrollRect>();scroll.viewport=vr;scroll.content=slotsContent;scroll.horizontal=false;scroll.vertical=true;scroll.scrollSensitivity=40;scroll.movementType=ScrollRect.MovementType.Clamped;
 }
 void BuildSaveDetails(){
  slotDetails=new GameObject("SaveDetailsOverlay",typeof(RectTransform),typeof(Image));slotDetails.transform.SetParent(page.transform,false);
  var overlay=(RectTransform)slotDetails.transform;overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
  slotDetails.GetComponent<Image>().color=new Color(0,0,0,.82f);slotDetails.SetActive(false);
  var panel=Instantiate(newGameConfirmation,slotDetails.transform,false);panel.name="SaveDetailsPanel";panel.SetActive(true);
  var group=panel.GetComponent<CanvasGroup>();if(group){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}
  foreach(var field in panel.GetComponentsInChildren<TMP_InputField>(true))field.gameObject.SetActive(false);
  foreach(var text in panel.GetComponentsInChildren<TMP_Text>(true)){
   if(text.name=="P_replaceAdventureTitle"){detailsTitle=text;text.name="SaveDetailsTitle";text.richText=false;}
   else if(text.name=="P_replaceAdventureBody"){detailsBody=text;text.name="SaveDetailsBody";text.richText=false;text.enableAutoSizing=true;text.fontSizeMin=20;text.fontSizeMax=30;((RectTransform)text.transform).sizeDelta=new Vector2(920,210);}
   else if(text.name=="NamedSaveError")text.gameObject.SetActive(false);
  }
  foreach(var button in panel.GetComponentsInChildren<Button>(true)){
   if(button.name=="CancelNewAdventure"){
    button.onClick.RemoveAllListeners();button.onClick.AddListener(ui.PlayPaperButtonSound);button.onClick.AddListener(()=>slotDetails.SetActive(false));
    foreach(var text in button.GetComponentsInChildren<TMP_Text>(true))if(text.name=="L_cancel"){text.name="SaveDetailsBack";text.text=Translate("closeDetails");}
   }else if(button.name=="ConfirmNewAdventure"){
    button.onClick.RemoveAllListeners();button.onClick.AddListener(ui.PlayPaperButtonSound);button.onClick.AddListener(DeleteSelectedSlot);
    foreach(var text in button.GetComponentsInChildren<TMP_Text>(true))if(text.name=="P_newAdventure"){detailsDeleteLabel=text;text.name="SaveDetailsDeleteLabel";text.richText=false;text.enableAutoSizing=true;text.fontSizeMin=15;text.fontSizeMax=28;}
   }
  }
 }
 void ShowSlotDetails(string id){
  var slot=SavedSlots().FirstOrDefault(s=>s.id==id);
  if(slot==null||!RoyalAdventureSaveStore.TryLoad(id,out var save)||!RoyalAdventureCheckpoint.TryParse(save.checkpointJson,out var data))return;
  selectedSlot=id;bool first=RoyalAdventureCheckpoint.HasActuallySolvedFirstPuzzle(save.checkpointJson);int count=(first?1:0)+(data.outerGateSolved?1:0)+(data.muralPuzzleSolved?1:0);
  if(detailsTitle)detailsTitle.text=slot.name;
  if(detailsBody)detailsBody.text=Translate("solvedCount")+count+"\n"+Translate("firstPuzzle")+": "+Translate(first?"done":"notDone")+"   •   "+Translate("gatePuzzle")+": "+Translate(data.outerGateSolved?"done":"notDone")+"\n"+Translate("roomPuzzle")+": "+Translate(data.muralPuzzleSolved?"done":"notDone");
  if(detailsDeleteLabel)detailsDeleteLabel.text=Translate("deleteSave")+slot.name;
  slotDetails.SetActive(true);slotDetails.transform.SetAsLastSibling();
 }
 void DeleteSelectedSlot(){
  if(string.IsNullOrEmpty(selectedSlot))return;
  RoyalAdventureSaveStore.DeleteNamedSlot(ui.playerId,selectedSlot);selectedSlot=null;slotDetails.SetActive(false);RefreshText();
 }
 bool CanEnter(){return ui!=null;}
 List<RoyalAdventureSaveStore.NamedSlot> SavedSlots(){return RoyalAdventureSaveStore.GetNamedSlots(ui.playerId).Where(s=>s!=null&&RoyalAdventureSaveStore.TryLoad(s.id,out var save)&&RoyalAdventureCheckpoint.HasActuallySolvedFirstPuzzle(save.checkpointJson)).ToList();}
 bool HasOriginal(){return RoyalAdventureSaveStore.TryLoad(ui.playerId,out var save)&&RoyalAdventureCheckpoint.HasCompletedFirstPuzzle(save.checkpointJson);}
 public void Open(){if(!CanEnter())return;statusKey="";if(slotDetails)slotDetails.SetActive(false);ui.Show("PlayOptions");}
 public void ContinueAdventure(){ContinueSlot(ui.playerId);}
 void ContinueSlot(string slot){
  if(!CanEnter())return;
  if(!RoyalAdventureSaveStore.TryLoad(slot,out var save)){statusKey="noAdventureSave";ui.Show("PlayOptions");return;}
  if(!RoyalAdventureCheckpoint.HasCompletedFirstPuzzle(save.checkpointJson)){statusKey="unsupportedSave";ui.Show("PlayOptions");return;}
  Launch(RoyalAdventureLaunchMode.Continue,slot,save.scene,save.checkpointJson);
 }
 public void NewAdventure(){
  if(!CanEnter())return;
  // The first journey owns Continue. Once it has a checkpoint, every
  // subsequent New Game runs in a separate, non-saving temporary slot.
  var slot=RoyalAdventureSaveStore.TryLoad(ui.playerId,out var existing)
      ?RoyalAdventureSaveStore.TemporarySlot(ui.playerId):ui.playerId;
  Launch(RoyalAdventureLaunchMode.NewGame,slot,ui.gameplayScene,null);
 }
 public void StartNewAdventure(){
  NewAdventure();
 }
 void Launch(RoyalAdventureLaunchMode mode,string slot,string scene,string payload){
  statusKey="";
  if(string.IsNullOrWhiteSpace(scene)||!Application.CanStreamedLevelBeLoaded(scene)){statusKey=mode==RoyalAdventureLaunchMode.Continue?"savedLevelUnavailable":"adventureUnavailable";ui.Show("PlayOptions");return;}
  RoyalAdventureSaveStore.SetActiveSlot(ui.playerId,slot);
  RoyalAdventureSession.PendingLaunch=new RoyalAdventureLaunch(mode,slot,scene,payload);
  ui.LoadAdventureDirectly(scene);
 }
 public void HandleSceneLoaded(Scene scene){var request=RoyalAdventureSession.PendingLaunch;if(request!=null&&request.Mode==RoyalAdventureLaunchMode.NewGame&&(request.Scene==scene.name||request.Scene==scene.path))TempleGuardianMission.ResetAdventureProgress();}
 public void HandleLoadFailed(){RoyalAdventureSession.PendingLaunch=null;statusKey="adventureUnavailable";ui.Show("PlayOptions");}
 public void RefreshText(){
  if(!ui)return;
  foreach(var t in GetComponentsInChildren<TMP_Text>(true))if(t.name.StartsWith("P_"))t.text=Translate(t.name.Substring(2));
  if(slotName&&slotName.placeholder is TMP_Text hint)hint.text=Translate("slotHint");
  if(nameErrorText)nameErrorText.text=string.IsNullOrEmpty(nameError)?"":Translate(nameError);
  bool hasStored=RoyalAdventureSaveStore.TryLoad(ui.playerId,out var data),hasSave=hasStored&&RoyalAdventureCheckpoint.HasCompletedFirstPuzzle(data.checkpointJson);
  if(continueButton){continueButton.interactable=hasSave;foreach(var t in continueButton.GetComponentsInChildren<TMP_Text>(true))if(t.name=="P_continueAdventure")t.color=hasSave?new Color(1,.91f,.65f):new Color(.66f,.62f,.52f);}
  if(status)status.text=!string.IsNullOrEmpty(statusKey)?(statusKey=="adventureUnavailable"?ui.T(statusKey):Translate(statusKey)):(!hasSave?Translate(hasStored?"unsupportedSave":"noAdventureSave"):"");
 }
 void RebuildSlots(List<RoyalAdventureSaveStore.NamedSlot> saves){
  for(int i=slotsContent.childCount-1;i>=0;i--){var child=slotsContent.GetChild(i);child.gameObject.SetActive(false);if(Application.isPlaying)Destroy(child.gameObject);else DestroyImmediate(child.gameObject);}
  bool any=saves.Count>0;slotsView.SetActive(any);
  ((RectTransform)continueButton.transform).anchoredPosition=new Vector2(0,any?45:18);
  ((RectTransform)newGameButton.transform).anchoredPosition=new Vector2(0,any?-85:-116);
  ((RectTransform)backButton.transform).anchoredPosition=new Vector2(0,any?-345:-250);
  if(status){var sr=(RectTransform)status.transform;sr.anchoredPosition=new Vector2(sr.anchoredPosition.x,any?-475:-380);}
  foreach(var slot in saves){
   var row=new GameObject("SavedGameRow",typeof(RectTransform),typeof(HorizontalLayoutGroup),typeof(LayoutElement));row.transform.SetParent(slotsContent,false);
   var rowLayout=row.GetComponent<LayoutElement>();rowLayout.preferredHeight=92;rowLayout.minHeight=92;
   var horizontal=row.GetComponent<HorizontalLayoutGroup>();horizontal.spacing=10;horizontal.childControlWidth=true;horizontal.childControlHeight=true;horizontal.childForceExpandWidth=false;horizontal.childForceExpandHeight=true;
   var button=Instantiate(newGameButton,row.transform,false);button.name="NamedSaveButton";button.gameObject.SetActive(true);button.onClick.RemoveAllListeners();
   var layout=button.gameObject.AddComponent<LayoutElement>();layout.preferredWidth=600;layout.flexibleWidth=1;layout.minWidth=300;
   foreach(var t in button.GetComponentsInChildren<TMP_Text>(true))if(t.name.StartsWith("P_")||t.name.StartsWith("L_")){t.name="SavedGameName";t.richText=false;t.enableAutoSizing=true;t.fontSizeMin=18;t.fontSizeMax=32;t.text=slot.name;}
   string id=slot.id;button.onClick.AddListener(ui.PlayPaperButtonSound);button.onClick.AddListener(()=>ContinueSlot(id));
   var dots=new GameObject("SaveDetailsButton",typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement),typeof(Outline));dots.transform.SetParent(row.transform,false);
   dots.GetComponent<Image>().color=new Color(.09f,.07f,.04f,.96f);var edge=dots.GetComponent<Outline>();edge.effectColor=new Color(.75f,.54f,.19f,1);edge.effectDistance=new Vector2(2,2);
   var dl=dots.GetComponent<LayoutElement>();dl.preferredWidth=90;dl.minWidth=90;
   var label=new GameObject("Dots",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(dots.transform,false);
   var lr=(RectTransform)label.transform;lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;
   var text=label.GetComponent<TextMeshProUGUI>();text.font=ui.font;text.fontSize=36;text.color=new Color(1,.87f,.55f);text.alignment=TextAlignmentOptions.Center;text.text="...";text.raycastTarget=false;
   var details=dots.GetComponent<Button>();details.onClick.AddListener(ui.PlayPaperButtonSound);details.onClick.AddListener(()=>ShowSlotDetails(id));
  }
 }
 void OnDestroy(){RoyalAdventureSession.PendingLaunch=null;}
}
}
