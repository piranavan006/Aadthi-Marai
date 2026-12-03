using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The generated TwistedTree mesh stores root tubes after the trunk and branches.
// Remove only those protruding root tubes and their old collision pieces.
public sealed class AadthiForestRootRepair : MonoBehaviour
{
    const string RootName="AADTHI - forest root repair";
    readonly Dictionary<Mesh,Mesh> cleaned=new Dictionary<Mesh,Mesh>();
    readonly List<GameObject> cores=new List<GameObject>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiForestRootRepair>();
    }
    void Start()
    {
        // These decorative arches dip into the walking lane and have no collision,
        // allowing the hero and camera to enter the oversized root mesh.
        foreach(var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if(renderer.name=="Massive intertwined root arch above trail")renderer.enabled=false;
        foreach(var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var source=filter.sharedMesh;
            if(filter.name=="Roots gripping ancient doorway" && filter.gameObject.activeInHierarchy)
            {
                AddDoorwayRootCollision(filter);
                continue;
            }
            if(!source || !source.name.StartsWith("TwistedTree") || source.name.Contains("_") || source.vertexCount!=1340 || !source.isReadable || !filter.GetComponent<MeshRenderer>())continue;
            var p=filter.transform.position;if(p.x < -690f||p.x>50f||p.z< -130f||p.z>150f)continue;
            if(!cleaned.TryGetValue(source,out var mesh))
            {
                mesh=Instantiate(source);mesh.name=source.name+" roots hidden";
                var old=source.triangles;var triangles=new List<int>(old.Length);
                for(int i=0;i+2<old.Length;i+=3)if(old[i]<850&&old[i+1]<850&&old[i+2]<850){triangles.Add(old[i]);triangles.Add(old[i+1]);triangles.Add(old[i+2]);}
                mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();cleaned.Add(source,mesh);
            }
            filter.sharedMesh=mesh;
            var oldShell=filter.GetComponent<MeshCollider>();if(oldShell && oldShell.sharedMesh==source)oldShell.enabled=false;
            foreach(var c in filter.GetComponentsInChildren<Collider>(true))
                if(c.name.StartsWith("Closed solid buttress root"))c.enabled=false;
            var core=new GameObject("Closed twisted trunk safety core");core.transform.SetParent(filter.transform,false);
            var capsule=core.AddComponent<CapsuleCollider>();capsule.center=new Vector3(0,3f,0);capsule.radius=.75f;capsule.height=6f;
            core.AddComponent<AadthiTreeSolid>();cores.Add(core);
        }
        Physics.SyncTransforms();
    }
    void AddDoorwayRootCollision(MeshFilter filter)
    {
        var mesh=filter.sharedMesh;
        if(!mesh || !mesh.isReadable || mesh.vertexCount<22 || mesh.vertexCount%11!=0)return;
        // Root meshes are tubes of 11 vertices per ring (the last closes the
        // seam). Fit overlapping solid capsules to consecutive rings, rather
        // than using a one-sided mesh shell the hero can enter from inside.
        var vertices=mesh.vertices;
        int rings=vertices.Length/11;
        var centres=new Vector3[rings];var radii=new float[rings];
        for(int i=0;i<rings;i++)
        {
            for(int j=0;j<10;j++)centres[i]+=filter.transform.TransformPoint(vertices[i*11+j]);
            centres[i]/=10f;
            for(int j=0;j<10;j++)radii[i]=Mathf.Max(radii[i],Vector3.Distance(centres[i],filter.transform.TransformPoint(vertices[i*11+j])));
        }
        for(int i=0;i<rings-1;i++)
        {
            Vector3 segment=centres[i+1]-centres[i];
            if(segment.sqrMagnitude<.0001f)continue;
            var core=new GameObject("Solid sanctuary doorway root");core.transform.SetParent(transform,false);
            core.layer=filter.gameObject.layer;
            core.transform.position=(centres[i]+centres[i+1])*.5f;
            core.transform.rotation=Quaternion.FromToRotation(Vector3.up,segment.normalized);
            var capsule=core.AddComponent<CapsuleCollider>();
            capsule.radius=Mathf.Max(radii[i],radii[i+1])+.04f;
            capsule.height=segment.magnitude+capsule.radius*2f;
            core.AddComponent<AadthiTreeSolid>();cores.Add(core);
        }
    }
    void OnDestroy(){foreach(var core in cores)if(core)Destroy(core);foreach(var mesh in cleaned.Values)if(mesh)Destroy(mesh);}
}
