using UnityEngine;
using UnityEngine.SceneManagement;
using AadthiMarai.Royal;

// A short physical landing plays only on an explicit new adventure.
[DefaultExecutionOrder(210)]
[DisallowMultipleComponent]
public sealed class AadthiOpeningLanding : MonoBehaviour
{
    const float DropHeight=2.65f;
    const float RecoveryDuration=1.35f;
    AadthiHeroMovement hero;
    CharacterController motor;
    AadthiFallDamage fallDamage;
    bool oldBlock, fallDamageEnabled, landed, finished;
    float landTime;
    Vector3 floorPosition;
    Animator animator;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=OnScene;SceneManager.sceneLoaded+=OnScene;}
    static void OnScene(Scene scene,LoadSceneMode mode)
    {
        var request=RoyalAdventureSession.PendingLaunch;
        if(scene.name!="JungleSanctuary_Temple" || request==null || request.Mode!=RoyalAdventureLaunchMode.NewGame)return;
        var h=FindAnyObjectByType<AadthiHeroMovement>();
        if(h&&!h.GetComponent<AadthiOpeningLanding>())h.gameObject.AddComponent<AadthiOpeningLanding>();
    }
    void Start()
    {
        hero=GetComponent<AadthiHeroMovement>();motor=GetComponent<CharacterController>();animator=hero?hero.animator:null;
        if(!hero||!motor||!animator||!animator.isHuman||hero.IsDead){Destroy(this);return;}
        floorPosition=transform.position;oldBlock=hero.UiInputBlocked;hero.UiInputBlocked=true;
        fallDamage=GetComponent<AadthiFallDamage>();if(fallDamage){fallDamageEnabled=fallDamage.enabled;fallDamage.enabled=false;}
        bool wasEnabled=motor.enabled;if(wasEnabled)motor.enabled=false;transform.position=floorPosition+Vector3.up*DropHeight;if(wasEnabled)motor.enabled=true;
    }
    void Update()
    {
        if(finished||!hero)return;
        if(hero.IsDead){Finish();return;}
        if(!landed && (hero.HasGroundSupport||motor.isGrounded) && transform.position.y<floorPosition.y+.35f)
        {
            landed=true;landTime=Time.time;
        }
        if(landed && Time.time-landTime>=RecoveryDuration)Finish();
    }
    void Finish()
    {
        if(finished)return;finished=true;
        if(fallDamage){fallDamage.ResetTracking();fallDamage.enabled=fallDamageEnabled;}
        if(hero&&!hero.IsDead)hero.UiInputBlocked=oldBlock;
        Destroy(this);
    }
    void OnDestroy()
    {
        if(fallDamage&&!finished){fallDamage.ResetTracking();fallDamage.enabled=fallDamageEnabled;}
        if(hero&&!hero.IsDead&&!finished)hero.UiInputBlocked=oldBlock;
    }
    void LateUpdate()
    {
        if(!landed||finished||!animator||!animator.isHuman)return;
        float t=Time.time-landTime;
        float impact=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.16f,t));
        float rise=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.40f,RecoveryDuration,t));
        float weight=impact*rise;
        if(weight<=.001f)return;
        var hips=animator.GetBoneTransform(HumanBodyBones.Hips);if(hips)hips.position-=Vector3.up*(.70f*weight);
        BendLeg(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,70f*weight,110f*weight);
        BendLeg(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,52f*weight,95f*weight);
        var chest=animator.GetBoneTransform(HumanBodyBones.Chest);if(chest)chest.rotation=Quaternion.AngleAxis(65f*weight,transform.right)*chest.rotation;
        Vector3 target=transform.position+transform.forward*.18f-transform.right*.28f+Vector3.up*.09f;
        ReachGround(target,weight);
    }
    void BendLeg(HumanBodyBones upperId,HumanBodyBones lowerId,HumanBodyBones footId,float lift,float bend)
    {
        var upper=animator.GetBoneTransform(upperId);var lower=animator.GetBoneTransform(lowerId);var foot=animator.GetBoneTransform(footId);if(!upper||!lower||!foot)return;
        upper.rotation=Quaternion.AngleAxis(-lift,transform.right)*upper.rotation;
        lower.rotation=Quaternion.AngleAxis(bend,transform.right)*lower.rotation;
        foot.rotation=Quaternion.AngleAxis(lift-bend,transform.right)*foot.rotation;
    }
    void ReachGround(Vector3 target,float weight)
    {
        var upper=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);var lower=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);var hand=animator.GetBoneTransform(HumanBodyBones.LeftHand);if(!upper||!lower||!hand)return;
        Vector3 shoulder=upper.position,to=target-shoulder;if(to.sqrMagnitude<.001f)return;
        float u=Vector3.Distance(shoulder,lower.position),l=Vector3.Distance(lower.position,hand.position);
        float distance=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,u+l-.005f));Vector3 direction=to.normalized;
        float along=(u*u-l*l+distance*distance)/(2f*distance),bend=Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
        Vector3 hint=Vector3.ProjectOnPlane(-transform.forward*.4f-transform.right*.7f,direction).normalized;
        if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(transform.forward,direction).normalized;
        Vector3 elbow=shoulder+direction*along+hint*bend,from=lower.position-shoulder;
        if(from.sqrMagnitude>.0001f)upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,elbow-shoulder),weight)*upper.rotation;
        from=hand.position-lower.position;Vector3 desired=shoulder+direction*distance;
        if(from.sqrMagnitude>.0001f)lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,desired-lower.position),weight)*lower.rotation;
    }
}


