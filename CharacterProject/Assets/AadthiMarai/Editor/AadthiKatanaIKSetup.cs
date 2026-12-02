using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AadthiKatanaIKSetup
{
    [InitializeOnLoadMethod]
    static void AfterReload() { EditorApplication.delayCall += Configure; }
    [MenuItem("AADTHI MARAI/Configure Humanoid Katana IK")]
    public static void Configure()
    {
        if(EditorApplication.isPlaying)return;
        var hero=Object.FindFirstObjectByType<AadthiHeroMovement>();
        if(!hero || !hero.animator)return;
        RuntimeAnimatorController controller=hero.animator.runtimeAnimatorController;
        if(controller is AnimatorOverrideController overrides)controller=overrides.runtimeAnimatorController;
        var asset=controller as AnimatorController;
        if(!asset)return;
        var layers=asset.layers;
        if(layers.Length==0 || layers[0].iKPass)return;
        Undo.RecordObject(asset,"Enable katana Humanoid IK");
        layers[0].iKPass=true;
        asset.layers=layers;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
        Debug.Log("Katana: enabled Humanoid IK on "+AssetDatabase.GetAssetPath(asset));
    }
}
