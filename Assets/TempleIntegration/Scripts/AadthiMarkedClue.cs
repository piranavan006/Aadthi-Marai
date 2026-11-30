using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(250)]
public sealed class AadthiMarkedClue : MonoBehaviour
{
    public AadthiHeroMovement movement;
    public AadthiMapController map;
    public TempleTreasureHunt sourceQuest;
    public TreasureHuntPoint point;
    public TMP_Text prompt, noteBody;
    public GameObject promptPanel, notePanel;
    public bool Recorded { get; private set; }
    public int ReadCount { get; private set; }
    public bool RevealStarted { get; private set; }
    public bool RevealFinished { get; private set; }

    const float RiseDistance = 2.8f;
    const float CollapseEnd = 6.8f, RiseStart = 7.1f, RiseDuration = 9.0f;
    bool showing;
    Vector3 restingPosition;
    float revealTime;
    bool controlsHeld, previousMovementBlock, previousCameraBlock, floorBroken;
    AadthiFollowCamera revealCamera;
    AadthiClueCollapse collapse;
    GameObject revealEffects;
    Light revealLight;
    AudioClip quakeSound;
    LineRenderer[] rays;
    Material rayMaterial;
    Material fragmentMaterial, crackMaterial, holeMaterial, runeMaterial;
    Mesh fragmentMesh;
    Transform fragmentVisual;
    GameObject floorOpening;
    readonly System.Collections.Generic.List<Mesh> floorMeshes = new System.Collections.Generic.List<Mesh>();
    readonly Quaternion[] boneBase = new Quaternion[2], boneApplied = new Quaternion[2];
    readonly bool[] boneShaken = new bool[2];
    readonly System.Collections.Generic.List<Transform> rubble = new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<Vector3> rubbleOrigins = new System.Collections.Generic.List<Vector3>();

    void OnEnable()
    {
        if(!Application.isPlaying)return;
        TempleGuardianMission.EnsureInstalled();
        AadthiClueChamberDoor.EnsureInstalled();
        AadthiPortableTorch.EnsureInstalled();
    }
    void Start()
    {
        TempleGuardianMission.EnsureInstalled();
        AadthiClueChamberDoor.EnsureInstalled();
        AadthiPortableTorch.EnsureInstalled();
        if (!point) { RevealFinished = true; return; }
        // Hide the old tablet and its readable text; the room's reward is the
        // first relic fragment, only visible after the mural puzzle is solved.
        foreach(var renderer in point.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
        foreach(var collider in point.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        restingPosition = new Vector3(-99f,1.03f,515.5f);
        point.transform.SetPositionAndRotation(restingPosition,Quaternion.identity);
        CreateFragment();
        // Keep the reward hidden until the collapse is complete.
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        point.message="முதல் துண்டு கிடைத்தது\n\nபழங்கால மறையின் முதல் துண்டு உங்களிடம் உள்ளது.";
        if(prompt && !prompt.GetComponent<AadthiMarai.Royal.RoyalIndicText>())prompt.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        if(noteBody && !noteBody.GetComponent<AadthiMarai.Royal.RoyalIndicText>())noteBody.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        point.enabled = false;
        point.transform.position = restingPosition;
    }

    public bool CanRead()
    {
        if (!RevealFinished || Recorded || !movement || !point || movement.UiInputBlocked || map && map.IsOpen) return false;
        Vector3 eye = movement.transform.position + Vector3.up * 1.7f, delta = point.FocusPosition - eye;
        if (Vector3.Distance(movement.transform.position, point.transform.position) > 3.8f) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(movement.transform)) continue;
            if (!hit.transform.IsChildOf(point.transform)) return false;
        }
        return true;
    }

    public bool Read()
    {
        if (!CanRead()) return false;
        Recorded = true; ReadCount++; point.used = true;
        if (sourceQuest) { sourceQuest.inscriptionRead = true; sourceQuest.interactionCount++; }
        if (noteBody) noteBody.text = point.message;
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        if(revealEffects){Destroy(revealEffects);revealEffects=null;revealLight=null;}
        showing = true;
        return true;
    }

    void Update()
    {
        UpdateReveal();
        bool reachable = CanRead();
        if (promptPanel) promptPanel.SetActive(reachable && !(map && map.IsOpen));
        if (prompt) prompt.text = "[G] முதல் துண்டை எடுக்கவும்";
        var k = Keyboard.current;
        if (k != null && !(map && map.IsOpen))
        {
            if (k.gKey.wasPressedThisFrame) Read();
            if (k.jKey.wasPressedThisFrame && Recorded) showing = !showing;
        }
        if (notePanel) notePanel.SetActive(showing && !(map && map.IsOpen));
    }

