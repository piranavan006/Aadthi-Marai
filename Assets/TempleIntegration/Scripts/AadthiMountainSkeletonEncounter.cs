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
    MountainBoarEncounter oldBear;
    Transform leftGate,rightGate;
    GameObject barrier, forwardSeal;
    readonly List<AadthiDreadwoodSkeleton> enemies=new List<AadthiDreadwoodSkeleton>();
    readonly Vector3[] spawnPositions=new Vector3[EnemyCount];
    bool triggered,won,rewardDropped,boulderSpawned;
    float gateAngle=100f,noticeUntil,nextBoulderAt;
    int bouldersLaunched;
    Collider mountain;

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
        }
        if(triggered&&!won)
        {
            bool alive=false;
            foreach(var enemy in enemies)if(enemy&&!enemy.IsDead){alive=true;break;}
            if(!alive && enemies.Count==EnemyCount)
            {
                won=true;noticeUntil=Time.time+8f;
                if(barrier)barrier.SetActive(false);if(forwardSeal)forwardSeal.SetActive(false);
                if(!rewardDropped){rewardDropped=true;transform.position=hero.transform.position;AadthiMedkit.DropFromBear(transform,hero);}
            }
        }
        if(triggered && !won && barrier && !barrier.activeSelf && gateAngle<25f)barrier.SetActive(true);
        gateAngle=Mathf.MoveTowards(gateAngle,triggered&&!won?0f:100f,100f*Time.deltaTime);SetGate(gateAngle);
        // Rolling stone arrives later on the climb, after the encounter has been cleared.
        if(won&&!boulderSpawned && p.z>112f && p.z<131f && p.y>15f && p.y<34f)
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
            var enemy=go.AddComponent<AadthiDreadwoodSkeleton>();enemy.Initialize(hero,i*.24f);enemies.Add(enemy);
        }
    }
    void OnGUI()
    {
        if(!hero||hero.IsDead||AadthiGameSettings.MenuVisible||Time.time>=noticeUntil)return;
        string message=won?"THE PATH IS OPEN  •  T: CLAIM MEDKITS AND BRIDGE CLUE":"THE DEAD RISE  •  DEFEAT ALL SKELETONS TO OPEN THE GATE";
        float w=Mathf.Min(650f,Screen.width-20f);GUI.Box(new Rect((Screen.width-w)*.5f,Screen.height-155f,w,40f),message);
    }
}

