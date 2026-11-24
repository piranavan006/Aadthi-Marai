using UnityEngine;

public sealed class JungleCrocodile : MonoBehaviour
{
 public bool bridgeLurker;
 public float swimSpeed=.55f;
 public float patrolRadius=3;
 public float damage=40;
 public float detectionDistance=9;
 public Transform targetPlayer;
 Vector3 home;
 Transform visual;
 float phase,nextBite,nextSearch;
 public int BiteCount { get; private set; }
 void Start(){home=transform.position;phase=Mathf.Abs(home.z)*.71f;visual=transform.Find("Crocodile visual");}
 void Update()
 {
  if(targetPlayer==null&&Time.time>nextSearch){nextSearch=Time.time+1;var player=GameObject.FindGameObjectWithTag("Player");if(player!=null)targetPlayer=player.transform;}
  float t=Time.time;float z=bridgeLurker?home.z:home.z+Mathf.Sin(t*swimSpeed*.22f+phase)*patrolRadius;
  float x=bridgeLurker?home.x:5+Mathf.Sin(z*.065f)*2.5f+Mathf.Sin(phase)*.6f;
  Vector3 desired=new Vector3(x,home.y+Mathf.Sin(t*1.6f+phase)*.025f,z);
  Vector3 direction=desired-transform.position;
  if(targetPlayer!=null){Vector3 offset=targetPlayer.position-transform.position;float distance=offset.magnitude;if(distance<detectionDistance){direction=new Vector3(offset.x,0,offset.z);if(distance<3&&t>=nextBite){nextBite=t+2;var health=targetPlayer.GetComponentInParent<JungleHealth>();if(health!=null){health.Damage(damage);BiteCount++;}}}}
  if(bridgeLurker&&targetPlayer==null)direction=new Vector3(Mathf.Sin(t*.32f)*.2f,0,1);
  if(direction.sqrMagnitude>.005f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(new Vector3(direction.x,0,direction.z)),Time.deltaTime*28);
  transform.position=Vector3.MoveTowards(transform.position,desired,Time.deltaTime*swimSpeed);
  if(visual!=null)visual.localRotation=Quaternion.Euler(Mathf.Sin(t*2.1f+phase)*.8f,Mathf.Sin(t*1.9f+phase)*1.1f,Mathf.Sin(t*2.5f+phase)*1.3f);
 }
}
