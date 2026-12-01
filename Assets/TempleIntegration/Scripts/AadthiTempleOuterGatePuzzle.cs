using UnityEngine;
using UnityEngine.InputSystem;

// The first outer gate: three stone guardians relay a shaft of sunlight.
// The door and the save system keep using the same component and Solved flag.
public sealed class AadthiTempleOuterGatePuzzle : MonoBehaviour
{
    const int StatueCount = 3;
    const int Directions = 8;
    const float TurnAngle = 360f / Directions;
    const float InteractionDistance = 2.05f;
    readonly int[] positions = { 2, 5, 3 };
    readonly Transform[] statues = new Transform[StatueCount];
    readonly Vector3[] mirrors = new Vector3[StatueCount];
    readonly Quaternion[] targetRotations = new Quaternion[StatueCount];
    readonly LineRenderer[] beams = new LineRenderer[StatueCount];
    readonly bool[] illuminated = new bool[StatueCount];
    AadthiTempleDoor door;
    AadthiHeroMovement hero;
    GameObject assembly;
    Material stone, bronze, beamMaterial;
    LineRenderer sunlight;
    Vector3 receiver, sunOrigin;
    float hintUntil, turnReady, reachStarted = -1f;
    Vector3 reachTarget;
    bool pendingSolve;
    public bool Solved { get; private set; }
    public bool IsOpen => false;

