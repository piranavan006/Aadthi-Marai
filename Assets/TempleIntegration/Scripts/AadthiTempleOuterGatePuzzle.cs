using UnityEngine;
using UnityEngine.InputSystem;

// Three Tamil dynastic emblems unlock the first gate after the zipline.
// Keep the original component and Solved interface for existing checkpoints.
public sealed class AadthiTempleOuterGatePuzzle : MonoBehaviour
{
    AadthiTempleDoor door;
    AadthiHeroMovement hero;
    GameObject assembly;
    readonly Transform[] pillars = new Transform[3];
    readonly GameObject[,] symbols = new GameObject[3, 3];
    readonly Material[] materials = new Material[3];
    [SerializeField] int[] choices = { 1, 2, 0 };
    [SerializeField] bool choicesStatePersisted;
    static readonly string[] kingdoms = { "சோழர்", "பாண்டியர்", "சேரர்" };
    static readonly string[] emblems = { "புலி", "மீன்", "வில்" };
    Vector3 outside, right, tabletPosition;
    string feedback;
    float feedbackUntil, clueUntil;
    bool stoneCollisionReady;
    [field: SerializeField] public bool Solved { get; private set; }
    public bool IsOpen => false;

    void Awake() { door = GetComponent<AadthiTempleDoor>(); }
    void OnEnable()
    {
        // Puzzle objects stay in the scene when the Editor reloads scripts.
        if (!assembly) assembly = GameObject.Find("Outer gate - three Tamil kingdoms puzzle");
        if (!assembly) return;
        for (int i=0;i<3;i++)
        {
            pillars[i]=assembly.transform.Find("Kingdom emblem pillar " + (i+1));
            if (!pillars[i]) continue;
            for (int j=0;j<3;j++)
            {
                var symbol=pillars[i].Find("Emblem " + emblems[j]);
                symbols[i,j]=symbol ? symbol.gameObject : null;
                if (!choicesStatePersisted && symbol && symbol.gameObject.activeSelf) choices[i]=j;
            }
        }
        var tablet=assembly.transform.Find("Muvendar clue inscription");
        if (tablet) tabletPosition=tablet.position;
        choicesStatePersisted=true;
    }
    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        BuildPuzzle();
        choicesStatePersisted=true;
        EnsureStoneCollision();
        if (Solved) SetSolvedVisuals();
    }
    public void RestoreSolved()
    {
        Solved = true;
        if (!door) door = GetComponent<AadthiTempleDoor>();
        if (door) door.OpenForMission();
        SetSolvedVisuals();
    }
    public void Open()
    {
        if (Solved || !hero || hero.IsDead || hero.UiInputBlocked) return;
        if (!TryInteract()) clueUntil = Time.unscaledTime + 8f;
    }
    void Update()
    {
        if (!hero) hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (assembly && !stoneCollisionReady) EnsureStoneCollision();
        if (!hero || !assembly || Solved || hero.IsDead || hero.UiInputBlocked || AadthiGameSettings.MenuVisible || Time.timeScale <= 0f) return;
        if (Cursor.lockState != CursorLockMode.Locked || Keyboard.current?.fKey.wasPressedThisFrame != true || (door && door.CanInteract())) return;
        if (!TryInteract() && Near(tabletPosition, 2.3f)) clueUntil = Time.unscaledTime + 8f;
    }
    bool TryInteract()
    {
        int closest = -1; float distance = 1.65f;
        for (int i = 0; i < pillars.Length; i++)
        {
            if (!pillars[i] || Mathf.Abs(hero.transform.position.y - pillars[i].position.y) > 2.4f) continue;
            float d = Vector3.ProjectOnPlane(hero.transform.position - pillars[i].position, Vector3.up).magnitude;
            if (d < distance) { distance = d; closest = i; }
        }
        if (closest < 0)
        {
            if (Near(tabletPosition, 2.3f)) { clueUntil = Time.unscaledTime + 8f; return true; }
            return false;
        }
        choices[closest] = (choices[closest] + 1) % emblems.Length;
        UpdateSymbols();
        AadthiEncounterAudio.Play(pillars[closest].position, AadthiEncounterAudio.Cue.StoneTurn, .65f);
        Show(kingdoms[closest] + " சின்னம்: " + emblems[choices[closest]], 2f);
        if (choices[0] == 0 && choices[1] == 1 && choices[2] == 2) Complete();
        return true;
    }
    void Complete()
    {
        if (Solved) return;
        Solved = true; SetSolvedVisuals();
        if (door && !AadthiGateOpeningCinematic.TryPlay(door, hero)) door.OpenForMission();
        var checkpoint = hero ? hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>() : null;
        if (checkpoint) checkpoint.MarkPuzzleSolved();
        Show("மூவேந்தர் சின்னங்கள் பொருந்தின. கதவு திறக்கிறது!", 6f);
    }
    void SetSolvedVisuals()
    {
        for (int i = 0; i < choices.Length; i++) choices[i] = i;
        UpdateSymbols();
    }
    void UpdateSymbols()
    {
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            if (symbols[i,j]) symbols[i,j].SetActive(choices[i] == j);
    }
    void Show(string value, float seconds) { feedback = value; feedbackUntil = Time.unscaledTime + seconds; }
    bool Near(Vector3 p, float range)
    {
        return hero && Mathf.Abs(hero.transform.position.y - p.y) < 2.4f && Vector3.ProjectOnPlane(hero.transform.position - p, Vector3.up).sqrMagnitude < range * range;
    }
    void BuildPuzzle()
    {
        if (!door || assembly) return;
        assembly = new GameObject("Outer gate - three Tamil kingdoms puzzle");
        right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 landing = new Vector3(-260f, transform.position.y, 190f);
        outside = forward * (Vector3.Dot(landing - transform.position, forward) < 0f ? -1f : 1f);
        materials[0] = Mat("Ancient gate dark stone", new Color(.24f,.23f,.20f));
        materials[1] = Mat("Ancient gate bronze", new Color(.59f,.37f,.13f));
        materials[2] = Mat("Ancient gate inscription", new Color(.08f,.075f,.06f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 position = Floor(transform.position + right * ((i - 1) * 2.25f) + outside * 5.2f);
            var root = new GameObject("Kingdom emblem pillar " + (i+1)).transform;
            root.SetParent(assembly.transform, false); root.SetPositionAndRotation(position, Quaternion.LookRotation(outside, Vector3.up));
            pillars[i] = root;
            Piece(root,PrimitiveType.Cube,"Carved pillar base",new Vector3(0,.15f,0),new Vector3(1.05f,.30f,.85f),materials[0],true);
            Piece(root,PrimitiveType.Cube,"Carved pillar",new Vector3(0,.65f,0),new Vector3(.82f,.85f,.65f),materials[0],true);
            Piece(root,PrimitiveType.Cube,"Bronze emblem panel",new Vector3(0,1.20f,.34f),new Vector3(.92f,.75f,.09f),materials[1]);
            Piece(root,PrimitiveType.Cube,"Dark emblem inset",new Vector3(0,1.20f,.395f),new Vector3(.77f,.60f,.025f),materials[2]);
            AadthiTamilGUI.WorldLabel(root,kingdoms[i],new Vector3(0,.54f,.34f),Quaternion.identity,new Vector2(.75f,.22f),new Color(1f,.8f,.44f));
            for (int j=0;j<3;j++)
            {
                var label = new GameObject("Emblem " + emblems[j]); label.transform.SetParent(root,false);
                AadthiTamilGUI.WorldLabel(label.transform,emblems[j],new Vector3(0,1.2f,.42f),Quaternion.identity,new Vector2(.68f,.36f),new Color(1f,.83f,.48f));
                symbols[i,j]=label;
            }
        }
        tabletPosition = Floor(transform.position + right * 4.25f + outside * 5.2f);
        var tablet = new GameObject("Muvendar clue inscription").transform;
        tablet.SetParent(assembly.transform,false);tablet.SetPositionAndRotation(tabletPosition,Quaternion.LookRotation(outside,Vector3.up));
        Piece(tablet,PrimitiveType.Cube,"Inscribed stone tablet",new Vector3(0,.65f,0),new Vector3(1.35f,1.3f,.32f),materials[0],true);
        AadthiTamilGUI.WorldLabel(tablet,"மூவேந்தர்",new Vector3(0,1.05f,.18f),Quaternion.identity,new Vector2(1.1f,.23f),new Color(1f,.8f,.44f));
        AadthiTamilGUI.WorldLabel(tablet,"புலி  •  மீன்  •  வில்",new Vector3(0,.70f,.18f),Quaternion.identity,new Vector2(1.15f,.22f),new Color(1f,.8f,.44f));
        UpdateSymbols();
    }
    Vector3 Floor(Vector3 p)
    {
        float best=3f,height=p.y;
        foreach(var hit in Physics.RaycastAll(p+Vector3.up*5f,Vector3.down,10f,~0,QueryTriggerInteraction.Ignore))
            if(hit.collider && !hit.collider.transform.IsChildOf(transform) && (!assembly || !hit.collider.transform.IsChildOf(assembly.transform)) && (!hero || !hit.collider.transform.IsChildOf(hero.transform)) && hit.normal.y>.6f)
            { float d=Mathf.Abs(hit.point.y-p.y);if(d<best){best=d;height=hit.point.y;} }
        p.y=height;return p;
    }
    static Material Mat(string name, Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        return shader ? new Material(shader){name=name,color=color} : null;
    }
    static void Piece(Transform parent,PrimitiveType type,string name,Vector3 p,Vector3 scale,Material material,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=p;obj.transform.localScale=scale;
        if(material)obj.GetComponent<Renderer>().sharedMaterial=material;
        var c=obj.GetComponent<Collider>();if(c && !solid){c.enabled=false;Destroy(c);}
    }
    void EnsureStoneCollision()
    {
        if (!assembly) return;
        foreach (var part in assembly.GetComponentsInChildren<Transform>(true))
        {
            if (part.name != "Carved pillar base" && part.name != "Carved pillar" && part.name != "Inscribed stone tablet") continue;
            var box = part.GetComponent<BoxCollider>();
            if (!box) box = part.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.enabled = true;
        }
        stoneCollisionReady = true;
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead || hero.UiInputBlocked || AadthiGameSettings.MenuVisible) return;
        float width=Mathf.Min(840f,Screen.width-30f);
        if (Time.unscaledTime<clueUntil && !Solved)
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.16f,width,80f),"கல்வெட்டு: சோழர் புலி • பாண்டியர் மீன் • சேரர் வில்\nஒவ்வொரு தூணிலும் சரியான சின்னத்தைப் பொருத்துங்கள்.",17);
        if (Time.unscaledTime<feedbackUntil && !string.IsNullOrEmpty(feedback))
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-170f,width,44f),feedback,17);
        if (Solved) return;
        string prompt=null;
        for(int i=0;i<3;i++)if(pillars[i] && Near(pillars[i].position,1.65f)){prompt="[F] "+kingdoms[i]+" சின்னத்தை மாற்றவும்: "+emblems[choices[i]];break;}
        if(prompt==null && Near(tabletPosition,2.3f))prompt="[F] மூவேந்தர் கல்வெட்டைப் படிக்கவும்";
        if(prompt!=null)AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-110f,width,44f),prompt,17);
    }
    void OnDestroy()
    {
        if(assembly)
        {
            foreach(var renderer in assembly.GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.name=="Tamil puzzle label" && renderer.sharedMaterial)Destroy(renderer.sharedMaterial);
            Destroy(assembly);
        }
        foreach(var material in materials)if(material)Destroy(material);
    }
}
