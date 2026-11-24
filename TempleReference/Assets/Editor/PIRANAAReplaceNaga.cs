using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PIRANAAReplaceNaga
{
    const string ScenePath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade.unity";
    const string BackupPath = "Assets/Temple/Scenes/SacredJungleShivaTemple_VisualUpgrade_BeforeNagaReplacement.unity";
    const string ModelPath = "Assets/Temple/NagaTheme/ReferenceSculpted20261107/ReferenceTwinNagini.fbx";
    const string RootName = "GIANT NAGA GUARDIANS • gateway-scale coiled cobras";
    const string SessionKey = "PIRANAA.ReferenceTwinNagini.AutoApplied";
    const string CameraKey = "PIRANAA.LatestReferenceCamera.Captured.v2";
    const string FitKey = "PIRANAA.AlignReplacementToOriginalCobraFootprint.v2";

    [InitializeOnLoadMethod]
    static void ApplyToTheOpenTargetSceneOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool(SessionKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            SessionState.SetBool(SessionKey, true);
            Replace(true);
        };
    }

    [InitializeOnLoadMethod]
    static void SetReferenceFrontComposition()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool(CameraKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            var cameraObject = GameObject.Find("SnakeTemple_ReferenceCamera");
            var camera = cameraObject != null ? cameraObject.GetComponent<Camera>() : null;
            if (camera == null) return;
            SessionState.SetBool(CameraKey, true);

            // Front-on hero framing matching the supplied wide reference; gameplay camera stays untouched.
            camera.transform.SetPositionAndRotation(new Vector3(0f, 80f, -220f), Quaternion.LookRotation(new Vector3(0f, 65f, 0f) - new Vector3(0f, 80f, -220f), Vector3.up));
            camera.fieldOfView = 48f;
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 1600f;
            camera.aspect = 16f / 9f;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

            var previousTarget = camera.targetTexture;
            var previousAspect = camera.aspect;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(@"C:\Users\game_dev\Desktop\jungle\UnityReferencePreview.png", image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            catch (Exception e) { Debug.LogWarning("PIRANAA reference camera preview failed: " + e.Message); }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                RenderTexture.active = previousActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
            Debug.Log("PIRANAA: set centered 16:9 entrance preview camera and rendered UnityReferencePreview.png.");
        };
    }

    [InitializeOnLoadMethod]
    static void AlignReplacementToOriginalCobraFootprint()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool(FitKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            var root = GameObject.Find(RootName);
            var replacement = root != null ? root.transform.Find("PIRANAA • ReferenceTwinNagini replacement") : null;
            if (root == null || replacement == null) return;
            SessionState.SetBool(FitKey, true);

            var allRenderers = root.GetComponentsInChildren<Renderer>(true);
            var oldRenderers = allRenderers.Where(r => r != null && !r.transform.IsChildOf(replacement));
            var newRenderers = replacement.GetComponentsInChildren<Renderer>(true);
            if (newRenderers.Length == 0) { Debug.LogError("PIRANAA: replacement has no renderers."); return; }

            Bounds oldBounds = default; bool hasOld = false;
            foreach (var r in oldRenderers)
            {
                if (!hasOld) { oldBounds = r.bounds; hasOld = true; }
                else oldBounds.Encapsulate(r.bounds);
            }
            Bounds newBounds = newRenderers[0].bounds;
            foreach (var r in newRenderers.Skip(1)) newBounds.Encapsulate(r.bounds);
            string report = $"old: center={oldBounds.center:F2} size={oldBounds.size:F2} renderers={oldRenderers.Count()}\\nnew: center={newBounds.center:F2} size={newBounds.size:F2} renderers={newRenderers.Length}\\n";

            if (hasOld && oldBounds.size.x > .01f && oldBounds.size.y > .01f && newBounds.size.x > .01f && newBounds.size.y > .01f)
            {
                float fit = Mathf.Min(oldBounds.size.x / newBounds.size.x, oldBounds.size.y / newBounds.size.y);
                replacement.localScale *= fit;
                newBounds = newRenderers[0].bounds;
                foreach (var r in newRenderers.Skip(1)) newBounds.Encapsulate(r.bounds);
                replacement.position += oldBounds.center - newBounds.center;
                newBounds = newRenderers[0].bounds;
                foreach (var r in newRenderers.Skip(1)) newBounds.Encapsulate(r.bounds);
                foreach (var r in newRenderers) r.enabled = true;
                report += $"fit scale={fit:F3} result center={newBounds.center:F2} size={newBounds.size:F2}\\n";
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            File.WriteAllText(@"C:\Users\game_dev\Desktop\jungle\NagaBoundsReport.txt", report);
            Debug.Log("PIRANAA: aligned replacement naga pair to the existing statues' bounds. " + report);
        };
    }

    [MenuItem("PIRANAA/Replace Existing Cobra Pair With Sculpted Nagas")]
    static void Replace() => Replace(false);

    static void Replace(bool silent)
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!silent) EditorUtility.DisplayDialog("PIRANAA Naga Replacement", "Open the existing SacredJungleShivaTemple_VisualUpgrade scene first. No scene was changed.", "OK");
            return;
        }
        if (GameObject.Find("PIRANAA • ReferenceTwinNagini replacement") != null)
        {
            if (!silent) EditorUtility.DisplayDialog("PIRANAA Naga Replacement", "The sculpted pair is already in this scene.", "OK");
            return;
        }

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            if (!silent) EditorUtility.DisplayDialog("PIRANAA Naga Replacement", "Unity has not finished importing the FBX yet. Wait for import and run this menu item again.", "OK");
            return;
        }
        var root = GameObject.Find(RootName);
        if (root == null)
        {
            if (!silent) EditorUtility.DisplayDialog("PIRANAA Naga Replacement", "Could not find the existing cobra parent. No scene was changed.", "OK");
            return;
        }

        if (!File.Exists(BackupPath))
        {
            if (!AssetDatabase.CopyAsset(ScenePath, BackupPath))
                throw new IOException("Could not create the pre-replacement scene backup.");
            AssetDatabase.Refresh();
        }

        var oldRenderers = root.GetComponentsInChildren<Renderer>(true);
        var replacement = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        Undo.RegisterCreatedObjectUndo(replacement, "Replace naga statues");
        replacement.name = "PIRANAA • ReferenceTwinNagini replacement";
        replacement.transform.SetParent(root.transform, false);
        replacement.transform.localPosition = Vector3.zero;
        replacement.transform.localRotation = Quaternion.identity;
        replacement.transform.localScale = Vector3.one;

        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/ReferenceStyle20261107/Reference naga warm weathered stone.mat");
        var scutes = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/ReferenceStyle20261107/Reference naga carved scales.mat");
        var recess = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carved recesses.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        var fang = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carvings stone.mat");

        var replacementRenderers = replacement.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in replacementRenderers)
        {
            var n = renderer.name;
            Material chosen = stone;
            if (n.Contains("ScaleRows") || n.Contains("HoodScales")) chosen = scutes != null ? scutes : stone;
            if (n.Contains("OpenMouth") || n.Contains("EyeSocket") || n.Contains("Nostril") || n.Contains("SlitPupil")) chosen = recess != null ? recess : stone;
            if (n.Contains("GoldIris")) chosen = bronze != null ? bronze : stone;
            if (n.Contains("Fang")) chosen = fang != null ? fang : stone;
            if (chosen != null) renderer.sharedMaterials = Enumerable.Repeat(chosen, renderer.sharedMaterials.Length).ToArray();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        foreach (var renderer in oldRenderers)
            if (renderer != null && !renderer.transform.IsChildOf(replacement.transform)) renderer.enabled = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = replacement;
        Debug.Log($"PIRANAA: replaced {oldRenderers.Length} old naga renderers with {replacementRenderers.Length} editable imported naga mesh renderers; backup saved at {BackupPath}.");
        if (!silent) EditorUtility.DisplayDialog("PIRANAA Naga Replacement", $"Applied the sculpted symmetric pair.\n\nOld renderers hidden: {oldRenderers.Length}\nNew mesh renderers: {replacementRenderers.Length}\nBackup: {Path.GetFileName(BackupPath)}", "OK");
    }
}
