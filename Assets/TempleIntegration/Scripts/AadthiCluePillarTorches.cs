using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// The first sconce takes the hero's torch; fire then travels around the chamber.
public sealed class AadthiCluePillarTorches : MonoBehaviour
{
    const float DoorX=-113f, FarX=-91.2f, CentreZ=515.5f;
    sealed class Sconce { public Vector3 basePosition; public GameObject flame; public Light light; public float start=-1; public Transform outer; public Transform inner; }
    readonly List<Sconce> sconces=new List<Sconce>();
    readonly List<Material> materials=new List<Material>();
    AadthiHeroMovement hero;
    bool placed;
    float placedAt;

    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        BuildSconces();
    }

    void BuildSconces()
    {
        var candidates=new List<Vector3>();
        foreach(var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string n=renderer.gameObject.name.ToLowerInvariant();
            if (!n.Contains("pillar") && !n.Contains("column")) continue;
            if (n.Contains("base") || n.Contains("foot") || n.Contains("capital") || n.Contains("fragment") || n.Contains("bracket")) continue;
            Bounds b=renderer.bounds;
            Vector3 c=b.center;
            if(c.x<DoorX+1.2f || c.x>FarX-.6f || Mathf.Abs(c.z-CentreZ)>9.3f || b.size.y<1.5f || b.size.y>8f) continue;
            Vector3 inward=Vector3.ProjectOnPlane(new Vector3(-102f,0,CentreZ)-c,Vector3.up).normalized;
            float radius=Mathf.Clamp(Mathf.Max(b.extents.x,b.extents.z),.28f,.85f);
            var position=new Vector3(c.x,2.42f,c.z)+inward*(radius+.17f);
            bool duplicate=false;
            foreach(var existing in candidates) if((new Vector2(existing.x-position.x,existing.z-position.z)).sqrMagnitude<2.2f){duplicate=true;break;}
            if(!duplicate)candidates.Add(position);
        }
        // The chamber may be loaded in a scene variant without decorative pillars.
        if(candidates.Count<2)
        {
            candidates.Clear();
            for(int i=0;i<5;i++)for(int side=-1;side<=1;side+=2)
                candidates.Add(new Vector3(-109.5f+i*3.8f,2.42f,CentreZ+side*7.1f));
        }
        candidates.Sort((a,b)=>a.x.CompareTo(b.x));
        if(candidates.Count>10)candidates.RemoveRange(10,candidates.Count-10);
        var iron=MakeMaterial(new Color(.16f,.12f,.075f),Color.black);
        var wood=MakeMaterial(new Color(.22f,.095f,.035f),Color.black);
        var outer=MakeMaterial(new Color(1f,.25f,.015f),new Color(2.3f,.32f,.015f));
        var inner=MakeMaterial(new Color(1f,.75f,.15f),new Color(3.2f,1.45f,.12f));
        for(int i=0;i<candidates.Count;i++)
        {
            Vector3 p=candidates[i];
            var root=new GameObject(i==0?"Torch placement sconce":"Unlit pillar torch "+i);
            root.transform.SetParent(transform,false);root.transform.position=p;
            Part(PrimitiveType.Cylinder,"Iron torch holder",root.transform,new Vector3(0,.16f,0),new Vector3(.19f,.10f,.19f),iron);
            Part(PrimitiveType.Cube,"Sconce bracket",root.transform,new Vector3(0,.04f,0),new Vector3(.35f,.10f,.35f),iron);
            var s=new Sconce{basePosition=p};
            if(i>0)
            {
                Part(PrimitiveType.Cylinder,"Wooden torch",root.transform,new Vector3(0,.27f,0),new Vector3(.055f,.30f,.055f),wood);
                s.flame=new GameObject("Pillar flame");s.flame.transform.SetParent(root.transform,false);s.flame.transform.localPosition=new Vector3(0,.63f,0);
                s.outer=Part(PrimitiveType.Sphere,"Outer fire",s.flame.transform,Vector3.zero,new Vector3(.18f,.30f,.18f),outer);
                s.inner=Part(PrimitiveType.Sphere,"Fire core",s.flame.transform,new Vector3(0,-.03f,0),new Vector3(.10f,.19f,.10f),inner);
                var lamp=new GameObject("Pillar torch light");lamp.transform.SetParent(s.flame.transform,false);
                s.light=lamp.AddComponent<Light>();s.light.type=LightType.Point;s.light.range=6.3f;s.light.intensity=0;s.light.color=new Color(1f,.47f,.14f);s.light.shadows=LightShadows.None;
                s.flame.SetActive(false);
            }
            sconces.Add(s);
        }
    }

    static Transform Part(PrimitiveType type,string name,Transform parent,Vector3 localPosition,Vector3 localScale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=localPosition;go.transform.localScale=localScale;
        go.GetComponent<Renderer>().sharedMaterial=material;var collider=go.GetComponent<Collider>();if(collider)Destroy(collider);return go.transform;
    }
    Material MakeMaterial(Color color,Color emission)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");var material=new Material(shader);material.color=color;
        if(emission!=Color.black){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",emission);}materials.Add(material);return material;
    }
    public bool CanPlace()
    {
        if(placed || sconces.Count==0 || !hero || hero.IsDead || hero.UiInputBlocked || !AadthiClueChamberDoor.IsBroken || !AadthiPortableTorch.IsCarried)return false;
        var d=hero.transform.position-sconces[0].basePosition;d.y=0;return d.sqrMagnitude<2.3f*2.3f;
    }
    public bool TryPlace()
    {
        if(!CanPlace())return false;
        var torch=FindAnyObjectByType<AadthiPortableTorch>();
        if(!torch || !torch.PlaceInSconce(sconces[0].basePosition))return false;
        placed=true;placedAt=Time.time;return true;
    }
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
#if ENABLE_INPUT_SYSTEM
        if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame && CanPlace())TryPlace();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if(Input.GetKeyDown(KeyCode.F) && CanPlace())TryPlace();
#endif
        if(!placed)return;
        for(int i=1;i<sconces.Count;i++)
        {
            var s=sconces[i];
            if(s.start<0 && Time.time-placedAt >= 1f+(i-1)*.4f){s.start=Time.time;if(s.flame)s.flame.SetActive(true);}
            if(s.start<0)continue;
            float strength=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,Time.time-s.start));
            float flicker=Mathf.PerlinNoise(Time.time*5f,i*2.13f);
            if(s.light)s.light.intensity=strength*(1.35f+.35f*flicker);
            if(s.outer)s.outer.localScale=new Vector3(.16f,.25f+.06f*flicker,.16f)*strength;
            if(s.inner)s.inner.localScale=new Vector3(.09f,.17f+.04f*flicker,.09f)*strength;
        }
    }
    void OnGUI()
    {
        if(!CanPlace())return;
        var style=new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(Screen.width*.5f-185,Screen.height*.75f,370,38),"[F] PLACE TORCH IN PILLAR",style);
    }
    void OnDestroy(){foreach(var material in materials)if(material)Destroy(material);}
}
