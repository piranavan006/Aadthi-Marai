using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A small, self-contained chamber around the map-marked sun inscription.
public sealed class AadthiClueChamberDoor : MonoBehaviour
{
    static AadthiClueChamberDoor activeChamber;
    [SerializeField] bool broken;
    public static bool IsBroken => activeChamber && activeChamber.broken;
    public bool RestoreBroken()
    {
        if(!barrier || !boards)return false;
        broken=true;barrier.enabled=false;boards.gameObject.SetActive(false);
        if(entranceDarkness)entranceDarkness.enabled=false;
        return true;
    }
    const float DoorX = -113.0f, DoorZ = 515.5f, FloorY = 1.0f;
    const float DoorWidth = 4.24f, DoorHeight = 3.74f, FarX = -91.2f, HalfDepth = 10.1f;
    const int HitsNeeded = 3;
    AadthiHeroMovement hero;
    AadthiKatanaCombat combat;
    BoxCollider barrier;
    Transform boards;
    Material wood, metal, entranceDarkMaterial, chamberStone, floorStone, architecturalStone, architecturalBronze;
    AadthiCluePillarTorches chamberTorches;
    readonly System.Collections.Generic.List<Light> roomLights=new System.Collections.Generic.List<Light>();
    bool roomLit;
    bool chamberAtmosphere;
    UnityEngine.Rendering.AmbientMode savedAmbientMode;
    Color savedAmbientLight;
    float savedAmbientIntensity,savedSunIntensity,savedBounceIntensity;
    Light chamberSun,characterBounce;
    Renderer entranceDarkness;
    AudioSource sounds; AudioClip impact;
    int hits, lastSwing = -1;
    // The three door wheels each cycle through sun, moon and serpent.
    readonly Transform[] doorWheels=new Transform[3];
    readonly GameObject[,] wheelSymbols=new GameObject[3,3];
    readonly int[] wheelValue={1,2,0};
    readonly float[] wheelAngle=new float[3];
    readonly int[] wheelGoal={0,1,2};
    static readonly string[] wheelNames={"சூரியன்","நிலவு","பாம்பு"};
    readonly float[] wheelZ={-1.3f,0f,1.3f};
    bool doorOpening;
    float puzzleMessageUntil;string puzzleMessage;
    public static bool ContainsPoint(Vector3 p) => p.x>DoorX && p.x<FarX && Mathf.Abs(p.z-DoorZ)<HalfDepth && p.y<7.4f && p.y>-.5f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryInstall();
    }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TryInstall(); }
    public static void EnsureInstalled(){TryInstall();}
    static void TryInstall()
    {
        if (!GameObject.Find("Sun inscription - map-marked northeast hall")) return;
        if (FindFirstObjectByType<AadthiClueChamberDoor>()) return;
        new GameObject("Breakable sun clue chamber").AddComponent<AadthiClueChamberDoor>();
    }

    void OnEnable()
    {
        activeChamber=this;
        if(barrier && !barrier.enabled)broken=true;
        SceneManager.sceneLoaded-=OnSceneLoaded;SceneManager.sceneLoaded+=OnSceneLoaded;
        ReconnectDoorWheels();
        // Runtime-created lights survive a script reload; reconnect the list.
        roomLights.Clear();
        RepairChamberMaterials();
        roomLit=false;
        foreach(Transform child in transform)
            if(child.name=="Warm chamber bounce light")
            {
                var lamp=child.GetComponent<Light>();
                if(lamp){lamp.range=13.5f;lamp.color=new Color(1f,.56f,.25f);roomLights.Add(lamp);}
            }
    }
    void RepairChamberMaterials()
    {
        // The temple's custom ruin shader has no emission support and its
        // nearly black albedo swallowed the chamber torches. Use the same
        // scanned stone texture in a local, lit material instead.
        var floor=transform.Find("Chamber floor");
        var wall=transform.Find("North wall");
        if(!floor || !wall)return;
        var floorRenderer=floor.GetComponent<Renderer>();var wallRenderer=wall.GetComponent<Renderer>();
        if(!floorRenderer || !wallRenderer)return;
        floorStone=ReadableStone(floorRenderer.sharedMaterial,"Readable chamber floor");
        chamberStone=ReadableStone(wallRenderer.sharedMaterial,"Readable chamber walls");
        foreach(Transform child in transform)
        {
            var r=child.GetComponent<Renderer>();if(!r)continue;
            if(child.name=="Chamber floor")r.sharedMaterial=floorStone;
            else if(child.name=="North wall"||child.name=="South wall"||child.name=="Far wall"||
                    child.name=="Entrance left jamb"||child.name=="Entrance right jamb"||
                    child.name=="Entrance lintel"||child.name=="Chamber ceiling")r.sharedMaterial=chamberStone;
        }
    }
    static Material ReadableStone(Material original,string name)
    {
        if(original && original.name==name)return original;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var m=new Material(shader);m.name=name;
        var texture=original && original.HasProperty("_BaseMap")?original.GetTexture("_BaseMap"):null;
        if(texture){m.SetTexture("_BaseMap",texture);m.SetTexture("_EmissionMap",texture);}
        m.SetColor("_BaseColor",new Color(.55f,.50f,.43f));
        m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);
        return m;
    }
    void Awake()
    {
        activeChamber=this;broken=false;
        sounds=new GameObject("Door impact audio").AddComponent<AudioSource>();sounds.transform.SetParent(transform,false);sounds.transform.localPosition=new Vector3(DoorX,FloorY+1.5f,DoorZ);sounds.spatialBlend=1f;sounds.maxDistance=22f;impact=Resources.Load<AudioClip>("RealisticSfx/WoodHit") ?? CreateImpact();
        hero = FindFirstObjectByType<AadthiHeroMovement>();
        if (hero) combat = hero.GetComponent<AadthiKatanaCombat>();
        // Clone the hall's aged masonry so changes do not alter its shared asset.
        Material templeStone=null;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(r.name!="Low ruined assembly hall • replaces surplus tower" || !r.bounds.Contains(new Vector3(-104f,2f,DoorZ)))continue;
            if(r.sharedMaterials.Length>4)templeStone=r.sharedMaterials[4];
            break;
        }
        chamberStone=templeStone ? new Material(templeStone) : MakeMaterial(new Color(.25f,.25f,.24f));
        chamberStone.name="Temple-matched weathered chamber stone";
        if(chamberStone.HasProperty("_EmissionColor")){chamberStone.EnableKeyword("_EMISSION");chamberStone.SetColor("_EmissionColor",Color.black);}
        floorStone=new Material(chamberStone){name="Aged temple stone paving"};
        architecturalStone=new Material(chamberStone){name="Aged temple architectural stone"};
        architecturalBronze=MakeMaterial(new Color(.40f,.30f,.16f));
        Material stone=chamberStone;
        wood = MakeMaterial(new Color(.19f, .095f, .045f));
        metal = MakeMaterial(new Color(.16f, .14f, .12f));
        // Expand the interior while preserving the original doorway, clue and approach.
        float centerX=(DoorX+FarX)*.5f, length=FarX-DoorX;
        Stone("North wall", new Vector3(centerX,3.8f,DoorZ-HalfDepth), new Vector3(length,5.6f,.4f),stone);
        Stone("South wall", new Vector3(centerX,3.8f,DoorZ+HalfDepth), new Vector3(length,5.6f,.4f),stone);
        Stone("Far wall", new Vector3(FarX,3.8f,DoorZ), new Vector3(.4f,5.6f,HalfDepth*2f+.4f),stone);
        float jambLength=HalfDepth-DoorWidth*.5f;
        Stone("Entrance left jamb",new Vector3(DoorX,3.8f,DoorZ-(HalfDepth+DoorWidth*.5f)*.5f),new Vector3(.4f,5.6f,jambLength),stone);
        Stone("Entrance right jamb",new Vector3(DoorX,3.8f,DoorZ+(HalfDepth+DoorWidth*.5f)*.5f),new Vector3(.4f,5.6f,jambLength),stone);
        Stone("Entrance lintel",new Vector3(DoorX,5.65f,DoorZ),new Vector3(.4f,1.9f,DoorWidth),stone);
        Stone("Chamber ceiling",new Vector3(centerX,6.65f,DoorZ),new Vector3(length,.25f,HalfDepth*2f+.4f),stone);
        Stone("Chamber floor",new Vector3(centerX,.88f,DoorZ),new Vector3(length,.24f,HalfDepth*2f),floorStone);
        BuildTempleDetails(centerX,length);
        BuildColumnSupports();
        chamberTorches=gameObject.AddComponent<AadthiCluePillarTorches>();
        gameObject.AddComponent<AadthiClueMuralPuzzle>();
        var assembly = new GameObject("Sealed wooden door"); assembly.transform.SetParent(transform, false);
        assembly.transform.position = new Vector3(DoorX, FloorY, DoorZ); boards = assembly.transform;
        for (int i=0; i<6; i++)
        {
            var board = Cube("Door plank " + (i+1), boards, new Vector3(0, DoorHeight*.5f, -DoorWidth*.5f+(i+.5f)*(DoorWidth/6f)), new Vector3(.22f, DoorHeight, DoorWidth/6f+.018f), wood, false);
            board.transform.localRotation = Quaternion.Euler(0,0,0);
        }
        Cube("Iron lower brace", boards, new Vector3(-.13f, .75f, 0), new Vector3(.09f, .18f, DoorWidth), metal, false);
        Cube("Iron upper brace", boards, new Vector3(-.13f, 2.65f, 0), new Vector3(.09f, .18f, DoorWidth), metal, false);
        barrier = assembly.AddComponent<BoxCollider>();
        barrier.center = new Vector3(0, DoorHeight*.5f, 0); barrier.size = new Vector3(.4f, DoorHeight, DoorWidth);
        BuildDoorWheels();
        // Mask the entrance only while the breakable door is closed.
        var darkShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!darkShader) darkShader = Shader.Find("Unlit/Color");
        if (darkShader)
        {
            entranceDarkMaterial = new Material(darkShader);
            if (entranceDarkMaterial.HasProperty("_BaseColor")) entranceDarkMaterial.SetColor("_BaseColor", new Color(.002f,.002f,.003f));
            if (entranceDarkMaterial.HasProperty("_Color")) entranceDarkMaterial.SetColor("_Color", new Color(.002f,.002f,.003f));
            var mask = Cube("Dark chamber opening", transform, new Vector3(DoorX+.26f,FloorY+DoorHeight*.5f,DoorZ), new Vector3(.02f,DoorHeight,DoorWidth), entranceDarkMaterial, false);
            entranceDarkness = mask.GetComponent<Renderer>();
            entranceDarkness.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            entranceDarkness.receiveShadows = false;
        }
    }
    static AudioClip CreateImpact()
    {
        const int rate=22050, length=9900; var clip=AudioClip.Create("Ancient door impact",length,1,rate,false);
        var data=new float[length]; var rng=new System.Random(1337);
        for(int i=0;i<length;i++) {float t=(float)i/rate;float decay=Mathf.Exp(-t*11);data[i]=(float)((rng.NextDouble()*2-1)*.22*decay + Mathf.Sin(t*190f)*.35f*Mathf.Exp(-t*18));}
        clip.SetData(data,0);return clip;
    }
    static Material MakeMaterial(Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader=Shader.Find("Standard");
        var material = new Material(shader); material.color=color; return material;
    }
    void Stone(string name, Vector3 pos, Vector3 scale, Material mat) { Cube(name, transform, pos, scale, mat, true); }
    void BuildColumnSupports()
    {
        Material oldStone=architecturalStone;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(r.name!="Low ruined assembly hall • replaces surplus tower" || !r.bounds.Contains(new Vector3(-104f,2f,DoorZ)))continue;
            if(r.sharedMaterials.Length>4 && r.sharedMaterials[4])oldStone=r.sharedMaterials[4];
            break;
        }
        float[] xs={-109f,-105.5f,-102f,-98.5f,-95f};
        foreach(float z in new[]{509.4f,523.7f})foreach(float x in xs)
        {
            Cube("Grounded column plinth",transform,new Vector3(x,1.10f,z),new Vector3(1.22f,.20f,1.22f),oldStone,false);
            var shaft=GameObject.CreatePrimitive(PrimitiveType.Cylinder);shaft.name="Grounded column support";
            shaft.transform.SetParent(transform,false);shaft.transform.position=new Vector3(x,1.87f,z);
            shaft.transform.localScale=new Vector3(.76f,.68f,.76f);shaft.GetComponent<Renderer>().sharedMaterial=oldStone;
            var collider=shaft.GetComponent<Collider>();if(collider)Destroy(collider);
            // The original hall pillars are visual mesh only. A narrow solid
            // shaft keeps the player and camera out of the visible stone.
            var blocker=new GameObject("Clue chamber column collision");blocker.transform.SetParent(transform,false);
            blocker.transform.position=new Vector3(x,3.05f,z);
            // A capsule tapers away near the floor and lets the character's
            // feet enter the square stone plinth. Match its footprint instead.
            var columnBlocker=blocker.AddComponent<BoxCollider>();columnBlocker.size=new Vector3(2.55f,4.1f,2.55f);
        }
    }
    void BuildTempleDetails(float centerX,float length)
    {
        // Architectural bands and carved studs echo the warm stone and bronze
        // borders of the royal murals while keeping the walking route clear.
        foreach(int side in new[]{-1,1})
        {
            float z=DoorZ+side*(HalfDepth-.24f);
            Cube("Aged temple wall cornice",transform,new Vector3(centerX,5.48f,z),new Vector3(length-.5f,.28f,.22f),architecturalStone,false);
            Cube("Bronze frieze edging",transform,new Vector3(centerX,5.28f,z-side*.12f),new Vector3(length-.6f,.07f,.06f),architecturalBronze,false);
            Cube("Temple wall base moulding",transform,new Vector3(centerX,1.22f,z),new Vector3(length-.5f,.20f,.24f),architecturalStone,false);
            for(int i=0;i<18;i++)
            {
                float x=DoorX+1.0f+i*1.16f;
                var mark=Cube("Carved bronze diamond",transform,new Vector3(x,5.48f,z-side*.15f),new Vector3(.13f,.13f,.06f),architecturalBronze,false);
                mark.transform.localRotation=Quaternion.Euler(0,0,45);
            }
        }
        float endX=FarX-.24f;
        Cube("Inner temple end cornice",transform,new Vector3(endX,5.48f,DoorZ),new Vector3(.22f,.28f,HalfDepth*2f-.5f),architecturalStone,false);
        Cube("Inner temple bronze edging",transform,new Vector3(endX-.12f,5.28f,DoorZ),new Vector3(.06f,.07f,HalfDepth*2f-.6f),architecturalBronze,false);
        Cube("Inner temple base moulding",transform,new Vector3(endX,1.22f,DoorZ),new Vector3(.24f,.20f,HalfDepth*2f-.5f),architecturalStone,false);
        for(int i=0;i<16;i++)
        {
            float z=DoorZ-HalfDepth+.85f+i*1.17f;
            var mark=Cube("Carved bronze diamond",transform,new Vector3(endX-.15f,5.48f,z),new Vector3(.06f,.13f,.13f),architecturalBronze,false);
            mark.transform.localRotation=Quaternion.Euler(45,0,0);
        }
        for(int i=0;i<3;i++)
        {
            var lamp=new GameObject("Warm chamber bounce light");lamp.transform.SetParent(transform,false);
            lamp.transform.position=new Vector3(-108f+i*6f,4.75f,DoorZ);
            var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=13.5f;light.intensity=0f;light.color=new Color(1f,.56f,.25f);light.shadows=LightShadows.None;roomLights.Add(light);
        }
    }
    static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool solid)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;
        if (mat) o.GetComponent<Renderer>().sharedMaterial=mat;
        if (!solid) Destroy(o.GetComponent<Collider>());
        return o;
    }
    void Update()
    {
        if (!hero) { hero=FindFirstObjectByType<AadthiHeroMovement>(); if(hero) combat=hero.GetComponent<AadthiKatanaCombat>(); }
        if (!hero) return;
        bool lit=chamberTorches && chamberTorches.FullyLit;
        if(ContainsPoint(hero.transform.position))
        {
            if(!chamberAtmosphere)
            {
                savedAmbientMode=RenderSettings.ambientMode;savedAmbientLight=RenderSettings.ambientLight;savedAmbientIntensity=RenderSettings.ambientIntensity;
                chamberSun=RenderSettings.sun;if(chamberSun)savedSunIntensity=chamberSun.intensity;
                var bounce=GameObject.Find("Soft character bounce");characterBounce=bounce?bounce.GetComponent<Light>():null;
                if(characterBounce)savedBounceIntensity=characterBounce.intensity;
                chamberAtmosphere=true;
            }
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            // Keep unlit furniture and obstacles legible. The sconces still
            // change the room substantially when the player places the torch.
            RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,lit?new Color(.34f,.285f,.22f):new Color(.24f,.20f,.16f),Time.deltaTime*3f);
            RenderSettings.ambientIntensity=1f;
            if(chamberSun)chamberSun.intensity=Mathf.MoveTowards(chamberSun.intensity,savedSunIntensity*.05f,Time.deltaTime*4f);
            if(characterBounce)characterBounce.intensity=Mathf.MoveTowards(characterBounce.intensity,savedBounceIntensity*(lit?.50f:.30f),Time.deltaTime*4f);
        }
        else RestoreChamberAtmosphere();
        if(lit!=roomLit)
        {
            roomLit=lit;
        }
        // Darken local stone when viewed from outside, without changing outdoor lighting.
        bool cameraInside = Camera.main && ContainsPoint(Camera.main.transform.position);
        Color stoneTint = cameraInside ? new Color(.55f,.50f,.43f) : new Color(.12f,.105f,.09f);
        if (chamberStone && chamberStone.HasProperty("_BaseColor")) chamberStone.SetColor("_BaseColor", stoneTint);
        if (floorStone && floorStone.HasProperty("_BaseColor")) floorStone.SetColor("_BaseColor", stoneTint);
        if(chamberStone && chamberStone.HasProperty("_EmissionColor"))chamberStone.SetColor("_EmissionColor",cameraInside ? (lit?new Color(.12f,.085f,.05f):new Color(.045f,.035f,.025f)) : Color.black);
        if(floorStone && floorStone.HasProperty("_EmissionColor"))floorStone.SetColor("_EmissionColor",cameraInside ? (lit?new Color(.27f,.20f,.13f):new Color(.10f,.075f,.05f)) : Color.black);
        foreach(var light in roomLights)if(light)light.intensity=Mathf.MoveTowards(light.intensity,lit?2.05f:.65f,Time.deltaTime*1.8f);
        UpdateDoorPuzzle();
        // Never dim global scene lighting: the exterior must stay visible when
        // viewed from the chamber. Once opened, the doorway stays transparent.
        if(entranceDarkness)entranceDarkness.enabled=!IsBroken;
    }
    void BuildDoorWheels()
    {
        for(int i=0;i<3;i++)
        {
            var pivot=new GameObject("Door symbol wheel "+(i+1));
            pivot.transform.SetParent(boards,false);
            pivot.transform.localPosition=new Vector3(-.22f,1.95f,wheelZ[i]);
            doorWheels[i]=pivot.transform;
            var disk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disk.name="Carved bronze wheel";disk.transform.SetParent(pivot.transform,false);
            disk.transform.localRotation=Quaternion.Euler(0,0,90);
            disk.transform.localScale=new Vector3(.82f,.045f,.82f);
            disk.GetComponent<Renderer>().sharedMaterial=architecturalBronze;
            Destroy(disk.GetComponent<Collider>());
            for(int spoke=0;spoke<8;spoke++)
            {
                float a=spoke*Mathf.PI/4f;
                DoorStroke(pivot.transform,new Vector2(Mathf.Cos(a)*.29f,Mathf.Sin(a)*.29f),
                    new Vector2(Mathf.Cos(a)*.37f,Mathf.Sin(a)*.37f),metal,.025f);
            }
            // Separate face keeps the active emblem upright as the wheel turns.
            for(int symbol=0;symbol<3;symbol++)
            {
                var glyph=new GameObject(wheelNames[symbol]);glyph.transform.SetParent(boards,false);
                glyph.transform.localPosition=new Vector3(-.33f,1.95f,wheelZ[i]);
                DrawWheelSymbol(glyph.transform,symbol);
                glyph.SetActive(symbol==wheelValue[i]);wheelSymbols[i,symbol]=glyph;
            }
            // A fixed pointer makes the turning mechanism readable.
            Cube("Wheel pointer",boards,new Vector3(-.32f,2.43f,wheelZ[i]),new Vector3(.04f,.11f,.07f),architecturalBronze,false);
        }
    }
    void DoorStroke(Transform parent,Vector2 a,Vector2 b,Material mat,float width=.035f)
    {
        Vector2 d=b-a;var line=Cube("Carved symbol",parent,new Vector3(-.065f,(a.x+b.x)*.5f,(a.y+b.y)*.5f),new Vector3(.025f,d.magnitude,width),mat,false);
        line.transform.localRotation=Quaternion.Euler(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,0,0);
    }
    void DrawWheelSymbol(Transform glyph,int symbol)
    {
        if(symbol==0)
        {
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6f,b=(i+1)*Mathf.PI/6f;
                DoorStroke(glyph,new Vector2(Mathf.Cos(a)*.115f,Mathf.Sin(a)*.115f),new Vector2(Mathf.Cos(b)*.115f,Mathf.Sin(b)*.115f),wood,.028f);
                if(i%2==0)DoorStroke(glyph,new Vector2(Mathf.Cos(a)*.16f,Mathf.Sin(a)*.16f),new Vector2(Mathf.Cos(a)*.23f,Mathf.Sin(a)*.23f),wood,.03f);
            }
        }
        else if(symbol==1)
        {
            // Crescent, drawn as two joined curves on the door face.
            for(int i=0;i<12;i++)
            {
                float a=(-90+i*15)*Mathf.Deg2Rad,b=(-90+(i+1)*15)*Mathf.Deg2Rad;
                DoorStroke(glyph,new Vector2(Mathf.Sin(a)*.21f,Mathf.Cos(a)*-.15f),new Vector2(Mathf.Sin(b)*.21f,Mathf.Cos(b)*-.15f),wood);
                DoorStroke(glyph,new Vector2(Mathf.Sin(a)*.21f,Mathf.Cos(a)*.05f),new Vector2(Mathf.Sin(b)*.21f,Mathf.Cos(b)*.05f),wood);
            }
        }
        else
        {
            for(int i=0;i<12;i++)
            {
                float y=-.21f+i*.035f, next=y+.035f;
                DoorStroke(glyph,new Vector2(y,Mathf.Sin(i*Mathf.PI/3)*.085f),new Vector2(next,Mathf.Sin((i+1)*Mathf.PI/3)*.085f),wood,.04f);
            }
        }
    }
    int NearestDoorWheel()
    {
        int best=-1;float distance=1.7f;
        for(int i=0;i<3;i++)
        {
            Vector3 d=hero.transform.position-new Vector3(DoorX-.22f,hero.transform.position.y,DoorZ+wheelZ[i]);
            if(d.magnitude<distance){distance=d.magnitude;best=i;}
        }
        return best;
    }
    // Unity can recreate the managed arrays during a script reload while the
    // runtime-built door and its active symbols remain in the scene.
    bool ReconnectDoorWheels()
    {
        if(!boards)boards=transform.Find("Sealed wooden door");
        if(!boards)return false;
        for(int i=0;i<3;i++)
        {
            doorWheels[i]=boards.Find("Door symbol wheel "+(i+1));
            if(!doorWheels[i])return false;
            wheelAngle[i]=doorWheels[i].localEulerAngles.x;
            for(int symbol=0;symbol<3;symbol++)wheelSymbols[i,symbol]=null;
        }
        foreach(Transform child in boards)
        {
            for(int symbol=0;symbol<3;symbol++)
            {
                if(child.name!=wheelNames[symbol])continue;
                for(int i=0;i<3;i++)
                    if(Mathf.Abs(child.localPosition.z-wheelZ[i])<.05f)
                    {
                        wheelSymbols[i,symbol]=child.gameObject;
                        if(child.gameObject.activeSelf)wheelValue[i]=symbol;
                        break;
                    }
            }
        }
        for(int i=0;i<3;i++)for(int symbol=0;symbol<3;symbol++)
            if(!wheelSymbols[i,symbol])return false;
        return true;
    }
    void UpdateDoorPuzzle()
    {
        if(!doorWheels[0] || !doorWheels[1] || !doorWheels[2] ||
           !wheelSymbols[0,0] || !wheelSymbols[1,0] || !wheelSymbols[2,0])
            if(!ReconnectDoorWheels())return;
        for(int i=0;i<3;i++)if(doorWheels[i])
            doorWheels[i].localRotation=Quaternion.RotateTowards(doorWheels[i].localRotation,Quaternion.Euler(wheelAngle[i],0,0),300f*Time.deltaTime);
        if(IsBroken || doorOpening || !hero || hero.IsDead || hero.UiInputBlocked || Time.timeScale<=0f || Cursor.lockState!=CursorLockMode.Locked)return;
        if(Vector3.Distance(hero.transform.position,new Vector3(DoorX,hero.transform.position.y,DoorZ))>4f)return;
        var keyboard=UnityEngine.InputSystem.Keyboard.current;if(keyboard==null)return;
        int selected=keyboard.digit1Key.wasPressedThisFrame?0:keyboard.digit2Key.wasPressedThisFrame?1:keyboard.digit3Key.wasPressedThisFrame?2:-1;
        if(selected<0 && keyboard.fKey.wasPressedThisFrame)selected=NearestDoorWheel();
        if(selected<0)return;
        if(!wheelSymbols[selected,wheelValue[selected]] || !wheelSymbols[selected,(wheelValue[selected]+1)%3])
            if(!ReconnectDoorWheels())return;
        wheelSymbols[selected,wheelValue[selected]].SetActive(false);
        wheelValue[selected]=(wheelValue[selected]+1)%3;
        wheelSymbols[selected,wheelValue[selected]].SetActive(true);
        wheelAngle[selected]+=120f;
        AadthiEncounterAudio.Play(new Vector3(DoorX,FloorY+1.5f,DoorZ),AadthiEncounterAudio.Cue.StoneTurn,.55f);
        bool matched=true;for(int i=0;i<3;i++)if(wheelValue[i]!=wheelGoal[i])matched=false;
        if(matched){doorOpening=true;StartCoroutine(OpenPuzzleDoor());}
    }
    IEnumerator OpenPuzzleDoor()
    {
        yield return new WaitForSeconds(.45f);
        AadthiEncounterAudio.Play(new Vector3(DoorX,FloorY+1.5f,DoorZ),AadthiEncounterAudio.Cue.GateOpen,.8f);
        Vector3 start=boards.localPosition;float t=0f;
        while(t<2f && boards){t+=Time.deltaTime;boards.localPosition=start+Vector3.up*(DoorHeight*Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/2f)));yield return null;}
        broken=true;if(barrier)barrier.enabled=false;if(boards)boards.gameObject.SetActive(false);
        if(entranceDarkness)entranceDarkness.enabled=false;
        puzzleMessage="சின்னங்கள் பொருந்தின. கதவு திறந்தது.";puzzleMessageUntil=Time.time+4f;
    }
    void RestoreChamberAtmosphere()
    {
        if(!chamberAtmosphere)return;
        RenderSettings.ambientMode=savedAmbientMode;RenderSettings.ambientLight=savedAmbientLight;RenderSettings.ambientIntensity=savedAmbientIntensity;
        if(chamberSun)chamberSun.intensity=savedSunIntensity;
        if(characterBounce)characterBounce.intensity=savedBounceIntensity;
        chamberAtmosphere=false;
    }
    void Hit()
    {
        hits++;
        if(hits>=HitsNeeded) AadthiEncounterAudio.Play(new Vector3(DoorX,FloorY+1.5f,DoorZ),AadthiEncounterAudio.Cue.WoodBreak,1f);
        else if(sounds&&impact)sounds.PlayOneShot(impact,.6f);
        if(hits>=HitsNeeded) { broken=true;barrier.enabled=false;StartCoroutine(BreakApart()); }
        else StartCoroutine(Shake());
    }
    IEnumerator Shake()
    {
        float t=0;while(t<.22f){t+=Time.deltaTime;if(boards)boards.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*70f)*(1-t/.22f)*2f);yield return null;}
        if(boards)boards.localRotation=Quaternion.identity;
    }
    IEnumerator BreakApart()
    {
        float t=0; var fragments=new System.Collections.Generic.List<Transform>();
        foreach(Transform part in boards)fragments.Add(part);
        Vector3[] starts=new Vector3[fragments.Count];Quaternion[] rotations=new Quaternion[fragments.Count];
        for(int i=0;i<fragments.Count;i++){starts[i]=fragments[i].localPosition;rotations[i]=fragments[i].localRotation;}
        while(t<1.4f)
        {
            t+=Time.deltaTime;float u=Mathf.Clamp01(t/1.4f);
            for(int i=0;i<fragments.Count;i++)if(fragments[i]){float side=i%2==0?-1:1;fragments[i].localPosition=starts[i]+new Vector3(u*.7f,-u*u*1.8f,side*u*.8f);fragments[i].localRotation=rotations[i]*Quaternion.Euler(side*u*65,0,side*u*25);}
            yield return null;
        }
        if(boards)Destroy(boards.gameObject);
    }
    void OnGUI()
    {
        if(!hero || hero.IsDead || hero.UiInputBlocked || AadthiGameSettings.MenuVisible)return;
        if(Time.time<puzzleMessageUntil)AadthiTamilGUI.Box(new Rect(Screen.width*.5f-290,Screen.height-175,580,44),puzzleMessage);
        if(IsBroken)return;Vector3 d=hero.transform.position-new Vector3(DoorX,hero.transform.position.y,DoorZ);
        if(d.magnitude<4f && !doorOpening)
        {
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-360,Screen.height-220,720,44),"பகல் ஒளி  •  இரவு ஒளி  •  ஊர்ந்து செல்லும் உயிர்");
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-360,Screen.height-172,720,44),"[1] "+wheelNames[wheelValue[0]]+"   •   [2] "+wheelNames[wheelValue[1]]+"   •   [3] "+wheelNames[wheelValue[2]]);
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-360,Screen.height-118,720,44),"[1] [2] [3] சக்கரத்தைச் சுழற்று   •   அருகில் [F] சுழற்று");
        }
    }
    void OnDestroy(){if(activeChamber==this)activeChamber=null;RestoreChamberAtmosphere();if(impact&&impact.name=="Ancient door impact")Destroy(impact);if(wood)Destroy(wood);if(metal)Destroy(metal);if(entranceDarkMaterial)Destroy(entranceDarkMaterial);if(chamberStone)Destroy(chamberStone);if(floorStone)Destroy(floorStone);if(architecturalStone)Destroy(architecturalStone);if(architecturalBronze)Destroy(architecturalBronze);}
}



