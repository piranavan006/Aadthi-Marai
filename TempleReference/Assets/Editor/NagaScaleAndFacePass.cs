using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Adds shallow carved scutes and more legible monumental cobra faces to the existing naga gate.</summary>
public static class NagaScaleAndFacePass
{
    const string RootName = "GIANT NAGA GUARDIANS • gateway-scale coiled cobras";
    const string Folder = "Assets/Temple/NagaTheme/ScaleRelief";
    const string BackupFolder = "Assets/Temple/NagaTheme/Backup_NagaRealism_20261106/SecondPass";

    [MenuItem("Temple/Naga Theme/Add carved scutes and larger faces")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Temple/Scenes/SacredJungleShivaTemple.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open SacredJungleShivaTemple in Edit mode first.");
        if (AssetDatabase.IsValidFolder(Folder)) throw new InvalidOperationException("Naga scute reliefs already exist.");
        GameObject root = GameObject.Find(RootName);
        if (!root) throw new InvalidOperationException("The monumental naga sculptures were not found.");

        Transform faceTransform = root.transform.Find("Sculpted cobra faces");
        Transform eyeTransform = root.transform.Find("Eyes and carved pupil details");
        Transform mouthTransform = root.transform.Find("Open cobra mouths • dark carved interior");
        Transform bodyTransform = root.transform.Find("Monumental coiled serpent bodies");
        if (!faceTransform || !eyeTransform || !mouthTransform || !bodyTransform)
            throw new InvalidOperationException("A naga head, eye, mouth or body mesh is missing.");

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.CreateFolder("Assets/Temple/NagaTheme", "ScaleRelief");
        AssetDatabase.CreateFolder("Assets/Temple/NagaTheme/Backup_NagaRealism_20261106", "SecondPass");
        AssetDatabase.CopyAsset(scene.path, BackupFolder + "/SacredJungleShivaTemple_before_scutes.unity");
        BackupMesh(faceTransform, "Heads.asset"); BackupMesh(eyeTransform, "Eyes.asset");
        BackupMesh(mouthTransform, "Mouths.asset"); BackupMesh(bodyTransform, "Bodies.asset");

        ScaleFeature(faceTransform, "Monumental cobra faces • larger brow and jaw", new Vector3(1.22f, 1.42f, 1.16f), 28.89f, -17.98f, Folder + "/Larger cobra faces.asset");
        ScaleFeature(eyeTransform, "Bronze eyes • enlarged and readable", new Vector3(1.22f, 1.42f, 1.16f), 28.78f, -18.43f, Folder + "/Readable cobra eyes.asset");
        ScaleFeature(mouthTransform, "Open mouths • enlarged dark recess and fangs", new Vector3(1.22f, 1.42f, 1.16f), 28.38f, -18.59f, Folder + "/Open cobra mouths.asset");

        MeshFilter bodyFilter = bodyTransform.GetComponent<MeshFilter>();
        MeshCollider tempCollider = new GameObject("__NagaScuteRaycastTemp").AddComponent<MeshCollider>();
        tempCollider.hideFlags = HideFlags.HideAndDontSave;
        tempCollider.transform.SetPositionAndRotation(bodyTransform.position, bodyTransform.rotation);
        tempCollider.transform.localScale = bodyTransform.lossyScale;
        tempCollider.sharedMesh = bodyFilter.sharedMesh;
        Physics.SyncTransforms();

        var verts = new List<Vector3>(9000);
        var tris = new List<int>(15000);
        Vector3 toCamera = bodyTransform.TransformDirection(Vector3.back).normalized;
        int hits = 0;
        // Cast a fine grid against only the snake body mesh. Each hit gets a shallow, shield-shaped
        // overlapping stone scute fitted to the actual curved coil/neck surface.
        for (float y = 6.8f; y <= 30.2f; y += 0.34f)
        for (float x = -20.3f; x <= 20.3f; x += 0.46f)
        {
            Vector3 localRayStart = new Vector3(x, y, -42f);
            Ray ray = new Ray(root.transform.TransformPoint(localRayStart), root.transform.TransformDirection(Vector3.forward));
            if (!tempCollider.Raycast(ray, out RaycastHit hit, 90f)) continue;
            Vector3 normal = hit.normal;
            if (Vector3.Dot(normal, toCamera) < 0f) normal = -normal;
            if (Vector3.Dot(normal, toCamera) < .48f) continue;
            AddShieldScute(verts, tris, root.transform.InverseTransformPoint(hit.point), root.transform.InverseTransformDirection(normal).normalized,
                .205f + .035f * Mathf.Sin(x * 1.71f + y * .37f), .145f + .025f * Mathf.Cos(y * 1.19f + x * .23f));
            hits++;
        }
        UnityEngine.Object.DestroyImmediate(tempCollider.gameObject);
        if (hits < 120) throw new InvalidOperationException($"Only {hits} body surface samples found; no scale relief was assigned.");

        Mesh scutes = new Mesh { name = "Naga body • fitted overlapping carved scutes" };
        scutes.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        scutes.SetVertices(verts); scutes.SetTriangles(tris, 0); scutes.RecalculateNormals(); scutes.RecalculateBounds();
        AssetDatabase.CreateAsset(scutes, Folder + "/Fitted serpent scutes.asset");
        GameObject relief = new GameObject("Carved naga scutes • fitted overlapping scales");
        relief.transform.SetParent(root.transform, false);
        relief.AddComponent<MeshFilter>().sharedMesh = scutes;
        MeshRenderer reliefRenderer = relief.AddComponent<MeshRenderer>();
        Material scaleMaterial = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/RealisticRelief/Naga high detail weathered stone.mat"))
        { name = "Naga • worn scale relief stone" };
        scaleMaterial.SetColor("_BaseColor", new Color(.47f, .425f, .365f, 1f));
        scaleMaterial.SetFloat("_Scale", .52f); scaleMaterial.SetFloat("_NormalStrength", .84f);
        AssetDatabase.CreateAsset(scaleMaterial, Folder + "/Naga worn scale relief stone.mat");
        reliefRenderer.sharedMaterial = scaleMaterial;
        relief.isStatic = true;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save naga scute reliefs.");
        Debug.Log($"NAGA_SCUTE_PASS: fitted {hits} individually modeled stone scales to the gateway serpent coils and necks; enlarged cobra brow, eyes and jaw; backups saved.");
    }

