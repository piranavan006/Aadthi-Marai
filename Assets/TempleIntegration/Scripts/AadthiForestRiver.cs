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
    public const string BackgroundVolumePreference="AM.Royal.BackgroundSound";
    public const float MaximumBackgroundVolume=1.50f;
    public const float DefaultBackgroundVolume=1.50f;
    const float Centre = -615f, HalfWidth = 6.2f, Surface = .65f;
    const float South = -130f, North = 150f, CrossingZ = 20f;
    const string RootName = "AADTHI - Forest river and waterwheel";
    readonly List<TerrainData> runtimeTerrains = new List<TerrainData>();
    readonly List<Mesh> runtimeMeshes = new List<Mesh>();
    readonly int[] sectionPosition = { 1, 1, 1 };
    static AadthiForestRiver activeRiver;
    readonly Transform[,] channelHandles = new Transform[2,2];
    readonly Vector3[,] channelPositions = new Vector3[2,2];
    readonly int[,] channelDirection = new int[2,2];
    [SerializeField] int[] savedChannelDirections = new int[4];
    readonly List<Collider> pendingPuzzleColliders = new List<Collider>();
    readonly List<Bounds> pendingPuzzleBounds = new List<Bounds>();
    [SerializeField] int trailProgress;
    [SerializeField] int investigationClues;
    [SerializeField] bool investigationHandle, investigationHandleInstalled, investigationChainReleased;
    readonly Vector3[,] investigationPositions=new Vector3[2,6];
    readonly Transform[,] investigationObjects=new Transform[2,6];
    readonly Transform[] crankArms=new Transform[2];
    readonly Transform[] travellerChestLids=new Transform[2];
    readonly GameObject[] recoveredCrankDetails=new GameObject[2];
    readonly Dictionary<string,Material> campMaterials=new Dictionary<string,Material>();
    readonly GameObject[] chainLocks=new GameObject[2];
    string investigationMessage;
    float investigationMessageUntil;
    AadthiBridgeSnakeEncounter bridgeSnake;
    AadthiFloatingLogs floatingLogs;
    readonly Vector3[,] trailPositions = new Vector3[2,3];
    readonly GameObject[,] trailLights = new GameObject[2,3];
    readonly Transform[,] trailPillars = new Transform[2,3];
    Material trailGlow;
    string trailNotice;
    float trailNoticeUntil;
    readonly Vector3[] vineAnchors = new Vector3[2];
    readonly LineRenderer[] waterStreams = new LineRenderer[2];
    readonly Transform[] waterDrops = new Transform[2];
    Transform tangledVines, puzzleRoot;
    Material vineMaterial, streamMaterial;
    bool vinesCut, waterReleased;
    readonly Transform[] sections = new Transform[3];
    enum BridgePhase { Puzzle, Open }
    BridgePhase phase;
    readonly List<Collider> deckColliders = new List<Collider>();
    AudioSource forestAmbience;
    AadthiBackgroundAudioGain forestGain,riverGain;
    Transform wheel, bridge;
    Material stone, wood, iron, gold, water;
    AadthiHeroMovement hero;
    CharacterController motor;
    JungleHealth health;
    AudioSource mechanismAudio, bridgeMotionAudio;
    AudioClip turnSound, bridgeSound, bridgeLoweringSound, bridgeLandingSound, generatedRiverSound;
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
        activeRiver=this;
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
        SeparateCrossingPaving();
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

    // Several village routes place slabs at the same height and position.
    // Keep their meshes and colliders, but separate intersecting top surfaces
    // by a few millimetres so they cannot fight for the same depth buffer.
    void SeparateCrossingPaving()
    {
        var stones = new List<Renderer>();
        foreach (var renderer in FindObjectsByType<MeshRenderer>())
        {
            if (!renderer.enabled || renderer.isPartOfStaticBatch ||
                (renderer.name != "Clear worn village street paving" && renderer.name != "Adjusted village lane paving")) continue;
            var p=renderer.bounds.center;
            if (Mathf.Abs(p.x-RiverX(CrossingZ)) < 15f && Mathf.Abs(p.z-CrossingZ) < 10f) stones.Add(renderer);
        }
        stones.Sort((a,b)=>a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        for (int i=0;i<stones.Count;i++)
        {
            var bounds=stones[i].bounds;
            float lift=0f;
            for (int layer=0;layer<32;layer++)
            {
                lift=layer*.012f;bool conflict=false;
                for (int j=0;j<i;j++)
                {
                    var other=stones[j].bounds;
                    if (bounds.min.x<other.max.x && bounds.max.x>other.min.x &&
                        bounds.min.z<other.max.z && bounds.max.z>other.min.z &&
                        Mathf.Abs(bounds.max.y+lift-other.max.y)<.010f)
                    { conflict=true;break; }
                }
                if (!conflict) break;
            }
            if (lift>0f) stones[i].transform.position+=Vector3.up*lift;
        }
    }

    // Keep the landing boards above the physical and visible riverbank.
    static void LevelBridgeLandings(TerrainData data,Vector3 position) {
  const float centre=Centre,crossingZ=CrossingZ, height=1.10f, extentX=14.5f, extentZ=8.5f;
  int n=data.heightmapResolution;float sx=data.size.x/(n-1f),sz=data.size.z/(n-1f);
  int x0=Mathf.Clamp(Mathf.FloorToInt((centre-extentX-position.x)/sx),0,n-1);
  int x1=Mathf.Clamp(Mathf.CeilToInt((centre+extentX-position.x)/sx),0,n-1);
  int z0=Mathf.Clamp(Mathf.FloorToInt((crossingZ-extentZ-position.z)/sz),0,n-1);
  int z1=Mathf.Clamp(Mathf.CeilToInt((crossingZ+extentZ-position.z)/sz),0,n-1);
  if(x1<=x0||z1<=z0)return;
  var values=data.GetHeights(x0,z0,x1-x0+1,z1-z0+1);
  float target=Mathf.Clamp01((height-position.y)/data.size.y);
  for(int z=0;z<=z1-z0;z++)for(int x=0;x<=x1-x0;x++){
    float dx=Mathf.Abs(position.x+(x+x0)*sx-centre),dz=Mathf.Abs(position.z+(z+z0)*sz-crossingZ);
    float near=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.8f,6.0f,dx));
    float far=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(12f,extentX,dx));
    float lateral=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(6f,extentZ,dz));
    values[z,x]=Mathf.Lerp(values[z,x],target,near*far*lateral);
  }
  data.SetHeights(x0,z0,values);
 }

    void CarveChannel()
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            var pos = terrain.transform.position; var data = terrain.terrainData;
            if (!data || RiverX(pos.z) + HalfWidth + 3 < pos.x || RiverX(pos.z) - HalfWidth - 3 > pos.x + data.size.x || pos.z > North || pos.z + data.size.z < South) continue;
            // Copy before editing: terrain assets can be shared with other scenes.
            var copy = Instantiate(data); copy.name = data.name + " (river runtime)";
            LevelBridgeLandings(copy, pos);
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
                // Only inspect cells near the narrow river, not the entire
                // terrain row. Extra edge cells retain the exact old test.
                float cellSize = copy.size.x / n;
                float radius = HalfWidth - .4f;
                int first = Mathf.Clamp(Mathf.FloorToInt((x - radius - pos.x) / cellSize) - 2, 0, n - 1);
                int last = Mathf.Clamp(Mathf.CeilToInt((x + radius - pos.x) / cellSize) + 2, 0, n - 1);
                for (int i = first; i <= last; i++)
                {
                    float wx = pos.x + (i + .5f) * copy.size.x / n;
                    if (Mathf.Abs(wx - x) < radius) holes[z, i] = false;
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
            // Keep the bridge landings clear without removing the nearby trees or village.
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
    // S-shaped centre line ends at the original landings, so the existing
    // sliding-section puzzle and its saved progress remain compatible.
    static float BridgeBend(float along) { return 1.1f * Mathf.Sin(along / 14.7f * Mathf.PI * 2f); }
    static float BridgeAngle(float along)
    {
        float slope = 1.1f * (Mathf.PI * 2f / 14.7f) * Mathf.Cos(along / 14.7f * Mathf.PI * 2f);
        return -Mathf.Atan(slope) * Mathf.Rad2Deg;
    }
    void AddBridgeBeam(Transform segment, int section, float span, float a, float b, float edge,
        float height, float thickness, float depth, string name, bool solid)
    {
        Vector3 from = new Vector3(a, height, BridgeBend(section * span + a) + edge);
        Vector3 to = new Vector3(b, height, BridgeBend(section * span + b) + edge);
        var beam = Part(name, PrimitiveType.Cube, segment, (from + to) * .5f,
            new Vector3(Vector3.Distance(from, to) + .04f, thickness, depth), wood, solid);
        beam.transform.localRotation = Quaternion.FromToRotation(Vector3.right, to - from);
        if (solid) deckColliders.Add(beam.GetComponent<Collider>());
    }
    void BuildBridgeAndWheel()
    {
        float x = RiverX(CrossingZ); float y = 1.15f;
        // Three independently sliding sections replace the raised single deck.
        bridge = Group("Sliding broken bridge", transform, new Vector3(x - 7.3f, y + .2f, CrossingZ));
        const float span=4.9f;
        for (int section = 0; section < 3; section++)
        {
            float offset = (sectionPosition[section] - 1) * 4.3f;
            var segment = Group("Movable bridge section " + (char)('A' + section), bridge, new Vector3(section * span, 0, offset));
            sections[section] = segment;
            for (int i = 0; i < 8; i++)
            {
                // Keep the original running-jump gap in the middle section.
                if (section == 1 && i >= 2 && i <= 6) continue;
                float px = (i + .5f) * span / 8f;
                float along = section * span + px;
                float bend = BridgeBend(along);
                float angle = BridgeAngle(along);
                float width = (i == 1 || i == 6) ? 2.68f : 2.8f;
                var plank = Part("Weathered bridge plank", PrimitiveType.Cube, segment,
                    new Vector3(px, 0, bend), new Vector3(span / 8f + .10f, .22f, width), wood);
                plank.transform.localRotation = Quaternion.Euler(0, angle, 0);
                deckColliders.Add(plank.GetComponent<Collider>());

                // Small dark splits are visual details, not extra walking surfaces.
                if ((i + section * 3) % 3 == 0)
                {
                    var split = Part("Split in old bridge plank", PrimitiveType.Cube, segment,
                        new Vector3(px, .112f, bend), new Vector3(.025f, .008f, width * .56f), iron, false);
                    split.transform.localRotation = Quaternion.Euler(0, angle - 4f, 0);
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side * 1.30f;
                for (int piece = 0; piece < 4; piece++)
                {
                    // The centre has only broken beam ends, with no hidden floor in the gap.
                    if (section == 1 && (piece == 1 || piece == 2)) continue;
                    float a = piece * span / 4f, b = (piece + 1) * span / 4f;
                    AddBridgeBeam(segment, section, span, a, b, edge, -.20f, .25f, .22f,
                        section == 1 ? "Splintered bridge beam" : "Bridge section support", true);
                    if (section == 1) continue;

                    // Missing rails and tilted posts give the bridge a damaged silhouette.
                    bool brokenRail = (section == 0 && side > 0 && piece == 2) ||
                                      (section == 2 && side < 0 && piece == 1);
                    if (brokenRail) continue;
                    AddBridgeBeam(segment, section, span, a, b, edge, 1.08f, .16f, .16f, "Bridge safety rail", false);
                    AddBridgeBeam(segment, section, span, a, b, edge, .54f, .14f, .14f, "Bridge lower rail", false);
                    Vector3 from = new Vector3(a, .72f, BridgeBend(section * span + a) + edge);
                    Vector3 to = new Vector3(b, .72f, BridgeBend(section * span + b) + edge);
                    var guard = new GameObject("Bridge section side collision");
                    guard.transform.SetParent(segment, false);
                    guard.transform.localPosition = (from + to) * .5f;
                    guard.transform.localRotation = Quaternion.FromToRotation(Vector3.right, to - from);
                    var box = guard.AddComponent<BoxCollider>();
                    box.size = new Vector3(Vector3.Distance(from, to) + .03f, 1.3f, .16f);
                    deckColliders.Add(box);
                }
                for (int post = 0; post <= 4; post++)
                {
                    if (section == 1 && post > 1 && post < 4) continue;
                    float px = post * span / 4f;
                    var upright = Part(section == 1 ? "Broken rail post" : "Bridge rail post", PrimitiveType.Cube, segment,
                        new Vector3(px, .51f, BridgeBend(section * span + px) + edge),
                        new Vector3(.16f, 1.02f, .16f), wood, false);
                    if (section == 1 || (section + post + (side > 0 ? 1 : 0)) % 5 == 0)
                        upright.transform.localRotation = Quaternion.Euler(0, 0, side * 12f);
                }
            }
        }
        Part("West stone pier", PrimitiveType.Cube, transform, new Vector3(x - 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);
        Part("East stone pier", PrimitiveType.Cube, transform, new Vector3(x + 7.3f, y - .3f, CrossingZ), new Vector3(1.4f, .65f, 4.2f), stone);

        // Level timber landings connect the bridge to the repair supplies.
        for(int side=0;side<2;side++)for(int plank=0;plank<8;plank++)
        {
            float px=x+(side==0?-9.2f:9.2f);
            float pz=CrossingZ-3.94f+plank*1.125f;
            Part("Bridge approach timber",PrimitiveType.Cube,transform,
                new Vector3(px,y-.12f,pz),new Vector3(4.6f,.24f,1.124f),wood);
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
        wheel.gameObject.SetActive(false);
        ConfigureFloatingCrossing();
        BuildFloatingLogCrossing();
        CreateRiverAudio(new Vector3(x - 5f, 1.6f, CrossingZ));
    }

    // Leave only the two damaged bridge ends and a real open span over water.
    void ConfigureFloatingCrossing()
    {
        if (!sections[0] || !sections[1] || !sections[2]) return;
        sections[1].gameObject.SetActive(false);
        const float trim = 4.9f / 8f * 2f;
        for (int side = 0; side < 2; side++)
        {
            Transform section = sections[side == 0 ? 0 : 2];
            foreach (Transform part in section)
            {
                float x = part.localPosition.x;
                if (side == 0 ? x > 4.9f - trim : x < trim) part.gameObject.SetActive(false);
            }
        }
    }

    void BuildFloatingLogCrossing()
    {
        if (puzzleRoot) return;
        puzzleRoot = Group("Floating log river crossing", transform, Vector3.zero);
        floatingLogs = puzzleRoot.gameObject.AddComponent<AadthiFloatingLogs>();
        floatingLogs.Initialize(this, wood, stone, iron);
        for (int i = 0; i < sectionPosition.Length; i++) sectionPosition[i] = 1;
    }

    static readonly string[] InvestigationLabels={"பயணியின் பை","உடைந்த விளக்கு","இழுத்துச் சென்ற தடம்","மறைத்து வைத்த பெட்டி","சிக்கிய சங்கிலி","பாலத்தின் கைச்சக்கரம்"};
    void BuildBridgeSnakeEncounter()
    {
        if(puzzleRoot)return;
        puzzleRoot=Group("Bridge snake guardian",transform,Vector3.zero);
        bridgeSnake=puzzleRoot.gameObject.AddComponent<AadthiBridgeSnakeEncounter>();
        bridgeSnake.Initialize(this,wood);
        for(int i=0;i<sectionPosition.Length;i++)sectionPosition[i]=1;
    }
    void BuildTravellerInvestigation()
    {
        if(puzzleRoot)return;
        puzzleRoot=Group("Missing traveller bridge investigation",transform,Vector3.zero);
        float x=RiverX(CrossingZ),y=1.15f;
        for(int side=0;side<2;side++)
        {
            float sign=side==0?-1f:1f;
            float[] offsets={13.0f,14.8f,12.0f,14.8f,9.3f,9.3f};
            float[] zOffsets={1.75f,1.55f,-.30f,-1.70f,-2.2f,1.8f};
            for(int kind=0;kind<6;kind++)
            {
                // The village paving is slightly above the soil here; keep the
                // scrape evidence visible instead of burying it beneath the slabs.
                Vector3 pos=new Vector3(x+sign*offsets[kind],y+(kind==2?.10f:0f),CrossingZ+zOffsets[kind]);
                investigationPositions[side,kind]=pos;
                investigationObjects[side,kind]=Group(InvestigationLabels[kind],puzzleRoot,pos);
            }
            BuildTravellerRuinedHouse(x,y,sign);
            var bag=investigationObjects[side,0];
            PlaceCampModel(bag,"TravellerBackpack",.65f,Quaternion.Euler(75,25,0),null);
            var notebook=Part("Worn traveller notebook",PrimitiveType.Cube,bag,new Vector3(.39f,.05f,.20f),new Vector3(.27f,.07f,.21f),wood,false);
            notebook.transform.localRotation=Quaternion.Euler(0,25,0);
            var pages=Part("Aged notebook pages",PrimitiveType.Cube,notebook.transform,new Vector3(0,.53f,0),new Vector3(.92f,.08f,.92f),gold,false);
            var lamp=investigationObjects[side,1];
            PlaceCampModel(lamp,"lantern",.50f,Quaternion.Euler(5,30,64),"lantern_wooden_lantern_01_diff_1k");
            Part("Lamp soot on earth",PrimitiveType.Cylinder,lamp,new Vector3(0,.015f,-.15f),new Vector3(.52f,.008f,.35f),iron,false);
            var tracks=investigationObjects[side,2];
            for(int i=0;i<5;i++)
            {
                for(int line=-1;line<=1;line+=2)
                {
                    var mark=Part("Dragged crate scrape",PrimitiveType.Cylinder,tracks,new Vector3(line*.18f,.02f,-i*.25f),new Vector3(.045f,.006f,.34f),iron,false);
                    mark.transform.localRotation=Quaternion.Euler(0,i%2==0?5:-5,0);
                }
            }
            var crate=investigationObjects[side,3];
            PlaceCampModel(crate,"chest",.92f,Quaternion.Euler(0,20,0),"chest_treasure_chest_diff_1k");
            var crateCollider=crate.gameObject.AddComponent<BoxCollider>();crateCollider.center=new Vector3(0,.31f,0);crateCollider.size=new Vector3(.92f,.62f,.70f);RegisterPuzzleCollider(crateCollider);
            var evidence=Group("Recovered handle and cloth",crate,new Vector3(.60f,.08f,.13f));recoveredCrankDetails[side]=evidence.gameObject;
            var handle=Part("Recovered metal crank",PrimitiveType.Cylinder,evidence,new Vector3(0,.05f,0),new Vector3(.07f,.25f,.07f),iron,false);handle.transform.localRotation=Quaternion.Euler(0,0,80);
            Part("Recovered leather wrap",PrimitiveType.Sphere,evidence,new Vector3(.17f,.05f,0),new Vector3(.13f,.09f,.11f),wood,false);
            var chain=investigationObjects[side,4];
            Part("Jammed chain anchor",PrimitiveType.Cylinder,chain,new Vector3(0,.23f,0),new Vector3(.70f,.23f,.70f),stone,false);
            var lockRoot=Group("Chain jammed under fallen beam",chain,new Vector3(0,.65f,0));chainLocks[side]=lockRoot.gameObject;
            Part("Fallen chain beam",PrimitiveType.Cylinder,lockRoot,new Vector3(0,.08f,0),new Vector3(.20f,.47f,.20f),wood,false).transform.localRotation=Quaternion.Euler(18,0,75);
            for(int link=0;link<7;link++)CreateChainLink(lockRoot,new Vector3((link-3)*.12f,.02f,-.16f),link%2==0);
            var crank=investigationObjects[side,5];
            Part("Bridge winch plinth",PrimitiveType.Cylinder,crank,new Vector3(0,.35f,0),new Vector3(.72f,.35f,.72f),stone,false);
            var crankCollider=crank.gameObject.AddComponent<BoxCollider>();crankCollider.center=new Vector3(0,.35f,0);crankCollider.size=new Vector3(.70f,.70f,.70f);RegisterPuzzleCollider(crankCollider);
            var axle=Part("Winch axle",PrimitiveType.Cylinder,crank,new Vector3(0,.80f,0),new Vector3(.19f,.35f,.19f),iron,false);axle.transform.localRotation=Quaternion.Euler(90,0,0);
            crankArms[side]=Group("Bridge crank handle",crank,new Vector3(0,.88f,-.4f));
            Part("Crank arm",PrimitiveType.Cube,crankArms[side],new Vector3(.23f,0,0),new Vector3(.48f,.07f,.07f),iron,false);
            Part("Crank grip",PrimitiveType.Cylinder,crankArms[side],new Vector3(.46f,0,-.09f),new Vector3(.10f,.13f,.10f),wood,false).transform.localRotation=Quaternion.Euler(90,0,0);
        }
        RefreshInvestigation();
    }

    // The front is open to the bridge and the damaged roof lets the camera see
    // inside. Only the solid rear and sides block movement; the doorway is clear.
    void BuildTravellerRuinedHouse(float riverX,float floorY,float side)
    {
        var house=Group("Abandoned traveller house",puzzleRoot,new Vector3(riverX+side*13.7f,floorY,CrossingZ));
        var boards=CampMaterial("crate_a_wooden_crate_01_diff_1k") ?? wood;
        if(boards!=wood)boards.color=new Color(.48f,.42f,.33f,1f);
        foreach(float dx in new[]{-2.15f,2.15f})foreach(float dz in new[]{-2.45f,2.45f})
        {
            var post=Part("Weathered timber post",PrimitiveType.Cylinder,house,new Vector3(dx,1.25f,dz),new Vector3(.20f,1.25f,.20f),wood,false);
            post.transform.localRotation=Quaternion.Euler(0,0,dx*dz*.5f);
        }
        // Uneven individual boards and missing sections read as a collapsed wall.
        for(int i=0;i<10;i++)
        {
            if(i==2 || i==7)continue;
            float z=-2.22f+i*.49f;float h=(i%3==0?1.55f:2.15f);
            var board=Part("Broken rear wall board",PrimitiveType.Cube,house,new Vector3(side*2.12f,h*.5f,z),new Vector3(.11f,h,.43f),boards,false);
            board.transform.localRotation=Quaternion.Euler((i%3-1)*2.5f,0,0);
        }
        foreach(float z in new[]{-2.43f,2.43f})for(int i=0;i<8;i++)
        {
            if(i==1 || (z>0 && i==5))continue;
            float lx=-1.9f+i*.51f;float h=(i%3==0?1.25f:1.85f);
            var board=Part("Weathered side wall board",PrimitiveType.Cube,house,new Vector3(lx,h*.5f,z),new Vector3(.45f,h,.10f),boards,false);
            board.transform.localRotation=Quaternion.Euler(0,0,(i%3-1)*3f);
        }
        var ridge=Part("Old roof ridge beam",PrimitiveType.Cylinder,house,new Vector3(0,3.02f,0),new Vector3(.14f,2.4f,.14f),wood,false);
        ridge.transform.localRotation=Quaternion.Euler(0,0,90);
        for(int i=0;i<10;i++)
        {
            float x=-2.05f+i*.46f;
            foreach(float roofSide in new[]{-1f,1f})
            {
                if((i==1 && roofSide<0) || (i==4 && roofSide>0) || i==7)continue;
                var plank=Part("Broken sloping roof board",PrimitiveType.Cube,house,new Vector3(x,2.70f,roofSide*1.20f),new Vector3(.43f,.10f,2.55f),boards,false);
                plank.transform.localRotation=Quaternion.Euler(roofSide*15f,0,(i%3-1)*1.5f);
            }
        }
        // The doorway faces the river and remains unobstructed.
        var back=house.gameObject.AddComponent<BoxCollider>();back.center=new Vector3(side*2.12f,1.0f,0);back.size=new Vector3(.18f,2f,4.85f);RegisterPuzzleCollider(back);
        foreach(float z in new[]{-2.43f,2.43f}){var wall=house.gameObject.AddComponent<BoxCollider>();wall.center=new Vector3(0,1f,z);wall.size=new Vector3(4.2f,2f,.16f);RegisterPuzzleCollider(wall);}
    }

    Transform PlaceCampModel(Transform parent,string name,float targetSize,Quaternion rotation,string textureName)
    {
        var prefab=Resources.Load<GameObject>("TravellerCampProps/"+name);
        if(!prefab)
        {
            var fallback=Part("Missing camp prop "+name,PrimitiveType.Sphere,parent,new Vector3(0,.18f,0),new Vector3(.45f,.32f,.35f),wood,false);
            return fallback.transform;
        }
        var obj=Instantiate(prefab,parent,false);obj.name="Traveller camp "+name;
        obj.transform.localRotation=rotation;
        foreach(var collider in obj.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        var renderers=obj.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0)return obj.transform;
        Bounds bounds=renderers[0].bounds;
        foreach(var render in renderers)bounds.Encapsulate(render.bounds);
        float largest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        if(largest>.001f)obj.transform.localScale*=targetSize/largest;
        bounds=renderers[0].bounds;foreach(var render in renderers)bounds.Encapsulate(render.bounds);
        obj.transform.position+=new Vector3(parent.position.x-bounds.center.x,parent.position.y+.025f-bounds.min.y,parent.position.z-bounds.center.z);
        if(!string.IsNullOrEmpty(textureName))
        {
            foreach(var render in renderers)
            {
                var original=render.sharedMaterials;var replacements=new Material[original.Length];
                for(int i=0;i<original.Length;i++)
                {
                    string tex=textureName;
                    if(name=="lantern" && original[i] && original[i].name.ToLowerInvariant().Contains("glass"))tex="lantern_wooden_lantern_01_glass_diff_1k";
                    replacements[i]=CampMaterial(tex) ?? original[i];
                }
                render.sharedMaterials=replacements;
            }
        }
        return obj.transform;
    }

    Material CampMaterial(string textureName)
    {
        if(campMaterials.TryGetValue(textureName,out var cached) && cached)return cached;
        var texture=Resources.Load<Texture2D>("TravellerCampProps/"+textureName);
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!texture || !shader)return null;
        var material=new Material(shader);material.name="Camp prop "+textureName;
        if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);else material.mainTexture=texture;
        material.color=Color.white;if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.12f);
        campMaterials[textureName]=material;return material;
    }

    void CreateChainLink(Transform parent,Vector3 position,bool vertical)
    {
        var line=CreatePuzzleLine("Weathered chain link",parent,iron,.025f);
        line.useWorldSpace=false;line.transform.localPosition=position;line.positionCount=17;
        for(int n=0;n<=16;n++)
        {
            float a=n*Mathf.PI*2f/16f;
            line.SetPosition(n,vertical?new Vector3(Mathf.Cos(a)*.07f,Mathf.Sin(a)*.05f,0):new Vector3(Mathf.Cos(a)*.07f,0,Mathf.Sin(a)*.05f));
        }
    }
    void RefreshInvestigation()
    {
        for(int side=0;side<2;side++)
        {
            if(chainLocks[side])chainLocks[side].SetActive(!investigationChainReleased && !waterReleased && phase!=BridgePhase.Open);
            if(crankArms[side])crankArms[side].gameObject.SetActive(investigationHandleInstalled || waterReleased || phase==BridgePhase.Open);
            if(recoveredCrankDetails[side])recoveredCrankDetails[side].SetActive(investigationHandle);
            if(travellerChestLids[side])travellerChestLids[side].localRotation=investigationHandle?Quaternion.Euler(-55f,0,0):Quaternion.identity;
        }
    }
    void InvestigateTraveller(int index)
    {
        if(index<0 || index>=12 || phase!=BridgePhase.Puzzle || waterReleased)return;
        int side=index/6,kind=index%6;
        if(kind==0){investigationClues|=1;investigationMessage="பையில் கிழிந்த குறிப்பு: ‘இருட்டும் முன் இதைப் பாதுகாப்பாக மறைக்க வேண்டும். யாரோ என்னைப் பின்தொடர்கிறார்கள்.’";}
        else if(kind==1){investigationClues|=2;investigationMessage="விளக்கின் அருகில் கரியும் மரத்தூளும். சங்கிலி சிக்கிய இடத்தில் யாரோ இருட்டில் வேலை செய்திருக்கிறார்கள்.";}
        else if(kind==2){investigationClues|=4;investigationMessage="மண்ணில் ஆழமான இரண்டு தடங்கள். கனமான ஏதோ ஒன்று வீட்டின் பின்புறமாக இழுக்கப்பட்டிருக்கிறது.";}
        else if(kind==3)
        {
            if((investigationClues&7)!=7)investigationMessage="பெட்டி மறைக்கப்பட்டிருக்கிறது. முகாமில் நடந்ததை முதலில் ஆராயுங்கள்.";
            else if(!investigationHandle){investigationHandle=true;investigationMessage="பெட்டிக்குள் பாலத்தின் கைப்பிடி கிடைத்தது. ஆனால் விளக்கருகே கண்ட தடம் சங்கிலியில் ஏதோ சிக்கியிருப்பதைக் காட்டுகிறது.";AadthiEncounterAudio.Play(investigationPositions[side,kind],AadthiEncounterAudio.Cue.WoodBreak,.35f);}
            else investigationMessage="பெட்டி காலியாக உள்ளது; கைப்பிடி உங்களிடம் இருக்கிறது.";
        }
        else if(kind==4)
        {
            if(!investigationHandle)investigationMessage="பாலத்தின் சங்கிலியை மரக்கட்டை இறுக்கிப் பிடித்துள்ளது. இயந்திரத்தை இயக்கும் கைப்பிடியையும் கண்டுபிடிக்க வேண்டும்.";
            else if(!investigationChainReleased){investigationChainReleased=true;investigationMessage="சங்கிலியில் சிக்கிய மரக்கட்டையை அகற்றினீர்கள். இப்போது கைச்சக்கரம் சுதந்திரமாகச் சுழலும்.";AadthiEncounterAudio.Play(investigationPositions[side,kind],AadthiEncounterAudio.Cue.WoodBreak,.55f);}
            else investigationMessage="சங்கிலி விடுவிக்கப்பட்டுவிட்டது.";
        }
        else if(!investigationHandle)investigationMessage="பாலத்தின் கைச்சக்கரத்தில் கைப்பிடி இல்லை. முகாமை ஆராயுங்கள்.";
        else if(!investigationChainReleased){investigationHandleInstalled=true;investigationMessage="கைப்பிடியைப் பொருத்தினீர்கள்; ஆனால் சங்கிலி அசையவில்லை. அது சிக்கிய இடத்தைத் தேடுங்கள்.";}
        else
        {
            investigationHandleInstalled=true;
            investigationMessage="கைப்பிடி சுழல்கிறது. பழைய சங்கிலி பாலத்தை இழுக்கத் தொடங்குகிறது...";
            waterReleased=true;for(int i=0;i<sectionPosition.Length;i++)sectionPosition[i]=1;
            if(bridgeMotionAudio && bridgeLoweringSound){bridgeMotionAudio.Stop();bridgeMotionAudio.PlayOneShot(bridgeLoweringSound);}
        }
        investigationMessageUntil=Time.time+8f;RefreshInvestigation();
    }

    const string TrailRiddle = "மண்ணைப் பருகி வானைத் தழுவும் நிழலில் அவன் பிறந்தான்.\n"+
        "இரு கரைகளுக்கு நடுவே ஓடும் பாதை அவனை அழைத்தது.\n"+
        "மனிதக் கை எழுப்பி, காலம் மறைத்த இல்லம் அவனை ஏற்றது.";
    static readonly string[] TrailNames={"மரம்","நீர்","கோயில்"};

    void BuildAncientTrailPuzzle()
    {
        if(puzzleRoot)return;
        var lit=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        trailGlow=Material(lit,new Color(.93f,.61f,.20f),.1f);
        if(trailGlow.HasProperty("_EmissionColor"))
        {
            trailGlow.EnableKeyword("_EMISSION");trailGlow.SetColor("_EmissionColor",new Color(.8f,.36f,.06f));
        }
        puzzleRoot=Group("Ancient traveller bridge puzzle",transform,Vector3.zero);
        float x=RiverX(CrossingZ),y=1.15f;
        for(int side=0;side<2;side++)
        {
            float sign=side==0?-1f:1f;
            var clue=Group("Traveller's inscription",puzzleRoot,new Vector3(x+sign*10.4f,y,CrossingZ+4.3f));
            var clueStone=Part("Inscription stone",PrimitiveType.Cube,clue,new Vector3(0,.43f,0),new Vector3(1.9f,.86f,.82f),stone,true);
            RegisterPuzzleCollider(clueStone.GetComponent<BoxCollider>());
            for(int face=0;face<2;face++)
            {
                float f=face==0?-1f:1f;
                Part("Inscription plaque",PrimitiveType.Cube,clue,new Vector3(0,.43f,f*.42f),new Vector3(1.65f,.60f,.02f),iron ? iron : stone,false);
                var faceRotation=Quaternion.Euler(0,face==0?0f:180f,0);
                AddTrailInscriptionLine(clue,"மண்ணைப் பருகி வானைத் தழுவும்",new Vector3(0,.62f,f*.436f),faceRotation);
                AddTrailInscriptionLine(clue,"இரு கரைகளிடையே ஓடும் பாதை",new Vector3(0,.43f,f*.436f),faceRotation);
                AddTrailInscriptionLine(clue,"காலம் மறைத்த மனித இல்லம்",new Vector3(0,.24f,f*.436f),faceRotation);
            }
            for(int symbol=0;symbol<3;symbol++)
            {
                float dx=symbol==0?12.8f:symbol==1?10.4f:12f;
                float dz=symbol==0?1.4f:symbol==1?-1.9f:-4f;
                var position=new Vector3(x+sign*dx,y,CrossingZ+dz);trailPositions[side,symbol]=position;
                var pillar=Group("Traveller symbol "+TrailNames[symbol],puzzleRoot,position);
                trailPillars[side,symbol]=pillar;
                Part("Ruined pillar base",PrimitiveType.Cube,pillar,new Vector3(0,.10f,0),new Vector3(1.10f,.20f,.92f),stone,false);
                var body=Part("Carved pillar",PrimitiveType.Cube,pillar,new Vector3(0,.71f,0),new Vector3(.82f,1.22f,.72f),stone,true);
                RegisterPuzzleCollider(body.GetComponent<BoxCollider>());
                Part("Broken pillar cap",PrimitiveType.Cube,pillar,new Vector3(0,1.36f,0),new Vector3(.92f,.15f,.82f),stone,false).transform.localRotation=Quaternion.Euler(0,0,side==0?-5f:5f);
                var light=Part("Activated symbol light",PrimitiveType.Sphere,pillar,new Vector3(0,1.49f,0),new Vector3(.16f,.16f,.16f),trailGlow,false);
                trailLights[side,symbol]=light;
                for(int face=0;face<2;face++)
                {
                    float f=face==0?-1f:1f;
                    Part("Carved symbol panel",PrimitiveType.Cube,pillar,new Vector3(0,.78f,f*.367f),new Vector3(.66f,.91f,.015f),iron ? iron : stone,false);
                    DrawTrailGlyph(pillar,symbol,f*.38f);
                    AadthiTamilGUI.WorldLabel(pillar,TrailNames[symbol],new Vector3(0,.42f,f*.389f),Quaternion.Euler(0,face==0?0f:180f,0),new Vector2(.60f,.14f),new Color(.95f,.85f,.61f));
                }
            }
        }
        RefreshTrailLights();
    }

    void AddTrailInscriptionLine(Transform parent,string value,Vector3 position,Quaternion rotation)
    {
        var texture=AadthiTamilGUI.Texture(value,1024,128,48);if(!texture)return;
        var shader=Shader.Find("Sprites/Default");if(!shader)return;
        var label=GameObject.CreatePrimitive(PrimitiveType.Quad);label.name="Tamil inscription line";
        var collider=label.GetComponent<Collider>();if(collider)Destroy(collider);
        label.transform.SetParent(parent,false);label.transform.localPosition=position;label.transform.localRotation=rotation;
        label.transform.localScale=new Vector3(1.58f,.16f,1);
        label.GetComponent<Renderer>().material=new Material(shader){mainTexture=texture,color=new Color(.95f,.85f,.61f)};
    }

    void TrailStroke(Transform parent,float z,float x1,float y1,float x2,float y2)
    {
        var a=new Vector3(x1,y1,z);var b=new Vector3(x2,y2,z);
        var mark=Part("Ancient carved symbol",PrimitiveType.Cube,parent,(a+b)*.5f,new Vector3(Vector3.Distance(a,b),.045f,.018f),gold,false);
        mark.transform.localRotation=Quaternion.FromToRotation(Vector3.right,b-a);
    }
    void DrawTrailGlyph(Transform p,int symbol,float z)
    {
        if(symbol==0)
        {
            TrailStroke(p,z,0,.55f,0,1.15f);TrailStroke(p,z,0,.78f,-.20f,.98f);TrailStroke(p,z,0,.85f,.20f,1.05f);
            TrailStroke(p,z,-.20f,.98f,-.11f,1.15f);TrailStroke(p,z,.20f,1.05f,.09f,1.18f);
        }
        else if(symbol==1)
        {
            for(int line=0;line<3;line++)for(int i=0;i<4;i++)
                TrailStroke(p,z,-.25f+i*.125f,.62f+line*.19f+(i%2)*.05f,-.25f+(i+1)*.125f,.62f+line*.19f+((i+1)%2)*.05f);
        }
        else
        {
            TrailStroke(p,z,-.26f,.61f,.26f,.61f);TrailStroke(p,z,-.24f,1.00f,0,1.20f);TrailStroke(p,z,0,1.20f,.24f,1.00f);
            TrailStroke(p,z,-.24f,1.00f,.24f,1.00f);TrailStroke(p,z,-.18f,1.00f,-.18f,.61f);TrailStroke(p,z,.18f,1.00f,.18f,.61f);
            TrailStroke(p,z,0,.61f,0,.83f);
        }
    }
    void RefreshTrailLights()
    {
        int count=phase==BridgePhase.Open || waterReleased ? 3 : Mathf.Clamp(trailProgress,0,3);
        for(int side=0;side<2;side++)for(int i=0;i<3;i++)
        {
            if(trailLights[side,i])trailLights[side,i].SetActive(i<count);
            if(trailPillars[side,i])foreach(var renderer in trailPillars[side,i].GetComponentsInChildren<Renderer>(true))
                if(renderer.name=="Ancient carved symbol")renderer.sharedMaterial=i<count?trailGlow:gold;
        }
    }
    void TouchTrailSymbol(int index)
    {
        if(index<0 || index>=6 || phase!=BridgePhase.Puzzle || waterReleased)return;
        int side=index/3,symbol=index%3;
        if(symbol!=trailProgress)
        {
            trailProgress=0;trailNotice="வரிசை தவறு • சின்னங்கள் அணைந்தன; மீண்டும் முயலுங்கள்.";
            AadthiEncounterAudio.Play(trailPositions[side,symbol],AadthiEncounterAudio.Cue.GateClose,.35f);
        }
        else
        {
            trailProgress++;trailNotice="சின்னம் ஒளிர்கிறது  •  "+trailProgress+" / 3";
            AadthiEncounterAudio.Play(trailPositions[side,symbol],AadthiEncounterAudio.Cue.StoneTurn,.5f);
            if(trailProgress==3)
            {
                trailNotice="மறைந்த பாதை திறக்கிறது...";waterReleased=true;
                for(int i=0;i<sectionPosition.Length;i++)sectionPosition[i]=1;
                if(bridgeMotionAudio && bridgeLoweringSound){bridgeMotionAudio.Stop();bridgeMotionAudio.PlayOneShot(bridgeLoweringSound);}
            }
        }
        trailNoticeUntil=Time.time+2.8f;RefreshTrailLights();
    }

    void BuildWaterWheelPuzzle()
    {
        if(puzzleRoot)return;
        float x=RiverX(CrossingZ), y=1.15f;
        var lit=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var lineShader=Shader.Find("Sprites/Default") ?? lit;
        vineMaterial=Material(lit,new Color(.18f,.29f,.08f),.02f);
        streamMaterial=Material(lineShader,new Color(.10f,.35f,.40f,.85f),0f);
        puzzleRoot=Group("Waterwheel channel puzzle",transform,Vector3.zero);
        tangledVines=Group("Vines tangled around waterwheel",puzzleRoot,Vector3.zero);
        // The wheel is over the river. Both visible vine anchors are reachable
        // from the banks, so the puzzle can be started from either side.
        for(int side=0;side<2;side++)
        {
            float sign=side==0?-1f:1f;
            vineAnchors[side]=new Vector3(x+sign*8.5f,y+.68f,CrossingZ-4.05f);
            var anchor=Group("Cuttable vine knot",tangledVines,vineAnchors[side]);
            Part("Thick green vine knot",PrimitiveType.Sphere,anchor,Vector3.zero,new Vector3(.68f,.60f,.68f),vineMaterial,false);
            Part("Vine knot highlight",PrimitiveType.Cube,anchor,new Vector3(0,.02f,0),new Vector3(.72f,.11f,.13f),gold,false).transform.localRotation=Quaternion.Euler(25,25,35);
            var line=CreatePuzzleLine("Vine from bank to wheel",tangledVines,vineMaterial,.12f);
            line.positionCount=3;line.SetPositions(new[]{vineAnchors[side],Vector3.Lerp(vineAnchors[side],wheel.position,.5f)+Vector3.up*.35f,wheel.position+Vector3.up*.7f});
        }
        for(int ring=0;ring<3;ring++)
        {
            var line=CreatePuzzleLine("Vine wrapped around wheel",tangledVines,vineMaterial,.12f);line.positionCount=33;
            for(int i=0;i<=32;i++){float a=i*Mathf.PI*2f/32f;line.SetPosition(i,wheel.position+new Vector3((ring-1)*.30f,Mathf.Cos(a)*1.65f,Mathf.Sin(a)*1.65f));}
        }
        for(int side=0;side<2;side++)
        {
            float sign=side==0?-1f:1f;
            for(int i=0;i<2;i++)
            {
                Vector3 p=new Vector3(x+sign*10.4f,y,CrossingZ+(i==0?1.3f:-1.9f));
                channelPositions[side,i]=p;
                var station=Group("Stone water channel "+(i+1),puzzleRoot,p);
                Part("Ancient channel pedestal",PrimitiveType.Cylinder,station,new Vector3(0,.14f,0),new Vector3(1.35f,.14f,1.35f),stone,false);
                var turning=Group("Rotating carved channel",station,new Vector3(0,.30f,0));channelHandles[side,i]=turning;
                Part("Channel stone",PrimitiveType.Cube,turning,Vector3.zero,new Vector3(.77f,.20f,1.20f),stone,false);
                Part("Water channel groove",PrimitiveType.Cube,turning,new Vector3(0,.105f,0),new Vector3(.15f,.015f,1.02f),iron ? iron : stone,false);
                AddClueArrow(turning,new Vector3(0,.15f,.16f),new Vector3(0,.15f,.52f));
                var blocker=station.gameObject.AddComponent<BoxCollider>();
                blocker.center=new Vector3(0,.35f,0);blocker.size=new Vector3(1.35f,.70f,1.35f);
                RegisterPuzzleCollider(blocker);
                var marker=Part("Carved channel number",PrimitiveType.Cube,station,new Vector3(-.45f,.30f,-.45f),new Vector3(.10f,.04f,.35f),gold,false);
                if(i==1)Part("Second carved number stroke",PrimitiveType.Cube,station,new Vector3(-.30f,.30f,-.45f),new Vector3(.10f,.04f,.35f),gold,false);
            }
            // Carved directions: channel I points toward channel II; channel II
            // points toward the river and wheel. The clue is duplicated per bank.
            var clue=Group("Ancient carved water route clue",puzzleRoot,new Vector3(x+sign*10.4f,y,CrossingZ+4.3f));
            var clueStone=Part("Weathered clue stone",PrimitiveType.Cube,clue,new Vector3(0,.36f,0),new Vector3(1.8f,.72f,1.05f),stone,true);
            RegisterPuzzleCollider(clueStone.GetComponent<BoxCollider>());
            for(int face=0;face<2;face++)
            {
                float faceZ=face==0?-1f:1f;
                Part("Dark inscription plaque",PrimitiveType.Cube,clue,new Vector3(0,.36f,faceZ*.539f),new Vector3(1.55f,.55f,.02f),iron ? iron : stone,false);
                // Use the same shaped Tamil labels as the temple clues.  Unlike
                // the legacy TextMesh font, these are depth-tested by the stone.
                var rotation=Quaternion.Euler(0,face==0?0f:180f,0);
                var ink=new Color(.95f,.85f,.61f);
                AadthiTamilGUI.WorldLabel(clue,"1: தெற்கு",new Vector3(0,.49f,faceZ*.555f),rotation,new Vector2(1.45f,.24f),ink);
                AadthiTamilGUI.WorldLabel(clue,side==0?"2: கிழக்கு":"2: மேற்கு",new Vector3(0,.23f,faceZ*.555f),rotation,new Vector2(1.45f,.24f),ink);
            }
            // The top of the clue stone also shows the two carved flow arrows.
            AddClueArrow(clue,new Vector3(-.43f,.727f,.29f),new Vector3(-.43f,.727f,-.28f));
            AddClueArrow(clue,new Vector3(.05f,.727f,0),new Vector3(side==0?.57f:-.57f,.727f,0));
            // The source, both turning stones and the wheel are connected by
            // shallow stone troughs; the outlet slopes gently toward the wheel.
            Vector3 a=channelPositions[side,0]+Vector3.up*.42f,b=channelPositions[side,1]+Vector3.up*.42f;
            Vector3 outlet=ChannelOutletElbow(b),wheelEdge=ChannelOutletEnd();
            Part("Stone spring head",PrimitiveType.Cube,puzzleRoot,a+Vector3.forward*1.77f+Vector3.down*.06f,new Vector3(.60f,.24f,.30f),stone,false);
            BuildWaterTrough(a+Vector3.forward*1.72f,a+Vector3.forward*.57f,false);
            BuildWaterTrough(a+Vector3.back*.57f,b+Vector3.forward*.57f,false);
            BuildWaterTrough(b+ChannelDirection(WheelDirection(side))*.57f,outlet,true);
            if(side==0)BuildWaterTrough(outlet,wheelEdge,true);
            waterStreams[side]=CreatePuzzleLine("Water flowing through stone channels",puzzleRoot,streamMaterial,.10f);
            waterStreams[side].enabled=false;
            waterDrops[side]=Part("Moving water glint",PrimitiveType.Sphere,puzzleRoot,Vector3.zero,new Vector3(.18f,.09f,.18f),streamMaterial,false).transform;
            waterDrops[side].gameObject.SetActive(false);
        }
        RefreshChannels();
    }

    Vector3 ChannelOutletElbow(Vector3 secondStone)
    {
        return new Vector3(wheel.position.x,secondStone.y-.13f,secondStone.z);
    }
    Vector3 ChannelOutletEnd()
    {
        // Feed the near paddle at its height, never uphill to the wheel top.
        return wheel.position+new Vector3(0,.02f,1.8f);
    }
    void BuildWaterTrough(Vector3 from,Vector3 to,bool supportOverRiver)
    {
        Vector3 delta=to-from;
        float length=delta.magnitude;if(length<.01f)return;
        Vector3 side=Vector3.Cross(Vector3.up,delta.normalized).normalized;
        Quaternion rotation=Quaternion.FromToRotation(Vector3.right,delta);
        var bed=Part("Stone water trough bed",PrimitiveType.Cube,puzzleRoot,(from+to)*.5f+Vector3.down*.075f,new Vector3(length+.04f,.12f,.46f),stone,false);
        bed.transform.localRotation=rotation;
        for(int sign=-1;sign<=1;sign+=2)
        {
            var rim=Part("Stone water trough rim",PrimitiveType.Cube,puzzleRoot,(from+to)*.5f+side*(sign*.205f)+Vector3.up*.015f,new Vector3(length+.04f,.12f,.07f),stone,false);
            rim.transform.localRotation=rotation;
        }
        if(!supportOverRiver)return;
        int count=Mathf.FloorToInt(length/2.3f);
        for(int i=1;i<=count;i++)
        {
            Vector3 p=Vector3.Lerp(from,to,(float)i/(count+1));
            if(Mathf.Abs(p.x-RiverX(p.z))>=HalfWidth-.8f)continue;
            float height=p.y-Surface;if(height<=.1f)continue;
            Part("Trough pier",PrimitiveType.Cylinder,puzzleRoot,new Vector3(p.x,Surface+height*.5f,p.z),new Vector3(.24f,height*.5f,.24f),stone,false);
        }
    }

    // Do not trap the player if a live reload places a new collider around them.
    void RegisterPuzzleCollider(BoxCollider collider)
    {
        if(!collider)return;
        Physics.SyncTransforms();
        var activeHero=hero ? hero : FindAnyObjectByType<AadthiHeroMovement>();
        var activeMotor=motor ? motor : (activeHero ? activeHero.GetComponent<CharacterController>() : null);
        if(activeMotor && activeMotor.enabled && collider.bounds.Intersects(activeMotor.bounds))
        {
            pendingPuzzleBounds.Add(collider.bounds);pendingPuzzleColliders.Add(collider);collider.enabled=false;
        }
    }

    void EnableClearPuzzleColliders()
    {
        if(!motor || !motor.enabled)return;
        for(int i=pendingPuzzleColliders.Count-1;i>=0;i--)
        {
            var col=pendingPuzzleColliders[i];
            if(col && pendingPuzzleBounds[i].Intersects(motor.bounds))continue;
            if(col)col.enabled=true;
            pendingPuzzleColliders.RemoveAt(i);pendingPuzzleBounds.RemoveAt(i);
        }
    }

    void AddClueArrow(Transform clue,Vector3 start,Vector3 end)
    {
        AddClueStroke(clue,start,end);
        Vector3 direction=(end-start).normalized,side=Vector3.Cross(Vector3.up,direction);
        AddClueStroke(clue,end,end-direction*.16f+side*.12f);
        AddClueStroke(clue,end,end-direction*.16f-side*.12f);
    }

    void AddClueStroke(Transform clue,Vector3 start,Vector3 end)
    {
        var mark=Part("Carved water-flow arrow",PrimitiveType.Cube,clue,(start+end)*.5f,new Vector3(Vector3.Distance(start,end),.012f,.035f),gold,false);
        mark.transform.localRotation=Quaternion.FromToRotation(Vector3.right,end-start);
    }

    // Rebind the existing runtime bridge after an Editor script reload and
    // remove the superseded repair-board props without resetting saved wins.
    void MigrateRunningPuzzle()
    {
        if(!bridge)bridge=transform.Find("Sliding broken bridge");
        if(!wheel)wheel=transform.Find("Water-driven wooden wheel");
        if(!bridge || !wheel)return;
        if(!stone){var p=transform.Find("West stone pier");if(p)stone=p.GetComponent<Renderer>().sharedMaterial;}
        if(!wood && bridge.childCount>0){var planks=bridge.GetComponentsInChildren<Renderer>(true);if(planks.Length>0)wood=planks[0].sharedMaterial;}
        if(!iron){var hub=wheel.Find("Wheel hub");if(hub)iron=hub.GetComponent<Renderer>().sharedMaterial;}
        if(!gold){var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");gold=Material(shader,new Color(.72f,.48f,.17f),.27f);}
        for(int i=0;i<3;i++)sections[i]=bridge.Find("Movable bridge section "+(char)('A'+i));
        foreach(Transform child in transform)
            if(child.name.StartsWith("Bridge repair board ") || child.name=="Bridge repair workbench")child.gameObject.SetActive(false);
        wheel.gameObject.SetActive(false);
        var previous=transform.Find("Waterwheel channel puzzle");
        if(previous){previous.gameObject.SetActive(false);Destroy(previous.gameObject);if(puzzleRoot==previous)puzzleRoot=null;}
        var existing=transform.Find("Ancient traveller bridge puzzle");
        if(existing){existing.gameObject.SetActive(false);Destroy(existing.gameObject);if(puzzleRoot==existing)puzzleRoot=null;}
        var investigation=transform.Find("Missing traveller bridge investigation");
        if(investigation){investigation.gameObject.SetActive(false);Destroy(investigation.gameObject);if(puzzleRoot==investigation)puzzleRoot=null;}
        var oldSnake=transform.Find("Bridge snake guardian");
        if(oldSnake){oldSnake.gameObject.SetActive(false);Destroy(oldSnake.gameObject);if(puzzleRoot==oldSnake)puzzleRoot=null;}
        var oldLogs=transform.Find("Floating log river crossing");
        if(oldLogs && (!floatingLogs || !floatingLogs.IsReady || !puzzleRoot)){oldLogs.gameObject.SetActive(false);Destroy(oldLogs.gameObject);if(puzzleRoot==oldLogs)puzzleRoot=null;}
        ConfigureFloatingCrossing();
        if(!puzzleRoot)BuildFloatingLogCrossing();
        if(phase==BridgePhase.Open)RestoreFirstPuzzle();
        else if(waterReleased)for(int i=0;i<3;i++)sectionPosition[i]=1;
        else for(int i=0;i<sectionPosition.Length;i++)sectionPosition[i]=1;
        RefreshInvestigation();
    }

    LineRenderer CreatePuzzleLine(string name,Transform parent,Material material,float width)
    {
        var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(parent,false);
        var line=go.GetComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=true;line.startWidth=width;line.endWidth=width;line.numCapVertices=3;
        line.startColor=line.endColor=Color.white;return line;
    }

    static Vector3 ChannelDirection(int state)
    {
        switch(state&3){case 0:return Vector3.forward;case 1:return Vector3.right;case 2:return Vector3.back;default:return Vector3.left;}
    }
    int WheelDirection(int side){return side==0?1:3;}
    static string DirectionName(int state)
    {
        switch(state&3){case 0:return "வடக்கு";case 1:return "கிழக்கு";case 2:return "தெற்கு";default:return "மேற்கு";}
    }

    void RefreshChannels()
    {
        for(int side=0;side<2;side++)
        {
            for(int i=0;i<2;i++)if(channelHandles[side,i])channelHandles[side,i].localRotation=Quaternion.Euler(0,channelDirection[side,i]*90f,0);
            var line=waterStreams[side];if(!line)continue;
            line.enabled=vinesCut;
            if(waterDrops[side])waterDrops[side].gameObject.SetActive(vinesCut);
            if(!vinesCut)continue;
            Vector3 a=channelPositions[side,0]+Vector3.up*.42f,b=channelPositions[side,1]+Vector3.up*.42f;
            var points=new List<Vector3>{a+Vector3.forward*1.72f,a};
            if(channelDirection[side,0]!=2)
            {
                // A misaligned channel spills down at its edge, not through the air.
                Vector3 spill=a+ChannelDirection(channelDirection[side,0])*.52f;
                points.Add(spill);points.Add(spill+Vector3.down*.35f);
            }
            else
            {
                points.Add(b);
                if(channelDirection[side,1]!=WheelDirection(side))
                {
                    Vector3 spill=b+ChannelDirection(channelDirection[side,1])*.52f;
                    points.Add(spill);points.Add(spill+Vector3.down*.35f);
                }
                else
                {
                    Vector3 sharedOffset=Vector3.right*(side==0?-.045f:.045f);
                    points.Add(ChannelOutletElbow(b)+sharedOffset);points.Add(ChannelOutletEnd()+sharedOffset);
                }
            }
            line.positionCount=points.Count;line.SetPositions(points.ToArray());
        }
    }

    public static bool TryCutWheelVines(Transform attacker,float reach)
    {
        var river=activeRiver?activeRiver:FindAnyObjectByType<AadthiForestRiver>();
        if(!river || !attacker || river.vinesCut || river.waterReleased || river.phase!=BridgePhase.Puzzle || !river.puzzleRoot || river.puzzleRoot.name!="Waterwheel channel puzzle")return false;
        for(int side=0;side<2;side++)
        {
            Vector3 delta=river.vineAnchors[side]-attacker.position;
            if(Mathf.Abs(delta.y)>2f)continue;
            Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            if(flat.magnitude>reach || (flat.sqrMagnitude>.01f && Vector3.Angle(attacker.forward,flat)>70f))continue;
            river.vinesCut=true;if(river.tangledVines)river.tangledVines.gameObject.SetActive(false);
            river.RefreshChannels();AadthiEncounterAudio.Play(river.vineAnchors[side],AadthiEncounterAudio.Cue.WoodBreak,.65f);
            return true;
        }
        return false;
    }

    void RotateWaterChannel(int index)
    {
        if(!vinesCut || waterReleased || index<0 || index>=4)return;
        int side=index/2,i=index%2;channelDirection[side,i]=(channelDirection[side,i]+1)%4;
        savedChannelDirections[side*2+i]=channelDirection[side,i];
        RefreshChannels();AadthiEncounterAudio.Play(channelPositions[side,i],AadthiEncounterAudio.Cue.StoneTurn,.55f);
        if(channelDirection[side,0]!=2 || channelDirection[side,1]!=WheelDirection(side))return;
        waterReleased=true;for(int section=0;section<sectionPosition.Length;section++)sectionPosition[section]=1;
        if(bridgeMotionAudio && bridgeLoweringSound){bridgeMotionAudio.Stop();bridgeMotionAudio.PlayOneShot(bridgeLoweringSound);}
    }

    void AnimateWaterStreams()
    {
        if(waterReleased && wheel)wheel.Rotate(55f*Time.deltaTime,0,0,Space.Self);
        for(int side=0;side<2;side++)
        {
            var line=waterStreams[side];var drop=waterDrops[side];
            if(!line || !drop || !line.enabled || line.positionCount<2)continue;
            float total=0f;for(int i=1;i<line.positionCount;i++)total+=Vector3.Distance(line.GetPosition(i-1),line.GetPosition(i));
            float travel=Mathf.Repeat(Time.time*2f+side*.7f,Mathf.Max(.01f,total));
            for(int i=1;i<line.positionCount;i++)
            {
                Vector3 a=line.GetPosition(i-1),b=line.GetPosition(i);float length=Vector3.Distance(a,b);
                if(travel<=length || i==line.positionCount-1){drop.position=Vector3.Lerp(a,b,length>.001f?travel/length:0f);break;}travel-=length;
            }
        }
    }

    void CreateRiverAudio(Vector3 position)
    {
        // A recorded, looping stream; keep the old synthesis as a fallback.
        var clip=Resources.Load<AudioClip>("RiverAmbience/sfx100v2_loop_water_01");
        if(!clip)
        {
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
            generatedRiverSound=AudioClip.Create("Forest river current",count,1,rate,false);
            generatedRiverSound.SetData(samples,0);clip=generatedRiverSound;
        }
        var go = new GameObject("River current sound", typeof(AudioSource)); go.transform.SetParent(transform, false); go.transform.position = position;
        var source = go.GetComponent<AudioSource>(); source.clip = clip; source.loop = true; source.spatialBlend = 1f;
        source.minDistance = 8f; source.maxDistance = 55f; source.rolloffMode=AudioRolloffMode.Linear;source.volume = 0f; source.Play();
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
        if (!hero || !motor || hero.IsDead) { if(forestAmbience)forestAmbience.volume=0f; if(mechanismAudio)mechanismAudio.volume=0f; return; }
        if(!puzzleRoot || puzzleRoot.name!="Floating log river crossing" || !floatingLogs || !floatingLogs.IsReady || !sections[0])MigrateRunningPuzzle();
        EnableClearPuzzleColliders();
        bool settled=true;
        for(int i=0;i<sections.Length;i++)
        {
            var section=sections[i];if(!section)continue;
            float target=(sectionPosition[i]-1)*4.3f;
            Vector3 position=section.localPosition;position.z=Mathf.MoveTowards(position.z,target,Time.deltaTime*1.8f);section.localPosition=position;
            if(Mathf.Abs(position.z-target)>.02f)settled=false;
        }
        bridgeAmount=((sectionPosition[0]==1?1f:0f)+(sectionPosition[1]==1?1f:0f)+(sectionPosition[2]==1?1f:0f))/3f;
        if(phase==BridgePhase.Puzzle && waterReleased && settled)
        {
            phase=BridgePhase.Open;nearby=-1;bridgeAmount=1f;
            var checkpoint=hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
            if(checkpoint)checkpoint.MarkFirstPuzzleSolved();
        }
        nearby=-1;float best=2.1f*2.1f;
        if(phase==BridgePhase.Puzzle && !waterReleased && !hero.UiInputBlocked && !AadthiGameSettings.MenuVisible)
        {
            for(int side=0;side<2;side++)for(int i=0;i<6;i++)
            {
                if(!investigationObjects[side,i] || Mathf.Abs(hero.transform.position.y-investigationPositions[side,i].y)>2f)continue;
                float d=Vector3.ProjectOnPlane(hero.transform.position-investigationPositions[side,i],Vector3.up).sqrMagnitude;
                if(d<best){nearby=side*6+i;best=d;}
            }
#if ENABLE_INPUT_SYSTEM
            if(nearby>=0 && Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)InvestigateTraveller(nearby);
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(nearby>=0 && Input.GetKeyDown(KeyCode.F))InvestigateTraveller(nearby);
#endif
        }
        if(waterReleased && phase==BridgePhase.Puzzle)for(int side=0;side<2;side++)if(crankArms[side])crankArms[side].Rotate(0,0,85f*Time.deltaTime,Space.Self);
        Vector3 p = hero.transform.position;
        UpdateRiverAudio(p);
        if(forestAmbience)
        {
            bool outdoors=p.y>-.5f && !(p.x>-320f && p.z>100f) && !hero.IsDead;
            float volume=outdoors?Mathf.Clamp(PlayerPrefs.GetFloat(BackgroundVolumePreference,DefaultBackgroundVolume),0f,MaximumBackgroundVolume):0f;
            UpdateBackgroundGain(forestAmbience,ref forestGain,volume);
            // Allow players to hear their adjustment while the settings menu pauses gameplay.
            forestAmbience.ignoreListenerPause=AadthiGameSettings.MenuVisible;
            forestAmbience.volume=Mathf.MoveTowards(forestAmbience.volume,Mathf.Min(1f,volume),Time.unscaledDeltaTime*.9f);
        }
        // A river fall is lethal immediately; use the existing death/restart
        // system and its impact path so recent damage cannot grant immunity.
        if (p.z > South && p.z < North && Mathf.Abs(p.x - RiverX(p.z)) < HalfWidth - .6f && p.y < Surface + .12f)
        {
            if (health && !health.IsDefeated) health.DamageImpact(health.maximumHealth + 1f);
        }
    }
    void UpdateRiverAudio(Vector3 position)
    {
        if(!mechanismAudio)return;
        float z=Mathf.Clamp(position.z,South,North);
        Vector3 closest=new Vector3(RiverX(z),Surface,z);
        float fade=RiverAudioFade(position,closest);
        float level=Mathf.Clamp(PlayerPrefs.GetFloat(BackgroundVolumePreference,DefaultBackgroundVolume),0f,MaximumBackgroundVolume);
        float settings=Mathf.Clamp01(level*1.8f);
        UpdateBackgroundGain(mechanismAudio,ref riverGain,level);
        mechanismAudio.transform.position=closest;
        mechanismAudio.volume=fade<=0f ? 0f : Mathf.MoveTowards(mechanismAudio.volume,fade*settings,Time.unscaledDeltaTime*1.2f);
    }
    static float RiverAudioFade(Vector3 position,Vector3 closest)
    {
        float across=Mathf.Max(0f,Mathf.Abs(position.x-closest.x)-HalfWidth);
        float along=position.z-closest.z;
        float above=Mathf.Max(0f,Mathf.Abs(position.y-Surface)-2f);
        float distance=Mathf.Sqrt(across*across+along*along+above*above);
        return 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5f,32f,distance));
    }
    static void UpdateBackgroundGain(AudioSource source,ref AadthiBackgroundAudioGain gain,float level)
    {
        if(!gain){gain=source.GetComponent<AadthiBackgroundAudioGain>();if(!gain)gain=source.gameObject.AddComponent<AadthiBackgroundAudioGain>();}
        gain.Boost=Mathf.Max(1f,level);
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
    public bool RestoreFirstPuzzle()
    {
        if(!bridge)return false;
        for(int i=0;i<3;i++)
        {
            sectionPosition[i]=1;
            if(sections[i]){var p=sections[i].localPosition;p.z=0f;sections[i].localPosition=p;}
        }
        trailProgress=3;waterReleased=true;phase=BridgePhase.Open;nearby=-1;bridgeAmount=1f;
        RefreshInvestigation();return true;
    }
    public bool IsSolved => phase==BridgePhase.Open;
    public void CompleteSnakeCrossing()
    {
        if(phase==BridgePhase.Open)return;
        waterReleased=true;
        for(int i=0;i<sectionPosition.Length;i++)sectionPosition[i]=1;
    }
    public void CompleteFloatingCrossing()
    {
        if (phase == BridgePhase.Open) return;
        waterReleased = true;
        for (int i = 0; i < sectionPosition.Length; i++) sectionPosition[i] = 1;
    }
    public float BridgeProgress => bridgeAmount;
    public float SecondsRemaining => 0f;
    void SetDeckCollision(bool enabled)
    {
        foreach (var col in deckColliders) if (col) col.enabled = enabled;
    }
    string InvestigationHint()
    {
        if(investigationChainReleased)return "தடை நீங்கியது. பாலத்தின் இயந்திரம் இப்போது இயங்குமா?";
        if(investigationHandle)return "கைப்பிடி கிடைத்தது. இயந்திரம் அசையாமல் தடுத்திருப்பது என்ன?";
        if((investigationClues&7)==7)return "தடங்கள் முடியும் இடத்தைச் சுற்றிப் பாருங்கள்.";
        if(investigationClues!=0)return "வீட்டில் இன்னும் தடயங்கள் இருக்கலாம். பொருட்களையும் தரையையும் கவனியுங்கள்.";
        return "பாழடைந்த வீட்டில் யாரோ அவசரமாக விட்டுச் சென்ற தடயங்கள் இருக்கலாம்.";
    }
    void OnGUI()
    {
        if (!hero || hero.IsDead) return;
        if (prompt == null) { prompt = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 16 }; prompt.normal.textColor = Color.white; }
        bool nearCrossing=Mathf.Abs(hero.transform.position.x-RiverX(CrossingZ))<17f && Mathf.Abs(hero.transform.position.z-CrossingZ)<13f;
        if(phase==BridgePhase.Puzzle && nearCrossing && !AadthiGameSettings.MenuVisible)
        {
            float width=Mathf.Min(860f,Screen.width-30f);
            string note=waterReleased?"ஆற்றைக் கடந்துவிட்டீர்கள்.":floatingLogs?floatingLogs.Hint:"உடைந்த பாலத்திற்குக் கீழே ஆற்றைக் கவனியுங்கள்.";
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.69f,width,72),"ஆற்றைக் கடக்கும் வழி\n"+note,16);
        }
        else if(phase==BridgePhase.Open && nearCrossing && !AadthiGameSettings.MenuVisible)
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-240,Screen.height*.16f,480,42),"சேர்ந்த மரக்கட்டைகளில் தாவி ஆற்றைக் கடக்கவும்");
    }
    void OnDestroy() { if(activeRiver==this)activeRiver=null;foreach (var data in runtimeTerrains) if (data) Destroy(data); foreach (var mesh in runtimeMeshes) if (mesh) Destroy(mesh); foreach(var material in campMaterials.Values)if(material)Destroy(material); if (bridgeLoweringSound) Destroy(bridgeLoweringSound); if (bridgeLandingSound) Destroy(bridgeLandingSound);if(generatedRiverSound)Destroy(generatedRiverSound);if(vineMaterial)Destroy(vineMaterial);if(streamMaterial)Destroy(streamMaterial);if(trailGlow)Destroy(trailGlow); }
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
