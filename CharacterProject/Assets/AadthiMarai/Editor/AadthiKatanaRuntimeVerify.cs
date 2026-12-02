using UnityEditor;
using UnityEngine;
public static class AadthiKatanaRuntimeVerify
{
    [InitializeOnLoadMethod]
    static void AfterReload()
    {
        if (!SessionState.GetBool("Katana.Verify.RunAfterReload",false)) return;
        SessionState.SetBool("Katana.Verify.RunAfterReload",false);
        EditorApplication.delayCall += Start;
    }
    [MenuItem("AADTHI MARAI/Verify Katana Draw and Sheath")]
    public static void Start()
    {
        if (EditorApplication.isPlaying) { Run(); return; }
        AadthiKatanaAuthoredSetup.Install();
        AadthiKatanaIKSetup.Configure();
        SessionState.SetBool("Katana.Verify.OldOptionsEnabled",EditorSettings.enterPlayModeOptionsEnabled);
        SessionState.SetInt("Katana.Verify.OldOptions",(int)EditorSettings.enterPlayModeOptions);
        SessionState.SetBool("Katana.Verify.OldBackground",Application.runInBackground);
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        Application.runInBackground=true;
        EditorApplication.playModeStateChanged += OnState;
        EditorApplication.isPlaying=true;
    }
    static void OnState(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        EditorApplication.playModeStateChanged -= OnState;
        Run();
    }
    static void Run()
    {
if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Expected Play mode");
var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var method=typeof(AadthiHeroMovement).GetMethod("DrawOrSheatheKatana",flags);
var busy=typeof(AadthiHeroMovement).GetField("swordBusy",flags);
var drawn=typeof(AadthiHeroMovement).GetField("swordDrawn",flags);
var motionPhase=typeof(AadthiKatanaReach).GetField("phase",flags);
bool gripTargetsValid=true;
int stage=0,index=0,lastFrame=UnityEngine.Time.frameCount,startFrame=lastFrame;
float[] samples={.22f,.40f,.60f,.85f};
string folder="C:/Users/user.TICS24/Documents/Codex/2026-11-09/c-users-user-tics24-desktop-charecter/outputs/";
string report="Start frame="+startFrame+"\n";
double started=UnityEditor.EditorApplication.timeSinceStartup;
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=> {
 try {
  UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
  if(UnityEditor.EditorApplication.timeSinceStartup-started>90) throw new System.Exception("Verification timed out stage="+stage+" frame="+UnityEngine.Time.frameCount);
  if(stage==4) {
   if(UnityEditor.EditorApplication.isPlaying)return;
   UnityEditor.EditorSettings.enterPlayModeOptionsEnabled=UnityEditor.SessionState.GetBool("Katana.Verify.OldOptionsEnabled",false);
   UnityEditor.EditorSettings.enterPlayModeOptions=(UnityEditor.EnterPlayModeOptions)UnityEditor.SessionState.GetInt("Katana.Verify.OldOptions",0);
   UnityEngine.Application.runInBackground=UnityEditor.SessionState.GetBool("Katana.Verify.OldBackground",false);
   UnityEditor.EditorApplication.update-=tick;
   System.IO.File.WriteAllText(folder+"katana-runtime-check.txt",report+(gripTargetsValid ? "PASS: IK ran, grip error within tolerance, draw/sheath completed, frames advanced, settings restored.\n" : "FAIL: IK did not run or palm could not reach handle. Inspect captures.\n"));
   return;
  }
  if(!UnityEditor.EditorApplication.isPlaying)return;
  int frame=UnityEngine.Time.frameCount;
  if(frame==lastFrame)return;
  lastFrame=frame;
  if(stage==0 && frame>startFrame+5) {hero.StartCoroutine((System.Collections.IEnumerator)method.Invoke(hero,null));stage=1;return;}
  var motion=hero.animator.GetComponent<AadthiKatanaReach>();
  if(stage==1 || stage==3) {
   float phase=motion?(float)motionPhase.GetValue(motion):0;
   if(index<samples.Length && ((stage==1 && phase>=samples[index]) || (stage==3 && phase<=samples[samples.Length-1-index]))) {
    AadthiKatanaMountSetup.Preview(folder+"runtime-"+(stage==1?"draw":"sheath")+"-"+index+".png");
        float palmError=UnityEngine.Vector3.Distance(motion.GripCenter,motion.CurrentPalmTarget);
    if(motion.IKFrameCount==0 || (UnityEngine.Mathf.Abs(phase-.40f)<.04f && palmError>.12f)) gripTargetsValid=false;
    report+="stage="+stage+" sample="+index+" phase="+phase+" frame="+frame+" ikFrames="+motion.IKFrameCount+" palmError="+palmError+"\n";
    index++;
   }
   if(!(bool)busy.GetValue(hero)) {
    if(stage==1) {if(!(bool)drawn.GetValue(hero))throw new System.Exception("Draw state mismatch");stage=2;index=0;}
    else {if((bool)drawn.GetValue(hero))throw new System.Exception("Sheath state mismatch");report+="End frame="+frame+"\n";stage=4;UnityEditor.EditorApplication.isPlaying=false;}
   }
  } else if(stage==2) {
 UnityEngine.Transform actualGrip=null;
 foreach(var part in hero.GetComponentsInChildren<UnityEngine.Transform>())
  if(part.name=="Katana Grip") {actualGrip=part;break;}
 float gripError=actualGrip?UnityEngine.Vector3.Distance(actualGrip.position,motion.GripCenter):999;
 report+="Held handle-to-palm error="+gripError+"\n";
 if(gripError>.005f)gripTargetsValid=false;
 AadthiKatanaMountSetup.Preview(folder+"runtime-held.png");
 hero.StartCoroutine((System.Collections.IEnumerator)method.Invoke(hero,null));stage=3;}
 } catch(System.Exception e) {
  UnityEditor.EditorApplication.update-=tick;
  UnityEditor.EditorApplication.isPlaying=false;
  UnityEditor.EditorSettings.enterPlayModeOptionsEnabled=UnityEditor.SessionState.GetBool("Katana.Verify.OldOptionsEnabled",false);
  UnityEditor.EditorSettings.enterPlayModeOptions=(UnityEditor.EnterPlayModeOptions)UnityEditor.SessionState.GetInt("Katana.Verify.OldOptions",0);
  UnityEngine.Application.runInBackground=UnityEditor.SessionState.GetBool("Katana.Verify.OldBackground",false);
  System.IO.File.WriteAllText(folder+"katana-runtime-check.txt",report+"FAIL: "+e);
 }
};
UnityEditor.EditorApplication.update+=tick;
UnityEngine.Debug.Log("Live draw/sheath verification started");

    }
}




