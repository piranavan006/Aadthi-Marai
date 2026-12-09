using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// The old bear gate becomes a one-shot skeleton encounter on the first mountain bend.
public sealed class AadthiMountainSkeletonEncounter : MonoBehaviour
{
    const string RootName="AADTHI - mountain skeleton encounter";
    const int EnemyCount=11, BoulderCount=5;
    // The encounter is in the clearing immediately before the mountain gate.
    static readonly Vector3 Bend=new Vector3(-260f,3.4f,86f);
    AadthiHeroMovement hero;
    AadthiMedkitPickup rewardPickup;
    MountainBoarEncounter oldBear;
    Transform leftGate,rightGate;
    GameObject barrier, forwardSeal;
    readonly List<AadthiDreadwoodSkeleton> enemies=new List<AadthiDreadwoodSkeleton>();
    AadthiDreadwoodSkeleton lastLivingEnemy;
    readonly Vector3[] spawnPositions=new Vector3[EnemyCount];
    bool triggered,won,rewardDropped,boulderSpawned;
    float gateAngle=100f,noticeUntil,nextBoulderAt;
    int bouldersLaunched;
    Collider mountain;
    AudioSource dangerAudio;
    AudioClip dangerRumble;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiMountainSkeletonEncounter>();
    }
    void Start()
    {
        AadthiEncounterAudio.Prewarm();
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        oldBear=FindAnyObjectByType<MountainBoarEncounter>();
        if(oldBear)
        {
            leftGate=oldBear.gateVisual;rightGate=oldBear.gateVisualRight;barrier=oldBear.passBarrier;
            oldBear.enabled=false;if(oldBear.visual)oldBear.visual.gameObject.SetActive(false);
            var body=oldBear.GetComponent<CharacterController>();if(body)body.enabled=false;
            if(oldBear.hud)oldBear.hud.alpha=0;
            if(barrier)barrier.SetActive(false);
            SetGate(100f);
        }
        var ground=GameObject.Find("Closed walking mountain collision");if(ground)mountain=ground.GetComponent<Collider>();
        forwardSeal=new GameObject("Skeleton encounter forward boundary");forwardSeal.transform.SetParent(transform,false);
        forwardSeal.transform.position=new Vector3(-260f,25f,119f);
        forwardSeal.AddComponent<BoxCollider>().size=new Vector3(150f,100f,.5f);forwardSeal.SetActive(false);
    }
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(!hero||hero.IsDead)return;
        Vector3 p=hero.transform.position;
        var delta=Vector3.ProjectOnPlane(p-Bend,Vector3.up);
        if(!triggered && delta.sqrMagnitude<10f*10f && p.z<95.5f && Mathf.Abs(p.y-Bend.y)<4f && PrepareBendSpawnPoints())
        {
            triggered=true;noticeUntil=Time.time+9f;SpawnEnemies();
            StartDangerSound();
            if(leftGate || rightGate) AadthiEncounterAudio.Play(leftGate?leftGate.position:Bend,AadthiEncounterAudio.Cue.GateClose,.9f);
        }
        if(triggered&&!won)
        {
            bool alive=false;
            foreach(var enemy in enemies)if(enemy&&!enemy.IsDead){alive=true;lastLivingEnemy=enemy;break;}
            if(!alive && enemies.Count==EnemyCount)
            {
                won=true;noticeUntil=Time.time+8f;
                if(dangerAudio)dangerAudio.Stop();
                if(leftGate || rightGate) AadthiEncounterAudio.Play(leftGate?leftGate.position:Bend,AadthiEncounterAudio.Cue.GateOpen,.85f);
                if(barrier)barrier.SetActive(false);if(forwardSeal)forwardSeal.SetActive(false);
                if(!rewardDropped)
                {
                    // The final defeated skeleton carries the medical supplies and clue.
                    var source=lastLivingEnemy ? lastLivingEnemy.transform : hero.transform;
                    rewardPickup=AadthiMedkit.DropFromEncounter(source,hero);
                    rewardDropped=rewardPickup;
                }
            }
        }
        if(triggered && !won && barrier && !barrier.activeSelf && gateAngle<25f)barrier.SetActive(true);
        gateAngle=Mathf.MoveTowards(gateAngle,triggered&&!won?0f:100f,100f*Time.deltaTime);SetGate(gateAngle);
        // Start the wave as the hero enters the climb, after the gate fight.
        if(won && !boulderSpawned && IsOnMountainAscent(p))
        {
            boulderSpawned=true;nextBoulderAt=Time.time;
        }
        // Leave a clear interval between rocks so the player can move aside.
        if(boulderSpawned && bouldersLaunched<BoulderCount && Time.time>=nextBoulderAt)
        {
            var rock=new GameObject("Rolling mountain boulder "+(bouldersLaunched+1));
            rock.AddComponent<AadthiMountainBoulder>().Initialize(hero,mountain,bouldersLaunched);
            bouldersLaunched++;nextBoulderAt=Time.time+3.4f;
        }
    }
    // The climb follows a switchback: measure against the uphill path instead
    // of a small rectangular strip that players can accidentally miss.
    static bool IsOnMountainAscent(Vector3 position)
    {
        Vector3[] path={new Vector3(-260f,3.44f,96f),new Vector3(-285f,13f,110f),
                        new Vector3(-240f,25f,124f),new Vector3(-280f,40f,138f)};
        for(int i=0;i<path.Length-1;i++)
        {
            Vector3 a=path[i],b=path[i+1];
            Vector2 start=new Vector2(a.x,a.z), delta=new Vector2(b.x-a.x,b.z-a.z);
            Vector2 offset=new Vector2(position.x-a.x,position.z-a.z);
            float t=Vector2.Dot(offset,delta)/delta.sqrMagnitude;
            if(t<(i==0?.035f:0f) || t>1f) continue;
            if((offset-delta*t).sqrMagnitude>9f*9f) continue;
            float expectedHeight=Mathf.Lerp(a.y,b.y,t);
            if(position.y>=expectedHeight-5f && position.y<=expectedHeight+6f) return true;
        }
        return false;
    }
    void SetGate(float a){if(leftGate)leftGate.localRotation=Quaternion.Euler(0,-a,0);if(rightGate)rightGate.localRotation=Quaternion.Euler(0,a,0);}
    bool PrepareBendSpawnPoints()
    {
        // Place every skeleton on the real terrain in the clearing, never on
        // the mountain above or on foliage and other decorative geometry.
        for(int i=0;i<EnemyCount;i++)
        {
            float angle=i*Mathf.PI*2f/EnemyCount;
            Vector3 p=Bend+new Vector3(Mathf.Cos(angle)*3.5f,0f,Mathf.Sin(angle)*3.5f);
            var hits=Physics.RaycastAll(new Ray(p+Vector3.up*15f,Vector3.down),30f,~0,QueryTriggerInteraction.Ignore);
            bool found=false;float best=float.NegativeInfinity;Vector3 point=Vector3.zero;
            foreach(var hit in hits)
            {
                if(!(hit.collider is TerrainCollider) && hit.collider!=mountain)continue;
                if(hit.normal.y<.7f || Mathf.Abs(hit.point.y-Bend.y)>4f || hit.point.y<=best)continue;
                found=true;best=hit.point.y;point=hit.point;
            }
            if(!found)return false;
            spawnPositions[i]=point+Vector3.up*.03f;
        }
        return true;
    }
    void SpawnEnemies()
    {
        if(!hero)return;
        for(int i=0;i<EnemyCount;i++)
        {
            var go=new GameObject("Mountain skeletal warrior "+(i+1));go.transform.SetParent(transform,false);go.transform.position=spawnPositions[i];
            var enemy=go.AddComponent<AadthiDreadwoodSkeleton>();enemy.Initialize(hero,i*.24f,true);enemies.Add(enemy);
        }
    }
    void StartDangerSound()
    {
        // One shared spatial low rumble avoids stacking eleven loud loops.
        const int rate=22050;var samples=new float[rate*4];var random=new System.Random(9284);
        float low=0f;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate,n=(float)random.NextDouble()*2f-1f;
            low+=(n-low)*.012f;
            float fade=Mathf.Clamp01(Mathf.Min(i,samples.Length-1-i)/(rate*.3f));
            float pulse=.72f+.16f*Mathf.Sin(t*Mathf.PI*.5f);
            samples[i]=Mathf.Clamp((low*.7f+Mathf.Sin(2f*Mathf.PI*43f*t)*.07f)*pulse*fade,-.8f,.8f);
        }
        dangerRumble=AudioClip.Create("Mountain skeleton ominous rumble",samples.Length,1,rate,false);dangerRumble.SetData(samples,0);
        var sound=new GameObject("Skeleton encounter danger atmosphere");sound.transform.SetParent(transform,false);sound.transform.position=Bend;
        dangerAudio=sound.AddComponent<AudioSource>();dangerAudio.clip=dangerRumble;dangerAudio.loop=true;dangerAudio.spatialBlend=.75f;
        dangerAudio.minDistance=8f;dangerAudio.maxDistance=42f;dangerAudio.volume=.34f;dangerAudio.Play();
    }
    void OnDestroy(){if(dangerAudio)dangerAudio.Stop();if(dangerRumble)Destroy(dangerRumble);}
    void OnGUI()
    {
        if(!hero||hero.IsDead||AadthiGameSettings.MenuVisible||Time.time>=noticeUntil||(won&&rewardDropped&&!rewardPickup))return;
        string message=won?"பாதை திறந்தது  •  எலும்புக்கூட்டின் அருகில் T: மருத்துவப் பெட்டிகளையும் பாலக் குறிப்பையும் எடுக்கவும்":"இறந்தவர்கள் எழுகின்றனர்  •  வாயிலைத் திறக்க அனைத்து எலும்புக்கூடுகளையும் வெல்லுங்கள்";
        float w=Mathf.Min(650f,Screen.width-20f);AadthiTamilGUI.Box(new Rect((Screen.width-w)*.5f,Screen.height-155f,w,48f),message,16);
    }
}

