using UnityEngine;
using UnityEngine.SceneManagement;

// The generated paving is visible geometry but was saved without colliders.
// Use the actual slab mesh, so the character stands on its top and the gaps
// between stones remain walkable.
public static class AadthiTrailStoneCollision
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "JungleSanctuary_Temple") Install();
    }
    public static int Install()
    {
        int count = 0;
        foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!IsPaving(filter.name) || !filter.sharedMesh || filter.GetComponent<Collider>()) continue;
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!renderer || !renderer.enabled || !filter.gameObject.activeInHierarchy) continue;
            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            count++;
        }
        Physics.SyncTransforms();
        return count;
    }
    static bool IsPaving(string name)
    {
        switch (name)
        {
            case "Weathered stepping slab - trail direction":
            case "Expanded route weathered stone":
            case "Readable ancient stone path":
            case "Visible worn flagstone route through ruins":
            case "Clear worn village street paving": return true;
            default: return false;
        }
    }
}
