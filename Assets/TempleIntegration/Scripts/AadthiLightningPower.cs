using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Sword-drawn aim: hold left mouse, press X, point at the ground or an enemy,
// and release left mouse. The storm is visual; each enemy is damaged once.
[DefaultExecutionOrder(-100)]
public sealed class AadthiLightningPower : MonoBehaviour
{
    const float Radius=5f, MaxRange=65f;
    const int Bolts=6, Points=13;
    public const int MaximumUses=2;
    public int UsesRemaining { get; private set; }=MaximumUses;
    public static bool Aiming { get; private set; }
    AadthiHeroMovement hero;
    AadthiKatanaCombat combat;
    AadthiFollowCamera follow;
    CursorLockMode oldCursor;
    bool oldVisible,validTarget;
    Vector3 target;
    Vector3 poseTarget;
    float poseWeight,castPoseUntil,castStarted;
    float nextThreatScan,hintUntil,noticeUntil;
    bool wasThreatNearby;
    string notice;
    LineRenderer marker;
    AadthiLightningVisual visual;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;Aiming=false;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        var setup=new GameObject("Lightning power setup");SceneManager.MoveGameObjectToScene(setup,scene);
        setup.AddComponent<AadthiLightningInstaller>();
    }
    void Awake(){hero=GetComponent<AadthiHeroMovement>();combat=GetComponent<AadthiKatanaCombat>();}
    public void RestoreUses(int uses){UsesRemaining=Mathf.Clamp(uses,0,MaximumUses);}
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse=Mouse.current;var keyboard=Keyboard.current;
        if(!hero || mouse==null || keyboard==null){CancelAim();return;}
        if(!hero.IsDead && !hero.UiInputBlocked && Time.unscaledTime>=nextThreatScan)
        {
            nextThreatScan=Time.unscaledTime+.5f;
            bool nearby=EnemiesNearby();
            if(nearby && !wasThreatNearby)hintUntil=Time.unscaledTime+9f;
            wasThreatNearby=nearby;
        }
        bool allowed=!hero.IsDead && !hero.UiInputBlocked && !hero.IsZiplining && !hero.IsReactingToImpact && hero.IsKatanaDrawn && Time.timeScale>0f && Application.isFocused;
        if(!allowed){CancelAim();poseWeight=0f;castPoseUntil=0f;return;}
        poseWeight=Mathf.MoveTowards(poseWeight,(Aiming || Time.time<castPoseUntil)?1f:0f,Time.deltaTime*4f);
        if(!Aiming && mouse.leftButton.isPressed && keyboard.xKey.wasPressedThisFrame)
        {
            if(UsesRemaining<=0){notice="LIGHTNING USED UP  •  0 / 2";noticeUntil=Time.unscaledTime+3f;return;}
            if(combat)combat.CancelForLightning();
            oldCursor=Cursor.lockState;oldVisible=Cursor.visible;
            follow=FindAnyObjectByType<AadthiFollowCamera>();
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Aiming=true;
            EnsureMarker();
            if(!visual)visual=gameObject.AddComponent<AadthiLightningVisual>();
        }
        if(!Aiming)return;
        validTarget=FindTarget(mouse.position.ReadValue(),out target);
        if(validTarget)poseTarget=target;
        if(marker){marker.enabled=validTarget;if(validTarget)UpdateMarker(target);}
        if(mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
        {
            bool fire=validTarget;Vector3 point=target;
            if(fire){castStarted=Time.time;castPoseUntil=Time.time+.85f;}
            CancelAim();
            if(fire)Strike(point);
        }
#endif
    }
    bool EnemiesNearby()
    {
        const float range=24f;Vector3 pos=transform.position;
        foreach(var enemy in FindObjectsByType<AadthiDreadwoodSkeleton>(FindObjectsSortMode.None))
            if(enemy && !enemy.IsDead && Vector3.Distance(enemy.transform.position,pos)<range)return true;
        foreach(var enemy in FindObjectsByType<MountainBoarEncounter>(FindObjectsSortMode.None))
            if(enemy && !enemy.IsDefeated && Vector3.Distance(enemy.transform.position,pos)<range)return true;
        return TempleGuardianMission.Instance && TempleGuardianMission.Instance.LightningEnemiesNearby(pos,range);
    }
    // Apply after the regular sword-holding pose, preserving the fitted grip.
    public bool ApplyCastPose()
    {
        if(poseWeight<=.001f || !hero || !hero.animator || !hero.animator.isHuman || !hero.IsKatanaDrawn || hero.IsDead || hero.IsReactingToImpact)return false;
        var upper=hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lower=hero.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var hand=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
        if(!upper || !lower || !hand)return false;
        Vector3 facing=Vector3.ProjectOnPlane(poseTarget-transform.position,Vector3.up);
        if(facing.sqrMagnitude<.01f)facing=transform.forward;
        facing=Vector3.RotateTowards(transform.forward,facing.normalized,55f*Mathf.Deg2Rad,0f);
        float blast=!Aiming && Time.time<castPoseUntil ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.24f,Time.time-castStarted)) : 0f;
        Vector3 raised=(Vector3.up*.95f+facing*.22f+transform.right*.17f).normalized;
        Vector3 released=(facing*.93f+Vector3.up*.24f+transform.right*.12f).normalized;
        Vector3 desired=Vector3.Slerp(raised,released,blast).normalized;
        var chest=hero.animator.GetBoneTransform(HumanBodyBones.Chest);
        if(chest)chest.localRotation=chest.localRotation*Quaternion.Euler((-7f+12f*blast)*poseWeight,0f,(-4f+7f*blast)*poseWeight);
        Vector3 upperDirection=lower.position-upper.position;
        if(upperDirection.sqrMagnitude>.001f)
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(upperDirection,desired),poseWeight*.90f)*upper.rotation;
        Vector3 forearm=hand.position-lower.position;
        if(forearm.sqrMagnitude>.001f)
            lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(forearm,desired),poseWeight*.80f)*lower.rotation;
        var grip=hero.animator.GetComponent<AadthiKatanaGrip>();
        if(grip && grip.Bind(hero.animator))
        {
            Quaternion towardBlade=Quaternion.FromToRotation(grip.Axis,desired)*hand.rotation;
            hand.rotation=Quaternion.Slerp(hand.rotation,towardBlade,poseWeight*.82f);
        }
        return true;
    }
    bool FindTarget(Vector2 screen,out Vector3 point)
    {
        point=default;
        Camera cam=Camera.main;if(!cam)return false;
        Ray ray=cam.ScreenPointToRay(screen);
        var hits=Physics.RaycastAll(ray,MaxRange,~0,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var hit in hits)
        {
            if(!hit.collider || hit.collider.transform.IsChildOf(transform))continue;
            point=hit.point;
            var enemy=hit.collider.GetComponentInParent<AadthiDreadwoodSkeleton>();
            var bear=hit.collider.GetComponentInParent<MountainBoarEncounter>();
            if(enemy || bear)
            {
                var under=Physics.RaycastAll(hit.point+Vector3.up*.5f,Vector3.down,5f,~0,QueryTriggerInteraction.Ignore);
                System.Array.Sort(under,(a,b)=>a.distance.CompareTo(b.distance));
                foreach(var ground in under)
                    if(ground.collider && !ground.collider.transform.IsChildOf(transform) &&
                       !(enemy && ground.collider.transform.IsChildOf(enemy.transform)) &&
                       !(bear && ground.collider.transform.IsChildOf(bear.transform))) { point=ground.point;break; }
            }
            return Vector3.Distance(transform.position,point)<=MaxRange;
        }
        return false;
    }
    void Strike(Vector3 point)
    {
        if(UsesRemaining<=0)return;
        UsesRemaining--;
        notice="LIGHTNING  "+UsesRemaining+" / "+MaximumUses+" LEFT";noticeUntil=Time.unscaledTime+3f;
        var checkpoint=GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
        if(checkpoint)checkpoint.MarkLightningUsed();
        foreach(var enemy in FindObjectsByType<AadthiDreadwoodSkeleton>(FindObjectsSortMode.None))
        {
            if(!enemy || enemy.IsDead || !enemy.HasEmerged || !InArea(enemy.transform.position,point))continue;
            enemy.TakeLightningHit();
        }
        foreach(var enemy in FindObjectsByType<MountainBoarEncounter>(FindObjectsSortMode.None))
            if(enemy && !enemy.IsDefeated && InArea(enemy.transform.position,point))enemy.TakeLightningHit();
        if(TempleGuardianMission.Instance)TempleGuardianMission.Instance.ApplyLightningAt(point,Radius);
        if(!visual)visual=gameObject.AddComponent<AadthiLightningVisual>();
        visual.Play(point);
        AadthiBoulderCameraShake.Request(.28f);
    }
    static bool InArea(Vector3 enemy,Vector3 point)
    {
        if(Mathf.Abs(enemy.y-point.y)>4f)return false;
        enemy.y=point.y;return (enemy-point).sqrMagnitude<=Radius*Radius;
    }
    void EnsureMarker()
    {
        if(marker)return;
        var go=new GameObject("Lightning target ring");go.transform.SetParent(transform,false);
        marker=go.AddComponent<LineRenderer>();marker.useWorldSpace=true;marker.loop=true;marker.positionCount=64;
        marker.widthMultiplier=.045f;marker.material=new Material(Shader.Find("Sprites/Default"));
        marker.startColor=marker.endColor=new Color(.34f,.67f,1f,.8f);marker.enabled=false;
    }
    void UpdateMarker(Vector3 point)
    {
        for(int i=0;i<marker.positionCount;i++)
        {
            float a=i*Mathf.PI*2f/marker.positionCount;
            marker.SetPosition(i,point+new Vector3(Mathf.Cos(a)*Radius,.07f,Mathf.Sin(a)*Radius));
        }
    }
    void CancelAim()
    {
        if(!Aiming)return;Aiming=false;validTarget=false;if(marker)marker.enabled=false;
        if(hero && !hero.IsDead && !hero.UiInputBlocked && Time.timeScale>0f && Application.isFocused)
        {
            if(oldCursor==CursorLockMode.Locked && follow)follow.CaptureCursor();
            else {Cursor.lockState=oldCursor;Cursor.visible=oldVisible;}
        }
    }
    void OnDisable(){CancelAim();}
    void OnDestroy(){CancelAim();if(marker && marker.material)Destroy(marker.material);}
    void OnGUI()
    {
        if(!hero || hero.IsDead || hero.UiInputBlocked || AadthiGameSettings.MenuVisible)return;
        string text=null;
        if(Aiming)text=(validTarget?"AIM AT ENEMIES  •  RELEASE LEFT CLICK":"POINT AT A SURFACE  •  RELEASE LEFT CLICK")+"  •  "+UsesRemaining+" / 2 LEFT";
        else if(Time.unscaledTime<noticeUntil)text=notice;
        else if(Time.unscaledTime<hintUntil)text=UsesRemaining>0?"E: DRAW KATANA  •  HOLD LEFT CLICK + X  •  AIM & RELEASE  •  LIGHTNING "+UsesRemaining+" / 2":"LIGHTNING USED UP  •  0 / 2";
        if(string.IsNullOrEmpty(text))return;
        float width=Mathf.Min(780f,Screen.width-20f);
        GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-210f,width,42f),text);
    }
}

