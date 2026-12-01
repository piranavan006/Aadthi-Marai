using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// The river is built in the active game scene so all terrain edits are made on
// runtime copies. The original forest terrain assets are never overwritten.
[DefaultExecutionOrder(400)]
public sealed class AadthiForestRiver : MonoBehaviour
{
    const float Centre = -615f, HalfWidth = 6.2f, Surface = .65f;
    const float South = -130f, North = 150f, CrossingZ = 20f;
    const string RootName = "AADTHI - Forest river and waterwheel";
    readonly List<TerrainData> runtimeTerrains = new List<TerrainData>();
    readonly List<Mesh> runtimeMeshes = new List<Mesh>();
    readonly List<Transform> controls = new List<Transform>();
    readonly int[] turns = { 2, 0, 3 };
    readonly int[] solution = { 0, 1, 2 };
    readonly float[] displayTurns = { 180f, 0f, 270f };
    static readonly string[] Signs = { "நீர்", "மரம்", "பறவை", "சூரியன்" };
    enum BridgePhase { Puzzle, Lowering, Open, Falling, Resetting }
    BridgePhase phase;
    readonly List<Collider> deckColliders = new List<Collider>();
    BoxCollider raisedBridgeBarrier;
    Transform wheel, bridge;
    Material stone, wood, iron, gold, water;
    AadthiHeroMovement hero;
    CharacterController motor;
    JungleHealth health;
    AudioSource mechanismAudio, bridgeMotionAudio;
    AudioClip turnSound, bridgeSound, bridgeLoweringSound, bridgeLandingSound;
    float bridgeAmount, nextHeroSearch, phaseTime, remainingSeconds;
    int nearby = -1;
    GUIStyle prompt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == RootName) return;
        var go = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<AadthiForestRiver>();
    }

    void OnEnable()
    {
        // Restore this subscription after a Play Mode script reload so a
        // subsequent restart rebuilds the river and both map overlays.
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    void Start()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!lit) { enabled = false; return; }
        stone = Material(lit, new Color(.26f, .28f, .24f), .06f);
        wood = Material(lit, new Color(.25f, .16f, .095f), .04f);
        iron = Material(lit, new Color(.19f, .18f, .15f), .28f);
        gold = Material(lit, new Color(.72f, .48f, .17f), .27f);
        foreach (var source in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (!source || !source.HasProperty("_BaseMap") || !source.GetTexture("_BaseMap")) continue;
            if (source.name == "TreeBark") { wood.SetTexture("_BaseMap", source.GetTexture("_BaseMap")); wood.color = new Color(.72f, .65f, .54f); }
            if (source.name == "AgedGranite1") { stone.SetTexture("_BaseMap", source.GetTexture("_BaseMap")); stone.color = new Color(.62f, .65f, .58f); }
        }
        var existingWater = GameObject.Find("River - depth refraction and reflected canopy");
        var renderer = existingWater ? existingWater.GetComponent<Renderer>() : null;
        var shader = Shader.Find("Jungle/FlowingWater");
        water = renderer && renderer.sharedMaterial ? renderer.sharedMaterial : shader ? new Material(shader) : Material(lit, new Color(.04f, .18f, .18f), .5f);
        CarveChannel();
        BuildRiver();
        BuildBridgeAndWheel();
        // A raised or moving bridge must never lift the hero.
        SetDeckCollision(false);
        InstallMapOverlays();
        Physics.SyncTransforms();
    }

    static Material Material(Shader shader, Color colour, float smoothness)
    {
        var m = new Material(shader); m.color = colour;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
    static float RiverX(float z) { return Centre + 1.5f * Mathf.Sin((z - CrossingZ) * .025f); }

    void CarveChannel()
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            var pos = terrain.transform.position; var data = terrain.terrainData;
            if (!data || RiverX(pos.z) + HalfWidth + 3 < pos.x || RiverX(pos.z) - HalfWidth - 3 > pos.x + data.size.x || pos.z > North || pos.z + data.size.z < South) continue;
            // Copy before editing: terrain assets can be shared with other scenes.
            var copy = Instantiate(data); copy.name = data.name + " (river runtime)";
            terrain.terrainData = copy;
            var collider = terrain.GetComponent<TerrainCollider>(); if (collider) collider.terrainData = copy;
            runtimeTerrains.Add(copy);
            int n = copy.holesResolution;
            var holes = copy.GetHoles(0, 0, n, n);
            for (int z = 0; z < n; z++)
            {
                float wz = pos.z + (z + .5f) * copy.size.z / n;
                if (wz < South || wz > North) continue;
                float x = RiverX(wz);
                for (int i = 0; i < n; i++)
                {
                    float wx = pos.x + (i + .5f) * copy.size.x / n;
                    if (Mathf.Abs(wx - x) < HalfWidth - .4f) holes[z, i] = false;
                }
            }
            copy.SetHoles(0, 0, holes);
        }
        // Remove only trees whose trunks are in the new channel. This is a
        // runtime-only change and does not delete or edit the forest assets.
        foreach (var wind in FindObjectsByType<JungleTreeWind>())
        {
            var p = wind.transform.position;
            if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth - .4f)
                wind.gameObject.SetActive(false);
        }
        foreach (var item in FindObjectsByType<Transform>())
        {
            string name = item.name;
            if (name != "Village overgrowth tree" && name != "Jungle bush filling open forest floor" &&
                name != "Pathside bush - open walking lane" && name != "Clear worn village street paving" &&
                name != "Adjusted village lane paving" && name != "Collapsed weathered temple rubble" &&
                name != "Collapsed old village rubble" && name != "Low thorn bramble - off the trail") continue;
            var p = item.position;
            if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth + .2f)
                item.gameObject.SetActive(false);
        }
        // Fallen leaves are batched into large meshes spanning both land and
        // water. Filter only their river triangles, leaving the banks intact.
        foreach (var filter in FindObjectsByType<MeshFilter>())
        {
            if (filter.name != "Natural dry leaf litter patch" || !filter.sharedMesh) continue;
            var renderer = filter.GetComponent<Renderer>(); if (!renderer) continue;
            var b = renderer.bounds;
            if (b.max.x < Centre - HalfWidth - 3 || b.min.x > Centre + HalfWidth + 3 || b.max.z < South || b.min.z > North) continue;
            // Static batching replaces each filter with a shared combined mesh;
            // assigning a filtered mesh cannot alter that draw. Hide just the
            // intersecting patch in this case, not the surrounding forest.
            if (renderer.isPartOfStaticBatch) { renderer.enabled = false; continue; }
            if (!filter.sharedMesh.isReadable) continue;
            var original = filter.sharedMesh; var vertices = original.vertices; var old = original.triangles;
            var kept = new List<int>(old.Length);
            for (int i = 0; i + 2 < old.Length; i += 3)
            {
                Vector3 local = (vertices[old[i]] + vertices[old[i + 1]] + vertices[old[i + 2]]) / 3f;
                Vector3 p = filter.transform.TransformPoint(local);
                if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth + .3f) continue;
                kept.Add(old[i]); kept.Add(old[i + 1]); kept.Add(old[i + 2]);
            }
            var copy = Instantiate(original); copy.name = original.name + " (river cleared)";
            copy.SetTriangles(kept, 0); copy.RecalculateBounds(); filter.sharedMesh = copy; runtimeMeshes.Add(copy);
        }
    }

    void BuildRiver()
    {
        const int sections = 180, across = 8;
        var vertices = new Vector3[(sections + 1) * (across + 1)];
        var uvs = new Vector2[vertices.Length];
        var indices = new int[sections * across * 6]; int k = 0;
        for (int z = 0; z <= sections; z++)
        {
            float wz = Mathf.Lerp(South - 15, North + 15, z / (float)sections);
            // The last metres meet the surrounding sea at its existing level.
            float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min((wz - South + 15) / 16f, (North + 15 - wz) / 16f)));
            float y = Mathf.Lerp(.05f, Surface, blend);
            for (int x = 0; x <= across; x++)
            {
                int v = z * (across + 1) + x; float u = x / (float)across;
                vertices[v] = new Vector3(RiverX(wz) + (u * 2 - 1) * HalfWidth, y, wz);
                uvs[v] = new Vector2(u, z * .1f);
                if (z == sections || x == across) continue;
                indices[k++] = v; indices[k++] = v + across + 1; indices[k++] = v + 1;
                indices[k++] = v + 1; indices[k++] = v + across + 1; indices[k++] = v + across + 2;
            }
        }
        var mesh = new Mesh { name = "Forest river flowing surface" };
        mesh.vertices = vertices; mesh.uv = uvs; mesh.triangles = indices; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var surface = new GameObject("Flowing river to the sea", typeof(MeshFilter), typeof(MeshRenderer));
        surface.transform.SetParent(transform, false); surface.GetComponent<MeshFilter>().sharedMesh = mesh;
        surface.GetComponent<MeshRenderer>().sharedMaterial = water;
    }

    GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Material mat, bool solid = true)
    {
        var part = GameObject.CreatePrimitive(type); part.name = name; part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition; part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) { var c = part.GetComponent<Collider>(); if (c) Destroy(c); }
        return part;
    }
    Transform Group(string name, Transform parent, Vector3 position)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position; return go.transform;
    }
    void BuildBridgeAndWheel()
    {
        float x = RiverX(CrossingZ); float y = 1.15f;
        // Fixed bridge pivot rests on the western bank. Deck lowers over the river.
        bridge = Group("Counterweighted bridge hinge", transform, new Vector3(x - 7.3f, y + .2f, CrossingZ));
        for (int i = 0; i < 23; i++)
        {
            var plank = Part("Weathered bridge plank", PrimitiveType.Cube, bridge, new Vector3(.32f + i * .64f, 0, 0), new Vector3(.60f, .22f, 3.1f), wood);
            deckColliders.Add(plank.GetComponent<Collider>());
        }
        foreach (float z in new[] { -1.36f, 1.36f })
        {
            var beam = Part("Bridge support beam", PrimitiveType.Cube, bridge, new Vector3(7.35f, -.20f, z), new Vector3(14.7f, .25f, .22f), wood);
            deckColliders.Add(beam.GetComponent<Collider>());
            // Full-length wooden crossbars with a continuous collision guard.
            // The guard travels with the deck and is disabled as it falls.
            Part("Bridge upper safety rail", PrimitiveType.Cube, bridge, new Vector3(7.35f, 1.08f, z), new Vector3(14.7f, .16f, .16f), wood, false);
            Part("Bridge lower safety rail", PrimitiveType.Cube, bridge, new Vector3(7.35f, .54f, z), new Vector3(14.7f, .14f, .14f), wood, false);
            for (int i = 0; i <= 7; i++)
                Part("Bridge safety post", PrimitiveType.Cube, bridge, new Vector3(.18f + i * 2.05f, .58f, z), new Vector3(.16f, 1.16f, .16f), wood, false);
            var guard = new GameObject("Bridge side safety collision");
            guard.transform.SetParent(bridge, false);
            var guardCollider = guard.AddComponent<BoxCollider>();
            guardCollider.center = new Vector3(7.35f, .72f, z);
            guardCollider.size = new Vector3(14.7f, 1.3f, .16f);
            deckColliders.Add(guardCollider);
        }
        bridge.localRotation = Quaternion.Euler(0, 0, 76);
        // The deck's moving colliders stay off while raised. A separate,
        // stationary face stops the hero without lifting them with the deck.
        var face = new GameObject("Raised bridge collision face");
        face.transform.SetParent(transform, false);
        face.transform.localPosition = new Vector3(x - 7.4f, y + 1.8f, CrossingZ);
        raisedBridgeBarrier = face.AddComponent<BoxCollider>();
        raisedBridgeBarrier.size = new Vector3(.25f, 3.6f, 3.1f);
        Part("West stone pier", PrimitiveType.Cube, transform, new Vector3(x - 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);
        Part("East stone pier", PrimitiveType.Cube, transform, new Vector3(x + 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);

        wheel = Group("Water-driven wooden wheel", transform, new Vector3(x - 2.5f, 1.35f, CrossingZ - 6.1f));
        var axle = Part("Wheel hub", PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(.42f, 1.6f, .42f), iron, false);
        axle.transform.localRotation = Quaternion.Euler(0, 0, 90);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2 / 12f;
            var spoke = Part("Wheel spoke", PrimitiveType.Cube, wheel, new Vector3(0, Mathf.Cos(a) * .9f, Mathf.Sin(a) * .9f), new Vector3(.16f, 1.8f, .16f), wood, false);
            spoke.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0);
            var paddle = Part("Wheel paddle", PrimitiveType.Cube, wheel, new Vector3(0, Mathf.Cos(a) * 1.8f, Mathf.Sin(a) * 1.8f), new Vector3(1.5f, .20f, .52f), wood, false);
            paddle.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0);
        }
        // The same mechanism can be operated from either bank after it resets.
        for (int side = 0; side < 2; side++)
        for (int i = 0; i < 3; i++)
        {
            // Each bank faces the other. Mirror the stone positions so that
            // while facing the bridge the clue reads 1, 2, 3 from left to right.
            float z = CrossingZ + (side == 0 ? 3f - i * 3f : -3f + i * 3f);
            var root = Group("Stone flow control " + (i + 1), transform, new Vector3(x + (side == 0 ? -10.2f : 10.2f), y, z));
            Part("Carved stone pedestal", PrimitiveType.Cube, root, new Vector3(0, .35f, 0), new Vector3(1.2f, .7f, 1.2f), stone);
            Part("Fixed golden direction mark", PrimitiveType.Cube, root, new Vector3(0, .73f, .49f), new Vector3(.14f, .10f, .20f), gold, false);
            var dial = Group("Turning carved stone", root, new Vector3(0, .83f, 0)); controls.Add(dial);
            Part("Stone dial", PrimitiveType.Cylinder, dial, Vector3.zero, new Vector3(.86f, .12f, .86f), stone);
            for (int glyph = 0; glyph < Signs.Length; glyph++)
            {
                float angle = -glyph * Mathf.PI * .5f;
                AadthiTamilGUI.WorldLabel(dial, Signs[glyph], new Vector3(Mathf.Sin(angle) * .26f, .135f, Mathf.Cos(angle) * .26f), Quaternion.Euler(90f, 0f, 0f), new Vector2(.34f,.12f), new Color(1f,.82f,.42f));
            }
            dial.localRotation = Quaternion.Euler(0, displayTurns[i], 0);
        }
        CreateRiverAudio(new Vector3(x - 5f, 1.6f, CrossingZ));
    }

    void CreateRiverAudio(Vector3 position)
    {
        // Soft, looped filtered noise; generated deterministically without external assets.
        const int rate = 22050, count = rate * 4;
        float[] samples = new float[count]; uint random = 1907; float filtered = 0f;
        for (int i = 0; i < count; i++)
        {
            random = random * 1664525u + 1013904223u;
            float noise = ((random >> 8) / 8388608f) - 1f;
            filtered = Mathf.Lerp(filtered, noise, .12f);
            float fade = Mathf.Min(1f, Mathf.Min(i, count - 1 - i) / 500f);
            samples[i] = filtered * .24f * fade;
        }
        var clip = AudioClip.Create("Forest river current", count, 1, rate, false); clip.SetData(samples, 0);
        var go = new GameObject("River current sound", typeof(AudioSource)); go.transform.SetParent(transform, false); go.transform.position = position;
        var source = go.GetComponent<AudioSource>(); source.clip = clip; source.loop = true; source.spatialBlend = 1f; source.minDistance = 10f; source.maxDistance = 70f; source.volume = .55f; source.Play();
        mechanismAudio = source; turnSound = Resources.Load<AudioClip>("GuardianAudio/StoneImpact");
        bridgeSound = Resources.Load<AudioClip>("GuardianAudio/StoneBreak");
        var movement = new GameObject("Bridge wooden mechanism sound", typeof(AudioSource));
        movement.transform.SetParent(transform, false);
        movement.transform.position = new Vector3(RiverX(CrossingZ), 2f, CrossingZ);
        bridgeMotionAudio = movement.GetComponent<AudioSource>();
        bridgeMotionAudio.spatialBlend = .75f; bridgeMotionAudio.minDistance = 12f;
        bridgeMotionAudio.maxDistance = 80f; bridgeMotionAudio.rolloffMode = AudioRolloffMode.Linear;
        bridgeMotionAudio.volume = .8f; bridgeMotionAudio.playOnAwake = false;
        bridgeLoweringSound = CreateBridgeSound(false);
        bridgeLandingSound = CreateBridgeSound(true);
    }

    static AudioClip CreateBridgeSound(bool landing)
    {
        const int rate = 22050;
        int count = Mathf.RoundToInt(rate * (landing ? .8f : 4f));
        var samples = new float[count]; var random = new System.Random(landing ? 184 : 126);
        float low = 0f, grain = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate; float n = (float)random.NextDouble() * 2f - 1f;
            low += (n - low) * .035f; grain += (n - grain) * .22f;
            float value;
            if (landing)
            {
                float decay = Mathf.Exp(-t * 7f);
                value = (low * 1.6f + grain * .5f + Mathf.Sin(2f * Mathf.PI * 65f * t) * .35f) * decay;
            }
            else
            {
                float cycle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * .72f * t)), 3f);
                float creak = Mathf.Sin(2f * Mathf.PI * (83f * t + 5f * Mathf.Sin(t * 1.3f))) * (.025f + cycle * .10f);
                float clatter = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 3.2f * t)), 12f);
                float fade = Mathf.Clamp01(Mathf.Min(t / .15f, (4f - t) / .15f));
                value = (low * .8f + grain * (.10f + .18f * cycle + .15f * clatter) + creak) * fade;
            }
            samples[i] = Mathf.Clamp(value, -.9f, .9f);
        }
        var clip = AudioClip.Create(landing ? "Wooden bridge landing" : "Wooden bridge lowering", count, 1, rate, false);
        clip.SetData(samples, 0); return clip;
    }

    void InstallMapOverlays()
    {
        foreach (var existing in FindObjectsByType<AadthiTempleBoundaryGraphic>(FindObjectsInactive.Include))
        {
            if (!existing.data) continue;
            var go = new GameObject("Forest river map", typeof(RectTransform), typeof(CanvasRenderer), typeof(AadthiForestRiverMap));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(existing.transform.parent, false);
            rect.anchorMin = ((RectTransform)existing.transform).anchorMin; rect.anchorMax = ((RectTransform)existing.transform).anchorMax;
            rect.pivot = ((RectTransform)existing.transform).pivot; rect.anchoredPosition = ((RectTransform)existing.transform).anchoredPosition;
            rect.sizeDelta = ((RectTransform)existing.transform).sizeDelta; rect.localScale = ((RectTransform)existing.transform).localScale;
            go.transform.SetSiblingIndex(existing.transform.GetSiblingIndex() + 1);
            var overlay = go.GetComponent<AadthiForestRiverMap>(); overlay.data = existing.data; overlay.raycastTarget = false;
        }
    }
    void FindHero()
    {
        if (hero || Time.time < nextHeroSearch) return;
        nextHeroSearch = Time.time + 1f; hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (!hero) return; motor = hero.GetComponent<CharacterController>(); health = hero.GetComponent<JungleHealth>();
        var bump = hero.GetComponent<AadthiRaisedBridgeBump>();
        if (!bump) bump = hero.gameObject.AddComponent<AadthiRaisedBridgeBump>();
        bump.Initialize(hero, raisedBridgeBarrier);
    }
    void Update()
    {
        FindHero(); if (!hero || !motor || hero.IsDead) return;
        for (int i = 0; i < controls.Count; i++)
        {
            int dial = i % 3;
            if (i < 3) displayTurns[dial] = Mathf.MoveTowardsAngle(displayTurns[dial], turns[dial] * 90f, Time.deltaTime * 160f);
            controls[i].localRotation = Quaternion.Euler(0, displayTurns[dial], 0);
        }
        if (phase == BridgePhase.Lowering)
        {
            bridgeAmount = Mathf.MoveTowards(bridgeAmount, 1f, Time.deltaTime / 4f);
            bridge.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(76f, 0f, Mathf.SmoothStep(0, 1, bridgeAmount)));
            wheel.Rotate(Vector3.right, 65f * Time.deltaTime, Space.Self);
            if (bridgeAmount >= 1f)
            {
                raisedBridgeBarrier.enabled = false; SetDeckCollision(true); phase = BridgePhase.Open; remainingSeconds = 15f;
                if (bridgeMotionAudio && bridgeLandingSound) bridgeMotionAudio.PlayOneShot(bridgeLandingSound);
            }
        }
        else if (phase == BridgePhase.Open)
        {
            wheel.Rotate(Vector3.right, 65f * Time.deltaTime, Space.Self);
            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            if (remainingSeconds <= 0f)
            {
                SetDeckCollision(false);
                phase = BridgePhase.Falling; phaseTime = 0f;
                AadthiEncounterAudio.Play(bridge.position,AadthiEncounterAudio.Cue.WoodBreak,.9f);
            }
        }
        else if (phase == BridgePhase.Falling)
        {
            phaseTime += Time.deltaTime;
            bridge.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0f, -82f, Mathf.SmoothStep(0f, 1f, phaseTime / 1.3f)));
            if (phaseTime >= 1.3f) { phase = BridgePhase.Resetting; phaseTime = 0f; }
        }
        else if (phase == BridgePhase.Resetting)
        {
            phaseTime += Time.deltaTime;
            bridge.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-82f, 76f, Mathf.SmoothStep(0f, 1f, phaseTime / 4f)));
            if (phaseTime >= 4f)
            {
                bridgeAmount = 0f; turns[0] = 2; turns[1] = 0; turns[2] = 3;
                phase = BridgePhase.Puzzle;
            }
        }
        // Don't create a barrier inside a hero standing at the hinge.
        if (phase == BridgePhase.Puzzle && raisedBridgeBarrier && !raisedBridgeBarrier.enabled &&
            !raisedBridgeBarrier.bounds.Intersects(motor.bounds)) raisedBridgeBarrier.enabled = true;
        nearby = -1; float best = 2.5f * 2.5f;
        if (phase == BridgePhase.Puzzle && !hero.UiInputBlocked)
        {
            for (int i = 0; i < controls.Count; i++)
            {
                float d = (hero.transform.position - controls[i].position).sqrMagnitude;
                if (d < best) { nearby = i; best = d; }
            }
#if ENABLE_INPUT_SYSTEM
            if (nearby >= 0 && Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame) TurnStone(nearby);
#endif
        }
        Vector3 p = hero.transform.position;
        // A river fall is lethal immediately; use the existing death/restart
        // system and its impact path so recent damage cannot grant immunity.
        if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth - .6f && p.y < Surface + .12f)
        {
            if (health && !health.IsDefeated) health.DamageImpact(health.maximumHealth + 1f);
        }
    }
    public void TurnStone(int i)
    {
        if (phase != BridgePhase.Puzzle || i < 0 || i >= controls.Count) return;
        int dial = i % 3;
        turns[dial] = (turns[dial] + 1) % 4;
        AadthiEncounterAudio.Play(controls[i].position,AadthiEncounterAudio.Cue.StoneTurn,.75f);
        if (turns[0] == solution[0] && turns[1] == solution[1] && turns[2] == solution[2])
        {
            phase = BridgePhase.Lowering; nearby = -1;
            var checkpoint=hero?hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>():null;
            if(checkpoint)checkpoint.MarkFirstPuzzleSolved();
            if (bridgeMotionAudio && bridgeLoweringSound) { bridgeMotionAudio.clip = bridgeLoweringSound; bridgeMotionAudio.Play(); }
        }
    }
    public bool RestoreFirstPuzzle()
    {
        if(!bridge)return false;
        if(phase==BridgePhase.Puzzle){phase=BridgePhase.Lowering;nearby=-1;}
        return true;
    }
    public bool IsSolved => phase != BridgePhase.Puzzle;
    public float BridgeProgress => bridgeAmount;
    public float SecondsRemaining => phase == BridgePhase.Open ? remainingSeconds : 0f;
    void SetDeckCollision(bool enabled)
    {
        foreach (var col in deckColliders) if (col) col.enabled = enabled;
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead) return;
        if (prompt == null) { prompt = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 16 }; prompt.normal.textColor = Color.white; }
        if (phase == BridgePhase.Puzzle && nearby >= 0)
        {
            int dial = nearby % 3;
            AadthiTamilGUI.Box(new Rect(Screen.width * .5f - 330, Screen.height * .70f, 660, 105),
                "P  •  கல்லைத் திருப்பு " + (dial + 1) + "    [ " + Signs[turns[dial]] + " ]\n" +
                "முதலாவதற்கு வேரில்லை; ஆனால் வேர்களுக்கு உணவளிக்கும். அடுத்தது மண்ணில் வளரும்.\nகடைசியானது மண்ணை விட்டுப் பறக்கும்; பகலைக் காப்பது வரிசையில் இல்லை.", 17);
        }
        else if (phase == BridgePhase.Open && Mathf.Abs(hero.transform.position.x - RiverX(CrossingZ)) < 25f && Mathf.Abs(hero.transform.position.z - CrossingZ) < 15f)
            AadthiTamilGUI.Box(new Rect(Screen.width * .5f - 180, Screen.height * .16f, 360, 42), "பாலத்தைக் கடக்கவும்  •  " + Mathf.CeilToInt(remainingSeconds) + " வினாடிகள்");
        else if (phase == BridgePhase.Falling && Mathf.Abs(hero.transform.position.x - RiverX(CrossingZ)) < 25f)
            AadthiTamilGUI.Box(new Rect(Screen.width * .5f - 180, Screen.height * .16f, 360, 42), "பாலம் விழுகிறது!");
    }
    void OnDestroy() { foreach (var data in runtimeTerrains) if (data) Destroy(data); foreach (var mesh in runtimeMeshes) if (mesh) Destroy(mesh); if (bridgeLoweringSound) Destroy(bridgeLoweringSound); if (bridgeLandingSound) Destroy(bridgeLandingSound); }
}

