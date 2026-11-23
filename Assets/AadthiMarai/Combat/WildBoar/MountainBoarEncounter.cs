using UnityEngine;
using TMPro;

[RequireComponent(typeof(CharacterController))]
public sealed class MountainBoarEncounter : MonoBehaviour
{
    public enum Phase { Guarding, Approaching, Warning, Charging, Recovering, Returning, Defeated }
    public AadthiHeroMovement player;
    public Animator boarAnimator;
    public Transform visual;
    public GameObject passBarrier;
    public Transform gateVisual, gateVisualRight;
    public CanvasGroup hud;
    public RectTransform healthFill;
    public TMP_Text statusLabel, hintLabel;
    public float maximumHealth=100f, attackDamage=12f, detectionRange=12f, leashRadius=15f;
    public float CurrentHealth {get;private set;}
    public bool IsDefeated => CurrentHealth<=0;
    public Phase State {get;private set;}
    public int SuccessfulCharges {get;private set;}
    public int Charges {get;private set;}
    public bool PassUnlocked => IsDefeated && (!passBarrier || !passBarrier.activeSelf);
    CharacterController motor;
    JungleHealth playerHealth;
    Vector3 home,chargeDirection,gateStart,corpseStart,corpseEnd,planarVelocity,bearSpineRestLocalPosition;
    Quaternion homeRotation;
    float phaseUntil,verticalSpeed,defeatedAt,hitAt=-10f,nextHit,attackStarted,chargeStarted;
    const float ChargeDuration=.48f;
    bool chargeConnected;
    int animState;
    Transform bearHead, bearSpine, bearFrontLeft, bearFrontLeftLower, bearFrontRight, bearFrontRightLower, bearRearLeft, bearRearLeftLower, bearRearRight, bearRearRightLower;
    bool runningApproach;

