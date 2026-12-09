using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// A crossing from the mountain summit to the temple's southern bank.
[DefaultExecutionOrder(300)]
public sealed class AadthiTempleRiverZipline : MonoBehaviour
{
    const string EventName = "AADTHI - temple river and summit zipline";
    const float OuterLeft = -574f, InnerLeft = -544f, InnerRight = 24f, OuterRight = 54f;
    const float OuterSouth = 164f, InnerSouth = 186f, InnerNorth = 710f, OuterNorth = 740f;
    // The adjacent temple approach is at y=.4: keep the surface close to its bank.
    const float WaterLevel = .47f, RideSeconds = 6.4f, GripDrop = 1.35f;
    static readonly Vector3 CableStart = new Vector3(-276f, 40.38f, 153f);
    static readonly Vector3 CableEnd = new Vector3(-260f, 4.90f, 190f);
    static readonly Vector3 LaunchGround = new Vector3(-276f, 36.33f, 153f);
    static readonly Vector3 Landing = new Vector3(-260f, .54f, 190f);
    AadthiHeroMovement hero;
    CharacterController controller;
    Transform trolley;
    LineRenderer harness;
    AudioClip riverClip;
    Material water, wood, metal;
    Mesh waterMesh;
    readonly List<Mesh> channelMeshes = new List<Mesh>();
    readonly List<KeyValuePair<MeshFilter, Mesh>> originalFilters = new List<KeyValuePair<MeshFilter, Mesh>>();
    readonly List<KeyValuePair<MeshCollider, Mesh>> originalColliders = new List<KeyValuePair<MeshCollider, Mesh>>();
    Vector3 mountStart;
    bool riding, returning, waterDeathStarted, beingSwept;
    float sweepPose;
    float elapsed;
    AudioSource zipSource;
    AudioClip zipClip;
    GUIStyle promptStyle;
    public bool IsRiding => riding;

    void OnEnable(){ConfigureHandGrip();}
    void ConfigureHandGrip()
    {
        if(!trolley)trolley=transform.Find("Zipline grip and pulley");
        if(!trolley)return;
        var grip=trolley.Find("Two-hand grip");
        if(!grip)return;
        // Separate overhead handles let both wrists stay straight.
        grip.localPosition=Vector3.down*GripDrop;
        Vector3 across=Vector3.Cross(Vector3.up,CableEnd-CableStart).normalized;
        grip.rotation=Quaternion.FromToRotation(Vector3.up,across);
        grip.localScale=new Vector3(.052f,.34f,.052f);
        var renderer=grip.GetComponent<Renderer>();if(renderer && wood)renderer.sharedMaterial=wood;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == EventName) return;
        var go = new GameObject(EventName);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<AadthiTempleRiverZipline>();
    }
    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (hero) controller = hero.GetComponent<CharacterController>();
        CutMountainRiverChannel();
        BuildRiver(); BuildCable(); BuildRiverSound(); BuildZipSound();
        if (hero && !hero.GetComponent<AadthiHeroActionAudio>()) hero.gameObject.AddComponent<AadthiHeroActionAudio>();
    }
    void Update()
    {
        if (!hero) { hero = FindAnyObjectByType<AadthiHeroMovement>(); if (hero) controller = hero.GetComponent<CharacterController>(); }
        if (!hero || hero.IsDead) { riding = false; if (zipSource && zipSource.isPlaying) zipSource.Stop(); return; }
        if (riding)
        {
            elapsed += Time.deltaTime;
            float mount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .55f));
            float u = Mathf.Clamp01((elapsed - .55f) / RideSeconds);
            float progress = u * u * (3f - 2f * u);
            Vector3 cable = CablePoint(returning ? 1f - progress : progress);
            Vector3 direction = returning ? CableStart - CableEnd : CableEnd - CableStart;
            Vector3 travel = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            // Hang centered behind the pulley, clear of the sloping cable.
            float clearance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / .20f));
            Vector3 feet = cable - Vector3.up * (GripDrop + hero.ZiplineGripHeight) - travel * (.10f * clearance);
            if (elapsed < .55f) feet = Vector3.Lerp(mountStart, feet, mount);
            // Release the handle and settle onto the bank during the final
            // part of the ride rather than teleporting down on the last frame.
            float dismount=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.94f,1f,u));
            float release=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.88f,.98f,u));
            Vector3 destination = returning ? LaunchGround : Landing;
            feet=Vector3.Lerp(feet,destination,dismount);
            trolley.position = cable;
            hero.MoveZipline(feet, cable - Vector3.up * GripDrop, direction,mount,release);
            if (u >= 1f)
            {
                hero.EndZipline(destination);
                if (!returning)
                {
                    var checkpoint = hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
                    if (checkpoint) checkpoint.MarkZiplineLanded();
                }
                riding = false;
                if (zipSource) zipSource.Stop();
            }
            return;
        }
        bool key = false;
