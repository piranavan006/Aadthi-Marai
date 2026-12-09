using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Scene-specific mission controller; created at runtime so existing authored
// scene objects and unrelated unsaved scene edits are not overwritten.
[DefaultExecutionOrder(350)]
public sealed class TempleGuardianMission : MonoBehaviour
{
    public static TempleGuardianMission Instance { get; private set; }
    static TempleGuardianProgress progress = new TempleGuardianProgress();
    // Keep session progress across Unity script/domain reloads while playing.
    [SerializeField] TempleGuardianProgress reloadProgress;
    [SerializeField] bool recoveredVisionPending;
    readonly TempleSpiritsTrial trial = new TempleSpiritsTrial();
    readonly Transform[] dials = new Transform[3];
    readonly TextMesh[] labels = new TextMesh[3];
    readonly Transform[] clueStones = new Transform[3];
    [SerializeField] BoxCollider[] guardianColliders = new BoxCollider[2];
    readonly Vector3[] colliderOrigins = new Vector3[2];
    readonly float[] baseGroundHeight = new float[2];
    readonly System.Collections.Generic.List<Bounds> guardianStairTops = new System.Collections.Generic.List<Bounds>();
    int cluesFound;
    bool[] clueRead = new bool[3];
    bool awakened;
    bool skeletonsReady;
    public bool GuardianFightActive => ready && awakened && skeletonsReady && progress.Current == TempleGuardianProgress.Objective.DefeatGuardians && (health[0]>0f || health[1]>0f);
    [SerializeField] TempleSkeletonGuardianVisual[] skeletonGuardians = new TempleSkeletonGuardianVisual[2];
    [SerializeField] Renderer[] statues = new Renderer[2];
    readonly Vector3[] originalPositions = new Vector3[2];
    readonly Quaternion[] originalRotations = new Quaternion[2];
    readonly Quaternion[] guardianFacing = { Quaternion.identity, Quaternion.identity };
    readonly Renderer[,] guardianEyes = new Renderer[2, 2];
    readonly Material[,] guardianEyeRest = new Material[2, 2];
    readonly Light[] guardianEyeLights = new Light[2];
    Material guardianEyeGlow;
    readonly Transform[] macePivots = new Transform[2];
    readonly Quaternion[] maceRest = new Quaternion[2];
    readonly TempleGuardianLegMotion[] guardianMotion = new TempleGuardianLegMotion[2];
    Vector3 slamTarget;
    GameObject slamWarning;
    Material ancientBladeMaterial, originalBladeMaterial, trailMaterial;
    TrailRenderer bladeTrail;
    AadthiKatanaCombat playerCombat;
    const float GuardianMaxHealth = 400f;
    [SerializeField] float[] health = { GuardianMaxHealth, GuardianMaxHealth };
    [SerializeField] float[] nextAttack = { 0f, 0f };
    readonly int[] guardianHitVersion = new int[2];
    readonly Vector3[] guardianRestScale = new Vector3[2];
    AadthiHeroMovement hero;
    JungleHealth heroHealth;
    AadthiTempleDoor entrance, approach;
    GameObject shrine, relic, seal, templeKey, keyholePlate;
    Material templeKeyMaterial;
    static Vector3 lastKeyPosition;
    static bool hasKeyPosition;
    string notice;
    const string AncientSwordWarning="எச்சரிக்கை: கோவிலுக்குள் உள்ள பெரிய எலும்புக்கூடு காவலர்களை வெல்ல பழங்கால வாள் தேவை!\nஅந்த வாளைத் தேடுங்கள். தெற்கு வாயிலுக்கு வெளியேயுள்ள பாதையையும் குறிப்பையும் பின்பற்றுங்கள்.";
    float noticeUntil, nextAction, attackWindup;
    float nextGuardianPower;
    float nextGuardianRune;
    GameObject guardianRuneEffect;
    Material guardianRuneMaterial;
    Mesh guardianRuneSpikeMesh;
    int attacker = -1;
    bool heavyGuardianAttack;
    int guardianAttackSequence;
    [SerializeField] GameObject vaultBarrier;
    bool vaultWallAdjusted;
    float nextVaultNotice;
    bool ready, specialEquipped, swingSoundPlayed;
    Renderer swordBlade;
    GameObject bladeGlow;
    static readonly Vector3 ShrinePosition = new Vector3(-252f, .5f, 190f);
    const float BridgeX = -252f, BridgeDeckY = .55f, BridgeTime = 28f;
    static readonly string[] BridgeSymbols = { "சூரியன்", "பாம்பு", "நிலவு" };
    static readonly int[] BridgeOrder = { 0, 2, 1 };
    readonly Transform[] bridgeWheels = new Transform[3];
    readonly Transform[] bridgeWheelLabels = new Transform[3];
    readonly Transform[] bridgeDecks = new Transform[6];
    readonly bool[] bridgeStonePassed = new bool[6];
    int currentBridgeStone = -1;
    int bridgeStep;
    float bridgeDeadline;
    bool bridgeLocked;
    bool wheelTurning, bladeClaiming, keyTurning, templeBatPending;
    AadthiBladeWeather bladeWeather;
    float keyReachWeight,keyCameraBlend;
    Camera keyCamera;AadthiFollowCamera keyFollow;bool keyFollowWasEnabled;
    Vector3 keyCameraStart;Quaternion keyCameraStartRotation;CursorLockMode keyCursorLock;
    Transform relicBlade, relicHandle, relicPalmSocket, relicSwordTip;
    Mesh relicStoneMesh;
    float bladeReachWeight, bladeEffort, bladeRaiseWeight;
    Transform activeWheel;
    float wheelReachWeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { progress = new TempleGuardianProgress(); Instance = null; hasKeyPosition=false; }
    // New games, explicit restarts and death all begin with fresh story state.
    public static void ResetAdventureProgress()
    {
        progress = new TempleGuardianProgress();
        if(Instance)Instance.reloadProgress=progress;
        hasKeyPosition=false;
    }
    public static string CaptureCheckpointProgress() => JsonUtility.ToJson(progress);
    public static bool CheckpointHasKeyPosition => hasKeyPosition;
    public static Vector3 CheckpointKeyPosition => lastKeyPosition;
    public static void RestoreCheckpointProgress(string json,bool hasKey,Vector3 keyPosition)
    {
        if(string.IsNullOrEmpty(json))return;
        try {
            var restored=JsonUtility.FromJson<TempleGuardianProgress>(json);
            if(restored==null || (int)restored.Current<0 || (int)restored.Current>(int)TempleGuardianProgress.Objective.Complete)return;
            progress=restored;if(Instance)Instance.reloadProgress=progress;
            hasKeyPosition=hasKey;lastKeyPosition=keyPosition;
        } catch(ArgumentException) { Debug.LogWarning("Could not restore story checkpoint."); }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    public static void EnsureInstalled()
    {
        if(Instance)return;
        Instance=FindAnyObjectByType<TempleGuardianMission>();
        if(Instance)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.name=="JungleSanctuary_Temple")Install(scene,LoadSceneMode.Single);
    }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple" || Instance) return;
        var go = new GameObject("AADTHI - Stone guardian mission");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<TempleGuardianMission>();
    }
    void OnEnable()
    {
        // Unity restores component fields during a hot reload but not statics.
        SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;
        if(reloadProgress!=null)progress=reloadProgress;
        else reloadProgress=progress;
        Instance=this;
        if (Application.isPlaying && ready) RestoreShrineBindings();
        if (Application.isPlaying && ready && awakened) RestoreGuardianBindings();
    }

    // Runtime-created shrine objects survive an editor script reload, but the
    // readonly arrays that point to them are recreated. Reuse the existing
    // objects instead of rebuilding the puzzle or resetting its progress.
    void RestoreShrineBindings()
    {
        if (!shrine) shrine = GameObject.Find("Ancient broken bridge shrine");
        if (!shrine) return;
        var root = shrine.transform;
        var wheelRoot = root.Find("Bridge control wheels");
        if (wheelRoot)
        {
            for (int i = 0; i < bridgeWheels.Length; i++)
                if (!bridgeWheels[i]) bridgeWheels[i] = wheelRoot.Find("Stone wheel " + (i + 1));
            int labelIndex = 0;
            foreach (Transform child in wheelRoot)
                if (child.name == "Wheel symbol" && labelIndex < bridgeWheelLabels.Length)
                    bridgeWheelLabels[labelIndex++] = child;
        }
        for (int i = 0; i < bridgeDecks.Length; i++)
            if (!bridgeDecks[i]) bridgeDecks[i] = root.Find("Rising round bridge stone " + (i + 1));
        if (!relic)
        {
            var reliquary = root.Find("Ancient blade reliquary");
            if (reliquary) relic = reliquary.gameObject;
        }
        if (relic && !relicBlade) relicBlade = relic.transform.Find("Sword in stone");
    }

    // Unity can rebuild component fields while a fight is already in progress.
    // Reconnect the existing models instead of creating new statues/enemies.
    void RestoreGuardianBindings()
    {
        if (statues == null || statues.Length != 2) statues = new Renderer[2];
        if (skeletonGuardians == null || skeletonGuardians.Length != 2) skeletonGuardians = new TempleSkeletonGuardianVisual[2];
        if (guardianColliders == null || guardianColliders.Length != 2) guardianColliders = new BoxCollider[2];
        if (health == null || health.Length != 2) health = new[] { GuardianMaxHealth, GuardianMaxHealth };
        if (nextAttack == null || nextAttack.Length != 2) nextAttack = new float[2];
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!renderer || !renderer.transform.parent || !renderer.transform.parent.name.StartsWith("ANCIENT DWARAPALA")) continue;
            if (renderer.name == "Sculpted continuous guardian anatomy") statues[0] = renderer;
            else if (renderer.name == "Sculpted continuous guardian anatomy.001") statues[1] = renderer;
        }
        foreach (var skeleton in FindObjectsByType<TempleSkeletonGuardianVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (skeleton.name == "Temple skeleton guardian 1") skeletonGuardians[0] = skeleton;
            else if (skeleton.name == "Temple skeleton guardian 2") skeletonGuardians[1] = skeleton;
        }
        if (progress.FirstGuardianDefeated) health[0] = 0f;
        if (progress.SecondGuardianDefeated) health[1] = 0f;
        if (entrance && statues[0] && statues[1]) AttachGuardianColliders();
        var collisionRoot = GameObject.Find("AADTHI - Temple gateway solid collision");
        if (collisionRoot && skeletonGuardians[0] && skeletonGuardians[1])
        {
            var boxes = new System.Collections.Generic.List<BoxCollider>();
            foreach (var box in collisionRoot.GetComponentsInChildren<BoxCollider>(true))
                if (box.name == "Guardian statue") boxes.Add(box);
            if (boxes.Count == 2)
            {
                float direct = Horizontal(boxes[0].transform.position, skeletonGuardians[0].transform.position) + Horizontal(boxes[1].transform.position, skeletonGuardians[1].transform.position);
                float swapped = Horizontal(boxes[1].transform.position, skeletonGuardians[0].transform.position) + Horizontal(boxes[0].transform.position, skeletonGuardians[1].transform.position);
                guardianColliders[0] = boxes[direct <= swapped ? 0 : 1];
                guardianColliders[1] = boxes[direct <= swapped ? 1 : 0];
            }
        }
        skeletonsReady = (health[0] <= 0f || skeletonGuardians[0]) && (health[1] <= 0f || skeletonGuardians[1]);
    }
    void Start()
    {
        Instance = this;
        reloadProgress=progress;
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        foreach (var door in FindObjectsByType<AadthiTempleDoor>(FindObjectsSortMode.None))
        {
            if (door.name == "Temple entrance gate") entrance = door;
            else if (door.name.StartsWith("Southern outer gate")) approach = door;
        }
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!renderer.transform.parent || !renderer.transform.parent.name.StartsWith("ANCIENT DWARAPALA")) continue;
            if (renderer.name == "Sculpted continuous guardian anatomy") statues[0] = renderer;
            else if (renderer.name == "Sculpted continuous guardian anatomy.001") statues[1] = renderer;
        }
        if (!hero || !entrance || !approach || !statues[0] || !statues[1])
        { Debug.LogError("Stone guardian mission: required scene objects missing; mission disabled without locking door."); Destroy(gameObject); return; }
        heroHealth = hero.GetComponent<JungleHealth>();
        entrance.edgeHinges=true;entrance.swingDegrees=88f;
        for (int i = 0; i < 2; i++) { originalPositions[i] = statues[i].transform.position; originalRotations[i] = statues[i].transform.rotation; guardianRestScale[i] = statues[i].transform.localScale; }
        AttachGuardianColliders();
        AttachGuardianDetails();
        // The stone remains a still statue; only the skeleton moves after it breaks.
        for (int i = 0; i < 2; i++)
            if (macePivots[i]) maceRest[i] = macePivots[i].localRotation;
        for (int i = 0; i < 2; i++)
            if (!statues[i].GetComponent<GuardianArmorAppearance>())
                statues[i].gameObject.AddComponent<GuardianArmorAppearance>();
        // Preserve defeated guardian visuals if the scene is re-entered mid-objective.
        for(int i=0;i<2;i++)
        {
            bool defeated=i==0?progress.FirstGuardianDefeated:progress.SecondGuardianDefeated;
            if(defeated){health[i]=0f;if(guardianColliders[i])guardianColliders[i].enabled=false;if(statues[i])statues[i].gameObject.SetActive(false);}
        }
        BuildShrine(); BuildSeal(); BuildVaultBarrier();
        foreach (var part in hero.GetComponentsInChildren<Transform>(true))
            if (part.name == "Katana Blade") { swordBlade = part.GetComponent<Renderer>(); break; }
        playerCombat = hero.GetComponent<AadthiKatanaCombat>();
        bridgeLocked = progress.Current >= TempleGuardianProgress.Objective.ClaimBlade;
        if (bridgeLocked && relic) { relic.SetActive(true); if (relicBlade) relicBlade.gameObject.SetActive(!progress.BladeClaimed); }
        if (progress.BladeClaimed)
        {
            SetAncientWeapon(true);
            bladeWeather=AadthiBladeWeather.Begin(hero.transform);
            bladeWeather.KeepStorm();
        }
        ready = true;
        if (progress.Current == TempleGuardianProgress.Objective.DefeatGuardians)
        { awakened = true; nextAction = Time.time + 2.5f; StartCoroutine(Awaken()); }
        if (progress.Current >= TempleGuardianProgress.Objective.EnterTemple) OpenEntrance();
        else if (progress.Current == TempleGuardianProgress.Objective.FindTempleKey && hasKeyPosition) SpawnTempleKey(lastKeyPosition);
        else if (progress.Current == TempleGuardianProgress.Objective.UnlockTempleDoor){SpawnTempleKey(entrance.transform.position);if(templeKey)templeKey.SetActive(false);}
    }
    void OnDestroy()
    {
        ClearGuardianRune();
        for (int i = 0; i < skeletonGuardians.Length; i++) if (skeletonGuardians[i]) Destroy(skeletonGuardians[i].gameObject);
        if (bladeWeather) bladeWeather.RestoreImmediately();
        if ((wheelTurning || bladeClaiming || keyTurning) && hero && !hero.IsDead) hero.UiInputBlocked = false;
        if (swordBlade && originalBladeMaterial) swordBlade.sharedMaterial=originalBladeMaterial;
        if (ancientBladeMaterial) Destroy(ancientBladeMaterial);
        if (trailMaterial) Destroy(trailMaterial);
        for (int i = 0; i < 2; i++) SetGuardianEyes(i, false);
        if (guardianEyeGlow) Destroy(guardianEyeGlow);
        if (relicStoneMesh) Destroy(relicStoneMesh);
        if (templeKeyMaterial) Destroy(templeKeyMaterial);
        if (Instance == this) Instance = null;
    }
    public bool IsEntrance(AadthiTempleDoor door) => door == entrance;
    public bool EntranceLocked => ready && progress.Current < TempleGuardianProgress.Objective.EnterTemple;
    public bool LightningEnemiesNearby(Vector3 position,float radius)
    {
        if(!ready || !awakened || progress.Current>=TempleGuardianProgress.Objective.FindTempleKey)return false;
        for(int i=0;i<statues.Length;i++)
            if(statues[i] && health[i]>0f && GuardianDistance(i,position)<radius && Mathf.Abs(statues[i].bounds.center.y-position.y)<12f)return true;
        return false;
    }
    void Update()
    {
        if (!ready || !hero) return;
        if (!vaultBarrier) BuildVaultBarrier();
        UpdateVaultBarrier();
        if (hero.IsDead)
        {
            // Cancel any in-flight attack so its warning, glow and pose do not
            // remain stuck while the defeated player awaits a scene reload.
            if (attacker >= 0)
            {
                int i = attacker;
                SetGuardianEyes(i, false);
                if (statues[i]) statues[i].transform.rotation = guardianFacing[i] * originalRotations[i];
                if (macePivots[i]) macePivots[i].localRotation = maceRest[i];
                if (guardianMotion[i]) guardianMotion[i].SetAttackPose(0f);
                if (slamWarning) slamWarning.SetActive(false);
                attacker = -1;
            }
            return;
        }
        if (bladeGlow && bladeGlow.activeSelf != (specialEquipped && hero.IsKatanaDrawn)) bladeGlow.SetActive(specialEquipped && hero.IsKatanaDrawn);
        if (bladeTrail) bladeTrail.emitting = specialEquipped && hero.IsKatanaDrawn && playerCombat && playerCombat.IsAttacking;
        var pos = hero.transform.position;
        TryDiscoverEntrance(pos);
        if (progress.Current == TempleGuardianProgress.Objective.DiscoverShrine && Horizontal(pos, ShrinePosition) < 9f)
        {
            progress.DiscoverShrine();
            var supplies = hero.GetComponent<AadthiMedkit>();
            if(notice!=AncientSwordWarning || Time.time>=noticeUntil)Notify(supplies && supplies.HasBridgeClue
                ? "உடைந்த பாலம்: C அழுத்திக் குறிப்பைப் படித்து, F அழுத்திச் சக்கரங்களைத் திருப்பவும்."
                : "உடைந்த பாலம்: எலும்புக்கூடுகளிடமிருந்து குறிப்பைப் பெற்று, F அழுத்திச் சக்கரங்களைத் திருப்பவும்.", 8);
        }
        UpdateBridge();
        bool nearTemple = Horizontal(pos, entrance.transform.position) < 15f;
        if (!awakened && progress.Current >= TempleGuardianProgress.Objective.DiscoverShrine && progress.Current < TempleGuardianProgress.Objective.FindTempleKey && Horizontal(pos, entrance.transform.position) < 8f)
        {
            awakened = true; nextAction = Time.time + 2.5f; StartCoroutine(Awaken());
            Notify(progress.BladeClaimed ? "காவலர்கள் விழித்துவிட்டனர்! பழங்கால வாளைப் பயன்படுத்துங்கள்!" : "காவலர்கள் விழித்துவிட்டனர்! பழங்கால வாளைக் கண்டுபிடிக்கவும்!", 7);
        }
        if (progress.Current == TempleGuardianProgress.Objective.ReturnToTemple && nearTemple)
        { progress.BeginBattle(); Notify("காவலர்கள் விழித்துவிட்டனர்! பழங்கால வாளைப் பயன்படுத்துங்கள்!", 7); }
        // Guardians defend the entrance as soon as they awaken, even while the
        // player is still looking for the ancient sword. Their vulnerability
        // and the quest's victory progression still require that sword.
        if (awakened && skeletonsReady && progress.Current >= TempleGuardianProgress.Objective.DiscoverShrine &&
            progress.Current < TempleGuardianProgress.Objective.FindTempleKey && statues[0] && statues[1]) UpdateBattle();
        if (templeKey && !keyTurning && progress.Current==TempleGuardianProgress.Objective.FindTempleKey)
        {
            templeKey.transform.position=lastKeyPosition+Vector3.up*(.08f*Mathf.Sin(Time.time*2.2f));
            templeKey.transform.Rotate(Vector3.up,45f*Time.deltaTime,Space.World);
        }
        // Start the bat reaction as the newly unlocked inner door opens.
        // The memory vision begins later, after this short reaction releases control.
        if(templeBatPending && entrance && entrance.OpenFraction>.12f && Horizontal(pos,entrance.transform.position)<12f && !hero.UiInputBlocked && !hero.IsDead)
        {
            if(AadthiTempleBatEncounter.Begin(hero))templeBatPending=false;
        }
        // Let the bat reaction finish first, then start the memory immediately
        // at the open entrance instead of requiring an invisible crossing line.
        if(progress.Current==TempleGuardianProgress.Objective.EnterTemple && entrance && entrance.OpenFraction>.85f &&
           !templeBatPending && !FindAnyObjectByType<AadthiTempleBatEncounter>() && !hero.UiInputBlocked && Camera.main &&
           (recoveredVisionPending || Horizontal(pos,entrance.transform.position)<12f))
        {
            if(progress.EnterTemple()){recoveredVisionPending=false;TemplePastVision.Begin(hero,entrance.transform);}
        }
        if (Keyboard.current != null && !hero.UiInputBlocked)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame) Interact();
            if (Keyboard.current.kKey.wasPressedThisFrame) TryUnlockTemple();
            if (progress.BladeClaimed && Keyboard.current.vKey.wasPressedThisFrame)
            { SetAncientWeapon(!specialEquipped); Notify(specialEquipped ? "பழங்கால வாள் தேர்ந்தெடுக்கப்பட்டது" : "சாதாரண வாள் தேர்ந்தெடுக்கப்பட்டது", 3); }
        }
    }
    void Interact()
    {
        var stage = progress.Current;
        if(stage==TempleGuardianProgress.Objective.FindTempleKey && templeKey && Horizontal(hero.transform.position,templeKey.transform.position)<2.6f && Mathf.Abs(hero.transform.position.y-templeKey.transform.position.y)<2.5f)
        {
            if(progress.CollectTempleKey()){templeKey.SetActive(false);Notify("கோயில் சாவி கிடைத்தது. கதவின் அருகில் K அழுத்தவும்.",7);}
            return;
        }
        if (stage == TempleGuardianProgress.Objective.SolveTrial)
        {
            if (!bridgeWheels[0] || !bridgeWheels[1] || !bridgeWheels[2]) RestoreShrineBindings();
            int best = -1; float distance = 2.1f;
            for (int i=0;i<3;i++) { if(!bridgeWheels[i])continue;float d=Horizontal(hero.transform.position,bridgeWheels[i].position); if(d<distance){distance=d;best=i;} }
            if (best < 0) return;
            var inventory = hero.GetComponent<AadthiMedkit>();
            if (!inventory || !inventory.HasBridgeClue) { Notify("முதலில் எலும்புக்கூடுகளின் மருத்துவப் பெட்டியிலுள்ள பழங்காலக் குறிப்பை எடுக்கவும்.", 5); return; }
            if (wheelTurning) return;
            if (hero.IsKatanaDrawn || hero.IsKatanaBusy) { Notify("சக்கரத்தைத் திருப்பும் முன் வாளை உறையில் இடவும்.", 3); return; }
            var controller=hero.GetComponent<CharacterController>();
            if (!controller || !controller.enabled || !(controller.isGrounded || hero.HasGroundSupport)) { Notify("சக்கரத்தைத் திருப்ப உறுதியான தரையில் நில்லுங்கள்.", 3); return; }
            if (bridgeStep >= BridgeOrder.Length) { Notify("பாலம் உயர்கிறது. நேரம் முடிவதற்குள் கடக்கவும்!", 3); return; }
            StartCoroutine(TurnBridgeWheel(best));
        }
        else if (stage == TempleGuardianProgress.Objective.ClaimBlade && Horizontal(hero.transform.position, relic.transform.position) < 2.5f)
        {
            if (bladeClaiming) return;
            if (hero.IsKatanaDrawn || hero.IsKatanaBusy) { Notify("பழங்கால வாளை எடுக்கும் முன் உங்கள் வாளை உறையில் இடவும்.", 3); return; }
            var controller=hero.GetComponent<CharacterController>();
            if (!controller || !controller.enabled || !(controller.isGrounded || hero.HasGroundSupport)) { Notify("வாளை எடுக்க உறுதியான தரையில் நில்லுங்கள்.", 3); return; }
            StartCoroutine(ClaimAncientBlade());
        }
        else if (EntranceLocked && entrance.CanInteract())
        {
            if(stage==TempleGuardianProgress.Objective.FindTempleKey)Notify("வீழ்ந்த காவலன் விட்டுச் சென்ற சாவியைக் கண்டுபிடிக்கவும்.",4);
            else if(stage==TempleGuardianProgress.Objective.UnlockTempleDoor)Notify("கோயில் கதவைத் திறக்க K அழுத்தவும்.",4);
            else Notify("காவலர்கள் கோயிலைப் பாதுகாக்கிறார்கள். பழங்கால வாளைத் தேடுங்கள்.",4);
        }
    }
    bool InFrontOfWheel(Transform wheel)
    {
        if (!hero || !wheel) return false;
        Vector3 front=Vector3.ProjectOnPlane(wheel.up,Vector3.up).normalized;
        Vector3 fromWheel=Vector3.ProjectOnPlane(hero.transform.position-wheel.position,Vector3.up);
        Vector3 facing=Vector3.ProjectOnPlane(hero.transform.forward,Vector3.up);
        return fromWheel.sqrMagnitude>.01f && facing.sqrMagnitude>.01f &&
               Vector3.Dot(fromWheel.normalized,front)>.5f &&
               Vector3.Dot(facing.normalized,-fromWheel.normalized)>.55f;
    }
    System.Collections.IEnumerator Awaken()
    {
        if (!TempleSkeletonGuardianVisual.Available)
        {
            Debug.LogError("Temple skeleton model is missing; the guardians have not been changed.");
            awakened = false;
            yield break;
        }
        var controller = hero.GetComponent<CharacterController>();
        float heroHeight = controller ? controller.height * Mathf.Abs(hero.transform.lossyScale.y) : 1.8f;
        // Let both shells tremble before they break, then reveal each guardian
        // in turn so the player can actually see what awakened.
        Vector3[] shellPositions = new Vector3[2];
        for (int i = 0; i < 2; i++) if (statues[i]) shellPositions[i] = statues[i].transform.localPosition;
        float tremble = 0f;
        while (tremble < .65f)
        {
            tremble += Time.deltaTime;
            float strength = .025f * Mathf.Clamp01(tremble / .25f);
            for (int i = 0; i < 2; i++)
                if (statues[i] && health[i] > 0f)
                    statues[i].transform.localPosition = shellPositions[i] + new Vector3(Mathf.Sin(tremble * 38f + i) * strength, 0f, 0f);
            yield return null;
        }
        for (int i = 0; i < 2; i++) if (statues[i]) statues[i].transform.localPosition = shellPositions[i];
        for (int i = 0; i < 2; i++)
        {
            if (!statues[i] || health[i] <= 0f) continue;
            var bounds = statues[i].bounds;
            Vector3 feet = new Vector3(bounds.center.x, baseGroundHeight[i], bounds.center.z);
            GuardianStoneDefeat.ShatterInPlace(statues[i].transform, i);
            var holder = new GameObject("Temple skeleton guardian " + (i + 1));
            skeletonGuardians[i] = holder.AddComponent<TempleSkeletonGuardianVisual>();
            skeletonGuardians[i].Initialize(statues[i].transform, feet, hero, heroHeight * 1.7f);
            if (guardianColliders[i])
            {
                var box = guardianColliders[i];
                box.transform.rotation = Quaternion.identity;
                box.transform.position = feet + Vector3.up * (heroHeight * .85f);
                Vector3 worldScale = box.transform.lossyScale;
                box.size = new Vector3(heroHeight * .65f / Mathf.Max(.001f, Mathf.Abs(worldScale.x)),
                    heroHeight * 1.7f / Mathf.Max(.001f, Mathf.Abs(worldScale.y)),
                    heroHeight * .65f / Mathf.Max(.001f, Mathf.Abs(worldScale.z)));
                box.center = Vector3.zero;
                colliderOrigins[i] = box.transform.position;
            }
            yield return new WaitForSeconds(.55f);
        }
        skeletonsReady = true;
        nextAction = Time.time + 1f;
        nextGuardianRune = Time.time + 7f;
    }
    void UpdateBattle()
    {
        if (attacker >= 0)
        {
            var t = statues[attacker].transform;
            float elapsed = Time.time - attackWindup;
            // Wind up visibly, slam toward the marked position, then recover.
            float impactAt = heavyGuardianAttack ? 1.28f : .94f;
            if(elapsed>=impactAt-.32f && !swingSoundPlayed)
            {
                swingSoundPlayed=true;
                GuardianStoneAudio.Play(skeletonGuardians[attacker] ? skeletonGuardians[attacker].transform : t, GuardianStoneAudio.Cue.Windup);
            }
            if (elapsed >= impactAt && nextAttack[attacker] == 0f)
            {
                nextAttack[attacker] = Time.time + (heavyGuardianAttack ? 3.4f : 2.3f);
                GuardianStoneAudio.Play(skeletonGuardians[attacker] ? skeletonGuardians[attacker].transform : t, GuardianStoneAudio.Cue.Impact);
                if (heavyGuardianAttack) StartCoroutine(GuardianShockwave(slamTarget));
                if (slamWarning) slamWarning.SetActive(false);
                // The marked point is locked at wind-up: dodging it or changing height avoids the hit.
                // Also require the guardian still to be close enough to actually reach the player.
                Vector3 heroPos = hero.transform.position;
                if (heroHealth && Horizontal(heroPos, slamTarget) < (heavyGuardianAttack ? 3.1f : 2.2f) &&
                    Mathf.Abs(heroPos.y - slamTarget.y) < 1.8f &&
                    GuardianDistance(attacker, heroPos) < (heavyGuardianAttack ? 4.8f : 3.8f))
                    heroHealth.Damage(heavyGuardianAttack ? 36f : 25f);
            }
            if (elapsed > (heavyGuardianAttack ? 2.2f : 1.8f))
            {
                attacker=-1; nextAction=Time.time+.5f;
            }
            return;
        }
        if (Time.time < nextAction) return;
        for (int i=0;i<2;i++) if (health[i] > 0f) MoveGuardian(i);
        // A separately timed, avoidable spell adds variety without stacking
        // another attack on top of a sword wind-up or the existing bolt.
        if (GuardianFightActive && Time.time >= nextGuardianRune && !guardianRuneEffect)
        {
            int caster = -1; float closest = 12f;
            for (int i = 0; i < 2; i++) if (health[i] > 0f && skeletonGuardians[i])
            {
                float d = GuardianDistance(i, hero.transform.position);
                if (d > 2f && d < closest) { closest = d; caster = i; }
            }
            if (caster >= 0)
            {
                nextGuardianRune = Time.time + 16f;
                nextGuardianPower = Mathf.Max(nextGuardianPower, Time.time + 3.5f);
                nextAction = Time.time + 2.8f;
                skeletonGuardians[caster].Attack(true);
                Notify("தரையில் காவலனின் சக்தி! வட்டத்தை விட்டு விலகுங்கள்!", 2f);
                StartCoroutine(GuardianRunePower(caster, hero.transform.position));
                return;
            }
        }
        int candidate = -1; float distance = 3.5f;
        for (int i=0;i<2;i++) if (health[i] > 0 && Time.time >= nextAttack[i]) { float d = GuardianDistance(i,hero.transform.position); if (d < distance) { distance=d; candidate=i; } }
        if (candidate >= 0) { attacker=candidate; heavyGuardianAttack=(++guardianAttackSequence % 3)==0; attackWindup=Time.time; swingSoundPlayed=false; nextAttack[candidate]=0f; slamTarget=hero.transform.position; if(skeletonGuardians[candidate])skeletonGuardians[candidate].Attack(heavyGuardianAttack); AadthiEncounterAudio.Play(skeletonGuardians[candidate] ? skeletonGuardians[candidate].CombatBounds.center : statues[candidate].bounds.center, AadthiEncounterAudio.Cue.StoneTurn, .65f); ShowSlamWarning(); Notify(heavyGuardianAttack ? "பேரடி வருகிறது — வட்டத்தை விட்டு விலகுங்கள்!" : "காவலன் தாக்குகிறான் — விலகுங்கள்!", heavyGuardianAttack ? 1.3f : 1f); }
        else if(Time.time>=nextGuardianPower)
        {
            int caster=-1;float closest=14f;
            for(int i=0;i<2;i++) if(health[i]>0f && skeletonGuardians[i])
            { float d=GuardianDistance(i,hero.transform.position);if(d>4f && d<closest){closest=d;caster=i;} }
            if(caster>=0)
            {
                nextGuardianPower=Time.time+6f;nextGuardianRune=Mathf.Max(nextGuardianRune,Time.time+3.5f);nextAction=Time.time+2.2f;
                skeletonGuardians[caster].Attack(true);
                Notify("காவலனின் சக்தி வருகிறது — விலகுங்கள்!",1.5f);
                StartCoroutine(GuardianPowerBolt(caster,hero.transform.position+Vector3.up*.9f));
            }
        }
    }

    System.Collections.IEnumerator GuardianRunePower(int caster, Vector3 centre)
    {
        const float radius = 2.3f, windup = 1.8f;
        guardianRuneEffect = new GameObject("Guardian ancient rune power");
        guardianRuneEffect.transform.SetParent(transform, false);
        var glow = guardianRuneEffect.AddComponent<Light>();
        glow.type = LightType.Point; glow.color = new Color(.12f, .9f, .75f); glow.range = 5f; glow.intensity = 2f;
        guardianRuneEffect.transform.position = centre + Vector3.up * .35f;
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (shader) { guardianRuneMaterial = new Material(shader); guardianRuneMaterial.color = new Color(.15f, 1f, .85f, 1f); }
        var ring = guardianRuneEffect.AddComponent<LineRenderer>();
        ring.useWorldSpace = true; ring.loop = true; ring.positionCount = 64; ring.widthMultiplier = .13f;
        if (guardianRuneMaterial) ring.sharedMaterial = guardianRuneMaterial;
        ring.startColor = ring.endColor = new Color(.18f, 1f, .8f, 1f);
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            ring.SetPosition(i, centre + new Vector3(Mathf.Cos(angle) * radius, .1f, Mathf.Sin(angle) * radius));
        }
        GuardianStoneAudio.Play(skeletonGuardians[caster].transform, GuardianStoneAudio.Cue.Windup);
        float elapsed = 0f;
        while (elapsed < windup)
        {
            if (!GuardianFightActive || !hero || hero.IsDead || health[caster] <= 0f || !skeletonGuardians[caster])
            { ClearGuardianRune(); yield break; }
            elapsed += Time.deltaTime;
            ring.widthMultiplier = .10f + .08f * Mathf.PingPong(elapsed * 4f, 1f);
            yield return null;
        }
        if (!GuardianFightActive || !hero || hero.IsDead || health[caster] <= 0f || !skeletonGuardians[caster])
        { ClearGuardianRune(); yield break; }
        GuardianStoneAudio.Play(skeletonGuardians[caster].transform, GuardianStoneAudio.Cue.Impact);
        if (heroHealth && Horizontal(hero.transform.position, centre) < radius && Mathf.Abs(hero.transform.position.y - centre.y) < 1.6f)
            heroHealth.Damage(32f);
        ring.enabled = false;
        guardianRuneSpikeMesh = new Mesh { name = "Guardian rune stone spike" };
        guardianRuneSpikeMesh.vertices = new[] { new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(.5f,0,.5f), new Vector3(-.5f,0,.5f), new Vector3(0,1,0) };
        guardianRuneSpikeMesh.triangles = new[] { 0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,2, 0,2,3 };
        guardianRuneSpikeMesh.RecalculateNormals();
        var spikes = new Transform[7];
        for (int i = 0; i < spikes.Length; i++)
        {
            var spike = new GameObject("Guardian spectral stone spike");
            spike.transform.SetParent(guardianRuneEffect.transform, false);
            spike.AddComponent<MeshFilter>().sharedMesh = guardianRuneSpikeMesh;
            var renderer = spike.AddComponent<MeshRenderer>();
            if (guardianRuneMaterial) renderer.sharedMaterial = guardianRuneMaterial;
            float angle = i * Mathf.PI * 2f / 6f;
            float r = i == 6 ? 0f : 1.35f;
            spike.transform.position = centre + new Vector3(Mathf.Cos(angle) * r, -.5f, Mathf.Sin(angle) * r);
            spike.transform.rotation = Quaternion.Euler(i == 6 ? 0f : 12f, i * 37f, i == 6 ? 0f : 8f);
            spike.transform.localScale = new Vector3(.34f, .1f, .34f);
            spikes[i] = spike.transform;
        }
        elapsed = 0f;
        while (elapsed < .65f && guardianRuneEffect && hero && !hero.IsDead)
        {
            elapsed += Time.deltaTime;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .18f));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, .65f, elapsed));
            for (int i = 0; i < spikes.Length; i++) if (spikes[i])
            {
                float height = (i == 6 ? 2.2f : 1.45f) * rise * fade;
                spikes[i].localScale = new Vector3(.34f * fade, Mathf.Max(.01f, height), .34f * fade);
                var p = spikes[i].position; p.y = centre.y; spikes[i].position = p;
            }
            yield return null;
        }
        ClearGuardianRune();
    }
    void ClearGuardianRune()
    {
        if (guardianRuneEffect) Destroy(guardianRuneEffect);
        if (guardianRuneMaterial) Destroy(guardianRuneMaterial);
        if (guardianRuneSpikeMesh) Destroy(guardianRuneSpikeMesh);
        guardianRuneEffect = null;
        guardianRuneMaterial = null;
        guardianRuneSpikeMesh = null;
    }

    System.Collections.IEnumerator GuardianPowerBolt(int caster,Vector3 target)
    {
        float windup=0f;
        while(windup<1.15f)
        {
            if(!hero || hero.IsDead || health[caster]<=0f || !skeletonGuardians[caster])yield break;
            windup+=Time.deltaTime;yield return null;
        }
        var source=skeletonGuardians[caster];
        GuardianStoneAudio.Play(source.transform,GuardianStoneAudio.Cue.Windup);
        var bolt=GameObject.CreatePrimitive(PrimitiveType.Sphere);bolt.name="Guardian energy bolt";
        var collider=bolt.GetComponent<Collider>();if(collider)Destroy(collider);
        bolt.transform.localScale=Vector3.one*.55f;bolt.transform.position=source.CombatBounds.center;
        var shader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        Material material=shader?new Material(shader):null;
        if(material){material.color=new Color(.05f,.9f,1f,1f);bolt.GetComponent<Renderer>().sharedMaterial=material;}
        Vector3 direction=(target-bolt.transform.position).normalized;
        float remaining=2f;
        while(remaining>0f && hero && !hero.IsDead && bolt)
        {
            Vector3 from=bolt.transform.position;Vector3 to=from+direction*(12f*Time.deltaTime);
            Vector3 closest=from;Vector3 segment=to-from;
            if(segment.sqrMagnitude>.00001f)closest=from+segment*Mathf.Clamp01(Vector3.Dot(hero.transform.position+Vector3.up*.9f-from,segment)/segment.sqrMagnitude);
            if(Vector3.Distance(closest,hero.transform.position+Vector3.up*.9f)<.75f)
            { if(heroHealth)heroHealth.Damage(22f);break; }
            bolt.transform.position=to;remaining-=Time.deltaTime;yield return null;
        }
        if(bolt)Destroy(bolt);if(material)Destroy(material);
    }

    System.Collections.IEnumerator GuardianShockwave(Vector3 centre)
    {
        var go = new GameObject("Guardian shockwave");
        var line = go.AddComponent<LineRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        Material material = shader ? new Material(shader) : null;
        if (material) { material.color = new Color(1f, .48f, .1f, 1f); line.material = material; }
        line.useWorldSpace = true; line.loop = true; line.positionCount = 48; line.widthMultiplier = .11f;
        line.startColor = line.endColor = new Color(1f, .5f, .12f, 1f);
        float elapsed = 0f;
        while (elapsed < .45f)
        {
            elapsed += Time.deltaTime; float radius = Mathf.Lerp(.35f, 3.1f, elapsed / .45f);
            for (int i = 0; i < line.positionCount; i++) { float a = i * Mathf.PI * 2f / line.positionCount; line.SetPosition(i, centre + new Vector3(Mathf.Cos(a) * radius, .08f, Mathf.Sin(a) * radius)); }
            yield return null;
        }
        if (material) Destroy(material); Destroy(go);
    }

    void BuildVaultBarrier()
    {
        if (vaultBarrier) return;
        vaultBarrier = new GameObject("Guardian-sealed treasure vault perimeter");
        vaultBarrier.transform.SetParent(transform, false);
        AddVaultWall(new Vector3(-204f, -1f, 344f), new Vector3(42f, 50f, 1f));
        AddVaultWall(new Vector3(-204f, -1f, 388f), new Vector3(42f, 50f, 1f));
        AddVaultWall(new Vector3(-225f, -1f, 366f), new Vector3(1f, 50f, 45f));
        AddVaultWall(new Vector3(-183f, -1f, 366f), new Vector3(1f, 50f, 45f));
        vaultBarrier.SetActive(false);
        UpdateVaultBarrier();
    }
    void AddVaultWall(Vector3 centre, Vector3 size)
    {
        var wall = new GameObject("Sealed vault boundary"); wall.transform.SetParent(vaultBarrier.transform, false);
        wall.transform.position = centre; wall.AddComponent<BoxCollider>().size = size;
    }
    void UpdateVaultBarrier()
    {
        if (!vaultBarrier || !hero) return;
        if (!vaultWallAdjusted)
        {
            foreach (var wall in vaultBarrier.GetComponentsInChildren<BoxCollider>(true))
            {
                var position = wall.transform.position; position.y = -1f; wall.transform.position = position;
                var size = wall.size; size.y = 50f; wall.size = size;
            }
            vaultWallAdjusted = true;
        }
        Vector3 p = hero.transform.position;
        // A restored player already inside can always leave before the seal engages.
        bool inside = p.x > -225f && p.x < -183f && p.z > 344f && p.z < 388f;
        bool locked = progress.Current < TempleGuardianProgress.Objective.FindTempleKey;
        bool active = locked && (!inside || vaultBarrier.activeSelf);
        if (vaultBarrier.activeSelf != active) vaultBarrier.SetActive(active);
        if (active && Time.time >= nextVaultNotice)
        {
            float dx = Mathf.Max(-225f - p.x, 0f, p.x + 183f);
            float dz = Mathf.Max(344f - p.z, 0f, p.z - 388f);
            if (!inside && dx < 2f && dz < 2f)
            {
                nextVaultNotice = Time.time + 5f;
                Notify("இரு காவலர்களையும் வென்ற பின்னரே மறைவறைக்குள் செல்ல முடியும்.", 3f);
            }
        }
    }
    void AttachGuardianDetails()
    {
        var parent=statues[0].transform.parent;
        var children=new System.Collections.Generic.List<Transform>();
        foreach(Transform child in parent) children.Add(child);
        for(int i=0;i<2;i++)
        {
            var pivot=new GameObject("Guardian mace swing pivot").transform;
            pivot.SetParent(statues[i].transform,true);
            float maceX=i==0?-264.07f:-255.91f;
            pivot.position=new Vector3(maceX,7.35f,278.75f); pivot.rotation=Quaternion.identity;
            macePivots[i]=pivot; maceRest[i]=pivot.localRotation;
        }
        foreach(var child in children)
        {
            if(child==statues[0].transform||child==statues[1].transform) continue;
            string n=child.name;
            if(n.StartsWith("Guardian pedestal")||n.StartsWith("Plinth")||n.StartsWith("Roundel")||n.StartsWith("Old moss")||n.StartsWith("Deep weathered")) continue;
            var renderer=child.GetComponent<Renderer>(); if(!renderer) continue;
            var center=renderer.bounds.center;
            int i=Mathf.Abs(center.x-originalPositions[0].x)<Mathf.Abs(center.x-originalPositions[1].x)?0:1;
            if(Mathf.Abs(center.x-originalPositions[i].x)>3f) continue;
            child.SetParent(n.StartsWith("Mace") ? macePivots[i] : statues[i].transform,true);
            if (n.StartsWith("Stone eye"))
            {
                for (int eye = 0; eye < 2; eye++) if (!guardianEyes[i, eye])
                {
                    guardianEyes[i, eye] = renderer;
                    guardianEyeRest[i, eye] = renderer.sharedMaterial;
                    if (!guardianEyeGlow && renderer.sharedMaterial)
                    {
                        // Unlit red stays red under the temple's bright warm
                        // lights, rather than washing out to white.
                        var eyeShader = Shader.Find("Universal Render Pipeline/Unlit");
                        if (!eyeShader) eyeShader = Shader.Find("Unlit/Color");
                        guardianEyeGlow = eyeShader ? new Material(eyeShader) : new Material(renderer.sharedMaterial);
                        guardianEyeGlow.name = "Guardian attack red eye glow";
                        if (guardianEyeGlow.HasProperty("_BaseColor")) guardianEyeGlow.SetColor("_BaseColor", new Color(.9f, .01f, .005f));
                        if (guardianEyeGlow.HasProperty("_Color")) guardianEyeGlow.SetColor("_Color", new Color(.9f, .01f, .005f));
                        if (guardianEyeGlow.HasProperty("_EmissionColor")) guardianEyeGlow.SetColor("_EmissionColor", Color.black);
                        guardianEyeGlow.DisableKeyword("_EMISSION");
                    }
                    break;
                }
            }
        }
    }
    void SetGuardianEyes(int i, bool glowing)
    {
        for (int eye = 0; eye < 2; eye++)
            if (guardianEyes[i, eye])
                guardianEyes[i, eye].sharedMaterial = glowing && guardianEyeGlow ? guardianEyeGlow : guardianEyeRest[i, eye];
        if (glowing && !guardianEyeLights[i] && guardianEyes[i, 0])
        {
            var glow = new GameObject("Guardian eye glow light");
            glow.transform.SetParent(guardianEyes[i, 0].transform, false);
            guardianEyeLights[i] = glow.AddComponent<Light>();
            guardianEyeLights[i].type = LightType.Point;
            guardianEyeLights[i].color = new Color(1f, .03f, .01f);
            guardianEyeLights[i].range = 1.3f;
            guardianEyeLights[i].intensity = .3f;
        }
        if (guardianEyeLights[i]) guardianEyeLights[i].enabled = glowing;
    }
    void ShowSlamWarning()
    {
        if (!slamWarning)
        {
            slamWarning=GameObject.CreatePrimitive(PrimitiveType.Cylinder); slamWarning.name="Guardian slam warning";
            var c=slamWarning.GetComponent<Collider>(); if(c)c.enabled=false;
            slamWarning.transform.localScale=new Vector3(4.2f,.025f,4.2f);
            var renderer=slamWarning.GetComponent<Renderer>();var block=new MaterialPropertyBlock();
            block.SetColor("_BaseColor",new Color(1f,.36f,.03f));block.SetColor("_Color",new Color(1f,.36f,.03f));renderer.SetPropertyBlock(block);
        }
        float diameter = heavyGuardianAttack ? 6.2f : 4.4f;
        slamWarning.transform.localScale=new Vector3(diameter,.025f,diameter);
        slamWarning.transform.position=slamTarget+Vector3.up*.04f; slamWarning.SetActive(true);
    }
    void AttachGuardianColliders()
    {
        guardianStairTops.Clear();
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
            if(r.name!="Great mossy entrance stair" && r.name!="Great wing broad worn entrance stair" && r.name!="Worn entrance stone step" && r.name!="Stair top stone landing")continue;
            var b=r.bounds;
            if(Horizontal(b.center,entrance.transform.position)<35f && b.size.y<2f)guardianStairTops.Add(b);
        }
        var root=GameObject.Find("AADTHI - Temple gateway solid collision");
        if(!root) return;
        foreach(var col in root.GetComponentsInChildren<BoxCollider>())
        {
            if(col.name!="Guardian statue") continue;
            int i=Mathf.Abs(col.bounds.center.x-statues[0].bounds.center.x)<Mathf.Abs(col.bounds.center.x-statues[1].bounds.center.x)?0:1;
            guardianColliders[i]=col; colliderOrigins[i]=col.transform.position;
        }
        for(int i=0;i<2;i++)
        {
            var b=statues[i].bounds;
            if (GroundHeight(new Vector3(b.center.x, b.min.y, b.center.z),out var y)) baseGroundHeight[i]=y;
            else baseGroundHeight[i]=b.min.y;
        }
    }
    bool GroundHeight(Vector3 point,out float height)
    {
        height=float.NegativeInfinity;
        foreach(var hit in Physics.RaycastAll(point+Vector3.up*1.2f,Vector3.down,4f,~0,QueryTriggerInteraction.Ignore))
        {
            if(hit.normal.y<.65f || hit.point.y>point.y+.65f || hit.collider.GetComponentInParent<AadthiHeroMovement>()) continue;
            if(hit.collider.name=="Guardian statue" || hit.collider.name=="Guardian broken stone fragment" || hit.collider.transform.IsChildOf(transform) || hit.collider.gameObject==seal) continue;
            if(hit.point.y>height) height=hit.point.y;
        }
        // Some authored stair treads are visible but have no separate physics
        // collider. Include their surface when locating a guardian's feet.
        foreach(var b in guardianStairTops)
            if(point.x>=b.min.x && point.x<=b.max.x && point.z>=b.min.z && point.z<=b.max.z &&
               b.max.y<=point.y+.65f && b.max.y>=point.y-2.8f && b.max.y>height)height=b.max.y;
        return !float.IsNegativeInfinity(height);
    }
    void MoveGuardian(int i)
    {
        var skeleton = skeletonGuardians[i];
        if (!guardianColliders[i] || !skeleton) return;
        Vector3 heroPosition=hero.transform.position;
        if(Horizontal(heroPosition, entrance.transform.position)>30f) return;
        Vector3 direction=Vector3.ProjectOnPlane(heroPosition-skeleton.transform.position,Vector3.up);
        if(direction.sqrMagnitude<.001f) return;
        if(GuardianDistance(i,heroPosition)<2.35f) return;
        Vector3 candidate=skeleton.transform.position+direction.normalized*(2.25f*Time.deltaTime);
        candidate.x=Mathf.Clamp(candidate.x,-267f,-253f);
        candidate.z=Mathf.Clamp(candidate.z,253f,279f);
        if(!GroundHeight(candidate,out var ground)) return;
        candidate.y=ground;
        int other = 1 - i;
        if (guardianColliders[other] && guardianColliders[other].enabled)
        {
            var projected = guardianColliders[i].bounds;
            projected.center += candidate - skeleton.transform.position;
            projected.Expand(.08f);
            if (projected.Intersects(guardianColliders[other].bounds)) return;
        }
        skeleton.transform.position=candidate;
        guardianColliders[i].transform.position=candidate+Vector3.up*(skeleton.Height*.5f);
    }
    float GuardianDistance(int i, Vector3 pos)
    {
        if (i < 0 || i >= statues.Length || !statues[i]) return float.PositiveInfinity;
        var b = skeletonGuardians[i] ? skeletonGuardians[i].CombatBounds : statues[i].bounds;
        Vector3 closest = new Vector3(Mathf.Clamp(pos.x,b.min.x,b.max.x),pos.y,Mathf.Clamp(pos.z,b.min.z,b.max.z));
        return Horizontal(pos,closest);
    }
    public bool TryGuardianStrike(Vector3 position, Vector3 direction, float reach, float damage)
    {
        if (!ready) return false;
        int target=-1;float nearest=reach;
        for(int i=0;i<2;i++)
        {
            if(health[i]<=0 || !statues[i])continue;var b=skeletonGuardians[i] ? skeletonGuardians[i].CombatBounds : statues[i].bounds;
            Vector3 p=new Vector3(Mathf.Clamp(position.x,b.min.x,b.max.x),position.y,Mathf.Clamp(position.z,b.min.z,b.max.z));
            Vector3 delta=p-position;delta.y=0;float d=delta.magnitude;
            if(d<nearest && (d<.2f || Vector3.Angle(direction,delta)<75f)){target=i;nearest=d;}
        }
        if(target<0)return false;
        var hitBounds = skeletonGuardians[target] ? skeletonGuardians[target].CombatBounds : statues[target].bounds;
        AadthiEncounterAudio.Play(hitBounds.ClosestPoint(position+Vector3.up),AadthiEncounterAudio.Cue.MetalStone,.9f);
        if(!progress.BladeClaimed || !specialEquipped || !GuardianFightActive)
        { Notify("இந்தக் காவலர்களை வெல்ல பழங்கால வாளைத் தேடுங்கள்.",3);return true; }
        DamageGuardian(target,damage);
        return true;
    }
    public int ApplyLightningAt(Vector3 position,float radius)
    {
        if(!GuardianFightActive)return 0;
        int hits=0;
        for(int i=0;i<statues.Length;i++)
        {
            if(!statues[i] || health[i]<=0f)continue;
            var b=skeletonGuardians[i] ? skeletonGuardians[i].CombatBounds : statues[i].bounds;
            Vector3 p=new Vector3(Mathf.Clamp(position.x,b.min.x,b.max.x),position.y,Mathf.Clamp(position.z,b.min.z,b.max.z));
            if((p-position).sqrMagnitude>radius*radius || position.y<b.min.y-3f || position.y>b.max.y+3f)continue;
            DamageGuardian(i,GuardianMaxHealth*.12f);hits++;
        }
        return hits;
    }
    void DamageGuardian(int target,float damage)
    {
        health[target]=Mathf.Max(0,health[target]-damage);
        if (statues[target] && guardianRestScale[target] == Vector3.zero)
            guardianRestScale[target] = statues[target].transform.localScale;
        guardianHitVersion[target]++;
        if(health[target]<=0)
        {
            if (skeletonGuardians[target]) AadthiEncounterAudio.Play(skeletonGuardians[target].CombatBounds.center, AadthiEncounterAudio.Cue.BoneDeath, .9f);
            if (guardianColliders[target]) guardianColliders[target].enabled=false;
            SetGuardianEyes(target, false);
            if(attacker==target){attacker=-1;if(slamWarning)slamWarning.SetActive(false); nextAction=Time.time+1f;}
            Vector3 keyFromStatue=skeletonGuardians[target] ? skeletonGuardians[target].CombatBounds.center : statues[target].bounds.center;
            if(skeletonGuardians[target])Destroy(skeletonGuardians[target].gameObject);
            keyFromStatue.y=hero.transform.position.y+.7f;
            progress.DefeatGuardian(target);Notify("ஒரு காவலன் வீழ்ந்தான்!",3);
            if(progress.Current==TempleGuardianProgress.Objective.FindTempleKey)
            {
                lastKeyPosition=keyFromStatue;hasKeyPosition=true;
                StartCoroutine(RevealTempleKey());
                Notify("இரு காவலர்களும் வீழ்ந்தனர். கோயில் சாவியைக் கண்டுபிடிக்கவும்.",8);
            }
        }
    }
    System.Collections.IEnumerator GuardianHitReaction(int index, int version)
    {
        Transform body = statues[index] ? statues[index].transform : null;
        if (!body) yield break;
        float elapsed = 0f;
        while (body && health[index] > 0f && guardianHitVersion[index] == version && elapsed < .42f)
        {
            elapsed += Time.deltaTime;
            float impact = Mathf.Sin(Mathf.Clamp01(elapsed / .42f) * Mathf.PI) * .035f;
            body.localScale = Vector3.Scale(guardianRestScale[index], new Vector3(1f + impact, 1f - impact, 1f + impact));
            yield return null;
        }
        if (body && guardianHitVersion[index] == version) body.localScale = guardianRestScale[index];
    }
    void SetAncientWeapon(bool equipped)
    {
        specialEquipped=equipped;
        if(!swordBlade)return;
        if(!originalBladeMaterial) originalBladeMaterial=swordBlade.sharedMaterial;
        if(!ancientBladeMaterial && originalBladeMaterial)
        {
            ancientBladeMaterial=new Material(originalBladeMaterial) { name="Ancient katana - runtime glow" };
            if(ancientBladeMaterial.HasProperty("_BaseColor")) ancientBladeMaterial.SetColor("_BaseColor",new Color(.72f,.49f,.29f));
            if(ancientBladeMaterial.HasProperty("_EmissionColor")) ancientBladeMaterial.SetColor("_EmissionColor",new Color(.28f,.065f,.018f));
            ancientBladeMaterial.EnableKeyword("_EMISSION");
        }
        if(originalBladeMaterial) swordBlade.sharedMaterial=equipped && ancientBladeMaterial ? ancientBladeMaterial : originalBladeMaterial;
        if(!bladeGlow)
        {
            bladeGlow=new GameObject("Ancient blade energy"); bladeGlow.transform.SetParent(swordBlade.transform,false);
            var light=bladeGlow.AddComponent<Light>(); light.type=LightType.Point;light.color=new Color(1f,.34f,.09f);light.range=1.4f;light.intensity=.38f;
            for(int i=0;i<5;i++)
            {
                var rune=GameObject.CreatePrimitive(PrimitiveType.Cube);rune.name="Glowing ancient rune";
                rune.transform.SetParent(bladeGlow.transform,false);
                rune.transform.localPosition=new Vector3(.018f,.16f+i*.085f,0f);
                rune.transform.localRotation=Quaternion.Euler(0,0,i%2==0?25f:-25f);
                rune.transform.localScale=new Vector3(.008f,.024f,.012f);
                var collider=rune.GetComponent<Collider>();if(collider)collider.enabled=false;
                if(ancientBladeMaterial)rune.GetComponent<Renderer>().sharedMaterial=ancientBladeMaterial;
            }
            var trailObj=new GameObject("Ancient blade attack trail");trailObj.transform.SetParent(bladeGlow.transform,false);
            trailObj.transform.localPosition=new Vector3(0,.62f,0);
            bladeTrail=trailObj.AddComponent<TrailRenderer>();bladeTrail.time=.18f;bladeTrail.startWidth=.14f;bladeTrail.endWidth=.01f;bladeTrail.minVertexDistance=.04f;
            bladeTrail.startColor=new Color(1f,.55f,.18f,.65f);bladeTrail.endColor=new Color(.65f,.12f,.035f,0f);bladeTrail.emitting=false;
            var shader=Shader.Find("Sprites/Default");
            if(shader){trailMaterial=new Material(shader){name="Ancient blade trail"};bladeTrail.sharedMaterial=trailMaterial;}
        }
        bladeGlow.SetActive(equipped && hero.IsKatanaDrawn);
        if(bladeTrail&&!equipped){bladeTrail.emitting=false;bladeTrail.Clear();}
    }
    System.Collections.IEnumerator RevealTempleKey()
    {
        yield return new WaitForSeconds(.6f);
        if(progress.Current==TempleGuardianProgress.Objective.FindTempleKey && !templeKey)SpawnTempleKey(lastKeyPosition);
    }
    void SpawnTempleKey(Vector3 at)
    {
        if(templeKey)return;
        templeKey=new GameObject("Ancient temple key");templeKey.transform.SetParent(transform,false);templeKey.transform.position=at;
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        if(shader){templeKeyMaterial=new Material(shader){color=new Color(.70f,.43f,.12f)};if(templeKeyMaterial.HasProperty("_Metallic"))templeKeyMaterial.SetFloat("_Metallic",.65f);if(templeKeyMaterial.HasProperty("_Smoothness"))templeKeyMaterial.SetFloat("_Smoothness",.32f);}
        // A ring and a toothed shaft, deliberately free of collision so debris cannot trap the pickup.
        for(int i=0;i<14;i++)
        {
            float a=i*Mathf.PI*2f/14f;var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);part.name="Key ring";part.transform.SetParent(templeKey.transform,false);
            part.transform.localPosition=new Vector3(Mathf.Cos(a)*.16f,.17f+Mathf.Sin(a)*.16f,0);part.transform.localScale=Vector3.one*.075f;
            var c=part.GetComponent<Collider>();if(c)c.enabled=false;if(templeKeyMaterial)part.GetComponent<Renderer>().sharedMaterial=templeKeyMaterial;
        }
        var shaft=GameObject.CreatePrimitive(PrimitiveType.Cylinder);shaft.name="Key shaft";shaft.transform.SetParent(templeKey.transform,false);shaft.transform.localPosition=new Vector3(0,-.14f,0);shaft.transform.localScale=new Vector3(.07f,.17f,.07f);if(shaft.GetComponent<Collider>())shaft.GetComponent<Collider>().enabled=false;if(templeKeyMaterial)shaft.GetComponent<Renderer>().sharedMaterial=templeKeyMaterial;
        for(int i=0;i<2;i++){var tooth=GameObject.CreatePrimitive(PrimitiveType.Cube);tooth.name="Key tooth";tooth.transform.SetParent(templeKey.transform,false);tooth.transform.localPosition=new Vector3(.07f,-.23f-i*.07f,0);tooth.transform.localScale=new Vector3(.16f,.045f,.07f);if(tooth.GetComponent<Collider>())tooth.GetComponent<Collider>().enabled=false;if(templeKeyMaterial)tooth.GetComponent<Renderer>().sharedMaterial=templeKeyMaterial;}
    }
    bool TryUnlockTemple()
    {
        if(progress.Current!=TempleGuardianProgress.Objective.UnlockTempleDoor || keyTurning)return false;
        if(!entrance || !entrance.CanInteract()){Notify("கோயில் சாவியை நுழைவுக் கதவுக்குக் கொண்டு செல்லவும்.",3);return false;}
        var motor=hero?hero.GetComponent<CharacterController>():null;
        if(!motor || !motor.enabled || !(motor.isGrounded || hero.HasGroundSupport)){Notify("சாவியைப் பயன்படுத்த உறுதியான தரையில் நில்லுங்கள்.",3);return false;}
        if(hero.IsKatanaBusy){Notify("தற்போதைய செயலை முதலில் முடிக்கவும்.",2);return false;}
        StartCoroutine(UseTempleKey());return true;
    }
    System.Collections.IEnumerator UseTempleKey()
    {
        keyTurning=true;keyReachWeight=0f;bool finished=false;bool wasBlocked=hero.UiInputBlocked;
        var motor=hero.GetComponent<CharacterController>();var follow=hero.view?hero.view.GetComponent<AadthiFollowCamera>():null;
        if(!follow && Camera.main)follow=Camera.main.GetComponent<AadthiFollowCamera>();
        try
        {
            // Keep the key hand free: first return a drawn katana to its sheath.
            if(hero.IsKatanaDrawn)
            {
                hero.ToggleKatana();hero.UiInputBlocked=true;
                float waited=0f;
                while(hero && !hero.IsDead && hero.IsKatanaBusy && waited<4f){waited+=Time.deltaTime;yield return null;}
                if(!hero || hero.IsDead || hero.IsKatanaDrawn)yield break;
            }
            else hero.UiInputBlocked=true;
            if(!templeKey){SpawnTempleKey(entrance.transform.position);if(!templeKey)yield break;}
            templeKey.SetActive(true);templeKey.transform.localScale=Vector3.one*.6f;
            keyCamera=Camera.main;keyFollow=follow;keyCameraBlend=0f;
            if(keyCamera)
            {
                keyCameraStart=keyCamera.transform.position;keyCameraStartRotation=keyCamera.transform.rotation;keyCursorLock=Cursor.lockState;
                if(keyFollow){keyFollowWasEnabled=keyFollow.enabled;keyFollow.enabled=false;}
            }
            Vector3 inward=Vector3.ProjectOnPlane(entrance.transform.forward,Vector3.up).normalized;
            if(inward.sqrMagnitude<.01f)inward=Vector3.forward;
            Vector3 lockPoint=entrance.transform.position+entrance.transform.right*.22f+Vector3.up*1.34f-inward*.15f;
            MakeDoorKeyhole(lockPoint,inward);
            Vector3 stand=lockPoint-inward*.80f;stand.y=hero.transform.position.y;
            Vector3 offset=Vector3.ProjectOnPlane(stand-hero.transform.position,Vector3.up);
            float approach=Mathf.Clamp(offset.magnitude/1.7f,.45f,2.4f),duration=approach+2.0f,elapsed=0f;
            var right=hero.animator && hero.animator.isHuman?hero.animator.GetBoneTransform(HumanBodyBones.RightHand):null;
            while(elapsed<duration)
            {
                if(!hero || hero.IsDead || !entrance || !templeKey || !motor || !motor.enabled)yield break;
                elapsed+=Time.deltaTime;
                Vector3 step=Vector3.ProjectOnPlane(stand-hero.transform.position,Vector3.up);
                if(elapsed<approach && step.sqrMagnitude>.0004f)motor.Move(Vector3.ClampMagnitude(step,Time.deltaTime*2.2f));
                Vector3 face=Vector3.ProjectOnPlane(lockPoint-hero.transform.position,Vector3.up);
                if(face.sqrMagnitude>.001f)hero.transform.rotation=Quaternion.RotateTowards(hero.transform.rotation,Quaternion.LookRotation(face),480f*Time.deltaTime);
                if(follow && follow.enabled)follow.FaceInteraction(Quaternion.Euler(0f,32f,0f)*face);
                float reach=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(approach*.55f,approach+.35f,elapsed));
                float release=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(duration-.32f,duration,elapsed));
                keyReachWeight=reach*(1f-release);
                Vector3 from=right?right.position:hero.transform.position+Vector3.up*1.2f+hero.transform.right*.25f;
                Vector3 inserted=lockPoint-inward*(.29f*.6f);
                templeKey.transform.position=Vector3.Lerp(from,inserted,reach);
                float turn=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(approach+.45f,approach+1.40f,elapsed));
                Quaternion keyFacing=Quaternion.LookRotation(inward,Vector3.up)*Quaternion.Euler(-90f,0f,0f);
                templeKey.transform.rotation=keyFacing*Quaternion.AngleAxis(turn*70f,Vector3.up);
                yield return null;
            }
            if(hero && !hero.IsDead && progress.UnlockTempleDoor())
            {templeBatPending=true;OpenEntrance();Notify("கோயில் கதவு திறக்கிறது",5);finished=true;}
        }
        finally
        {
            keyReachWeight=0f;keyTurning=false;
            if(keyCamera){keyCamera.transform.position=keyCameraStart;keyCamera.transform.rotation=keyCameraStartRotation;}
            if(keyFollow){keyFollow.enabled=keyFollowWasEnabled;if(keyFollowWasEnabled && keyCursorLock==CursorLockMode.Locked && Application.isFocused)keyFollow.CaptureCursor();}
            keyCamera=null;keyFollow=null;
            if(templeKey){if(finished){Destroy(templeKey);templeKey=null;}else {templeKey.SetActive(false);templeKey.transform.localScale=Vector3.one;}}
            if(!finished && keyholePlate){Destroy(keyholePlate);keyholePlate=null;}
            if(hero && !hero.IsDead)hero.UiInputBlocked=wasBlocked;
        }
    }
    void MakeDoorKeyhole(Vector3 position,Vector3 inward)
    {
        if(keyholePlate || !entrance || !entrance.rightPanel)return;
        keyholePlate=GameObject.CreatePrimitive(PrimitiveType.Cube);keyholePlate.name="Temple keyhole plate";
        keyholePlate.transform.SetParent(entrance.rightPanel,true);keyholePlate.transform.position=position+inward*.015f;
        keyholePlate.transform.rotation=Quaternion.LookRotation(inward,Vector3.up);
        var scale=entrance.rightPanel.lossyScale;
        keyholePlate.transform.localScale=new Vector3(.18f/Mathf.Abs(scale.x),.23f/Mathf.Abs(scale.y),.025f/Mathf.Abs(scale.z));
        var collider=keyholePlate.GetComponent<Collider>();if(collider)collider.enabled=false;
        var renderer=keyholePlate.GetComponent<Renderer>();if(templeKeyMaterial)renderer.sharedMaterial=templeKeyMaterial;
        var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",new Color(.18f,.11f,.045f));block.SetColor("_Color",new Color(.18f,.11f,.045f));renderer.SetPropertyBlock(block);
        var slot=GameObject.CreatePrimitive(PrimitiveType.Cube);slot.name="Temple keyhole";slot.transform.SetParent(keyholePlate.transform,false);
        slot.transform.localPosition=new Vector3(0,0,-.55f);slot.transform.localScale=new Vector3(.18f,.40f,.25f);
        var slotCollider=slot.GetComponent<Collider>();if(slotCollider)slotCollider.enabled=false;
        var slotRenderer=slot.GetComponent<Renderer>();if(templeKeyMaterial)slotRenderer.sharedMaterial=templeKeyMaterial;
        var dark=new MaterialPropertyBlock();dark.SetColor("_BaseColor",new Color(.025f,.02f,.012f));dark.SetColor("_Color",new Color(.025f,.02f,.012f));slotRenderer.SetPropertyBlock(dark);
    }
    void OpenEntrance() { if(seal)seal.SetActive(false);if(entrance)entrance.OpenForMission(); }
    static float Horizontal(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
    bool TryDiscoverEntrance(Vector3 position)
    {
        // Let the player finish watching the outer gate before this alert starts.
        // Advancing the objective makes it once-only, including restored saves.
        if(progress.Current!=TempleGuardianProgress.Objective.InvestigateEntrance || !hero ||
            hero.UiInputBlocked || hero.CinematicMovementLocked || AadthiGateOpeningCinematic.IsAnyPlaying || !approach || !entrance)return false;
        if(!approach.Opening && approach.OpenFraction<=.18f && Horizontal(position,entrance.transform.position)>=15f)return false;
        if(!progress.DiscoverEntrance())return false;
        Notify(AncientSwordWarning,12f);
        return true;
    }
    void Notify(string message,float seconds){notice=message;noticeUntil=Time.time+seconds;}

    void BuildSeal()
    {
        seal=new GameObject("Guardian magic seal");seal.transform.position=entrance.transform.position+Vector3.up*4f;
        var box=seal.AddComponent<BoxCollider>();box.size=new Vector3(7.4f,8f,.65f);
        Color glow = new Color(.18f,.75f,.38f);
        MakeCube("Seal left",new Vector3(-3.6f,0,0),new Vector3(.12f,8f,.18f),seal.transform,glow).GetComponent<Collider>().enabled=false;
        MakeCube("Seal right",new Vector3(3.6f,0,0),new Vector3(.12f,8f,.18f),seal.transform,glow).GetComponent<Collider>().enabled=false;
        MakeCube("Seal top",new Vector3(0,3.9f,0),new Vector3(7.3f,.12f,.18f),seal.transform,glow).GetComponent<Collider>().enabled=false;
    }
    void BuildShrine()
    {
        shrine=new GameObject("Ancient broken bridge shrine");shrine.transform.position=ShrinePosition;
        var wheelsRoot = new GameObject("Bridge control wheels"); wheelsRoot.transform.SetParent(shrine.transform,false);
        for(int i=0;i<3;i++)
        {
            Vector3 p = new Vector3((i-1)*3f, .75f, 0f);
            var stand = MakeCube("Wheel stand " + (i+1),p,new Vector3(.65f,1.5f,.65f),wheelsRoot.transform,new Color(.28f,.25f,.20f));
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder); wheel.name="Stone wheel " + (i+1);
            wheel.transform.SetParent(wheelsRoot.transform,false);wheel.transform.localPosition=p+Vector3.up*.8f;
            wheel.transform.localRotation=Quaternion.Euler(90f,0f,0f);wheel.transform.localScale=new Vector3(.95f,.12f,.95f);
            if (statues[0] && statues[0].sharedMaterial) wheel.GetComponent<Renderer>().sharedMaterial=statues[0].sharedMaterial;
            bridgeWheels[i]=wheel.transform;
            for(int spoke=0;spoke<4;spoke++)
            {
                var bar=MakeCube("Wheel spoke",new Vector3(0,1.08f,0),new Vector3(.09f,.18f,.80f),wheel.transform,new Color(.72f,.53f,.25f));
                bar.transform.localRotation=Quaternion.Euler(0f,spoke*45f,0f);
                bar.GetComponent<Collider>().enabled=false;
            }
            var text=new GameObject("Wheel symbol");text.transform.SetParent(wheelsRoot.transform,false);text.transform.localPosition=p+new Vector3(0,1.48f,.27f);AadthiTamilGUI.WorldLabel(text.transform,BridgeSymbols[i],Vector3.zero,Quaternion.identity,new Vector2(.9f,.25f),new Color(1f,.86f,.45f));bridgeWheelLabels[i]=text.transform;
        }
        for(int i=0;i<bridgeDecks.Length;i++)
        {
            // Overlapping round tops keep the restored zigzag route walkable.
            var deck=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            deck.name="Rising round bridge stone "+(i+1);deck.transform.SetParent(shrine.transform,false);
            deck.transform.localPosition=new Vector3((i%2==0?-.65f:.65f),-2f,-5.6f-i*3f);
            deck.transform.localScale=new Vector3(4f,.3f,4f);ApplyBridgeStone(deck);
            var primitiveCollider=deck.GetComponent<Collider>();if(primitiveCollider){primitiveCollider.enabled=false;Destroy(primitiveCollider);}
            var collider=deck.AddComponent<MeshCollider>();collider.sharedMesh=deck.GetComponent<MeshFilter>().sharedMesh;collider.convex=true;
            bridgeDecks[i]=deck.transform;
        }
        ApplyBridgeStone(MakeCube("Blade shrine island",new Vector3(0,.2f,-24f),new Vector3(5f,.65f,4f),shrine.transform,new Color(.33f,.31f,.27f)));
        relic=new GameObject("Ancient blade reliquary"); relic.transform.SetParent(shrine.transform,false); relic.transform.localPosition=new Vector3(0,.55f,-24f);
        BuildAncientSwordStone(relic.transform);
        relicBlade=new GameObject("Sword in stone").transform; relicBlade.SetParent(relic.transform,false);
        BuildRelicSword();
        relic.SetActive(false);
    }
    void BuildRelicSword()
    {
        Transform blade=null;
        if(hero)foreach(var part in hero.GetComponentsInChildren<Transform>(true))
            if(part.name=="Katana Blade" && part.parent){blade=part;break;}
        if(!blade){Debug.LogWarning("Ancient sword: hero katana model was not found.");return;}
        var model=Instantiate(blade.parent.gameObject,relicBlade,false);
        model.name="Ancient sword model";model.SetActive(true);
        // The shrine can be built before the player's visual installer runs.
        // Install the same sword explicitly rather than relying on a cloned component.
        AadthiDarkKatanaVisual.Attach(model.transform);
        model.transform.localPosition=new Vector3(0,1.25f,0);
        model.transform.localRotation=Quaternion.Euler(0,0,180f);
        model.transform.localScale=Vector3.one*1.5f;
        foreach(var part in model.GetComponentsInChildren<Transform>(true)) {
            if(part.name=="Katana Handle")relicHandle=part;
            else if(part.name=="Katana Palm Socket" || (!relicPalmSocket && part.name=="Katana Grip"))relicPalmSocket=part;
            else if(part.name=="BladeSpine_05")relicSwordTip=part;
        }
    }
    // A fractured relic stone with shallow geometric carvings, rather than a plain cube.
    // The original-sized invisible collision volume preserves the sword interaction position.
    void BuildAncientSwordStone(Transform parent)
    {
        var collision=MakeCube("Relic stone collision",new Vector3(0,.4f,0),new Vector3(.8f,.8f,.8f),parent,Color.white);
        collision.GetComponent<Renderer>().enabled=false;
        const int sides=12;
        float[] heights={.02f,.16f,.43f,.65f,.79f};
        float[] widths={.40f,.48f,.46f,.40f,.32f};
        var points=new Vector3[sides*heights.Length+2];var uv=new Vector2[points.Length];
        var triangles=new System.Collections.Generic.List<int>();
        for(int row=0;row<heights.Length;row++)for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.PI*2f/sides;
            float chip=1f+.065f*Mathf.Sin(i*2.31f+row*1.77f)+.035f*Mathf.Cos(i*3.9f-row);
            float y=heights[row]+(row==0||row==heights.Length-1 ? 0f : .018f*Mathf.Sin(i*2.1f+row));
            points[row*sides+i]=new Vector3(Mathf.Cos(a)*widths[row]*chip,y,Mathf.Sin(a)*widths[row]*chip);
            uv[row*sides+i]=new Vector2((float)i/sides,heights[row]*1.4f);
            if(row<heights.Length-1)
            {
                int n=(i+1)%sides,v=row*sides+i,w=row*sides+n;
                triangles.Add(v);triangles.Add(v+sides);triangles.Add(w);
                triangles.Add(w);triangles.Add(v+sides);triangles.Add(w+sides);
            }
        }
        int bottom=points.Length-2,top=points.Length-1;points[bottom]=new Vector3(0,.02f,0);points[top]=new Vector3(0,.79f,0);
        for(int i=0;i<sides;i++)
        {
            int n=(i+1)%sides,v=(heights.Length-1)*sides;
            triangles.Add(bottom);triangles.Add(i);triangles.Add(n);
            triangles.Add(top);triangles.Add(v+n);triangles.Add(v+i);
        }
        relicStoneMesh=new Mesh{name="Weathered ancient sword stone"};relicStoneMesh.vertices=points;relicStoneMesh.uv=uv;
        relicStoneMesh.triangles=triangles.ToArray();relicStoneMesh.RecalculateNormals();relicStoneMesh.RecalculateBounds();
        var rock=new GameObject("Weathered carved sword stone");rock.transform.SetParent(parent,false);
        rock.AddComponent<MeshFilter>().sharedMesh=relicStoneMesh;var rockRenderer=rock.AddComponent<MeshRenderer>();
        if(statues[0] && statues[0].sharedMaterial)rockRenderer.sharedMaterial=statues[0].sharedMaterial;
        else { var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");if(shader)rockRenderer.material=new Material(shader){color=new Color(.34f,.33f,.28f)}; }
        // Broken seams and small geometric symbols resemble shallow ancient chisel marks.
        Color shadow=new Color(.105f,.115f,.095f), patina=new Color(.38f,.34f,.21f);
        for(int face=0;face<8;face++)
        {
            float angle=face*Mathf.PI*2f/8f+.12f;Vector3 normal=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            Quaternion facing=Quaternion.LookRotation(normal,Vector3.up);
            Vector3 center=normal*.446f+Vector3.up*.39f;
            AddStoneMark(parent,"Carved symbol stem",center,new Vector3(.018f,.15f,.012f),facing,patina);
            AddStoneMark(parent,"Carved symbol branch",center+facing*new Vector3(.034f,.025f,.002f),new Vector3(.016f,.09f,.012f),facing*Quaternion.Euler(0,0,48),patina);
            AddStoneMark(parent,"Carved symbol notch",center+facing*new Vector3(-.027f,-.025f,.002f),new Vector3(.013f,.065f,.012f),facing*Quaternion.Euler(0,0,-48),shadow);
        }
        for(int i=0;i<12;i++)
        {
            float angle=i*Mathf.PI*2f/12f;Vector3 n=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            var mark=MakeCube("Worn crown engraving",n*.22f+Vector3.up*.797f,new Vector3(.018f,.008f,.055f),parent,patina);
            mark.transform.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);mark.GetComponent<Collider>().enabled=false;
        }
        for(int i=0;i<5;i++)
        {
            float angle=i*Mathf.PI*2f/5f+.3f;Vector3 n=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            var crack=MakeCube("Fracture in stone crown",n*.135f+Vector3.up*.798f,new Vector3(.012f,.008f,.20f),parent,shadow);
            crack.transform.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg+12f,0);crack.GetComponent<Collider>().enabled=false;
        }
    }
    static void AddStoneMark(Transform parent,string name,Vector3 position,Vector3 size,Quaternion rotation,Color color)
    {
        var mark=MakeCube(name,position,size,parent,color);mark.transform.localRotation=rotation;mark.GetComponent<Collider>().enabled=false;
    }
    void ApplyBridgeStone(GameObject block)
    {
        if(!statues[0] || !statues[0].sharedMaterial) return;
        var renderer=block.GetComponent<Renderer>();
        renderer.sharedMaterial=statues[0].sharedMaterial;
        renderer.SetPropertyBlock(null);
    }
    void ResetBridge()
    {
        bridgeStep=0; bridgeDeadline=0f;
        Array.Clear(bridgeStonePassed,0,bridgeStonePassed.Length);
        currentBridgeStone=-1;
        for(int i=0;i<bridgeWheels.Length;i++) if(bridgeWheels[i]) bridgeWheels[i].localRotation=Quaternion.Euler(90f,0f,0f);
    }
    System.Collections.IEnumerator TurnBridgeWheel(int index)
    {
        wheelTurning=true;activeWheel=bridgeWheels[index];wheelReachWeight=0f;
        AadthiEncounterAudio.Play(activeWheel.position,AadthiEncounterAudio.Cue.StoneTurn,.85f);
        hero.UiInputBlocked=true;
        var motor=hero.GetComponent<CharacterController>();
        var cameraFollow=hero.view ? hero.view.GetComponent<AadthiFollowCamera>() : null;
        if(!cameraFollow && Camera.main) cameraFollow=Camera.main.GetComponent<AadthiFollowCamera>();
        Quaternion start=activeWheel.localRotation;
        Vector3 fromWheel=Vector3.ProjectOnPlane(hero.transform.position-activeWheel.position,Vector3.up);
        if(fromWheel.sqrMagnitude<.01f) fromWheel=Vector3.forward;
        Vector3 target=activeWheel.position+fromWheel.normalized*.92f;
        try
        {
            float elapsed=0f;
            while(elapsed<1.8f)
            {
                if(!hero || hero.IsDead || !activeWheel || !motor || !motor.enabled) yield break;
                elapsed+=Time.deltaTime;
                float reach=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/.30f));
                wheelReachWeight=reach*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.55f,1.8f,elapsed)));
                Vector3 step=Vector3.ProjectOnPlane(target-hero.transform.position,Vector3.up);
                if(elapsed<.45f && step.sqrMagnitude>.001f) motor.Move(Vector3.ClampMagnitude(step,Time.deltaTime*2.2f));
                Vector3 face=Vector3.ProjectOnPlane(activeWheel.position-hero.transform.position,Vector3.up);
                if(face.sqrMagnitude>.001f) hero.transform.rotation=Quaternion.RotateTowards(hero.transform.rotation,Quaternion.LookRotation(face),540f*Time.deltaTime);
                if(cameraFollow) cameraFollow.FaceInteraction(face);
                float spin=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,1.55f,elapsed));
                activeWheel.localRotation=start*Quaternion.AngleAxis(270f*spin,Vector3.up);
                yield return null;
            }
            if(bridgeStep>0 && Time.time>=bridgeDeadline) { ResetBridge(); Notify("நேரம் முடிந்தது. பாலத்தை உயர்த்தச் சக்கரங்களை மீண்டும் திருப்பவும்.",4); yield break; }
            if(index!=BridgeOrder[bridgeStep]) { ResetBridge(); Notify("சக்கரங்கள் மீண்டும் பழைய நிலைக்குத் திரும்பின. C அழுத்திக் குறிப்பைப் படித்து மீண்டும் முயற்சிக்கவும்.",4); yield break; }
            if(bridgeStep==0) bridgeDeadline=Time.time+BridgeTime;
            bridgeStep++;
            AadthiEncounterAudio.Play(activeWheel.position,AadthiEncounterAudio.Cue.StoneBridge,.8f);
            Notify(bridgeStep<3 ? BridgeSymbols[index]+" கல் பதிலளிக்கிறது. குறிப்பைப் பின்பற்றவும்." : "பாலம் உயர்கிறது! நேரம் முடிவதற்குள் கடக்கவும்.",4);
        }
        finally
        {
            wheelReachWeight=0f;activeWheel=null;wheelTurning=false;
            if(hero && !hero.IsDead) hero.UiInputBlocked=false;
        }
    }
    System.Collections.IEnumerator ClaimAncientBlade()
    {
        bladeClaiming=true;bladeReachWeight=0f;bladeEffort=0f;hero.UiInputBlocked=true;
        // References added during a script reload are not populated until the
        // shrine is rebuilt, so reconnect the existing model when necessary.
        if (relicBlade && (!relicPalmSocket || !relicSwordTip))
            foreach (var part in relicBlade.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "Katana Palm Socket") relicPalmSocket = part;
                else if (part.name == "BladeSpine_05") relicSwordTip = part;
            }
        bladeWeather=AadthiBladeWeather.Begin(hero.transform);
        var motor=hero.GetComponent<CharacterController>();
        var cameraFollow=hero.view ? hero.view.GetComponent<AadthiFollowCamera>() : null;
        if(!cameraFollow && Camera.main)cameraFollow=Camera.main.GetComponent<AadthiFollowCamera>();
        Vector3 originalPosition=relicBlade.localPosition;Quaternion originalRotation=relicBlade.localRotation;
        Vector3 outward=Vector3.ProjectOnPlane(hero.transform.position-relic.transform.position,Vector3.up);
        if(outward.sqrMagnitude<.01f)outward=-hero.transform.forward;
        Vector3 target=relic.transform.position+outward.normalized*.73f;
        bool completed=false;
        try
        {
            float elapsed=0f;
            const float duration=4.3f;
            while(elapsed<duration)
            {
                if(!hero || hero.IsDead || !relicBlade || !motor || !motor.enabled)yield break;
                elapsed+=Time.deltaTime;
                Vector3 step=Vector3.ProjectOnPlane(target-hero.transform.position,Vector3.up);
                if(elapsed<.65f && step.sqrMagnitude>.0004f)motor.Move(Vector3.ClampMagnitude(step,Time.deltaTime*1.6f));
                Vector3 face=Vector3.ProjectOnPlane(relic.transform.position-hero.transform.position,Vector3.up);
                if(face.sqrMagnitude>.001f)hero.transform.rotation=Quaternion.RotateTowards(hero.transform.rotation,Quaternion.LookRotation(face),420f*Time.deltaTime);
                if(cameraFollow)cameraFollow.FaceInteraction(Quaternion.Euler(0f,58f,0f)*face);
                float reach=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.20f,.85f,elapsed));
                bladeReachWeight=reach;
                float strain=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.7f,1.1f,elapsed))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.35f,3.85f,elapsed)));
                bladeEffort=strain*(.65f+.35f*Mathf.Pow(Mathf.Sin(elapsed*4.2f),2f));
                float pull=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.30f,3.65f,elapsed));
                float shake=Mathf.Sin(elapsed*16f)*.012f*strain;
                relicBlade.localPosition=originalPosition+new Vector3(shake,.70f*pull,0f);
                relicBlade.localRotation=originalRotation*Quaternion.Euler(0f,0f,7f*pull+Mathf.Sin(elapsed*13f)*2f*strain);
                yield return null;
            }
            // Present the extracted blade diagonally with a bent right elbow;
            // the storm follows its actual tip without an overhead arm pose.
            if(hero.animator && hero.animator.isHuman && relicPalmSocket && relicSwordTip)
            {
                var shoulder=hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var elbow=hero.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                var hand=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
                if(shoulder && elbow && hand)
                {
                    Vector3 startPosition=relicBlade.position;
                    Quaternion startRotation=relicBlade.rotation;
                    Vector3 startGrip=relicPalmSocket.position;
                    Vector3 direction=relicSwordTip.position-startGrip;
                    // The right hand presents the blade slightly outwards,
                    // instead of holding it perfectly vertical over the head.
                    Vector3 raisedDirection=(Vector3.up+hero.transform.right*.62f+hero.transform.forward*.25f).normalized;
                    Quaternion raisedRotation=direction.sqrMagnitude>.0001f ? Quaternion.FromToRotation(direction,raisedDirection)*startRotation : startRotation;
                    float armLength=Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,hand.position);
                    bool struck=false;elapsed=0f;
                    const float ceremonyDuration=3.3f;
                    while(elapsed<ceremonyDuration)
                    {
                        if(!hero || hero.IsDead || !relicBlade || !motor || !motor.enabled)yield break;
                        elapsed+=Time.deltaTime;
                        float lift=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,1.15f,elapsed));
                        float lower=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.35f,ceremonyDuration,elapsed));
                        bladeRaiseWeight=lift*(1f-lower);
                        bladeEffort=0f;bladeReachWeight=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.05f,ceremonyDuration,elapsed));
                        Vector3 high=shoulder.position+Vector3.up*(armLength*.22f)+hero.transform.right*(armLength*.25f)+hero.transform.forward*(armLength*.55f);
                        Vector3 low=shoulder.position-Vector3.up*(armLength*.48f)+hero.transform.forward*(armLength*.38f);
                        Vector3 desiredGrip=Vector3.Lerp(Vector3.Lerp(startGrip,high,lift),low,lower);
                        Quaternion raisedPose=Quaternion.Slerp(startRotation,raisedRotation,lift);
                        relicBlade.SetPositionAndRotation(startPosition,Quaternion.Slerp(raisedPose,startRotation,lower*.65f));
                        relicBlade.position+=desiredGrip-relicPalmSocket.position;
                        Vector3 facing=Vector3.ProjectOnPlane(relic.transform.position-hero.transform.position,Vector3.up);
                        // Ease the view another twenty degrees around the hero
                        // during the raised-sword reveal; retain the camera's
                        // normal obstruction handling and player controls.
                        float orbit = 20f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 1.6f, elapsed));
                        if(cameraFollow && facing.sqrMagnitude>.001f)cameraFollow.FaceInteraction(Quaternion.Euler(0f,58f+orbit,0f)*facing);
                        if(!struck && elapsed>=1.35f)
                        { struck=true;if(bladeWeather)bladeWeather.StrikeBlade(relicSwordTip.position); }
                        yield return null;
                    }
                }
            }
            if(hero && !hero.IsDead && progress.Current==TempleGuardianProgress.Objective.ClaimBlade && progress.ClaimBlade())
            {
                SetAncientWeapon(true);
                bool equipped=hero.EquipClaimedKatana();
                relicBlade.gameObject.SetActive(false);completed=true;
                Notify(equipped ? "பழங்கால வாள் கிடைத்தது. கோயிலுக்குத் திரும்புங்கள்; V அழுத்தி வாளை மாற்றலாம்." : "பழங்கால வாள் கிடைத்தது. E அழுத்தி அதை எடுக்கவும்; V அழுத்தி வாளை மாற்றலாம்.",9);
            }
        }
        finally
        {
            if(bladeWeather) { if(completed) bladeWeather.KeepStorm(); else bladeWeather.Finish(); }
            bladeReachWeight=0f;bladeEffort=0f;bladeRaiseWeight=0f;bladeClaiming=false;
            if(!completed && relicBlade){relicBlade.localPosition=originalPosition;relicBlade.localRotation=originalRotation;}
            if(hero && !hero.IsDead)hero.UiInputBlocked=false;
        }
    }
    void LateUpdate()
    {
        var camera=Camera.main;
        if(keyTurning && keyCamera && hero && !hero.IsDead)
        {
            keyCameraBlend=Mathf.MoveTowards(keyCameraBlend,1f,Time.deltaTime*2.8f);
            float blend=Mathf.SmoothStep(0f,1f,keyCameraBlend);
            Vector3 focus=templeKey?templeKey.transform.position+Vector3.up*.08f:hero.transform.position+hero.transform.forward*.45f+Vector3.up*1.30f;
            Vector3 sideView=hero.transform.position+hero.transform.right*1.9f-hero.transform.forward*.50f+Vector3.up*1.55f;
            keyCamera.transform.position=Vector3.Lerp(keyCameraStart,sideView,blend);
            Vector3 direction=focus-keyCamera.transform.position;
            if(direction.sqrMagnitude>.001f)keyCamera.transform.rotation=Quaternion.Slerp(keyCameraStartRotation,Quaternion.LookRotation(direction,Vector3.up),blend);
        }
        if(camera) foreach(var label in bridgeWheelLabels) if(label)
        {
            Vector3 direction=label.position-camera.transform.position;
            direction.y=0f;
            if(direction.sqrMagnitude>.001f) label.rotation=Quaternion.LookRotation(direction,Vector3.up);
        }
        if(bladeClaiming && hero && !hero.IsDead && relicBlade && bladeReachWeight>0f && hero.animator && hero.animator.isHuman)
        {
            var chest=hero.animator.GetBoneTransform(HumanBodyBones.Chest);
            if(chest)chest.localRotation=chest.localRotation*Quaternion.Euler((10f+22f*bladeEffort)*bladeReachWeight,0f,Mathf.Sin(Time.time*8f)*2f*bladeEffort);
            var hips=hero.animator.GetBoneTransform(HumanBodyBones.Hips);
            if(hips)hips.localRotation=hips.localRotation*Quaternion.Euler(-8f*bladeEffort,0f,0f);
            // Follow the actual cloned handle while it shakes and rises; the hand
            // bone itself is behind the palm, so account for its grip offset.
            Vector3 grip=relicPalmSocket ? relicPalmSocket.position : relicHandle ? relicHandle.position : relicBlade.TransformPoint(new Vector3(0,1.39f,0));
            Vector3 axis=relicPalmSocket ? relicPalmSocket.up.normalized : relicHandle ? relicHandle.up.normalized : relicBlade.up;
            var handGrip=hero.animator.GetComponent<AadthiKatanaGrip>();
            if(!handGrip)handGrip=hero.animator.gameObject.AddComponent<AadthiKatanaGrip>();
            var right=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if(handGrip.Bind(hero.animator) && right) {
                right.rotation=Quaternion.Slerp(right.rotation,Quaternion.FromToRotation(handGrip.Axis,axis)*right.rotation,bladeReachWeight);
                for(int pass=0;pass<3;pass++)
                    AimArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,grip-(handGrip.Center-right.position),bladeReachWeight);
                handGrip.Apply(bladeReachWeight);
            }
            var left=hero.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var leftMiddle=hero.animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            if(left) {
                Vector3 leftGrip=grip-axis*.095f;
                float leftWeight=bladeReachWeight*(1f-bladeRaiseWeight);
                for(int pass=0;pass<3;pass++) {
                    Vector3 palm=leftMiddle?Vector3.Lerp(left.position,leftMiddle.position,.8f):left.position;
                    AimArm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,leftGrip-(palm-left.position),leftWeight);
                }
            }
            return;
        }
        if(keyTurning && keyReachWeight>0f && templeKey && hero && !hero.IsDead && hero.animator && hero.animator.isHuman)
        {
            var hand=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
            var grip=hero.animator.GetComponent<AadthiKatanaGrip>();if(!grip)grip=hero.animator.gameObject.AddComponent<AadthiKatanaGrip>();
            Vector3 ring=templeKey.transform.TransformPoint(new Vector3(0f,.16f,0f));
            if(hand && grip.Bind(hero.animator))
            {
                for(int pass=0;pass<3;pass++)AimArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,ring-(grip.Center-hand.position),keyReachWeight);
                grip.Apply(keyReachWeight);
            }
            return;
        }
        if(!wheelTurning || !hero || hero.IsDead || !activeWheel || wheelReachWeight<=0f || !hero.animator || !hero.animator.isHuman) return;
        float side=Vector3.Dot(hero.transform.position-activeWheel.position,activeWheel.up)>=0f?1f:-1f;
        Vector3 surface=activeWheel.position+activeWheel.up*(side*.15f);
        AimArm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,surface-activeWheel.right*.39f,wheelReachWeight);
        AimArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,surface+activeWheel.right*.39f,wheelReachWeight);
    }
    void AimArm(HumanBodyBones upperBone,HumanBodyBones lowerBone,HumanBodyBones handBone,Vector3 target,float weight)
    {
        var a=hero.animator;var upper=a.GetBoneTransform(upperBone);var lower=a.GetBoneTransform(lowerBone);var hand=a.GetBoneTransform(handBone);
        if(!upper || !lower || !hand) return;
        Vector3 shoulder=upper.position,to=target-shoulder;
        float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
        if(to.sqrMagnitude<.0001f || l1<.001f || l2<.001f) return;
        float d=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,l1+l2-.01f));Vector3 dir=to.normalized;
        float along=(l1*l1-l2*l2+d*d)/(2f*d);float bend=Mathf.Sqrt(Mathf.Max(0f,l1*l1-along*along));
        float sign=upperBone==HumanBodyBones.LeftUpperArm?-1f:1f;
        Vector3 hint=Vector3.ProjectOnPlane(-hero.transform.up*.6f+hero.transform.right*sign*.55f,dir).normalized;
        if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(hero.transform.forward,dir).normalized;
        Vector3 elbow=shoulder+dir*along+hint*bend;
        Vector3 current=lower.position-shoulder;
        if(current.sqrMagnitude>.0001f) upper.rotation=Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(current,elbow-shoulder)*upper.rotation,weight);
        current=hand.position-lower.position;
        if(current.sqrMagnitude>.0001f) lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(current,shoulder+dir*d-lower.position)*lower.rotation,weight);
    }
    void UpdateBridge()
    {
        if (!bridgeLocked && bridgeStep > 0 && Time.time >= bridgeDeadline)
        { ResetBridge(); Notify("நேரம் முடிந்தது. பாலத்தை உயர்த்தச் சக்கரங்களை மீண்டும் திருப்பவும்.",4); }
        Vector3 pos=hero.transform.position;
        int touched=-1;float nearest=1.8f;
        var controller=hero.GetComponent<CharacterController>();
        bool supported=controller && controller.enabled && (controller.isGrounded || hero.HasGroundSupport);
        if(!progress.BladeClaimed && supported)
        {
            for(int i=0;i<bridgeDecks.Length;i++)
            {
                var deck=bridgeDecks[i];if(!deck || bridgeStonePassed[i] || (!bridgeLocked && bridgeStep<=i/2))continue;
                float top=deck.position.y+.3f;
                if(deck.position.y<.4f || Mathf.Abs(pos.y-top)>.35f)continue;
                float distance=Horizontal(pos,deck.position);
                if(distance<nearest){nearest=distance;touched=i;}
            }
            // Each stone drops only after the next one is safely under the hero.
            if(touched>=0 && touched==currentBridgeStone+1)
            {
                if(currentBridgeStone>=0)bridgeStonePassed[currentBridgeStone]=true;
                currentBridgeStone=touched;
            }
            // The island is the final safe step: only then sink the last stone.
            if(currentBridgeStone==bridgeDecks.Length-1 && Mathf.Abs(pos.x-BridgeX)<2.1f && pos.z<=167.8f && pos.z>=164f)
                bridgeStonePassed[currentBridgeStone]=true;
        }
        for(int i=0;i<bridgeDecks.Length;i++)
        {
            if(!bridgeDecks[i]) continue;
            bool raised=(bridgeLocked || bridgeStep>i/2) && (!bridgeStonePassed[i] || progress.BladeClaimed);
            var p=bridgeDecks[i].localPosition;
            p.y=Mathf.MoveTowards(p.y,raised ? BridgeDeckY-ShrinePosition.y : -2f,Time.deltaTime*1.8f);
            bridgeDecks[i].localPosition=p;
        }
        if(!bridgeLocked && bridgeStep==3 && Mathf.Abs(pos.x-BridgeX)<2.1f && pos.z<=168.5f && pos.z>=164f && pos.y>.55f)
        {
            bridgeLocked=true;
            if(progress.CompleteTrial()){relic.SetActive(true);Notify("பாலத்தை மீட்டெடுக்க F அழுத்திப் பழங்கால வாளை எடுக்கவும்!",8);}
        }
    }
    GameObject MakeStone(string name, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.SetParent(shrine.transform,false);
        go.transform.localPosition = position; go.transform.localScale = scale;
        if (statues[0] && statues[0].sharedMaterial) go.GetComponent<Renderer>().sharedMaterial = statues[0].sharedMaterial;
        return go;
    }
    static GameObject MakeCube(string name,Vector3 position,Vector3 scale,Transform parent,Color color)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
        var renderer=go.GetComponent<Renderer>();var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color);block.SetColor("_Color",color);renderer.SetPropertyBlock(block);return go;
    }
    void RefreshDials()
    {
        for(int i=0;i<3;i++)
        {
            labels[i].text=trial.GetSymbol(i).ToString().ToUpperInvariant();
            bool lit=(trial.Step>0 && trial.GetSymbol(i)==TempleSpiritsTrial.Symbol.Sun) ||
                (trial.Step>1 && trial.GetSymbol(i)==TempleSpiritsTrial.Symbol.Moon) || trial.Solved;
            labels[i].color=lit ? new Color(.2f,1f,.4f) : new Color(.9f,.8f,.38f);
        }
    }
    void OnGUI()
    {
        if (AadthiMarai.GuardianAI.GuardianConversationUI.HasActiveConversation) return;
        if(!ready || !hero || hero.IsDead || (heroHealth && heroHealth.IsDefeated) || AadthiGameSettings.MenuVisible)return;
        if(Time.time<noticeUntil){
            bool swordAlert=notice==AncientSwordWarning;
            float width=Mathf.Min(swordAlert?880f:640f,Screen.width-30f);
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,35,width,swordAlert?90f:60f),notice,17);
        }
        string objective;
        switch(progress.Current)
        {
            case TempleGuardianProgress.Objective.InvestigateEntrance: objective="Explore the temple";break;
            case TempleGuardianProgress.Objective.DiscoverShrine: objective="Find the shrine outside the southern gate";break;
            case TempleGuardianProgress.Objective.SolveTrial: objective="Raise and cross the broken bridge";break;
            case TempleGuardianProgress.Objective.ClaimBlade: objective="Collect the ancient sword";break;
            case TempleGuardianProgress.Objective.ReturnToTemple: objective="Return to the temple";break;
            case TempleGuardianProgress.Objective.DefeatGuardians: objective="Defeat both guardians";break;
            case TempleGuardianProgress.Objective.FindTempleKey: objective="Find the temple key";break;
            case TempleGuardianProgress.Objective.UnlockTempleDoor: objective="Use the key on the temple door";break;
            case TempleGuardianProgress.Objective.EnterTemple: objective="Enter the temple";break;
            default: objective="You have reached the temple";break;
        }
        if(progress.BladeClaimed) AadthiTamilGUI.Box(new Rect(Screen.width-265,140,240,34), specialEquipped ? "V: Ancient sword" : "V: Normal sword",15);
        AadthiTamilGUI.Box(new Rect(Screen.width-380,90,355,45),objective,16);
        if(progress.Current==TempleGuardianProgress.Objective.SolveTrial && Horizontal(hero.transform.position,ShrinePosition)<32f)
        {
            var inventory=hero.GetComponent<AadthiMedkit>();
            string hint=!inventory || !inventory.HasBridgeClue ? "முதலில் மருத்துவப் பெட்டிகளிலிருந்து பழங்காலக் குறிப்பை எடுக்கவும்" :
                bridgeStep==0 ? "சக்கரத்தின் அருகில் செல்லவும்  •  F: திருப்பு  •  C: குறிப்பைப் படி" :
                "நேரம் " + Mathf.CeilToInt(Mathf.Max(0f,bridgeDeadline-Time.time)) + " வினாடிகள்" + (bridgeStep==3 ? "   •   பாலத்தைக் கடக்கவும்" : "   •   சக்கரத்தின் அருகில் செல்லவும்  •  F: திருப்பு  •  C: குறிப்பைப் படி");
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-300,Screen.height-105,600,45),hint,16);
        }
        if(!bladeClaiming && progress.Current==TempleGuardianProgress.Objective.ClaimBlade && relic && Horizontal(hero.transform.position,relic.transform.position)<3f)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-190,Screen.height-100,380,42),"F: பழங்கால வாளை எடுக்கவும்");
        if(progress.Current==TempleGuardianProgress.Objective.FindTempleKey && templeKey && Horizontal(hero.transform.position,templeKey.transform.position)<2.6f)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-190,Screen.height-100,380,42),"F: கோயில் சாவியை எடுக்கவும்");
        if(progress.Current==TempleGuardianProgress.Objective.UnlockTempleDoor && !keyTurning && entrance && entrance.CanInteract())
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-190,Screen.height-100,380,42),"K: கோயில் கதவைத் திறக்கவும்");
        if(awakened && progress.Current >= TempleGuardianProgress.Objective.DiscoverShrine &&
           progress.Current < TempleGuardianProgress.Objective.FindTempleKey && entrance && Horizontal(hero.transform.position,entrance.transform.position)<25f)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-190,100,380,42),"காவலர்கள்     "+health[0]+" / "+GuardianMaxHealth+"     |     "+health[1]+" / "+GuardianMaxHealth);
    }
}
// A short, reversible memory of the hall before its stonework fell into ruin.
public sealed class TemplePastVision : MonoBehaviour
{
    const float Duration=12f, MovementLockSeconds=5f;
    AadthiHeroMovement hero;AadthiFollowCamera follow;Camera view;AadthiTempleRuinAtmosphere atmosphere;
    Vector3 cameraPosition;Quaternion cameraRotation;bool followWasEnabled,heroWasBlocked,started;
    UnityEngine.Rendering.AmbientMode ambientMode;Color ambient,sky,equator,ground;float ambientIntensity;
    Material fabric,gold;AudioClip rustle;AudioSource sound;float began,lookYaw,lookPitch;
    Vector3 playerStart;Transform head;Renderer[] heroRenderers;bool[] rendererWasEnabled;bool movementRestored;
    CursorLockMode originalCursorLock;bool originalCursorVisible;
    readonly System.Collections.Generic.List<Transform> memoryBanners=new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<Light> memoryLights=new System.Collections.Generic.List<Light>();
    bool savedFog;Color savedFogColor;float savedFogDensity;FogMode savedFogMode;
    public static void Begin(AadthiHeroMovement player,Transform entrance)
    {
        if(!player || !entrance || !Camera.main)return;
        var go=new GameObject("Temple memory vision");var vision=go.AddComponent<TemplePastVision>();vision.Initialize(player,entrance);
    }
    void Initialize(AadthiHeroMovement player,Transform entrance)
    {
        hero=player;view=Camera.main;follow=view.GetComponent<AadthiFollowCamera>();atmosphere=FindAnyObjectByType<AadthiTempleRuinAtmosphere>();
        heroWasBlocked=hero.UiInputBlocked;hero.UiInputBlocked=true;
        cameraPosition=view.transform.position;cameraRotation=view.transform.rotation;playerStart=hero.transform.position;
        originalCursorLock=Cursor.lockState;originalCursorVisible=Cursor.visible;
        if(follow){followWasEnabled=follow.enabled;follow.enabled=false;}
        // The camera sits at the hero's eyes; hide only this hero's own renderers.
        heroRenderers=hero.GetComponentsInChildren<Renderer>(true);rendererWasEnabled=new bool[heroRenderers.Length];
        for(int i=0;i<heroRenderers.Length;i++){rendererWasEnabled[i]=heroRenderers[i].enabled;heroRenderers[i].enabled=false;}
        if(hero.animator && hero.animator.isHuman)head=hero.animator.GetBoneTransform(HumanBodyBones.Head);
        lookYaw=entrance.eulerAngles.y;lookPitch=0f;
        ambientMode=RenderSettings.ambientMode;ambient=RenderSettings.ambientLight;sky=RenderSettings.ambientSkyColor;equator=RenderSettings.ambientEquatorColor;ground=RenderSettings.ambientGroundColor;ambientIntensity=RenderSettings.ambientIntensity;
        savedFog=RenderSettings.fog;savedFogColor=RenderSettings.fogColor;savedFogDensity=RenderSettings.fogDensity;savedFogMode=RenderSettings.fogMode;
        if(atmosphere)atmosphere.SetPastVision(true);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.9f,.78f,.60f);RenderSettings.ambientIntensity=1f;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.43f,.37f,.29f);RenderSettings.fogDensity=.006f;
        view.transform.position=EyePosition();view.transform.rotation=Quaternion.Euler(lookPitch,lookYaw,0f);
        BuildCeremonialDetails();
        var fill=new GameObject("Soft vision fill");fill.transform.SetParent(view.transform,false);fill.transform.localPosition=Vector3.forward*.5f;
        var fillLight=fill.AddComponent<Light>();fillLight.type=LightType.Point;fillLight.color=new Color(1f,.78f,.52f);fillLight.range=17f;fillLight.intensity=1.1f;fillLight.shadows=LightShadows.None;
        fill.transform.SetParent(transform,true);
        PlayRustle();began=Time.unscaledTime;started=true;
    }
    void BuildCeremonialDetails()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");if(!shader)return;
        fabric=new Material(shader){color=new Color(.42f,.075f,.035f)};gold=new Material(shader){color=new Color(.72f,.48f,.15f)};
        if(fabric.HasProperty("_Smoothness"))fabric.SetFloat("_Smoothness",.1f);
        if(gold.HasProperty("_Metallic"))gold.SetFloat("_Metallic",.55f);
        for(int row=0;row<3;row++)for(int side=-1;side<=1;side+=2)
        {
            var banner=GameObject.CreatePrimitive(PrimitiveType.Cube);banner.name="Ancient ceremonial banner";banner.transform.SetParent(transform,false);
            banner.transform.position=new Vector3(-260f+side*6.3f,8.6f,295f+row*13f);banner.transform.localScale=new Vector3(1.25f,3.3f,.08f);
            memoryBanners.Add(banner.transform);
            var collider=banner.GetComponent<Collider>();if(collider)collider.enabled=false;banner.GetComponent<Renderer>().sharedMaterial=fabric;
            var trim=GameObject.CreatePrimitive(PrimitiveType.Cube);trim.name="Banner gold trim";trim.transform.SetParent(banner.transform,false);trim.transform.localPosition=new Vector3(0,-.45f,-.55f);trim.transform.localScale=new Vector3(.94f,.025f,.25f);
            var trimCollider=trim.GetComponent<Collider>();if(trimCollider)trimCollider.enabled=false;trim.GetComponent<Renderer>().sharedMaterial=gold;
            if(row<2){var lamp=new GameObject("Memory of temple lamplight");lamp.transform.SetParent(transform,false);lamp.transform.position=new Vector3(-260f+side*5f,5.2f,295f+row*13f);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.68f,.36f);light.range=13f;light.intensity=2.1f;light.shadows=LightShadows.None;memoryLights.Add(light);}
        }
    }
    void PlayRustle()
    {
        const int rate=22050;int count=(int)(rate*Duration);var samples=new float[count];var random=new System.Random(1179);float previous=0,filtered=0;
        for(int i=0;i<count;i++)
        {
            float t=(float)i/rate,n=(float)random.NextDouble()*2f-1f;filtered+=.13f*(n-filtered);
            float flutter=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*6.1f)+.45f*Mathf.Sin(t*11.7f)),3f);
            float envelope=Mathf.Clamp01(t/.4f)*Mathf.Clamp01((Duration-t)/.7f);
            samples[i]=Mathf.Clamp((filtered-previous)*(.14f+.11f*flutter)*envelope,-.55f,.55f);previous=filtered;
        }
        rustle=AudioClip.Create("Temple memory paper and wind",count,1,rate,false);rustle.SetData(samples,0);
        sound=gameObject.AddComponent<AudioSource>();sound.spatialBlend=0;sound.volume=.7f;sound.clip=rustle;sound.Play();
    }
    Vector3 EyePosition()
    {
        if(head)return head.position+Vector3.up*.08f+hero.transform.forward*.06f;
        return hero.transform.position+Vector3.up*(1.7f*Mathf.Abs(hero.transform.lossyScale.y));
    }
    void LateUpdate()
    {
        if(!started)return;if(!hero || hero.IsDead){Destroy(gameObject);return;}
        float t=Time.unscaledTime-began;if(t>=Duration){Destroy(gameObject);return;}
        for(int i=0;i<memoryBanners.Count;i++)if(memoryBanners[i])memoryBanners[i].localRotation=Quaternion.Euler(Mathf.Sin(t*.9f+i*.8f)*2.5f,0f,Mathf.Sin(t*1.2f+i)*1.5f);
        for(int i=0;i<memoryLights.Count;i++)if(memoryLights[i])memoryLights[i].intensity=1.9f+Mathf.PerlinNoise(t*2.2f,i*2f)*.4f;
        if(!movementRestored && t>=MovementLockSeconds)
        {
            movementRestored=true;hero.UiInputBlocked=heroWasBlocked;
            if(!heroWasBlocked && originalCursorLock==CursorLockMode.Locked && Application.isFocused){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        }
        if(movementRestored && !hero.UiInputBlocked && Mouse.current!=null && Cursor.lockState==CursorLockMode.Locked && Application.isFocused)
        {
            Vector2 look=Mouse.current.delta.ReadValue();lookYaw+=look.x*.12f;lookPitch=Mathf.Clamp(lookPitch-look.y*.12f,-35f,55f);
        }
        if(view)
        {
            float breathing=Mathf.Sin(t*1.4f)*.012f;
            view.transform.position=EyePosition()+Vector3.up*breathing;
            float memorySway=movementRestored?0f:Mathf.Sin(t*.55f)*1.5f;
            view.transform.rotation=Quaternion.Euler(lookPitch,lookYaw+memorySway,0f);
            var fill=transform.Find("Soft vision fill");if(fill)fill.position=view.transform.position+view.transform.forward*.5f;
        }
    }
    void OnGUI()
    {
        if(!started || !hero || hero.IsDead)return;float t=Time.unscaledTime-began;float fade=.22f*Mathf.Max(1f-Mathf.Clamp01(t/.5f),Mathf.Clamp01((t-(Duration-.65f))/.65f));
        var old=GUI.color;GUI.depth=-500;GUI.color=new Color(.03f,.025f,.018f,.88f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height*.075f),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(0,Screen.height*.925f,Screen.width,Screen.height*.075f),Texture2D.whiteTexture);
        GUI.color=new Color(.72f,.48f,.22f,.10f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=new Color(.02f,.015f,.01f,fade);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
    }
    void OnDestroy()
    {
        if(!started)return;
        if(atmosphere)atmosphere.SetPastVision(false);
        RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.ambientIntensity=ambientIntensity;
        RenderSettings.fog=savedFog;RenderSettings.fogColor=savedFogColor;RenderSettings.fogDensity=savedFogDensity;RenderSettings.fogMode=savedFogMode;
        if(heroRenderers!=null)for(int i=0;i<heroRenderers.Length;i++)if(heroRenderers[i])heroRenderers[i].enabled=rendererWasEnabled[i];
        if(view){view.transform.position=cameraPosition+(hero?hero.transform.position-playerStart:Vector3.zero);view.transform.rotation=cameraRotation;}
        if(hero && !hero.IsDead && !movementRestored)hero.UiInputBlocked=heroWasBlocked;
        if(follow)
        {
            follow.enabled=followWasEnabled;
            // Restore the camera's internal cursor ownership as well as the lock.
            if(followWasEnabled && hero && !hero.IsDead && !hero.UiInputBlocked && !follow.UiInputBlocked && Application.isFocused && originalCursorLock==CursorLockMode.Locked)
                follow.CaptureCursor();
        }
        else if(Application.isFocused && originalCursorLock==CursorLockMode.Locked && !heroWasBlocked){Cursor.lockState=originalCursorLock;Cursor.visible=originalCursorVisible;}
        if(rustle)Destroy(rustle);if(fabric)Destroy(fabric);if(gold)Destroy(gold);
    }
}
