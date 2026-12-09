using UnityEngine;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// A grounded slash: movement remains available; only its contact window hits.
[DefaultExecutionOrder(150)]
[RequireComponent(typeof(AadthiHeroMovement))]
public sealed class AadthiKatanaCombat : MonoBehaviour
{
    public float damage = 25f;
    public float reach = 2.65f;
    public float swingDuration = .72f;
    [Min(.1f)] public float attackSpeedMultiplier = 1.2f;
    [Min(0f)] public float lungeDistance = .38f;
    public const string CombatLayer="Katana Combat";
    int layer=-1, alternate;
    bool queuedAttack, rightSlash;
    bool guardianStyleActive;
    RuntimeAnimatorController originalController;
    AnimatorOverrideController guardianController;
    public float AttackLayerWeight => layer>=0 && movement.animator ? movement.animator.GetLayerWeight(layer) : 0;
    public int Swings { get; private set; }
    public int Hits { get; private set; }
    public bool IsAttacking { get; private set; }
    float EffectiveSwingDuration => Mathf.Max(.05f, swingDuration / Mathf.Max(.1f, attackSpeedMultiplier))*(guardianStyleActive?1.25f:1f);
    public float Progress => IsAttacking ? Mathf.Clamp01((Time.time-started)/EffectiveSwingDuration) : 0;
    AadthiHeroMovement movement;
    AadthiKatanaGrip grip;
    Transform hips, chest, leftUpperArm, leftLowerArm;
    Transform leftUpperLeg, leftLowerLeg, leftFoot, rightUpperLeg, rightLowerLeg, rightFoot;
    CharacterController motor;
    Vector3 attackDirection;
    float lungeProgress;
    float started, nextAttack;
    bool contact;
    readonly Collider[] overlaps = new Collider[24];

