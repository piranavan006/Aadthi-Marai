using UnityEngine;
public class TreasureHuntPoint : MonoBehaviour {
 public enum Kind {Inscription,SunKey,TreasureChest}
 public Kind kind;
 public string displayName;
 public Transform focus;
 [TextArea] public string message;
 public bool used;
 public Vector3 FocusPosition=>focus?focus.position:transform.position;
}
