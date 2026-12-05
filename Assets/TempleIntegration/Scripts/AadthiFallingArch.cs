using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Each Nightfall arch can collapse once, so the arch the player approaches visibly breaks.
// The original stones are used, so the ruin still fits the authored scene.
public sealed class AadthiFallingArch : MonoBehaviour
{
    const string RootName="AADTHI - collapsing Nightfall arch";
    static readonly float[] ArchX={-545f,-503f,-467f};
    const float ArchZ=29f, DamageFraction=.15f;
    readonly List<Transform>[] arches={new List<Transform>(),new List<Transform>(),new List<Transform>()};
    AadthiHeroMovement hero;
    JungleHealth health;
    readonly bool[] triggered=new bool[3], heroHit=new bool[3];
    AudioClip rumble, collapseSound, stoneImpact, stoneMovement;
    readonly AudioSource[] archSounds=new AudioSource[3];
    readonly float[] nextImpactSound=new float[3];
    Material dustMaterial, rubbleMaterial; Texture2D dustTexture;
    readonly Mesh[] rockMeshes=new Mesh[4];
    readonly List<Collider> looseRocks=new List<Collider>();
    readonly List<Collider> rubbleObstacles=new List<Collider>();
    readonly List<Collider>[] archPiers={new List<Collider>(),new List<Collider>(),new List<Collider>()};
    Vector3 previousHeroPosition;bool haveHeroPosition;float approachSpeed;
    float warningUntil,nextArchScan;
    public bool HasTriggered(int index)=>index>=0 && index<triggered.Length && triggered[index];
    public bool WasHit(int index)=>index>=0 && index<heroHit.Length && heroHit[index];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiFallingArch>();
    }
    void Start()
    {
        hero=FindFirstObjectByType<AadthiHeroMovement>();
        if(hero)health=hero.GetComponent<JungleHealth>();
        // Imported clips are configured without preload: request them before
        // the player reaches an arch, rather than on the exact impact frame.
        // Recorded rock movement and impact replace the synthetic, tonal fall.
        stoneImpact=Resources.Load<AudioClip>("RealisticSfx/StoneImpact") ?? Resources.Load<AudioClip>("GuardianAudio/StoneImpact");
        stoneMovement=Resources.Load<AudioClip>("RealisticSfx/StoneMove");
        if(stoneImpact)stoneImpact.LoadAudioData();
        if(stoneMovement)stoneMovement.LoadAudioData();
        if(!stoneMovement)rumble=CreateRumble();
        if(!stoneImpact)collapseSound=CreateCollapseSound();
        CacheArchStones();
        GroundNightfallColumns();
    }
    void GroundNightfallColumns()
    {
        var terrainObject=GameObject.Find("Nightfall ruins terrain");
        var terrain=terrainObject ? terrainObject.GetComponent<Terrain>() : null;
        if(!terrain || !terrain.terrainData)return;

        // The colonnade follows an embankment; the original flat plinths can
        // overhang it. Extend matching stone below each plinth into the terrain.
        foreach(var plinth in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(plinth.name!="Ancient column stepped plinth" || !plinth.enabled)continue;
            Bounds bounds=plinth.bounds;
            if(bounds.center.x < -501f || bounds.center.x > -478f || Mathf.Abs(bounds.center.z-29f)>7f)continue;
            float bottom=float.PositiveInfinity;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            {
                Vector3 p=new Vector3(bounds.center.x+x*bounds.extents.x,0f,bounds.center.z+z*bounds.extents.z);
                bottom=Mathf.Min(bottom,terrain.SampleHeight(p)+terrain.transform.position.y);
            }
            float top=bounds.min.y+.02f;
            bottom-=.2f;
            if(bottom>=top-.04f)continue;
            var support=GameObject.CreatePrimitive(PrimitiveType.Cube);
            support.name="Grounded Nightfall column foundation";
            support.transform.SetParent(transform,false);
            support.transform.position=new Vector3(bounds.center.x,(top+bottom)*.5f,bounds.center.z);
            support.transform.localScale=new Vector3(bounds.size.x,top-bottom,bounds.size.z);
            support.GetComponent<Renderer>().sharedMaterial=plinth.sharedMaterial;
        }
    }
    void CacheArchStones()
    {
        foreach(var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(renderer.name!="Walk-through ancient arch stone" || !renderer.enabled)continue;
            for(int i=0;i<ArchX.Length;i++)
                if(!triggered[i] && !arches[i].Contains(renderer.transform) && Mathf.Abs(renderer.transform.position.x-ArchX[i])<.2f && Mathf.Abs(renderer.transform.position.z-ArchZ)<4f)
                {arches[i].Add(renderer.transform);break;}
        }
    }
    void Update()
    {
        if(!hero){hero=FindFirstObjectByType<AadthiHeroMovement>();if(hero)health=hero.GetComponent<JungleHealth>();}
        if(!hero || hero.IsDead || hero.UiInputBlocked)return;
        Vector3 p=hero.transform.position;
        // Runtime-only lists are emptied by a script reload during Play mode.
        // Rebind nearby intact arches so their event can still start.
        if(Time.time>=nextArchScan)
        {
            for(int i=0;i<ArchX.Length;i++)
                if(!triggered[i] && arches[i].Count==0 && Mathf.Abs(p.x-ArchX[i])<30f && Mathf.Abs(p.z-ArchZ)<12f)
                {CacheArchStones();break;}
            nextArchScan=Time.time+2f;
        }
        if(haveHeroPosition && Time.deltaTime>0f)
        {
            float dx=Mathf.Abs(p.x-previousHeroPosition.x);
            float speed=dx<1.5f?Mathf.Min(dx/Time.deltaTime,hero.runSpeed):0f;
            approachSpeed=Mathf.Lerp(approachSpeed,speed,1f-Mathf.Exp(-Time.deltaTime*10f));
        }
        previousHeroPosition=p;haveHeroPosition=true;
        // Start the collapse while the player can still see it ahead of them.
        float triggerDistance=Mathf.Clamp(approachSpeed*1.35f+9f,11f,17f);
        for(int i=0;i<ArchX.Length;i++)
        {
            if(triggered[i] || arches[i].Count<10 || Mathf.Abs(p.x-ArchX[i])>triggerDistance || Mathf.Abs(p.z-ArchZ)>5f)continue;
            float baseHeight=float.PositiveInfinity;
            foreach(var stone in arches[i])if(stone)baseHeight=Mathf.Min(baseHeight,stone.position.y-4.3f);
            if(Mathf.Abs(p.y-baseHeight)>3.5f)continue;
            triggered[i]=true;StartCoroutine(Collapse(i));return;
        }
    }
    IEnumerator Collapse(int index)
    {
        var stones=arches[index];
        stones.Sort((a,b)=>Mathf.Abs(a.position.z-ArchZ).CompareTo(Mathf.Abs(b.position.z-ArchZ)));
        Vector3 crown=new Vector3(ArchX[index],stones[0].position.y,ArchZ);
        var soundObject=new GameObject("Arch cracking sound");soundObject.transform.SetParent(transform,false);soundObject.transform.position=crown;
        var audioSource=soundObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=.75f;audioSource.minDistance=14f;audioSource.maxDistance=65f;audioSource.priority=64;
        archSounds[index]=audioSource;
        if(stoneMovement)audioSource.PlayOneShot(stoneMovement,.75f);
        else if(rumble)audioSource.PlayOneShot(rumble,.7f);
        Destroy(soundObject,8f);
        warningUntil=Time.time+2.2f;
        EmitDust(crown,35,1.2f);
        var origins=new Vector3[stones.Count];var rotations=new Quaternion[stones.Count];
        for(int i=0;i<stones.Count;i++){origins[i]=stones[i].localPosition;rotations[i]=stones[i].localRotation;}
        float warning=0f;
        while(warning<.35f)
        {
            warning+=Time.deltaTime;float strength=Mathf.SmoothStep(0f,1f,warning/.35f);
            for(int i=0;i<stones.Count;i++)if(stones[i]){float phase=warning*22f+i*.65f;
                stones[i].localPosition=origins[i]+new Vector3(Mathf.Sin(phase)*.055f,Mathf.Sin(phase*1.31f)*.08f,Mathf.Cos(phase)*.04f)*strength;
                stones[i].localRotation=rotations[i]*Quaternion.Euler(Mathf.Sin(phase)*3f*strength,0f,Mathf.Cos(phase)*2f*strength); }
            yield return null;
        }
        for(int i=0;i<stones.Count;i++)if(stones[i]){stones[i].localPosition=origins[i];stones[i].localRotation=rotations[i];}
        EmitDust(crown,50,1.8f);
        // This prebuilt clip includes crack, tumbling, and successive ground
        // impacts, so the event is audible even when no collision is reported.
        if(audioSource && stoneImpact)audioSource.PlayOneShot(stoneImpact,.8f);
        else if(audioSource && collapseSound)audioSource.PlayOneShot(collapseSound,.8f);
        // Let the top thirteen stones fall, keeping the pillars and lower arch ends intact.
        // Fragments must not come to rest on the decorative masonry above the path.
        archPiers[index].Clear();
        foreach(var pier in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            if(pier.name=="Cracked arch pier masonry" && Mathf.Abs(pier.transform.position.x-ArchX[index])<4f && Mathf.Abs(pier.transform.position.z-ArchZ)<6f)
                archPiers[index].Add(pier);
        var falling=new List<Transform>();
        foreach(var stone in stones)if(stone && Mathf.Abs(stone.position.z-ArchZ)<3.15f)falling.Add(stone);
        for(int i=0;i<falling.Count;i++)
        {
            var stone=falling[i];if(!stone)continue;
            var renderer=stone.GetComponent<MeshRenderer>();var collider=stone.GetComponent<Collider>();
            if(!renderer || !collider)continue;
            renderer.enabled=false;collider.enabled=false;
            for(int half=0;half<2;half++)SpawnRock(stone,renderer.sharedMaterial,index,i,half);
            yield return new WaitForSeconds(.035f);
        }
        yield return new WaitForSeconds(.65f);
        EmitDust(new Vector3(ArchX[index],crown.y-5.5f,ArchZ),40,2.1f);
    }
    // Split each masonry block into worn, uneven pieces as it falls.
    void SpawnRock(Transform stone,Material material,int archIndex,int order,int half)
    {
        int variant=(order*2+half)%rockMeshes.Length;
        if(!rockMeshes[variant])rockMeshes[variant]=CreateRockMesh(variant);
        var rock=new GameObject("Falling broken arch fragment");
        SceneManager.MoveGameObjectToScene(rock,gameObject.scene);
        rock.transform.position=stone.TransformPoint(new Vector3(half==0?-.24f:.24f,0,0));
        rock.transform.rotation=stone.rotation*Quaternion.Euler(half==0?8f:-10f,0,0);
        rock.transform.localScale=Vector3.Scale(stone.lossyScale,new Vector3(.56f,.98f,.98f));
        rock.AddComponent<MeshFilter>().sharedMesh=rockMeshes[variant];
        if(!rubbleMaterial && material)
        {
            // Keep exactly the same colour and texture as the intact arch and pillars.
            rubbleMaterial=new Material(material){name="Matte matching arch stone"};
            if(rubbleMaterial.HasProperty("_Smoothness"))rubbleMaterial.SetFloat("_Smoothness",0f);
            if(rubbleMaterial.HasProperty("_Metallic"))rubbleMaterial.SetFloat("_Metallic",0f);
            if(rubbleMaterial.HasProperty("_SpecularHighlights"))rubbleMaterial.SetFloat("_SpecularHighlights",0f);
            if(rubbleMaterial.HasProperty("_EnvironmentReflections"))rubbleMaterial.SetFloat("_EnvironmentReflections",0f);
            if(rubbleMaterial.HasProperty("_EmissionColor"))rubbleMaterial.SetColor("_EmissionColor",Color.black);
            rubbleMaterial.DisableKeyword("_EMISSION");
            rubbleMaterial.DisableKeyword("_METALLICSPECGLOSSMAP");
            rubbleMaterial.DisableKeyword("_NORMALMAP");
            rubbleMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            rubbleMaterial.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }
        rock.AddComponent<MeshRenderer>().sharedMaterial=rubbleMaterial?rubbleMaterial:material;
        var collider=rock.AddComponent<MeshCollider>();collider.sharedMesh=rockMeshes[variant];collider.convex=true;
        foreach(var other in looseRocks)if(other)Physics.IgnoreCollision(collider,other,true);
        foreach(var other in rubbleObstacles)if(other)Physics.IgnoreCollision(collider,other,true);
        foreach(var pier in archPiers[archIndex])if(pier && pier.enabled && pier.gameObject.activeInHierarchy)Physics.IgnoreCollision(collider,pier,true);
        // The surviving arch ends must not hold broken pieces in midair.
        foreach(var block in arches[archIndex])if(block){var archCollider=block.GetComponent<Collider>();if(archCollider && archCollider.enabled && archCollider.gameObject.activeInHierarchy)Physics.IgnoreCollision(collider,archCollider,true);}
        looseRocks.Add(collider);
        var playerCollider=hero?hero.GetComponent<CharacterController>():null;
        if(playerCollider)Physics.IgnoreCollision(collider,playerCollider,true);
        var body=rock.AddComponent<Rigidbody>();body.mass=4f;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        Vector3 inward=new Vector3(0f,0f,ArchZ-rock.transform.position.z);
        body.linearVelocity=inward.normalized*.65f+Vector3.down*.15f;
        body.AddTorque(new Vector3((order%3-1)*.4f,half==0?.5f:-.5f,((order+1)%3-1)*.35f),ForceMode.Impulse);
        var piece=rock.AddComponent<AadthiFallingArchPiece>();piece.Initialize(this,body,hero,archIndex);
    }
    static Mesh CreateRockMesh(int seed)
    {
        var random=new System.Random(812+seed*71);
        var ring=new Vector2[]{new Vector2(-.48f,-.32f),new Vector2(-.32f,-.48f),
            new Vector2(.32f,-.48f),new Vector2(.48f,-.32f),new Vector2(.48f,.32f),
            new Vector2(.32f,.48f),new Vector2(-.32f,.48f),new Vector2(-.48f,.32f)};
        var points=new Vector3[3,8];
        for(int level=0;level<3;level++)for(int i=0;i<8;i++)
        {
            float inset=level==1?1f:.88f;
            float jitterX=((float)random.NextDouble()-.5f)*.055f;
            float jitterZ=((float)random.NextDouble()-.5f)*.055f;
            float y=level==0?-.46f:level==1?((float)random.NextDouble()-.5f)*.10f:.46f;
            points[level,i]=new Vector3(ring[i].x*inset+jitterX,y,ring[i].y*inset+jitterZ);
        }
        var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 normal=Vector3.Cross(b-a,c-a);
            if(Vector3.Dot(normal,(a+b+c)/3f)<0f){var swap=b;b=c;c=swap;normal=-normal;}
            int first=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
            Vector3 abs=new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));
            foreach(var p in new[]{a,b,c})uv.Add(abs.y>=abs.x && abs.y>=abs.z?new Vector2(p.x+.5f,p.z+.5f):abs.x>=abs.z?new Vector2(p.z+.5f,p.y+.5f):new Vector2(p.x+.5f,p.y+.5f));
            triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
        }
        for(int i=0;i<8;i++)
        {
            int next=(i+1)%8;
            Face(new Vector3(0,-.46f,0),points[0,i],points[0,next]);
            Face(new Vector3(0,.46f,0),points[2,i],points[2,next]);
            for(int level=0;level<2;level++)
            {
                Face(points[level,i],points[level+1,i],points[level,next]);
                Face(points[level,next],points[level+1,i],points[level+1,next]);
            }
        }
        var mesh=new Mesh{name="Weathered fractured masonry "+seed};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public void RegisterRubbleObstacle(Collider obstacle)
    {
        if(!obstacle)return;
        foreach(var rock in looseRocks)if(rock)Physics.IgnoreCollision(rock,obstacle,true);
        if(!rubbleObstacles.Contains(obstacle))rubbleObstacles.Add(obstacle);
    }
    public void OnStoneLanded(int index,float speed)
    {
        if(index<0 || index>=archSounds.Length || speed<1f || Time.time<nextImpactSound[index])return;
        var source=archSounds[index];
        if(!source || !stoneImpact || stoneImpact.loadState!=AudioDataLoadState.Loaded)return;
        nextImpactSound[index]=Time.time+.16f;
        source.PlayOneShot(stoneImpact,Mathf.Clamp(speed/9f,.22f,.65f));
    }
    public void OnStoneHit(int index)
    {
        if(index<0 || index>=heroHit.Length || heroHit[index] || !hero || hero.IsDead || !health || health.IsDefeated)return;
        heroHit[index]=true;health.DamageImpact(health.maximumHealth*DamageFraction);
    }
    static AudioClip CreateRumble()
    {
        const int rate=22050,length=33075;var data=new float[length];var random=new System.Random(391);
        float low=0f;
        for(int i=0;i<length;i++)
        {
            float t=(float)i/rate,n=(float)random.NextDouble()*2f-1f;
            low+=(n-low)*.035f;float envelope=Mathf.Clamp01(t*7f)*Mathf.Exp(-t*1.7f);
            data[i]=(low*.8f+Mathf.Sin(t*75f)*.12f)*envelope;
        }
        var clip=AudioClip.Create("Crumbling stone",length,1,rate,false);clip.SetData(data,0);return clip;
    }
    static AudioClip CreateCollapseSound()
    {
        const int rate=22050;const float duration=2.2f;
        var data=new float[(int)(rate*duration)];var random=new System.Random(84621);
        float low=0f,grit=0f;
        float[] bursts={0f,.14f,.31f,.58f,.76f,.97f,1.22f,1.48f,1.73f};
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate,noise=(float)random.NextDouble()*2f-1f;
            low+=(noise-low)*.075f;grit+=(noise-grit)*.42f;
            float rolling=Mathf.Exp(-t*1.65f)*Mathf.Clamp01(t*25f);
            float sample=(low*.65f+grit*.16f)*rolling;
            for(int b=0;b<bursts.Length;b++)
            {
                float dt=t-bursts[b];if(dt<0f)continue;
                float strength=b==0?1f:Mathf.Lerp(.68f,.3f,(float)b/(bursts.Length-1));
                float crack=Mathf.Exp(-dt*24f);
                float thud=Mathf.Exp(-dt*11f);
                sample+=strength*(grit*.5f*crack+Mathf.Sin(dt*(b<3?310f:190f))*thud*.33f);
            }
            data[i]=Mathf.Clamp(sample,-.95f,.95f);
        }
        var clip=AudioClip.Create("Arch stone cracking and falling",data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void OnGUI()
    {
        if(Time.time>=warningUntil || !hero || hero.IsDead || AadthiGameSettings.MenuVisible)return;
        GUI.Box(new Rect(Screen.width*.5f-145f,Screen.height-175f,290f,34f),"THE STONE ARCH IS COLLAPSING!");
    }
    void EnsureDustMaterial()
    {
        if(dustMaterial)return;
        var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Sprites/Default");if(!shader)return;
        dustTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
        {float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f;float a=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.4f);pixels[y*32+x]=new Color(1,1,1,a);}
        dustTexture.SetPixels(pixels);dustTexture.Apply();dustMaterial=new Material(shader);
        if(dustMaterial.HasProperty("_BaseMap"))dustMaterial.SetTexture("_BaseMap",dustTexture);
        if(dustMaterial.HasProperty("_MainTex"))dustMaterial.SetTexture("_MainTex",dustTexture);
        if(dustMaterial.HasProperty("_BaseColor"))dustMaterial.SetColor("_BaseColor",Color.white);
        if(dustMaterial.HasProperty("_Surface"))dustMaterial.SetFloat("_Surface",1f);
        if(dustMaterial.HasProperty("_SrcBlend"))dustMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if(dustMaterial.HasProperty("_DstBlend"))dustMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if(dustMaterial.HasProperty("_ZWrite"))dustMaterial.SetFloat("_ZWrite",0f);
        dustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");dustMaterial.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
    void EmitDust(Vector3 position,int count,float speed)
    {
        EnsureDustMaterial();if(!dustMaterial)return;
        var go=new GameObject("Crumbling arch dust");go.transform.SetParent(transform,false);go.transform.position=position;go.SetActive(false);
        var ps=go.AddComponent<ParticleSystem>();var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=.15f;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.4f);main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.25f,speed);
        main.startSize=new ParticleSystem.MinMaxCurve(.28f,.85f);main.startColor=new Color(.58f,.54f,.47f,.48f);main.gravityModifier=.25f;main.maxParticles=80;
        var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.7f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustMaterial;go.SetActive(true);ps.Play();Destroy(go,2.5f);
    }
    void OnDestroy(){if(rumble)Destroy(rumble);if(collapseSound)Destroy(collapseSound);if(dustMaterial)Destroy(dustMaterial);if(rubbleMaterial)Destroy(rubbleMaterial);if(dustTexture)Destroy(dustTexture);foreach(var mesh in rockMeshes)if(mesh)Destroy(mesh);}
}

