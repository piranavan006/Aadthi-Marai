using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// A torch picked up outside the final chamber and carried in the free hand.
public sealed class AadthiPortableTorch : MonoBehaviour
{
    static AadthiPortableTorch instance;
    public static bool IsCarried => instance && instance.claimed && !instance.placed && !instance.placing && instance.hero && !instance.hero.IsDead;
    public static bool IsLightingChamber => instance && instance.claimed && instance.hero && !instance.hero.IsDead;
    AadthiHeroMovement hero;
    AadthiMapController map;
    Transform torch, hand, flameOuter, flameInner;
    Light flameLight;
    readonly List<Material> generatedMaterials = new List<Material>();
    Mesh flameMesh;
    bool claimed, placed, placing, heroWasBlocked;
    public bool IsPlaced => placed;
    public bool PlacementActive => placing;
    float messageUntil;
    string torchMessage="TORCH TAKEN";
    Vector3 pickupPosition, placementStart, placementTarget;
    Quaternion placementStartRotation;
    Vector3 sconceCollapseOffset;
    Quaternion sconceCollapseRotation=Quaternion.identity;
    float placementTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInstance() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= InstallInTemple;
        SceneManager.sceneLoaded += InstallInTemple;
    }

    static void InstallInTemple(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        Vector3 position = new Vector3(-118f, .875f, 514f);
        if (Physics.Raycast(new Vector3(position.x, 2.3f, position.z), Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            position.y = hit.point.y + .13f;
        PlaceOutside(position);
        if (instance && instance.gameObject.scene != scene) SceneManager.MoveGameObjectToScene(instance.gameObject, scene);
    }

    // Reinstall after Play Mode script reloads or scene restarts, without
    // creating a duplicate of an already carried torch.
    public static void EnsureInstalled()
    {
        if(instance)return;
        instance=FindAnyObjectByType<AadthiPortableTorch>();
        if(instance)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.name=="JungleSanctuary_Temple")InstallInTemple(scene,LoadSceneMode.Single);
    }
    // Called by the chamber setup once its doorway position is known.
    public static void PlaceOutside(Vector3 position)
    {
        if (!instance)
        {
            var root = new GameObject("AADTHI - portable chamber torch");
            instance = root.AddComponent<AadthiPortableTorch>();
        }
        instance.pickupPosition = position;
        if (!instance.claimed && instance.torch) instance.torch.position = position;
    }

    void OnEnable()
    {
        // Static references are cleared on a Unity script reload in Play Mode.
        instance=this;
        SceneManager.sceneLoaded-=InstallInTemple;SceneManager.sceneLoaded+=InstallInTemple;
    }
    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        map = FindAnyObjectByType<AadthiMapController>();
        BuildTorch();
    }

    void BuildTorch()
    {
        torch = new GameObject("Handheld torch").transform;
        torch.SetParent(transform, false);
        torch.position = pickupPosition;
        var wood = Material(new Color(.17f, .07f, .025f));
        var wrap = Material(new Color(.23f, .16f, .10f));
        var outer = Material(new Color(.85f, .15f, .008f), new Color(1.0f, .13f, .005f));
        var inner = Material(new Color(1f, .64f, .10f), new Color(1.6f, .55f, .03f));
        Part(PrimitiveType.Cylinder, "Wooden shaft", torch, new Vector3(0, .25f, 0), new Vector3(.055f, .38f, .055f), wood);
        Part(PrimitiveType.Cylinder, "Torch wrapping", torch, new Vector3(0, .57f, 0), new Vector3(.085f, .10f, .085f), wrap);
        flameMesh=CreateFlameMesh();
        flameOuter = Flame("Outer flame",new Vector3(0,.64f,0),new Vector3(.17f,.42f,.17f),outer);
        flameInner = Flame("Flame core",new Vector3(0,.645f,-.015f),new Vector3(.09f,.25f,.09f),inner);
        var lightObject = new GameObject("Flickering warm light");
        lightObject.transform.SetParent(torch, false);
        lightObject.transform.localPosition = new Vector3(0, .77f, 0);
        flameLight = lightObject.AddComponent<Light>();
        flameLight.type = LightType.Point;
        flameLight.color = new Color(1f, .48f, .16f);
        // The torch resting outside cannot illuminate the chamber before pickup.
        flameLight.range = 3.2f;
        flameLight.intensity = 3.4f;
        flameLight.shadows = LightShadows.Soft;
    }
    Transform Flame(string label,Vector3 position,Vector3 scale,Material material)
    {
        var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(torch,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<MeshFilter>().sharedMesh=flameMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=material;return go.transform;
    }
    static Mesh CreateFlameMesh()
    {
        const int sides=12;float[] heights={0f,.18f,.40f,.66f,1f};float[] widths={.32f,.5f,.43f,.23f,0f};
        var vertices=new Vector3[heights.Length*sides];var triangles=new int[(heights.Length-1)*sides*6];int n=0;
        for(int row=0;row<heights.Length;row++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2f/sides;vertices[row*sides+i]=new Vector3(Mathf.Cos(a)*widths[row]+heights[row]*heights[row]*.12f,heights[row],Mathf.Sin(a)*widths[row]);}
        for(int row=0;row<heights.Length-1;row++)for(int i=0;i<sides;i++){int a=row*sides+i,b=row*sides+(i+1)%sides,c=a+sides,d=b+sides;triangles[n++]=a;triangles[n++]=c;triangles[n++]=b;triangles[n++]=b;triangles[n++]=c;triangles[n++]=d;}
        var mesh=new Mesh{name="Tapered torch flame"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }

    Material Material(Color color, Color emission = default)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader);
        generatedMaterials.Add(material);
        material.color = color;
        if (emission != default)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        return material;
    }

    void OnDestroy()
    {
        if(placing && hero && !hero.IsDead)hero.UiInputBlocked=heroWasBlocked;
        foreach (var material in generatedMaterials)
            if (material) Destroy(material);
        generatedMaterials.Clear();
        if(flameMesh)Destroy(flameMesh);
        if (instance == this) instance = null;
    }

    static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider) Destroy(collider);
        return part.transform;
    }

    public bool TryClaim()
    {
        if (claimed || !hero || hero.IsDead || hero.UiInputBlocked || (map && map.IsOpen)) return false;
        if (Vector3.Distance(hero.transform.position, pickupPosition) > 2.3f) return false;
        claimed = true;
        if (flameLight) flameLight.range = 7f;
        if (hero.animator && hero.animator.isHuman) hand = hero.animator.GetBoneTransform(HumanBodyBones.LeftHand);
        messageUntil = Time.time + 3f;
        torchMessage="TORCH TAKEN";
        return true;
    }

    public bool PlaceInSconce(Vector3 shaftBase)
    {
        if (!IsCarried || !torch || placed) return false;
        placing=true;heroWasBlocked=hero.UiInputBlocked;hero.UiInputBlocked=true;
        placementTarget = shaftBase; placementTime = Time.time;
        return true;
    }
    public void SetSconceCollapse(Vector3 offset,Quaternion rotation)
    {
        if(!placed)return;
        sconceCollapseOffset=offset;sconceCollapseRotation=rotation;
    }

    void Update()
    {
        if (!hero) hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (!map) map = FindAnyObjectByType<AadthiMapController>();
        if(placing && (!hero || hero.IsDead))
        { if(hero && !hero.IsDead)hero.UiInputBlocked=heroWasBlocked;placing=false; }
#if ENABLE_INPUT_SYSTEM
        if (!claimed && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) TryClaim();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (!claimed && Input.GetKeyDown(KeyCode.K)) TryClaim();
#endif
        float flicker = Mathf.PerlinNoise(Time.time * 6.7f, 0f);
        if (flameLight) flameLight.intensity = placed ? 1.2f + flicker * .25f : claimed ? 2.5f + flicker * .6f : 2.8f + flicker * 1.1f;
        if (flameOuter){flameOuter.localScale = new Vector3(.15f+flicker*.035f,.36f+flicker*.12f,.15f+flicker*.035f);flameOuter.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*5f)*5f,0,Mathf.Sin(Time.time*6.3f)*8f);}
        if (flameInner){flameInner.localPosition = new Vector3(Mathf.Sin(Time.time*8f)*.01f,.645f,-.015f);flameInner.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*7f)*5f);}
    }

    void LateUpdate()
    {
        if (!claimed || !hero || !torch) return;
        if(placing)
        {
            float t=Time.time-placementTime;
            Vector3 face=Vector3.ProjectOnPlane(placementTarget-hero.transform.position,Vector3.up);
            if(face.sqrMagnitude>.01f)hero.transform.rotation=Quaternion.RotateTowards(hero.transform.rotation,Quaternion.LookRotation(face),300f*Time.deltaTime);
            var motor=hero.GetComponent<CharacterController>();
            if(t<.65f && face.magnitude>.9f && motor && motor.enabled)
                motor.Move(face.normalized*Mathf.Min(face.magnitude-.9f,Time.deltaTime*2.4f));
            float reach=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,1.30f,t));
            ReachForSconce(placementTarget+Vector3.up*.22f,reach);
            SetHeldTorch(reach);
            if(t>=1.55f)
            {
                if(Vector3.ProjectOnPlane(placementTarget-hero.transform.position,Vector3.up).magnitude>1.35f)
                {
                    placing=false;if(!hero.IsDead)hero.UiInputBlocked=heroWasBlocked;
                    torchMessage="MOVE CLOSER TO THE SCONCE";messageUntil=Time.time+2f;return;
                }
                placementStart=torch.position;placementStartRotation=torch.rotation;
                torch.SetParent(transform,true);placementTime=Time.time;placed=true;placing=false;
                if(flameLight){flameLight.range=5.5f;flameLight.shadows=LightShadows.None;}
                if(!hero.IsDead)hero.UiInputBlocked=heroWasBlocked;
            }
            return;
        }
        if (placed)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time-placementTime)/.5f));
            torch.SetPositionAndRotation(Vector3.Lerp(placementStart, placementTarget+sconceCollapseOffset, t), Quaternion.Slerp(placementStartRotation, sconceCollapseRotation, t));
            return;
        }
        SetHeldTorch(0f);
    }
    void SetHeldTorch(float placementBlend)
    {
        // The shaft passes through the palm, while the flame leans out and
        // forward so it does not intersect the shoulder, hat or backpack.
        Vector3 forward = Vector3.ProjectOnPlane(hero.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        Vector3 axis = Vector3.Slerp((Vector3.up - side * .58f + forward * .38f).normalized,Vector3.up,placementBlend).normalized;
        Vector3 grip = hand ? hand.position : hero.transform.position - side * .4f + Vector3.up;
        torch.rotation = Quaternion.LookRotation(Vector3.Cross(side, axis), axis);
        torch.position = grip - axis * .22f - side * .025f;
    }
    void ReachForSconce(Vector3 target,float weight)
    {
        if(!hero.animator || !hero.animator.isHuman)return;
        var upper=hero.animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var lower=hero.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var palm=hero.animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if(!upper || !lower || !palm)return;
        Vector3 shoulder=upper.position,to=target-shoulder;
        float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,palm.position);
        if(to.sqrMagnitude<.0001f || l1<.001f || l2<.001f)return;
        float d=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,l1+l2-.01f));Vector3 dir=to.normalized;
        float along=(l1*l1-l2*l2+d*d)/(2f*d),bend=Mathf.Sqrt(Mathf.Max(0f,l1*l1-along*along));
        Vector3 hint=Vector3.ProjectOnPlane(-hero.transform.up*.6f-hero.transform.right*.55f,dir).normalized;
        if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(hero.transform.forward,dir).normalized;
        Vector3 elbow=shoulder+dir*along+hint*bend,current=lower.position-shoulder;
        if(current.sqrMagnitude>.0001f)upper.rotation=Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(current,elbow-shoulder)*upper.rotation,weight);
        current=palm.position-lower.position;
        if(current.sqrMagnitude>.0001f)lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(current,shoulder+dir*d-lower.position)*lower.rotation,weight);
    }

    void OnGUI()
    {
        if (!hero || hero.IsDead || hero.UiInputBlocked || (map && map.IsOpen)) return;
        string text = !claimed && Vector3.Distance(hero.transform.position, pickupPosition) <= 2.3f
            ? "[K] TAKE TORCH" : claimed && Time.time < messageUntil ? torchMessage : null;
        if (text == null) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(Screen.width * .5f - 130, Screen.height * .75f, 260, 40), text, style);
    }
}