// React only to the fixed raised-bridge face, never to the moving deck.
public sealed class AadthiRaisedBridgeBump : MonoBehaviour
{
    AadthiHeroMovement hero;
    Collider bridgeFace;
    float nextBump;
    public void Initialize(AadthiHeroMovement player, Collider face) { hero = player; bridgeFace = face; }
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!hero || !bridgeFace || hit.collider != bridgeFace || Time.time < nextBump ||
            hit.moveLength < .015f || Vector3.Dot(hit.moveDirection, hit.normal) > -.3f) return;
        nextBump = Time.time + .8f;
        hero.ApplyBearImpact(hit.normal);
    }
}

public sealed class AadthiForestRiverMap : MaskableGraphic
{
    public AadthiMapData data;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); if (!data) return; Rect r = rectTransform.rect;
        for (int i = 0; i < 30; i++)
        {
            float z0 = Mathf.Lerp(-145, 165, i / 30f), z1 = Mathf.Lerp(-145, 165, (i + 1) / 30f);
            float x0 = -615f + 1.5f * Mathf.Sin((z0 - 20) * .025f), x1 = -615f + 1.5f * Mathf.Sin((z1 - 20) * .025f);
            Vector2 a = data.WorldToUV(new Vector3(x0 - 6.2f, 0, z0)), b = data.WorldToUV(new Vector3(x0 + 6.2f, 0, z0));
            Vector2 c = data.WorldToUV(new Vector3(x1 + 6.2f, 0, z1)), d = data.WorldToUV(new Vector3(x1 - 6.2f, 0, z1));
            Color32 tint = new Color(.18f, .48f, .56f, .88f); int k = vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin + a.x * r.width, r.yMin + a.y * r.height), tint, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin + b.x * r.width, r.yMin + b.y * r.height), tint, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin + c.x * r.width, r.yMin + c.y * r.height), tint, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin + d.x * r.width, r.yMin + d.y * r.height), tint, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
        }
    }
}
