using System;
using System.Security.Cryptography;
using System.Text;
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
 public static RoyalAdventureLaunch TakePendingLaunch(){var result=PendingLaunch;PendingLaunch=null;return result;}
}
// This stores actual checkpoint data supplied by gameplay; opening a menu never fabricates a save.
public static class RoyalAdventureSaveStore {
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
  var save=new RoyalAdventureSave{playerId=playerId,scene=scene,checkpointJson=checkpointJson,updatedUtc=DateTime.UtcNow.ToString("o")};
  PlayerPrefs.SetString(StorageKey(playerId),JsonUtility.ToJson(save));PlayerPrefs.Save();
 }
 public static void Clear(string playerId){PlayerPrefs.DeleteKey(StorageKey(playerId));PlayerPrefs.Save();}
}
}

