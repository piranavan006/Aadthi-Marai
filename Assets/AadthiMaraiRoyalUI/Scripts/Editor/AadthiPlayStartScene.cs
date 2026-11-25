#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

// Start the same menu as the player build when Play is pressed from the game scene.
[InitializeOnLoad]
static class AadthiPlayStartScene
{
    const string MenuPath = "Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity";
    static AadthiPlayStartScene() { EditorApplication.delayCall += SetMenuStartScene; }
    static void SetMenuStartScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
        if (menu && EditorSceneManager.playModeStartScene != menu)
            EditorSceneManager.playModeStartScene = menu;
    }
}
#endif
