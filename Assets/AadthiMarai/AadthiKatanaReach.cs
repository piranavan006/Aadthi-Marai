using UnityEngine;

// Ten authored pose targets, matching the supplied rear-view draw storyboard.
public class AadthiKatanaReach : MonoBehaviour
{
    public const float GripPhase=.36f;
    public static readonly float[] PoseTimes={0,.11f,.22f,.33f,.42f,.53f,.64f,.75f,.88f,1};
    Transform hero,clavicle,upper,lower,hand,mount;
    AadthiKatanaGrip grip;
    Vector3 rightLocal,gripLocal,restPalmLocal;
    Quaternion storedRotation;
    float phase,heightOffset,runCarry;
    int carryFrame=-1;
    Animator locomotion;
    public float RunCarryBlend=>runCarry;
    bool moving,holding,authoredDraw;
    public void UseKatanaDrawTargets(bool value){authoredDraw=value;}
    readonly Vector3[] palms=new Vector3[10],elbows=new Vector3[10],blades=new Vector3[10];
    public Quaternion SwordRotation { get; private set; }
    public int IKFrameCount { get; private set; }
    public int ContactConstraintFrameCount {get;private set;}
    public Vector3 CurrentPalmTarget { get; private set; }
    public Vector3 GripCenter => grip ? grip.Center : transform.position;
    public float WristDeviation { get; private set; }
    public float SwordAxisError { get; private set; }
    public float GripWeight => moving ? Smooth(Mathf.InverseLerp(.25f,.35f,phase)) : holding?1:0;
    Vector3 Right=>hero.TransformDirection(rightLocal).normalized;
    Vector3 Forward=>Vector3.Cross(Right,hero.up).normalized;
    Vector3 P(float x,float y,float z)=>hero.position+Right*x+hero.up*(y+heightOffset)+Forward*z;
    static float Smooth(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    public bool Begin(Animator animator,Transform wrist,Transform socket,Vector3 position,Quaternion rotation)
    {
        if(!animator||!animator.isHuman||animator.gameObject!=gameObject||!socket)return false;
        var owner=animator.GetComponentInParent<AadthiHeroMovement>();if(!owner)return false;
        hero=owner.transform;mount=socket;hand=wrist;locomotion=animator;
        clavicle=animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var left=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);if(!upper||!lower||!hand||!left)return false;
        grip=animator.GetComponent<AadthiKatanaGrip>();if(!grip)grip=animator.gameObject.AddComponent<AadthiKatanaGrip>();if(!grip.Bind(animator))return false;
        rightLocal=hero.InverseTransformDirection(Vector3.ProjectOnPlane(upper.position-left.position,hero.up).normalized);
        heightOffset=Vector3.Dot(upper.position-hero.position,hero.up)-1.40f;
        var target=mount.Find("Katana Grip Target");gripLocal=target?target.localPosition:position+rotation*new Vector3(0,-.065f,0);
        if(!holding)restPalmLocal=hero.InverseTransformPoint(grip.Center);
        storedRotation=rotation;phase=0;moving=true;IKFrameCount=0;ContactConstraintFrameCount=0;SwordRotation=grip.SwordRotation;return true;
    }
    public void SetPhase(float value){phase=Mathf.Clamp01(value);}
    public void End(){moving=false;}
    public void SetHolding(bool value){holding=value;}
    public void SetAuthoredContact(bool value){}
    public Quaternion GetHeldSwordRotation(Quaternion previous)=>grip?grip.SwordRotation:previous;
    public void ContactWristPose(out Vector3 position,out Quaternion rotation)
    {
        rotation=grip.WristForSword(mount.rotation*storedRotation);
        position=mount.TransformPoint(gripLocal)-grip.WristOffset(rotation);
    }
    public void ConstrainClipContact()
    {
        if(!hand||!grip||!moving)return;
        float weight=Smooth(Mathf.InverseLerp(.20f,.32f,phase))*(1-Smooth(Mathf.InverseLerp(.60f,.79f,phase)));
        if(weight<=0)return;
        ContactConstraintFrameCount++;
        Targets();int index=0;while(index<8&&phase>PoseTimes[index+1])index++;
        float segment=Mathf.InverseLerp(PoseTimes[index],PoseTimes[index+1],phase);
        Vector3 targetPalm=Curve(palms,index,segment),elbowHint=Curve(elbows,index,segment);
        Vector3 shoulder=upper.position;
        float a=Vector3.Distance(shoulder,lower.position),b=Vector3.Distance(lower.position,hand.position);
        Quaternion u0=upper.rotation,l0=lower.rotation,h0=hand.rotation;
        Quaternion ul0=upper.localRotation,ll0=lower.localRotation,hl0=hand.localRotation;
        float orientationWeight=1-Smooth(Mathf.InverseLerp(.60f,.77f,phase));
        Vector3 storedAxis=mount.rotation*storedRotation*Vector3.up;
        Quaternion neutralWrist=grip.NaturalWristLocal;
        Quaternion targetRotation=Quaternion.FromToRotation(grip.Axis,storedAxis)*h0;
        Vector3 wrist=targetPalm-grip.WristOffset(targetRotation);
        for(int pass=0;pass<5;pass++)
        {
            upper.rotation=u0;lower.rotation=l0;hand.rotation=h0;
            Vector3 delta=wrist-shoulder,axis=delta.normalized;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,(a+b)*.999f);
            float x=(a*a-b*b+distance*distance)/(2*distance),y=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Vector3 hint=Vector3.ProjectOnPlane(elbowHint-shoulder,axis).normalized;
            if(hint.sqrMagnitude<.01f)hint=Vector3.ProjectOnPlane(Right,axis).normalized;
            Vector3 elbow=shoulder+axis*x+hint*y;
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,shoulder+axis*distance-lower.position)*lower.rotation;
            // Share the handle alignment with forearm pronation instead of
            // bending the wrist sideways to do the entire correction.
            hand.localRotation=neutralWrist;
            Vector3 forearm=(hand.position-lower.position).normalized;
            Vector3 from=Vector3.ProjectOnPlane(grip.Axis,forearm),to=Vector3.ProjectOnPlane(storedAxis,forearm);
            if(from.sqrMagnitude>.0001f&&to.sqrMagnitude>.0001f) {
                float twist=Mathf.Clamp(Vector3.SignedAngle(from,to,forearm),-105f,105f)*orientationWeight;
                lower.rotation=Quaternion.AngleAxis(twist,forearm)*lower.rotation;hand.localRotation=neutralWrist;
            }
            Quaternion natural=hand.rotation;
            Quaternion aligned=Quaternion.FromToRotation(grip.Axis,storedAxis)*natural;
            hand.rotation=Quaternion.RotateTowards(natural,Quaternion.Slerp(natural,aligned,orientationWeight),30f);
            wrist+=targetPalm-grip.Center;
        }
        Quaternion ul1=upper.localRotation,ll1=lower.localRotation,hl1=hand.localRotation;
        // Preserve the clip outside the grasp and extraction window; local
        // blending keeps the wrist relaxed while the upper arm turns.
        upper.localRotation=Quaternion.Slerp(ul0,ul1,weight);
        lower.localRotation=Quaternion.Slerp(ll0,ll1,weight);
        hand.localRotation=Quaternion.Slerp(hl0,hl1,weight);
    }
    // The authored clip drives the skeleton; this only carries the katana.
    public void FollowAnimatedHand()
    {
        if(!grip||!mount)return;
        if(moving&&phase<.28f)grip.Open(Smooth(Mathf.InverseLerp(.07f,.17f,phase))*(1-Smooth(Mathf.InverseLerp(.23f,.28f,phase))));
        grip.Apply(GripWeight);
        float progress=moving?phase:1;
        Targets();int i=0;while(i<8&&progress>PoseTimes[i+1])i++;
        float t=Mathf.InverseLerp(PoseTimes[i],PoseTimes[i+1],progress);
        CurrentPalmTarget=Curve(palms,i,t);
        if(progress>=.32f)SwordAxisError=Vector3.Angle(grip.Axis,Vector3.Slerp(blades[i],blades[i+1],Smooth(t)));
        Vector3 face=Vector3.Slerp(mount.rotation*storedRotation*Vector3.forward,-Forward,Smooth(Mathf.InverseLerp(.64f,.75f,progress)));
        SwordRotation=Quaternion.LookRotation(face,grip.Axis);
    }
    void Targets()
    {
        Vector3 contact=mount.TransformPoint(gripLocal),shaft=mount.up.normalized;
        palms[0]=hero.TransformPoint(restPalmLocal);
        palms[1]=P(.36f,1.13f,-.22f);palms[2]=P(.42f,1.48f,-.18f);
        palms[3]=contact;palms[4]=authoredDraw?contact:contact+shaft*.055f;
        palms[5]=contact+shaft*.12f;palms[6]=contact+shaft*.29f+Right*.10f+Forward*.04f;
        // Finish outside the right shoulder, rather than passing the blade over the hat.
        palms[7]=P(.64f,1.70f,.10f);palms[8]=P(.56f,1.15f,.14f);palms[9]=P(.43f,.78f,.10f);
        elbows[0]=P(.23f,1.10f,.04f);elbows[1]=P(.47f,1.20f,-.02f);elbows[2]=P(.48f,1.32f,.06f);
        elbows[3]=P(.50f,1.65f,.15f);elbows[4]=elbows[3];elbows[5]=P(.50f,1.72f,.12f);
        elbows[6]=P(.47f,1.72f,.05f);elbows[7]=P(.53f,1.51f,.03f);elbows[8]=P(.46f,1.30f,.08f);elbows[9]=P(.34f,1.08f,.08f);
        Vector3 stored=mount.rotation*storedRotation*Vector3.up;
        for(int i=0;i<7;i++)blades[i]=stored;
        blades[7]=(Right*.88f-hero.up*.43f+Forward*.13f).normalized;
        blades[8]=(Right*.45f-hero.up*.88f+Forward*.13f).normalized;
        blades[9]=(Right*.25f-hero.up*.96f+Forward*.12f).normalized;
    }
    Vector3 Curve(Vector3[] points,int i,float t)
    {
        Vector3 a=points[i],b=points[i+1];float dt=PoseTimes[i+1]-PoseTimes[i];
        Vector3 m0=i==0||i==3||i==4?Vector3.zero:(points[i+1]-points[i-1])/(PoseTimes[i+1]-PoseTimes[i-1])*dt;
        Vector3 m1=i+1==9||i+1==3||i+1==4?Vector3.zero:(points[i+2]-points[i])/(PoseTimes[i+2]-PoseTimes[i])*dt;
        float t2=t*t,t3=t2*t;return (2*t3-3*t2+1)*a+(t3-2*t2+t)*m0+(-2*t3+3*t2)*b+(t3-t2)*m1;
    }
    public void EvaluatePose()
    {
        if(!hand||!grip||(!moving&&!holding))return;
        float lift=moving?(phase<.75f?Smooth(Mathf.InverseLerp(.42f,.75f,phase)):1-Smooth(Mathf.InverseLerp(.75f,.88f,phase)))*12f:0;
        if(clavicle&&lift>0)clavicle.rotation=Quaternion.AngleAxis(lift,Forward)*clavicle.rotation;
        Targets();Quaternion neutral=grip.NaturalWristLocal;
        if(!moving)
        {
            ApplyNaturalCarry(1);
            grip.Apply(1);SwordRotation=grip.SwordRotation;CurrentPalmTarget=grip.Center;return;
        }
        IKFrameCount++;
        int i=0;while(i<8&&phase>PoseTimes[i+1])i++;
        float t=Mathf.InverseLerp(PoseTimes[i],PoseTimes[i+1],phase);
        Vector3 palm=Curve(palms,i,t),elbow=Curve(elbows,i,t);
        Vector3 blade=Vector3.Slerp(blades[i],blades[i+1],Smooth(t)).normalized;
        float correction=Smooth(Mathf.InverseLerp(.24f,.32f,phase));
        // Spread fingers face behind the shoulder before grasping; after
        // contact the blade direction determines forearm pronation and grip.
        Quaternion openWrist=grip.WristForSword(Quaternion.LookRotation(Forward,-Right));
        blade=Vector3.Slerp(-Right,blade,correction).normalized;
        Vector3 storedFace=mount.rotation*storedRotation*Vector3.forward;
        Vector3 face=Vector3.Slerp(storedFace,-Forward,Smooth(Mathf.InverseLerp(.64f,.75f,phase)));
        Solve(palm,elbow,blade,neutral,30f,Smooth(Mathf.InverseLerp(.14f,.21f,phase)),openWrist,1-correction);
        if(phase<.30f)grip.Open(Smooth(Mathf.InverseLerp(.04f,.11f,phase))*(1-Smooth(Mathf.InverseLerp(.24f,.30f,phase))));
        // Blend to the same anatomical carry pose at both ends of draw/sheath.
        float carry=Smooth(Mathf.InverseLerp(.78f,.96f,phase));
        if(carry>0)ApplyNaturalCarry(carry);
        grip.Apply(GripWeight);SwordRotation=grip.SwordRotation;CurrentPalmTarget=Vector3.Lerp(palm,grip.Center,carry);
    }
    void ApplyNaturalCarry(float weight)
    {
        // Keep the relaxed idle guard, then bend the elbow for a stable
        // running carry. The blade rises outside the right shoulder, clear
        // of the legs and face; the free arm and both legs stay animated.
        if(carryFrame!=Time.frameCount){
            carryFrame=Time.frameCount;
            float target=locomotion?Mathf.InverseLerp(1.03f,1.75f,locomotion.GetFloat("Speed")):0;
            runCarry=Mathf.Lerp(runCarry,target,1-Mathf.Exp(-10f*Time.deltaTime));
        }
        Quaternion beforeUpper=upper.localRotation,beforeLower=lower.localRotation,beforeHand=hand.localRotation;
        Vector3 shoulder=upper.position;
        float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
        Vector3 side=hero.right,forward=hero.forward,up=hero.up;
        float breath=Mathf.Sin(Time.time*9f)*.016f*runCarry;
        Vector3 idlePalm=shoulder+side*(length*.12f)-up*(length*1.10f)+forward*(length*.18f);
        Vector3 runningPalm=shoulder+side*(length*.24f)-up*(length*(.62f+breath))+forward*(length*.47f);
        Vector3 idleElbow=shoulder+side*(length*.12f)-up*(length*.50f)+forward*(length*.06f);
        Vector3 runningElbow=shoulder+side*(length*.22f)-up*(length*.43f)-forward*(length*.08f);
        Vector3 idleBlade=(side*.18f-up*.52f+forward*.83f).normalized;
        Vector3 runningBlade=(side*.44f+up*.77f+forward*.46f).normalized;
        Solve(Vector3.Lerp(idlePalm,runningPalm,runCarry),Vector3.Lerp(idleElbow,runningElbow,runCarry),
            Vector3.Slerp(idleBlade,runningBlade,runCarry),grip.NaturalWristLocal,
            Mathf.Lerp(25f,32f,runCarry),1f,default(Quaternion),0,
            Mathf.Lerp(.08f,1f,runCarry),Mathf.Lerp(45f,75f,runCarry));
        upper.localRotation=Quaternion.Slerp(beforeUpper,upper.localRotation,weight);
        lower.localRotation=Quaternion.Slerp(beforeLower,lower.localRotation,weight);
        hand.localRotation=Quaternion.Slerp(beforeHand,hand.localRotation,weight);
    }
    public void BlendDrawFinish()
    {
        if(!moving||!hand||phase<=.55f)return;
        Quaternion beforeUpper=upper.localRotation,beforeLower=lower.localRotation,beforeHand=hand.localRotation;
        float weight=Smooth(Mathf.InverseLerp(.55f,.80f,phase));
        EvaluatePose();
        upper.localRotation=Quaternion.Slerp(beforeUpper,upper.localRotation,weight);
        lower.localRotation=Quaternion.Slerp(beforeLower,lower.localRotation,weight);
        hand.localRotation=Quaternion.Slerp(beforeHand,hand.localRotation,weight);
    }

    // Shape the actual sword arm through a wind-up, forward cut and recovery.
    // The rest of the existing combat clip still drives the torso and free arm.
    public void ApplyCombatCut(float progress, bool rightCut, float weight)
    {
        if(!hero || !upper || !lower || !hand || !grip || weight<=0f)return;
        float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
        if(length<.01f)return;
        Vector3 side=hero.right,up=hero.up,forward=hero.forward,shoulder=upper.position;
        // Reference: a broad, nearly level sweep with the sword arm extended
        // out to the side rather than an overhead chop.
        Vector3 wind=shoulder-side*(length*.24f)-up*(length*.35f)+forward*(length*.48f);
        Vector3 strike=shoulder+side*(length*.50f)-up*(length*.10f)+forward*(length*.65f);
        Vector3 finish=shoulder+side*(length*.88f)-up*(length*.10f)+forward*(length*.22f);
        if(!rightCut) { Vector3 swap=wind;wind=finish;finish=swap; }
        float prepare=Smooth(Mathf.InverseLerp(.02f,.24f,progress));
        float cut=Smooth(Mathf.InverseLerp(.24f,.56f,progress));
        Vector3 palm=Vector3.Lerp(Vector3.Lerp(grip.Center,wind,prepare),strike,cut);
        palm=Vector3.Lerp(palm,finish,Smooth(Mathf.InverseLerp(.56f,.76f,progress)));
        Vector3 elbow=shoulder+side*(length*.50f)-up*(length*.20f)+forward*(length*.14f);
        Vector3 bladeStart=(-side*.65f+up*.14f+forward*.75f).normalized;
        Vector3 bladeEnd=(side*.90f+up*.15f+forward*.40f).normalized;
        if(!rightCut) { Vector3 swap=bladeStart;bladeStart=bladeEnd;bladeEnd=swap; }
        Vector3 blade=Vector3.Slerp(bladeStart,bladeEnd,cut).normalized;
        Quaternion u=upper.localRotation,l=lower.localRotation,h=hand.localRotation;
        Solve(palm,elbow,blade,grip.NaturalWristLocal,38f,1f,default(Quaternion),0f,.3f,75f);
        upper.localRotation=Quaternion.Slerp(u,upper.localRotation,weight);
        lower.localRotation=Quaternion.Slerp(l,lower.localRotation,weight);
        hand.localRotation=Quaternion.Slerp(h,hand.localRotation,weight);
        SwordRotation=grip.SwordRotation;
    }
    void Solve(Vector3 palm,Vector3 elbowTarget,Vector3 blade,Quaternion neutral,float wristLimit,float orientationWeight=1f,Quaternion openWrist=default(Quaternion),float openWeight=0,float elbowDepthWeight=.08f,float twistLimit=45f)
    {
        Vector3 shoulder=upper.position;
        float a=Vector3.Distance(shoulder,lower.position),b=Vector3.Distance(lower.position,hand.position);if(a<.001f||b<.001f)return;
        Quaternion originalUpper=upper.rotation,originalLower=lower.rotation;
        Quaternion bestUpper=originalUpper,bestLower=originalLower,bestHand=hand.rotation;
        float bestError=float.MaxValue;
        Vector3 wristTarget=palm-(grip.Center-hand.position);
        for(int iteration=0;iteration<16;iteration++)
        {
            upper.rotation=originalUpper;lower.rotation=originalLower;hand.localRotation=neutral;
            Vector3 delta=wristTarget-shoulder;if(delta.sqrMagnitude<.000001f)return;
            Vector3 axis=delta.normalized;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.002f,(a+b)*.995f);
            float x=(a*a-b*b+d*d)/(2*d),y=Mathf.Sqrt(Mathf.Max(.000001f,a*a-x*x));
            Vector3 basis=Vector3.ProjectOnPlane(Right,axis).normalized;
            if(basis.sqrMagnitude<.01f)basis=Vector3.ProjectOnPlane(hero.up,axis).normalized;
            Vector3 tangent=Vector3.Cross(axis,basis);float angle=0,bestElbow=float.MaxValue;
            for(int sample=0;sample<48;sample++)
            {
                float theta=sample*Mathf.PI*2/48;Vector3 candidate=shoulder+axis*x+(basis*Mathf.Cos(theta)+tangent*Mathf.Sin(theta))*y;
                Vector3 elbowError=candidate-elbowTarget;
                float elbowScore=Mathf.Pow(Vector3.Dot(elbowError,Right),2)+Mathf.Pow(Vector3.Dot(elbowError,hero.up),2)+elbowDepthWeight*Mathf.Pow(Vector3.Dot(elbowError,Forward),2);
                if(elbowScore<bestElbow){bestElbow=elbowScore;angle=theta;}
            }
            float step=Mathf.PI*2/48;
            for(int refine=0;refine<5;refine++)
            {
                step*=.5f;float centerAngle=angle;
                for(int side=-1;side<=1;side+=2)
                {
                    float theta=centerAngle+side*step;Vector3 candidate=shoulder+axis*x+(basis*Mathf.Cos(theta)+tangent*Mathf.Sin(theta))*y;
                    Vector3 elbowError=candidate-elbowTarget;
                    float elbowScore=Mathf.Pow(Vector3.Dot(elbowError,Right),2)+Mathf.Pow(Vector3.Dot(elbowError,hero.up),2)+elbowDepthWeight*Mathf.Pow(Vector3.Dot(elbowError,Forward),2);
                    if(elbowScore<bestElbow){bestElbow=elbowScore;angle=theta;}
                }
            }
            Vector3 elbow=shoulder+axis*x+(basis*Mathf.Cos(angle)+tangent*Mathf.Sin(angle))*y;
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,shoulder+axis*d-lower.position)*lower.rotation;
            hand.localRotation=neutral;
            Vector3 forearm=(hand.position-lower.position).normalized;
            Vector3 from=Vector3.ProjectOnPlane(grip.Axis,forearm),to=Vector3.ProjectOnPlane(blade,forearm);
            if(from.sqrMagnitude>.0001f&&to.sqrMagnitude>.0001f)
            {
                float twist=Mathf.Clamp(Vector3.SignedAngle(from,to,forearm),-twistLimit,twistLimit)*orientationWeight;
                lower.rotation=Quaternion.AngleAxis(twist,forearm)*lower.rotation;hand.localRotation=neutral;
            }
            Quaternion natural=hand.rotation;
            Quaternion desired=Quaternion.FromToRotation(grip.Axis,blade)*natural;
            if(openWeight>0)desired=Quaternion.Slerp(desired,openWrist,openWeight);
            hand.rotation=Quaternion.Slerp(natural,Quaternion.RotateTowards(natural,desired,wristLimit),orientationWeight);
            Vector3 error=palm-grip.Center;
            float score=error.sqrMagnitude;
            if(score<bestError){bestError=score;bestUpper=upper.rotation;bestLower=lower.rotation;bestHand=hand.rotation;}
            wristTarget+=error*.65f;
        }
        upper.rotation=bestUpper;lower.rotation=bestLower;hand.rotation=bestHand;
        WristDeviation=Quaternion.Angle(neutral,hand.localRotation);SwordAxisError=Vector3.Angle(grip.Axis,blade);
    }
}