    static void AddShieldScute(List<Vector3> v, List<int> t, Vector3 center, Vector3 normal, float halfWidth, float halfHeight)
    {
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
        if (up.sqrMagnitude < .5f) up = Vector3.ProjectOnPlane(Vector3.forward, normal).normalized;
        Vector3 across = Vector3.Cross(up, normal).normalized;
        Vector2[] shape = {
            new Vector2(-.82f,-.28f), new Vector2(0,-1f), new Vector2(.82f,-.28f),
            new Vector2(.72f,.36f), new Vector2(0,.82f), new Vector2(-.72f,.36f)
        };
        int start = v.Count;
        for (int i = 0; i < shape.Length; i++)
            v.Add(center + across * (shape[i].x * halfWidth) + up * (shape[i].y * halfHeight) + normal * .018f);
        v.Add(center + normal * .072f);
        int mid = start + shape.Length;
        for (int i = 0; i < shape.Length; i++)
        {
            int a = start + i, b = start + (i + 1) % shape.Length;
            Vector3 cross = Vector3.Cross(v[a] - v[mid], v[b] - v[mid]);
            if (Vector3.Dot(cross, normal) >= 0f) t.AddRange(new[] { mid, a, b });
            else t.AddRange(new[] { mid, b, a });
        }
    }

    static void BackupMesh(Transform target, string name)
    {
        MeshFilter f = target.GetComponent<MeshFilter>();
        string path = f ? AssetDatabase.GetAssetPath(f.sharedMesh) : null;
        if (!string.IsNullOrEmpty(path)) AssetDatabase.CopyAsset(path, BackupFolder + "/" + name);
    }

    static void ScaleFeature(Transform target, string meshName, Vector3 scale, float y, float z, string assetPath)
    {
        MeshFilter filter = target.GetComponent<MeshFilter>();
        MeshRenderer renderer = target.GetComponent<MeshRenderer>();
        Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
        mesh.name = meshName;
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        for (int i = 0; i < vertices.Length; i++)
        {
            float side = vertices[i].x < 0 ? -1f : 1f;
            Vector3 anchor = new Vector3(side * 12.55f, y, z);
            vertices[i] = anchor + Vector3.Scale(vertices[i] - anchor, scale);
            if (normals.Length == vertices.Length)
                normals[i] = Vector3.Scale(normals[i], new Vector3(1f/scale.x, 1f/scale.y, 1f/scale.z)).normalized;
        }
        mesh.vertices = vertices;
        if (normals.Length == vertices.Length) mesh.normals = normals; else mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, assetPath);
        Undo.RecordObject(filter, "Enlarge monumental cobra face details");
        filter.sharedMesh = mesh; EditorUtility.SetDirty(filter); EditorUtility.SetDirty(renderer);
    }
}
