using System.Collections.Generic;
using UnityEngine;

public sealed class JungleHazard : MonoBehaviour
{
 public float damage=15;
 public float hitInterval=1.5f;
 readonly Dictionary<JungleHealth,float> nextHit=new Dictionary<JungleHealth,float>();
 void OnTriggerEnter(Collider other){Hit(other);}
 void OnTriggerStay(Collider other){Hit(other);}
 void Hit(Collider other){if(GetComponent<JungleCrocodile>()!=null)return;var health=other.GetComponentInParent<JungleHealth>();if(health==null)return;if(nextHit.TryGetValue(health,out var next)&&Time.time<next)return;nextHit[health]=Time.time+hitInterval;health.Damage(damage);}
 void OnDisable(){nextHit.Clear();}
}
