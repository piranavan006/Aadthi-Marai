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
    // Each pull advances two or three linked sections through left, centre,
    // right. All three must reach the centre to connect the bridge.
    static readonly bool[,] Links = { {true,true,false}, {false,true,true}, {true,true,true} };
    readonly int[] sectionPosition = { 2, 0, 1 };
    readonly bool[] leverPulled = new bool[3];
    readonly Transform[] sections = new Transform[3];
    readonly Transform[] sectionLabels = new Transform[3];
    enum BridgePhase { Puzzle, Open }
    BridgePhase phase;
    readonly List<Collider> deckColliders = new List<Collider>();
    AudioSource forestAmbience;
    bool pulling, previousInputBlocked;
    float pullWeight, promptUntil;
    Transform activeLever;
    Animator pullAnimator;
    Transform wheel, bridge;
    Material stone, wood, iron, gold, water;
    AadthiHeroMovement hero;
    CharacterController motor;
    JungleHealth health;
    AudioSource mechanismAudio, bridgeMotionAudio;
    AudioClip turnSound, bridgeSound, bridgeLoweringSound, bridgeLandingSound;
    float bridgeAmount, nextHeroSearch;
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
        // Each section is a physical platform from the start.
        SetDeckCollision(true);
        InstallMapOverlays();
        StartCoroutine(StartForestAmbience());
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
            bool bush = name == "Jungle bush filling open forest floor" ||
                        name == "Pathside bush - open walking lane" || name == "Low thorn bramble - off the trail";
            // Keep the small lever landings clear without removing the nearby trees or village.
            bool onLanding = bush && Mathf.Abs(p.z - CrossingZ) < 5f &&
                             Mathf.Abs(p.x - RiverX(CrossingZ)) < 11.6f;
            if (onLanding || (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth + .2f))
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
        // Three independently sliding sections replace the raised single deck.
        bridge = Group("Sliding broken bridge", transform, new Vector3(x - 7.3f, y + .2f, CrossingZ));
        const float span=4.9f;
        for(int section=0;section<3;section++)
        {
            float offset=(sectionPosition[section]-1)*4.3f;
            var segment=Group("Movable bridge section "+(char)('A'+section),bridge,new Vector3(section*span,0,offset));
            sections[section]=segment;
            for(int i=0;i<8;i++)
            {
                var plank=Part("Weathered bridge plank",PrimitiveType.Cube,segment,new Vector3((i+.5f)*span/8f,0,0),new Vector3(span/8f+.025f,.22f,3.1f),wood);
                deckColliders.Add(plank.GetComponent<Collider>());
            }
            foreach(float z in new[]{-1.36f,1.36f})
            {
                var beam=Part("Bridge section support",PrimitiveType.Cube,segment,new Vector3(span*.5f,-.20f,z),new Vector3(span,.25f,.22f),wood);
                deckColliders.Add(beam.GetComponent<Collider>());
                Part("Bridge safety rail",PrimitiveType.Cube,segment,new Vector3(span*.5f,1.08f,z),new Vector3(span,.16f,.16f),wood,false);
                Part("Bridge lower rail",PrimitiveType.Cube,segment,new Vector3(span*.5f,.54f,z),new Vector3(span,.14f,.14f),wood,false);
                for(int post=0;post<3;post++)Part("Bridge rail post",PrimitiveType.Cube,segment,new Vector3(.15f+post*(span-.3f)/2f,.58f,z),new Vector3(.16f,1.16f,.16f),wood,false);
                var guard=new GameObject("Bridge section side collision");guard.transform.SetParent(segment,false);
                var box=guard.AddComponent<BoxCollider>();box.center=new Vector3(span*.5f,.72f,z);box.size=new Vector3(span,1.3f,.16f);deckColliders.Add(box);
            }
            var label=new GameObject("Bridge section letter "+(char)('A'+section)).transform;
            label.SetParent(transform,false);sectionLabels[section]=label;
            AadthiTamilGUI.WorldLabel(label,((char)('A'+section)).ToString(),Vector3.zero,Quaternion.identity,new Vector2(.48f,.24f),new Color(1f,.85f,.42f));
        }
        Part("West stone pier", PrimitiveType.Cube, transform, new Vector3(x - 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);
        Part("East stone pier", PrimitiveType.Cube, transform, new Vector3(x + 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);

        // Small, level timber landings connect the bridge to the lever stations.
        // Their top matches the pedestal bases so they remain walkable.
        for(int side=0;side<2;side++)for(int plank=0;plank<8;plank++)
        {
            float px=x+(side==0?-9.2f:9.2f);
            float pz=CrossingZ-3.94f+plank*1.125f;
            Part("Bridge approach timber",PrimitiveType.Cube,transform,
                new Vector3(px,y-.12f,pz),new Vector3(4.6f,.24f,1.14f),wood);
        }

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
        // Matching numbered levers on both banks control the same sections.
        for(int side=0;side<2;side++)for(int i=0;i<3;i++)
        {
            float z=CrossingZ+(side==0?3f-i*3f:-3f+i*3f);
            var root=Group("Bridge lever pedestal "+(i+1),transform,new Vector3(x+(side==0?-10.2f:10.2f),y,z));
            Part("Carved stone pedestal",PrimitiveType.Cube,root,new Vector3(0,.35f,0),new Vector3(1.2f,.7f,1.2f),stone);
            var lever=Group("Bridge lever "+(i+1),root,new Vector3(0,.74f,0));controls.Add(lever);
            lever.localRotation=Quaternion.Euler(0,0,-28f);
            Part("Lever arm",PrimitiveType.Cube,lever,new Vector3(0,.42f,0),new Vector3(.14f,.86f,.14f),iron,false);
            Part("Lever grip",PrimitiveType.Sphere,lever,new Vector3(0,.91f,0),Vector3.one*.24f,gold,false);
            // The number sits on the outside face of the pedestal. Its opaque
            // backing hides the rear face, avoiding mirrored floating text.
            float sign=side==0?-1f:1f;
            Part("Lever number plate",PrimitiveType.Cube,root,new Vector3(sign*.615f,.39f,0),new Vector3(.03f,.38f,.40f),iron,false);
            var label=Group("Lever number "+(i+1),root,new Vector3(sign*.634f,.39f,0));
            AadthiTamilGUI.WorldLabel(label,(i+1).ToString(),Vector3.zero,Quaternion.identity,new Vector2(.30f,.30f),new Color(1f,.85f,.42f));
            label.rotation=Quaternion.Euler(0,side==0?90f:-90f,0);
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

    }
    void Update()
    {
        FindHero();
        if (!hero || !motor || hero.IsDead) { if(forestAmbience)forestAmbience.volume=0f; return; }
        for(int i=0;i<controls.Count;i++)
        {
            Quaternion target=Quaternion.Euler(0,0,leverPulled[i%3]?28f:-28f);
            controls[i].localRotation=Quaternion.RotateTowards(controls[i].localRotation,target,Time.deltaTime*110f);
        }
        bool settled=true;
        for(int i=0;i<sections.Length;i++)
        {
            var section=sections[i];if(!section)continue;
            float target=(sectionPosition[i]-1)*4.3f;
            Vector3 position=section.localPosition;position.z=Mathf.MoveTowards(position.z,target,Time.deltaTime*1.8f);section.localPosition=position;
            if(Mathf.Abs(position.z-target)>.02f)settled=false;
            var label=sectionLabels[i];var cam=Camera.main;
            if(label)
            {
                label.position=section.TransformPoint(new Vector3(2.45f,1.38f,0));
                bool visible=phase==BridgePhase.Puzzle && cam && (cam.transform.position-label.position).sqrMagnitude<24f*24f && (cam.transform.position-label.position).sqrMagnitude>2f*2f;
                if(label.gameObject.activeSelf!=visible)label.gameObject.SetActive(visible);
                if(visible){var facing=label.position-cam.transform.position;facing.y=0;if(facing.sqrMagnitude>.001f)label.rotation=Quaternion.LookRotation(facing);}
            }
        }
        bridgeAmount=((sectionPosition[0]==1?1f:0f)+(sectionPosition[1]==1?1f:0f)+(sectionPosition[2]==1?1f:0f))/3f;
        if(phase==BridgePhase.Puzzle && sectionPosition[0]==1 && sectionPosition[1]==1 && sectionPosition[2]==1 && settled && !pulling)
        {
            phase=BridgePhase.Open;nearby=-1;bridgeAmount=1f;
            var checkpoint=hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
            if(checkpoint)checkpoint.MarkFirstPuzzleSolved();
            if(bridgeMotionAudio && bridgeLandingSound)bridgeMotionAudio.PlayOneShot(bridgeLandingSound);
        }
        nearby=-1;float best=2.5f*2.5f;
        // Keep the levers usable after solving, without moving the completed bridge.
        if(!pulling && !hero.UiInputBlocked && !AadthiGameSettings.MenuVisible)
        {
            for(int i=0;i<controls.Count;i++)
            {
                float d=(hero.transform.position-controls[i].position).sqrMagnitude;
                if(d<best){nearby=i;best=d;}
            }
#if ENABLE_INPUT_SYSTEM
            if(nearby>=0 && Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)TurnStone(nearby);
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(nearby>=0 && Input.GetKeyDown(KeyCode.F))TurnStone(nearby);
#endif
        }
        Vector3 p = hero.transform.position;
        if(forestAmbience)
        {
            bool outdoors=p.y>-.5f && !(p.x>-320f && p.z>100f) && !hero.IsDead;
            float volume=outdoors?.13f*Mathf.Clamp01(PlayerPrefs.GetFloat("AM.Royal.Effects",.8f)):0f;
            forestAmbience.volume=Mathf.MoveTowards(forestAmbience.volume,volume,Time.unscaledDeltaTime*.08f);
        }
        // A river fall is lethal immediately; use the existing death/restart
        // system and its impact path so recent damage cannot grant immunity.
        if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth - .6f && p.y < Surface + .12f)
        {
            if (health && !health.IsDefeated) health.DamageImpact(health.maximumHealth + 1f);
        }
    }
    public void TurnStone(int i)
    {
        if(pulling || i<0 || i>=controls.Count || !hero || hero.IsDead)return;
        if(hero.IsKatanaDrawn || hero.IsKatanaBusy){promptUntil=Time.unscaledTime+3f;return;}
        if(!motor || !motor.enabled || !(motor.isGrounded || hero.HasGroundSupport)){promptUntil=Time.unscaledTime+3f;return;}
        StartCoroutine(PullLever(i));
    }
    System.Collections.IEnumerator PullLever(int index)
    {
        pulling=true;activeLever=controls[index];previousInputBlocked=hero.UiInputBlocked;hero.UiInputBlocked=true;
        var player=hero;var controller=motor;int lever=index%3;bool applied=false;
        pullAnimator=player.animator;
        if(!pullAnimator || !pullAnimator.isHuman)
            foreach(var candidate in player.GetComponentsInChildren<Animator>(false))
                if(candidate && candidate.isHuman){pullAnimator=candidate;break;}
        Vector3 away=Vector3.ProjectOnPlane(player.transform.position-activeLever.position,Vector3.up);
        if(away.sqrMagnitude<.01f)away=-player.transform.forward;
        away.Normalize();
        // Approach the side where the handle sticks out, keeping the capsule
        // outside the pedestal so the hand can actually reach the grip.
        Vector3 gripSide=Vector3.ProjectOnPlane(activeLever.TransformPoint(new Vector3(0,.91f,0))-activeLever.position,Vector3.up);
        if(gripSide.sqrMagnitude<.01f)gripSide=away;
        gripSide.Normalize();
        try
        {
            float elapsed=0f;
            while(elapsed<2.35f)
            {
                if(!player || player.IsDead || !activeLever || !controller || !controller.enabled)yield break;
                elapsed+=Time.deltaTime;
                float reach=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,1.0f,elapsed));
                float release=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.85f,2.35f,elapsed));
                pullWeight=reach*(1f-release);
                if(elapsed<1.2f)
                {
                    float turn=Vector3.SignedAngle(away,gripSide,Vector3.up);
                    Vector3 direction=Quaternion.AngleAxis(turn*Mathf.SmoothStep(0f,1f,elapsed/1.0f),Vector3.up)*away;
                    Vector3 target=activeLever.position+direction*1.05f;
                    Vector3 step=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up);
                    controller.Move(Vector3.ClampMagnitude(step,Time.deltaTime*2.8f));
                }
                Vector3 facing=Vector3.ProjectOnPlane(activeLever.position-player.transform.position,Vector3.up);
                if(facing.sqrMagnitude>.001f)player.transform.rotation=Quaternion.RotateTowards(player.transform.rotation,Quaternion.LookRotation(facing),420f*Time.deltaTime);
                if(!applied && elapsed>=1.05f)
                {
                    applied=true;leverPulled[lever]=!leverPulled[lever];
                    if(phase==BridgePhase.Puzzle)
                        for(int section=0;section<3;section++)if(Links[lever,section])sectionPosition[section]=(sectionPosition[section]+1)%3;
                    AadthiEncounterAudio.Play(activeLever.position,AadthiEncounterAudio.Cue.StoneTurn,.75f);
                    if(phase==BridgePhase.Puzzle && bridgeMotionAudio && bridgeLoweringSound){bridgeMotionAudio.Stop();bridgeMotionAudio.PlayOneShot(bridgeLoweringSound);}
                }
                yield return null;
            }
        }
        finally {pullWeight=0f;activeLever=null;pullAnimator=null;pulling=false;if(player && !player.IsDead)player.UiInputBlocked=previousInputBlocked;}
    }
    void LateUpdate()
    {
        if(!pulling || pullWeight<=0f || !activeLever || !hero || hero.IsDead || !pullAnimator || !pullAnimator.isHuman)return;
        var animator=pullAnimator;var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
        if(!hand)return;
        var grip=animator.GetComponent<AadthiKatanaGrip>();if(!grip)grip=animator.gameObject.AddComponent<AadthiKatanaGrip>();
        Vector3 handle=activeLever.TransformPoint(new Vector3(0,.91f,0));
        if(grip.Bind(animator))
        {
            for(int pass=0;pass<3;pass++)AimLeverArm(handle-(grip.Center-hand.position),pullWeight);
            grip.Apply(pullWeight);
        }
        else AimLeverArm(handle,pullWeight);
    }
    void AimLeverArm(Vector3 target,float weight)
    {
        var anim=pullAnimator;var upper=anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lower=anim.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=anim.GetBoneTransform(HumanBodyBones.RightHand);
        if(!upper || !lower || !hand)return;
        Vector3 shoulder=upper.position,to=target-shoulder;float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
        if(to.sqrMagnitude<.0001f || l1<.001f || l2<.001f)return;
        float d=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,l1+l2-.01f));Vector3 dir=to.normalized;
        float along=(l1*l1-l2*l2+d*d)/(2f*d);float bend=Mathf.Sqrt(Mathf.Max(0f,l1*l1-along*along));
        Vector3 hint=Vector3.ProjectOnPlane(-hero.transform.up*.6f+hero.transform.right*.55f,dir).normalized;
        if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(hero.transform.forward,dir).normalized;
        Vector3 elbow=shoulder+dir*along+hint*bend;Vector3 current=lower.position-shoulder;
        if(current.sqrMagnitude>.0001f)upper.rotation=Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(current,elbow-shoulder)*upper.rotation,weight);
        current=hand.position-lower.position;
        if(current.sqrMagnitude>.0001f)lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(current,shoulder+dir*d-lower.position)*lower.rotation,weight);
    }
    System.Collections.IEnumerator StartForestAmbience()
    {
        yield return null;
        var request=Resources.LoadAsync<AudioClip>("JungleAmbience/Forest_Ambience");yield return request;
        var clip=request.asset as AudioClip;if(!clip)yield break;
        var obj=new GameObject("Soft forest ambience");obj.transform.SetParent(transform,false);
        forestAmbience=obj.AddComponent<AudioSource>();forestAmbience.clip=clip;forestAmbience.loop=true;
        forestAmbience.spatialBlend=0f;forestAmbience.volume=0f;forestAmbience.Play();
    }
    void OnDisable(){if(pulling && hero && !hero.IsDead)hero.UiInputBlocked=previousInputBlocked;pulling=false;pullWeight=0f;activeLever=null;pullAnimator=null;}
    public bool RestoreFirstPuzzle()
    {
        if(!bridge)return false;
        for(int i=0;i<3;i++)
        {
            sectionPosition[i]=1;leverPulled[i]=false;
            if(sections[i]){var p=sections[i].localPosition;p.z=0f;sections[i].localPosition=p;}
        }
        phase=BridgePhase.Open;nearby=-1;bridgeAmount=1f;return true;
    }
    public bool IsSolved => phase==BridgePhase.Open;
    public float BridgeProgress => bridgeAmount;
    public float SecondsRemaining => 0f;
    void SetDeckCollision(bool enabled)
    {
        foreach (var col in deckColliders) if (col) col.enabled = enabled;
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead) return;
        if (prompt == null) { prompt = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 16 }; prompt.normal.textColor = Color.white; }
        if(phase==BridgePhase.Puzzle && nearby>=0 && !AadthiGameSettings.MenuVisible)
        {
            string text=Time.unscaledTime<promptUntil?"வாளை உறையில் வைத்து, உறுதியான தரையில் நின்று நெம்புகோலை இழுக்கவும்.":
                "[F] நெம்புகோல் "+(nearby%3+1)+" • மூன்று துண்டுகளையும் நடுவில் இணைக்கவும்\n"+
                "1: A+B    •    2: B+C    •    3: A+B+C\n"+
                "ஒவ்வொரு இழுப்பிலும் துண்டுகள் அடுத்த நிலைக்கு நகரும்.";
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-330,Screen.height*.70f,660,100),text,17);
        }
        else if(phase==BridgePhase.Open && nearby>=0 && !AadthiGameSettings.MenuVisible)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-260,Screen.height*.70f,520,50),Time.unscaledTime<promptUntil?"வாளை உறையில் வைத்து உறுதியான தரையில் நிற்கவும்.":"[F] நெம்புகோலை இழுக்கவும் • பாலம் இணைக்கப்பட்டுள்ளது.");
        else if(phase==BridgePhase.Open && Mathf.Abs(hero.transform.position.x-RiverX(CrossingZ))<25f && Mathf.Abs(hero.transform.position.z-CrossingZ)<15f)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-180,Screen.height*.16f,360,42),"பாலம் இணைந்தது  •  கடந்து செல்லுங்கள்");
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
