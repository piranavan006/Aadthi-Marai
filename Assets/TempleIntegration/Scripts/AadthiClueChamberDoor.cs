using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A small, self-contained chamber around the map-marked sun inscription.
public sealed class AadthiClueChamberDoor : MonoBehaviour
{
    public static bool IsBroken { get; private set; }
    const float DoorX = -113.0f, DoorZ = 515.5f, FloorY = 1.0f;
    const int HitsNeeded = 3;
    AadthiHeroMovement hero;
    AadthiKatanaCombat combat;
    BoxCollider barrier;
    Transform boards;
    Material wood, metal, entranceDarkMaterial, glyphMaterial;
    Renderer entranceDarkness;
    AudioSource sounds; AudioClip impact;
    int hits, lastSwing = -1;
    bool environmentSaved;
    Light[] suns;
    float[] sunIntensities;
    Color ambient, equator, ground;
    float ambientIntensity;
    float darkness;
    readonly Light[] chamberLights = new Light[2];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryInstall();
    }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TryInstall(); }
    static void TryInstall()
    {
        if (!GameObject.Find("Sun inscription - map-marked northeast hall")) return;
        if (FindFirstObjectByType<AadthiClueChamberDoor>()) return;
        new GameObject("Breakable sun clue chamber").AddComponent<AadthiClueChamberDoor>();
    }

    void Awake()
    {
        IsBroken = false;
        sounds=new GameObject("Door impact audio").AddComponent<AudioSource>();sounds.transform.SetParent(transform,false);sounds.transform.localPosition=new Vector3(DoorX,FloorY+1.5f,DoorZ);sounds.spatialBlend=1f;sounds.maxDistance=22f;impact=CreateImpact();
        hero = FindFirstObjectByType<AadthiHeroMovement>();
        if (hero) combat = hero.GetComponent<AadthiKatanaCombat>();
        var tablet = GameObject.Find("Ancient sun-marked clue tablet");
        var existing = tablet ? tablet.GetComponent<Renderer>() : null;
        Material stone = existing ? existing.sharedMaterial : MakeMaterial(new Color(.25f, .23f, .20f));
        wood = MakeMaterial(new Color(.19f, .095f, .045f));
        metal = MakeMaterial(new Color(.16f, .14f, .12f));
        // A wider and deeper chamber; keep the original doorway and clue
        // position so the existing route and interaction remain unchanged.
        Stone("North wall", new Vector3(-103.5f, 3.8f, 507.3f), new Vector3(19f, 5.6f, .4f), stone);
        Stone("South wall", new Vector3(-103.5f, 3.8f, 523.7f), new Vector3(19f, 5.6f, .4f), stone);
        Stone("Far wall", new Vector3(-94f, 3.8f, DoorZ), new Vector3(.4f, 5.6f, 16.8f), stone);
        Stone("Entrance left jamb", new Vector3(DoorX, 3.8f, 510.3f), new Vector3(.4f, 5.6f, 6.2f), stone);
        Stone("Entrance right jamb", new Vector3(DoorX, 3.8f, 520.7f), new Vector3(.4f, 5.6f, 6.2f), stone);
        Stone("Entrance lintel", new Vector3(DoorX, 5.65f, DoorZ), new Vector3(.35f, 1.9f, 3.5f), stone);
        Stone("Chamber ceiling", new Vector3(-103.5f, 6.65f, DoorZ), new Vector3(19f, .25f, 16.8f), stone);
        Stone("Chamber floor", new Vector3(-103.5f, .88f, DoorZ), new Vector3(18.8f, .24f, 16.2f), stone);
        BuildMysteryObjects(stone);
        var assembly = new GameObject("Sealed wooden door"); assembly.transform.SetParent(transform, false);
        assembly.transform.position = new Vector3(DoorX, FloorY, DoorZ); boards = assembly.transform;
        for (int i=0; i<6; i++)
        {
            var board = Cube("Door plank " + (i+1), boards, new Vector3(0, 1.75f, -1.45f+i*.58f), new Vector3(.22f, 3.5f, .60f), wood, false);
            board.transform.localRotation = Quaternion.Euler(0,0,0);
        }
        Cube("Iron lower brace", boards, new Vector3(-.13f, .75f, 0), new Vector3(.09f, .18f, 3.5f), metal, false);
        Cube("Iron upper brace", boards, new Vector3(-.13f, 2.65f, 0), new Vector3(.09f, .18f, 3.5f), metal, false);
        barrier = assembly.AddComponent<BoxCollider>();
        barrier.center = new Vector3(0, 1.8f, 0); barrier.size = new Vector3(.4f, 3.6f, 3.5f);
        // Mask the lit hall beyond the opening until the viewer is close
        // enough for the chamber lighting transition to complete. This has
        // no collider and never changes the actual breakable door.
        var darkShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!darkShader) darkShader = Shader.Find("Unlit/Color");
        if (darkShader)
        {
            entranceDarkMaterial = new Material(darkShader);
            if (entranceDarkMaterial.HasProperty("_BaseColor")) entranceDarkMaterial.SetColor("_BaseColor", new Color(.002f,.002f,.003f));
            if (entranceDarkMaterial.HasProperty("_Color")) entranceDarkMaterial.SetColor("_Color", new Color(.002f,.002f,.003f));
            var mask = Cube("Dark chamber opening", transform, new Vector3(DoorX+.26f,FloorY+1.8f,DoorZ), new Vector3(.02f,3.6f,3.5f), entranceDarkMaterial, false);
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
    void BuildMysteryObjects(Material stone)
    {
        // Objects line the walls and leave the doorway and tablet approach clear.
        for (int i=0;i<4;i++)
        {
            float x=-108f+i*3.5f;
            foreach (int side in new[]{-1,1})
            {
                float z=DoorZ+side*6.5f;
                Stone("Carved relic pedestal",new Vector3(x,1.45f,z),new Vector3(1.1f,.9f,1.1f),stone);
                var relic=GameObject.CreatePrimitive(i%2==0?PrimitiveType.Sphere:PrimitiveType.Capsule);
                relic.name="Ancient sealed relic";relic.transform.SetParent(transform,false);relic.transform.localPosition=new Vector3(x,2.15f,z);
                relic.transform.localScale=i%2==0?new Vector3(.7f,.7f,.7f):new Vector3(.5f,.55f,.5f);
                relic.GetComponent<Renderer>().sharedMaterial=metal;Destroy(relic.GetComponent<Collider>());
            }
        }
        Stone("Ancient altar",new Vector3(-96.2f,1.5f,DoorZ),new Vector3(1.3f,1f,2.8f),stone);
        glyphMaterial=MakeMaterial(new Color(.48f,.19f,.025f));
        if(glyphMaterial.HasProperty("_EmissionColor")) {glyphMaterial.EnableKeyword("_EMISSION");glyphMaterial.SetColor("_EmissionColor",new Color(.75f,.22f,.015f));}
        for(int seal=0;seal<3;seal++)
        {
            float centreZ=DoorZ+(seal-1)*2.6f;
            for(int i=0;i<12;i++) {
                float angle=i*Mathf.PI/6f;
                var ray=Cube("Ancient glowing seal",transform,new Vector3(-94.25f,3.35f+Mathf.Cos(angle)*.55f,centreZ+Mathf.Sin(angle)*.55f),new Vector3(.05f,.24f,.06f),glyphMaterial,false);
                ray.transform.localRotation=Quaternion.Euler(-i*30f,0,0);
            }
            Cube("Ancient seal heart",transform,new Vector3(-94.25f,3.35f,centreZ),new Vector3(.05f,.22f,.22f),glyphMaterial,false);
        }
        foreach(int side in new[]{-1,1})
        {
            var lightObject=new GameObject("Dim ancient chamber glow");lightObject.transform.SetParent(transform,false);
            lightObject.transform.localPosition=new Vector3(-98f,3.8f,DoorZ+side*5f);
            var light=lightObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.55f,.20f);light.intensity=1.1f;light.range=7f;light.shadows=LightShadows.None;
            chamberLights[side<0?0:1]=light;light.enabled=false;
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
        if (!hero) { Restore(); return; }
        if (!IsBroken && combat && combat.IsAttacking && combat.Progress>=.49f && combat.Swings!=lastSwing)
        {
            lastSwing=combat.Swings;
            Vector3 nearest=barrier.ClosestPoint(hero.transform.position+Vector3.up*1f);
            Vector3 delta=nearest-(hero.transform.position+Vector3.up*1f); delta.y=0;
            if(delta.magnitude<=combat.reach+.15f && Vector3.Dot(hero.transform.forward,delta.normalized)>.5f) Hit();
        }
        bool inside=hero.transform.position.x>DoorX+.3f && hero.transform.position.x< -94f && Mathf.Abs(hero.transform.position.z-DoorZ)<8.1f;
        // Start the transition outside the broken doorway, before the player
        // can see into or enter the room.
        bool darkArea=inside;
        foreach(var light in chamberLights)if(light)light.enabled=inside;
        // Restore the exterior immediately: the room's lighting must not leak
        // into the temple when the player backs out of the doorway.
        if (!darkArea && environmentSaved) Restore();
        if (darkArea && !environmentSaved) SaveEnvironment();
        if (environmentSaved)
        {
            darkness=Mathf.MoveTowards(darkness,darkArea?1f:0f,Time.deltaTime*1.8f);
            for(int i=0;i<suns.Length;i++) if(suns[i]) suns[i].intensity=sunIntensities[i]*Mathf.Lerp(1f,.015f,darkness);
            RenderSettings.ambientIntensity=ambientIntensity*Mathf.Lerp(1f,.025f,darkness);
            RenderSettings.ambientLight=Color.Lerp(ambient,new Color(.012f,.01f,.008f,1),darkness);
            RenderSettings.ambientEquatorColor=Color.Lerp(equator,Color.black,darkness);
            RenderSettings.ambientGroundColor=Color.Lerp(ground,Color.black,darkness);
            if(!darkArea && darkness<=0) Restore();
        }
        if (entranceDarkness) entranceDarkness.enabled = !IsBroken;
    }
    void SaveEnvironment()
    {
        var all=FindObjectsByType<Light>(FindObjectsSortMode.None); var list=new System.Collections.Generic.List<Light>();
        foreach(var light in all) if(light.type==LightType.Directional) list.Add(light);
        suns=list.ToArray();sunIntensities=new float[suns.Length];for(int i=0;i<suns.Length;i++)sunIntensities[i]=suns[i].intensity;
        ambient=RenderSettings.ambientLight;equator=RenderSettings.ambientEquatorColor;ground=RenderSettings.ambientGroundColor;ambientIntensity=RenderSettings.ambientIntensity;environmentSaved=true;
    }
    void Restore()
    {
        if(!environmentSaved)return;
        for(int i=0;i<suns.Length;i++)if(suns[i])suns[i].intensity=sunIntensities[i];
        RenderSettings.ambientIntensity=ambientIntensity;RenderSettings.ambientLight=ambient;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;
        darkness=0;environmentSaved=false;
    }
    void Hit()
    {
        hits++;
        if(sounds&&impact)sounds.PlayOneShot(impact,hits>=HitsNeeded?1f:.6f);
        if(hits>=HitsNeeded) { IsBroken=true;barrier.enabled=false;StartCoroutine(BreakApart()); }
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
        if(IsBroken || !hero)return;Vector3 d=hero.transform.position-new Vector3(DoorX,hero.transform.position.y,DoorZ);
        if(d.magnitude<4f)GUI.Box(new Rect(Screen.width*.5f-210,Screen.height-118,420,35),"DRAW KATANA  •  STRIKE TO BREAK THE DOOR  ("+hits+"/"+HitsNeeded+")");
    }
    void OnDisable(){Restore();}
    void OnDestroy(){Restore();if(impact)Destroy(impact);if(wood)Destroy(wood);if(metal)Destroy(metal);if(glyphMaterial)Destroy(glyphMaterial);if(entranceDarkMaterial)Destroy(entranceDarkMaterial);}
}



