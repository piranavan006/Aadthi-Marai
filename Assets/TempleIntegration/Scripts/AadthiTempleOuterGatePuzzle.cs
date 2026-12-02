using UnityEngine;
using UnityEngine.InputSystem;

// Three rotating stone channels carry water from the river to the gate's lock.
// Keep the public save-game interface used by RoyalAdventureCheckpoint.
public sealed class AadthiTempleOuterGatePuzzle : MonoBehaviour
{
    const int Count = 3;
    const int Directions = 4;
    const float InteractionDistance = 1.9f;
    readonly int[] positions = { 1, 2, 3 };
    readonly Transform[] wheels = new Transform[Count];
    readonly Quaternion[] targets = new Quaternion[Count];
    readonly Vector3[] centres = new Vector3[Count];
    readonly GameObject[] wheelWater = new GameObject[Count];
    readonly GameObject[] channelWater = new GameObject[Count];
    AadthiTempleDoor door;
    AadthiHeroMovement hero;
    GameObject assembly;
    Material stone, darkStone, water, bronze;
    Transform basinWater;
    Vector3 receiver;
    float hintUntil, turnReady, fill, reachStarted = -1f;
    Vector3 reachTarget;
    public bool Solved { get; private set; }
    public bool IsOpen => false;

    void Awake() { door = GetComponent<AadthiTempleDoor>(); }
    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        BuildPuzzle();
        if (Solved) SetRotationsImmediately();
        UpdateWater();
    }

    public void RestoreSolved()
    {
        Solved = true;
        for (int i = 0; i < Count; i++) positions[i] = 0;
        fill = 1f;
        if (!door) door = GetComponent<AadthiTempleDoor>();
        if (door) door.OpenForMission();
        if (assembly) { SetRotationsImmediately(); UpdateWater(); }
    }

    // The door handles F as well; a nearby wheel always takes priority.
    public void Open()
    {
        if (Solved || !hero || hero.IsDead || hero.UiInputBlocked || NearestWheel() >= 0) return;
        hintUntil = Time.unscaledTime + 9f;
    }

    void Update()
    {
        if (!hero) hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (!assembly) return;
        for (int i = 0; i < Count; i++)
            if (wheels[i]) wheels[i].rotation = Quaternion.RotateTowards(wheels[i].rotation, targets[i], 180f * Time.deltaTime);

        bool flowing = UpdateWater();
        if (!Solved && flowing)
        {
            fill = Mathf.MoveTowards(fill, 1f, Time.deltaTime / 2f);
            UpdateBasin();
            if (fill >= 1f) Complete();
        }
        else if (!Solved && fill > 0f)
        {
            fill = Mathf.MoveTowards(fill, 0f, Time.deltaTime / 3f);
            UpdateBasin();
        }

        if (Solved || !hero || hero.IsDead || hero.UiInputBlocked || Cursor.lockState != CursorLockMode.Locked || Time.time < turnReady) return;
        int nearest = NearestWheel();
        var keyboard = Keyboard.current;
        if (nearest >= 0 && keyboard != null && keyboard.fKey.wasPressedThisFrame)
        {
            Vector3 towardsHero = Vector3.ProjectOnPlane(hero.transform.position - centres[nearest], Vector3.up).normalized;
            reachTarget = centres[nearest] + towardsHero * .35f + Vector3.up * .55f;
            reachStarted = Time.time;
            positions[nearest] = (positions[nearest] + 1) % Directions;
            turnReady = Time.time + .5f;
            SetTargetRotation(nearest);
            AadthiEncounterAudio.Play(centres[nearest], AadthiEncounterAudio.Cue.StoneTurn, .7f);
        }
    }

    void LateUpdate()
    {
        if (!hero || hero.IsDead || !hero.animator || !hero.animator.isHuman || !hero.animator.enabled || reachStarted < 0f) return;
        float t = (Time.time - reachStarted) / .65f;
        if (t < 0f || t > 1f) return;
        float weight = Mathf.Sin(Mathf.PI * t) * .65f;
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
        return turns != null && turns.Length == Count && turns[0] == 0 && turns[1] == 0 && turns[2] == 0;
    }

    void Complete()
    {
        if (Solved || !IsAligned(positions)) return;
        Solved = true;
        if (door) door.OpenForMission();
        var checkpoint = hero ? hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>() : null;
        if (checkpoint) checkpoint.MarkPuzzleSolved();
        hintUntil = Time.unscaledTime + 5f;
    }

    int NearestWheel()
    {
        if (!hero) return -1;
        int nearest = -1;
        float best = InteractionDistance * InteractionDistance;
        for (int i = 0; i < Count; i++)
        {
            if (!wheels[i]) continue;
            Vector3 delta = hero.transform.position - centres[i];
            if (Mathf.Abs(delta.y) > 2f) continue;
            delta.y = 0f;
            if (delta.sqrMagnitude < best) { best = delta.sqrMagnitude; nearest = i; }
        }
        return nearest;
    }

    void BuildPuzzle()
    {
        if (!door) return;
        assembly = new GameObject("First gate - river channels");
        assembly.transform.SetParent(transform, true);
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 landing = new Vector3(-260f, transform.position.y, 190f);
        Vector3 outward = forward * (Vector3.Dot(landing - transform.position, forward) < 0f ? -1f : 1f);
        Vector3 origin = transform.position;
        // Keep the whole mechanism inside the clear gate frontage instead of
        // passing the side-wall masonry and its projecting stair edges.
        centres[0] = Floor(origin + right * 2.0f + outward * 7f);
        centres[1] = Floor(origin + right * 3.1f + outward * 4.4f);
        centres[2] = Floor(origin + right * 2.0f + outward * 2.3f);
        Vector3 source = Floor(origin + right * 2.0f + outward * 11f);
        receiver = Floor(origin + right * 2.0f + outward * 1.0f);

        stone = MakeMaterial("Weathered channel stone", new Color(.35f, .32f, .26f), .15f);
        darkStone = MakeMaterial("Wet carved stone", new Color(.18f, .19f, .17f), .25f);
        water = MakeMaterial("Water in stone channels", new Color(.12f, .38f, .40f), .85f);
        bronze = MakeMaterial("Aged lock bronze", new Color(.38f, .27f, .13f), .32f);

        for (int i = 0; i < Count; i++)
        {
            var baseObject = new GameObject("Channel pedestal " + (i + 1));
            baseObject.transform.SetParent(assembly.transform, true);
            baseObject.transform.position = centres[i];
            Piece(baseObject.transform, PrimitiveType.Cylinder, "Carved stone base", new Vector3(0, .12f, 0), new Vector3(1.05f, .12f, 1.05f), stone, true);
            var wheel = new GameObject("Rotating water channel " + (i + 1));
            wheel.transform.SetParent(baseObject.transform, false);
            wheels[i] = wheel.transform;
            Piece(wheels[i], PrimitiveType.Cylinder, "Rotating stone", new Vector3(0, .275f, 0), new Vector3(.91f, .055f, .91f), darkStone, false);
            Piece(wheels[i], PrimitiveType.Cylinder, "Shallow water basin", new Vector3(0, .337f, 0), new Vector3(.28f, .009f, .28f), darkStone, false);
            var pool = Piece(wheels[i], PrimitiveType.Cylinder, "Water in bowl", new Vector3(0, .35f, 0), new Vector3(.25f, .006f, .25f), water, false);
            Piece(wheels[i], PrimitiveType.Cube, "Carved outlet bed", new Vector3(0, .335f, .28f), new Vector3(.22f, .025f, .5f), darkStone, false);
            Piece(wheels[i], PrimitiveType.Cube, "Left outlet rim", new Vector3(-.14f, .37f, .28f), new Vector3(.06f, .09f, .48f), stone, false);
            Piece(wheels[i], PrimitiveType.Cube, "Right outlet rim", new Vector3(.14f, .37f, .28f), new Vector3(.06f, .09f, .48f), stone, false);
            var flow = Piece(wheels[i], PrimitiveType.Cube, "Water in outlet", new Vector3(0, .355f, .28f), new Vector3(.19f, .012f, .48f), water, false);
            var wet = new GameObject("Water on turning stone");
            wet.transform.SetParent(wheels[i], false);
            pool.SetParent(wet.transform, true);
            flow.SetParent(wet.transform, true);
            wheelWater[i] = wet;
        }

        // The troughs remain on the ground; only water reaching a correctly
        // aligned stone is allowed to continue to the next section.
        BuildChannel(source + Vector3.up * .35f, centres[0] + Vector3.up * .35f, "River supply", true);
        for (int i = 0; i < Count; i++)
        {
            Vector3 end = i + 1 < Count ? centres[i + 1] : receiver;
            channelWater[i] = BuildChannel(centres[i] + Vector3.up * .35f, end + Vector3.up * .35f, "Watercourse " + (i + 1), false);
        }
        var lockBase = new GameObject("Gate water lock");
        lockBase.transform.SetParent(assembly.transform, true);
        lockBase.transform.position = receiver;
        Piece(lockBase.transform, PrimitiveType.Cylinder, "Lock basin", new Vector3(0, .13f, 0), new Vector3(.92f, .13f, .92f), stone, true);
        Piece(lockBase.transform, PrimitiveType.Cylinder, "Basin inner stone", new Vector3(0, .265f, 0), new Vector3(.72f, .018f, .72f), darkStone, false);
        basinWater = Piece(lockBase.transform, PrimitiveType.Cylinder, "Water filling lock", new Vector3(0, .28f, 0), new Vector3(.68f, .006f, .68f), water, false);
        Piece(lockBase.transform, PrimitiveType.Cylinder, "Bronze lock centre", new Vector3(0, .3f, 0), new Vector3(.13f, .035f, .13f), bronze, false);
        SetRotationsImmediately();
        UpdateBasin();
    }

    GameObject BuildChannel(Vector3 start, Vector3 end, string label, bool source)
    {
        var root = new GameObject(label);
        root.transform.SetParent(assembly.transform, true);
        var waterGroup=new GameObject("Water flow");waterGroup.transform.SetParent(root.transform,false);
        Vector3 flat=Vector3.ProjectOnPlane(end-start,Vector3.up);
        if(flat.sqrMagnitude<.001f)return waterGroup;
        // Stop at the edge of each bowl and follow the actual ground in short
        // sections; a single straight bar cuts through steps between endpoints.
        Vector3 direction=flat.normalized;float trim=Mathf.Min(.40f,flat.magnitude*.2f);
        start+=direction*trim;end-=direction*trim;
        int sections=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(start,end)/.65f));
        Vector3 previous=Floor(start)+Vector3.up*.35f;
        for(int i=1;i<=sections;i++)
        {
            Vector3 next=Floor(Vector3.Lerp(start,end,i/(float)sections))+Vector3.up*.35f;
            Vector3 delta=next-previous;float length=delta.magnitude;
            if(length>.001f)
            {
                var part=new GameObject("Ground-following channel");part.transform.SetParent(root.transform,true);
                part.transform.position=(previous+next)*.5f;part.transform.rotation=Quaternion.LookRotation(delta.normalized,Vector3.up);
                Piece(part.transform, PrimitiveType.Cube, "Stone channel bed", new Vector3(0, -.045f, 0), new Vector3(.39f, .10f, length+.02f), darkStone, false);
                Piece(part.transform, PrimitiveType.Cube, "Stone bank left", new Vector3(-.23f, 0, 0), new Vector3(.10f, .18f, length+.02f), stone, false);
                Piece(part.transform, PrimitiveType.Cube, "Stone bank right", new Vector3(.23f, 0, 0), new Vector3(.10f, .18f, length+.02f), stone, false);
                var flow=Piece(part.transform, PrimitiveType.Cube, "Water", new Vector3(0, .015f, 0), new Vector3(.32f, .014f, length+.02f), water, false);
                flow.SetParent(waterGroup.transform,true);
            }
            previous=next;
        }
        waterGroup.SetActive(source);return waterGroup;
    }

    Vector3 Floor(Vector3 position)
    {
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

    static Material MakeMaterial(string name, Color color, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (!shader) return null;
        var mat = new Material(shader) { name = name, color = color };
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }
    Transform Piece(Transform parent, PrimitiveType type, string label, Vector3 pos, Vector3 scale, Material material, bool collision)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        if (material) obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) { var c = obj.GetComponent<Collider>(); if (c) { c.enabled = false; Destroy(c); } }
        return obj.transform;
    }
    void SetTargetRotation(int i)
    {
        Vector3 destination = i + 1 < Count ? centres[i + 1] : receiver;
        Vector3 direction = Vector3.ProjectOnPlane(destination - centres[i], Vector3.up);
        if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
        targets[i] = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, positions[i] * 90f, 0f);
    }
    void SetRotationsImmediately()
    {
        for (int i = 0; i < Count; i++) { SetTargetRotation(i); if (wheels[i]) wheels[i].rotation = targets[i]; }
    }
    bool UpdateWater()
    {
        bool incoming = true;
        for (int i = 0; i < Count; i++)
        {
            if (wheelWater[i]) wheelWater[i].SetActive(incoming);
            bool settled = wheels[i] && Quaternion.Angle(wheels[i].rotation, targets[i]) <= 1f;
            incoming = incoming && positions[i] == 0 && settled;
            if (channelWater[i]) channelWater[i].SetActive(incoming);
        }
        return incoming;
    }
    void UpdateBasin()
    {
        if (!basinWater) return;
        basinWater.gameObject.SetActive(fill > .001f);
        basinWater.localPosition = new Vector3(0, .28f + fill * .045f, 0);
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead || hero.UiInputBlocked) return;
        float width = Mathf.Min(760f, Screen.width - 30f);
        if (Time.unscaledTime < hintUntil)
        {
            string message = Solved ? "நீர் பூட்டை அடைந்தது. கதவு திறக்கிறது." : "நீரை மூன்று கல் வாய்க்கால்கள் வழியாகப் பூட்டுக்குக் கொண்டு செல்லுங்கள்.\nஒவ்வொரு கல்லின் அருகிலும் [F] அழுத்தித் திருப்புங்கள்.";
            AadthiTamilGUI.Box(new Rect((Screen.width - width) * .5f, Screen.height * .16f, width, 65f), message, 17);
        }
        if (Solved) return;
        if (NearestWheel() >= 0)
            AadthiTamilGUI.Box(new Rect((Screen.width - 450f) * .5f, Screen.height - 110f, 450f, 45f), "[F] கல் வாய்க்காலைத் திருப்புங்கள்", 17);
        else if (door && door.CanInteract())
            AadthiTamilGUI.Box(new Rect((Screen.width - 450f) * .5f, Screen.height - 110f, 450f, 45f), "[F] வாயிலின் குறிப்பைப் படியுங்கள்", 17);
    }
    void OnDestroy()
    {
        if (assembly) Destroy(assembly);
        if (stone) Destroy(stone);
        if (darkStone) Destroy(darkStone);
        if (water) Destroy(water);
        if (bronze) Destroy(bronze);
    }
}
