using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Non-destructive pass for the existing gateway nagas. Uses only project-owned meshes/materials.</summary>
public static class NagaGateRealismUpgrade
{
    const string NagaRootName = "GIANT NAGA GUARDIANS • gateway-scale coiled cobras";
    const string BackupDir = "Assets/Temple/NagaTheme/Backup_NagaRealism_20261106";
    const string OutputDir = "Assets/Temple/NagaTheme/RealisticRelief";

    [MenuItem("Temple/Naga Theme/Upgrade gateway sculpture realism")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Temple/Scenes/SacredJungleShivaTemple.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open SacredJungleShivaTemple in Edit mode first.");

        GameObject root = GameObject.Find(NagaRootName);
        if (!root) throw new InvalidOperationException("The existing monumental naga gateway sculptures were not found.");
        if (AssetDatabase.IsValidFolder(OutputDir))
            throw new InvalidOperationException("This non-destructive naga realism pass has already been applied.");

        // Preserve the exact live scene and all referenced source assets before touching any assignments.
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.CreateFolder("Assets/Temple/NagaTheme", "Backup_NagaRealism_20261106");
        AssetDatabase.CreateFolder("Assets/Temple/NagaTheme", "RealisticRelief");
        AssetDatabase.CopyAsset(scene.path, BackupDir + "/SacredJungleShivaTemple_before_upgrade.unity");

        Transform[] children = root.transform.Cast<Transform>().ToArray();
        foreach (Transform child in children)
        {
            MeshFilter filter = child.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            string sourcePath = AssetDatabase.GetAssetPath(filter.sharedMesh);
            string safeName = child.name.Contains("bodies") ? "Bodies" :
                              child.name.Contains("hoods") ? "Hoods" :
                              child.name.Contains("faces") ? "Faces" :
                              child.name.Contains("eyes") ? "Eyes" : "Mouths";
            AssetDatabase.CopyAsset(sourcePath, BackupDir + "/" + safeName + ".asset");
        }
        const string sourceMaterialPath = "Assets/Temple/NagaTheme/Naga carvings stone.mat";
        AssetDatabase.CopyAsset(sourceMaterialPath, BackupDir + "/Naga carvings stone.mat");

        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourceMaterialPath);
        if (!source || !source.HasProperty("_Scale") || !source.HasProperty("_BaseColor"))
            throw new InvalidOperationException("The existing scanned naga stone material does not expose the expected PBR controls.");

        // Keep the temple's shared stone material intact. The naga sculptures get a high-frequency,
        // rough scanned-stone variant so their surface reads as carved stone at gateway scale.
        Material detailedStone = new Material(source) { name = "Naga • high detail weathered stone" };
        detailedStone.SetFloat("_Scale", 0.52f);          // original 0.065 = only one texture repeat every 15 m
        detailedStone.SetFloat("_NormalStrength", 0.84f);
        detailedStone.SetFloat("_MossAmount", 0.045f);
        detailedStone.SetFloat("_SmoothnessCap", 0.12f);
        detailedStone.SetFloat("_BlockStrength", 0f);
        detailedStone.SetColor("_BaseColor", new Color(.43f, .395f, .355f, 1f));
        AssetDatabase.CreateAsset(detailedStone, OutputDir + "/Naga high detail weathered stone.mat");

        foreach (Transform child in children)
        {
            MeshFilter filter = child.GetComponent<MeshFilter>();
            MeshRenderer renderer = child.GetComponent<MeshRenderer>();
            if (!filter || !filter.sharedMesh || !renderer) continue;

            string n = child.name;
            if (n.Contains("Monumental coiled serpent bodies"))
            {
                Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                mesh.name = "Monumental serpents • broadened coiled bodies";
                ScalePerSerpent(mesh, new Vector3(1.16f, 1.08f, 1.14f), 7.1f, -14.28f);
                SaveAndAssign(filter, mesh, OutputDir + "/Monumental serpent bodies.asset");
                renderer.sharedMaterial = detailedStone;
            }
            else if (n.Contains("Raised cobra hoods"))
            {
                Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                mesh.name = "Monumental cobra hoods • expanded flare";
                ScalePerSerpent(mesh, new Vector3(1.24f, 1.16f, 1.03f), 29.94f, -17.51f);
                SaveAndAssign(filter, mesh, OutputDir + "/Expanded cobra hoods.asset");
                renderer.sharedMaterial = detailedStone;
            }
            else if (n.Contains("Sculpted cobra faces"))
            {
                Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                mesh.name = "Cobra heads • monumental sculpted faces";
                ScalePerSerpent(mesh, new Vector3(1.38f, 1.34f, 1.18f), 28.89f, -17.98f);
                SaveAndAssign(filter, mesh, OutputDir + "/Monumental cobra heads.asset");
                renderer.sharedMaterial = detailedStone;
            }
        }

        // Give the existing eyes, mouth recesses and carved pillar serpents the same scale of surface detail.
        foreach (Transform child in children)
        {
            if (child.name.Contains("eyes") || child.name.Contains("mouth")) continue;
            MeshRenderer r = child.GetComponent<MeshRenderer>();
            if (r && child.GetComponent<MeshFilter>()) r.sharedMaterial = detailedStone;
        }
        GameObject allNaga = GameObject.Find("NAGA TEMPLE • coiled pillars and cobra guardians");
        if (allNaga)
            foreach (MeshRenderer r in allNaga.GetComponentsInChildren<MeshRenderer>(true))
                if (r && !r.gameObject.name.Contains("eyes")) r.sharedMaterial = detailedStone;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the enhanced naga gateway.");
        Debug.Log("NAGA_REALISM_UPGRADE: broadened the gateway coils, enlarged the cobra hoods and faces, and increased scanned stone and normal detail. Original scene/material/mesh backups saved.");
    }

    static void ScalePerSerpent(Mesh mesh, Vector3 scale, float anchorY, float anchorZ)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = vertices[i];
            float side = p.x < 0f ? -1f : 1f;
            Vector3 anchor = new Vector3(side * 12.55f, anchorY, anchorZ);
            vertices[i] = anchor + Vector3.Scale(p - anchor, scale);
            if (normals.Length == vertices.Length)
                normals[i] = Vector3.Scale(normals[i], new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z)).normalized;
        }
        mesh.vertices = vertices;
        if (normals.Length == vertices.Length) mesh.normals = normals;
        else mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    static void SaveAndAssign(MeshFilter filter, Mesh mesh, string path)
    {
        AssetDatabase.CreateAsset(mesh, path);
        Undo.RecordObject(filter, "Enhance monumental naga sculpture");
        filter.sharedMesh = mesh;
        EditorUtility.SetDirty(filter);
    }
}
