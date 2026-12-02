using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AadthiCharacterQuality
{
    [MenuItem("AADTHI MARAI/Improve Character Quality")]
    [MenuItem("AADTHI MARAI/Sharpen Current Camera View")]
    static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Character quality", "Stop Play mode, then run Improve Character Quality again so the changes persist.", "OK");
            return;
        }
        var camera = Camera.main;
        if (!camera) { Debug.LogWarning("Main Camera not found."); return; }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Improve clarity at current camera distance");
        Undo.RecordObject(camera, "Character camera");
        camera.allowHDR = true;
        camera.allowDynamicResolution = false;
        // Preserve both camera projection and follow offset. SMAA works with
        // this project's Deferred renderer, where MSAA is not supported.
        var data = camera.GetComponent<UniversalAdditionalCameraData>();
        if (!data) data = Undo.AddComponent<UniversalAdditionalCameraData>(camera.gameObject);
        Undo.RecordObject(data, "SMAA edge smoothing");
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        var pipeline = QualitySettings.renderPipeline ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
        if (pipeline)
        {
            Undo.RecordObject(pipeline, "Character edge smoothing");
            var settings = new SerializedObject(pipeline);
            var msaa = settings.FindProperty("m_MSAA");
            if (msaa != null) msaa.intValue = 1;
            var scale = settings.FindProperty("m_RenderScale");
            if (scale != null) scale.floatValue = 1.25f;
            settings.ApplyModifiedProperties();
            EditorUtility.SetDirty(pipeline);
        }
        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        Debug.Log("Clarity preset applied: High SMAA, 125% internal render resolution, camera dynamic resolution off. Camera distance, follow offset, FOV and lights preserved. Use a 1920x1080 Game view at Fit/1x. Save the scene. Higher internal resolution increases GPU cost; Undo restores previous settings.");
        Selection.activeGameObject = camera.gameObject;
    }
}
