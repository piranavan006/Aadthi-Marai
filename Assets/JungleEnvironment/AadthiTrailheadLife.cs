using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Decorative, non-blocking foliage and drifting motes around the starting trail.
public sealed class AadthiTrailheadLife : MonoBehaviour
{
    const string RootName = "AADTHI - living trailhead";
    readonly List<Transform> motes = new List<Transform>();
    readonly List<Vector3> moteOrigins = new List<Vector3>();
    readonly List<GameObject> canopyLayers = new List<GameObject>();
    Material moteMaterial;
    Transform hero;
    bool canopyVisible = true;
    float nextCanopyVisibilityCheck;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == RootName) return;
        var go = new GameObject(RootName); SceneManager.MoveGameObjectToScene(go, scene); go.AddComponent<AadthiTrailheadLife>();
    }
    void Start()
    {
        var player = FindAnyObjectByType<AadthiHeroMovement>(); if (player) hero = player.transform;
        var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        FillTrailheadCanopy(renderers);
        GrowTrailheadOverheadTrees(renderers);
        var sources = new List<MeshRenderer>();
        foreach (var r in renderers)
        {
            if ((r.name == "Fern clump" || r.name == "Broadleaf clump" || r.name == "Trail-edge vegetation") && r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh)
                sources.Add(r);
            if (sources.Count >= 18) break;
        }
        var random = new System.Random(25112026);
        for (int i = 0; i < 32 && sources.Count > 0; i++)
        {
            float z = -43f + (float)random.NextDouble() * 29f;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = -9f + side * (3.8f + (float)random.NextDouble() * 5.5f);
            var p = new Vector3(x,0,z); if (!Ground(ref p)) continue;
            var source = sources[i % sources.Count]; var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            var go = new GameObject("Trailhead fern and foliage", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform,false); go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0,(float)random.NextDouble()*360f,0);
            go.transform.localScale = source.transform.lossyScale * (.8f + (float)random.NextDouble()*.45f);
            go.GetComponent<MeshFilter>().sharedMesh=mesh; go.GetComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
        }
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (!shader) return;
        moteMaterial = new Material(shader) { name = "Trailhead drifting pollen" };
        if (moteMaterial.HasProperty("_BaseColor")) moteMaterial.SetColor("_BaseColor",new Color(.72f,.78f,.39f,.8f));
        else moteMaterial.color = new Color(.72f,.78f,.39f,.8f);
        for (int i = 0; i < 12; i++)
        {
            var p = new Vector3(-9f + ((float)random.NextDouble()-.5f)*14f,0,-41f+(float)random.NextDouble()*27f);
            if (!Ground(ref p)) continue;
            p.y += 1.0f + (float)random.NextDouble()*2.6f;
            var mote = GameObject.CreatePrimitive(PrimitiveType.Sphere); mote.name="Drifting jungle pollen";
            mote.transform.SetParent(transform,false); mote.transform.position=p; mote.transform.localScale=Vector3.one*.035f;
            Destroy(mote.GetComponent<Collider>()); mote.GetComponent<Renderer>().sharedMaterial=moteMaterial;
            motes.Add(mote.transform); moteOrigins.Add(p);
        }
    }
    static bool Ground(ref Vector3 p)
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            var a=terrain.transform.position;var size=terrain.terrainData.size;
            if(p.x>=a.x && p.x<=a.x+size.x && p.z>=a.z && p.z<=a.z+size.z)
            {p.y=terrain.SampleHeight(p)+a.y;return true;}
        }
        return false;
    }
    void FillTrailheadCanopy(MeshRenderer[] renderers)
    {
        // Add leaves to the existing tree crowns, using their own meshes and
        // materials so the new foliage follows the same wind and lighting.
        var leaves = new List<MeshRenderer>();
        Vector3 center = new Vector3(-9f, 0f, -29f);
        foreach (var source in renderers)
        {
            if (!source || !source.enabled || !source.gameObject.activeInHierarchy ||
                !source.name.StartsWith("Front_01", System.StringComparison.OrdinalIgnoreCase) ||
                source.name.IndexOf("Distance detail", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            var filter = source.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh || source.bounds.max.y < 5f) continue;
            Vector3 p = source.bounds.center; p.y = 0f;
            if ((p - center).sqrMagnitude <= 42f * 42f) leaves.Add(source);
        }
        leaves.Sort((a, b) =>
        {
            Vector3 pa = a.bounds.center, pb = b.bounds.center; pa.y = pb.y = 0f;
            return (pa - center).sqrMagnitude.CompareTo((pb - center).sqrMagnitude);
        });
        int count = 0;
        foreach (var source in leaves)
        {
            if (count >= 120) break;
            var sourceFilter = source.GetComponent<MeshFilter>();
            var copy = new GameObject("Trailhead canopy leaves", typeof(MeshFilter), typeof(MeshRenderer));
            copy.transform.SetParent(source.transform.parent, false);
            copy.transform.localPosition = source.transform.localPosition;
            copy.transform.localRotation = Quaternion.AngleAxis(count % 2 == 0 ? 27f : -27f, Vector3.up) * source.transform.localRotation;
            copy.transform.localScale = source.transform.localScale * 1.12f;
            copy.GetComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            var renderer = copy.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = source.receiveShadows;
            var properties = new MaterialPropertyBlock();
            source.GetPropertyBlock(properties); renderer.SetPropertyBlock(properties);
            canopyLayers.Add(copy); count++;
        }
    }
    void GrowTrailheadOverheadTrees(MeshRenderer[] renderers)
    {
        // Reuse the actual bark and branch meshes together. The extra trees
        // grow from the ground either side of the trail and their crowns meet
        // above the open sky; no invisible collision is added to the path.
        Transform template = null;
        float best = float.PositiveInfinity;
        Vector2 sourcePoint = new Vector2(-3f, -35f);
        foreach (var renderer in renderers)
        {
            if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                renderer.name != "Front_01" || !renderer.transform.parent ||
                renderer.transform.parent.name != "ForestTree") continue;
            var root = renderer.transform.parent;
            float distance = (new Vector2(root.position.x, root.position.z) - sourcePoint).sqrMagnitude;
            if (distance < best) { best = distance; template = root; }
        }
        if (!template || best > 100f) return;

        Vector3[] sites = {
            new Vector3(-21f, 0f, -12f), new Vector3(4f, 0f, -12f),
            new Vector3(-21f, 0f, 5f), new Vector3(4f, 0f, 5f)
        };
        for (int i = 0; i < sites.Length; i++)
        {
            Vector3 point = sites[i];
            if (!Ground(ref point)) continue;
            var tree = new GameObject("Trailhead overhead canopy tree");
            tree.transform.SetParent(transform, false);
            tree.transform.position = point;
            tree.transform.rotation = Quaternion.Euler(0f, i * 73f + 19f, 0f) * template.rotation;
            tree.transform.localScale = template.lossyScale * (i < 2 ? 1.12f : 1.03f);
            foreach (Transform part in template)
            {
                if (!part.name.StartsWith("Front_01", System.StringComparison.OrdinalIgnoreCase) &&
                    !part.name.StartsWith("BaseBark", System.StringComparison.OrdinalIgnoreCase)) continue;
                var sourceRenderer = part.GetComponent<MeshRenderer>();
                var sourceFilter = part.GetComponent<MeshFilter>();
                if (!sourceRenderer || !sourceFilter || !sourceFilter.sharedMesh) continue;
                bool isLeaf = part.name.StartsWith("Front_01", System.StringComparison.OrdinalIgnoreCase);
                for (int layer = 0; layer < (isLeaf ? 2 : 1); layer++)
                {
                    var copy = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                    copy.transform.SetParent(tree.transform, false);
                    copy.transform.localPosition = part.localPosition;
                    copy.transform.localRotation = layer == 0 ? part.localRotation :
                        Quaternion.AngleAxis(i % 2 == 0 ? 32f : -32f, Vector3.up) * part.localRotation;
                    copy.transform.localScale = part.localScale * (layer == 0 ? 1f : 1.08f);
                    copy.GetComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
                    var copyRenderer = copy.GetComponent<MeshRenderer>();
                    copyRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
                    copyRenderer.shadowCastingMode = layer == 0 ? sourceRenderer.shadowCastingMode : UnityEngine.Rendering.ShadowCastingMode.Off;
                    copyRenderer.receiveShadows = sourceRenderer.receiveShadows;
                }
            }
            tree.AddComponent<JungleTreeWind>();
            canopyLayers.Add(tree);
        }
    }
    void Update()
    {
        bool nearTrailhead = !hero || (hero.position - new Vector3(-9f,hero.position.y,-29f)).sqrMagnitude <= 85f*85f;
        if (Time.time >= nextCanopyVisibilityCheck)
        {
            nextCanopyVisibilityCheck = Time.time + 1f;
            if (canopyVisible != nearTrailhead)
            {
                canopyVisible = nearTrailhead;
                foreach (var layer in canopyLayers) if (layer) layer.SetActive(canopyVisible);
            }
        }
        if (!nearTrailhead) return;
        float t=Time.time;
        for(int i=0;i<motes.Count;i++) if(motes[i])
            motes[i].position=moteOrigins[i]+new Vector3(Mathf.Sin(t*.55f+i*2.1f)*.45f,Mathf.Sin(t*.9f+i)*.18f,Mathf.Cos(t*.46f+i*1.4f)*.35f);
    }
    void OnDestroy(){foreach(var layer in canopyLayers) if(layer) Destroy(layer);if(moteMaterial)Destroy(moteMaterial);}
}
