using UnityEngine;

// Hero action audio; footfalls follow the animated feet.
[DefaultExecutionOrder(250)]
[RequireComponent(typeof(AadthiHeroMovement), typeof(CharacterController))]
public sealed class AadthiHeroActionAudio : MonoBehaviour
{
    AadthiHeroMovement hero;
    CharacterController motor;
    AadthiKatanaCombat combat;
    JungleHealth health;
    AudioSource source, footstepSource, swingSource;
    AudioClip step, swing, hurt;
    AudioClip[] footsteps, swordSwings;
    Transform leftFoot, rightFoot;
    float previousDifference, nextStepTime, distance;
    bool trackingFeet, swingQueued;
    int lastFoot, lastClip = -1, lastSwordSwing = -1;
    int lastSwings;
    public int StepsPlayed { get; private set; }
    public int SwingsPlayed { get; private set; }
    public int HurtsPlayed { get; private set; }

    void Awake()
    {
        hero=GetComponent<AadthiHeroMovement>(); motor=GetComponent<CharacterController>();
        combat=GetComponent<AadthiKatanaCombat>(); health=GetComponent<JungleHealth>();
        source=gameObject.AddComponent<AudioSource>();
        // Player actions must stay audible even when the camera is distant.
        source.playOnAwake=false; source.spatialBlend=0f; source.volume=1f;
        footstepSource=gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake=false; footstepSource.spatialBlend=0f; footstepSource.volume=1f;
        swingSource=gameObject.AddComponent<AudioSource>();
        swingSource.playOnAwake=false; swingSource.spatialBlend=0f; swingSource.volume=1f;
        // Natural dirt, leaves and gravel one-shots, triggered by the animated feet.
        footsteps=Resources.LoadAll<AudioClip>("HeroFootstepsNatural");
        if(footsteps==null || footsteps.Length==0)footsteps=Resources.LoadAll<AudioClip>("HeroFootsteps");
        // Short recorded swishes: no metallic collision is played on a miss.
        swordSwings=Resources.LoadAll<AudioClip>("KatanaSwings");
        step=MakeEffect("Footstep fallback",0);
        swing=Resources.Load<AudioClip>("RealisticSfx/SwordSwing") ?? MakeEffect("Katana swing",1);
        hurt=Resources.Load<AudioClip>("RealisticSfx/BodyImpact") ?? MakeEffect("Damage impact",2);
        if (hero && hero.animator && hero.animator.isHuman)
        {
            leftFoot=hero.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot=hero.animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
        if (health) health.onDamaged.AddListener(PlayHurt);
        if (combat) lastSwings=combat.Swings;
    }
    void Update()
    {
        if (!hero || hero.IsDead) return;
        if (!combat) combat=GetComponent<AadthiKatanaCombat>();
        if (combat && combat.Swings!=lastSwings)
        {
            lastSwings=combat.Swings;
            swingQueued=true;
        }
        // Play the whoosh as the blade moves forward, after the wind-up.
        if (swingQueued && combat && combat.IsAttacking && combat.Progress>=.33f)
        {
            swingQueued=false;
            AudioClip clip=swing;
            if(swordSwings!=null && swordSwings.Length>0)
            {
                int index=Random.Range(0,swordSwings.Length);
                if(swordSwings.Length>1 && index==lastSwordSwing)index=(index+1)%swordSwings.Length;
                lastSwordSwing=index;clip=swordSwings[index];
            }
            if(clip){swingSource.pitch=Random.Range(.97f,1.03f);swingSource.PlayOneShot(clip,.8f);SwingsPlayed++;}
        }
        else if (swingQueued && combat && !combat.IsAttacking) swingQueued=false;
    }
    // LateUpdate sees the animated feet after the Animator has evaluated this frame.
    void LateUpdate()
    {
        if (!hero || hero.IsDead || !motor || !motor.enabled || hero.IsZiplining ||
            hero.IsSliding || hero.IsReactingToImpact || !(motor.isGrounded || hero.HasGroundSupport) ||
            hero.GroundSpeed < .6f)
        {
            trackingFeet=false; lastFoot=0; distance=0f;
            return;
        }
        float speed=hero.GroundSpeed;
        if (!leftFoot || !rightFoot || !hero.animator)
        {
            // A non-humanoid rig still gets audible footsteps.
            distance+=speed*Time.deltaTime;
            if (distance >= (speed>3.5f ? 2f : 1.45f)) { distance=0f; PlayFootstep(speed); }
            return;
        }
        Transform rig=hero.animator.transform;
        float difference=rig.InverseTransformPoint(leftFoot.position).y - rig.InverseTransformPoint(rightFoot.position).y;
        if (!trackingFeet) { previousDifference=difference; trackingFeet=true; return; }
        const float contactThreshold=.025f;
        int foot=0;
        if (previousDifference > -contactThreshold && difference <= -contactThreshold) foot=-1;
        else if (previousDifference < contactThreshold && difference >= contactThreshold) foot=1;
        previousDifference=difference;
        if (foot != 0 && foot != lastFoot && Time.time >= nextStepTime)
        {
            lastFoot=foot;
            nextStepTime=Time.time+.18f;
            PlayFootstep(speed);
        }
    }
    void PlayFootstep(float speed)
    {
        AudioClip clip=step;
        if (footsteps != null && footsteps.Length > 0)
        {
            int index=Random.Range(0,footsteps.Length);
            if (footsteps.Length > 1 && index==lastClip) index=(index+1)%footsteps.Length;
            lastClip=index; clip=footsteps[index];
        }
        bool running=speed>3.5f;
        footstepSource.pitch=running ? Random.Range(1.04f,1.11f) : Random.Range(.96f,1.03f);
        footstepSource.PlayOneShot(clip,running ? .88f : .68f);
        StepsPlayed++;
    }
    void PlayHurt()
    {
        if (!source || !hurt) return;
        source.pitch=Random.Range(.92f,1.05f); source.PlayOneShot(hurt,.95f); HurtsPlayed++;
    }
    static AudioClip MakeEffect(string label,int type)
    {
        const int rate=22050;
        float length=type==0 ? .22f : type==1 ? .38f : .34f;
        float[] samples=new float[Mathf.CeilToInt(rate*length)];
        var random=new System.Random(31+type);
        float low=0, peak=.001f;
        for (int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate, p=t/length;
            float noise=(float)random.NextDouble()*2-1;
            low+=(noise-low)*(type==1 ? .3f : .08f);
            float env=type==1 ? Mathf.Sin(Mathf.PI*p)*Mathf.Sin(Mathf.PI*p) : Mathf.Exp(-p*(type==0 ? 6f : 5f));
            float tone=Mathf.Sin(2*Mathf.PI*(type==0 ? 95f : 135f)*t);
            // A short filtered air sweep and faint metal ring track the blade,
            // while impact sounds are played only when a target is struck.
            samples[i]=type==1 ? ((noise-low)*.35f+low*.55f+Mathf.Sin(2f*Mathf.PI*780f*t)*.035f)*env : (low*.7f+tone*.25f)*env;
            peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
        }
        float gain=.85f/peak;
        for (int i=0;i<samples.Length;i++) samples[i]*=gain;
        var clip=AudioClip.Create(label,samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }
    void OnDestroy()
    {
        if (health) health.onDamaged.RemoveListener(PlayHurt);
        if (step) Destroy(step);
        if (swing && swing.name=="Katana swing") Destroy(swing);
        if (hurt && hurt.name=="Damage impact") Destroy(hurt);
    }
}
