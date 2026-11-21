using System.Collections.Generic;
using UnityEngine;

public sealed class TemplePressureTrap : MonoBehaviour
{
 public Transform spikes;
 public Renderer warningPlate;
 public float damage=18;
 public float warningDelay=.65f;
 public float activeDuration=1.4f;
 public float resetDelay=4;
 public int ActivationCount { get; private set; }
 public int DamageCount { get; private set; }
 readonly HashSet<JungleHealth> victims=new HashSet<JungleHealth>();
 readonly HashSet<JungleHealth> occupants=new HashSet<JungleHealth>();
 int phase;
 float deadline;
 MaterialPropertyBlock block;
 void Awake(){block=new MaterialPropertyBlock();if(spikes!=null)spikes.localPosition=Vector3.down*.95f;}
 void OnTriggerEnter(Collider other){var health=other.GetComponentInParent<JungleHealth>();if(health==null)return;occupants.Add(health);Arm();}
 void OnTriggerStay(Collider other){var health=other.GetComponentInParent<JungleHealth>();if(health==null)return;occupants.Add(health);if(phase==0)Arm();if(phase==2)Hit(health);}
 void OnTriggerExit(Collider other){var health=other.GetComponentInParent<JungleHealth>();if(health!=null)occupants.Remove(health);}
 void Arm(){if(phase!=0)return;phase=1;deadline=Time.time+warningDelay;ActivationCount++;victims.Clear();}
 void Hit(JungleHealth health){if(health!=null&&!health.IsDefeated&&victims.Add(health)){health.Damage(damage);DamageCount++;}}
 void Update(){
  if(phase==1&&Time.time>=deadline){phase=2;deadline=Time.time+activeDuration;foreach(var health in occupants)Hit(health);}
  else if(phase==2&&Time.time>=deadline){phase=3;deadline=Time.time+resetDelay;}
  else if(phase==3&&Time.time>=deadline){phase=0;victims.Clear();}
  if(spikes!=null)spikes.localPosition=Vector3.MoveTowards(spikes.localPosition,Vector3.up*(phase==2?0:-.95f),Time.deltaTime*7);
  if(warningPlate!=null){if(block==null)block=new MaterialPropertyBlock();warningPlate.GetPropertyBlock(block);block.SetColor("_BaseColor",phase==1?new Color(.5f,.18f,.065f):new Color(.18f,.22f,.18f));warningPlate.SetPropertyBlock(block);}
 }
 void OnDisable(){occupants.Clear();victims.Clear();phase=0;if(spikes!=null)spikes.localPosition=Vector3.down*.95f;}
}
