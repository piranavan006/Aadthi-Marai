using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// One instance is attached to the hero when a bear drops a medkit.
public sealed class AadthiMedkit : MonoBehaviour
{
    public const int MaximumCount=3;
    public int Count { get; private set; }
    public bool HasBridgeClue { get; private set; }
    JungleHealth health;
    AadthiHeroMovement hero;
    string message;
    float messageUntil;
    float clueUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterStartingMedkit()
    {
        SceneManager.sceneLoaded -= AddStartingMedkit;
        SceneManager.sceneLoaded += AddStartingMedkit;
    }
    static void AddStartingMedkit(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        var player=FindAnyObjectByType<AadthiHeroMovement>();
        if(player && !player.GetComponent<AadthiMedkit>())player.gameObject.AddComponent<AadthiMedkit>();
    }
    void Awake()
    {
        Count=1;
        health = GetComponent<JungleHealth>();
        hero = GetComponent<AadthiHeroMovement>();
    }

    public void RestoreCheckpoint(int count,bool hasBridgeClue)
    {
        Count=Mathf.Clamp(count,0,MaximumCount);HasBridgeClue=hasBridgeClue;
    }
    public static AadthiMedkitPickup DropFromBear(Transform bear, AadthiHeroMovement player)
        => DropFromEncounter(bear, player);

    public static AadthiMedkitPickup DropFromEncounter(Transform source, AadthiHeroMovement player)
    {
        if (!source || !player || !player.GetComponent<JungleHealth>()) return null;
        var inventory = player.GetComponent<AadthiMedkit>();
        if (!inventory) inventory = player.gameObject.AddComponent<AadthiMedkit>();
        var drop = new GameObject("Encounter supplies and bridge clue").AddComponent<AadthiMedkitPickup>();
        drop.Initialize(source, inventory);
        return drop;
    }

    public void Collect()
    {
        bool firstClue=!HasBridgeClue;
        int gained=Mathf.Min(2,MaximumCount-Count);
        Count += gained;
        HasBridgeClue = true;
        if(firstClue)clueUntil=Time.unscaledTime+12f;
        ShowMessage(gained>0 ? "Collected "+gained+" medkit"+(gained==1?"":"s")+"  •  Ancient sword clue  •  C: Read clue" : "Medkits full (3/3)  •  Ancient sword clue saved  •  C: Read clue");
    }

    public bool TryUse()
    {
        if (Count <= 0 || !health || health.IsDefeated || !hero || hero.IsDead) return false;
        if (health.CurrentHealth >= health.maximumHealth)
        {
            ShowMessage("Health is full  •  Medkit saved");
            return false;
        }
        if (!health.Heal(150f)) return false;
        Count--;
        ShowMessage("Medkit used  •  Health restored");
        return true;
    }

    void ShowMessage(string value) { message = value; messageUntil = Time.unscaledTime + 3f; }

    void Update()
    {
        if (!hero || hero.UiInputBlocked || hero.IsDead) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) TryUse();
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame && HasBridgeClue) clueUntil = Time.unscaledTime + 10f;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Q)) TryUse();
        if (Input.GetKeyDown(KeyCode.C) && HasBridgeClue) clueUntil = Time.unscaledTime + 10f;
#endif
    }

    void OnGUI()
    {
        if (AadthiMarai.GuardianAI.GuardianConversationUI.HasActiveConversation) return;
        if (!hero || hero.IsDead || (health && health.IsDefeated)) return;
        if (HasBridgeClue && Time.unscaledTime < clueUntil && !AadthiGameSettings.MenuVisible)
        {
            float w = Mathf.Min(760f, Screen.width - 30f);
            var clueBox = new Rect((Screen.width-w)*.5f, Screen.height*.20f, w, 170f);
            GUI.Box(clueBox, GUIContent.none);
            var clueStyle = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, wordWrap=true, fontSize=16 };
            AadthiTamilGUI.Label(clueBox, "பழங்கால வாளுக்கான வழிக்குறிப்பு\nஇந்தக் குறிப்பு, காவலர்களை வெல்லத் தேவையான வாளை அடைய உதவும்.\nபாலத்தைத் திறந்து வாள் இருக்கும் இடத்தை அடையுங்கள்.\n\nமுதலில் பகலொளி; பின் இரவு எழும்; கடைசியில் பாம்பு விழித்தெழும்.\nமீண்டும் படிக்க C அழுத்தவும்.", 16);
        }
        if (Count <= 0 && Time.unscaledTime >= messageUntil) return;
        const float rightInset = 88f;
        float width = Mathf.Min(320f, Screen.width - rightInset - 10f);
        if (width <= 0f) return;
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, .7f);
        GUI.Box(new Rect(Screen.width - width - rightInset, 18f, width, 55f), GUIContent.none);
        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, wordWrap = true };
        string text = Time.unscaledTime < messageUntil ? message : "MEDKITS  " + Count + "/"+MaximumCount+"    •    Q  HEAL";
        AadthiTamilGUI.Label(new Rect(Screen.width - width - rightInset + 5f, 20f, width - 10f, 50f), text, 15);
        GUI.color = old;
    }
}