// Swept bounds detect a falling block crossing the character even if it moves
// more than its size during a physics step; only a real intersecting block hurts.
public sealed class AadthiFallingArchPiece : MonoBehaviour
{
    AadthiFallingArch owner;Rigidbody body;Collider piece;CharacterController player;Vector3 previous;int archIndex;
    bool landed;BoxCollider settledObstacle;Bounds obstacleBounds;
    public void Initialize(AadthiFallingArch source,Rigidbody rigidbody,AadthiHeroMovement hero,int index)
    {
        owner=source;body=rigidbody;archIndex=index;piece=GetComponent<Collider>();player=hero?hero.GetComponent<CharacterController>():null;
        previous=piece?piece.bounds.center:transform.position;
    }
    void FixedUpdate()
    {
        if(!piece || !body)return;
        Bounds rock=piece.bounds;Vector3 current=rock.center;
        if(!landed && owner && !owner.WasHit(archIndex) && player && player.enabled && body.linearVelocity.y<-.6f)
        {
            Bounds target=player.bounds;target.Expand(rock.size);
            Vector3 delta=current-previous;float length=delta.magnitude;
            bool intersects=target.Contains(current) || target.Contains(previous);
            if(!intersects && length>.0001f && target.IntersectRay(new Ray(previous,delta/length),out float distance))intersects=distance<=length;
            if(intersects)owner.OnStoneHit(archIndex);
        }
        previous=current;
        // Wait until the hero is clear before making the settled stone solid, avoiding overlap and sudden pushes.
        if(landed && settledObstacle && !settledObstacle.enabled && player && player.enabled && !obstacleBounds.Intersects(player.bounds))
        {
            settledObstacle.enabled=true;
            if(owner)owner.RegisterRubbleObstacle(settledObstacle);
        }
    }
    void OnCollisionEnter(Collision collision)
    {
        if(landed || !owner)return;
        foreach(var contact in collision.contacts)
            if(contact.normal.y>.45f){owner.OnStoneLanded(archIndex,collision.relativeVelocity.magnitude);break;}
    }
    void OnCollisionStay(Collision collision)
    {
        if(landed || !body || body.linearVelocity.sqrMagnitude>.16f)return;
        foreach(var contact in collision.contacts)
        {
            if(contact.normal.y<.6f)continue;
            landed=true;body.isKinematic=true;
            // The jagged mesh is easy for a controller to auto-step over; an upright
            // collider fitted inside its visible bounds makes the rubble jumpable.
            var bounds=piece.bounds;var obstacle=new GameObject("Settled arch rubble obstacle");
            SceneManager.MoveGameObjectToScene(obstacle,gameObject.scene);
            obstacle.transform.position=bounds.center;
            settledObstacle=obstacle.AddComponent<BoxCollider>();
            settledObstacle.size=Vector3.Scale(bounds.size,new Vector3(.8f,.96f,.8f));
            obstacleBounds=new Bounds(bounds.center,settledObstacle.size);settledObstacle.enabled=false;
            return;
        }
    }
    void OnDestroy(){if(settledObstacle)Destroy(settledObstacle.gameObject);}
}
