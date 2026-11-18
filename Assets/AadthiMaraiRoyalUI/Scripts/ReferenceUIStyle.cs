using UnityEngine;
using TMPro;
namespace AadthiMarai.Royal {
public class ReferenceUIStyle:MonoBehaviour {
 public RectTransform logo,subtitle,progress;
 public RoyalUI ui;
 string previous="";int locale=-1;
 void LateUpdate(){if(ui&&(previous!=ui.currentScreen||locale!=ui.language)){ApplyScreen();previous=ui.currentScreen;locale=ui.language;}}
 public void ApplyScreen(){
  bool home=ui.currentScreen=="Home"||ui.currentScreen=="PlayOptions",preview=ui.currentScreen=="Preview";
  if(logo){logo.gameObject.SetActive(!preview);logo.anchoredPosition=new Vector2(0,home?325:411);logo.sizeDelta=home?new Vector2(645,315):new Vector2(438,214);}
  if(subtitle){subtitle.gameObject.SetActive(!preview);subtitle.anchoredPosition=new Vector2(0,home?137:283);subtitle.sizeDelta=new Vector2(home?800:650,42);subtitle.GetComponent<TMP_Text>().fontSize=home?27:22;}
  var manuscript=ui.Find<RectTransform>("Manuscript");if(manuscript)manuscript.gameObject.SetActive(!home&&!preview&&ui.currentScreen!="Exit"&&ui.currentScreen!="NewGameConfirm");
  bool showProgress=ui.currentScreen=="Profile"||ui.currentScreen=="Characters"||ui.currentScreen=="Guide";
  if(progress){progress.gameObject.SetActive(showProgress);int step=ui.currentScreen=="Profile"?0:ui.currentScreen=="Characters"?1:2;string[][] labels={new[]{"PROFILE","EXPLORER","GUIDE"},new[]{"விவரம்","பயணி","வழிகாட்டி"},new[]{"පැතිකඩ","ගවේෂකයා","මාර්ගෝපදේශය"}};for(int i=0;i<3;i++){var t=progress.Find("Step"+i).GetComponent<TMP_Text>();t.text=(i+1)+"  "+labels[Mathf.Clamp(ui.language,0,2)][i];t.color=i<=step?new Color(1,.78f,.36f):new Color(.65f,.62f,.52f);t.GetComponent<RoyalIndicText>().Refresh();}}
  var flow=GetComponent<RoyalAccountFlow>();if(flow)flow.StyleForScreen();
 }
}
}