#if ENABLE_INPUT_SYSTEM
        key = Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        key = Input.GetKeyDown(KeyCode.Z);
#endif
        if (key && (IsNearLaunch() || IsNearBank())) TryRide();
        if (riding) return;
        PreventOrdinaryCrossing();
    }
    void LateUpdate()
    {
        if(beingSwept && hero && !hero.IsDead)ApplyRiverPose();
        if (!harness) return;
        // The rider hangs from the hand grip; the old straight waist-to-pulley
        // lines crossed the body and looked like floating ropes.
        harness.enabled = false;
    }
    bool IsNearLaunch()
    {
        if (!hero) return false;
        var d = hero.transform.position - LaunchGround;
        return new Vector2(d.x, d.z).sqrMagnitude < 3.24f && Mathf.Abs(d.y) < 2f;
    }
    bool IsNearBank()
    {
        if (!hero) return false;
        var d = hero.transform.position - Landing;
        return new Vector2(d.x, d.z).sqrMagnitude < 3.24f && Mathf.Abs(d.y) < 2f;
    }
    public bool TryRide()
    {
        if (!hero || !controller || (!IsNearLaunch() && !IsNearBank()) || !hero.BeginZipline()) return false;
        returning = IsNearBank();
        mountStart = hero.transform.position; elapsed = 0f; riding = true;
        if (zipSource) zipSource.Play();
        return true;
    }
    static Vector3 CablePoint(float t)
    {
        var p = Vector3.Lerp(CableStart, CableEnd, t);
        p.y -= 1.2f * t * (1f - t); // slight loaded-cable sag
        return p;
    }
    static bool InRiver(Vector3 p)
    {
        bool outer = p.x >= OuterLeft && p.x <= OuterRight && p.z >= OuterSouth && p.z <= OuterNorth;
        bool inner = p.x > InnerLeft && p.x < InnerRight && p.z > InnerSouth && p.z < InnerNorth;
        return outer && !inner;
    }
    void PreventOrdinaryCrossing()
    {
        if (!controller || !controller.enabled || waterDeathStarted) return;
        Vector3 current = hero.transform.position;
        // Raised stones and the blade island sit above this height. A fall from
        // any bank or bridge remains a real fall until the water is reached.
        if (!InRiver(current) || current.y > WaterLevel + .22f) return;
        waterDeathStarted=true;
        StartCoroutine(SinkAndRestart());
    }
    System.Collections.IEnumerator SinkAndRestart()
    {
        if(!hero)yield break;
        var health=hero.GetComponent<JungleHealth>();
        if(!health || health.IsDefeated)yield break;
        Vector3 start=hero.transform.position;
        Quaternion startRotation=hero.transform.rotation;
        Vector3 current=RiverCurrent(start);
        // Briefly show the current pulling the hero before the death restart.
        hero.UiInputBlocked=true;
        if(controller)controller.enabled=false;
        if(hero.animator)hero.animator.SetFloat("Speed",0f);
        beingSwept=true;
        float elapsedSink=0f;
        const float sweepSeconds=.45f;
        while(hero && !hero.IsDead && !health.IsDefeated && elapsedSink<sweepSeconds)
        {
            elapsedSink+=Time.unscaledDeltaTime;
            float u=Mathf.Clamp01(elapsedSink/sweepSeconds);
            float roll=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.02f,.38f,u));
            sweepPose=roll;
            float sink=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,1f,u));
            float bob=Mathf.Sin(elapsedSink*5.5f)*.07f*(1f-sink);
            hero.transform.position=start+current*(4.8f*u)+Vector3.up*(bob-.7f*sink);
            hero.transform.rotation=Quaternion.Slerp(startRotation,Quaternion.LookRotation(current,Vector3.up)*Quaternion.Euler(68f,0f,18f),roll);
            yield return null;
        }
        beingSwept=false;
        if(hero && !hero.IsDead && health && !health.IsDefeated)health.DamageImpact(health.maximumHealth+1f);
    }
    void ApplyRiverPose()
    {
        var a=hero.animator;if(!a || !a.isHuman)return;
        float wave=Mathf.Sin(Time.unscaledTime*7f);
        void Rotate(HumanBodyBones bone,float x,float z){var t=a.GetBoneTransform(bone);if(t)t.localRotation=t.localRotation*Quaternion.Euler(x*sweepPose,0f,z*sweepPose);}
        Rotate(HumanBodyBones.LeftUpperArm,-55f+wave*18f,-30f);
        Rotate(HumanBodyBones.RightUpperArm,-55f-wave*18f,30f);
        Rotate(HumanBodyBones.LeftLowerArm,-35f-wave*12f,0f);
        Rotate(HumanBodyBones.RightLowerArm,-35f+wave*12f,0f);
        Rotate(HumanBodyBones.LeftUpperLeg,12f+wave*12f,0f);
        Rotate(HumanBodyBones.RightUpperLeg,12f-wave*12f,0f);
    }
    static Vector3 RiverCurrent(Vector3 p)
    {
        // Follow the closest side of the river ring, including its corners.
        float south=Mathf.Abs(p.z-(OuterSouth+InnerSouth)*.5f);
        float north=Mathf.Abs(p.z-(InnerNorth+OuterNorth)*.5f);
        float west=Mathf.Abs(p.x-(OuterLeft+InnerLeft)*.5f);
        float east=Mathf.Abs(p.x-(InnerRight+OuterRight)*.5f);
        float closest=Mathf.Min(south,north,west,east);
        if(closest==south)return Vector3.left;
        if(closest==north)return Vector3.right;
        if(closest==west)return Vector3.forward;
        return Vector3.back;
    }
    void BuildRiver()
    {
        var shader = Shader.Find("Aadthi/DeepFlowingRiver") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        water = new Material(shader); water.name = "Temple encircling flowing river";
        // URP renders this custom forward water pass correctly in the transparent
        // queue; the shader still writes an opaque color and depth.
        water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        if (water.HasProperty("_BaseColor")) water.SetColor("_BaseColor", new Color(.012f,.055f,.067f,1f));
        if (water.HasProperty("_ShallowColor")) water.SetColor("_ShallowColor", new Color(.055f,.17f,.17f,1f));
        if (water.HasProperty("_FoamColor")) water.SetColor("_FoamColor", new Color(.42f,.65f,.61f,1f));
        var vertices = new List<Vector3>(); var indices = new List<int>(); var uvs = new List<Vector2>();
        void Strip(float x1,float z1,float x2,float z2)
        {
            int k=vertices.Count,nx=Mathf.CeilToInt((x2-x1)/3f),nz=Mathf.CeilToInt((z2-z1)/3f);
            for(int x=0;x<=nx;x++)for(int z=0;z<=nz;z++) {
                float wx=Mathf.Lerp(x1,x2,(float)x/nx),wz=Mathf.Lerp(z1,z2,(float)z/nz);
                vertices.Add(new Vector3(wx,WaterLevel,wz));uvs.Add(new Vector2(wx*.1f,wz*.1f));
                if(x<nx && z<nz){int a=k+x*(nz+1)+z,b=a+nz+1;indices.Add(a);indices.Add(a+1);indices.Add(b);indices.Add(b);indices.Add(a+1);indices.Add(b+1);}
            }
        }
        Strip(OuterLeft,OuterSouth,OuterRight,InnerSouth);
        Strip(OuterLeft,InnerNorth,OuterRight,OuterNorth);
        Strip(OuterLeft,InnerSouth,InnerLeft,InnerNorth);
        Strip(InnerRight,InnerSouth,OuterRight,InnerNorth);
        waterMesh = new Mesh { name = "Temple river continuous ring" }; waterMesh.SetVertices(vertices);waterMesh.SetTriangles(indices,0);waterMesh.SetUVs(0,uvs);waterMesh.RecalculateNormals();waterMesh.RecalculateBounds();
        var go = new GameObject("Flowing river around the temple",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);
        go.GetComponent<MeshFilter>().sharedMesh=waterMesh;go.GetComponent<MeshRenderer>().sharedMaterial=water;
    }
    // The original mountain slopes through the river and was visible above the
    // water. Shape a runtime copy of the affected mountain meshes and matching
    // collision mesh; never modify the source assets or the summit approach.
    void CutMountainRiverChannel()
    {
        var mountain=GameObject.Find("Temple mountain - mandatory summit crossing");
        if (!mountain) return;
        Mesh Shape(Mesh source, Transform owner)
        {
            if (!source || !source.isReadable) return null;
            var points=source.vertices;
            bool changed=false;
            for (int i=0;i<points.Length;i++)
            {
                Vector3 world=owner.TransformPoint(points[i]);
                if (world.x<OuterLeft || world.x>OuterRight || world.z<OuterSouth-7f || world.z>InnerSouth || world.y<=WaterLevel-.16f) continue;
                float blend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(OuterSouth-7f,OuterSouth,world.z));
                if (blend<=0f) continue;
                world.y=Mathf.Lerp(world.y,WaterLevel-.16f,blend);
                points[i]=owner.InverseTransformPoint(world);changed=true;
            }
            if (!changed) return null;
            var copy=Instantiate(source);copy.name=source.name+" - runtime river channel";
            copy.vertices=points;copy.RecalculateBounds();copy.RecalculateNormals();
            channelMeshes.Add(copy);
            return copy;
        }
        foreach(var filter in mountain.GetComponentsInChildren<MeshFilter>(true))
        {
            var shaped=Shape(filter.sharedMesh,filter.transform);
            if (!shaped) continue;
            originalFilters.Add(new KeyValuePair<MeshFilter,Mesh>(filter,filter.sharedMesh));
            filter.sharedMesh=shaped;
        }
        foreach(var collider in mountain.GetComponentsInChildren<MeshCollider>(true))
        {
            if (!collider.enabled) continue;
            var shaped=Shape(collider.sharedMesh,collider.transform);
            if (!shaped) continue;
            originalColliders.Add(new KeyValuePair<MeshCollider,Mesh>(collider,collider.sharedMesh));
            collider.sharedMesh=shaped;
        }
    }
    Material MakeMaterial(Color tint, float smoothness)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!shader)return null;var m=new Material(shader);m.color=tint;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smoothness);return m;
    }
    void Rod(string name, Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,true);
        var c=go.GetComponent<Collider>();if(c){c.enabled=false;Destroy(c);}go.transform.position=(a+b)*.5f;
        go.transform.up=(b-a).normalized;go.transform.localScale=new Vector3(width,(b-a).magnitude*.5f,width);
        if(mat)go.GetComponent<Renderer>().sharedMaterial=mat;
    }
    void BuildCable()
    {
        wood=MakeMaterial(new Color(.20f,.115f,.055f),.12f);metal=MakeMaterial(new Color(.16f,.15f,.13f),.55f);
        var cableObj=new GameObject("Summit zipline cable",typeof(LineRenderer));cableObj.transform.SetParent(transform,false);
        var line=cableObj.GetComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=33;line.startWidth=line.endWidth=.035f;line.sharedMaterial=metal;
        for(int i=0;i<line.positionCount;i++)line.SetPosition(i,CablePoint(i/(float)(line.positionCount-1)));
        Vector3 summitOffset = Vector3.left * 1.3f;
        Vector3 bankOffset = Vector3.right * 1.3f;
        Rod("Summit wooden anchor",transform,LaunchGround + summitOffset,CableStart + summitOffset,.24f,wood);
        Rod("Summit crossbeam",transform,CableStart + summitOffset,CableStart,.14f,wood);
        Rod("Temple bank wooden anchor",transform,Landing + bankOffset,CableEnd + bankOffset,.24f,wood);
        Rod("Temple bank crossbeam",transform,CableEnd + bankOffset,CableEnd,.14f,wood);
        trolley=new GameObject("Zipline grip and pulley").transform;trolley.SetParent(transform,false);trolley.position=CableStart;
        Rod("Pulley stem",trolley,CableStart,CableStart-Vector3.up*1.35f,.065f,metal);
        var right=Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(CableEnd-CableStart,Vector3.up).normalized);
        Rod("Two-hand grip",trolley,CableStart-Vector3.up*1.35f-right*.12f,CableStart-Vector3.up*1.35f+right*.12f,.06f,metal);
        ConfigureHandGrip();
        var harnessObject=new GameObject("Rider harness straps",typeof(LineRenderer));
        harnessObject.transform.SetParent(transform,false);
        harness=harnessObject.GetComponent<LineRenderer>();
        harness.useWorldSpace=true;harness.positionCount=3;harness.startWidth=harness.endWidth=.055f;
        harness.sharedMaterial=wood;harness.enabled=false;
    }
    void BuildRiverSound()
    {
        const int rate=22050;var data=new float[rate*4];var rng=new System.Random(127);float low=0f;
        for(int i=0;i<data.Length;i++){float n=(float)rng.NextDouble()*2f-1f;low+=(n-low)*.045f;float t=(float)i/rate;data[i]=Mathf.Clamp(low*.32f+n*.025f,-1f,1f)*(.75f+.25f*Mathf.Sin(2f*Mathf.PI*t/4f));}
        riverClip=AudioClip.Create("Temple river current",data.Length,1,rate,false);riverClip.SetData(data,0);
        var go=new GameObject("River current sound");go.transform.SetParent(transform,false);go.transform.position=new Vector3(-260f,WaterLevel,181f);
        var source=go.AddComponent<AudioSource>();source.clip=riverClip;source.loop=true;source.volume=.28f;source.spatialBlend=1f;source.minDistance=12f;source.maxDistance=90f;source.Play();
    }
    void BuildZipSound()
    {
        const int rate = 22050;
        var data = new float[rate * 2];
        var random = new System.Random(91);
        float filtered = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            filtered += (noise - filtered) * .16f;
            data[i] = (filtered * .44f + Mathf.Sin(t * 225f) * .05f + Mathf.Sin(t * 347f) * .036f)
                * (.8f + .2f * Mathf.Sin(t * Mathf.PI * 3f));
        }
        zipClip = AudioClip.Create("Zipline pulley", data.Length, 1, rate, false);
        zipClip.SetData(data, 0);
        zipSource = trolley.gameObject.AddComponent<AudioSource>();
        zipSource.clip = zipClip; zipSource.loop = true; zipSource.volume = .9f;
        zipSource.spatialBlend = 0f;
    }
    void OnGUI()
    {
        if (!hero || hero.UiInputBlocked || hero.IsDead || riding) return;
        string message = (IsNearLaunch() || IsNearBank()) ? (hero.IsKatanaDrawn ? "SHEATHE KATANA [E] TO USE ZIPLINE" : IsNearLaunch() ? "[Z]  RIDE ZIPLINE TO THE TEMPLE" : "[Z]  RETURN TO THE MOUNTAIN") : null;
        if (message == null) return;
        if(promptStyle==null){promptStyle=new GUIStyle(GUI.skin.box);promptStyle.fontSize=Mathf.Clamp(Screen.width/90,15,24);promptStyle.alignment=TextAnchor.MiddleCenter;promptStyle.normal.textColor=new Color(1f,.93f,.72f);}
        float width=Mathf.Min(Screen.width-30,700);GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.79f,width,48),message,promptStyle);
    }
    void OnDestroy()
    {
        foreach (var pair in originalFilters) if (pair.Key) pair.Key.sharedMesh=pair.Value;
        foreach (var pair in originalColliders) if (pair.Key) pair.Key.sharedMesh=pair.Value;
        foreach (var mesh in channelMeshes) if (mesh) Destroy(mesh);
        if(waterMesh)Destroy(waterMesh);if(water)Destroy(water);if(wood)Destroy(wood);if(metal)Destroy(metal);if(riverClip)Destroy(riverClip);if(zipClip)Destroy(zipClip);
    }
}
