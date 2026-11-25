#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AadthiMarai.Royal {
public class RoyalUIPlayChecks:MonoBehaviour {
 public List<string> results=new List<string>();
 RoyalUI u;

 public bool completed;
 bool captured,restored;
 readonly string[] prefNames={"AM.Royal.Nickname","AM.Royal.Age","AM.Royal.Character","AM.Royal.Language","AM.Royal.Master","AM.Royal.Music","AM.Royal.Effects"};
 string[] savedValues;bool[] savedExists;
 void CapturePreferences(){
  savedValues=new string[prefNames.Length];savedExists=new bool[prefNames.Length];
  var culture=System.Globalization.CultureInfo.InvariantCulture;
  for(int i=0;i<prefNames.Length;i++){savedExists[i]=PlayerPrefs.HasKey(prefNames[i]);savedValues[i]=(i==0||i==2)?PlayerPrefs.GetString(prefNames[i],""):(i==1||i==3)?PlayerPrefs.GetInt(prefNames[i],0).ToString(culture):PlayerPrefs.GetFloat(prefNames[i],i==5?.65f:.8f).ToString("R",culture);}
  captured=true;restored=false;Directory.CreateDirectory("Assets/AadthiMaraiRoyalUI/Verification/Reference");
  File.WriteAllLines("Assets/AadthiMaraiRoyalUI/Verification/Reference/PreferenceSnapshot.txt",prefNames.Select((key,i)=>key+"\t"+(savedExists[i]?"1":"0")+"\t"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(savedValues[i]))));
 }
 void RestorePreferences(){
  if(!captured||restored)return;
  restored=true;var culture=System.Globalization.CultureInfo.InvariantCulture;
  for(int i=0;i<prefNames.Length;i++){if(!savedExists[i])PlayerPrefs.DeleteKey(prefNames[i]);else if(i==0||i==2)PlayerPrefs.SetString(prefNames[i],savedValues[i]);else if(i==1||i==3)PlayerPrefs.SetInt(prefNames[i],int.Parse(savedValues[i],culture));else PlayerPrefs.SetFloat(prefNames[i],float.Parse(savedValues[i],culture));}
  PlayerPrefs.Save();AudioListener.volume=PlayerPrefs.GetFloat("AM.Royal.Master",.8f);
  if(u){if(u.nickname)u.nickname.SetTextWithoutNotify(PlayerPrefs.GetString("AM.Royal.Nickname",""));if(u.age)u.age.SetTextWithoutNotify(PlayerPrefs.GetInt("AM.Royal.Age",0)==0?"":PlayerPrefs.GetInt("AM.Royal.Age").ToString());u.language=PlayerPrefs.GetInt("AM.Royal.Language",0);u.RefreshText();}
 }
 void OnDestroy(){RestorePreferences();}

 void Check(bool pass,string name){results.Add((pass?"PASS: ":"FAIL: ")+name);}
 bool Click(string name){
  var b=u.Find<UnityEngine.UI.Button>(name);Canvas.ForceUpdateCanvases();
  var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,b.transform.position),button=PointerEventData.InputButton.Left};
  var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);
  return hits.Count>0&&ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler)!=null;
 }
 public void Begin(){if(GetComponent<RoyalAccountFlow>()){Debug.Log("Legacy checks superseded by RoyalOnboardingPlayChecks.");return;}if(captured)return;CapturePreferences();StartCoroutine(Run());}
 IEnumerator Run(){
  u=GetComponent<RoyalUI>();Application.runInBackground=true;
  u.SetLanguage(0);u.Show("Home");yield return new WaitForSecondsRealtime(.4f);
  Check(Click("PlayButton"),"Home Play is reachable by raycast");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Profile","Play -> Profile");
  u.nickname.text="x";u.age.text="20";Click("ProfileContinue");yield return null;Check(u.currentScreen=="Profile"&&u.error.text==u.T("nicknameError"),"Nickname validation");
  u.nickname.text="Castro_Test";u.age.text="121";Click("ProfileContinue");yield return null;Check(u.currentScreen=="Profile"&&u.error.text==u.T("ageError"),"Age validation");
  u.age.text="20";Click("ProfileContinue");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Characters","Valid profile saved -> Characters");
  Click("MaleSelect");yield return null;Check(u.selectedCharacter=="Male"&&u.maleBorder.color.r>.9f,"Male preview selection border");
  Click("FemaleSelect");yield return null;Check(u.selectedCharacter=="Female"&&u.femaleBorder.color.r>.9f,"Female placeholder selection border");
  Click("CharacterConfirm");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Guide","Confirm -> Guide");
  Canvas.ForceUpdateCanvases();var sr=u.guide.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
  Check(sr.content.childCount==9&&sr.content.rect.height>sr.viewport.rect.height,"Nine scrollable controls");
  sr.verticalNormalizedPosition=1;sr.OnScroll(new PointerEventData(EventSystem.current){scrollDelta=new Vector2(0,-5)});yield return null;Check(sr.verticalNormalizedPosition<1,"Mouse wheel scroll");
  Click("GuideContinue");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Preview"&&u.hud.activeSelf,"Start -> explicit HUD preview while gameplay is missing");
  u.hudLanguage.value=1;yield return null;Check(u.language==1,"HUD Tamil language switch");
  u.hudLanguage.value=2;yield return null;Check(u.language==2,"HUD Sinhala language switch");
  Click("ReturnHome");yield return new WaitForSecondsRealtime(.4f);Click("HomeGuideButton");yield return new WaitForSecondsRealtime(.4f);Click("GuideBack");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Home","Home -> Guide -> Back");
  Click("SettingsButton");yield return new WaitForSecondsRealtime(.4f);u.settingsLanguage.value=0;
  var track=u.master.transform.Find("Track").GetComponent<RectTransform>();var corners=new Vector3[4];track.GetWorldCorners(corners);
  var ev=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,Vector3.Lerp(corners[0],corners[3],.35f)),button=PointerEventData.InputButton.Left};
  var ray=new List<RaycastResult>();EventSystem.current.RaycastAll(ev,ray);if(ray.Count>0)ExecuteEvents.ExecuteHierarchy(ray[0].gameObject,ev,ExecuteEvents.pointerDownHandler);
  yield return null;Check(Mathf.Abs(u.master.value-.35f)<.04f,"Master slider track pointer click");
  u.music.value=.42f;u.effects.value=.61f;Check(Mathf.Approximately(PlayerPrefs.GetFloat("AM.Royal.Master"),u.master.value)&&Mathf.Approximately(PlayerPrefs.GetFloat("AM.Royal.Music"),.42f),"Volume settings persisted");
  Click("SettingsBack");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Home","Settings Back");
  Click("ExitButton");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Exit","Exit confirmation");Click("CancelExit");yield return new WaitForSecondsRealtime(.4f);Check(u.currentScreen=="Home","Exit cancel");
  Click("PlayButton");yield return new WaitForSecondsRealtime(.4f);
  u.profileLanguage.Show();yield return new WaitForSecondsRealtime(.3f);var list=u.profileLanguage.transform.Find("Dropdown List");Check(list!=null,"Language dropdown opens");
  if(list){var toggles=list.GetComponentsInChildren<UnityEngine.UI.Toggle>();Check(toggles.Length==3,"Three visible language choices");var tamil=toggles.FirstOrDefault(t=>t.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("Tamil"));if(tamil)ExecuteEvents.Execute(tamil.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
  yield return new WaitForSecondsRealtime(.3f);Check(u.language==1,"Tamil selected through actual dropdown item");
  Check(u.Find<TMPro.TMP_Text>("L_nickname").text==u.T("nickname"),"Tamil labels updated immediately");u.profileLanguage.value=2;yield return null;Check(u.Find<TMPro.TMP_Text>("L_nickname").text==u.T("nickname"),"Sinhala labels updated immediately");
  Check(u.font.fallbackFontAssetTable[0].characterTable.Count>=230,"Tamil/Sinhala TMP atlas coverage");
  Check(u.GetComponentsInChildren<Transform>(true).Sum(t=>UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,"No missing scripts");
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"One EventSystem");
  Check(u.playerId.StartsWith("AM-")&&u.playerId==PlayerPrefs.GetString("AM.Royal.PlayerId"),"Player ID persisted");
  u.Show("Home");yield return new WaitForSecondsRealtime(.4f);
  var hover=u.Find<UnityEngine.UI.Button>("PlayButton");ExecuteEvents.Execute(hover.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.3f);Check(hover.transform.localScale.x>1.01f,"Button hover animation");ExecuteEvents.Execute(hover.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerExitHandler);
  u.SetLanguage(0);u.Show("Profile");yield return new WaitForSecondsRealtime(.4f);
  Directory.CreateDirectory("Assets/AadthiMaraiRoyalUI/Verification");File.WriteAllLines("Assets/AadthiMaraiRoyalUI/Verification/FunctionalChecks.txt",results);
  RestorePreferences();completed=true;
  Debug.Log("Royal UI checks complete: "+results.Count(r=>r.StartsWith("PASS"))+"/"+results.Count);
 }
}
}
#endif
