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
    AudioClip[] forestSteps, forestRunningSteps, sandSteps, stoneSteps;
    readonly RaycastHit[] surfaceHits = new RaycastHit[32];
    enum FootSurface { Forest, Sand, Stone }
    readonly System.Collections.Generic.List<AudioClip> normalizedFootsteps = new System.Collections.Generic.List<AudioClip>();
    Transform leftFoot, rightFoot;
    float previousDifference, nextStepTime, distance, lastGroundedMovement = float.NegativeInfinity;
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
        NormalizeFootsteps(footsteps);
        forestSteps=FindFootsteps(footsteps,"leaves");
        sandSteps=FindFootsteps(footsteps,"gravel","mud");
        stoneSteps=Resources.LoadAll<AudioClip>("HeroFootsteps");
        NormalizeFootsteps(stoneSteps);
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
    void OnEnable()
    {
        // Rebind after an Editor script reload as well as at first spawn.
        // Separate short grass-and-earth recordings for the forest running gait.
        forestRunningSteps=Resources.LoadAll<AudioClip>("ForestRunGrass");
        if(forestRunningSteps==null || forestRunningSteps.Length==0)
            forestRunningSteps=Resources.LoadAll<AudioClip>("HeroForestRunning");
        NormalizeFootsteps(forestRunningSteps);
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
            trackingFeet=false; lastFoot=0;
            // A single uneven-ground frame must not erase a whole stride.
            if (Time.time-lastGroundedMovement>.2f) distance=0f;
            return;
        }
        float speed=hero.GroundSpeed;
        lastGroundedMovement=Time.time;
        distance+=speed*Time.deltaTime;
        if (leftFoot && rightFoot && hero.animator)
        {
            Transform rig=hero.animator.transform;
            float difference=rig.InverseTransformPoint(leftFoot.position).y - rig.InverseTransformPoint(rightFoot.position).y;
            if (!trackingFeet) { previousDifference=difference; trackingFeet=true; }
            else
            {
                const float contactThreshold=.025f;
                int foot=0;
                if (previousDifference > -contactThreshold && difference <= -contactThreshold) foot=-1;
                else if (previousDifference < contactThreshold && difference >= contactThreshold) foot=1;
                previousDifference=difference;
                if (foot != 0 && foot != lastFoot && Time.time >= nextStepTime)
                {
                    lastFoot=foot; nextStepTime=Time.time+.18f; distance=0f;
                    PlayFootstep(speed);
                }
            }
        }
        // Some run clips keep both feet at almost the same height. Fall back
        // to actual distance travelled so those animations cannot go silent.
        if (distance >= (speed>3.5f ? 2f : 1.45f) && Time.time >= nextStepTime)
        {
            distance=0f; nextStepTime=Time.time+.18f; PlayFootstep(speed);
        }
    }
    void PlayFootstep(float speed)
    {
        AudioClip clip=step;
        var surface=DetectFootSurface();
        bool running=speed>3.5f;
        var choices=surface==FootSurface.Stone ? stoneSteps : surface==FootSurface.Sand ? sandSteps :
            running && forestRunningSteps!=null && forestRunningSteps.Length>0 ? forestRunningSteps : forestSteps;
        if (choices==null || choices.Length==0) choices=footsteps;
        if (choices != null && choices.Length > 0)
        {
            int index=Random.Range(0,choices.Length);
            if (choices.Length > 1 && index==lastClip) index=(index+1)%choices.Length;
            lastClip=index; clip=choices[index];
        }
        footstepSource.pitch=running && surface==FootSurface.Forest ? Random.Range(.98f,1.04f) :
            running ? Random.Range(1.04f,1.11f) : Random.Range(.96f,1.03f);
        footstepSource.PlayOneShot(clip,running ? .88f : .68f);
        StepsPlayed++;
    }
    static AudioClip[] FindFootsteps(AudioClip[] clips, params string[] names)
    {
        var matches=new System.Collections.Generic.List<AudioClip>();
        if(clips!=null) foreach(var clip in clips)
            if(clip) foreach(var name in names)
                if(clip.name.IndexOf(name,System.StringComparison.OrdinalIgnoreCase)>=0)
                { matches.Add(clip); break; }
        return matches.ToArray();
    }
    FootSurface DetectFootSurface()
    {
        // The temple's walkable floors include invisible support colliders, so
        // use the established temple boundary before checking ground materials.
        Vector3 p=transform.position;
        if(p.z>205f && p.x>-580f && p.x<60f) return FootSurface.Stone;
        Vector3 feet=transform.TransformPoint(motor.center)-transform.up*(motor.height*Mathf.Abs(transform.lossyScale.y)*.5f);
        int count=Physics.RaycastNonAlloc(feet+transform.up*.55f,-transform.up,surfaceHits,1.4f,~0,QueryTriggerInteraction.Ignore);
        float nearest=float.PositiveInfinity; RaycastHit ground=new RaycastHit();
        for(int i=0;i<count;i++)
        {
            var hit=surfaceHits[i];
            if(!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.normal.y<.35f || hit.distance>=nearest) continue;
            nearest=hit.distance;ground=hit;
        }
        if(!ground.collider) return FootSurface.Forest;
        if(ground.collider is TerrainCollider terrainCollider && terrainCollider.terrainData)
        {
            var data=terrainCollider.terrainData;var origin=terrainCollider.transform.position;
            int x=Mathf.Clamp(Mathf.FloorToInt((ground.point.x-origin.x)/data.size.x*data.alphamapWidth),0,data.alphamapWidth-1);
            int z=Mathf.Clamp(Mathf.FloorToInt((ground.point.z-origin.z)/data.size.z*data.alphamapHeight),0,data.alphamapHeight-1);
            var weights=data.GetAlphamaps(x,z,1,1);int best=0;
            for(int i=1;i<data.alphamapLayers;i++) if(weights[0,0,i]>weights[0,0,best]) best=i;
            var layers=data.terrainLayers;
            if(best<layers.Length && layers[best])
            {
                string name=(layers[best].name+" "+(layers[best].diffuseTexture?layers[best].diffuseTexture.name:" ")).ToLowerInvariant();
                // Ochre is also the ordinary dirt path through the forest.
                if(name.Contains("sand")) return FootSurface.Sand;
            }
            return FootSurface.Forest;
        }
        for(Transform part=ground.collider.transform;part;part=part.parent)
        {
            string name=part.name.ToLowerInvariant();
            if(name.Contains("cave floor") || name.Contains("tunnel") || name.Contains("sand") || name.Contains("mountain collision")) return FootSurface.Sand;
        }
        var renderer=ground.collider.GetComponent<Renderer>();
        if(renderer && renderer.sharedMaterial)
        {
            string name=renderer.sharedMaterial.name.ToLowerInvariant();
            if(name.Contains("sand") || name.Contains("cave floor")) return FootSurface.Sand;
        }
        return FootSurface.Forest;
    }
    void PlayHurt()
    {
        if (!source || !hurt) return;
        source.pitch=Random.Range(.92f,1.05f); source.PlayOneShot(hurt,.95f); HurtsPlayed++;
    }
    void NormalizeFootsteps(AudioClip[] footsteps)
    {
        if (footsteps == null) return;
        for (int i = 0; i < footsteps.Length; i++)
        {
            var original=footsteps[i];
            if (!original || original.samples<=0 || original.channels<=0 || original.length>3f) continue;
            var data=new float[original.samples*original.channels];
            if (!original.GetData(data,0)) continue;
            float peak=0f;
            foreach (float value in data) peak=Mathf.Max(peak,Mathf.Abs(value));
            if (peak<.0001f || peak>=.60f) continue;
            float gain=Mathf.Min(24f,.60f/peak);
            for (int sample=0;sample<data.Length;sample++) data[sample]*=gain;
            var normalized=AudioClip.Create(original.name+" (balanced)",original.samples,original.channels,original.frequency,false);
            normalized.SetData(data,0); footsteps[i]=normalized; normalizedFootsteps.Add(normalized);
        }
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
        foreach (var clip in normalizedFootsteps) if (clip) Destroy(clip);
        if (step) Destroy(step);
        if (swing && swing.name=="Katana swing") Destroy(swing);
        if (hurt && hurt.name=="Damage impact") Destroy(hurt);
    }
}
