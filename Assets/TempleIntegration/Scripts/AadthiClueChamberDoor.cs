using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A small, self-contained chamber around the map-marked sun inscription.
public sealed class AadthiClueChamberDoor : MonoBehaviour
{
    public static bool IsBroken { get; private set; }
    const float DoorX = -113.0f, DoorZ = 515.5f, FloorY = 1.0f;
    const float DoorWidth = 4.24f, DoorHeight = 3.74f, FarX = -91.2f, HalfDepth = 10.1f;
    const int HitsNeeded = 3;
    AadthiHeroMovement hero;
    AadthiKatanaCombat combat;
    BoxCollider barrier;
    Transform boards;
    Material wood, metal, entranceDarkMaterial, glyphMaterial, chamberStone;
    Renderer entranceDarkness;
    AudioSource sounds; AudioClip impact;
    int hits, lastSwing = -1;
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
        Material sourceStone = existing ? existing.sharedMaterial : null;
        chamberStone = sourceStone ? new Material(sourceStone) : MakeMaterial(new Color(.25f, .23f, .20f));
        chamberStone.name="Shadowed clue chamber stone";
        string tintProperty=chamberStone.HasProperty("_BaseColor") ? "_BaseColor" : chamberStone.HasProperty("_Color") ? "_Color" : null;
        if(tintProperty!=null)
        {
            Color baseColor=chamberStone.GetColor(tintProperty);
            chamberStone.SetColor(tintProperty,new Color(baseColor.r*.20f,baseColor.g*.20f,baseColor.b*.20f,baseColor.a));
        }
        if(chamberStone.HasProperty("_EmissionColor"))chamberStone.SetColor("_EmissionColor",Color.black);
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
        Stone("Chamber floor",new Vector3(centerX,.88f,DoorZ),new Vector3(length,.24f,HalfDepth*2f),stone);
        BuildMysteryObjects(stone);
        gameObject.AddComponent<AadthiClueStonePuzzle>();
        gameObject.AddComponent<AadthiCluePillarTorches>();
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
    void BuildMysteryObjects(Material stone)
    {
        // Objects line the walls and leave the doorway and tablet approach clear.
        for (int i=0;i<5;i++)
        {
            float x=-109f+i*3.8f;
            foreach (int side in new[]{-1,1})
            {
                float z=DoorZ+side*8.2f;
                Stone("Carved relic pedestal",new Vector3(x,1.45f,z),new Vector3(1.1f,.9f,1.1f),stone);
                var relic=GameObject.CreatePrimitive(i%2==0?PrimitiveType.Sphere:PrimitiveType.Capsule);
                relic.name="Ancient sealed relic";relic.transform.SetParent(transform,false);relic.transform.localPosition=new Vector3(x,2.15f,z);
                relic.transform.localScale=i%2==0?new Vector3(.7f,.7f,.7f):new Vector3(.5f,.55f,.5f);
                relic.GetComponent<Renderer>().sharedMaterial=metal;Destroy(relic.GetComponent<Collider>());
            }
        }
        Stone("Ancient altar",new Vector3(FarX-2.2f,1.5f,DoorZ),new Vector3(1.3f,1f,2.8f),stone);
        glyphMaterial=MakeMaterial(new Color(.48f,.19f,.025f));
        if(glyphMaterial.HasProperty("_EmissionColor")) {glyphMaterial.EnableKeyword("_EMISSION");glyphMaterial.SetColor("_EmissionColor",new Color(.75f,.22f,.015f));}
        for(int seal=0;seal<3;seal++)
        {
            float centreZ=DoorZ+(seal-1)*2.6f;
            for(int i=0;i<12;i++) {
                float angle=i*Mathf.PI/6f;
                var ray=Cube("Ancient glowing seal",transform,new Vector3(FarX-.25f,3.35f+Mathf.Cos(angle)*.55f,centreZ+Mathf.Sin(angle)*.55f),new Vector3(.05f,.24f,.06f),glyphMaterial,false);
                ray.transform.localRotation=Quaternion.Euler(-i*30f,0,0);
            }
            Cube("Ancient seal heart",transform,new Vector3(FarX-.25f,3.35f,centreZ),new Vector3(.05f,.22f,.22f),glyphMaterial,false);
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
        if (!IsBroken && combat && combat.IsAttacking && combat.Progress>=.49f && combat.Swings!=lastSwing)
        {
            lastSwing=combat.Swings;
            Vector3 nearest=barrier.ClosestPoint(hero.transform.position+Vector3.up*1f);
            Vector3 delta=nearest-(hero.transform.position+Vector3.up*1f); delta.y=0;
            if(delta.magnitude<=combat.reach+.15f && Vector3.Dot(hero.transform.forward,delta.normalized)>.5f) Hit();
        }
        Vector3 player=hero.transform.position;
        bool inside=player.x>DoorX+.15f && player.x<FarX && Mathf.Abs(player.z-DoorZ)<HalfDepth-.15f;
        // Never dim global scene lighting: the exterior must stay visible when
        // viewed from the chamber. Once opened, the doorway stays transparent.
        if(entranceDarkness)entranceDarkness.enabled=!IsBroken;
        if(glyphMaterial && glyphMaterial.HasProperty("_EmissionColor"))
            glyphMaterial.SetColor("_EmissionColor",inside && AadthiPortableTorch.IsLightingChamber ? new Color(.22f,.065f,.005f) : Color.black);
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
    void OnDestroy(){if(impact)Destroy(impact);if(wood)Destroy(wood);if(metal)Destroy(metal);if(glyphMaterial)Destroy(glyphMaterial);if(entranceDarkMaterial)Destroy(entranceDarkMaterial);if(chamberStone)Destroy(chamberStone);}
}



