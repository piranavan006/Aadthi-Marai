using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The clue chamber's final lock: three palm leaves and five linked rings.
[DefaultExecutionOrder(1200)]
public sealed class AadthiClueMuralPuzzle : MonoBehaviour
{
    static readonly Vector3 Mechanism = new Vector3(-104f,1.18f,515.5f);
    const float MechanismReach = 4.5f;
    static readonly Vector3[] Leaves = { new Vector3(-109.2f,1.25f,508.4f), new Vector3(-96.2f,1.28f,522.6f), new Vector3(-93.0f,1.65f,511.0f) };
    static readonly string[] Lines = { "ஓசையின் நிழல் நீண்டால் காலம் பிறக்கும்.", "உயிரின்றி நிற்கும் முதல்வன் துணையை நாடினான்.", "கண்ணுக்குப் புலப்படாததே காப்பவர் செல்வம்." };
    static readonly string[] SideClues = { "அகரத்தின் குறுகிய ஓசையை நீட்டு.", "தமிழின் முதல் மெய்யோடு இகரத்தைச் சேர்.", "ஒளிவு என்பதற்கு இணையான சொல்லை நாடு." };
    static readonly string[] Places = { "பழைய சிலையை ஆராய்", "உடைந்த மேசையை ஆராய்", "தளர்ந்த கல்லை ஆராய்" };
    static readonly string[,] Symbols = { {"ஆ","இ","ஊ","ஏ","ஓ","அ"}, {"தி","து","தே","தா","தை","தோ"}, {"ம","க","ய","வ","ந","ப"}, {"றை","லை","ரை","னை","மை","தை"}, {"●","○","◇","△","□","✕"} };
    static readonly string[,] Interpretations = { {"ஆ","இ","ஊ"}, {"த","தி","து"}, {"மரம்","மதி","மறை"} };
    static readonly int[] Scramble = {3,0,4,5,4};
    [SerializeField] int[] rings = {3,0,4,5,4};
    [SerializeField] bool ringStatePersisted;
    readonly Transform[] ringVisuals = new Transform[5];
    readonly GameObject[] leafVisuals = new GameObject[3];
    readonly List<Material> materials = new List<Material>();
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly List<Texture2D> dressingTextures = new List<Texture2D>();
    AadthiHeroMovement hero;
    AadthiCluePillarTorches torches;
    AadthiMapController map;
    Transform lid;
    Material ringMaterial, glowMaterial;
    int found,revealed,nearest=-1,wrongAttempts,interpretationStep;
    bool reaching; float reachStarted,assemblyStarted=-1f; Vector3 reachTarget;
    Texture2D[] paperTextures = new Texture2D[3];
    bool inspected,answerFound,notesOpen,mechanismOpen,previousBlock;
    string notice="";float noticeUntil,openProgress;
    int ringRevealPhase,ringRevealFrame=-100;
    float ringRevealTime,ringRevealDuration;
    [field: SerializeField] public bool Solved { get; private set; }
    public int DiscoveredCount {get {int count=0;for(int i=0;i<3;i++)if((found&(1<<i))!=0)count++;return count;}}
    public int ExhibitCount => 3;
    public bool MechanismReady => found==7 && inspected && answerFound;
    public void RestoreSolved(){found=7;inspected=answerFound=Solved=true;for(int i=0;i<5;i++)rings[i]=0;}

