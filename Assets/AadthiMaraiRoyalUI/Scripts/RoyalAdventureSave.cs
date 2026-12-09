using System;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
namespace AadthiMarai.Royal {
[Serializable]
public sealed class RoyalAdventureSave {
 public int version=1;
 public string playerId,scene,checkpointJson,updatedUtc;
}
public enum RoyalAdventureLaunchMode { NewGame, Continue }
public sealed class RoyalAdventureLaunch {
 public RoyalAdventureLaunchMode Mode {get;private set;}
 public string PlayerId {get;private set;}
 public string Scene {get;private set;}
 public string CheckpointJson {get;private set;}
 public RoyalAdventureLaunch(RoyalAdventureLaunchMode mode,string playerId,string scene,string checkpointJson){
  Mode=mode;PlayerId=playerId;Scene=scene;CheckpointJson=checkpointJson;
 }
}
// Gameplay reads this request in its scene bootstrap/Start before applying its own save data.
public static class RoyalAdventureSession {
 public static RoyalAdventureLaunch PendingLaunch {get;internal set;}
 public static string ZiplineRespawnJson {get;set;}
 public static RoyalAdventureLaunch TakePendingLaunch(){var result=PendingLaunch;PendingLaunch=null;return result;}
}
// This stores actual checkpoint data supplied by gameplay; opening a menu never fabricates a save.
public static class RoyalAdventureSaveStore {
 [Serializable] public sealed class NamedSlot { public string id,name; }
 [Serializable] sealed class SlotList { public List<NamedSlot> slots=new List<NamedSlot>(); }
 static string SlotsKey(string owner)=>StorageKey(owner)+".NamedSlots";
 static string ActiveKey(string owner)=>StorageKey(owner)+".ActiveSlot";
 public static string TemporarySlot(string owner)=>owner+".temporary-unsaved";
 public static bool IsTemporarySlot(string slot)=>!string.IsNullOrEmpty(slot)&&slot.EndsWith(".temporary-unsaved",StringComparison.Ordinal);
 public static List<NamedSlot> GetNamedSlots(string owner){
  if(string.IsNullOrWhiteSpace(owner))return new List<NamedSlot>();
  try { var list=JsonUtility.FromJson<SlotList>(PlayerPrefs.GetString(SlotsKey(owner),""));return list?.slots??new List<NamedSlot>(); }
  catch(ArgumentException){return new List<NamedSlot>();}
 }
 public static NamedSlot CreateNamedSlot(string owner,string name){
  if(string.IsNullOrWhiteSpace(owner)||string.IsNullOrWhiteSpace(name))throw new ArgumentException("Owner and name are required.");
  var list=GetNamedSlots(owner);
  var slot=new NamedSlot{id=owner+".slot."+Guid.NewGuid().ToString("N"),name=name.Trim()};list.Add(slot);
  PlayerPrefs.SetString(SlotsKey(owner),JsonUtility.ToJson(new SlotList{slots=list}));PlayerPrefs.Save();return slot;
 }
 public static bool DeleteNamedSlot(string owner,string id){
  if(string.IsNullOrWhiteSpace(owner)||string.IsNullOrWhiteSpace(id))return false;
  var list=GetNamedSlots(owner);int index=list.FindIndex(s=>s!=null&&s.id==id);
  if(index<0)return false;
  list.RemoveAt(index);
  PlayerPrefs.SetString(SlotsKey(owner),JsonUtility.ToJson(new SlotList{slots=list}));
  PlayerPrefs.DeleteKey(StorageKey(id));
  if(PlayerPrefs.GetString(ActiveKey(owner),owner)==id)PlayerPrefs.SetString(ActiveKey(owner),owner);
  PlayerPrefs.Save();return true;
 }
 public static void SetActiveSlot(string owner,string slot){
  if(string.IsNullOrWhiteSpace(owner))return;
  PlayerPrefs.SetString(ActiveKey(owner),string.IsNullOrWhiteSpace(slot)?owner:slot);PlayerPrefs.Save();
 }
 public static string GetActiveSlot(string owner){
  if(string.IsNullOrWhiteSpace(owner))return owner;
  var id=PlayerPrefs.GetString(ActiveKey(owner),owner);
  if(id==owner||id==TemporarySlot(owner))return id;
  foreach(var slot in GetNamedSlots(owner))if(slot!=null&&slot.id==id)return id;
  return owner;
 }
 public static string StorageKey(string playerId){
  using(var sha=SHA256.Create())return "AM.Adventure.Save."+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(playerId??""))).Replace("-","");
 }
 public static bool TryLoad(string playerId,out RoyalAdventureSave save){
  save=null;if(string.IsNullOrWhiteSpace(playerId))return false;
  string json=PlayerPrefs.GetString(StorageKey(playerId),"");if(string.IsNullOrWhiteSpace(json))return false;
  try{var data=JsonUtility.FromJson<RoyalAdventureSave>(json);if(data==null||data.version!=1||data.playerId!=playerId||string.IsNullOrWhiteSpace(data.scene)||string.IsNullOrWhiteSpace(data.checkpointJson))return false;save=data;return true;}
  catch(ArgumentException){return false;}
 }
 public static void SaveCheckpoint(string playerId,string scene,string checkpointJson){
  if(string.IsNullOrWhiteSpace(playerId)||string.IsNullOrWhiteSpace(scene)||string.IsNullOrWhiteSpace(checkpointJson))throw new ArgumentException("A player, scene and real gameplay checkpoint payload are required.");
  if(IsTemporarySlot(playerId))return;
  var save=new RoyalAdventureSave{playerId=playerId,scene=scene,checkpointJson=checkpointJson,updatedUtc=DateTime.UtcNow.ToString("o")};
  PlayerPrefs.SetString(StorageKey(playerId),JsonUtility.ToJson(save));PlayerPrefs.Save();
 }
 public static void Clear(string playerId){PlayerPrefs.DeleteKey(StorageKey(playerId));PlayerPrefs.Save();}
}