public sealed class AadthiMedkitPickup : MonoBehaviour
{
    AadthiMedkit inventory;
    Vector3 basePosition;
    float pickupAfter;
    bool collected;
    Material caseMaterial, crossMaterial, handleMaterial, clueMaterial;

    public void Initialize(Transform source, AadthiMedkit owner)
    {
        inventory = owner;
        // Place the supplies beside the defeated enemy, clear of its body.
        Vector3 position = source.position + source.right * 1.1f;
        basePosition = FindGroundedPosition(position,source,owner.transform);
        transform.position = basePosition;
        pickupAfter = Time.time + 1f;
        caseMaterial = MakeMaterial(new Color(.86f, .87f, .77f));
        crossMaterial = MakeMaterial(new Color(.75f, .08f, .06f));
        handleMaterial = MakeMaterial(new Color(.18f, .20f, .17f));
        Part("Case", Vector3.zero, new Vector3(.60f, .35f, .30f), caseMaterial);
        Part("Handle", new Vector3(0f, .205f, 0f), new Vector3(.24f, .06f, .07f), handleMaterial);
        // Cross on the lid faces upwards and remains easy to identify from above.
        Part("Cross horizontal", new Vector3(0f, .178f, 0f), new Vector3(.28f, .012f, .08f), crossMaterial);
        Part("Cross vertical", new Vector3(0f, .179f, 0f), new Vector3(.08f, .012f, .22f), crossMaterial);
        // The front cross is visible at ground level as well as from above.
        Part("Front cross horizontal", new Vector3(0f, 0f, -.151f), new Vector3(.26f, .07f, .012f), crossMaterial);
        Part("Front cross vertical", new Vector3(0f, 0f, -.152f), new Vector3(.07f, .24f, .012f), crossMaterial);
        var parchment = MakeMaterial(new Color(.83f,.67f,.36f));
        Part("Ancient bridge clue parchment", new Vector3(.38f,.03f,0f), new Vector3(.25f,.06f,.36f), parchment);
        clueMaterial = parchment;
    }

    static Vector3 FindGroundedPosition(Vector3 position, Transform source, Transform player)
    {
        var hits=Physics.RaycastAll(position+Vector3.up*8f,Vector3.down,30f,~0,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        bool foundFallback=false;float fallbackY=position.y;
        foreach(var hit in hits)
        {
            var collider=hit.collider;
            if(!collider || hit.normal.y<.5f || collider.attachedRigidbody || collider is CharacterController)continue;
            if((source && collider.transform.IsChildOf(source)) || (player && collider.transform.IsChildOf(player)))continue;
            if(collider.GetComponentInParent<AadthiDreadwoodSkeleton>() || collider.GetComponentInParent<MountainBoarEncounter>())continue;
            // The encounter drops belong on the actual terrain or mountain path,
            // not on temporary skeleton fragments or decorative objects.
            if(collider is TerrainCollider || collider.name=="Closed walking mountain collision")
            {position.y=hit.point.y+.22f;return position;}
            if(!foundFallback){fallbackY=hit.point.y;foundFallback=true;}
        }
        if(foundFallback)position.y=fallbackY;
        position.y+=.22f;
        return position;
    }

    Material MakeMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Sprites/Default");
        var material = new Material(shader); material.color = color; return material;
    }
    void Part(string partName, Vector3 offset, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName; part.transform.SetParent(transform, false);
        part.transform.localPosition = offset; part.transform.localScale = size;
        var collider = part.GetComponent<Collider>(); if (collider) Destroy(collider);
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
    void Update()
    {
        if (!inventory) { Destroy(gameObject); return; }
        transform.position = basePosition + Vector3.up * (.015f * Mathf.Sin(Time.time * 2f));
        transform.Rotate(0f, 35f * Time.deltaTime, 0f, Space.World);
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) TryClaim();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.T)) TryClaim();
#endif
    }

    public bool CanClaim
    {
        get
        {
            if (collected || !inventory || Time.time < pickupAfter) return false;
            var health = inventory.GetComponent<JungleHealth>();
            var hero = inventory.GetComponent<AadthiHeroMovement>();
            return health && !health.IsDefeated && hero && !hero.IsDead && !hero.UiInputBlocked &&
                Vector3.Distance(inventory.transform.position, basePosition) < 1.4f;
        }
    }

    public bool TryClaim()
    {
        if (!CanClaim) return false;
        collected = true;
        inventory.Collect();
        Destroy(gameObject);
        return true;
    }

    void OnGUI()
    {
        if (!CanClaim) return;
        float width = Mathf.Min(390f, Screen.width - 20f);
        if (width <= 0f) return;
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, .7f);
        var box = new Rect((Screen.width - width) * .5f, Screen.height - 150f, width, 42f);
        GUI.Box(box, GUIContent.none);
        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
        AadthiTamilGUI.Label(box, "T  மருத்துவப் பெட்டிகளையும் பாலக் குறிப்பையும் எடுக்கவும்", 15);
        GUI.color = old;
    }
    void OnDestroy()
    {
        if (caseMaterial) Destroy(caseMaterial);
        if (crossMaterial) Destroy(crossMaterial);
        if (handleMaterial) Destroy(handleMaterial);
        if (clueMaterial) Destroy(clueMaterial);
    }
}

