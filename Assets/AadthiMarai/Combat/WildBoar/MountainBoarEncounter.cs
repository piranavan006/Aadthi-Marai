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
    Vector3 home,chargeDirection,gateStart,corpseStart,corpseEnd;
    Quaternion homeRotation;
    float phaseUntil,verticalSpeed,defeatedAt,hitAt=-10f,nextHit,attackStarted;
    bool chargeConnected;
    int animState;

    void Awake()
    {
        motor=GetComponent<CharacterController>();home=transform.position;homeRotation=transform.rotation;CurrentHealth=maximumHealth;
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
            State=Phase.Defeated;defeatedAt=Time.time;Animate("Bear_Death");
            if(passBarrier)passBarrier.SetActive(false);
            // The carcass stays visible, without becoming a new route obstruction.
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
        State=Phase.Recovering;phaseUntil=Time.time+1.35f;Animate("Bear_Idle");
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
            return;
        }
        bool unavailable=player.IsDead || playerHealth.IsDefeated || player.UiInputBlocked;
        Vector3 motion=Vector3.zero;
        if(unavailable) {State=Phase.Guarding;Animate("Bear_Idle");}
        else if(FlatDistance(player.transform.position,home)>leashRadius || player.transform.position.z>96)
        {
            State=Phase.Returning;
            if(FlatDistance(transform.position,home)>.3f)motion=(home-transform.position).normalized*2f;
            else {State=Phase.Guarding;transform.rotation=homeRotation;}
            Animate(motion.sqrMagnitude>0?"Bear_Walk":"Bear_Idle");
        }
        else switch(State)
        {
            case Phase.Guarding:
                Animate("Bear_Idle");if(distance<detectionRange) {State=Phase.Approaching;phaseUntil=Time.time+.35f;}break;
            case Phase.Returning: State=Phase.Approaching;break;
            case Phase.Approaching:
                Face(player.transform.position,220);
                if(distance<3.25f && Time.time>=phaseUntil)BeginWarning();
                else {motion=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up).normalized*2.05f;Animate("Bear_Walk",1.5f);}break;
            case Phase.Warning:
                // Turn only during the first half of the tell. A sidestep can evade the locked charge.
                if(Time.time<phaseUntil-.42f)Face(player.transform.position,150);
                if(Time.time>=phaseUntil)
                {
                    chargeDirection=transform.forward;State=Phase.Charging;phaseUntil=Time.time+.40f;chargeConnected=false;Charges++;Animate("Bear_Attack",1.1f);
                }break;
            case Phase.Charging:
                motion=chargeDirection*3.6f;
                if(!chargeConnected && distance<2.1f && Mathf.Abs(player.transform.position.y-transform.position.y)<1.8f && HasContact())
                {float before=playerHealth.CurrentHealth;playerHealth.Damage(attackDamage);chargeConnected=true;if(playerHealth.CurrentHealth<before)SuccessfulCharges++;}
                if(Time.time>=phaseUntil || FlatDistance(transform.position,home)>leashRadius-1f)BeginRecovery();break;
            case Phase.Recovering:
                if(Time.time>=phaseUntil){State=Phase.Approaching;phaseUntil=Time.time+.15f;}break;
        }
        if(motion.sqrMagnitude>.001f && State!=Phase.Charging)Face(transform.position+motion,220);
        verticalSpeed=motor.isGrounded?-2f:Mathf.Max(-18,verticalSpeed+Physics.gravity.y*Time.deltaTime);
        var flags=motor.Move(Vector3.ProjectOnPlane(motion,Vector3.up)*Time.deltaTime+Vector3.up*(verticalSpeed*Time.deltaTime));
        if(State==Phase.Charging && (flags&CollisionFlags.Sides)!=0)BeginRecovery();
        if(visual && State!=Phase.Defeated)
            visual.localPosition=new Vector3(0,0,Time.time-hitAt<.18f ? -.08f*Mathf.Sin((Time.time-hitAt)/.18f*Mathf.PI):0);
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
