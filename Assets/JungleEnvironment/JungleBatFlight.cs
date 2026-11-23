using UnityEngine;

public sealed class JungleBatFlight : MonoBehaviour
{
 public Transform leftWing,rightWing;
 public Terrain ground;
 public Vector3 patrolCenter;
 public float radius=9;
 public float altitude=6;
 public float speed=5;
 public float phase;
 public float flapFrequency=6;
 public float DistanceTravelled { get; private set; }
 public int AvoidanceCount { get; private set; }
 Vector3 velocity;
 void Update(){
  float t=Time.time*.38f+phase;
  var target=patrolCenter+new Vector3(Mathf.Cos(t)*radius,0,Mathf.Sin(t*1.13f)*radius*.65f);
  float y=ground!=null?ground.SampleHeight(target)+ground.transform.position.y:patrolCenter.y;
  target.y=y+altitude+Mathf.Sin(t*2+phase)*.65f;
  var direction=(target-transform.position).normalized;
  if(Physics.SphereCast(transform.position,.17f,direction,out var hit,2.2f,~0,QueryTriggerInteraction.Ignore)){
   direction=(direction+Vector3.up*1.3f+hit.normal*.75f).normalized;AvoidanceCount++;
  }
  velocity=Vector3.Lerp(velocity,direction*speed,1-Mathf.Exp(-Time.deltaTime*3));
  var step=velocity*Time.deltaTime;
  transform.position+=step;DistanceTravelled+=step.magnitude;
  if(ground!=null){float floor=ground.SampleHeight(transform.position)+ground.transform.position.y+2.4f;if(transform.position.y<floor){var p=transform.position;p.y=floor;transform.position=p;}}
  if(velocity.sqrMagnitude>.01f){var look=Quaternion.LookRotation(velocity.normalized,Vector3.up);transform.rotation=Quaternion.Slerp(transform.rotation,look,1-Mathf.Exp(-Time.deltaTime*5));}
  float flap=Mathf.Sin((Time.time*flapFrequency+phase)*Mathf.PI*2)*43;
  if(leftWing!=null)leftWing.localRotation=Quaternion.Euler(0,0,flap);
  if(rightWing!=null)rightWing.localRotation=Quaternion.Euler(0,0,-flap);
 }
}
