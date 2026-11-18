#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AadthiMarai.Royal {
public static class RoyalPlayMenuBuilder {
 const string Root="Assets/AadthiMaraiRoyalUI";
 static RoyalUI ui;
 static RectTransform R(string name,Transform parent,float x,float y,float width,float height){
  var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,height);return r;
 }
 static UnityEngine.UI.Button CloneButton(string source,string name,string key,Transform parent,float y){
  var b=UnityEngine.Object.Instantiate(ui.Find<UnityEngine.UI.Button>(source).gameObject,parent,false).GetComponent<UnityEngine.UI.Button>();b.name=name;((RectTransform)b.transform).anchoredPosition=new Vector2(0,y);
  foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))if(t.name.StartsWith("L_")){t.name="P_"+key;t.text=key;}
  return b;
 }
 public static string Apply(){
  if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode before changing the saved UI.");
  ui=UnityEngine.Object.FindFirstObjectByType<RoyalUI>();if(!ui||ui.GetComponent<RoyalPlayMenu>())throw new InvalidOperationException("Royal UI missing or Play menu already installed.");
  var menu=ui.gameObject.AddComponent<RoyalPlayMenu>();menu.ui=ui;menu.account=ui.GetComponent<RoyalAccountFlow>();
  menu.page=R("PlayOptions",ui.transform,0,0,1920,1080).gameObject;menu.page.AddComponent<CanvasGroup>();menu.page.AddComponent<RoyalReveal>();
  menu.continueButton=CloneButton("PlayButton","ContinueAdventureButton","continueAdventure",menu.page.transform,18);
  menu.newGameButton=CloneButton("HomeGuideButton","NewAdventureButton","newAdventure",menu.page.transform,-116);
  // Reuse the existing play arrow for both adventure actions.
  var arrow=ui.Find<UnityEngine.UI.Button>("PlayButton").transform.Find("ReferenceMenuIcon").GetComponent<UnityEngine.UI.Image>();
  var icon=menu.newGameButton.transform.Find("ReferenceMenuIcon").GetComponent<UnityEngine.UI.Image>();icon.sprite=arrow.sprite;icon.rectTransform.sizeDelta=arrow.rectTransform.sizeDelta;
  menu.backButton=CloneButton("ExitButton","PlayOptionsBack","back",menu.page.transform,-250);
  foreach(var t in menu.backButton.GetComponentsInChildren<TMP_Text>(true))if(t.name=="P_back"){t.name="L_back";t.text=ui.T("back");}
  var oldIcon=menu.backButton.transform.Find("ReferenceMenuIcon");if(oldIcon)oldIcon.gameObject.SetActive(false);
  var sr=R("PlayOptionsStatus",menu.page.transform,0,-380,1100,86);var text=sr.gameObject.AddComponent<TextMeshProUGUI>();text.text="";text.font=ui.font;text.fontStyle=FontStyles.Bold;text.fontSize=25;text.color=new Color(1,.78f,.40f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.overflowMode=TextOverflowModes.Truncate;text.textWrappingMode=TextWrappingModes.Normal;text.gameObject.AddComponent<RoyalIndicText>();menu.status=text;
  // Only existing-save replacement uses the existing royal confirmation layout.
  menu.newGameConfirmation=UnityEngine.Object.Instantiate(ui.Find<RectTransform>("Exit").gameObject,ui.transform,false);menu.newGameConfirmation.name="NewGameConfirm";
  foreach(var t in menu.newGameConfirmation.GetComponentsInChildren<TMP_Text>(true)){
   if(t.name=="L_exitTitle")t.name="P_replaceAdventureTitle";
   if(t.name=="L_exitBody")t.name="P_replaceAdventureBody";
   if(t.name=="ExitStatus")t.gameObject.SetActive(false);
  }
  menu.confirmNewButton=menu.newGameConfirmation.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b=>b.name=="ConfirmExit");menu.confirmNewButton.name="ConfirmNewAdventure";
  foreach(var t in menu.confirmNewButton.GetComponentsInChildren<TMP_Text>(true))if(t.name=="L_exit")t.name="P_newAdventure";
  menu.cancelNewButton=menu.newGameConfirmation.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b=>b.name=="CancelExit");menu.cancelNewButton.name="CancelNewAdventure";
  // Keep all other screens and shared visual assets untouched.
  menu.page.SetActive(false);menu.newGameConfirmation.SetActive(false);menu.RefreshText();
  var hoverScript=AssetDatabase.LoadAssetAtPath<MonoScript>(Root+"/Scripts/RoyalHover.cs");foreach(var hover in ui.GetComponentsInChildren<RoyalHover>(true)){var so=new SerializedObject(hover);so.FindProperty("m_Script").objectReferenceValue=hoverScript;so.ApplyModifiedPropertiesWithoutUndo();}
  PrefabUtility.SaveAsPrefabAsset(ui.gameObject,Root+"/Prefabs/RoyalUIRoot.prefab");EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  return "Added PLAY → CONTINUE / NEW GAME / BACK with original art and button styling.";
 }
}
}
#endif

