using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Scene-specific mission controller; created at runtime so existing authored
// scene objects and unrelated unsaved scene edits are not overwritten.
public sealed class TempleGuardianMission : MonoBehaviour
{
    public static TempleGuardianMission Instance { get; private set; }
    static TempleGuardianProgress progress = new TempleGuardianProgress();
    static bool deathDuringBattle;
    readonly TempleSpiritsTrial trial = new TempleSpiritsTrial();
    readonly Transform[] dials = new Transform[3];
    readonly TextMesh[] labels = new TextMesh[3];
    readonly Transform[] clueStones = new Transform[3];
    readonly BoxCollider[] guardianColliders = new BoxCollider[2];
    readonly Vector3[] colliderOrigins = new Vector3[2];
    readonly float[] baseGroundHeight = new float[2];
    int cluesFound;
    bool[] clueRead = new bool[3];
    bool awakened;
    readonly Renderer[] statues = new Renderer[2];
    readonly Vector3[] originalPositions = new Vector3[2];
    readonly Quaternion[] originalRotations = new Quaternion[2];
    readonly Quaternion[] guardianFacing = { Quaternion.identity, Quaternion.identity };
    readonly Renderer[,] guardianEyes = new Renderer[2, 2];
    readonly Material[,] guardianEyeRest = new Material[2, 2];
    readonly Light[] guardianEyeLights = new Light[2];
    Material guardianEyeGlow;
    readonly Transform[] macePivots = new Transform[2];
    readonly Quaternion[] maceRest = new Quaternion[2];
    Vector3 slamTarget;
    GameObject slamWarning;
    Material ancientBladeMaterial, originalBladeMaterial, trailMaterial;
    TrailRenderer bladeTrail;
    AadthiKatanaCombat playerCombat;
    readonly float[] health = { 125f, 125f };
    readonly float[] nextAttack = { 0f, 0f };
    AadthiHeroMovement hero;
    JungleHealth heroHealth;
    AadthiTempleDoor entrance, approach;
    GameObject shrine, relic, seal;
    string notice;
    float noticeUntil, nextAction, attackWindup;
    int attacker = -1;
    bool ready, specialEquipped;
    Renderer swordBlade;
    GameObject bladeGlow;
    static readonly Vector3 ShrinePosition = new Vector3(-252f, .5f, 190f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { progress = new TempleGuardianProgress(); deathDuringBattle = false; Instance = null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple" || Instance) return;
        var go = new GameObject("AADTHI - Stone guardian mission");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<TempleGuardianMission>();
    }
    void Start()
    {
        Instance = this;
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
        if (heroHealth) heroHealth.onDefeated.AddListener(OnHeroDefeated);
        for (int i = 0; i < 2; i++) { originalPositions[i] = statues[i].transform.position; originalRotations[i] = statues[i].transform.rotation; }
        AttachGuardianColliders();
        AttachGuardianDetails();
        for (int i = 0; i < 2; i++)
            if (!statues[i].GetComponent<TempleGuardianLegMotion>())
                statues[i].gameObject.AddComponent<TempleGuardianLegMotion>();
        for (int i = 0; i < 2; i++)
            if (!statues[i].GetComponent<GuardianArmorAppearance>())
                statues[i].gameObject.AddComponent<GuardianArmorAppearance>();
        BuildShrine(); BuildSeal();
        foreach (var part in hero.GetComponentsInChildren<Transform>(true))
            if (part.name == "Katana Blade") { swordBlade = part.GetComponent<Renderer>(); break; }
        playerCombat = hero.GetComponent<AadthiKatanaCombat>();
        if (progress.Current == TempleGuardianProgress.Objective.ClaimBlade && relic) relic.SetActive(true);
        if (progress.BladeClaimed) SetAncientWeapon(true);
        if (deathDuringBattle && progress.Current == TempleGuardianProgress.Objective.DefeatGuardians)
        {
            deathDuringBattle = false; progress.ResetBattleAfterDeath();
            var cc = hero.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            hero.transform.position = new Vector3(-260f, 2.85f, 264f);
            if (cc) cc.enabled = true;
        }
        ready = true;
        if (progress.Current == TempleGuardianProgress.Objective.DefeatGuardians)
        { awakened = true; nextAction = Time.time + 2.5f; StartCoroutine(Awaken()); }
        if (progress.Current >= TempleGuardianProgress.Objective.EnterTemple) OpenEntrance();
    }
    void OnHeroDefeated() { if (progress.Current == TempleGuardianProgress.Objective.DefeatGuardians) deathDuringBattle = true; }
    void OnDestroy()
    {
        if (heroHealth) heroHealth.onDefeated.RemoveListener(OnHeroDefeated);
        if (swordBlade && originalBladeMaterial) swordBlade.sharedMaterial=originalBladeMaterial;
        if (ancientBladeMaterial) Destroy(ancientBladeMaterial);
        if (trailMaterial) Destroy(trailMaterial);
        for (int i = 0; i < 2; i++) SetGuardianEyes(i, false);
        if (guardianEyeGlow) Destroy(guardianEyeGlow);
        if (Instance == this) Instance = null;
    }
    public bool IsEntrance(AadthiTempleDoor door) => door == entrance;
    public bool EntranceLocked => ready && progress.Current < TempleGuardianProgress.Objective.EnterTemple;
    void Update()
    {
        if (!ready || !hero) return;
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
                if (slamWarning) slamWarning.SetActive(false);
                attacker = -1;
            }
            return;
        }
        if (bladeGlow && bladeGlow.activeSelf != (specialEquipped && hero.IsKatanaDrawn)) bladeGlow.SetActive(specialEquipped && hero.IsKatanaDrawn);
        if (bladeTrail) bladeTrail.emitting = specialEquipped && hero.IsKatanaDrawn && playerCombat && playerCombat.IsAttacking;
        var pos = hero.transform.position;
        if (progress.Current == TempleGuardianProgress.Objective.InvestigateEntrance && (approach.OpenFraction > .18f || Horizontal(pos, entrance.transform.position) < 15f))
        { progress.DiscoverEntrance(); Notify("BEWARE: Only the ancient blade can defeat the stone guardians. Search outside the southern gate.", 10); }
        if (progress.Current == TempleGuardianProgress.Objective.DiscoverShrine && Horizontal(pos, ShrinePosition) < 9f)
        { progress.DiscoverShrine(); Notify("TRIAL OF THREE SPIRITS: Read the tablet. Rotate each stone with F.", 7); }
        bool nearTemple = Horizontal(pos, entrance.transform.position) < 15f;
        if (!awakened && progress.Current >= TempleGuardianProgress.Objective.DiscoverShrine && progress.Current < TempleGuardianProgress.Objective.EnterTemple && nearTemple)
        {
            awakened = true; nextAction = Time.time + 2.5f; StartCoroutine(Awaken());
            Notify(progress.BladeClaimed ? "THE GUARDIANS AWAKEN! Use the ancient blade!" : "THE GUARDIANS AWAKEN! Find the ancient blade!", 7);
        }
        if (progress.Current == TempleGuardianProgress.Objective.ReturnToTemple && nearTemple)
        { progress.BeginBattle(); Notify("THE GUARDIANS AWAKEN! Use the ancient blade!", 7); }
        if (awakened && progress.Current < TempleGuardianProgress.Objective.EnterTemple) UpdateBattle();
        if (progress.Current == TempleGuardianProgress.Objective.EnterTemple && pos.z > entrance.transform.position.z + 2f && Mathf.Abs(pos.x - entrance.transform.position.x) < 4f)
            progress.EnterTemple();
        if (Keyboard.current != null && !hero.UiInputBlocked)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame) Interact();
            if (progress.BladeClaimed && Keyboard.current.vKey.wasPressedThisFrame)
            { SetAncientWeapon(!specialEquipped); Notify(specialEquipped ? "ANCIENT BLADE EQUIPPED" : "ORDINARY KATANA EQUIPPED", 3); }
        }
    }
    void Interact()
    {
        var stage = progress.Current;
        if (stage == TempleGuardianProgress.Objective.SolveTrial)
        {
            int clue = -1; float clueDistance = 1.65f;
            for (int i=0;i<3;i++) { float d=Horizontal(hero.transform.position,clueStones[i].position); if(d<clueDistance){clueDistance=d;clue=i;} }
            if (clue>=0)
            {
                if (!clueRead[clue]) { clueRead[clue]=true; cluesFound++; }
                string[] verse={"FIRST: Dawn lights the path.","SECOND: Night follows the light.","THIRD: The serpent guards the end."};
                Notify("CARVING " + (clue+1) + ": " + verse[clue] + "  (" + cluesFound + "/3)", 7);
                if(cluesFound==3) Notify("CARVING " + (clue+1) + ": " + verse[clue] + " All 3 found: now touch the spirits in verse order.",9);
                return;
            }
            int best = -1; float distance = 1.8f;
            for (int i=0;i<3;i++) { float d=Horizontal(hero.transform.position,dials[i].position); if(d<distance){distance=d;best=i;} }
            if (best>=0)
            {
                if (cluesFound<3) { Notify("Find and read the three marked carvings around the shrine first. (" + cluesFound + "/3)",5); return; }
                var result=trial.Select(best);
                if (result==TempleSpiritsTrial.Result.Wrong) Notify("The stones grow dark. Wrong order — try again.",4);
                else if (result==TempleSpiritsTrial.Result.Correct) Notify("A spirit answers. Keep following the verses. (" + trial.Step + "/3)",4);
                else if (result==TempleSpiritsTrial.Result.Solved && progress.CompleteTrial())
                { relic.SetActive(true); Notify("THE SHRINE AWAKENS. Take the ancient blade with F.",8); }
                RefreshDials();
            }
        }
        else if (stage == TempleGuardianProgress.Objective.ClaimBlade && Horizontal(hero.transform.position, relic.transform.position) < 2.5f)
        {
            if (progress.ClaimBlade()) { relic.SetActive(false); SetAncientWeapon(true); Notify("BLADE OF THE ANCIENTS CLAIMED. Return to the temple; E draws it, V switches blades.", 9); }
        }
        else if (EntranceLocked && entrance.CanInteract()) Notify("The guardians protect the temple. Find the ancient blade.", 4);
    }
    System.Collections.IEnumerator Awaken()
    {
        float elapsed = 0f;
        while (elapsed < 2f)
        {
            elapsed += Time.deltaTime;
            float weight = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / 2f));
            for (int i = 0; i < 2; i++) if (statues[i] && health[i] > 0f)
                statues[i].transform.rotation = originalRotations[i] * Quaternion.Euler(-6f * weight, 0, (i == 0 ? 2f : -2f) * weight);
            yield return null;
        }
        for (int i = 0; i < 2; i++) if (statues[i] && health[i] > 0f) statues[i].transform.rotation = originalRotations[i];
    }
    void UpdateBattle()
    {
        if (attacker >= 0)
        {
            var t = statues[attacker].transform;
            float elapsed = Time.time - attackWindup;
            // Wind up visibly, slam toward the marked position, then recover.
            float wind=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.55f,elapsed));
            float slam=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,.82f,elapsed));
            float recover=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.92f,1.55f,elapsed));
            float bodyAngle=Mathf.Lerp(-9f*wind,17f,slam)*(1f-recover);
            // A deliberate wind-up and heavy follow-through, with the feet staying planted.
            t.rotation = guardianFacing[attacker] * originalRotations[attacker] * Quaternion.Euler(bodyAngle,0,0);
            if (macePivots[attacker])
                macePivots[attacker].localRotation=maceRest[attacker]*Quaternion.Euler(Mathf.Lerp(-52f*wind,88f,slam)*(1f-recover),0,0);
            if (elapsed >= .82f && nextAttack[attacker] == 0f)
            {
                nextAttack[attacker] = Time.time + 3.5f;
                GuardianStoneAudio.Play(t, GuardianStoneAudio.Cue.Impact);
                if (slamWarning) slamWarning.SetActive(false);
                // The marked point is locked at wind-up: dodging it or changing height avoids the hit.
                // Also require the guardian still to be close enough to actually reach the player.
                Vector3 heroPos = hero.transform.position;
                if (heroHealth && Horizontal(heroPos, slamTarget) < 2.2f &&
                    Mathf.Abs(heroPos.y - slamTarget.y) < 1.8f &&
                    GuardianDistance(attacker, heroPos) < 3.8f)
                    heroHealth.Damage(25f);
            }
            if (elapsed > 1.6f)
            {
                t.rotation=guardianFacing[attacker]*originalRotations[attacker];
                if(macePivots[attacker]) macePivots[attacker].localRotation=maceRest[attacker];
                SetGuardianEyes(attacker, false);
                attacker=-1; nextAction=Time.time+1.1f;
            }
            return;
        }
        if (Time.time < nextAction) return;
        for (int i=0;i<2;i++) if (health[i] > 0f) MoveGuardian(i);
        int candidate = -1; float distance = 3.5f;
        for (int i=0;i<2;i++) if (health[i] > 0 && Time.time >= nextAttack[i]) { float d = GuardianDistance(i,hero.transform.position); if (d < distance) { distance=d; candidate=i; } }
        if (candidate >= 0) { attacker=candidate; attackWindup=Time.time; nextAttack[candidate]=0f; slamTarget=hero.transform.position; SetGuardianEyes(candidate, true); GuardianStoneAudio.Play(statues[candidate].transform, GuardianStoneAudio.Cue.Windup); ShowSlamWarning(); Notify("GUARDIAN SLAM — MOVE AWAY!", 1f); }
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
        slamWarning.transform.position=slamTarget+Vector3.up*.04f; slamWarning.SetActive(true);
    }
    void AttachGuardianColliders()
    {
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
        return !float.IsNegativeInfinity(height);
    }
    void MoveGuardian(int i)
    {
        if (!guardianColliders[i]) return;
        Vector3 heroPosition=hero.transform.position;
        if(Horizontal(heroPosition, entrance.transform.position)>19f) return;
        var body=statues[i].transform;
        Vector3 direction=Vector3.ProjectOnPlane(heroPosition-body.position,Vector3.up);
        if(direction.sqrMagnitude<.001f) return;
        // Local +Y is the front of this imported statue mesh.
        Vector3 restForward=Vector3.ProjectOnPlane(originalRotations[i]*Vector3.up,Vector3.up).normalized;
        float yaw=Vector3.SignedAngle(restForward,direction,Vector3.up);
        guardianFacing[i]=Quaternion.RotateTowards(guardianFacing[i],Quaternion.AngleAxis(yaw,Vector3.up),100f*Time.deltaTime);
        body.rotation=guardianFacing[i]*originalRotations[i];
        guardianColliders[i].transform.rotation=guardianFacing[i];
        guardianColliders[i].transform.position=body.position+guardianFacing[i]*(colliderOrigins[i]-originalPositions[i]);
        if(GuardianDistance(i,heroPosition)<2.35f) return;
        Vector3 candidate=body.position+direction.normalized*(1.45f*Time.deltaTime);
        candidate.x=Mathf.Clamp(candidate.x,-267f,-253f);
        candidate.z=Mathf.Clamp(candidate.z,263f,279f);
        var bounds=statues[i].bounds;
        if(!GroundHeight(new Vector3(candidate.x,bounds.min.y,candidate.z),out var ground)) return;
        candidate.y=originalPositions[i].y+ground-baseGroundHeight[i];
        int other = 1 - i;
        if (guardianColliders[other] && guardianColliders[other].enabled)
        {
            var projected = guardianColliders[i].bounds;
            projected.center += candidate - body.position;
            projected.Expand(.08f);
            if (projected.Intersects(guardianColliders[other].bounds)) return;
        }
        body.position=candidate;
        // The gateway's proxy is a separate object, so carry it with its statue.
        if(guardianColliders[i]) guardianColliders[i].transform.position=candidate+guardianFacing[i]*(colliderOrigins[i]-originalPositions[i]);
    }
    float GuardianDistance(int i, Vector3 pos)
    {
        var b = statues[i].bounds;
        Vector3 closest = new Vector3(Mathf.Clamp(pos.x,b.min.x,b.max.x),pos.y,Mathf.Clamp(pos.z,b.min.z,b.max.z));
        return Horizontal(pos,closest);
    }
    public bool TryGuardianStrike(Vector3 position, Vector3 direction, float reach, float damage)
    {
        if (!ready) return false;
        int target=-1;float nearest=reach;
        for(int i=0;i<2;i++)
        {
            if(health[i]<=0)continue;var b=statues[i].bounds;
            Vector3 p=new Vector3(Mathf.Clamp(position.x,b.min.x,b.max.x),position.y,Mathf.Clamp(position.z,b.min.z,b.max.z));
            Vector3 delta=p-position;delta.y=0;float d=delta.magnitude;
            if(d<nearest && (d<.2f || Vector3.Angle(direction,delta)<75f)){target=i;nearest=d;}
        }
        if(target<0)return false;
        if(!progress.BladeClaimed || !specialEquipped || progress.Current!=TempleGuardianProgress.Objective.DefeatGuardians)
        { Notify("Stone resists ordinary weapons. Find the ancient blade.",3);return true; }
        health[target]=Mathf.Max(0,health[target]-damage);
        if(health[target]<=0)
        {
            if (guardianColliders[target]) guardianColliders[target].enabled=false;
            SetGuardianEyes(target, false);
            if(attacker==target){attacker=-1;if(slamWarning)slamWarning.SetActive(false); nextAction=Time.time+1f;}
            StartCoroutine(GuardianStoneDefeat.Collapse(statues[target].transform, target));
            progress.DefeatGuardian(target);Notify("A guardian has fallen!",3);
            if(progress.Current==TempleGuardianProgress.Objective.EnterTemple){OpenEntrance();Notify("THE GUARDIANS HAVE FALLEN. Enter the temple.",8);}
        }
        return true;
    }
    void SetAncientWeapon(bool equipped)
    {
        specialEquipped=equipped;
        if(!swordBlade)return;
        if(!originalBladeMaterial) originalBladeMaterial=swordBlade.sharedMaterial;
        if(!ancientBladeMaterial && originalBladeMaterial)
        {
            ancientBladeMaterial=new Material(originalBladeMaterial) { name="Ancient katana - runtime glow" };
            if(ancientBladeMaterial.HasProperty("_BaseColor")) ancientBladeMaterial.SetColor("_BaseColor",new Color(.16f,.75f,.30f));
            if(ancientBladeMaterial.HasProperty("_EmissionColor")) ancientBladeMaterial.SetColor("_EmissionColor",new Color(.12f,1.4f,.35f));
            ancientBladeMaterial.EnableKeyword("_EMISSION");
        }
        if(originalBladeMaterial) swordBlade.sharedMaterial=equipped && ancientBladeMaterial ? ancientBladeMaterial : originalBladeMaterial;
        if(!bladeGlow)
        {
            bladeGlow=new GameObject("Ancient blade energy"); bladeGlow.transform.SetParent(swordBlade.transform,false);
            var light=bladeGlow.AddComponent<Light>(); light.type=LightType.Point;light.color=new Color(.15f,1f,.4f);light.range=2f;light.intensity=1.5f;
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
            bladeTrail.startColor=new Color(.3f,1f,.55f,.9f);bladeTrail.endColor=new Color(.05f,.7f,.25f,0f);bladeTrail.emitting=false;
            var shader=Shader.Find("Sprites/Default");
            if(shader){trailMaterial=new Material(shader){name="Ancient blade trail"};bladeTrail.sharedMaterial=trailMaterial;}
        }
        bladeGlow.SetActive(equipped && hero.IsKatanaDrawn);
        if(bladeTrail&&!equipped){bladeTrail.emitting=false;bladeTrail.Clear();}
    }
    void OpenEntrance() { if(seal)seal.SetActive(false);if(entrance)entrance.OpenForMission(); }
    static float Horizontal(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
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
        shrine=new GameObject("Trial of three spirits shrine");shrine.transform.position=ShrinePosition;
        MakeCube("Ancient tablet",new Vector3(0,.7f,2f),new Vector3(2f,1.4f,.25f),shrine.transform,new Color(.31f,.28f,.22f));
        // Keep the third clue on the temple bank, clear of the encircling river.
        var positions = new Vector3[] {new Vector3(-3.7f,.5f,-3.5f),new Vector3(3.7f,.5f,-3.5f),new Vector3(-4.8f,.5f,-1.2f)};
        for(int i=0;i<3;i++)
        {
            var clue=MakeStone("Carved clue " + (i+1),positions[i],new Vector3(.7f,.5f,.7f)); clueStones[i]=clue.transform;
            var mark=MakeCube("Carving marker",new Vector3(0,1.1f,0),new Vector3(.14f,.35f,.14f),clue.transform,new Color(.9f,.65f,.15f));
            mark.GetComponent<Collider>().enabled=false;
        }
        for(int i=0;i<3;i++)
        {
            var stone=MakeStone("Spirit stone "+(i+1),new Vector3((i-1)*1.8f,.5f,0),new Vector3(1.2f,.5f,1.2f));dials[i]=stone.transform;
            var text=new GameObject("Symbol label");text.transform.SetParent(stone.transform,false);text.transform.localPosition=new Vector3(0,.6f,0);text.transform.localRotation=Quaternion.Euler(90,0,0);var tm=text.AddComponent<TextMesh>();tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.characterSize=.028f;tm.fontSize=48;tm.color=new Color(.9f,.8f,.38f);labels[i]=tm;
        }
        relic=new GameObject("Ancient blade reliquary"); relic.transform.SetParent(shrine.transform,false); relic.transform.localPosition=new Vector3(0,0,-2f);
        MakeCube("Stone plinth",new Vector3(0,.4f,0),new Vector3(.8f,.8f,.8f),relic.transform,new Color(.24f,.28f,.23f));
        MakeCube("Ancient blade",new Vector3(0,1.35f,0),new Vector3(.1f,1f,.06f),relic.transform,new Color(.2f,.9f,.4f));
        MakeCube("Ancient blade grip",new Vector3(0,.86f,0),new Vector3(.14f,.28f,.12f),relic.transform,new Color(.15f,.12f,.09f));
        MakeCube("Ancient blade guard",new Vector3(0,1.03f,0),new Vector3(.42f,.07f,.12f),relic.transform,new Color(.65f,.55f,.25f));
        relic.SetActive(false);
        RefreshDials();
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
        if(!ready)return;
        if(Time.time<noticeUntil) GUI.Box(new Rect(Screen.width*.5f-280,35,560,55),notice);
        string objective;
        switch(progress.Current)
        {
            case TempleGuardianProgress.Objective.InvestigateEntrance: objective="INVESTIGATE THE TEMPLE";break;
            case TempleGuardianProgress.Objective.DiscoverShrine: objective="FIND SHRINE OUTSIDE SOUTH GATE";break;
            case TempleGuardianProgress.Objective.SolveTrial: objective="SOLVE THE THREE SPIRITS TRIAL";break;
            case TempleGuardianProgress.Objective.ClaimBlade: objective="CLAIM THE ANCIENT BLADE";break;
            case TempleGuardianProgress.Objective.ReturnToTemple: objective="RETURN TO THE TEMPLE";break;
            case TempleGuardianProgress.Objective.DefeatGuardians: objective="DEFEAT BOTH GUARDIANS";break;
            case TempleGuardianProgress.Objective.EnterTemple: objective="ENTER THE TEMPLE";break;
            default: objective="TEMPLE REACHED";break;
        }
        if(progress.BladeClaimed) GUI.Box(new Rect(Screen.width-235,140,210,30), specialEquipped ? "V: ANCIENT BLADE" : "V: NORMAL KATANA");
        GUI.Box(new Rect(Screen.width-380,90,355,45),objective);
        if(progress.Current==TempleGuardianProgress.Objective.SolveTrial && Horizontal(hero.transform.position,ShrinePosition)<7f)
            GUI.Box(new Rect(Screen.width*.5f-250,Screen.height-100,500,35),"F: Read glowing carvings / activate spirit stones ("+cluesFound+"/3)");
        if(progress.Current==TempleGuardianProgress.Objective.ClaimBlade && relic && Horizontal(hero.transform.position,relic.transform.position)<3f)
            GUI.Box(new Rect(Screen.width*.5f-150,Screen.height-100,300,35),"F: Claim ancient blade");
        if(progress.Current==TempleGuardianProgress.Objective.DefeatGuardians)
            GUI.Box(new Rect(Screen.width*.5f-190,100,380,38),"GUARDIANS     "+health[0]+" / 125     |     "+health[1]+" / 125");
    }
}