    void Awake()
    {
        motor=GetComponent<CharacterController>();home=transform.position;homeRotation=transform.rotation;CurrentHealth=maximumHealth;
        if(boarAnimator)
        {
            bearSpine=boarAnimator.transform.Find("BrownBearRig/Root/Spine");
            if(bearSpine)
            {
                bearSpineRestLocalPosition=bearSpine.localPosition;
                bearHead=bearSpine.Find("Head");
                bearFrontLeft=bearSpine.Find("FrontLUpper");
                if(bearFrontLeft)bearFrontLeftLower=bearFrontLeft.Find("FrontLLower");
                bearFrontRight=bearSpine.Find("FrontRUpper");
                if(bearFrontRight)bearFrontRightLower=bearFrontRight.Find("FrontRLower");
                bearRearLeft=bearSpine.Find("RearLUpper");
                bearRearRight=bearSpine.Find("RearRUpper");
                if(bearRearLeft)bearRearLeftLower=bearRearLeft.Find("RearLLower");
                if(bearRearRight)bearRearRightLower=bearRearRight.Find("RearRLower");
            }
        }
        if(player)playerHealth=player.GetComponent<JungleHealth>();
        if(gateVisual)gateStart=gateVisual.localPosition;
        if(passBarrier)passBarrier.SetActive(true);
        State=Phase.Guarding;Animate("Bear_Idle");
        if(hud)hud.alpha=0;
    }
    public bool TakeKatanaHit(float amount)
    {
        if(IsDefeated || !player || player.IsDead || float.IsNaN(amount)||float.IsInfinity(amount)||amount<=0 || Time.time<nextHit) return false;
        CurrentHealth=Mathf.Max(0,CurrentHealth-amount);hitAt=Time.time;nextHit=Time.time+.24f;
        if(IsDefeated)
        {
            AadthiMedkit.DropFromBear(transform, player);
            State=Phase.Defeated;defeatedAt=Time.time;Animate("Bear_Death");
            if(passBarrier)passBarrier.SetActive(false);
            // The defeated bear stops blocking the trail immediately.
            motor.detectCollisions=false;
            // Settled remains cannot sit under the player capsule or the central walking lane.
            Vector3 away=Vector3.ProjectOnPlane(transform.position-player.transform.position,Vector3.up).normalized;
            if(away.sqrMagnitude<.1f)away=transform.right;corpseStart=transform.position;corpseEnd=corpseStart+away*.85f;
        }
        else if(State==Phase.Guarding || State==Phase.Returning) BeginWarning();
        return true;
    }
    void Animate(string state,float speed=1)
    {
        if(!boarAnimator)return;
        boarAnimator.speed=speed;int hash=Animator.StringToHash(state);
        if(animState==hash)return;animState=hash;boarAnimator.CrossFadeInFixedTime(hash,.13f,0);
    }
    static float FlatDistance(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
    void BeginWarning()
    {
        State=Phase.Warning;phaseUntil=Time.time+.92f;attackStarted=Time.time;Animate("Bear_Attack",.9f);
    }
    void BeginRecovery()
    {
        // Keep playing the visible swipe even when collision ends the charge early.
        State=Phase.Recovering;phaseUntil=Time.time+1.35f;
    }
    void Update()
    {
        if(!player || !playerHealth)return;
        float distance=FlatDistance(player.transform.position,transform.position);
        UpdateHud(distance);
        if(IsDefeated)
        {
            transform.position=Vector3.Lerp(corpseStart,corpseEnd,Mathf.SmoothStep(0,1,(Time.time-defeatedAt)/.8f));
            float open=100f*Mathf.SmoothStep(0,1,(Time.time-defeatedAt)/1.2f);
            if(gateVisual)gateVisual.localRotation=Quaternion.Euler(0,-open,0);
            if(gateVisualRight)gateVisualRight.localRotation=Quaternion.Euler(0,open,0);
            // Leave enough time for the death animation, then hide only the
            // model: the encounter still owns the gate and its HUD.
            if(Time.time-defeatedAt>=2f && visual && visual.gameObject.activeSelf)
                visual.gameObject.SetActive(false);
            return;
        }
        bool unavailable=player.IsDead || playerHealth.IsDefeated || player.UiInputBlocked;
        Vector3 motion=Vector3.zero;
        if(unavailable) {State=Phase.Guarding;planarVelocity=Vector3.zero;Animate("Bear_Idle");}
        else if(FlatDistance(player.transform.position,home)>leashRadius || player.transform.position.z>96)
        {
            State=Phase.Returning;runningApproach=false;
            if(FlatDistance(transform.position,home)>.3f)motion=(home-transform.position).normalized*2f;
            else {State=Phase.Guarding;transform.rotation=homeRotation;}
            Animate(motion.sqrMagnitude>0?"Bear_Walk":"Bear_Idle",motion.sqrMagnitude>0?1.25f:1f);
        }
        else switch(State)
        {
            case Phase.Guarding:
                Animate("Bear_Idle");if(distance<detectionRange) {State=Phase.Approaching;phaseUntil=Time.time+.35f;}break;
            case Phase.Returning: State=Phase.Approaching;break;
            case Phase.Approaching:
                if(distance<3.25f && Time.time>=phaseUntil)BeginWarning();
                else
                {
                    // Use different approach speeds for the different gaits and
                    // a small buffer to prevent rapid walk/run switching.
                    if(distance>7f)runningApproach=true;
                    else if(distance<5.5f)runningApproach=false;
                    motion=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up).normalized*(runningApproach?3.1f:2.05f);
                    Animate(runningApproach?"Bear_Run":"Bear_Walk",runningApproach?.85f:1.25f);
                }break;
            case Phase.Warning:
                // Turn only during the first half of the tell. A sidestep can evade the locked charge.
                if(Time.time<phaseUntil-.42f)Face(player.transform.position,100);
                if(Time.time>=phaseUntil)
                {
                    chargeDirection=transform.forward;State=Phase.Charging;chargeStarted=Time.time;phaseUntil=Time.time+ChargeDuration;planarVelocity=Vector3.zero;chargeConnected=false;Charges++;Animate("Bear_Attack",.9f);
                }break;
            case Phase.Charging:
                // A bear plants its feet before pushing off. Ease the short lunge
                // in and out rather than jumping instantly to full speed.
                float chargeProgress=Mathf.Clamp01((Time.time-chargeStarted)/ChargeDuration);
                motion=chargeDirection*(3.8f*Mathf.Sin(Mathf.PI*chargeProgress));
                if(!chargeConnected && distance<2.1f && Mathf.Abs(player.transform.position.y-transform.position.y)<1.8f && HasContact())
                {float before=playerHealth.CurrentHealth;playerHealth.Damage(attackDamage);chargeConnected=true;if(playerHealth.CurrentHealth<before)SuccessfulCharges++;}
                if(Time.time>=phaseUntil || FlatDistance(transform.position,home)>leashRadius-1f)BeginRecovery();break;
            case Phase.Recovering:
                if(Time.time-attackStarted>=1.45f)Animate("Bear_Idle");
                if(Time.time>=phaseUntil){State=Phase.Approaching;phaseUntil=Time.time+.15f;}break;
        }
        if(motion.sqrMagnitude>.001f && State!=Phase.Charging)Face(transform.position+motion,130);
        // Smooth pursuit and the stop before the strike while preserving the
        // authored charge curve and CharacterController collision handling.
        Vector3 desired=Vector3.ProjectOnPlane(motion,Vector3.up);
        if(State==Phase.Charging) planarVelocity=desired;
        else planarVelocity=Vector3.MoveTowards(planarVelocity,desired,(State==Phase.Warning?12f:6f)*Time.deltaTime);
        if(unavailable) planarVelocity=Vector3.zero;
        verticalSpeed=motor.isGrounded?-2f:Mathf.Max(-18,verticalSpeed+Physics.gravity.y*Time.deltaTime);
        var flags=motor.Move(planarVelocity*Time.deltaTime+Vector3.up*(verticalSpeed*Time.deltaTime));
        if(State==Phase.Charging && (flags&CollisionFlags.Sides)!=0)BeginRecovery();
        if(visual && State!=Phase.Defeated)
            visual.localPosition=new Vector3(0,0,Time.time-hitAt<.18f ? -.08f*Mathf.Sin((Time.time-hitAt)/.18f*Mathf.PI):0);
    }
    void LateUpdate()
    {
        // Spine position is constant in the source clips. Reset the anchored
        // offset every frame, including when death interrupts an attack.
        if(bearSpine)bearSpine.localPosition=bearSpineRestLocalPosition;
        if(!boarAnimator || !boarAnimator.isActiveAndEnabled || IsDefeated)return;
        if((State==Phase.Approaching || State==Phase.Returning) && planarVelocity.sqrMagnitude>.04f)
        {
            // Follow the imported gait's own cycle: diagonal limbs move together,
            // and paws flex only on their forward swing. Blend in as the bear
            // accelerates so the gait does not pop at walk/run transitions.
            float cycle=boarAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime*Mathf.PI*2f;
            float stride=Mathf.Clamp01(planarVelocity.magnitude/1.5f);
            float step=Mathf.Sin(cycle);
            ApplyGait(bearFrontLeft,bearFrontLeftLower,step,stride,7f);
            ApplyGait(bearRearRight,bearRearRightLower,step,stride,6f);
            ApplyGait(bearFrontRight,bearFrontRightLower,-step,stride,7f);
            ApplyGait(bearRearLeft,bearRearLeftLower,-step,stride,6f);
        }
        if(State==Phase.Guarding)
        {
            // Slow breathing and a small head scan keep the guarding pose alive.
            if(bearSpine)bearSpine.rotation=Quaternion.AngleAxis(1.2f*Mathf.Sin(Time.time*1.1f),transform.right)*bearSpine.rotation;
            if(bearHead)bearHead.rotation=Quaternion.AngleAxis(4f*Mathf.Sin(Time.time*.7f),transform.up)*bearHead.rotation;
        }
        else if(State==Phase.Warning || State==Phase.Charging || (State==Phase.Recovering && Time.time-attackStarted<1.45f))
        {
            // Rise onto the hind legs during the warning, then bring both
            // forepaws inward as the existing charge reaches its contact point.
            // The imported clip still supplies secondary asymmetry and recovery.
            float elapsed=Time.time-attackStarted;
            float rise=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,.66f,elapsed));
            float settle=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.12f,1.45f,elapsed));
            float upright=rise*settle;
            float clinch=Mathf.Sin(Mathf.PI*Mathf.Clamp01((elapsed-.76f)/.60f))*upright;
            float rearAngle=55f*upright-8f*clinch;
            if(bearSpine)
            {
                // The spine pivot is forward of the hips. Restore the animated
                // hip anchor after tilting it so the rear feet do not sink.
                Vector3 hipBefore=Vector3.zero;
                int hipCount=0;
                if(bearRearLeft){hipBefore+=bearRearLeft.position;hipCount++;}
                if(bearRearRight){hipBefore+=bearRearRight.position;hipCount++;}
                bearSpine.rotation=Quaternion.AngleAxis(-rearAngle,transform.right)*bearSpine.rotation;
                if(hipCount>0)
                {
                    Vector3 hipAfter=Vector3.zero;
                    if(bearRearLeft)hipAfter+=bearRearLeft.position;
                    if(bearRearRight)hipAfter+=bearRearRight.position;
                    bearSpine.position+=(hipBefore-hipAfter)/hipCount;
                }
            }
            if(bearHead)bearHead.rotation=Quaternion.AngleAxis(30f*upright-7f*clinch,transform.right)*bearHead.rotation;
            // Counter the torso rotation on the rear legs so the stance stays
            // approximately planted; this simple imported rig has no foot IK.
            if(bearRearLeft)bearRearLeft.rotation=Quaternion.AngleAxis(rearAngle,transform.right)*bearRearLeft.rotation;
            if(bearRearRight)bearRearRight.rotation=Quaternion.AngleAxis(rearAngle,transform.right)*bearRearRight.rotation;
            if(bearFrontLeft)
            {
                bearFrontLeft.rotation=Quaternion.AngleAxis(32f*upright-6f*clinch-7f*clinch,transform.right)*bearFrontLeft.rotation;
                bearFrontLeft.rotation=Quaternion.AngleAxis(20f*clinch,transform.forward)*bearFrontLeft.rotation;
            }
            if(bearFrontRight)
            {
                bearFrontRight.rotation=Quaternion.AngleAxis(32f*upright-6f*clinch+7f*clinch,transform.right)*bearFrontRight.rotation;
                bearFrontRight.rotation=Quaternion.AngleAxis(-20f*clinch,transform.forward)*bearFrontRight.rotation;
            }
            if(bearFrontLeftLower)bearFrontLeftLower.rotation=Quaternion.AngleAxis(-18f*clinch,transform.right)*bearFrontLeftLower.rotation;
            if(bearFrontRightLower)bearFrontRightLower.rotation=Quaternion.AngleAxis(-12f*clinch,transform.right)*bearFrontRightLower.rotation;
        }
    }
    void ApplyGait(Transform upper,Transform lower,float step,float weight,float swingDegrees)
    {
        if(upper)upper.rotation=Quaternion.AngleAxis(swingDegrees*step*weight,transform.right)*upper.rotation;
        if(lower)lower.rotation=Quaternion.AngleAxis(7f*Mathf.Max(0f,-step)*weight,transform.right)*lower.rotation;
    }
    void Face(Vector3 target,float speed)
    {
        var direction=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
        if(direction.sqrMagnitude>.0001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),speed*Time.deltaTime);
    }
    bool HasContact()
    {
        Vector3 start=transform.position+Vector3.up*.8f,end=player.transform.position+Vector3.up*.9f;
        foreach(var h in Physics.RaycastAll(start,(end-start).normalized,Vector3.Distance(start,end),~0,QueryTriggerInteraction.Ignore))
            if(!h.collider.transform.IsChildOf(transform)&&!h.collider.transform.IsChildOf(player.transform))return false;
        return true;
    }
    void UpdateHud(float distance)
    {
        if(!hud)return;
        bool nearby=distance<18 && !player.IsDead && (!IsDefeated || Time.time-defeatedAt<5f);
        hud.alpha=Mathf.MoveTowards(hud.alpha,nearby?1:0,Time.deltaTime*4);
        if(healthFill)healthFill.localScale=new Vector3(CurrentHealth/Mathf.Max(1,maximumHealth),1,1);
        if(statusLabel)statusLabel.text=IsDefeated?"PASS CLEARED":State==Phase.Warning?"BEAR STRIKE INCOMING":State==Phase.Recovering?"BEAR RECOVERING":"BROWN BEAR  /  MOUNTAIN GUARD";
        if(hintLabel)hintLabel.text=IsDefeated?"The mountain path is open.":!player.IsKatanaDrawn?"E  DRAW KATANA   •   Defeat the bear to open the pass":State==Phase.Warning?"MOVE SIDEWAYS TO EVADE THE BEAR STRIKE":"LEFT CLICK / J  STRIKE   •   Attack while the bear recovers";
    }
}
