using UnityEngine;
using UnityEngine.Events;

// Add to the eventual player root to receive damage from jungle hazards.
public sealed class JungleHealth : MonoBehaviour
{
 public float maximumHealth=100;
 public UnityEvent onDamaged=new UnityEvent();
 public UnityEvent onDefeated=new UnityEvent();
 public float CurrentHealth { get; private set; }
 public bool IsDefeated=>CurrentHealth<=0;
 void Awake(){CurrentHealth=maximumHealth;}
 public void Damage(float amount){if(IsDefeated)return;CurrentHealth=Mathf.Max(0,CurrentHealth-Mathf.Max(0,amount));onDamaged.Invoke();if(IsDefeated)onDefeated.Invoke();}
}
