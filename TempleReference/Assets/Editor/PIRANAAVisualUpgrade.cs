using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Reversible hero-area pass for the duplicated PIRANAA temple scene.
/// All scene changes are confined to SacredJungleShivaTemple_VisualUpgrade.
/// </summary>
public static class PIRANAAVisualUpgrade
{
    const string ScenePath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade.unity";
    const string RootName = "PIRANAA • Reference-matched serpent gateway";
    const string AssetRoot = "Assets/Temple/VisualUpgrade";
    const string MaterialPath = AssetRoot + "/Materials/PIRANAA ancient gateway stone.mat";
    const string GradePath = AssetRoot + "/Materials/PIRANAA reference camera grade.asset";
    const string ArchMeshPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Layered carved gateway torana.asset";
    const string OuterMeshPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Outer torana moulding.asset";
    const string InnerMeshPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Inner torana moulding.asset";
    const string LotusMeshPath = "Assets/Temple/Scenes/ReferenceUpgrade_20261107/Geometry/Stone lotus crown relief.asset";
    const string SourceStonePath = "Assets/Temple/NagaTheme/RealisticRelief/Naga high detail weathered stone.mat";

    [MenuItem("PIRANAA/Apply Reference Serpent Gateway Visual Upgrade")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open the duplicated SacredJungleShivaTemple_VisualUpgrade scene first. The original is protected.");
        if (GameObject.Find(RootName) != null)
            throw new InvalidOperationException("PIRANAA visual upgrade already exists in this scene; refusing to duplicate it.");

        EnsureFolder(AssetRoot + "/Materials");
        var temple = GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture");
        if (temple == null) throw new InvalidOperationException("Expected existing temple root was not found.");

        // Reprofile only the six existing central tower tiers and their façade trim.
        // This makes the wide stacked roof read as a South Asian tapering gopuram while
        // preserving the 3D meshes, materials, other precincts, door, gameplay and colliders.
        const float taper = .36f;
        const float depth = .68f;
        var centralTowerNames = new[]
        {
            "Massive tiered temple masonry", "Weathered projecting cornice", "Carved tower pilaster",
            "Deep architectural tower recess", "Carved lotus stone relief", "Traditional carved kudu arch",
            "Kudu carved jamb", "Kudu moulded sill", "Stone shala crown base"
        };
        int towerPieces = 0;
        foreach (var renderer in temple.GetComponentsInChildren<Renderer>(true))
        {
            if (!centralTowerNames.Contains(renderer.name)) continue;
            var p = renderer.transform.position;
            if (Mathf.Abs(p.x) > 112f || p.y < 48f || p.y > 103f || p.z < -28f || p.z > 25f) continue;
            var t = renderer.transform;
            Undo.RecordObject(t, "Taper existing central gopuram");
            t.localPosition = new Vector3(t.localPosition.x * taper, t.localPosition.y, t.localPosition.z);
            t.localScale = new Vector3(t.localScale.x * taper, t.localScale.y, t.localScale.z * depth);
            EditorUtility.SetDirty(t);
            towerPieces++;
        }

        var arch = AssetDatabase.LoadAssetAtPath<Mesh>(ArchMeshPath);
        var outer = AssetDatabase.LoadAssetAtPath<Mesh>(OuterMeshPath);
        var inner = AssetDatabase.LoadAssetAtPath<Mesh>(InnerMeshPath);
        var lotus = AssetDatabase.LoadAssetAtPath<Mesh>(LotusMeshPath);
        var sourceStone = AssetDatabase.LoadAssetAtPath<Material>(SourceStonePath);
        if (arch == null || outer == null || inner == null || lotus == null || sourceStone == null)
            throw new InvalidOperationException("A saved layered torana mesh or existing scanned PBR stone material is missing.");

        var stone = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (stone == null)
        {
            stone = new Material(sourceStone) { name = "PIRANAA ancient gateway stone" };
            AssetDatabase.CreateAsset(stone, MaterialPath);
        }
        // Preserve the existing scanned albedo, normal and ARM maps on the custom URP stone shader.
        if (stone.HasProperty("_BaseColor")) stone.SetColor("_BaseColor", new Color(.40f, .35f, .29f, 1f));
        if (stone.HasProperty("_Scale")) stone.SetFloat("_Scale", .72f);
        if (stone.HasProperty("_NormalStrength")) stone.SetFloat("_NormalStrength", .9f);
        if (stone.HasProperty("_MossAmount")) stone.SetFloat("_MossAmount", .1f);
        if (stone.HasProperty("_SmoothnessCap")) stone.SetFloat("_SmoothnessCap", .13f);
        if (stone.HasProperty("_BlockStrength")) stone.SetFloat("_BlockStrength", .14f);
        EditorUtility.SetDirty(stone);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create reference serpent gateway upgrade");
        root.transform.SetParent(temple.transform, false);
        MeshObject("Torana • layered arched gateway surround", root.transform, arch, stone,
            new Vector3(0f, 0f, -13.15f), Vector3.one);
        MeshObject("Torana • outer raised stone band", root.transform, outer, stone,
            new Vector3(0f, 0f, -15.05f), Vector3.one);
        MeshObject("Torana • inner raised stone band", root.transform, inner, stone,
            new Vector3(0f, 0f, -15.18f), Vector3.one);
        MeshObject("Lotus crown • carved focal relief", root.transform, lotus, stone,
            new Vector3(0f, 41.7f, -15.65f), new Vector3(1.7f, 1.7f, .9f));

        AddReferenceCamera(root.transform);
        AddCameraOnlyGrade(root.transform);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"PIRANAA visual upgrade saved in the duplicated scene: tapered {towerPieces} existing gopuram/façade mesh pieces, layered 3D torana and lotus relief, scanned PBR stone, dedicated portrait reference camera and camera-only grade. Existing cobras, wooden gate, scripts, colliders, vegetation and original scene retained.");
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        go.isStatic = true;
        return go;
    }

    static void AddReferenceCamera(Transform parent)
    {
        var old = GameObject.Find("SnakeTemple_ReferenceCamera");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("SnakeTemple_ReferenceCamera");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, 53f, -92f);
        go.transform.LookAt(new Vector3(0f, 47f, 0f));
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 58f;
        camera.nearClipPlane = .2f;
        camera.farClipPlane = 650f;
        camera.aspect = 372f / 550f;
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        camera.allowHDR = true;
        camera.allowMSAA = true;
        camera.useOcclusionCulling = true;
        camera.enabled = false;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        data.volumeLayerMask = 1 << 31;
    }

    static void AddCameraOnlyGrade(Transform parent)
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GradePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "PIRANAA reference camera grade";
            AssetDatabase.CreateAsset(profile, GradePath);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(.55f);
            color.contrast.Override(7f);
            color.saturation.Override(-2f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.3f);
            bloom.intensity.Override(.26f);
            bloom.scatter.Override(.55f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.12f);
            vignette.smoothness.Override(.68f);
        }
        var go = new GameObject("PIRANAA cinematic grade • reference camera only");
        go.transform.SetParent(parent, false);
        go.layer = 31;
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;
        volume.sharedProfile = profile;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
