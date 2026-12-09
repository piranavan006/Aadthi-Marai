using UnityEngine;

// A bridge guardian: the snake is distracted only after the severed branch lands.
public sealed class AadthiBridgeSnakeEncounter : MonoBehaviour
{
    const float Centre=-615f, CrossingZ=20f, WaterY=.65f, DistractionSeconds=18f;
    static readonly Vector3 GuardPosition=new Vector3(Centre-4.4f,1.48f,CrossingZ+.9f);
    AadthiForestRiver river;
    AadthiHeroMovement hero;
    AadthiKatanaCombat combat;
    JungleHealth health;
    Transform snake;
    readonly Transform[] bones=new Transform[24];
    readonly Quaternion[] rest=new Quaternion[24];
    readonly Transform[] branches=new Transform[2];
    readonly Vector3[] branchStart=new Vector3[2];
    BoxCollider blocker;
    Material snakeMaterial;
    AudioClip splashClip,hissClip;
    float attackStarted=-100f,nextAttack,cutStarted,distractionUntil;
    int cutSide=-1;bool slashHandled,damageApplied,splashPlayed,done;
    public bool IsReady => snake && bones[0] && bones[23] && branches[0] && branches[1];

    public void Initialize(AadthiForestRiver owner,Material wood)
    {
        river=owner;
        var prefab=Resources.Load<GameObject>("BridgeSnake/guardian_snake");
        var texture=Resources.Load<Texture2D>("BridgeSnake/guardian_snake_color");
        if(!prefab || !texture){Debug.LogError("Bridge snake model or texture is missing.");enabled=false;return;}
        var model=Instantiate(prefab,transform);model.name="Bridge guardian snake";snake=model.transform;
        // The FBX's skeleton starts at the tail; offset its origin so the
        // coiled body itself stays on the deck between the rails.
        snake.position=GuardPosition+new Vector3(2.34f,0,.98f);snake.localScale=Vector3.one*2.5f;
        foreach(var t in model.GetComponentsInChildren<Transform>(true))
            if(t.name.StartsWith("spine_") && int.TryParse(t.name.Substring(6),out int i) && i>=0 && i<bones.Length){bones[i]=t;rest[i]=t.localRotation;}
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(shader){snakeMaterial=new Material(shader);snakeMaterial.name="Bridge snake scales";snakeMaterial.mainTexture=texture;snakeMaterial.color=Color.white;if(snakeMaterial.HasProperty("_Smoothness"))snakeMaterial.SetFloat("_Smoothness",.17f);}
        foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){if(snakeMaterial)r.sharedMaterial=snakeMaterial;r.updateWhenOffscreen=true;}
        var wall=new GameObject("Snake body bridge obstruction");wall.transform.SetParent(transform,false);wall.transform.position=GuardPosition+Vector3.up*.64f;
        blocker=wall.AddComponent<BoxCollider>();blocker.size=new Vector3(.75f,1.35f,2.15f);
        for(int side=0;side<2;side++)BuildBranch(side,wood);
        splashClip=BuildSound(false);hissClip=BuildSound(true);
    }

    void BuildBranch(int side,Material wood)
    {
        float s=side==0?-1f:1f;
        var trunk=new GameObject("Overhanging dead branch "+side);trunk.transform.SetParent(transform,false);
        branchStart[side]=new Vector3(Centre+s*9.2f,2.40f,CrossingZ+3.25f);trunk.transform.position=branchStart[side];branches[side]=trunk.transform;
        var support=new GameObject("Dead tree support "+side);support.transform.SetParent(transform,false);support.transform.position=branchStart[side];
        Limb(support.transform,new Vector3(s*1.7f,-1.2f,0),new Vector3(s*1.7f,2.5f,0),.28f,wood);
        Limb(support.transform,new Vector3(s*1.7f,1.1f,0),Vector3.zero,.20f,wood);
        Limb(trunk.transform,Vector3.zero,new Vector3(-s*1.65f,.15f,0),.19f,wood);
        Limb(trunk.transform,new Vector3(-s*.85f,.05f,0),new Vector3(-s*1.50f,.56f,.40f),.09f,wood);
        Limb(trunk.transform,new Vector3(-s*.70f,.05f,0),new Vector3(-s*1.27f,.31f,-.39f),.07f,wood);
        Limb(trunk.transform,new Vector3(-s*1.22f,.35f,.23f),new Vector3(-s*1.64f,.67f,.50f),.045f,wood);
    }
    static void Limb(Transform parent,Vector3 a,Vector3 b,float radius,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name="Weathered branch";go.transform.SetParent(parent,false);
        go.transform.localPosition=(a+b)*.5f;go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        go.transform.localScale=new Vector3(radius,Vector3.Distance(a,b)*.5f,radius);go.GetComponent<Renderer>().sharedMaterial=material;
        var col=go.GetComponent<Collider>();if(col)Destroy(col);
    }

    void Update()
    {
        if(!hero){hero=FindAnyObjectByType<AadthiHeroMovement>();if(hero){combat=hero.GetComponent<AadthiKatanaCombat>();health=hero.GetComponent<JungleHealth>();}}
        if(!hero || !river || done)return;
        if(river.IsSolved){Finish();return;}
        if(blocker && blocker.enabled){var cc=hero.GetComponent<CharacterController>();if(cc && cc.bounds.Intersects(blocker.bounds))blocker.enabled=false;}
        else if(blocker && cutSide<0){var cc=hero.GetComponent<CharacterController>();if(cc && !cc.bounds.Intersects(blocker.bounds))blocker.enabled=true;}
        if(combat && combat.IsAttacking)
        {
            if(!slashHandled && combat.Progress>=.49f){slashHandled=true;TryCut(hero.transform,combat.reach);}
        }
        else slashHandled=false;
        if(cutSide>=0)
        {
            float elapsed=Time.time-cutStarted;
            if(!splashPlayed)
            {
                float p=Mathf.Clamp01(elapsed/1.05f);float side=cutSide==0?-1f:1f;
                if(branches[cutSide]){branches[cutSide].position=Vector3.Lerp(branchStart[cutSide],new Vector3(Centre+side*4.8f,WaterY+.18f,CrossingZ+3.6f),p*p);branches[cutSide].localRotation=Quaternion.Euler(p*80f,0,p*side*85f);}
                if(p>=1f){splashPlayed=true;distractionUntil=Time.time+DistractionSeconds;if(blocker)blocker.enabled=false;PlayAt(splashClip,new Vector3(Centre+side*4.8f,WaterY,CrossingZ+3.6f),.75f);}
            }
            else
            {
                float side=cutSide==0?-1f:1f;Vector3 hp=hero.transform.position;
                if((hp.x-Centre)*side < -7.6f && Mathf.Abs(hp.z-CrossingZ)<5f && hp.y>.65f){river.CompleteSnakeCrossing();Finish();return;}
                if(Time.time>=distractionUntil){ResetBranch();}
            }
        }
        bool distracted=splashPlayed && Time.time<distractionUntil;
        Vector3 head=bones[23]?bones[23].position:GuardPosition;
        Vector3 flat=Vector3.ProjectOnPlane(hero.transform.position-head,Vector3.up);
        if(!distracted && cutSide<0 && !hero.IsDead && flat.magnitude<3.1f && Time.time>=nextAttack)
        {attackStarted=Time.time;nextAttack=Time.time+2.8f;damageApplied=false;PlayAt(hissClip,snake.position,.55f);}
        float attack=Time.time-attackStarted;
        if(!distracted && !damageApplied && attack>=.7f && attack<1.2f)
        {damageApplied=true;if(flat.magnitude<1.45f && Mathf.Abs(hero.transform.position.y-head.y)<1.8f && health)health.DamageImpact(14f);}
    }
    bool TryCut(Transform attacker,float reach)
    {
        if(cutSide>=0 || done)return false;
        for(int i=0;i<2;i++)
        {
            Vector3 d=branchStart[i]-attacker.position;Vector3 flat=Vector3.ProjectOnPlane(d,Vector3.up);
            if(Mathf.Abs(d.y)>2f || flat.magnitude>reach || (flat.sqrMagnitude>.01f && Vector3.Angle(attacker.forward,flat)>65f))continue;
            cutSide=i;cutStarted=Time.time;splashPlayed=false;attackStarted=-100f;
            AadthiEncounterAudio.Play(branchStart[i],AadthiEncounterAudio.Cue.WoodBreak,.7f);return true;
        }
        return false;
    }
    void ResetBranch()
    {
        if(cutSide>=0 && branches[cutSide]){branches[cutSide].position=branchStart[cutSide];branches[cutSide].localRotation=Quaternion.identity;}
        cutSide=-1;splashPlayed=false;distractionUntil=0;nextAttack=Time.time+.8f;
    }
    void LateUpdate()
    {
        float attack=Time.time-attackStarted;
        float strike=attack<0 || attack>1.25f?0f:attack<.7f?-Mathf.Sin(attack/.7f*Mathf.PI*.5f)*.42f:Mathf.Sin(Mathf.Clamp01((attack-.7f)/.55f)*Mathf.PI)*1.1f;
        float distracted=splashPlayed && Time.time<distractionUntil?1f:0f;
        for(int i=0;i<bones.Length;i++)if(bones[i])
        {
            float coil=i>1&&i<20?12.6f:4.6f;
            float wave=Mathf.Sin(Time.time*1.8f-i*.4f)*1.3f;
            float head=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(14f,23f,i));
            float distractionTurn=cutSide==0?-6f:6f;
            float yaw=coil+wave-head*strike*14f+head*distracted*distractionTurn;
            float lift=head*(7f+strike*10f);
            bones[i].localRotation=rest[i]*Quaternion.Euler(lift,0,yaw);
        }
    }
    public string Hint
    {
        get
        {
            if(done)return "";
            if(cutSide>=0 && !splashPlayed)return "கிளை ஆற்றில் விழுகிறது...";
            if(splashPlayed)return "பாம்பின் கவனம் திசை திரும்பியது! ஓடி [SPACE] அழுத்திப் பாலத்தைக் கடக்கவும்.";
            if(hero && combat && !hero.IsKatanaDrawn)return "பாம்பு பாலத்தைக் காவல் காக்கிறது. [E] வாளை எடுங்கள்; சுற்றுப்புறத்தை கவனியுங்கள்.";
            if(hero)for(int i=0;i<2;i++)if(Vector3.ProjectOnPlane(hero.transform.position-branchStart[i],Vector3.up).magnitude<3f)return "தொங்கும் கிளை: அதன் பக்கம் நின்று வாளால் வெட்டுங்கள்.";
            return "பாம்பு பாலத்தைக் காவல் காக்கிறது. அதன் கவனத்தைத் திசை திருப்ப முடியுமா?";
        }
    }
    void Finish(){done=true;if(blocker)blocker.enabled=false;if(snake)snake.gameObject.SetActive(false);foreach(var b in branches)if(b)b.gameObject.SetActive(false);}
    void PlayAt(AudioClip clip,Vector3 where,float volume){if(clip)AudioSource.PlayClipAtPoint(clip,where,volume);}
    static AudioClip BuildSound(bool hiss)
    {
        const int rate=22050;float duration=hiss?.48f:.8f;int count=Mathf.CeilToInt(rate*duration);float[] data=new float[count];uint seed=hiss?391u:937u;float low=0;
        for(int i=0;i<count;i++){seed=seed*1664525u+1013904223u;float n=((seed>>8)/8388608f)-1f;float t=(float)i/rate;low+=(n-low)*(hiss?.25f:.08f);float env=Mathf.Sin(Mathf.PI*t/duration)*Mathf.Exp(-t*(hiss?1.2f:3.0f));data[i]=(hiss?(n-low)*.18f:low*.7f)*env;}
        var clip=AudioClip.Create(hiss?"Snake warning hiss":"Branch water splash",count,1,rate,false);clip.SetData(data,0);return clip;
    }
    void OnDestroy(){if(snakeMaterial)Destroy(snakeMaterial);if(splashClip)Destroy(splashClip);if(hissClip)Destroy(hissClip);}
}
