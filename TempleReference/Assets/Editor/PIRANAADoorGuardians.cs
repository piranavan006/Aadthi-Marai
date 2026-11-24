using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Replaces the entrance naga pair with a weathered, editable Dwarapala pair.</summary>
public static class PIRANAADoorGuardians
{
    const string ScenePath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade.unity";
    const string ModelPath = "Assets/Temple/GuardianStatues/AncientDwarapalaPair.fbx";
    const string NewRoot = "ANCIENT DWARAPALA • enlarged weathered doorway guardians";
    const string BackupPath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade_BeforeDwarapalaUpgrade.unity";
    const string OnceKey = "PIRANAA.DwarapalaApplied.20261109";

    [InitializeOnLoadMethod]
    static void ApplyWhenTargetSceneIsOpen()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool(OnceKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) { Debug.LogWarning("PIRANAA guardians: waiting for AncientDwarapalaPair.fbx import."); return; }
            Apply();
        };
    }

    [MenuItem("PIRANAA/Replace Snakes With Ancient Door Guardians")]
    static void ApplyFromMenu() => Apply();

    static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Debug.LogWarning("PIRANAA guardians: open the existing visual-upgrade scene first."); return; }
        if (GameObject.Find(NewRoot) != null) { Debug.Log("PIRANAA guardians: the Dwarapala pair is already present."); SessionState.SetBool(OnceKey, true); return; }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) { Debug.LogError("PIRANAA guardians: replacement FBX is not imported yet."); return; }

        if (!File.Exists(BackupPath))
        {
            if (!EditorSceneManager.SaveScene(scene, BackupPath, true)) throw new IOException("Could not create pre-Dwarapala scene backup.");
            AssetDatabase.Refresh();
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        instance.name = NewRoot;
        instance.transform.position = new Vector3(0f, 5.875f, -15f);
        instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face outward toward the approach
        instance.transform.localScale = new Vector3(1.8f, 2f, 1.8f);
        var gateway = GameObject.Find("PIRANAA • Reference-matched serpent gateway");
        if (gateway) instance.transform.SetParent(gateway.transform, true);

        var stone = FindMaterial("04 Neutral grey masonry_aged ruin");
        var moss = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/Mossy stone.mat");
        var recess = FindMaterial("05 Charcoal aged blocks_aged ruin");
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var n = renderer.name;
            var material = n.Contains("moss", System.StringComparison.OrdinalIgnoreCase) ? moss
                : n.Contains("recess", System.StringComparison.OrdinalIgnoreCase) || n.Contains("eye", System.StringComparison.OrdinalIgnoreCase) || n.Contains("mouth", System.StringComparison.OrdinalIgnoreCase) ? recess
                : stone;
            if (material != null) renderer.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, renderer.sharedMaterials.Length)).ToArray();
            renderer.enabled = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = instance;
        SessionState.SetBool(OnceKey, true);
        Debug.Log($"PIRANAA: created the enlarged outward-facing Dwarapala pair from {ModelPath}. Scene backup: {BackupPath}");
    }

    static Material FindMaterial(string materialName)
    {
        var guid = AssetDatabase.FindAssets("t:Material " + materialName).FirstOrDefault();
        return string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
    }
}