// Real local checkpoints for the single-player menu. Save only grounded,
// living players so Continue does not resume inside a fall or death screen.
[Serializable]
public sealed class RoyalCheckpointData {
 public int version=1;
 public bool hasPosition;
 public Vector3 position;
 public Quaternion rotation;
 public float health;
 public int medkits;
 public bool hasLightningUses;
 public int lightningUses;
 public bool bridgeClue,outerGateSolved,hasKeyPosition,firstPuzzleSolved,muralPuzzleSolved,mountainFootCheckpoint,chapterOneComplete;
 public bool clueSymbolCollected,clueSymbolPlaced;
 public Vector3 keyPosition;
 public string mission;
 public bool ziplineCheckpoint;
 public string ziplineRespawnJson;
}
[DefaultExecutionOrder(900)]
public sealed class RoyalAdventureCheckpoint : MonoBehaviour {
 AadthiHeroMovement hero;
 JungleHealth health;
 CharacterController controller;
 string playerId;
 RoyalCheckpointData pending;
 bool firstPuzzleSolved,savePending,restoreRiverPending,restoreMuralPending,mountainFootReached,ziplineReached,ziplinePending,chapterComplete,restoreChapterPending;
 bool restoreSymbolPending,restoredSymbolCollected,restoredSymbolPlaced;
 float checkpointNoticeUntil;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Register(){UnityEngine.SceneManagement.SceneManager.sceneLoaded-=Install;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=Install;}
 static void Install(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){
  if(scene.name!="JungleSanctuary_Temple")return;
  var hero=UnityEngine.Object.FindAnyObjectByType<AadthiHeroMovement>();if(!hero)return;
  var existing=hero.GetComponent<RoyalAdventureCheckpoint>();if(existing)UnityEngine.Object.Destroy(existing);
  var checkpoint=hero.gameObject.AddComponent<RoyalAdventureCheckpoint>();
  var request=RoyalAdventureSession.PendingLaunch;
  checkpoint.playerId=request!=null&&!string.IsNullOrWhiteSpace(request.PlayerId)?request.PlayerId:RoyalAdventureSaveStore.GetActiveSlot(PlayerPrefs.GetString("AM.Royal.PlayerId",""));
  // A gameplay scene can also be started directly by the Unity editor, by a
  // scene reload or after death, without going through the main menu.
  // Only an explicit New Game may bypass an existing solved checkpoint.
  string json=null;
  if(request!=null){if(request.Mode!=RoyalAdventureLaunchMode.Continue){RoyalAdventureSession.ZiplineRespawnJson=null;return;}json=request.CheckpointJson;}
  else if(RoyalAdventureSaveStore.TryLoad(checkpoint.playerId,out var stored)&&stored.scene==scene.name&&HasCompletedFirstPuzzle(stored.checkpointJson))json=stored.checkpointJson;
  if(string.IsNullOrEmpty(json))return;
  if(!TryParse(json,out var data)){Debug.LogWarning("Adventure checkpoint is unsupported; existing save retained.");return;}
  checkpoint.pending=data;checkpoint.firstPuzzleSolved=HasFirstPuzzleProgress(data);
  RoyalAdventureSession.ZiplineRespawnJson=!string.IsNullOrEmpty(data.ziplineRespawnJson)?data.ziplineRespawnJson:(data.ziplineCheckpoint?json:null);
  TempleGuardianMission.RestoreCheckpointProgress(data.mission,data.hasKeyPosition,data.keyPosition);
  var motor=hero.GetComponent<CharacterController>();bool enabled=motor&&motor.enabled;if(motor)motor.enabled=false;
  hero.transform.SetPositionAndRotation(data.position,data.rotation);if(motor)motor.enabled=enabled;
 }
 public static bool TryParse(string json,out RoyalCheckpointData data){
  data=null;if(string.IsNullOrWhiteSpace(json))return false;
  try{
   var value=JsonUtility.FromJson<RoyalCheckpointData>(json);
   if(value==null||value.version!=1||!value.hasPosition||value.health<=0f||float.IsNaN(value.health)||float.IsInfinity(value.health)||!Finite(value.position)||!Finite(value.rotation))return false;
   data=value;return true;
  }catch(ArgumentException){return false;}
 }
 public static bool HasCompletedFirstPuzzle(string json){
  if(!TryParse(json,out var data))return false;
  return data.mountainFootCheckpoint || data.ziplineCheckpoint || HasFirstPuzzleProgress(data);
 }
 public static bool HasActuallySolvedFirstPuzzle(string json){return TryParse(json,out var data)&&HasFirstPuzzleProgress(data);}
 static bool HasFirstPuzzleProgress(RoyalCheckpointData data){
  if(data.firstPuzzleSolved||data.outerGateSolved)return true;
  if(string.IsNullOrEmpty(data.mission))return false;
  try{var p=JsonUtility.FromJson<TempleGuardianProgress>(data.mission);return p!=null&&p.Current>=TempleGuardianProgress.Objective.ClaimBlade;}
  catch(ArgumentException){return false;}
 }
 static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
 static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
 static bool Finite(Quaternion q)=>Finite(q.x)&&Finite(q.y)&&Finite(q.z)&&Finite(q.w)&&(q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w)>.1f;
 void Start(){
  hero=GetComponent<AadthiHeroMovement>();health=GetComponent<JungleHealth>();controller=GetComponent<CharacterController>();
  if(pending!=null){
   if(health)health.RestoreCheckpointHealth(pending.health);
   var medkit=GetComponent<AadthiMedkit>();if(!medkit)medkit=gameObject.AddComponent<AadthiMedkit>();medkit.RestoreCheckpoint(pending.medkits,pending.bridgeClue);
   var lightning=GetComponent<AadthiLightningPower>();if(!lightning)lightning=gameObject.AddComponent<AadthiLightningPower>();
   if(pending.hasLightningUses)lightning.RestoreUses(pending.lightningUses);
   if(pending.outerGateSolved){var gate=UnityEngine.Object.FindAnyObjectByType<AadthiTempleOuterGatePuzzle>();if(gate)gate.RestoreSolved();}
   if(firstPuzzleSolved)restoreRiverPending=true;
   if(pending.muralPuzzleSolved)restoreMuralPending=true;
   restoredSymbolCollected=pending.clueSymbolCollected;restoredSymbolPlaced=pending.clueSymbolPlaced;
   restoreSymbolPending=restoredSymbolCollected || restoredSymbolPlaced;
   mountainFootReached=pending.mountainFootCheckpoint;ziplineReached=pending.ziplineCheckpoint;
   chapterComplete=pending.chapterOneComplete;restoreChapterPending=chapterComplete;
   pending=null;
  }
 }
 // The landing becomes a checkpoint only after the outward ride and safe grounding.
 public void MarkZiplineLanded(){if(!ziplineReached){ziplinePending=true;savePending=true;}}
 public void PrepareDeathRestart(){
  string snapshot=RoyalAdventureSession.ZiplineRespawnJson;
  var mode=string.IsNullOrEmpty(snapshot)?RoyalAdventureLaunchMode.NewGame:RoyalAdventureLaunchMode.Continue;
  RoyalAdventureSession.PendingLaunch=new RoyalAdventureLaunch(mode,playerId,gameObject.scene.name,snapshot);
 }
 public void MarkFirstPuzzleSolved(){if(firstPuzzleSolved)return;firstPuzzleSolved=true;savePending=true;}
 public void MarkLightningUsed(){savePending=true;}
 public void MarkPuzzleSolved(){if(firstPuzzleSolved||mountainFootReached||ziplineReached)savePending=true;}
 public void MarkChapterComplete(){chapterComplete=true;MarkPuzzleSolved();}
 public void SaveBeforeExit(){if(savePending&&SaveIfSafe(true))savePending=false;}
 void Update(){
  if(restoreRiverPending){var river=UnityEngine.Object.FindAnyObjectByType<AadthiForestRiver>();if(river&&river.RestoreFirstPuzzle())restoreRiverPending=false;}
  if(restoreMuralPending){
   AadthiClueChamberDoor.EnsureInstalled();
   var chamber=UnityEngine.Object.FindAnyObjectByType<AadthiClueChamberDoor>();
   var mural=UnityEngine.Object.FindAnyObjectByType<AadthiClueMuralPuzzle>();
   if(chamber&&mural&&chamber.RestoreBroken()){mural.RestoreSolved();restoreMuralPending=false;}
  }
  if(restoreChapterPending){var clue=UnityEngine.Object.FindAnyObjectByType<AadthiMarkedClue>();if(clue){clue.RestoreRecorded();restoreChapterPending=false;}}
  if(restoreSymbolPending){var clue=UnityEngine.Object.FindAnyObjectByType<AadthiMarkedClue>();if(clue){clue.RestoreSymbolProgress(restoredSymbolCollected,restoredSymbolPlaced);restoreSymbolPending=false;}}
  if(savePending&&SaveIfSafe()){
   savePending=false;
   if(ziplinePending){ziplinePending=false;checkpointNoticeUntil=Time.unscaledTime+4f;}
  }
 }
 void OnApplicationPause(bool paused){if(paused)SaveBeforeExit();}
 void OnApplicationQuit(){SaveBeforeExit();}
 bool SaveIfSafe(bool allowMenu=false){
  if(!hero||hero.IsDead||(!allowMenu&&hero.UiInputBlocked)||!health||health.IsDefeated||!controller||!controller.enabled||!controller.isGrounded||!Finite(transform.position))return false;
  // Temporary runs retain a death checkpoint in memory, but never write a save.
  if(!ziplinePending&&((!firstPuzzleSolved&&!mountainFootReached&&!ziplineReached)||string.IsNullOrWhiteSpace(playerId)||RoyalAdventureSaveStore.IsTemporarySlot(playerId)))return false;
  var medkit=GetComponent<AadthiMedkit>();var lightning=GetComponent<AadthiLightningPower>();var gate=UnityEngine.Object.FindAnyObjectByType<AadthiTempleOuterGatePuzzle>();var mural=UnityEngine.Object.FindAnyObjectByType<AadthiClueMuralPuzzle>();var clue=UnityEngine.Object.FindAnyObjectByType<AadthiMarkedClue>();
  var data=new RoyalCheckpointData{hasPosition=true,position=transform.position,rotation=transform.rotation,health=ziplinePending?Mathf.Max(health.CurrentHealth,health.maximumHealth*.5f):health.CurrentHealth,
   medkits=medkit?medkit.Count:0,hasLightningUses=true,lightningUses=lightning?lightning.UsesRemaining:AadthiLightningPower.MaximumUses,bridgeClue=medkit&&medkit.HasBridgeClue,outerGateSolved=gate&&gate.Solved,
   mission=TempleGuardianMission.CaptureCheckpointProgress(),hasKeyPosition=TempleGuardianMission.CheckpointHasKeyPosition,keyPosition=TempleGuardianMission.CheckpointKeyPosition,firstPuzzleSolved=firstPuzzleSolved,muralPuzzleSolved=mural&&mural.Solved,clueSymbolCollected=clue&&clue.SymbolCollected,clueSymbolPlaced=clue&&clue.SymbolPlaced,mountainFootCheckpoint=mountainFootReached,chapterOneComplete=chapterComplete,
   ziplineCheckpoint=ziplineReached||ziplinePending};
  if(ziplinePending){
   ziplineReached=true;
   // The snapshot intentionally has no nested copy of itself.
   RoyalAdventureSession.ZiplineRespawnJson=JsonUtility.ToJson(data);
  }
  data.ziplineRespawnJson=RoyalAdventureSession.ZiplineRespawnJson;
  if(!string.IsNullOrWhiteSpace(playerId)&&!RoyalAdventureSaveStore.IsTemporarySlot(playerId))
   RoyalAdventureSaveStore.SaveCheckpoint(playerId,gameObject.scene.name,JsonUtility.ToJson(data));
  return true;
 }
 void OnGUI(){if(!hero||hero.IsDead||(health&&health.IsDefeated))return;if(Time.unscaledTime<checkpointNoticeUntil){float w=Mathf.Min(480f,Screen.width-20f);AadthiTamilGUI.Box(new Rect((Screen.width-w)*.5f,Screen.height*.18f,w,42f),"Zipline இறங்குமிடம்  •  சேமிப்பிடம் அடைந்தது");}}
}

}

