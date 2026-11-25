using UnityEngine;
using UnityEngine.SceneManagement;

// Raise only the jungle stream and its waterfall foam, leaving the separate
// temple river and the bridge geometry untouched.
public static class AadthiJungleRiverLevel
{
    const float Rise = .24f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.name == "River - depth refraction and reflected canopy" ||
                renderer.name == "Impact foam and circulating eddies")
                renderer.transform.position += Vector3.up * Rise;
        }
    }
}
