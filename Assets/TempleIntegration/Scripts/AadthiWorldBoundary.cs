using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Keep the forest on its island while leaving the mountain pass and temple open.
[DefaultExecutionOrder(200)]
public sealed class AadthiWorldBoundary : MonoBehaviour
{
    const string RootName="AADTHI - forest ocean and safe boundaries";
    const float West=-689f, East=49f, South=-129f, North=149f;
    const float PassWest=-335f, PassEast=-185f, MountainEnd=185f;
    AadthiHeroMovement hero;
    JungleHealth health;
    Material sea;
    Mesh seaMesh;
    readonly List<GameObject> addedTreeCores=new List<GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiWorldBoundary>();
    }
    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();if(hero)health=hero.GetComponent<JungleHealth>();
        AddBoundary("Western forest edge",new Vector3(West,-15f,10f),new Vector3(1f,230f,280f));
        AddBoundary("Eastern forest edge",new Vector3(East,-15f,10f),new Vector3(1f,230f,280f));
        AddBoundary("Southern forest shore",new Vector3((West+East)/2f,-15f,South),new Vector3(East-West,230f,1f));
        AddBoundary("North shore west of mountain",new Vector3((West+PassWest)/2f,-15f,North),new Vector3(PassWest-West,230f,1f));
        AddBoundary("North shore east of mountain",new Vector3((PassEast+East)/2f,-15f,North),new Vector3(East-PassEast,230f,1f));
        AddBoundary("Mountain west safety edge",new Vector3(PassWest,-15f,(North+MountainEnd)/2f),new Vector3(1f,230f,MountainEnd-North));
        AddBoundary("Mountain east safety edge",new Vector3(PassEast,-15f,(North+MountainEnd)/2f),new Vector3(1f,230f,MountainEnd-North));
        BuildOcean();
        AddMissingTrunkCores();
        Physics.SyncTransforms();
    }
    void AddBoundary(string name,Vector3 position,Vector3 size)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.position=position;
        var box=go.AddComponent<BoxCollider>();box.size=size;
    }
    void BuildOcean()
    {
        var shader=Shader.Find("Jungle/FlowingWater");
        if(shader)
        {
            sea=new Material(shader){name="Forest surrounding sea"};
            if(sea.HasProperty("_BaseColor"))sea.SetColor("_BaseColor",new Color(.045f,.20f,.24f,1f));
        }
        else
        {
            shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if(!shader)return;
            sea=new Material(shader){name="Forest surrounding sea",color=new Color(.045f,.16f,.20f)};
            if(sea.HasProperty("_Smoothness"))sea.SetFloat("_Smoothness",.8f);
        }
        seaMesh=new Mesh{name="Forest offshore water surface"};
        seaMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
        seaMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        seaMesh.triangles=new[]{0,1,2,0,2,3};seaMesh.RecalculateNormals();seaMesh.RecalculateBounds();
        Ocean("West sea",new Vector3(West-250f,.05f,10f),new Vector3(500f,1f,780f));
        Ocean("East sea",new Vector3(East+250f,.05f,10f),new Vector3(500f,1f,780f));
        Ocean("South sea",new Vector3((West+East)/2f,.05f,South-250f),new Vector3(East-West,1f,500f));
        Ocean("North west sea",new Vector3((West+PassWest)/2f,.05f,157f),new Vector3(PassWest-West,1f,16f));
        Ocean("North east sea",new Vector3((PassEast+East)/2f,.05f,157f),new Vector3(East-PassEast,1f,16f));
    }
    void Ocean(string name,Vector3 position,Vector3 size)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.transform.position=position;go.transform.localScale=size;
        go.GetComponent<MeshFilter>().sharedMesh=seaMesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=sea;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    }
    void AddMissingTrunkCores()
    {
        var processed=new HashSet<Transform>();
        foreach(var f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if(!f.sharedMesh || f.sharedMesh.name!="BaseBark_diffuse" || !f.gameObject.activeInHierarchy || !f.transform.parent)continue;
            Transform tree=f.transform.parent;var p=tree.position;
            if(p.x<West || p.x>East || p.z<South || p.z>North || !processed.Add(tree))continue;
            if(tree.GetComponentInParent<Rigidbody>())continue;
            // A closed central core supplements the open-sided bark shell and
            // lets the existing tree recovery recognise embedded characters.
            var go=new GameObject("Closed trunk safety core");go.transform.SetParent(tree,false);
            var core=go.AddComponent<CapsuleCollider>();core.center=new Vector3(0,4f,0);core.height=8f;core.radius=.68f;
            go.AddComponent<AadthiTreeSolid>();addedTreeCores.Add(go);
        }
    }
    void Update()
    {
        if(!hero){hero=FindAnyObjectByType<AadthiHeroMovement>();if(hero)health=hero.GetComponent<JungleHealth>();}
        // If any geometry is missed, never leave the hero falling forever.
        if(hero && health && !hero.IsDead && !health.IsDefeated && hero.transform.position.y < -35f)
            health.DamageImpact(health.maximumHealth+1f);
    }
    void OnDestroy(){if(sea)Destroy(sea);if(seaMesh)Destroy(seaMesh);foreach(var go in addedTreeCores)if(go)Destroy(go);}
}
