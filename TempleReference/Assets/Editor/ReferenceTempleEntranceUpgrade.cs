using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Reference-matched visual additions for the copied temple scene only.</summary>
public static class ReferenceTempleEntranceUpgrade
{
    const string TargetScene = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/SacredJungleShivaTemple_SerpentEntrance_Cinematic.unity";
    const string RootName = "REFERENCE SERPENT ENTRANCE • added temple detail";
    const string ArchPath = "Assets/Temple/SacredJungle/Carved horseshoe arch_0.asset";
    const string StoneSourcePath = "Assets/Temple/NagaTheme/RealisticRelief/Naga high detail weathered stone.mat";
    const string MaterialPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Materials/Reference gateway carved weathered stone.mat";
    const string VolumePath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Materials/Reference entrance cinematic grade.asset";

    [MenuItem("Temple/Apply Reference Serpent Entrance Upgrade")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != TargetScene) throw new InvalidOperationException("Open the separate SerpentEntrance_Cinematic scene copy first; the original scene is protected.");
        if (GameObject.Find(RootName) != null) throw new InvalidOperationException("Reference entrance additions already exist in this copy; refusing to duplicate.");

        EnsureFolder("Assets/Temple/Scenes/ReferenceUpgrade_20261107/Materials");
        var source = AssetDatabase.LoadAssetAtPath<Material>(StoneSourcePath);
        var archMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArchPath);
        if (source == null || archMesh == null) throw new InvalidOperationException("Required project stone material or carved arch mesh is missing.");
        Material stone = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (stone == null)
        {
            stone = new Material(source) { name = "Reference gateway carved weathered stone" };
            AssetDatabase.CreateAsset(stone, MaterialPath);
        }
        stone.SetColor("_BaseColor", new Color(.52f, .455f, .37f, 1f));
        if (stone.HasProperty("_Scale")) stone.SetFloat("_Scale", .52f);
        if (stone.HasProperty("_NormalStrength")) stone.SetFloat("_NormalStrength", .78f);
        if (stone.HasProperty("_MossAmount")) stone.SetFloat("_MossAmount", .08f);
        if (stone.HasProperty("_SmoothnessCap")) stone.SetFloat("_SmoothnessCap", .11f);
        if (stone.HasProperty("_BlockStrength")) stone.SetFloat("_BlockStrength", .12f);
        EditorUtility.SetDirty(stone);

        var root = new GameObject(RootName);
        var temple = GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture");
        if (temple != null) root.transform.SetParent(temple.transform, false);

        // Existing sculpted horseshoe arch: extended to form a genuine arched surround for the existing functional door.
        var surround = MakeMeshObject("Monumental carved entrance torana • existing mesh", root.transform, archMesh, stone,
            new Vector3(0f, 6.25f, -10.05f), new Vector3(6.6f, 16.9f, 2.2f));
        surround.isStatic = true;

        // A smaller matching kudu arch gives the tower a shrine-like crown immediately above the doorway.
        var niche = MakeMeshObject("Upper sacred niche frame • existing carved arch", root.transform, archMesh, stone,
            new Vector3(0f, 40.6f, -11.3f), new Vector3(2.45f, 3.7f, 2.1f));
        niche.isStatic = true;

        // Existing six-tier central temple tower and surrounding jungle remain intact.
        AddPreviewCamera(root.transform);
        AddCinematicGrade(root.transform);
        WarmExistingGatewayLamps();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("REFERENCE SERPENT ENTRANCE: added the reused sculpted torana surround and upper niche frame, PBR stone and a separate portrait preview camera/grade. Existing door, cobra geometry, gameplay camera, scripts, colliders, tower and jungle retained.");
    }

    static GameObject MakeMeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, Vector3 localScale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        return go;
    }

    static void AddPreviewCamera(Transform parent)
    {
        var go = new GameObject("Cinematic Temple Entrance Preview • portrait • gameplay camera untouched");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, 48f, -104f);
        go.transform.LookAt(new Vector3(0f, 22f, 0f));
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 80f;
        camera.nearClipPlane = .2f;
        camera.farClipPlane = 600f;
        camera.aspect = 9f / 16f;
        float portraitViewportWidth = (9f / 16f) / (16f / 9f);
        camera.rect = new Rect((1f - portraitViewportWidth) * .5f, 0f, portraitViewportWidth, 1f);
        camera.allowHDR = true;
        camera.allowMSAA = true;
        camera.useOcclusionCulling = true;
        camera.enabled = false;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
    }

    static void AddCinematicGrade(Transform parent)
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Reference entrance cinematic grade";
            AssetDatabase.CreateAsset(profile, VolumePath);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(.25f);
            color.contrast.Override(12f);
            color.saturation.Override(-8f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.2f);
            bloom.intensity.Override(.38f);
            bloom.scatter.Override(.62f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.18f);
            vignette.smoothness.Override(.7f);
        }
        var go = new GameObject("Cinematic entrance color grade • preview camera only");
        go.transform.SetParent(parent, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 20f;
        volume.sharedProfile = profile;
    }

    static void WarmExistingGatewayLamps()
    {
        var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var t in transforms.Where(t => t.name == "Burning stone oil vilakku" && Mathf.Abs(Mathf.Abs(t.position.x) - 13f) < 1.5f && t.position.z > -24f && t.position.z < -14f))
        foreach (var light in t.GetComponentsInChildren<Light>(true))
        {
            light.color = new Color(1f, .48f, .17f);
            light.intensity = Mathf.Max(light.intensity, 32f);
            light.range = Mathf.Max(light.range, 24f);
            light.shadows = LightShadows.None;
            EditorUtility.SetDirty(light);
        }
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    [MenuItem("Temple/Rebuild Torana as Layered Stonework")]
    public static void RebuildToranaAsLayeredStonework()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != TargetScene) throw new InvalidOperationException("This detail pass is restricted to the separate reference-upgrade scene copy.");
        var root = GameObject.Find(RootName);
        if (root == null) throw new InvalidOperationException("Reference entrance root not found.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null) throw new InvalidOperationException("Reference PBR stone material not found.");

        var oldMain = GameObject.Find("Monumental carved entrance torana • existing mesh");
        var oldNiche = GameObject.Find("Upper sacred niche frame • existing carved arch");
        if (oldMain != null) UnityEngine.Object.DestroyImmediate(oldMain);
        if (oldNiche != null) UnityEngine.Object.DestroyImmediate(oldNiche);

        EnsureFolder("Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry");
        var corePath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Layered carved gateway torana.asset";
        var outerPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Outer torana moulding.asset";
        var innerPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Inner torana moulding.asset";
        var lotusPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Stone lotus crown relief.asset";

        var core = LoadOrCreateUFrame(corePath, 14.2f, 34.5f, 14.0f, 10.0f, 31.7f, 10.0f, 3.2f);
        var outer = LoadOrCreateUFrame(outerPath, 15.35f, 35.2f, 14.65f, 13.0f, 34.45f, 13.85f, .62f);
        var inner = LoadOrCreateUFrame(innerPath, 11.05f, 32.1f, 10.65f, 10.05f, 31.25f, 9.85f, .42f);
        var lotus = LoadOrCreateLotus(lotusPath);

        MakeMeshObject("Torana core • thick carved doorway surround", root.transform, core, material,
            new Vector3(0f, 0f, -13.15f), Vector3.one).isStatic = true;
        MakeMeshObject("Torana outer raised moulding • concentric stone band", root.transform, outer, material,
            new Vector3(0f, 0f, -15.05f), Vector3.one).isStatic = true;
        MakeMeshObject("Torana inner raised moulding • concentric stone band", root.transform, inner, material,
            new Vector3(0f, 0f, -15.18f), Vector3.one).isStatic = true;
        MakeMeshObject("Lotus crown relief • carved stone focal motif", root.transform, lotus, material,
            new Vector3(0f, 46.15f, -15.65f), new Vector3(2.0f, 2.0f, 1.0f)).isStatic = true;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("REFERENCE TORANA: replaced the overscaled source arch with a fitted custom three-layer carved gateway mesh and lotus crown relief; no primitive blockout used.");
    }

    static Mesh LoadOrCreateUFrame(string path, float outerHalfWidth, float outerShoulder, float outerRise,
        float innerHalfWidth, float innerShoulder, float innerRise, float depth)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        var outer = MakeUPath(outerHalfWidth, 6.25f, outerShoulder, outerRise, 10, 36);
        var inner = MakeUPath(innerHalfWidth, 6.25f, innerShoulder, innerRise, 10, 36);
        return CreateRingMesh(path, outer, inner, depth);
    }

    static Vector2[] MakeUPath(float halfWidth, float bottom, float shoulder, float rise, int verticalSteps, int curveSteps)
    {
        var points = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i <= verticalSteps; i++)
            points.Add(new Vector2(-halfWidth, Mathf.Lerp(bottom, shoulder, i / (float)verticalSteps)));
        for (int i = 1; i <= curveSteps; i++)
        {
            float t = i / (float)curveSteps;
            points.Add(new Vector2(Mathf.Lerp(-halfWidth, halfWidth, t), shoulder + rise * Mathf.Sin(Mathf.PI * t)));
        }
        for (int i = 1; i <= verticalSteps; i++)
            points.Add(new Vector2(halfWidth, Mathf.Lerp(shoulder, bottom, i / (float)verticalSteps)));
        return points.ToArray();
    }

    static Mesh CreateRingMesh(string path, Vector2[] outer, Vector2[] inner, float depth)
    {
        if (outer.Length != inner.Length) throw new InvalidOperationException("Torana contour mismatch.");
        var vertices = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var triangles = new System.Collections.Generic.List<int>();
        int n = outer.Length;
        float front = -depth * .5f, back = depth * .5f;
        for (int i = 0; i < n; i++) { vertices.Add(new Vector3(outer[i].x, outer[i].y, front)); uv.Add(new Vector2(outer[i].x * .12f, outer[i].y * .12f)); }
        for (int i = 0; i < n; i++) { vertices.Add(new Vector3(inner[i].x, inner[i].y, front)); uv.Add(new Vector2(inner[i].x * .12f, inner[i].y * .12f)); }
        for (int i = 0; i < n; i++) { vertices.Add(new Vector3(outer[i].x, outer[i].y, back)); uv.Add(new Vector2(outer[i].x * .12f, outer[i].y * .12f)); }
        for (int i = 0; i < n; i++) { vertices.Add(new Vector3(inner[i].x, inner[i].y, back)); uv.Add(new Vector2(inner[i].x * .12f, inner[i].y * .12f)); }
        int of = 0, inf = n, ob = 2 * n, inb = 3 * n;
        for (int i = 0; i < n - 1; i++)
        {
            int j = i + 1;
            // Front shell faces face the camera at negative Z.
            triangles.AddRange(new[] { of+i, of+j, inf+j, of+i, inf+j, inf+i });
            triangles.AddRange(new[] { ob+i, inb+j, ob+j, ob+i, inb+i, inb+j });
            triangles.AddRange(new[] { of+i, ob+i, ob+j, of+i, ob+j, of+j });
            triangles.AddRange(new[] { inf+i, inf+j, inb+j, inf+i, inb+j, inb+i });
        }
        // Close the two bottom jamb ends with stone caps.
        triangles.AddRange(new[] { of, inf, inb, of, inb, ob });
        int last = n - 1;
        triangles.AddRange(new[] { of+last, ob+last, inb+last, of+last, inb+last, inf+last });

        var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
        mesh.indexFormat = vertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Mesh LoadOrCreateLotus(string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        var v = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var tri = new System.Collections.Generic.List<int>();
        const int petals = 16, rings = 8;
        for (int p = 0; p < petals; p++)
        {
            float angle = p * (Mathf.PI * 2f / petals);
            float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
            int start = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float t = i / (float)rings;
                float radius = Mathf.Lerp(.25f, 1.18f, t);
                float halfWidth = .38f * Mathf.Sin(Mathf.PI * t);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = radius * cs - side * halfWidth * sn;
                    float y = radius * sn + side * halfWidth * cs;
                    float z = -.14f - .34f * Mathf.Sin(Mathf.PI * t) * (1f - Mathf.Abs(side) * .32f);
                    v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(x * .5f + .5f, y * .5f + .5f));
                }
            }
            for (int i = 0; i < rings; i++)
            {
                int a = start + i * 2;
                tri.AddRange(new[] { a, a+1, a+2, a+1, a+3, a+2 });
            }
        }
        var mesh = new Mesh { name = "Carved sixteen-petal lotus crown relief" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