    void Awake() { door = GetComponent<AadthiTempleDoor>(); }
    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        BuildPuzzle();
        UpdateBeams();
    }
    public void RestoreSolved()
    {
        Solved = true;
        if (!door) door = GetComponent<AadthiTempleDoor>();
        if (door) door.OpenForMission();
        for (int i = 0; i < StatueCount; i++) positions[i] = 0;
        if (assembly) { SetRotationsImmediately(); UpdateBeams(); }
    }
    // Called by the existing F-to-interact door. It does not lock the camera or player.
    public void Open()
    {
        if (Solved || !hero || hero.IsDead || hero.UiInputBlocked || NearestStatue() >= 0) return;
        hintUntil = Time.unscaledTime + 9f;
    }
    void Update()
    {
        if (!hero) hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (!assembly) return;
        for (int i = 0; i < StatueCount; i++)
            if (statues[i]) statues[i].rotation = Quaternion.RotateTowards(statues[i].rotation, targetRotations[i], 180f * Time.deltaTime);
        UpdateBeams();
        if (pendingSolve)
        {
            if (AllStatuesSettled()) { pendingSolve = false; Complete(); }
            return;
        }
        if (Solved || !hero || hero.IsDead || hero.UiInputBlocked || Time.time < turnReady) return;
        int nearest = NearestStatue();
        var keyboard = Keyboard.current;
        if (nearest >= 0 && keyboard != null && keyboard.fKey.wasPressedThisFrame)
        {
            Vector3 towardHero = Vector3.ProjectOnPlane(hero.transform.position - statues[nearest].position, Vector3.up).normalized;
            reachTarget = statues[nearest].position + towardHero * .55f + Vector3.up * 1.05f;
            reachStarted = Time.time;
            positions[nearest] = (positions[nearest] + 1) % Directions;
            turnReady = Time.time + .28f;
            SetTargetRotation(nearest);
            AadthiEncounterAudio.Play(mirrors[nearest], AadthiEncounterAudio.Cue.StoneTurn, .7f);
            UpdateBeams();
            // Defer opening one frame so the same F press cannot close the door.
            if (IsAligned(positions)) pendingSolve = true;
        }
    }
    void LateUpdate()
    {
        if (!hero || hero.IsDead || !hero.animator || !hero.animator.isHuman || !hero.animator.enabled || reachStarted < 0f) return;
        float t = (Time.time - reachStarted) / .65f;
        if (t < 0f || t > 1f) return;
        float weight = Mathf.Sin(Mathf.PI * t) * .75f;
        var upper = hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lower = hero.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var hand = hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (!upper || !lower || !hand) return;
        Vector3 target = Vector3.Lerp(hand.position, reachTarget, weight);
        Vector3 a = hand.position - upper.position, b = target - upper.position;
        if (a.sqrMagnitude > .001f && b.sqrMagnitude > .001f)
            upper.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a, b), weight) * upper.rotation;
        a = hand.position - lower.position; b = target - lower.position;
        if (a.sqrMagnitude > .001f && b.sqrMagnitude > .001f)
            lower.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a, b), weight * .65f) * lower.rotation;
    }
    public static bool IsAligned(int[] turns)
    {
        return turns != null && turns.Length == StatueCount && turns[0] == 0 && turns[1] == 0 && turns[2] == 0;
    }
    void Complete()
    {
        if (Solved || !IsAligned(positions)) return;
        Solved = true;
        UpdateBeams();
        if (door) door.OpenForMission();
        var checkpoint = hero ? hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>() : null;
        if (checkpoint) checkpoint.MarkPuzzleSolved();
        hintUntil = Time.unscaledTime + 4f;
    }
    int NearestStatue()
    {
        if (!hero) return -1;
        int nearest = -1; float best = InteractionDistance * InteractionDistance;
        for (int i = 0; i < StatueCount; i++)
        {
            if (!statues[i]) continue;
            Vector3 delta = hero.transform.position - statues[i].position;
            if (Mathf.Abs(delta.y) > 2.2f) continue;
            delta.y = 0;
            if (delta.sqrMagnitude < best) { best = delta.sqrMagnitude; nearest = i; }
        }
        return nearest;
    }
    void BuildPuzzle()
    {
        if (!door) return;
        assembly = new GameObject("First gate - sunlight guardians");
        assembly.transform.SetParent(transform, true);
        // Work in world metres: the imported gate has a scaled parent.
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 landing = new Vector3(-260f, transform.position.y, 190f);
        float side = Vector3.Dot(landing - transform.position, forward) < 0f ? -1f : 1f;
        Vector3 outward = forward * side;
        Vector3 origin = transform.position;
        Vector3[] floors = {
            Floor(origin - right * 4.5f + outward * 5.8f),
            Floor(origin + right * 4.5f + outward * 5.8f),
            Floor(origin + right * 4.5f + outward * 2.0f)
        };
        receiver = origin + outward * .65f + Vector3.up * 1.8f;
        stone = MakeMaterial("Gate guardian dark stone", new Color(.28f, .26f, .22f));
        bronze = MakeMaterial("Weathered mirror bronze", new Color(.52f, .34f, .13f));
        beamMaterial = MakeBeamMaterial();
        var guardianPrefab = Resources.Load<GameObject>("RoyalRoom/Guardian");
        for (int i = 0; i < StatueCount; i++)
        {
            var pivot = new GameObject("Sunlight guardian " + (i + 1));
            pivot.transform.SetParent(assembly.transform, true);
            pivot.transform.position = floors[i];
            statues[i] = pivot.transform;
            // Reuse the game's carved temple statue rather than a placeholder figure.
            if (guardianPrefab)
            {
                var sculpture = Instantiate(guardianPrefab, pivot.transform, false);
                sculpture.name = "Ancient carved guardian";
                sculpture.transform.localScale = Vector3.one * .44f;
                foreach (var c in sculpture.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            else
            {
                Piece(pivot.transform, PrimitiveType.Cylinder, "Stone body", new Vector3(0, .62f, 0), new Vector3(.6f, .55f, .6f), stone, false);
                Piece(pivot.transform, PrimitiveType.Sphere, "Stone head", new Vector3(0, 1.38f, 0), new Vector3(.45f, .55f, .45f), stone, false);
            }
            var baseStone = Piece(pivot.transform, PrimitiveType.Cylinder, "Guardian rotating plinth", new Vector3(0, .13f, 0), new Vector3(.76f, .13f, .76f), stone, true);
            // A bronze mirror and pointer visibly show which way the statue faces.
            var mirror = Piece(pivot.transform, PrimitiveType.Cylinder, "Bronze sunlight mirror", new Vector3(0, 1.55f, .30f), new Vector3(.43f, .035f, .43f), bronze, false);
            mirror.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Piece(pivot.transform, PrimitiveType.Cube, "Mirror direction pointer", new Vector3(0, 1.36f, .57f), new Vector3(.07f, .07f, .55f), bronze, false);
            mirrors[i] = floors[i] + Vector3.up * 1.55f;
            beams[i] = NewBeam("Reflected sunlight " + (i + 1), .065f);
        }
        sunOrigin = mirrors[0] - right * 2.6f + Vector3.up * 4.5f;
        sunlight = NewBeam("Sunlight from above", .09f);
        sunlight.SetPosition(0, sunOrigin); sunlight.SetPosition(1, mirrors[0]);
        var lockStone = Piece(assembly.transform, PrimitiveType.Sphere, "Sunlight lock on gate", Vector3.zero, Vector3.one * .30f, bronze, false);
        lockStone.position = receiver;
        SetRotationsImmediately();
    }
    Vector3 Floor(Vector3 position)
    {
        // The temple entrance floor may not be perfectly level.
        float closest = 2.5f, height = position.y;
        foreach (var hit in Physics.RaycastAll(position + Vector3.up * 5f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider && !hit.collider.transform.IsChildOf(transform) && (!hero || !hit.collider.transform.IsChildOf(hero.transform)) && hit.normal.y > .6f)
            {
                float difference = Mathf.Abs(hit.point.y - position.y);
                if (difference < closest) { closest = difference; height = hit.point.y; }
            }
        position.y = height;
        return position;
    }
    static Material MakeMaterial(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (!shader) return null;
        var mat = new Material(shader) { name = name, color = color };
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .25f);
        return mat;
    }
    static Material MakeBeamMaterial()
    {
        var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) return null;
        var mat = new Material(shader) { name = "Warm sunlight beam" };
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        return mat;
    }
    Transform Piece(Transform parent, PrimitiveType type, string label, Vector3 pos, Vector3 scale, Material material, bool collision)
    {
        var go = GameObject.CreatePrimitive(type); go.name = label;
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
        if (material) go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) { var c = go.GetComponent<Collider>(); if (c) { c.enabled = false; Destroy(c); } }
        return go.transform;
    }
    LineRenderer NewBeam(string label, float width)
    {
        var obj = new GameObject(label, typeof(LineRenderer)); obj.transform.SetParent(assembly.transform, false);
        var line = obj.GetComponent<LineRenderer>(); line.useWorldSpace = true; line.positionCount = 2;
        line.startWidth = width; line.endWidth = width * .8f; line.numCapVertices = 3;
        line.sharedMaterial = beamMaterial; line.startColor = new Color(1f, .80f, .33f, .85f); line.endColor = new Color(1f, .91f, .58f, .85f);
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
        return line;
    }
    void SetTargetRotation(int i)
    {
        Vector3 destination = i < StatueCount - 1 ? mirrors[i + 1] : receiver;
        Vector3 flat = Vector3.ProjectOnPlane(destination - mirrors[i], Vector3.up);
        if (flat.sqrMagnitude < .001f) flat = Vector3.forward;
        targetRotations[i] = Quaternion.LookRotation(flat) * Quaternion.Euler(0f, positions[i] * TurnAngle, 0f);
    }
    void SetRotationsImmediately()
    {
        for (int i = 0; i < StatueCount; i++) { SetTargetRotation(i); if (statues[i]) statues[i].rotation = targetRotations[i]; }
    }
    bool AllStatuesSettled()
    {
        for (int i = 0; i < StatueCount; i++)
            if (!statues[i] || Quaternion.Angle(statues[i].rotation, targetRotations[i]) > 1f) return false;
        return true;
    }
    void UpdateBeams()
    {
        bool incoming = true;
        for (int i = 0; i < StatueCount; i++)
        {
            illuminated[i] = incoming;
            if (!beams[i]) continue;
            beams[i].enabled = incoming;
            if (incoming)
            {
                Vector3 end = i < StatueCount - 1 ? mirrors[i + 1] : receiver;
                bool settled = statues[i] && Quaternion.Angle(statues[i].rotation, targetRotations[i]) <= 1f;
                if (positions[i] != 0 || !settled) end = mirrors[i] + statues[i].forward * 2.1f;
                beams[i].SetPosition(0, mirrors[i]); beams[i].SetPosition(1, end);
            }
            incoming = incoming && positions[i] == 0 && statues[i] && Quaternion.Angle(statues[i].rotation, targetRotations[i]) <= 1f;
        }
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead || hero.UiInputBlocked) return;
        float width = Mathf.Min(760f, Screen.width - 30f);
        if (Time.unscaledTime < hintUntil)
        {
            string message = Solved ? "ஒளி பூட்டை அடைந்தது. கதவு திறக்கிறது." : "ஒளி மூன்று காவலர்கள் வழியாக வாயிலுக்கு செல்ல வேண்டும்.\nஒவ்வொரு சிலைக்கும் அருகே சென்று [F] அழுத்தி திருப்புங்கள்.";
            AadthiTamilGUI.Box(new Rect((Screen.width - width) * .5f, Screen.height * .16f, width, 65f), message, 17);
        }
        if (Solved) return;
        int nearest = NearestStatue();
        if (nearest >= 0)
            AadthiTamilGUI.Box(new Rect((Screen.width - 450f) * .5f, Screen.height - 110f, 450f, 45f), "[F] கல் சிலையைத் திருப்புங்கள்", 17);
        else if (door && door.CanInteract())
            AadthiTamilGUI.Box(new Rect((Screen.width - 450f) * .5f, Screen.height - 110f, 450f, 45f), "[F] வாயிலின் குறிப்பைப் படியுங்கள்", 17);
    }
    void OnDestroy()
    {
        if (assembly) Destroy(assembly);
        if (stone) Destroy(stone);
        if (bronze) Destroy(bronze);
        if (beamMaterial) Destroy(beamMaterial);
    }
}
