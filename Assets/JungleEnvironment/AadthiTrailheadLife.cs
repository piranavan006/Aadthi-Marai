using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Decorative, non-blocking foliage and drifting motes around the starting trail.
public sealed class AadthiTrailheadLife : MonoBehaviour
{
    const string RootName = "AADTHI - living trailhead";
    readonly List<Transform> motes = new List<Transform>();
    readonly List<Vector3> moteOrigins = new List<Vector3>();
    Material moteMaterial;
    Transform hero;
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
        var sources = new List<MeshRenderer>();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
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
    void Update()
    {
        if (hero && (hero.position - new Vector3(-9f,hero.position.y,-29f)).sqrMagnitude > 65f*65f) return;
        float t=Time.time;
        for(int i=0;i<motes.Count;i++) if(motes[i])
            motes[i].position=moteOrigins[i]+new Vector3(Mathf.Sin(t*.55f+i*2.1f)*.45f,Mathf.Sin(t*.9f+i)*.18f,Mathf.Cos(t*.46f+i*1.4f)*.35f);
    }
    void OnDestroy(){if(moteMaterial)Destroy(moteMaterial);}
}