public sealed class AadthiLightningInstaller : MonoBehaviour
{
    IEnumerator Start()
    {
        while(true){var hero=FindAnyObjectByType<AadthiHeroMovement>();if(hero){if(!hero.GetComponent<AadthiLightningPower>())hero.gameObject.AddComponent<AadthiLightningPower>();Destroy(gameObject);yield break;}yield return null;}
    }
}

// Reusable, layered branching bolts and a short light pulse. No full-screen flash.
[DefaultExecutionOrder(250)]
public sealed class AadthiLightningVisual : MonoBehaviour
{
    const int Bolts=7, Points=33, BranchesPerBolt=6;
    LineRenderer[] cores=new LineRenderer[Bolts],glows=new LineRenderer[Bolts],branches=new LineRenderer[Bolts*BranchesPerBolt];
    LineRenderer[] twigs=new LineRenderer[Bolts*BranchesPerBolt];
    LineRenderer beamCore,beamHalo;
    LineRenderer[] beamBranches=new LineRenderer[4],chargeArcs=new LineRenderer[3];
    readonly Vector3[] boltPath=new Vector3[Points],branchPath=new Vector3[9],twigPath=new Vector3[5];
    readonly Vector3[] beamPath=new Vector3[Points],chargePath=new Vector3[9];
    AadthiHeroMovement hero;
    Material material,haloMaterial;Texture2D haloTexture;Light flash;AudioSource sound;Coroutine sequence;Vector3 centre;
    void Awake()
    {
        hero=GetComponent<AadthiHeroMovement>();
        var shader=Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        if(shader)material=new Material(shader){name="Lightning glow (runtime)"};
        if(shader)
        {
            haloTexture=new Texture2D(2,64,TextureFormat.RGBA32,false){name="Soft lightning halo",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int y=0;y<64;y++)for(int x=0;x<2;x++)
            {
                float fall=Mathf.Clamp01(1f-Mathf.Abs((y/63f)*2f-1f));
                haloTexture.SetPixel(x,y,new Color(1,1,1,fall*fall));
            }
            haloTexture.Apply();haloMaterial=new Material(shader){name="Soft lightning halo (runtime)",mainTexture=haloTexture};
        }
        var root=new GameObject("Lightning strike effect");root.transform.SetParent(transform,false);
        for(int i=0;i<Bolts;i++)
        {
            glows[i]=MakeLine(root.transform,"Bolt glow",.8f,Points);glows[i].sharedMaterial=haloMaterial;
            cores[i]=MakeLine(root.transform,"Bolt core",.075f,Points);
            for(int j=0;j<BranchesPerBolt;j++)
            {
                int n=i*BranchesPerBolt+j;
                branches[n]=MakeLine(root.transform,"Bolt branch",.034f,9);
                twigs[n]=MakeLine(root.transform,"Bolt fine branch",.014f,5);
                branches[n].widthCurve=AnimationCurve.Linear(0f,1f,1f,.12f);
                twigs[n].widthCurve=AnimationCurve.Linear(0f,1f,1f,0f);
            }
        }
        beamCore=MakeLine(root.transform,"Katana lightning beam",.085f,Points);
        beamHalo=MakeLine(root.transform,"Katana lightning beam glow",.24f,Points);beamHalo.sharedMaterial=haloMaterial;
        for(int i=0;i<beamBranches.Length;i++)beamBranches[i]=MakeLine(root.transform,"Katana beam branch",.026f,9);
        for(int i=0;i<chargeArcs.Length;i++)chargeArcs[i]=MakeLine(root.transform,"Katana charge arc",.028f,9);
        flash=root.AddComponent<Light>();flash.type=LightType.Point;flash.range=17f;flash.color=new Color(.43f,.65f,1f);flash.enabled=false;
        sound=root.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=.35f;sound.minDistance=8f;sound.maxDistance=70f;sound.volume=.9f;
        sound.clip=Resources.Load<AudioClip>("RealisticSfx/Thunder");
        if(sound.clip && sound.clip.loadState==AudioDataLoadState.Unloaded)sound.clip.LoadAudioData();
    }
    LineRenderer MakeLine(Transform parent,string label,float width,int count)
    {
        var obj=new GameObject(label);obj.transform.SetParent(parent,false);
        var line=obj.AddComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=count;line.widthMultiplier=width;
        line.sharedMaterial=material;line.numCapVertices=2;line.enabled=false;return line;
    }
    public void Play(Vector3 point)
    {
        centre=point;if(sequence!=null)StopCoroutine(sequence);
        if(sound && sound.clip){sound.transform.position=point;sound.Play();}
        sequence=StartCoroutine(Animate());
    }
    void LateUpdate()
    {
        if(hero)hero.ApplyLightningCastPose(GetComponent<AadthiLightningPower>());
        bool charging=hero && hero.IsKatanaDrawn && !hero.IsDead && AadthiLightningPower.Aiming;
        if(!charging){foreach(var arc in chargeArcs)if(arc)arc.enabled=false;return;}
        Vector3 tip=hero.LightningSwordTip;
        var hand=hero.animator && hero.animator.isHuman?hero.animator.GetBoneTransform(HumanBodyBones.RightHand):null;
        Vector3 grip=hand?hand.position:hero.transform.position+Vector3.up;
        for(int i=0;i<chargeArcs.Length;i++)
        {
            float start=.12f+i*.12f,end=.62f+i*.15f;
            Vector3 a=Vector3.Lerp(grip,tip,start),b=Vector3.Lerp(grip,tip,Mathf.Min(end,1f));
            BuildPath(chargePath,a,b,.05f);chargeArcs[i].SetPositions(chargePath);
            float pulse=.65f+.3f*Mathf.Sin(Time.time*18f+i*2f);
            chargeArcs[i].startColor=chargeArcs[i].endColor=new Color(.36f,.72f,1f,pulse);
            chargeArcs[i].enabled=true;
        }
    }
    IEnumerator Animate()
    {
        float started=Time.time,nextPattern=0f;
        while(Time.time-started<1.3f)
        {
            float age=Time.time-started;
            if(age>=nextPattern){BuildBolts();BuildSwordBeam();nextPattern=age+.16f;}
            float fade=Mathf.Clamp01((1.3f-age)/.35f);
            float flicker=(age<.08f || Mathf.Sin(age*45f)>.0f?1f:.45f)*fade;
            for(int i=0;i<Bolts;i++)
            {
                cores[i].startColor=cores[i].endColor=new Color(.88f,.95f,1f,flicker);
                glows[i].startColor=glows[i].endColor=new Color(.2f,.48f,1f,.48f*flicker);
                for(int j=0;j<BranchesPerBolt;j++)
                {
                    int n=i*BranchesPerBolt+j;
                    branches[n].startColor=branches[n].endColor=new Color(.58f,.79f,1f,.9f*flicker);
                    twigs[n].startColor=twigs[n].endColor=new Color(.27f,.56f,1f,.72f*flicker);
                }
            }
            beamCore.startColor=beamCore.endColor=new Color(.9f,.97f,1f,flicker);
            beamHalo.startColor=beamHalo.endColor=new Color(.16f,.48f,1f,.22f*flicker);
            foreach(var branch in beamBranches)branch.startColor=branch.endColor=new Color(.38f,.7f,1f,.8f*flicker);
            if(flash){flash.enabled=true;flash.transform.position=centre+Vector3.up*2f;flash.intensity=4f*flicker;}
            yield return null;
        }
        for(int i=0;i<Bolts;i++){cores[i].enabled=false;glows[i].enabled=false;}
        foreach(var branch in branches)branch.enabled=false;
        foreach(var twig in twigs)twig.enabled=false;
        beamCore.enabled=false;beamHalo.enabled=false;foreach(var branch in beamBranches)branch.enabled=false;
        if(flash)flash.enabled=false;sequence=null;
    }
    void BuildSwordBeam()
    {
        Vector3 start=hero?hero.LightningSwordTip:transform.position;
        Vector3 end=centre+Vector3.up*.35f;
        float distance=Vector3.Distance(start,end);
        BuildPath(beamPath,start,end,Mathf.Clamp(distance*.045f,.10f,1.2f));
        beamCore.SetPositions(beamPath);beamHalo.SetPositions(beamPath);
        beamCore.enabled=beamHalo.enabled=true;
        for(int i=0;i<beamBranches.Length;i++)
        {
            int index=5+i*6;Vector3 a=beamPath[index];
            Vector3 b=a+new Vector3(Random.Range(-1.2f,1.2f),Random.Range(-.7f,1.1f),Random.Range(-1.2f,1.2f));
            BuildPath(branchPath,a,b,.18f);beamBranches[i].SetPositions(branchPath);beamBranches[i].enabled=true;
        }
    }
    void BuildBolts()
    {
        Camera camera=Camera.main;
        Vector3 side=camera?Vector3.ProjectOnPlane(camera.transform.right,Vector3.up).normalized:transform.right;
        if(side.sqrMagnitude<.1f)side=Vector3.right;
        Vector3 forward=Vector3.Cross(side,Vector3.up).normalized;
        for(int i=0;i<Bolts;i++)
        {
            float x=i==0?0f:(i%2==1?-1f:1f)*(i<3?3f:2f);
            float z=i<3?0f:(i<5?2.2f:-2.2f);
            Vector3 end=centre+side*x+forward*z+Vector3.up*.1f;
            Vector3 top=end+side*(x*1.7f+Random.Range(-1.2f,1.2f))+forward*Random.Range(-2f,2f)+Vector3.up*16f;
            BuildPath(boltPath,top,end,1.3f);
            cores[i].SetPositions(boltPath);glows[i].SetPositions(boltPath);
            for(int k=0;k<BranchesPerBolt;k++)
            {
                int n=i*BranchesPerBolt+k;
                Vector3 start=boltPath[Random.Range(5,26)];
                float sign=k%2==0?-1f:1f;
                Vector3 direction=(side*sign+forward*Random.Range(-.8f,.8f)).normalized;
                Vector3 endBranch=start+direction*Random.Range(1.6f,3.8f)+Vector3.down*Random.Range(1.2f,3.6f);
                BuildPath(branchPath,start,endBranch,.45f);branches[n].SetPositions(branchPath);branches[n].enabled=true;
                Vector3 twigStart=branchPath[Random.Range(3,6)];
                Vector3 twigEnd=twigStart+direction*Random.Range(.7f,1.8f)+forward*Random.Range(-.8f,.8f)+Vector3.down*Random.Range(.5f,1.4f);
                BuildPath(twigPath,twigStart,twigEnd,.22f);twigs[n].SetPositions(twigPath);twigs[n].enabled=true;
            }
            cores[i].enabled=glows[i].enabled=true;
        }
    }
    static void BuildPath(Vector3[] path,Vector3 start,Vector3 end,float jag)
    {
        int last=path.Length-1;path[0]=start;path[last]=end;
        for(int step=last;step>1;step/=2)
        {
            for(int j=0;j<last;j+=step)
                path[j+step/2]=(path[j]+path[j+step])*.5f+new Vector3(Random.Range(-jag,jag),Random.Range(-jag*.18f,jag*.18f),Random.Range(-jag,jag));
            jag*=.55f;
        }
    }
    void OnDisable(){if(flash)flash.enabled=false;for(int i=0;i<Bolts;i++){if(cores[i])cores[i].enabled=false;if(glows[i])glows[i].enabled=false;}foreach(var branch in branches)if(branch)branch.enabled=false;foreach(var twig in twigs)if(twig)twig.enabled=false;if(beamCore)beamCore.enabled=false;if(beamHalo)beamHalo.enabled=false;foreach(var branch in beamBranches)if(branch)branch.enabled=false;foreach(var arc in chargeArcs)if(arc)arc.enabled=false;}
    void OnDestroy(){if(material)Destroy(material);if(haloMaterial)Destroy(haloMaterial);if(haloTexture)Destroy(haloTexture);}
}