    // The clue sequence supplies its own clock: both animations run only
    // during their respective reveals and the puzzle state remains unchanged.
    public void SetRevealRingAnimation(int phase,float time,float duration){
        ringRevealPhase=phase;ringRevealTime=Mathf.Max(0f,time);
        ringRevealDuration=Mathf.Max(.01f,duration);ringRevealFrame=Time.frameCount;
    }
    void UpdateRevealRing(Transform ring,int i)
    {
        float progress=Mathf.Clamp01(ringRevealTime/ringRevealDuration);
        float eased=Mathf.SmoothStep(0f,1f,progress);
        float envelope=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.9f,ringRevealTime)) *
            (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(ringRevealDuration-1.5f,ringRevealDuration,ringRevealTime)));
        bool strong=ringRevealPhase==2;
        float angle=(i%2==0?1f:-1f)*360f*(strong?2+i%2:1+i%2)*eased;
        float lift=envelope*(strong?(.46f+(4-i)*.23f):(.04f+(4-i)*.018f));
        float tremor=envelope*(strong?.035f:.010f);
        Vector3 jitter=new Vector3(Mathf.Sin(ringRevealTime*17f+i*.9f)*tremor,0f,Mathf.Cos(ringRevealTime*19f+i*1.2f)*tremor);
        ring.position=Mechanism+Vector3.up*(.025f+i*.012f+lift)+jitter;
        float tilt=strong?envelope*3f:envelope*.5f;
        ring.rotation=Quaternion.Euler(Mathf.Sin(ringRevealTime*2f+i)*tilt,rings[i]*60f+angle,Mathf.Cos(ringRevealTime*2.2f+i)*tilt);
    }

    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();torches=GetComponent<AadthiCluePillarTorches>();map=FindAnyObjectByType<AadthiMapController>();
        BuildRoom();
        ringStatePersisted=true;
    }
    void OnEnable()
    {
        // Reconnect scene objects that remain alive across an Editor script reload.
        var root=transform.Find("Aadhi Marai Chakram and hidden leaves");
        if(!root)return;
        for(int i=0;i<5;i++)
        {
            ringVisuals[i]=root.Find("Linked ring "+(i+1));
            if(ringVisuals[i]&&!ringStatePersisted)
                rings[i]=Mathf.RoundToInt(ringVisuals[i].localEulerAngles.y/60f)%6;
        }
        ringStatePersisted=true;
        for(int i=0;i<3;i++)
        {
            var leaf=root.Find("Hidden torn paper "+(i+1));
            leafVisuals[i]=leaf?leaf.gameObject:null;
        }
    }
    Material Mat(Color c,bool glow=false)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        var m=new Material(shader);m.color=c;if(glow&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.55f);}materials.Add(m);return m;
    }
    Transform Part(string name,PrimitiveType type,Transform parent,Vector3 p,Vector3 scale,Material m)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.position=p;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=m;var col=go.GetComponent<Collider>();if(col)Destroy(col);return go.transform;
    }
    void BuildRoom()
    {
        var stone=Mat(new Color(.29f,.27f,.23f));var gold=Mat(new Color(.43f,.32f,.19f));var leaf=Mat(new Color(.68f,.53f,.32f));
        ringMaterial=Mat(new Color(.22f,.19f,.14f));glowMaterial=Mat(new Color(1f,.7f,.18f),true);
        var root=new GameObject("Aadhi Marai Chakram and hidden leaves").transform;root.SetParent(transform,false);
        var foundation=Part("Carved foundation",PrimitiveType.Cylinder,root,Mechanism-Vector3.up*.18f,new Vector3(5.9f,.12f,5.9f),stone);
        var circularBase=Part("Ancient circular stone base",PrimitiveType.Cylinder,root,Mechanism-Vector3.up*.08f,new Vector3(5.55f,.10f,5.55f),stone);
        // Thin cylinders cannot use their primitive capsule colliders: a mesh
        // collider matches the visible flat top and sides without a tall dome.
        foreach(var surface in new[]{foundation,circularBase}){
            var mesh=surface.GetComponent<MeshFilter>();
            if(mesh && mesh.sharedMesh)surface.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
        }
        // Keep animated feet outside the low rim, which the controller would
        // otherwise step over before the visible model reaches the wheel.
        var blocker=new GameObject("Chakram solid rim");
        blocker.transform.SetParent(root,false);blocker.transform.position=Mechanism+Vector3.up*.14f;
        blocker.transform.localScale=new Vector3(5.9f,.34f,5.9f);
        var rim=blocker.AddComponent<MeshCollider>();rim.sharedMesh=foundation.GetComponent<MeshFilter>().sharedMesh;
        for(int i=0;i<5;i++){
            var ring=new GameObject("Linked ring "+(i+1)).transform;ring.SetParent(root,false);ring.position=Mechanism+Vector3.up*(.025f+i*.012f);ringVisuals[i]=ring;
            float radius=2.45f-i*.42f;var mesh=Annulus(radius,.29f);meshes.Add(mesh);
            ring.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;ring.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ringMaterial;
            for(int k=0;k<6;k++){
                float a=k*Mathf.PI/3f;var point=ring.position+new Vector3(Mathf.Sin(a)*radius,.045f,Mathf.Cos(a)*radius);
                RingGlyph(ring,Symbols[i,k],new Vector3(Mathf.Sin(a)*radius,.065f,Mathf.Cos(a)*radius),-k*60f);
            }
        }
        for(int i=0;i<5;i++){
            float angle=(i*72f-144f)*Mathf.Deg2Rad;Vector3 at=Mechanism+new Vector3(Mathf.Sin(angle)*3.02f,.04f,Mathf.Cos(angle)*3.02f);
            var mount=Part("Chakram handle "+(i+1),PrimitiveType.Cylinder,root,at,new Vector3(.42f,.18f,.42f),stone);
            Part("Handle gold pivot",PrimitiveType.Cylinder,root,at+Vector3.up*.20f,new Vector3(.23f,.08f,.23f),gold);
            var grip=Part("Handle lever",PrimitiveType.Cube,root,at+new Vector3(Mathf.Sin(angle)*.18f,.34f,Mathf.Cos(angle)*.18f),new Vector3(.13f,.32f,.13f),gold);grip.localRotation=Quaternion.Euler(20f,0f,-20f);
            AadthiTamilGUI.WorldLabel(mount,(i+1).ToString(),new Vector3(0,.95f,0),Quaternion.Euler(90f,0f,0f),new Vector2(.72f,.72f),new Color(1f,.86f,.55f));
        }
        Part("Carved central lock",PrimitiveType.Cylinder,root,Mechanism+Vector3.up*.10f,new Vector3(.46f,.08f,.46f),gold);
        Part("Centre viewing slot",PrimitiveType.Cube,root,Mechanism+new Vector3(0,.17f,-2.85f),new Vector3(2.3f,.28f,.38f),stone);
        lid=Part("Fragment chamber lid",PrimitiveType.Cylinder,root,Mechanism+Vector3.up*.16f,new Vector3(.65f,.045f,.65f),stone);
        // The clues are placed behind a statue, beneath a broken table, and inside a loose wall stone.
        // A real carved guardian from this temple replaces the temporary
        // capsule statue; the original searchable clue stays in the same spot.
        var clueTable=Part("Broken stone table",PrimitiveType.Cube,root,new Vector3(-96.45f,1.9f,522.75f),new Vector3(1.7f,.18f,1.0f),stone);
        clueTable.gameObject.AddComponent<BoxCollider>();
        var clueLeg=Part("Broken table leg",PrimitiveType.Cube,root,new Vector3(-96.9f,1.42f,522.75f),new Vector3(.24f,.9f,.72f),stone);
        clueLeg.gameObject.AddComponent<BoxCollider>();
        var fallenTable=Part("Broken table fragment",PrimitiveType.Cube,root,new Vector3(-95.55f,1.26f,523.05f),new Vector3(.76f,.16f,.85f),stone);fallenTable.localRotation=Quaternion.Euler(0,15,27);
        var loose=Part("Loose wall stone",PrimitiveType.Cube,root,new Vector3(-92.8f,1.65f,511f),new Vector3(.36f,.55f,.8f),stone);loose.localRotation=Quaternion.Euler(0,0,8);
        BuildRoyalDressing(root,stone,gold);
        for(int i=0;i<3;i++){
            var go=new GameObject("Hidden torn paper "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.transform.position=Leaves[i];go.transform.localRotation=Quaternion.Euler(0,i*24-15,0);
            var mesh=TornMesh(i);meshes.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=leaf;leafVisuals[i]=go;go.SetActive(false);
        }
    }
    // Room dressing is a single collapsible group: it vanishes with the old
    // chamber after the relic is taken, leaving the existing escape path clear.
    void BuildRoyalDressing(Transform room,Material stone,Material bronze)
    {
        var root=new GameObject("Forgotten royal chamber furnishings").transform;root.SetParent(room,false);
        var wood=Mat(new Color(.34f,.21f,.12f));wood.name="Weathered royal timber";
        var darkWood=Mat(new Color(.20f,.12f,.075f));darkWood.name="Broken dark timber";
        var cloth=Mat(new Color(.38f,.13f,.10f));cloth.name="Faded torn royal cloth";
        var rope=Mat(new Color(.48f,.37f,.24f));rope.name="Dusty hemp rope";
        var clay=Mat(new Color(.42f,.24f,.16f));clay.name="Old clay vessels";
        var grain=WoodGrain();wood.mainTexture=grain;darkWood.mainTexture=grain;

        // The seat faces the entrance; the missing and tilted details tell the
        // room's history without touching the wheel or the three clue triggers.
        var throne=Assembly(root,"Ruined royal throne",new Vector3(-92.7f,1f,516.7f),90f);
        Box(throne,"Throne seat",new Vector3(0,.79f,0),new Vector3(1.55f,.22f,1.10f),wood);
        Box(throne,"High carved back",new Vector3(0,1.64f,.46f),new Vector3(1.5f,1.75f,.18f),darkWood);
        Box(throne,"Back inset",new Vector3(0,1.70f,.35f),new Vector3(1.02f,1.30f,.045f),cloth);
        Box(throne,"Crown rail",new Vector3(0,2.54f,.44f),new Vector3(1.75f,.15f,.25f),wood,0,0,-5);
        foreach(float side in new[]{-1f,1f}){
            Box(throne,"Carved upright",new Vector3(side*.7f,1.68f,.42f),new Vector3(.16f,1.95f,.20f),wood);
            Box(throne,"Throne leg",new Vector3(side*.62f,.39f,-.35f),new Vector3(.18f,.78f,.18f),darkWood,0,0,side*3);
            Box(throne,"Arm support",new Vector3(side*.68f,1.02f,-.33f),new Vector3(.13f,.64f,.13f),wood);
            Box(throne,"Arm rail",new Vector3(side*.68f,1.33f,0),new Vector3(.18f,.12f,.85f),wood,side*4,0,side*4);
            Box(throne,"Bronze carving",new Vector3(side*.46f,1.78f,.32f),new Vector3(.10f,.62f,.04f),bronze,0,0,side*25);
        }
        Box(throne,"Fallen crown finial",new Vector3(.98f,.13f,-.55f),new Vector3(.18f,.68f,.18f),wood,70,5,54);
        Rope(throne,"Frayed binding on throne",new[]{new Vector3(-.72f,1.20f,-.25f),new Vector3(-.76f,1.18f,.12f),new Vector3(-.70f,1.14f,.45f),new Vector3(-.50f,1.02f,.45f)},rope,.025f);

        var table=Assembly(root,"Broken royal writing table",new Vector3(-104.8f,1f,522.3f),-8f);
        var tableSolid=table.gameObject.AddComponent<BoxCollider>();tableSolid.center=new Vector3(0,.58f,0);tableSolid.size=new Vector3(2.15f,1.16f,1.05f);
        for(int i=0;i<4;i++)Box(table,"Separated old plank",new Vector3(0,1.03f,-.42f+i*.27f),new Vector3(2.15f,.13f,.24f),i==2?darkWood:wood,0,i==2?5:0,i==2?4:0);
        foreach(float x in new[]{-.87f,.87f})foreach(float z in new[]{-.36f,.36f}){
            if(x>0 && z>0)continue;
            Box(table,"Worn table leg",new Vector3(x,.49f,z),new Vector3(.15f,.94f,.15f),darkWood,0,0,x*3);
        }
        Box(table,"Broken leg on floor",new Vector3(.8f,.10f,.76f),new Vector3(.15f,.78f,.15f),wood,78,13,30);
        Box(table,"Aged writing board",new Vector3(-.25f,1.12f,.05f),new Vector3(.67f,.035f,.42f),rope,0,-12,0);
        Box(table,"Small fallen scroll",new Vector3(.48f,1.13f,-.12f),new Vector3(.43f,.055f,.13f),rope,0,18,0);
        Rope(table,"Rope around table",new[]{new Vector3(-.92f,1.12f,-.40f),new Vector3(-.94f,1.12f,.40f),new Vector3(-.94f,.91f,.43f),new Vector3(-.88f,.76f,.41f)},rope,.018f);
        Chair(root,new Vector3(-107.1f,1f,521.5f),-25f,wood,darkWood,rope);
        Chair(root,new Vector3(-102.5f,1f,522.5f),158f,wood,darkWood,rope);

        var chest=Assembly(root,"Broken royal storage chest",new Vector3(-96.5f,1f,507.1f),12f);
        Box(chest,"Chest body",new Vector3(0,.38f,0),new Vector3(1.35f,.66f,.75f),darkWood);
        Box(chest,"Chest lid",new Vector3(0,.78f,.08f),new Vector3(1.4f,.15f,.8f),wood,-12,0,-6);
        foreach(float x in new[]{-.43f,.43f})Box(chest,"Oxidised bronze band",new Vector3(x,.42f,-.39f),new Vector3(.075f,.64f,.035f),bronze);
        Box(chest,"Chest lock",new Vector3(0,.56f,-.41f),new Vector3(.17f,.19f,.04f),bronze);
        Box(chest,"Splinter on floor",new Vector3(.85f,.08f,-.35f),new Vector3(.65f,.08f,.16f),wood,0,36,7);

        // Hanging strips have uneven, torn edges and a sagging suspension rope.
        Banner(root,new Vector3(-108f,4.75f,525.28f),0,cloth,rope,bronze);
        Banner(root,new Vector3(-101f,4.75f,525.28f),0,cloth,rope,bronze);
        Banner(root,new Vector3(-107f,4.75f,505.72f),180,cloth,rope,bronze);
        Banner(root,new Vector3(-99f,4.75f,505.72f),180,cloth,rope,bronze);
        var potMesh=VesselMesh();meshes.Add(potMesh);
        foreach(var p in new[]{new Vector3(-110.1f,1.01f,522.3f),new Vector3(-109.55f,1.01f,522.0f),new Vector3(-98.2f,1.01f,507.0f),new Vector3(-94.3f,1.01f,523.9f)}){
            var pot=new GameObject("Old clay water vessel",typeof(MeshFilter),typeof(MeshRenderer));pot.transform.SetParent(root,false);pot.transform.position=p;pot.GetComponent<MeshFilter>().sharedMesh=potMesh;pot.GetComponent<MeshRenderer>().sharedMaterial=clay;
        }
        for(int i=0;i<8;i++){
            float x=-110.7f+(i%4)*4.8f;float z=i<4?506.15f:524.8f;
            var rubble=Box(root,"Scattered fallen masonry",new Vector3(x,1.08f,z),new Vector3(.32f+i%3*.09f,.14f,.24f),stone,0,i*34,8);
        }
        AddTempleAntiques(root,wood,darkWood,rope,bronze);
    }
    void AddTempleAntiques(Transform root,Material wood,Material darkWood,Material rope,Material bronze)
    {
        // Reuse the already imported temple sculptures and handmade vessels,
        // rather than substituting primitive spheres and cylinders for them.
        var guardianAsset=Resources.Load<GameObject>("RoyalRoom/Guardian");
        var altarAsset=Resources.Load<GameObject>("RoyalRoom/OfferingTable");
        var benchAsset=Resources.Load<GameObject>("RoyalRoom/StoneBench");
        var lampAsset=Resources.Load<GameObject>("RoyalRoom/BrassLamp");
        var vesselAsset=Resources.Load<GameObject>("RoyalRoom/ClayVessel");
        {
            var guardian=guardianAsset?guardianAsset.transform:null;
            PlaceAntique(root,guardian,"Aged carved royal guardian",new Vector3(-109.2f,1.0f,509.35f),0f,.49f);
            PlaceAntique(root,guardian,"Damaged chamber guardian",new Vector3(-94.6f,1.0f,522.65f),180f,.53f);
            var altar=altarAsset?altarAsset.transform:null;
            PlaceAntique(root,altar,"Abandoned vessel table",new Vector3(-109.4f,1f,522.15f),0f,.78f);
            PlaceAntique(root,altar,"Old ceremonial table",new Vector3(-101.0f,1f,523.5f),180f,.72f);
            PlaceAntique(root,altar,"Dusty offering stand",new Vector3(-105.9f,1f,507.3f),0f,.75f);
            var bench=benchAsset?benchAsset.transform:null;
            PlaceAntique(root,bench,"Worn royal rest bench",new Vector3(-99.8f,1f,507.6f),0f,.72f);
            PlaceAntique(root,bench,"Broken ceremonial bench",new Vector3(-93.6f,1f,519.5f),90f,.62f);
            var lamp=lampAsset?lampAsset.transform:null;
            PlaceAntique(root,lamp,"Unlit aged brass lamp",new Vector3(-111.0f,1f,512.1f),0f,.50f,true);
            PlaceAntique(root,lamp,"Unlit ceremonial lamp",new Vector3(-94.2f,1f,518.8f),0f,.50f,true);
            var vessel=vesselAsset?vesselAsset.transform:null;
            foreach(var p in new[]{new Vector3(-110.0f,1.0f,520.6f),new Vector3(-109.3f,1.0f,520.8f),new Vector3(-98.0f,1.0f,508.2f),new Vector3(-97.4f,1.0f,508.4f),new Vector3(-93.6f,1.0f,523.6f),new Vector3(-94.3f,1.0f,524.1f),new Vector3(-111.2f,1.0f,508.3f)})
                PlaceAntique(root,vessel,"Dusty earthen storage jar",p,18f,.85f);
        }
        // Fallen beams, tied bundles, boxes and broken shelves form several
        // clusters around the walls while leaving the middle and clues open.
        foreach(var p in new[]{new Vector3(-110.4f,1.12f,524.0f),new Vector3(-106.8f,1.12f,507.0f),new Vector3(-99.0f,1.12f,524.6f),new Vector3(-95.2f,1.12f,507.2f)}){
            var bundle=Assembly(root,"Rope-bound fallen beams",p,18f);
            for(int i=0;i<3;i++)Box(bundle,"Splintered timber",new Vector3(0,i*.13f,0),new Vector3(1.55f-i*.13f,.11f,.13f),i==1?wood:darkWood,0,i*4-4,0);
            foreach(float x in new[]{-.45f,.45f})Rope(bundle,"Old binding",new[]{new Vector3(x,-.04f,-.08f),new Vector3(x,.32f,-.08f),new Vector3(x,.32f,.08f),new Vector3(x,-.04f,.08f)},rope,.022f);
        }
        foreach(var p in new[]{new Vector3(-111.0f,1f,523.7f),new Vector3(-98.0f,1f,524.2f),new Vector3(-95.4f,1f,508.1f)}){
            var box=Assembly(root,"Weathered storage crate",p,11f);
            Box(box,"Old crate body",new Vector3(0,.31f,0),new Vector3(.73f,.62f,.62f),darkWood);
            for(int i=0;i<3;i++)Box(box,"Uneven lid board",new Vector3(0,.66f,-.22f+i*.22f),new Vector3(.77f,.08f,.19f),wood,0,i*3,0);
            foreach(float x in new[]{-.27f,.27f})Box(box,"Oxidised metal band",new Vector3(x,.32f,-.32f),new Vector3(.045f,.62f,.025f),bronze);
        }
    }
    void PlaceAntique(Transform root,Transform original,string name,Vector3 position,float yaw,float scale,bool unlit=false)
    {
        if(!original)return;
        var copy=Instantiate(original.gameObject);copy.name=name;copy.transform.SetParent(root,false);
        copy.transform.position=position;copy.transform.rotation=Quaternion.Euler(0,yaw,0);copy.transform.localScale=Vector3.one*scale;
        foreach(var col in copy.GetComponentsInChildren<Collider>(true))Destroy(col);
        foreach(var light in copy.GetComponentsInChildren<Light>(true))Destroy(light);
        if(unlit)foreach(Transform part in copy.GetComponentsInChildren<Transform>(true))if(part.name=="Small steady flame")part.gameObject.SetActive(false);
    }
    Transform Assembly(Transform parent,string name,Vector3 position,float yaw){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localRotation=Quaternion.Euler(0,yaw,0);return go.transform;}
    Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,float rx=0,float ry=0,float rz=0){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(rx,ry,rz);go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;Destroy(go.GetComponent<Collider>());return go.transform;
    }
    void Chair(Transform parent,Vector3 position,float yaw,Material wood,Material dark,Material rope){
        var c=Assembly(parent,"Weathered broken chair",position,yaw);
        var solid=c.gameObject.AddComponent<BoxCollider>();solid.center=new Vector3(0,.68f,0);solid.size=new Vector3(.87f,1.36f,.75f);
        for(int i=0;i<3;i++)Box(c,"Seat plank",new Vector3(0,.58f,-.26f+i*.26f),new Vector3(.87f,.10f,.23f),wood);
        foreach(float x in new[]{-.34f,.34f})foreach(float z in new[]{-.29f,.29f})Box(c,"Chair leg",new Vector3(x,.28f,z),new Vector3(.11f,.55f,.11f),dark,0,0,x*8);
        foreach(float x in new[]{-.35f,.35f})Box(c,"Chair back post",new Vector3(x,1.0f,.30f),new Vector3(.11f,.94f,.11f),wood,-8);
        Box(c,"Chair back rail",new Vector3(0,1.33f,.36f),new Vector3(.8f,.14f,.11f),wood,-8,0,5);
        Box(c,"Damaged back slat",new Vector3(-.12f,1.05f,.33f),new Vector3(.13f,.50f,.08f),dark,-8,0,-18);
        Rope(c,"Chair rope",new[]{new Vector3(-.41f,.75f,.28f),new Vector3(.37f,.75f,.28f),new Vector3(.42f,.60f,.25f)},rope,.015f);
    }
    void Rope(Transform parent,string name,Vector3[] points,Material material,float width){
        var line=new GameObject(name).AddComponent<LineRenderer>();line.transform.SetParent(parent,false);line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);line.startWidth=line.endWidth=width;line.numCapVertices=3;line.sharedMaterial=material;
    }
    void Banner(Transform parent,Vector3 position,float yaw,Material cloth,Material rope,Material bronze){
        var banner=Assembly(parent,"Torn royal wall hanging",position,yaw);
        Box(banner,"Old hanging rod",new Vector3(0,0,0),new Vector3(1.75f,.075f,.09f),bronze);
        Rope(banner,"Sagging banner cord",new[]{new Vector3(-.88f,.20f,.01f),new Vector3(-.35f,-.07f,.01f),new Vector3(.35f,-.07f,.01f),new Vector3(.88f,.20f,.01f)},rope,.025f);
        for(int i=0;i<3;i++){
            float x=-.67f+i*.45f;float bottom=1.4f+(i==1?.38f:0f);var mesh=new Mesh{name="Ragged banner strip"};
            mesh.vertices=new[]{new Vector3(x, -.06f,-.03f),new Vector3(x+.39f,-.06f,-.03f),new Vector3(x+.36f,-bottom+.13f,-.07f),new Vector3(x+.21f,-bottom,-.10f),new Vector3(x+.09f,-bottom+.30f,-.08f),new Vector3(x,-bottom+.06f,-.04f)};
            mesh.uv=new[]{new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),new Vector2(.55f,0),new Vector2(.25f,.15f),new Vector2(0,0)};
            mesh.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5,2,1,0,3,2,0,4,3,0,5,4,0};mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var part=new GameObject("Frayed hanging cloth",typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(banner,false);part.GetComponent<MeshFilter>().sharedMesh=mesh;part.GetComponent<MeshRenderer>().sharedMaterial=cloth;
        }
        Box(banner,"Faded royal diamond",new Vector3(0,-.48f,-.10f),new Vector3(.24f,.24f,.025f),bronze,0,0,45);
    }
    Texture2D WoodGrain(){
        const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGB24,true){name="Procedural aged wood grain",wrapMode=TextureWrapMode.Repeat};
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float grain=Mathf.PerlinNoise(x*.11f,y*.018f);float scratch=Mathf.PerlinNoise(x*.42f,y*.035f);float v=Mathf.Clamp01(.47f+grain*.45f+(scratch-.5f)*.17f);tex.SetPixel(x,y,new Color(v,v*.91f,v*.80f));}tex.Apply();dressingTextures.Add(tex);return tex;
    }
    Mesh VesselMesh(){
        const int segments=20;float[] ys={0f,.06f,.18f,.42f,.57f,.68f,.71f};float[] radii={.13f,.22f,.27f,.29f,.20f,.12f,.16f};var v=new Vector3[segments*ys.Length];var uv=new Vector2[v.Length];var tris=new List<int>();
        for(int y=0;y<ys.Length;y++)for(int i=0;i<segments;i++){float a=i*Mathf.PI*2f/segments;int n=y*segments+i;v[n]=new Vector3(Mathf.Sin(a)*radii[y],ys[y],Mathf.Cos(a)*radii[y]);uv[n]=new Vector2(i/(float)segments,y/(float)(ys.Length-1));if(y==ys.Length-1)continue;int next=y*segments+(i+1)%segments;tris.Add(n);tris.Add(next);tris.Add(n+segments);tris.Add(next);tris.Add(next+segments);tris.Add(n+segments);}
        var mesh=new Mesh{name="Hand-shaped clay vessel"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    void RingGlyph(Transform ring,string value,Vector3 position,float angle)
    {
        var tex=AadthiTamilGUI.Texture(value,160,160,125);if(!tex)return;
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Tamil carved ring glyph";go.transform.SetParent(ring,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(90f,0f,angle);go.transform.localScale=new Vector3(.31f,.31f,1f);
        var col=go.GetComponent<Collider>();if(col)Destroy(col);
        var shader=Shader.Find("Sprites/Default");if(!shader){Destroy(go);return;}
        var mat=new Material(shader){mainTexture=tex,color=new Color(.60f,.49f,.32f,1f)};materials.Add(mat);go.GetComponent<Renderer>().sharedMaterial=mat;
    }
    Mesh TornMesh(int i)
    {
        var m=new Mesh{name="Irregular torn manuscript"};
        m.vertices=new[]{new Vector3(-.31f,0,-.15f),new Vector3(-.12f,0,-.12f),new Vector3(.03f,0,-.17f),new Vector3(.30f,0,-.12f),new Vector3(.27f,0,.13f),new Vector3(.08f,0,.17f),new Vector3(-.10f,0,.12f),new Vector3(-.29f,0,.16f)};
        m.triangles=new[]{0,2,1,0,3,2,0,4,3,0,5,4,0,6,5,0,7,6};m.RecalculateNormals();return m;
    }
    Mesh Annulus(float radius,float width)
    {
        const int segments=64;var v=new Vector3[(segments+1)*2];var uv=new Vector2[v.Length];var tri=new int[segments*6];
        for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));v[i*2]=d*(radius-width*.5f);v[i*2+1]=d*(radius+width*.5f);uv[i*2]=new Vector2(i/8f,0);uv[i*2+1]=new Vector2(i/8f,1);if(i==segments)continue;int t=i*6,n=i*2;tri[t]=n;tri[t+1]=n+1;tri[t+2]=n+2;tri[t+3]=n+1;tri[t+4]=n+3;tri[t+5]=n+2;}
        var mesh=new Mesh{name="Chakram ring"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public bool CollectFragment(int index){if(index<0||index>=3||Solved||(found&(1<<index))!=0)return false;found|=1<<index;return true;}
    public bool InspectPoem(){if(found!=7)return false;inspected=true;return true;}
    public bool ChooseInterpretation(int choice){
        if(found!=7||!inspected||answerFound||choice!=interpretationStep)return false;
        interpretationStep++;if(interpretationStep==3)answerFound=true;return true;
    }
    public bool TurnHandle(int handle){
        if(!MechanismReady||Solved||handle<0||handle>=5)return false;
        if(handle<4){rings[handle]=(rings[handle]+1)%6;rings[handle+1]=(rings[handle+1]+1)%6;}
        else {rings[0]=(rings[0]+5)%6;rings[4]=(rings[4]+1)%6;}
        if(hero){BeginReach(hero.transform.position+(Mechanism-hero.transform.position).normalized*.75f+Vector3.up*.8f);AadthiEncounterAudio.Play(hero.transform.position,AadthiEncounterAudio.Cue.StoneTurn,.65f);}return true;
    }
    public bool TryUnlock(){
        if(!MechanismReady||Solved)return false;
        for(int i=0;i<5;i++)if(rings[i]!=0){wrongAttempts++;if(wrongAttempts>=3){for(int j=0;j<5;j++)rings[j]=Scramble[j];wrongAttempts=0;Say("மூன்று முயற்சிகள் முடிந்தன. சக்கரம் மீண்டும் அமைக்கப்பட்டது; ஓலைகள் உங்களிடமே உள்ளன.");}else Say("குறிகள் பொருந்தவில்லை. முயற்சி "+wrongAttempts+" / 3.");return false;}
        Solved=true;ClosePanels();Say("மறையை அறிந்தாய்; முழு மரபை அல்ல.");
        if(hero){AadthiEncounterAudio.Play(hero.transform.position,AadthiEncounterAudio.Cue.StoneBridge,1f);var cp=hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();if(cp)cp.MarkPuzzleSolved();}return true;
    }
    void Say(string text){notice=text;noticeUntil=Time.unscaledTime+5f;}
    void OpenPanel(bool notes){previousBlock=hero.UiInputBlocked;hero.UiInputBlocked=true;notesOpen=notes;mechanismOpen=!notes;if(notes&&found==7&&assemblyStarted<0)assemblyStarted=Time.unscaledTime;}
    void ClosePanels(){notesOpen=mechanismOpen=false;if(hero&&!hero.IsDead)hero.UiInputBlocked=previousBlock;}
    void OnDisable(){if(notesOpen||mechanismOpen)ClosePanels();}
    void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);foreach(var m in meshes)if(m)Destroy(m);foreach(var t in paperTextures)if(t)Destroy(t);foreach(var t in dressingTextures)if(t)Destroy(t);}
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        for(int i=0;i<3;i++)if(leafVisuals[i])leafVisuals[i].SetActive((revealed&(1<<i))!=0 && (found&(1<<i))==0);
        bool revealActive=ringRevealPhase>0 && Time.frameCount-ringRevealFrame<=1 && ringRevealTime<ringRevealDuration;
        for(int i=0;i<5;i++)if(ringVisuals[i]){
            if(revealActive)UpdateRevealRing(ringVisuals[i],i);
            else {
                ringVisuals[i].position=Mechanism+Vector3.up*(.025f+i*.012f);
                ringVisuals[i].localRotation=Quaternion.Slerp(ringVisuals[i].localRotation,Quaternion.Euler(0,rings[i]*60f,0),Time.deltaTime*6f);
            }
            var r=ringVisuals[i].GetComponent<Renderer>();if(r)r.sharedMaterial=Solved?glowMaterial:ringMaterial;
        }
        if(lid&&Solved){openProgress=Mathf.MoveTowards(openProgress,1f,Time.deltaTime*.4f);lid.position=Mechanism+Vector3.up*(.16f-openProgress*.65f);}
        if(!hero)return;var k=Keyboard.current;if(k==null)return;
        if(notesOpen){
            if(found==7&&!answerFound){if(k.digit1Key.wasPressedThisFrame||k.digit2Key.wasPressedThisFrame||k.digit3Key.wasPressedThisFrame){int c=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:2;if(ChooseInterpretation(c))Say(answerFound?"மறைச்சொல்லைக் கண்டுபிடித்தீர்கள். சக்கரத்தை அமைக்கவும்.":"குறிப்பு பொருந்தியது. அடுத்த கூறைத் தேர்ந்தெடுக்கவும்.");else Say("இந்தக் கூறு குறிப்புடன் பொருந்தவில்லை.");}}
            if(k.hKey.wasPressedThisFrame||k.fKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)ClosePanels();return;
        }
        if(mechanismOpen){
            if(k.digit1Key.wasPressedThisFrame)TurnHandle(0);if(k.digit2Key.wasPressedThisFrame)TurnHandle(1);if(k.digit3Key.wasPressedThisFrame)TurnHandle(2);if(k.digit4Key.wasPressedThisFrame)TurnHandle(3);if(k.digit5Key.wasPressedThisFrame)TurnHandle(4);
            if(k.fKey.wasPressedThisFrame)TryUnlock();else if(k.escapeKey.wasPressedThisFrame)ClosePanels();return;
        }
        if(hero.IsDead||hero.UiInputBlocked||reaching||(map&&map.IsOpen)||!AadthiClueChamberDoor.IsBroken||!torches||!torches.FullyLit)return;
        var pos=hero.transform.position;if(pos.x< -113f||pos.x> -91.2f||Mathf.Abs(pos.z-515.5f)>10.1f)return;
        if(k.hKey.wasPressedThisFrame){if(found==7)InspectPoem();OpenPanel(true);return;}
        nearest=-1;float best=2.0f*2.0f;for(int i=0;i<3;i++){if((found&(1<<i))!=0)continue;var d=pos-Leaves[i];d.y=0;if(d.sqrMagnitude<best){best=d.sqrMagnitude;nearest=i;}}
        if(k.fKey.wasPressedThisFrame&&nearest>=0){int i=nearest;if((revealed&(1<<i))==0){revealed|=1<<i;Say("கிழிந்த ஓலை கிடைத்தது. [F] அழுத்தி எடுங்கள்.");}else StartCoroutine(PickUp(i));return;}
        var delta=pos-Mechanism;delta.y=0;if(k.fKey.wasPressedThisFrame&&delta.sqrMagnitude<MechanismReach*MechanismReach&&!Solved){if(MechanismReady)OpenPanel(false);else Say("மூன்று ஓலைகளையும் தேடுங்கள்; [H] அழுத்தி கவிதையையும் மறைச்சொல்லையும் ஆராயுங்கள்.");}
    }
    Texture2D CreatePaper(int part)
    {
        const int w=512,h=96;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var pixels=new Color[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int edge=(int)(4+3*Mathf.Sin(x*.11f)+2*Mathf.Sin(x*.37f));
            bool inside=y>=edge && y<h-edge && x>=3 && x<w-3;
            float age=.90f+.06f*Mathf.Sin(x*.07f+y*.11f)+.035f*Mathf.Sin(x*.31f-y*.19f);
            pixels[y*w+x]=inside?new Color(.48f*age,.35f*age,.21f*age,.96f):Color.clear;
        }t.SetPixels(pixels);t.Apply();return t;
    }
    void BeginReach(Vector3 target){reachTarget=target;reachStarted=Time.time;}
    IEnumerator PickUp(int index)
    {
        reaching=true;bool was=hero.UiInputBlocked;hero.UiInputBlocked=true;BeginReach(Leaves[index]);
        yield return new WaitForSeconds(.42f);
        if(CollectFragment(index)){Say(Lines[index]+"\n"+SideClues[index]);AadthiEncounterAudio.Play(hero.transform.position,AadthiEncounterAudio.Cue.StoneTurn,.25f);}
        yield return new WaitForSeconds(.35f);if(hero&&!hero.IsDead)hero.UiInputBlocked=was;reaching=false;
    }
    void LateUpdate()
    {
        if(!hero||!hero.animator||!hero.animator.isHuman||!hero.animator.enabled)return;
        float t=Time.time-reachStarted;if(t<0||t>.8f||reachStarted<=0)return;
        float weight=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.8f))*.8f;
        var upper=hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=hero.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
        if(!upper||!lower||!hand)return;
        Vector3 target=Vector3.Lerp(hand.position,reachTarget,weight);
        Vector3 a=hand.position-upper.position,b=target-upper.position;if(a.sqrMagnitude>.001f&&b.sqrMagnitude>.001f)upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(a,b),weight)*upper.rotation;
        a=hand.position-lower.position;b=target-lower.position;if(a.sqrMagnitude>.001f&&b.sqrMagnitude>.001f)lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(a,b),weight*.65f)*lower.rotation;
    }
    void OnGUI()
    {
        if(!hero || hero.IsDead)return;
        if(notesOpen||mechanismOpen){
            float w=Mathf.Min(880f,Screen.width-40f),h=Mathf.Min(610f,Screen.height-40f),x=(Screen.width-w)*.5f,y=(Screen.height-h)*.5f;GUI.Box(new Rect(x,y,w,h),"");
            if(notesOpen){
                AadthiTamilGUI.Label(new Rect(x+20,y+15,w-40,38),"ஓலைத் துண்டுகள்  "+DiscoveredCount+" / 3",21);
                for(int i=0;i<3;i++){
                    float u=found==7&&assemblyStarted>=0?Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.8f,Time.unscaledTime-assemblyStarted)):0;
                    float offset=found==7?(1-u)*(i==0?-95f:i==1?85f:-55f):0;
                    var rect=new Rect(x+38+offset,y+65+i*85,w-76,85);
                    if((found&(1<<i))!=0){if(!paperTextures[i])paperTextures[i]=CreatePaper(i);GUI.DrawTexture(rect,paperTextures[i]);}
                    AadthiTamilGUI.Label(new Rect(rect.x+15,rect.y+3,rect.width-30,75),(found&(1<<i))!=0?Lines[i]+"\n"+SideClues[i]:"இந்த ஓலை இன்னும் கிடைக்கவில்லை.",18,false);
                }
                if(found==7){AadthiTamilGUI.Label(new Rect(x+35,y+325,w-70,42),"ஓசை, மெய், பொருள் — மூன்றையும் இணை.",20);
                    AadthiTamilGUI.Label(new Rect(x+35,y+370,w-70,90),answerFound?"மறைச்சொல் கண்டுபிடிக்கப்பட்டது: ஆதி மறை. சக்கரத்தை அணுகவும்.":"குறிப்பு "+(interpretationStep+1)+"-க்கு ஏற்ற கூறைத் தேர்ந்தெடு:\n[1] "+Interpretations[interpretationStep,0]+"     [2] "+Interpretations[interpretationStep,1]+"     [3] "+Interpretations[interpretationStep,2],18);}
                AadthiTamilGUI.Label(new Rect(x+25,y+h-45,w-50,30),"[H] / [F] / [ESC] மூடு",16);
            }else{
                AadthiTamilGUI.Label(new Rect(x+20,y+15,w-40,38),"ஆதி மறைச்சக்கரம்",22);
                AadthiTamilGUI.Label(new Rect(x+25,y+62,w-50,48),"மறைச்சொல்லைச் சாளரங்களில் அமைத்து இறுதிப் பூட்டை நிரப்பவும்.",18);
                for(int i=0;i<5;i++)AadthiTamilGUI.Label(new Rect(x+45+i*(w-90)/5f,y+135,(w-90)/5f,60),(i+1)+"\n"+Symbols[i,rings[i]],21);
                AadthiTamilGUI.Label(new Rect(x+35,y+230,w-70,160),"[1] வளையம் 1 + 2     [2] வளையம் 2 + 3\n[3] வளையம் 3 + 4     [4] வளையம் 4 + 5\n[5] வளையம் 1 பின்னோக்கி + 5 முன்னோக்கி\nஇறுதிப் பூட்டுக்கு நிரம்பிய வட்டத்தை அமைக்கவும்.",18,false);
                AadthiTamilGUI.Label(new Rect(x+30,y+h-55,w-60,38),"[F] சரிபார்     [ESC] வெளியேறு",17);
            }
        } else if(!Solved&&torches&&torches.FullyLit&&AadthiClueChamberDoor.IsBroken&&!hero.UiInputBlocked&&(!map||!map.IsOpen)){
            var p=hero.transform.position;if(p.x>=-113f&&p.x<=-91.2f&&Mathf.Abs(p.z-515.5f)<=10.1f){
                AadthiTamilGUI.Box(new Rect(Screen.width*.5f-280,45,560,42),found!=7?"ஓலைத் துண்டுகளைத் தேடுங்கள்  "+DiscoveredCount+" / 3  |  [H] குறிப்புகள்":!answerFound?"[H] கவிதையை இணைத்து மறைச்சொல்லைக் கண்டுபிடி":"சக்கரத்தை அமைக்கவும்  |  [H] குறிப்புகள்",16);
                if(nearest>=0)AadthiTamilGUI.Box(new Rect(Screen.width*.5f-260,Screen.height*.77f,520,42),((revealed&(1<<nearest))==0?"[F] "+Places[nearest]:"[F] கிழிந்த ஓலையை எடு"),16);
                else {var d=p-Mechanism;d.y=0;if(d.sqrMagnitude<MechanismReach*MechanismReach)AadthiTamilGUI.Box(new Rect(Screen.width*.5f-260,Screen.height*.77f,520,42),MechanismReady?"[F] ஆதி மறைச்சக்கரத்தை இயக்கு":"சக்கரம் பூட்டப்பட்டுள்ளது • ஓலைகளை ஆராயுங்கள்",16);}
            }
        }
        if(Time.unscaledTime<noticeUntil)AadthiTamilGUI.Box(new Rect(Screen.width*.5f-330,Screen.height*.16f,660,68),notice,17);
    }
}