// Follow the existing downhill switchback, rotating the rough stone as it descends.
public sealed class AadthiMountainBoulder : MonoBehaviour
{
    // Waypoint 4 is the actual summit; follow the ascent in reverse.
    static readonly Vector3[] Route={new Vector3(-280f,40f,138f),new Vector3(-240f,25f,124f),new Vector3(-285f,13f,110f),new Vector3(-260f,3.44f,96f)};
    AadthiHeroMovement hero;JungleHealth health;Collider ground;Transform visual;Material stone;Mesh mesh;Vector3[] shapeVertices;
    int segment,variant;float progress,speed=5f,radius=1.55f,nextChip,nextStoneImpact;bool hit,isFinal; AudioClip rumble,stoneImpact; AudioSource audioSource; Material dustMaterial; Texture2D dustTexture;
    public void Initialize(AadthiHeroMovement target,Collider terrain,int sequence=0)
    {
        hero=target;health=target?target.GetComponent<JungleHealth>():null;ground=terrain;
        variant=Mathf.Clamp(sequence,0,4);
        // Leave a dodge lane on the opposite side of the narrow path.
        radius=new[]{1.95f,2.10f,2.25f,2.45f,2.60f}[variant];
        isFinal=variant==4;nextChip=Time.time+.65f;
        speed=5f+variant*.18f;
        visual=new GameObject("Rough rolling rock").transform;visual.SetParent(transform,false);
        var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere);mesh=Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);Destroy(primitive);
        var verts=mesh.vertices;
        for(int i=0;i<verts.Length;i++){var v=verts[i];float n=Mathf.PerlinNoise(v.x*4.2f+3f+variant*3.7f,v.y*4.2f+v.z*3f+8f+variant*5.1f);verts[i]=v*(.84f+.31f*n);}
        mesh.vertices=verts;shapeVertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();
        visual.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=visual.gameObject.AddComponent<MeshRenderer>();
        var src=System.Array.Find(Resources.FindObjectsOfTypeAll<Material>(),m=>m&&m.name=="MountainGranite");
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        if(src)stone=new Material(src);else if(shader)stone=new Material(shader){color=new Color(.37f,.35f,.31f)};
        renderer.sharedMaterial=stone;visual.localScale=Vector3.one*(radius*2f);
        var start=Ground(Route[0],out var startNormal);transform.position=start+Vector3.up*ContactOffset(startNormal);
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=.8f;audioSource.minDistance=18f;audioSource.maxDistance=150f;audioSource.rolloffMode=AudioRolloffMode.Linear;audioSource.loop=true;audioSource.volume=.58f;audioSource.dopplerLevel=.25f;
        // Low rolling weight, irregular gravel and repeated ground contacts.
        const int rate=22050;var data=new float[rate*4];var random=new System.Random(892+variant*37);float low=0f,grit=0f;
        for(int i=0;i<data.Length;i++)
        {
            float n=(float)random.NextDouble()*2f-1f;low+=(n-low)*.025f;grit+=(n-grit)*.28f;
            float t=i/(float)rate;float pulse=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(2f*Mathf.PI*(t*1.35f+.07f*Mathf.Sin(t*1.8f)))),4f);
            float rumbling=Mathf.Sin(2f*Mathf.PI*(44f*t+.7f*Mathf.Sin(t*1.7f)))*(.10f+.12f*pulse);
            float fade=Mathf.Clamp01(Mathf.Min(i,data.Length-1-i)/(rate*.12f));
            data[i]=Mathf.Clamp((low*1.15f+grit*(.08f+.22f*pulse)+rumbling)*fade,-.9f,.9f);
        }
        rumble=AudioClip.Create("Rolling stone rumble",data.Length,1,rate,false);rumble.SetData(data,0);audioSource.clip=rumble;audioSource.Play();
        stoneImpact=Resources.Load<AudioClip>("RealisticSfx/StoneImpact") ?? Resources.Load<AudioClip>("GuardianAudio/StoneFootstep");nextStoneImpact=Time.time+Random.Range(.35f,.75f);
        var dustObject=new GameObject("Dust from rolling stone");dustObject.transform.SetParent(transform,false);dustObject.transform.localPosition=Vector3.down*(radius*.74f);
        var particles=dustObject.AddComponent<ParticleSystem>();var main=particles.main;main.loop=true;main.startLifetime=.9f;main.startSpeed=.7f;main.startSize=.55f;main.startColor=new Color(.54f,.48f,.38f,.45f);main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=particles.emission;emission.rateOverTime=16f;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=35f;shape.radius=.65f;
        var dustShader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(dustShader)
        {
            dustTexture=new Texture2D(32,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};var colors=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f;float a=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.5f);colors[y*32+x]=new Color(1f,1f,1f,a);}
            dustTexture.SetPixels(colors);dustTexture.Apply();dustMaterial=new Material(dustShader);
            if(dustMaterial.HasProperty("_BaseMap"))dustMaterial.SetTexture("_BaseMap",dustTexture);
            if(dustMaterial.HasProperty("_MainTex"))dustMaterial.SetTexture("_MainTex",dustTexture);
            if(dustMaterial.HasProperty("_BaseColor"))dustMaterial.SetColor("_BaseColor",Color.white);
            if(dustMaterial.HasProperty("_Surface"))dustMaterial.SetFloat("_Surface",1f);
            if(dustMaterial.HasProperty("_SrcBlend"))dustMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            if(dustMaterial.HasProperty("_DstBlend"))dustMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            if(dustMaterial.HasProperty("_ZWrite"))dustMaterial.SetFloat("_ZWrite",0f);
            dustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dustMaterial.EnableKeyword("_ALPHABLEND_ON");
            dustMaterial.DisableKeyword("_ALPHATEST_ON");
            dustMaterial.SetOverrideTag("RenderType","Transparent");
            dustMaterial.renderQueue=3000;particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustMaterial;
        }
        else particles.GetComponent<ParticleSystemRenderer>().enabled=false;
        // Fade each soft-edged puff instead of letting square billboards pop out.
        var dustFade=particles.colorOverLifetime;dustFade.enabled=true;
        var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
            new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.18f),new GradientAlphaKey(0f,1f)});
        dustFade.color=gradient;
        particles.Play();Destroy(gameObject,20f);
    }
    Vector3 Ground(Vector3 p,out Vector3 normal)
    {
        normal=Vector3.up;
        if(ground&&ground.Raycast(new Ray(new Vector3(p.x,100f,p.z),Vector3.down),out var h,180f)){p.y=h.point.y;normal=h.normal;}
        return p;
    }
    float ContactOffset(Vector3 normal)
    {
        // Fit the lowest rotated mesh vertex to the local ground tangent plane.
        // Near-vertical hits use a safe horizontal approximation.
        if(normal.y<.35f)normal=Vector3.up;
        float lowest=float.PositiveInfinity;
        foreach(var vertex in shapeVertices)
            lowest=Mathf.Min(lowest,Vector3.Dot(normal,visual.rotation*(vertex*(radius*2f))));
        return Mathf.Max(0f,-lowest/normal.y);
    }
    void Update()
    {
        if(segment>=Route.Length-1){Destroy(gameObject);return;}
        float dt=Time.deltaTime;speed=Mathf.Min(10f,speed+1.3f*dt);
        if(audioSource)
        {
            audioSource.pitch=Mathf.Lerp(.85f,1.08f,Mathf.InverseLerp(5f,10f,speed));
            if(stoneImpact&&Time.time>=nextStoneImpact)
            {
                audioSource.PlayOneShot(stoneImpact,.28f);
                nextStoneImpact=Time.time+Random.Range(.65f,1.05f)*Mathf.Lerp(1.1f,.8f,Mathf.InverseLerp(5f,10f,speed));
            }
        }
        float length=Vector3.Distance(Route[segment],Route[segment+1]);progress+=speed*dt/Mathf.Max(1f,length);
        while(progress>=1f&&segment<Route.Length-1){progress-=1f;segment++;}
        if(segment>=Route.Length-1){Destroy(gameObject);return;}
        Vector3 previous=transform.position;
        Vector3 path=Route[segment+1]-Route[segment];
        Vector3 side=Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(path,Vector3.up).normalized);
        // Weave across the lane but return to the route at each bend, so the
        // boulder never teleports sideways when the downhill segment changes.
        float weave=Mathf.Sin(progress*Mathf.PI*4f+variant*.55f)*Mathf.Sin(progress*Mathf.PI)*1.15f;
        Vector3 groundPoint=Ground(Vector3.Lerp(Route[segment],Route[segment+1],progress)+side*weave,out var groundNormal);
        Vector3 flat=Vector3.ProjectOnPlane(groundPoint-previous,Vector3.up);
        if(flat.sqrMagnitude>.00001f)visual.rotation=Quaternion.AngleAxis(flat.magnitude/radius*Mathf.Rad2Deg,Vector3.Cross(Vector3.up,flat.normalized))*visual.rotation;
        Vector3 next=groundPoint+Vector3.up*ContactOffset(groundNormal);
        transform.position=next;
        // Every boulder sheds the same small bouncing stones as the final one.
        if(Time.time>=nextChip)
        {
            nextChip=Time.time+Random.Range(.40f,.65f);
            SpawnChips(flat);
        }
        if(hero&&!hero.IsDead)
        {
            float distance=Vector3.Distance(hero.transform.position,transform.position);
            float strength=Mathf.Clamp01(1f-distance/(isFinal?30f:19f))*(isFinal?1f:.38f);
            if(strength>.01f)AadthiBoulderCameraShake.Request(strength);
        }
        if(!hit&&hero&&health&&!hero.IsDead&&!health.IsDefeated)
        {
            var closest=previous;Vector3 line=next-previous;float t=line.sqrMagnitude>.0001f?Mathf.Clamp01(Vector3.Dot(hero.transform.position+Vector3.up*.9f-previous,line)/line.sqrMagnitude):0f;closest+=line*t;
            if(Vector3.Distance(closest,hero.transform.position+Vector3.up*.9f)<radius+.45f){hit=true;health.DamageImpact(60f);if(!health.IsDefeated)hero.ApplyFallingTreeImpact(flat.normalized);}
        }
    }
    void SpawnChips(Vector3 travel)
    {
        Vector3 direction=travel.sqrMagnitude>.001f?travel.normalized:Vector3.back;
        for(int i=0;i<3;i++)
        {
            var chip=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            chip.name="Stone chips from rolling boulder";
            var collider=chip.GetComponent<Collider>();if(collider)Destroy(collider);
            // Chips can outlive their parent boulder. Give each one its own
            // material so it stays visible when the boulder is destroyed.
            var chipMaterial=stone?new Material(stone):null;
            if(chipMaterial)chip.GetComponent<Renderer>().sharedMaterial=chipMaterial;
            float size=Random.Range(.12f,.31f);chip.transform.localScale=new Vector3(size,size*Random.Range(.65f,1f),size*Random.Range(.65f,1.3f));
            var radial=Random.onUnitSphere;radial.y=Mathf.Abs(radial.y)*.65f;
            chip.transform.position=transform.position+radial*(radius*.88f);
            var debris=chip.AddComponent<AadthiBoulderChip>();
            debris.Launch(radial*Random.Range(1.4f,2.8f)-direction*Random.Range(.5f,1.5f)+Vector3.up*.8f,ground,chipMaterial);
        }
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(stone)Destroy(stone);if(rumble)Destroy(rumble);if(dustMaterial)Destroy(dustMaterial);if(dustTexture)Destroy(dustTexture);}
}