// Follow the existing downhill switchback, rotating the rough stone as it descends.
public sealed class AadthiMountainBoulder : MonoBehaviour
{
    static readonly Vector3[] Route={new Vector3(-240.3f,25f,123.9f),new Vector3(-284.65f,12.96f,109.8f),new Vector3(-260f,3.44f,95.3f)};
    AadthiHeroMovement hero;JungleHealth health;Collider ground;Transform visual;Material stone;Mesh mesh;
    int segment;float progress,speed=5f,radius=1.55f,laneOffset,nextChip;bool hit,isFinal; AudioClip rumble; AudioSource audioSource; Material dustMaterial; Texture2D dustTexture;
    public void Initialize(AadthiHeroMovement target,Collider terrain,int sequence=0)
    {
        hero=target;health=target?target.GetComponent<JungleHealth>():null;ground=terrain;
        int variant=Mathf.Clamp(sequence,0,4);
        radius=new[]{1.15f,1.38f,1.64f,1.95f,2.35f}[variant];
        laneOffset=new[]{-.35f,.3f,-.25f,.25f,0f}[variant];
        isFinal=variant==4;nextChip=Time.time+.65f;
        speed=5f+variant*.18f;
        visual=new GameObject("Rough rolling rock").transform;visual.SetParent(transform,false);
        var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere);mesh=Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);Destroy(primitive);
        var verts=mesh.vertices;
        for(int i=0;i<verts.Length;i++){var v=verts[i];float n=Mathf.PerlinNoise(v.x*4.2f+3f+variant*3.7f,v.y*4.2f+v.z*3f+8f+variant*5.1f);verts[i]=v*(.84f+.31f*n);}
        mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();
        visual.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=visual.gameObject.AddComponent<MeshRenderer>();
        var src=System.Array.Find(Resources.FindObjectsOfTypeAll<Material>(),m=>m&&m.name=="MountainGranite");
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        if(src)stone=new Material(src);else if(shader)stone=new Material(shader){color=new Color(.37f,.35f,.31f)};
        renderer.sharedMaterial=stone;visual.localScale=Vector3.one*(radius*2f);
        transform.position=Ground(Route[0]+RouteSide(0)*laneOffset)+Vector3.up*radius;
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=.65f;audioSource.minDistance=8f;audioSource.maxDistance=60f;audioSource.loop=true;audioSource.volume=.32f;
        const int rate=22050;var data=new float[rate*2];var random=new System.Random(892);float low=0f;
        for(int i=0;i<data.Length;i++){float n=(float)random.NextDouble()*2f-1f;low+=(n-low)*.045f;float t=i/(float)rate;data[i]=Mathf.Clamp(low*.8f+Mathf.Sin(t*47f)*.08f,-.8f,.8f);}
        rumble=AudioClip.Create("Rolling stone rumble",data.Length,1,rate,false);rumble.SetData(data,0);audioSource.clip=rumble;audioSource.Play();
        var dustObject=new GameObject("Dust from rolling stone");dustObject.transform.SetParent(transform,false);dustObject.transform.localPosition=Vector3.down*(radius*.74f);
        var particles=dustObject.AddComponent<ParticleSystem>();var main=particles.main;main.loop=true;main.startLifetime=.9f;main.startSpeed=.7f;main.startSize=.55f;main.startColor=new Color(.54f,.48f,.38f,.45f);main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=particles.emission;emission.rateOverTime=16f;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=35f;shape.radius=.65f;
        var dustShader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(dustShader)
        {
            dustTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);var colors=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f;float a=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.5f);colors[y*32+x]=new Color(1f,1f,1f,a);}
            dustTexture.SetPixels(colors);dustTexture.Apply();dustMaterial=new Material(dustShader);
            if(dustMaterial.HasProperty("_BaseMap"))dustMaterial.SetTexture("_BaseMap",dustTexture);
            if(dustMaterial.HasProperty("_Surface"))dustMaterial.SetFloat("_Surface",1f);
            if(dustMaterial.HasProperty("_SrcBlend"))dustMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            if(dustMaterial.HasProperty("_DstBlend"))dustMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            if(dustMaterial.HasProperty("_ZWrite"))dustMaterial.SetFloat("_ZWrite",0f);
            dustMaterial.renderQueue=3000;particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustMaterial;
        }
        particles.Play();Destroy(gameObject,20f);
    }
    static Vector3 RouteSide(int index)
    {
        var delta=Route[Mathf.Min(index+1,Route.Length-1)]-Route[index];
        delta.y=0f;return delta.sqrMagnitude>.001f?Vector3.Cross(Vector3.up,delta.normalized):Vector3.right;
    }
    Vector3 Ground(Vector3 p)
    {
        if(ground&&ground.Raycast(new Ray(new Vector3(p.x,100f,p.z),Vector3.down),out var h,180f))p.y=h.point.y;
        return p;
    }
    void Update()
    {
        if(segment>=Route.Length-1){Destroy(gameObject);return;}
        float dt=Time.deltaTime;speed=Mathf.Min(10f,speed+1.3f*dt);
        float length=Vector3.Distance(Route[segment],Route[segment+1]);progress+=speed*dt/Mathf.Max(1f,length);
        while(progress>=1f&&segment<Route.Length-1){progress-=1f;segment++;}
        if(segment>=Route.Length-1){Destroy(gameObject);return;}
        Vector3 previous=transform.position;
        Vector3 next=Ground(Vector3.Lerp(Route[segment],Route[segment+1],progress)+RouteSide(segment)*laneOffset)+Vector3.up*radius;
        transform.position=next;
        Vector3 displacement=next-previous;Vector3 flat=Vector3.ProjectOnPlane(displacement,Vector3.up);
        if(flat.sqrMagnitude>.00001f)visual.rotation=Quaternion.AngleAxis(flat.magnitude/radius*Mathf.Rad2Deg,Vector3.Cross(Vector3.up,flat.normalized))*visual.rotation;
        if(isFinal && Time.time>=nextChip)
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
            chip.name="Stone chips from largest boulder";
            var collider=chip.GetComponent<Collider>();if(collider)Destroy(collider);
            chip.GetComponent<Renderer>().sharedMaterial=stone;
            float size=Random.Range(.12f,.31f);chip.transform.localScale=new Vector3(size,size*Random.Range(.65f,1f),size*Random.Range(.65f,1.3f));
            var radial=Random.onUnitSphere;radial.y=Mathf.Abs(radial.y)*.65f;
            chip.transform.position=transform.position+radial*(radius*.88f);
            var debris=chip.AddComponent<AadthiBoulderChip>();
            debris.Launch(radial*Random.Range(1.4f,2.8f)-direction*Random.Range(.5f,1.5f)+Vector3.up*.8f,ground);
        }
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(stone)Destroy(stone);if(rumble)Destroy(rumble);if(dustMaterial)Destroy(dustMaterial);if(dustTexture)Destroy(dustTexture);}
}

// Short-lived cosmetic fragments do not interfere with the player's collisions.
public sealed class AadthiBoulderChip : MonoBehaviour
{
    Vector3 velocity;Collider ground;
    public void Launch(Vector3 initial,Collider terrain){velocity=initial;ground=terrain;Destroy(gameObject,1.8f);}
    void Update()
    {
        float dt=Time.deltaTime;velocity+=Vector3.down*9.81f*dt;
        Vector3 next=transform.position+velocity*dt;
        if(ground&&ground.Raycast(new Ray(next+Vector3.up*1f,Vector3.down),out var h,2f)&&next.y<h.point.y+.08f)
        {next.y=h.point.y+.08f;velocity.y=Mathf.Abs(velocity.y)*.3f;velocity.x*=.65f;velocity.z*=.65f;}
        transform.position=next;transform.Rotate(new Vector3(140f,220f,100f)*dt,Space.Self);
    }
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
