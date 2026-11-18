using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PIRANAAReferenceNagaUpgrade
{
    const string ScenePath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade.unity";
    const string RootName = "GIANT NAGA GUARDIANS • gateway-scale coiled cobras";
    const string Out = "Assets/Temple/NagaTheme/ReferenceStyle20261107";

    [MenuItem("PIRANAA/Replace Gateway Cobras With Reference Style")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the VisualUpgrade scene in Edit mode. The original scene is protected.");
        var root = GameObject.Find(RootName);
        if (!root) throw new InvalidOperationException("The existing gateway naga pair was not found.");
        if (root.transform.Find("Reference-style fitted stone scales"))
            throw new InvalidOperationException("Reference-style cobras are already installed; refusing to apply twice.");

        EnsureFolder(Out);
        const string backup = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade_BeforeReferenceCobras.unity";
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(backup))
            if (!AssetDatabase.CopyAsset(ScenePath, backup)) throw new InvalidOperationException("Could not back up the upgrade scene.");

        var bronzeStoneSource = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/RealisticRelief/Naga cinematic weathered bronze-grey.mat");
        var scaleStoneSource = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/ScaleRelief/Naga worn scale relief stone.mat");
        var scalesSource = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Temple/NagaTheme/ScaleRelief/Fitted serpent scutes.asset");
        if (!bronzeStoneSource || !scaleStoneSource || !scalesSource)
            throw new InvalidOperationException("Existing scanned naga stone, fitted scale mesh or PBR material is missing.");
        var bronzeStone = new Material(bronzeStoneSource) { name = "Reference naga • warm weathered bronze-grey" };
        if (bronzeStone.HasProperty("_BaseColor")) bronzeStone.SetColor("_BaseColor", new Color(.55f,.435f,.32f,1));
        if (bronzeStone.HasProperty("_MossAmount")) bronzeStone.SetFloat("_MossAmount", .055f);
        if (bronzeStone.HasProperty("_Scale")) bronzeStone.SetFloat("_Scale", .52f);
        if (bronzeStone.HasProperty("_NormalStrength")) bronzeStone.SetFloat("_NormalStrength", .82f);
        if (bronzeStone.HasProperty("_SmoothnessCap")) bronzeStone.SetFloat("_SmoothnessCap", .13f);
        AssetDatabase.CreateAsset(bronzeStone, Out + "/Reference naga warm weathered stone.mat");
        var scaleStone = new Material(scaleStoneSource) { name = "Reference naga • warm carved scutes" };
        if (scaleStone.HasProperty("_BaseColor")) scaleStone.SetColor("_BaseColor", new Color(.59f,.465f,.335f,1));
        if (scaleStone.HasProperty("_MossAmount")) scaleStone.SetFloat("_MossAmount", .045f);
        AssetDatabase.CreateAsset(scaleStone, Out + "/Reference naga carved scales.mat");

        int changed = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var filter = t.GetComponent<MeshFilter>();
            var renderer = t.GetComponent<MeshRenderer>();
            if (!filter || !filter.sharedMesh || !renderer) continue;
            string n = t.name;
            Vector3 anchor, scale;
            if (n == "Monumental coiled serpent bodies")
            { anchor = new Vector3(0,7.1f,-14.28f); scale = new Vector3(1.45f,1.08f,1.03f); }
            else if (n.StartsWith("Raised cobra hoods"))
            { anchor = new Vector3(0,29.94f,-17.51f); scale = new Vector3(1.48f,1.12f,1.04f); }
            else if (n.StartsWith("Sculpted cobra faces"))
            { anchor = new Vector3(0,28.89f,-17.98f); scale = new Vector3(1.30f,1.20f,1.06f); }
            else if (n.StartsWith("Open cobra mouths"))
            { anchor = new Vector3(0,28.38f,-18.59f); scale = new Vector3(1.26f,1.18f,1.04f); }
            else if (n.StartsWith("Eyes and carved pupil"))
            { anchor = new Vector3(0,28.78f,-18.43f); scale = new Vector3(1.20f,1.15f,1.04f); }
            else continue;

            var old = filter.sharedMesh;
            var mesh = UnityEngine.Object.Instantiate(old);
            mesh.name = old.name + " • reference scale-up";
            var v = mesh.vertices; var normals = mesh.normals;
            for (int i=0;i<v.Length;i++)
            {
                float side = v[i].x < 0 ? -1f : 1f;
                Vector3 a = new Vector3(side * 12.55f, anchor.y, anchor.z);
                v[i] = a + Vector3.Scale(v[i]-a, scale);
                if (normals.Length == v.Length)
                    normals[i] = Vector3.Scale(normals[i], new Vector3(1f/scale.x,1f/scale.y,1f/scale.z)).normalized;
            }
            mesh.vertices = v; if (normals.Length == v.Length) mesh.normals = normals; else mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string meshPath = Out + "/" + (n.StartsWith("Monumental coiled") ? "Wide coiled naga bodies.asset" : n.StartsWith("Raised cobra") ? "Flared naga hoods.asset" : n.StartsWith("Sculpted cobra") ? "Inward facing naga heads.asset" : n.StartsWith("Open cobra") ? "Open naga jaws.asset" : "Naga eyes and pupils.asset");
            AssetDatabase.CreateAsset(mesh, meshPath);
            Undo.RecordObject(filter, "Replace existing cobra mesh with enlarged reference-style mesh");
            filter.sharedMesh = mesh;
            var collider = t.GetComponent<MeshCollider>(); if (collider && collider.sharedMesh == old) collider.sharedMesh = mesh;
            if (!n.StartsWith("Eyes and carved pupil")) renderer.sharedMaterial = bronzeStone;
            EditorUtility.SetDirty(filter); EditorUtility.SetDirty(renderer); changed++;
        }
        if (changed < 5) throw new InvalidOperationException($"Expected five existing naga mesh parts, updated {changed}; scene not saved.");

        var scaleRoot = new GameObject("Reference-style fitted stone scales");
        Undo.RegisterCreatedObjectUndo(scaleRoot, "Add reference-style carved naga scales");
        scaleRoot.transform.SetParent(root.transform, false);
        var scaleMesh = UnityEngine.Object.Instantiate(scalesSource);
        scaleMesh.name = "Fitted overlapping naga scutes • widened to gateway guardians";
        var sv = scaleMesh.vertices; var sn = scaleMesh.normals;
        var bodyAnchor = new Vector3(0,7.1f,-14.28f); var bodyScale = new Vector3(1.45f,1.08f,1.03f);
        for (int i=0;i<sv.Length;i++)
        {
            float side = sv[i].x < 0 ? -1f : 1f; Vector3 a = new Vector3(side*12.55f,bodyAnchor.y,bodyAnchor.z);
            sv[i] = a + Vector3.Scale(sv[i]-a,bodyScale);
            if (sn.Length == sv.Length) sn[i] = Vector3.Scale(sn[i],new Vector3(1f/bodyScale.x,1f/bodyScale.y,1f/bodyScale.z)).normalized;
        }
        scaleMesh.vertices=sv; if(sn.Length==sv.Length) scaleMesh.normals=sn; else scaleMesh.RecalculateNormals(); scaleMesh.RecalculateBounds();
        AssetDatabase.CreateAsset(scaleMesh, Out + "/Fitted reference naga scale overlay.asset");
        scaleRoot.AddComponent<MeshFilter>().sharedMesh=scaleMesh;
        var scaleRenderer=scaleRoot.AddComponent<MeshRenderer>(); scaleRenderer.sharedMaterial=scaleStone;
        scaleRenderer.shadowCastingMode=ShadowCastingMode.On; scaleRenderer.receiveShadows=true; scaleRoot.isStatic=true;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the reference-style naga scene.");
        Debug.Log($"REFERENCE NAGA REPLACEMENT: widened the existing paired cobra bodies and hoods, enlarged inward-facing heads/jaws, retained open-mouth and eye meshes, fitted {sv.Length/7} carved stone scutes, applied scanned warm bronze-grey PBR surfaces. Original scene and gameplay remain untouched; pre-change backup saved.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent=System.IO.Path.GetDirectoryName(path).Replace('\\','/'); EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent,System.IO.Path.GetFileName(path));
    }
}