// Short-lived cosmetic fragments do not interfere with the player's collisions.
public sealed class AadthiBoulderChip : MonoBehaviour
{
    Vector3 velocity;Collider ground;Material ownedMaterial;
    public void Launch(Vector3 initial,Collider terrain,Material material){velocity=initial;ground=terrain;ownedMaterial=material;Destroy(gameObject,1.8f);}
    void Update()
    {
        float dt=Time.deltaTime;velocity+=Vector3.down*9.81f*dt;
        Vector3 next=transform.position+velocity*dt;
        if(ground&&ground.Raycast(new Ray(next+Vector3.up*1f,Vector3.down),out var h,2f)&&next.y<h.point.y+.08f)
        {next.y=h.point.y+.08f;velocity.y=Mathf.Abs(velocity.y)*.3f;velocity.x*=.65f;velocity.z*=.65f;}
        transform.position=next;transform.Rotate(new Vector3(140f,220f,100f)*dt,Space.Self);
    }
    void OnDestroy(){if(ownedMaterial)Destroy(ownedMaterial);}
}

[DefaultExecutionOrder(10000)]
public sealed class AadthiBoulderCameraShake : MonoBehaviour
{
    static AadthiBoulderCameraShake instance;float amplitude;
    public static void Request(float strength)
    {
        if(!instance)
        {
            var camera=Camera.main;if(!camera)return;
            instance=camera.GetComponent<AadthiBoulderCameraShake>();
            if(!instance)instance=camera.gameObject.AddComponent<AadthiBoulderCameraShake>();
        }
        instance.amplitude=Mathf.Max(instance.amplitude,Mathf.Clamp01(strength));
    }
    void LateUpdate()
    {
        // The follow camera supplies a fresh pose every frame. Apply a small,
        // distance-weighted offset after that pose is calculated.
        if(amplitude<=.001f)return;
        float t=Time.time*17f;float a=amplitude;
        transform.position+=transform.right*(Mathf.Sin(t)*.055f*a)+transform.up*(Mathf.Sin(t*1.37f)*.035f*a);
        transform.rotation*=Quaternion.Euler(Mathf.Sin(t*1.1f)*.45f*a,0f,Mathf.Sin(t*.85f)*.65f*a);
        amplitude=Mathf.MoveTowards(amplitude,0f,Time.deltaTime*2f);
    }
    void OnDestroy(){if(instance==this)instance=null;}
}
