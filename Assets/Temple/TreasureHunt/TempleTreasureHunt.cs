using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;
public class TempleTreasureHunt : MonoBehaviour {
 public JungleTempleExplorer player;
 public TreasureHuntPoint inscription,sunKey,chest;
 public Transform chestLid;
 public Light treasureLight;
 public AudioSource audioSource;
 public AudioClip keySound,chestSound;
 public TextMeshProUGUI objectiveText,inventoryText,promptText,journalText,noticeText,routeHintText;
 public bool showRouteHint;
 public GameObject journalPanel,promptPanel;
 public bool entranceReached,inscriptionRead,hasKey,chestOpened;
 public int interactionCount;
 public float interactionRange=4.5f;
 public bool verificationRunning,verificationPassed;
 public string verificationMessage;
 public int verificationStage;
 public float verificationDistance,verificationTime;
 public Vector3 entrancePosition=new Vector3(0,6,12);
 public bool deeperTreasureChamber;
 float noticeUntil,opening;
 bool journal;
 TreasureHuntPoint nearest;
 Quaternion closedRotation;
 void Awake(){closedRotation=chestLid?chestLid.localRotation:Quaternion.identity;UpdateUI();}
 void Update(){
  if(!player)return;
  if(!entranceReached&&HorizontalDistance(player.transform.position,entrancePosition)<12)entranceReached=true;
  nearest=FindTarget();
  var keyboard=Keyboard.current;
  if(keyboard!=null){
   if(keyboard.hKey.wasPressedThisFrame)showRouteHint=!showRouteHint;
   if(keyboard.jKey.wasPressedThisFrame){journal=!journal;if(journalPanel)journalPanel.SetActive(journal);}
   if(keyboard.eKey.wasPressedThisFrame&&nearest)TryInteract(nearest);
  }
  if(chestOpened&&chestLid){opening=Mathf.MoveTowards(opening,1,Time.deltaTime*.65f);chestLid.localRotation=Quaternion.Slerp(closedRotation,closedRotation*Quaternion.Euler(105,0,0),Mathf.SmoothStep(0,1,opening));if(treasureLight)treasureLight.intensity=Mathf.Lerp(0,3.5f,opening);}
  UpdateUI();
 }
 static float HorizontalDistance(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
 public bool CanReach(TreasureHuntPoint point){
  if(!point||!player||!player.view)return false;
  Vector3 origin=player.view.transform.position,delta=point.FocusPosition-origin;
  if(delta.magnitude>interactionRange)return false;
  if(Physics.Raycast(origin,delta.normalized,out var hit,delta.magnitude+.05f,~0,QueryTriggerInteraction.Ignore))return hit.transform.IsChildOf(point.transform)||hit.transform==point.transform;
  return true;
 }
 TreasureHuntPoint FindTarget(){
  TreasureHuntPoint result=null;float score=-1;
  foreach(var p in new[]{inscription,sunKey,chest}){
   if(!p||p.used||!p.isActiveAndEnabled||!CanReach(p))continue;
   Vector3 delta=p.FocusPosition-player.view.transform.position;float aim=Vector3.Dot(player.view.transform.forward,delta.normalized);
   if(aim>.45f&&aim>score){score=aim;result=p;}
  }return result;
 }
 public bool TryInteract(TreasureHuntPoint point){
  if(!point||point.used||!CanReach(point))return false;
  switch(point.kind){
   case TreasureHuntPoint.Kind.Inscription:
    inscriptionRead=true;point.used=true;Notify("Inscription recorded. Follow the sun seals toward the eastern hall.",8);break;
   case TreasureHuntPoint.Kind.SunKey:
    hasKey=true;point.used=true;point.gameObject.SetActive(false);if(audioSource&&keySound)audioSource.PlayOneShot(keySound,.6f);Notify("SUN KEY FOUND  •  Search beyond the last eastern pillars.",7);break;
   case TreasureHuntPoint.Kind.TreasureChest:
    if(!hasKey){Notify("The chest is locked. A sun-shaped key fits the ancient lock.",6);return false;}
    chestOpened=true;point.used=true;if(audioSource&&chestSound)audioSource.PlayOneShot(chestSound,.7f);Notify("TREASURE FOUND  •  The lost temple hoard is yours.",12);Debug.Log("TREASURE_HUNT_COMPLETE: key acquired and chest opened through a valid nearby interaction.");break;
  }
  interactionCount++;UpdateUI();return true;
 }
 void Notify(string text,float seconds){if(noticeText)noticeText.text=text;noticeUntil=Time.time+seconds;}
 void UpdateUI(){
  if(objectiveText)objectiveText.text=chestOpened?"TREASURE RECOVERED\nThe hidden hoard has been found.":hasKey?"FIND THE HIDDEN VAULT\nFollow the sun seals beyond the eastern hall.":inscriptionRead?"FIND THE SUN KEY\nSearch the last aisle of the eastern pillar hall.":entranceReached?"SEARCH THE TEMPLE\nFind the sun-marked tablet on your right.":"ENTER THE ANCIENT TEMPLE\nFollow the lamp-lit stone stairway.";
  if(inventoryText)inventoryText.text=hasKey?"SUN KEY  •  COLLECTED":"SUN KEY  •  NOT FOUND";
  if(promptPanel)promptPanel.SetActive(nearest&&!journal);
  if(promptText&&nearest)promptText.text=nearest.kind==TreasureHuntPoint.Kind.Inscription?"[E] Read the stone inscription":nearest.kind==TreasureHuntPoint.Kind.SunKey?"[E] Take the sun key":hasKey?"[E] Unlock the treasure chest":"[E] Inspect the locked chest";
  if(journalText)journalText.text="EXPLORER'S JOURNAL\n\n"+(inscriptionRead?inscription.message:"No inscription recorded yet. Search the central hall for a sun-marked tablet.")+"\n\n"+(hasKey?"The sun key is in your inventory. The hidden chamber lies beyond the last eastern pillars.":"A sun-shaped lock protects the temple's lost treasure.")+"\n\n[J] Close journal";
  if(noticeText)noticeText.gameObject.SetActive(Time.time<noticeUntil);
  if(routeHintText)routeHintText.text=chestOpened?"":showRouteHint?ClueDirection():"[H] Show clue direction";
 }
  public Vector3 HintTarget(){
  Vector3 p=player.transform.position;
  if(!entranceReached)return new Vector3(0,6,-25);
  if(!inscriptionRead)return inscription.FocusPosition;
  if(!hasKey){if(p.x<105)return new Vector3(103,6,82);if(p.x<140)return new Vector3(152,6,84);return sunKey.FocusPosition;}
  if(p.z<174)return new Vector3(152,6,178);
  if(p.z<205)return new Vector3(152,6,209);
  if(p.z<220&&p.x<176)return new Vector3(180,6,213);
  if(p.z<229&&p.x>175)return new Vector3(180,6,231);
  if(deeperTreasureChamber){if(p.x>140&&p.z<237)return new Vector3(147,6,239);if(p.x>116)return new Vector3(114,6,239);if(p.x>106)return new Vector3(104,6,239);}
  return chest.FocusPosition;
 }
 string ClueDirection(){var delta=HintTarget()-player.transform.position;delta.y=0;float angle=Vector3.SignedAngle(player.transform.forward,delta,Vector3.up);string turn=Mathf.Abs(angle)>130?"TURN AROUND":angle>25?"TURN RIGHT":angle<-25?"TURN LEFT":"STRAIGHT AHEAD";return "NEXT CLUE  /  "+turn+"  /  "+Mathf.RoundToInt(delta.magnitude)+" m     [H] Hide hint";}
 public void BeginVerification(){if(!verificationRunning)StartCoroutine(Verify());}
 IEnumerator MoveRoute(Vector3[] route){
  player.verificationRoute=route;player.BeginRouteVerification();float elapsed=0;
  while(player.routeVerificationRunning&&elapsed<120){elapsed+=Time.deltaTime;verificationTime+=Time.deltaTime;yield return null;}
  verificationDistance+=player.routeDistance;
  if(!player.routeVerificationComplete)Fail("Treasure route blocked at waypoint "+player.routeWaypoint+" position="+player.transform.position);
 }
 bool InteractForCheck(TreasureHuntPoint p){player.view.transform.LookAt(p.FocusPosition);return TryInteract(p);}
 IEnumerator Verify(){
  verificationRunning=true;verificationPassed=false;verificationDistance=0;verificationTime=0;verificationStage=0;verificationMessage="Walking from the jungle to the inscription";
  yield return MoveRoute(new[]{new Vector3(0,0,-72),new Vector3(0,6,-24),new Vector3(0,6,25),new Vector3(0,6,82),new Vector3(10,6,85)});
  if(!verificationRunning)yield break;
  if(!InteractForCheck(inscription)){Fail("Inscription interaction failed");yield break;}
  verificationStage=1;verificationMessage="Walking to the locked chest without taking the key";
  yield return MoveRoute(VaultRoute(true));
  if(!verificationRunning)yield break;
  if(InteractForCheck(chest)||chestOpened){Fail("Chest opened without the key");yield break;}
  verificationStage=2;verificationMessage="Locked chest verified; returning to collect the key";
  if(deeperTreasureChamber){yield return MoveRoute(new[]{new Vector3(104,6,239),new Vector3(114,6,239),new Vector3(147,6,239),new Vector3(147,6,235.5f)});if(!verificationRunning)yield break;}
  yield return MoveRoute(new[]{new Vector3(180,6,231),new Vector3(180,6,213),new Vector3(152,6,213),new Vector3(152,6,177),new Vector3(152,6,163),new Vector3(152,6,145)});
  if(!verificationRunning)yield break;
  if(!InteractForCheck(sunKey)||!hasKey){Fail("Sun key interaction failed");yield break;}
  verificationStage=3;verificationMessage="Returning to unlock the treasure chest";
  yield return MoveRoute(VaultRoute(false));
  if(!verificationRunning)yield break;
  if(!InteractForCheck(chest)||!chestOpened){Fail("Chest unlock interaction failed");yield break;}
  yield return new WaitForSeconds(2.2f);
  if(Quaternion.Angle(closedRotation,chestLid.localRotation)<90){Fail("Chest lid animation did not open");yield break;}
  verificationStage=4;verificationPassed=true;verificationRunning=false;verificationMessage="PASS: physical route, inscription, locked chest, key pickup, unlock, lid animation and completion HUD";
  Debug.Log("TREASURE_ROUTE_PASS: "+verificationDistance.ToString("F1")+"m over "+verificationTime.ToString("F1")+" simulated seconds; all interactions passed.");
 }
 Vector3[] VaultRoute(bool fromHall){var route=new System.Collections.Generic.List<Vector3>();if(fromHall)route.AddRange(new[]{new Vector3(15,6,82),new Vector3(103,6,82),new Vector3(120,6,82),new Vector3(152,6,84)});route.AddRange(new[]{new Vector3(152,6,163),new Vector3(152,6,177),new Vector3(152,6,205),new Vector3(152,6,213),new Vector3(180,6,213),new Vector3(180,6,231),new Vector3(147,6,235.5f)});if(deeperTreasureChamber)route.AddRange(new[]{new Vector3(147,6,239),new Vector3(126,6,239),new Vector3(114,6,239),new Vector3(104,6,239),new Vector3(104,6,243.5f)});return route.ToArray();}
 void Fail(string reason){verificationRunning=false;verificationPassed=false;verificationMessage="FAIL: "+reason;Debug.LogError(verificationMessage);}
}



