using UnityEngine;
using UnityEngine.SceneManagement;

// Restore collision to the visible gateway and guardians without saving or
// overwriting unrelated changes in the temple scene.
public static class AadthiTempleGatewayCollision
{
    const string CollisionRoot = "AADTHI - Temple gateway solid collision";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        EnsureSidePassagesClosed();
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        foreach (var wall in root.GetComponentsInChildren<BoxCollider>(true))
        {
            if (!wall.name.Contains("masonry bay") || !wall.transform.parent ||
                wall.transform.parent.name != "Outer temple precinct wall - front entrance only") continue;
            // The visible stonework projects beyond the original 2.4m collider.
            // Widen only the depth of solid wall bays; leave the gateway and doors alone.
            var size = wall.size;
            size.z = Mathf.Max(size.z, 4.5f);
            wall.size = size;
        }
        foreach (var root in roots) if (root.name == CollisionRoot) return;

        GameObject collisionRoot = null;
        foreach (var root in roots)
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!renderer || !renderer.gameObject.activeInHierarchy || !renderer.transform.parent) continue;
            string parent = renderer.transform.parent.name;
            bool guardian = parent.StartsWith("ANCIENT DWARAPALA") &&
                (renderer.name == "Sculpted continuous guardian anatomy" || renderer.name == "Sculpted continuous guardian anatomy.001");
            bool gateway = parent.StartsWith("PIRANAA") && renderer.name.StartsWith("Torana •");
            if (!guardian && !gateway) continue;

            if (!collisionRoot)
            {
                collisionRoot = new GameObject(CollisionRoot);
                SceneManager.MoveGameObjectToScene(collisionRoot, scene);
            }

            var bounds = renderer.bounds;
            if (guardian)
            {
                AddBox(collisionRoot.transform, "Guardian statue", bounds.center, bounds.size, renderer.gameObject.layer);
                continue;
            }

            // Only the vertical jambs need boxes. A single box around the
            // complete arch would incorrectly seal the entrance in its middle.
            float ratio = renderer.name.Contains("outer") ? .0766f : renderer.name.Contains("inner") ? .0453f : .148f;
            float width = bounds.size.x * ratio;
            float x = bounds.extents.x - width * .5f;
            var size = new Vector3(width, bounds.size.y, Mathf.Max(.12f, bounds.size.z));
            AddBox(collisionRoot.transform, "Gateway jamb left", bounds.center - Vector3.right * x, size, renderer.gameObject.layer);
            AddBox(collisionRoot.transform, "Gateway jamb right", bounds.center + Vector3.right * x, size, renderer.gameObject.layer);
        }
    }

    public static void EnsureSidePassagesClosed()
    {
        if (SceneManager.GetActiveScene().name != "JungleSanctuary_Temple" || GameObject.Find("AADTHI - Sealed side breaches")) return;
        Renderer source = null;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (r.name == "Breached outer wall • northern remaining section") { source = r; break; }
        var root = new GameObject("AADTHI - Sealed side breaches");
        foreach (float x in new[] { -172.4f, -347.6f })
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Rebuilt side passage wall";
            wall.transform.SetParent(root.transform, false);
            wall.transform.position = new Vector3(x, 4.1f, 317f);
            wall.transform.localScale = new Vector3(1.65f, 7.2f, 8.2f);
            if (source && source.sharedMaterial) wall.GetComponent<Renderer>().sharedMaterial = source.sharedMaterial;
        }
        Physics.SyncTransforms();
    }

    static void AddBox(Transform root, string name, Vector3 center, Vector3 size, int layer)
    {
        var part = new GameObject(name);
        part.layer = layer;
        part.transform.SetParent(root, false);
        part.transform.position = center;
        var box = part.AddComponent<BoxCollider>();
        box.size = size;
    }
}