    void UpdateReveal()
    {
        if (RevealFinished || !point || !movement) return;
        if (!RevealStarted)
        {
            Vector3 delta = movement.transform.position - restingPosition;
            delta.y = 0f;
            var puzzle=FindFirstObjectByType<AadthiClueMuralPuzzle>();
            if (!AadthiClueChamberDoor.IsBroken || !puzzle || !puzzle.Solved || delta.sqrMagnitude > 225f || Mathf.Abs(movement.transform.position.y - restingPosition.y) > 5f) return;
            RevealStarted = true;
            HoldControls();
            collapse=gameObject.AddComponent<AadthiClueCollapse>();
            collapse.Begin();
            PlayFloorRumble();
            CreateRisingDust(new Vector3(-105f,1.1f,509f));
            CreateRisingDust(new Vector3(-98f,1.1f,523f));
        }
        revealTime += Time.deltaTime;
        if(collapse)collapse.SetProgress(revealTime);
        if(revealTime>=5.5f && !floorBroken)
        {
            floorBroken=true;
            CreateFloorBreak();
            CreateRisingDust(restingPosition);
        }
        if(revealTime>=RiseStart && !revealEffects)
        {
            if(fragmentVisual)fragmentVisual.gameObject.SetActive(true);
            CreateSunEffect();
        }
        // Face the opening while the camera is locked against player input.
        if(revealTime<2.8f)
        {
            var follow=movement.view?movement.view.GetComponent<AadthiFollowCamera>():null;
            if(follow)follow.FaceInteraction(restingPosition-movement.transform.position);
        }
        float t = Mathf.Clamp01(revealTime / RiseDuration);
        float rise = Mathf.InverseLerp(RiseStart, RiseDuration-.25f, revealTime);
        float ease = rise * rise * (3f - 2f * rise);
        point.transform.position = restingPosition;
        if(fragmentVisual)fragmentVisual.localScale=Vector3.one*Mathf.Max(.001f,ease);
        for(int i=0;i<rubble.Count;i++)if(rubble[i]) {
            float angle=i*Mathf.PI*2f/Mathf.Max(1,rubble.Count);
            float fall=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.55f+i*.025f,6.6f+i*.025f,revealTime));
            rubble[i].position=rubbleOrigins[i]+new Vector3(Mathf.Cos(angle)*fall*.16f,-fall*.8f,Mathf.Sin(angle)*fall*.16f);
            rubble[i].rotation=Quaternion.Euler(Mathf.Sin(angle)*fall*20f,0f,-Mathf.Cos(angle)*fall*20f);
            if(fall>=1f)rubble[i].gameObject.SetActive(false);
        }
        if (revealEffects)
        {
            revealEffects.transform.position = Vector3.Lerp(restingPosition+Vector3.up*.18f,point.FocusPosition,Mathf.Clamp01(rise*2f));
            var camera = Camera.main;
            if (camera)
            {
                Vector3 towardCamera = camera.transform.position - revealEffects.transform.position;
                if (towardCamera.sqrMagnitude > .01f) revealEffects.transform.rotation = Quaternion.LookRotation(towardCamera, Vector3.up);
            }
            float envelope = Mathf.Sin(rise * Mathf.PI);
            if (revealLight) revealLight.intensity = Mathf.Lerp(.15f,2.4f,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(RiseStart,RiseStart+1.3f,revealTime))) - .9f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(RiseDuration-1f,RiseDuration,revealTime));
            if (rays != null)
            {
                for (int i = 0; i < rays.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / rays.Length + Time.time * .08f;
                    Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    rays[i].SetPosition(0, d * .35f);
                    rays[i].SetPosition(1, d * (1.1f + envelope * (1.3f + .3f * (i % 3))));
                    Color c = new Color(1f, .66f, .18f, envelope * .38f);
                    rays[i].startColor = c; c.a = 0f; rays[i].endColor = c;
                }
            }
        }
        if (t >= 1f)
        {
            point.transform.position = restingPosition;
            RevealFinished = true;
            point.enabled = true;
            ReleaseControls();
        }
    }

    void HoldControls()
    {
        if(controlsHeld || !movement)return;
        previousMovementBlock=movement.UiInputBlocked;
        revealCamera=movement.view?movement.view.GetComponent<AadthiFollowCamera>():null;
        previousCameraBlock=revealCamera && revealCamera.UiInputBlocked;
        movement.UiInputBlocked=true;
        if(revealCamera)revealCamera.UiInputBlocked=true;
        controlsHeld=true;
    }
    void ReleaseControls()
    {
        if(!controlsHeld)return;
        controlsHeld=false;
        if(movement && !movement.IsDead)movement.UiInputBlocked=previousMovementBlock;
        if(revealCamera && movement && !movement.IsDead)
        {
            revealCamera.UiInputBlocked=previousCameraBlock;
            if(!previousCameraBlock && Application.isFocused)revealCamera.CaptureCursor();
        }
    }

    void LateUpdate()
    {
        float shake=RevealStarted && !RevealFinished ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,revealTime))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-1.3f,CollapseEnd,revealTime))) : 0f;
        var camera=movement && movement.view ? movement.view.GetComponent<Camera>() : Camera.main;
        // Frame the room from its far end; the regular follow camera resumes
        // as soon as the cinematic releases the controls.
        if(camera && controlsHeld && movement && !movement.IsDead)
        {
            var cameraPosition=new Vector3(-94.3f,4.1f,515.5f);
            float lookAtFragment=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-.3f,RiseStart+1f,revealTime));
            var focus=Vector3.Lerp(new Vector3(-103f,2.5f,515.5f),restingPosition+Vector3.up*.5f,lookAtFragment);
            camera.transform.SetPositionAndRotation(cameraPosition,Quaternion.LookRotation(focus-cameraPosition,Vector3.up));
        }
        if(camera && shake>0f && movement && !movement.IsDead)
        {
            float phase=revealTime*21f;
            camera.transform.position+=camera.transform.right*(Mathf.Sin(phase)*.09f*shake)+camera.transform.up*(Mathf.Sin(phase*1.37f)*.055f*shake);
            camera.transform.rotation*=Quaternion.Euler(Mathf.Sin(phase*1.13f)*1.0f*shake,0f,Mathf.Sin(phase*.9f)*1.4f*shake);
        }
        if(!movement || !movement.animator || !movement.animator.isHuman || !movement.animator.enabled)return;
        var bones=new[]{HumanBodyBones.Chest,HumanBodyBones.Head};
        for(int i=0;i<bones.Length;i++)
        {
            var bone=movement.animator.GetBoneTransform(bones[i]);if(!bone)continue;
            Quaternion current=bone.localRotation;
            if(boneShaken[i] && Quaternion.Angle(current,boneApplied[i])<.05f)current=boneBase[i];
            if(shake<=0f || movement.IsDead){if(boneShaken[i])bone.localRotation=current;boneShaken[i]=false;continue;}
            boneBase[i]=current;
            boneApplied[i]=current*Quaternion.Euler(Mathf.Sin(revealTime*16f+i)*shake*2f,0f,Mathf.Sin(revealTime*18f+i)*shake*3f);
            bone.localRotation=boneApplied[i];boneShaken[i]=true;
        }
    }

    void CreateFragment()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        fragmentMaterial=new Material(shader){color=new Color(.49f,.34f,.16f)};
        if(fragmentMaterial.HasProperty("_EmissionColor")){fragmentMaterial.EnableKeyword("_EMISSION");fragmentMaterial.SetColor("_EmissionColor",new Color(.16f,.055f,.008f));}
        var go=new GameObject("First ancient relic fragment",typeof(MeshFilter),typeof(MeshRenderer));
        fragmentVisual=go.transform;fragmentVisual.SetParent(point.transform,false);fragmentVisual.localPosition=Vector3.zero;fragmentVisual.localRotation=Quaternion.Euler(0f,90f,0f);
        var vertices=new[]{new Vector3(-.34f,.05f,-.09f),new Vector3(.30f,.05f,-.09f),new Vector3(.42f,.54f,-.07f),new Vector3(.08f,1.25f,-.05f),new Vector3(-.37f,.77f,-.08f),new Vector3(0,.60f,-.18f),
                           new Vector3(-.34f,.05f,.09f),new Vector3(.30f,.05f,.09f),new Vector3(.42f,.54f,.07f),new Vector3(.08f,1.25f,.05f),new Vector3(-.37f,.77f,.08f),new Vector3(0,.60f,.18f)};
        var triangles=new System.Collections.Generic.List<int>();
        for(int i=0;i<5;i++){int n=(i+1)%5;triangles.AddRange(new[]{5,n,i,11,i+6,n+6,i,n,i+6,n,n+6,i+6});}
        fragmentMesh=new Mesh{name="First fragment faceted stone"};fragmentMesh.vertices=vertices;fragmentMesh.triangles=triangles.ToArray();fragmentMesh.RecalculateNormals();fragmentMesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh=fragmentMesh;go.GetComponent<MeshRenderer>().sharedMaterial=fragmentMaterial;
        CreateFragmentSymbol();
        var focus=new GameObject("Fragment interaction focus").transform;focus.SetParent(fragmentVisual,false);focus.localPosition=Vector3.up*.62f;point.focus=focus;
    }
    void CreateFragmentSymbol()
    {
        var shader=Shader.Find("Sprites/Default");if(!shader)return;
        runeMaterial=new Material(shader){name="Golden sun inscription"};
        var ring=new GameObject("Engraved sun ring").AddComponent<LineRenderer>();
        ring.transform.SetParent(fragmentVisual,false);ring.useWorldSpace=false;ring.loop=true;ring.positionCount=24;
        ring.startWidth=ring.endWidth=.025f;ring.material=runeMaterial;
        ring.startColor=ring.endColor=new Color(1f,.67f,.22f,1f);
        for(int i=0;i<24;i++){float a=i*Mathf.PI*2f/24f;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*.16f,.59f+Mathf.Sin(a)*.16f,-.19f));}
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4f;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f);
            var line=new GameObject("Engraved sun ray").AddComponent<LineRenderer>();line.transform.SetParent(fragmentVisual,false);
            line.useWorldSpace=false;line.positionCount=2;line.startWidth=line.endWidth=.018f;line.material=runeMaterial;
            line.startColor=line.endColor=new Color(1f,.67f,.22f,1f);
            var center=new Vector3(0,.59f,-.19f);line.SetPosition(0,center+d*.19f);line.SetPosition(1,center+d*.27f);
        }
    }
    void CreateFloorBreak()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var chamberFloor=GameObject.Find("Chamber floor");var floorRenderer=chamberFloor?chamberFloor.GetComponent<Renderer>():null;
        crackMaterial=floorRenderer && floorRenderer.sharedMaterial ? new Material(floorRenderer.sharedMaterial) : new Material(shader){color=new Color(.19f,.15f,.10f)};
        var darkShader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        holeMaterial=new Material(darkShader);if(holeMaterial.HasProperty("_BaseColor"))holeMaterial.SetColor("_BaseColor",new Color(.006f,.004f,.002f,1f));
        if(holeMaterial.HasProperty("_Color"))holeMaterial.SetColor("_Color",new Color(.006f,.004f,.002f,1f));
        int count=10;float radius=1.45f;
        var holeVertices=new Vector3[count+1];var holeTriangles=new int[count*3];
        for(int i=0;i<count;i++)
        {
            float a=i*Mathf.PI*2f/count,r=radius*(i%2==0?1f:.88f);
            holeVertices[i+1]=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            holeTriangles[i*3]=0;holeTriangles[i*3+1]=(i+1)%count+1;holeTriangles[i*3+2]=i+1;
        }
        var openingMesh=new Mesh{name="Dark broken floor opening"};openingMesh.vertices=holeVertices;openingMesh.triangles=holeTriangles;openingMesh.RecalculateNormals();openingMesh.RecalculateBounds();floorMeshes.Add(openingMesh);
        floorOpening=new GameObject("Broken floor opening",typeof(MeshFilter),typeof(MeshRenderer));floorOpening.transform.position=restingPosition-Vector3.up*.014f;
        floorOpening.GetComponent<MeshFilter>().sharedMesh=openingMesh;floorOpening.GetComponent<MeshRenderer>().sharedMaterial=holeMaterial;
        for(int i=0;i<count;i++)
        {
            Vector3 a=holeVertices[i+1],b=holeVertices[(i+1)%count+1];
            var mesh=new Mesh{name="Fractured floor stone"};
            mesh.vertices=new[]{Vector3.zero,a,b,Vector3.down*.16f,a+Vector3.down*.16f,b+Vector3.down*.16f};
            mesh.triangles=new[]{0,2,1,3,4,5,0,1,3,1,4,3,1,2,4,2,5,4,2,0,5,0,3,5};mesh.RecalculateNormals();mesh.RecalculateBounds();floorMeshes.Add(mesh);
            var go=new GameObject("Falling fractured floor slab",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.position=restingPosition+Vector3.up*.018f;go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=crackMaterial;
            rubble.Add(go.transform);rubbleOrigins.Add(go.transform.position);
        }
    }
    void CreateSunEffect()
    {
        revealEffects = new GameObject("Sun clue reveal glow");
        revealEffects.transform.position = point.FocusPosition;
        revealLight = revealEffects.AddComponent<Light>();
        revealLight.type = LightType.Point;
        revealLight.color = new Color(1f, .64f, .23f);
        revealLight.range = 6f;
        revealLight.intensity = 0f;
        revealLight.shadows = LightShadows.None;
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) return;
        rayMaterial = new Material(shader);
        rays = new LineRenderer[8];
        for (int i = 0; i < rays.Length; i++)
        {
            var beam = new GameObject("Sun ray " + (i + 1));
            beam.transform.SetParent(revealEffects.transform, false);
            var line = beam.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.startWidth = .035f; line.endWidth = .005f;
            line.material = rayMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            rays[i] = line;
        }
    }

    void PlayFloorRumble()
    {
        const int rate=22050;var data=new float[rate*9];var random=new System.Random(4711);float low=0f;
        float[] impacts={1.15f,1.95f,2.8f,3.55f,4.4f,5.25f,6.55f,7.3f};
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate,noise=(float)random.NextDouble()*2f-1f;
            low+=(noise-low)*.055f;
            float envelope=Mathf.Clamp01(t*2f)*Mathf.Clamp01((8.7f-t)*.8f);
            float impact=0f;
            for(int j=0;j<impacts.Length;j++)if(t>=impacts[j])impact+=Mathf.Exp(-(t-impacts[j])*5.5f);
            data[i]=Mathf.Clamp(low*1.0f*envelope+noise*.21f*impact+Mathf.Sin(t*95f)*.22f*impact,-.9f,.9f);
        }
        quakeSound=AudioClip.Create("Temple collapse and stone impacts",data.Length,1,rate,false);quakeSound.SetData(data,0);
        var soundObject=new GameObject("Temple collapse audio");soundObject.transform.SetParent(transform,false);
        var sound=soundObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0f;sound.PlayOneShot(quakeSound,.8f);
        Destroy(soundObject,9.5f);
    }

    void CreateRisingDust(Vector3 position)
    {
        var dust = new GameObject("Dust from rising clue");
        dust.SetActive(false);
        dust.transform.position = position + Vector3.up * .15f;
        var particles = dust.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, .8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.15f, .38f);
        main.startColor = new Color(.48f, .37f, .25f, .3f);
        main.gravityModifier = -.08f;
        main.maxParticles = 64;
        // Unity's built-in default particle material is unsupported by URP
        // and otherwise renders as bright pink squares.
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (!shader) { Destroy(dust); return; }
        var material = new Material(shader);
        var texture = new Texture2D(32,32,TextureFormat.RGBA32,false);
        var pixels = new Color[32*32];
        for (int y=0;y<32;y++) for (int x=0;x<32;x++)
        {
            float dx=(x-15.5f)/15.5f, dy=(y-15.5f)/15.5f;
            float alpha=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.7f);
            pixels[y*32+x]=new Color(1f,1f,1f,alpha);
        }
        texture.SetPixels(pixels);texture.Apply();
        if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);
        if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",texture);
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",Color.white);
        if(material.HasProperty("_Surface"))material.SetFloat("_Surface",1f);
        if(material.HasProperty("_SrcBlend"))material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if(material.HasProperty("_DstBlend"))material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if(material.HasProperty("_ZWrite"))material.SetFloat("_ZWrite",0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
        Destroy(material,5f);Destroy(texture,5f);
        var emission = particles.emission;
        emission.rateOverTime = 18f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 55f;
        shape.radius = .8f;
        dust.SetActive(true);
        particles.Play();
        Destroy(dust, 5f);
    }

    public void CloseNote() { showing = false; }
    void OnDestroy()
    {
        ReleaseControls();
        foreach(var part in rubble)if(part)Destroy(part.gameObject);
        if(floorOpening)Destroy(floorOpening);foreach(var mesh in floorMeshes)if(mesh)Destroy(mesh);
        if(fragmentMesh)Destroy(fragmentMesh);
        if(fragmentMaterial)Destroy(fragmentMaterial);if(crackMaterial)Destroy(crackMaterial);if(holeMaterial)Destroy(holeMaterial);if(runeMaterial)Destroy(runeMaterial);
        if(revealEffects)Destroy(revealEffects);if(rayMaterial)Destroy(rayMaterial);if(quakeSound)Destroy(quakeSound);
    }
}