    void Awake() { movement=GetComponent<AadthiHeroMovement>();motor=GetComponent<CharacterController>();if(movement.animator){layer=movement.animator.GetLayerIndex(CombatLayer);hips=movement.animator.GetBoneTransform(HumanBodyBones.Hips);chest=movement.animator.GetBoneTransform(HumanBodyBones.Chest);leftUpperArm=movement.animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);leftLowerArm=movement.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);leftUpperLeg=movement.animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);leftLowerLeg=movement.animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);leftFoot=movement.animator.GetBoneTransform(HumanBodyBones.LeftFoot);rightUpperLeg=movement.animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);rightLowerLeg=movement.animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);rightFoot=movement.animator.GetBoneTransform(HumanBodyBones.RightFoot);grip=movement.animator.GetComponent<AadthiKatanaGrip>();if(!grip)grip=movement.animator.gameObject.AddComponent<AadthiKatanaGrip>();grip.Bind(movement.animator);}}
    public bool TryAttack()
    {
        if (layer<0 || !enabled || !movement || movement.IsDead || movement.UiInputBlocked || !movement.IsKatanaDrawn
            || movement.IsSliding || !movement.HasGroundSupport) return false;
        // One additional press during a swing queues the opposite cut, without automatic repeat.
        if (IsAttacking) { queuedAttack=true; return true; }
        if (movement.IsKatanaBusy || Time.time<nextAttack) return false;
        BeginAttack();
        return true;
    }
    void BeginAttack()
    {
        queuedAttack=false; IsAttacking=true; movement.CombatAttackActive=true; started=Time.time;
        nextAttack=Time.time+EffectiveSwingDuration+.08f; contact=false; Swings++;
        attackDirection=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized; lungeProgress=0f;
        rightSlash=alternate++%2==0;
        var a=movement.animator;a.SetFloat("KatanaAttackPhase",0);a.SetLayerWeight(layer,0);a.Play(CombatLayer+(rightSlash?".Slash_Right":".Slash_Left"),layer,0);
    }
    void Update()
    {
        if (movement.IsDead || movement.UiInputBlocked || movement.IsReactingToImpact || movement.IsZiplining) { Cancel(); return; }
        if(!IsAttacking) RefreshGuardianStyle();
#if ENABLE_INPUT_SYSTEM
        if (!AadthiLightningPower.Aiming && ((Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Keyboard.current!=null && Keyboard.current.jKey.wasPressedThisFrame))) TryAttack();
#endif
        if (!IsAttacking) return;
        float t=Progress;
        Vector3 facing=Vector3.ProjectOnPlane(transform.forward,Vector3.up);
        if(facing.sqrMagnitude>.001f)attackDirection=facing.normalized;
        // A short, collision-aware step carries the strike forward without changing its total distance with frame rate.
        float step=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,.52f,t));
        float advance=Mathf.Max(0f,step-lungeProgress)*lungeDistance;
        lungeProgress=step;
        if (advance>0f && !movement.HasMovementInput && motor && motor.enabled && GroundAhead(advance)) motor.Move(attackDirection*advance);
        movement.animator.SetFloat("KatanaAttackPhase",t);movement.animator.SetLayerWeight(layer,Mathf.SmoothStep(0,1,t/.14f)*(1-Mathf.SmoothStep(0,1,(t-.80f)/.20f)));
        if (!contact && t>=.49f) { contact=true; Strike(); }
        if (t>=1f)
        {
            bool chain=queuedAttack && movement.IsKatanaDrawn && movement.HasGroundSupport && !movement.IsSliding;
            Cancel();
            if (chain) BeginAttack();
        }
    }
    bool GroundAhead(float distance)
    {
        Vector3 probe=transform.position+attackDirection*distance+Vector3.up*.5f;
        foreach (var hit in Physics.RaycastAll(probe,Vector3.down,1.2f,~0,QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform) && Vector3.Dot(hit.normal,Vector3.up)>.5f) return true;
        return false;
    }
    void Strike()
    {
        if (AadthiForestRiver.TryCutWheelVines(transform, reach)) { Hits++; return; }
        if (TempleGuardianMission.Instance && TempleGuardianMission.Instance.TryGuardianStrike(transform.position, transform.forward, reach, damage)) return;
        if (AadthiDreadwoodSkeleton.TryStrike(transform, reach, damage)) { Hits++; return; }
        Vector3 origin=transform.position+Vector3.up*.85f;
        int count=Physics.OverlapSphereNonAlloc(origin,reach,overlaps,~0,QueryTriggerInteraction.Ignore);
        MountainBoarEncounter target=null;float nearest=float.PositiveInfinity;
        for (int i=0;i<count;i++)
        {
            var enemy=overlaps[i].GetComponentInParent<MountainBoarEncounter>();
            if (!enemy || enemy.IsDefeated) continue;
            Vector3 delta=enemy.transform.position-transform.position;
            if (Mathf.Abs(delta.y)>1.8f || Vector3.Angle(transform.forward,Vector3.ProjectOnPlane(delta,Vector3.up))>62f) continue;
            float distance=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude;
            if (distance>reach || distance>=nearest || !ClearStrike(origin,enemy)) continue;
            nearest=distance;target=enemy;
        }
        // A crowded overlap buffer must not hide the bear behind scenery colliders.
        if(!target && count==overlaps.Length)
        {
            var enemy=FindAnyObjectByType<MountainBoarEncounter>();
            if(enemy && !enemy.IsDefeated)
            {
                Vector3 delta=enemy.transform.position-transform.position;
                Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);
                if(Mathf.Abs(delta.y)<=1.8f && flat.magnitude<=reach && Vector3.Angle(transform.forward,flat)<=62f && ClearStrike(origin,enemy))target=enemy;
            }
        }
        if (target && target.TakeKatanaHit(damage)) Hits++;
    }
    bool ClearStrike(Vector3 origin,MountainBoarEncounter enemy)
    {
        Vector3 end=enemy.transform.position+Vector3.up*.7f;
        foreach (var hit in Physics.RaycastAll(origin,(end-origin).normalized,Vector3.Distance(origin,end),~0,QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(enemy.transform)) return false;
        return true;
    }
    public void CancelForLightning() { Cancel(); }
    void Cancel() { queuedAttack=false;IsAttacking=false;if(movement){movement.CombatAttackActive=false;if(layer>=0&&movement.animator)movement.animator.SetLayerWeight(layer,0);} }
    void RefreshGuardianStyle()
    {
        bool wanted=TempleGuardianMission.Instance && TempleGuardianMission.Instance.GuardianFightActive;
        if(!movement.animator)return;
        if(!wanted)
        {
            if(guardianStyleActive && guardianController && movement.animator.runtimeAnimatorController==guardianController)
                movement.animator.runtimeAnimatorController=originalController;
            guardianStyleActive=false;return;
        }
        if(guardianStyleActive)return;
        if(!guardianController)
        {
            var clips=Resources.LoadAll<AnimationClip>("GuardianCombatMotions/Sword_slash");
            AnimationClip slash=null;foreach(var clip in clips)if(clip && clip.humanMotion && !clip.name.StartsWith("__preview__")){slash=clip;break;}
            originalController=movement.animator.runtimeAnimatorController;
            if(!slash || !originalController)return;
            guardianController=new AnimatorOverrideController(originalController);
            var overrides=new List<KeyValuePair<AnimationClip,AnimationClip>>();guardianController.GetOverrides(overrides);
            bool found=false;
            for(int i=0;i<overrides.Count;i++)if(overrides[i].Key && overrides[i].Key.name=="Rig|Sword_Attack")
            {overrides[i]=new KeyValuePair<AnimationClip,AnimationClip>(overrides[i].Key,slash);found=true;}
            if(!found){Destroy(guardianController);guardianController=null;return;}
            guardianController.ApplyOverrides(overrides);
        }
        if(movement.animator.runtimeAnimatorController==originalController)
        {movement.animator.runtimeAnimatorController=guardianController;guardianStyleActive=true;}
    }
    void OnDisable()
    {
        Cancel();
        if(movement && movement.animator && guardianController && movement.animator.runtimeAnimatorController==guardianController)
            movement.animator.runtimeAnimatorController=originalController;
        guardianStyleActive=false;
    }
    void OnDestroy(){if(guardianController)Destroy(guardianController);}

    public void ApplyAttackPose()
    {
        if (IsAttacking && hips)
        {
            // The imported slash has a large turn in its humanoid body pose.
            // Keep the pelvis near the movement heading while retaining a natural torso twist.
            Vector3 right=Vector3.ProjectOnPlane(hips.right,transform.up);
            Vector3 facingRight=Vector3.ProjectOnPlane(transform.right,transform.up);
            if (right.sqrMagnitude>.01f && facingRight.sqrMagnitude>.01f)
            {
                float yaw=Vector3.SignedAngle(facingRight,right,transform.up);
                float correction=yaw-Mathf.Clamp(yaw,-30f,30f);
                hips.rotation=Quaternion.AngleAxis(-correction*AttackLayerWeight,transform.up)*hips.rotation;
            }
        }
        if (IsAttacking && !guardianStyleActive)
        {
            // A short weight shift gives the swing a visible step without the oversized lunge.
            float bend=Mathf.Sin(Mathf.PI*Progress)*AttackLayerWeight;
            // Wind the upper body into each cut and ease back to the guard.
            if(chest)
            {
                float side=rightSlash?1f:-1f;
                float turn=side*(Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.10f,.48f,Progress))*2f-1f)*bend;
                chest.rotation=Quaternion.AngleAxis(11f*turn,transform.up)*Quaternion.AngleAxis(4f*bend,transform.right)*chest.rotation;
            }
            float stance=bend*(1f-Mathf.Clamp01(movement.GroundSpeed/.65f));
            if (rightSlash)
            {
                PoseLeg(leftUpperLeg,leftLowerLeg,leftFoot,-14f*stance,22f*stance,-6f*stance);
                PoseLeg(rightUpperLeg,rightLowerLeg,rightFoot,5f*stance,9f*stance,6f*stance);
            }
            else
            {
                PoseLeg(rightUpperLeg,rightLowerLeg,rightFoot,-14f*stance,22f*stance,6f*stance);
                PoseLeg(leftUpperLeg,leftLowerLeg,leftFoot,5f*stance,9f*stance,-6f*stance);
            }
            // Let the empty arm counterbalance the wide sword sweep.
            if(leftUpperArm && leftLowerArm)
            {
                Vector3 current=leftLowerArm.position-leftUpperArm.position;
                Vector3 desired=(-transform.right-transform.up*.18f+transform.forward*.12f).normalized;
                if(current.sqrMagnitude>.001f)
                    leftUpperArm.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(current,desired),bend*.65f)*leftUpperArm.rotation;
            }
        }
        if(IsAttacking && !guardianStyleActive && movement.animator)
        {
            var reachMotion=movement.animator.GetComponent<AadthiKatanaReach>();
            if(reachMotion)reachMotion.ApplyCombatCut(Progress,rightSlash,AttackLayerWeight);
        }
        if(grip)grip.Apply(1);
    }

    void PoseLeg(Transform upper,Transform lower,Transform foot,float upperAngle,float kneeAngle,float stanceAngle)
    {
        if (!upper || !lower || !foot) return;
        Vector3 axis=transform.right;
        upper.rotation=Quaternion.AngleAxis(stanceAngle,transform.forward)*Quaternion.AngleAxis(upperAngle,axis)*upper.rotation;
        lower.rotation=Quaternion.AngleAxis(kneeAngle,axis)*lower.rotation;
        foot.rotation=Quaternion.AngleAxis(-stanceAngle,transform.forward)*Quaternion.AngleAxis(-upperAngle-kneeAngle,axis)*foot.rotation;
    }
}
