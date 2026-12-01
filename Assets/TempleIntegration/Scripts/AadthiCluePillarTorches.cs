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
    bool placed,placing,entryHintShown;
    float entryHintUntil;
    bool placed,placing;
    int placementIndex;
    public int PlacedSconceIndex => placementIndex;
    AadthiPortableTorch pendingTorch;
    float placedAt;
    public bool FullyLit { get { return placed && Time.time-placedAt >= (sconces.Count<=1 ? 0f : 1f+(sconces.Count-1)*.4f+.4f); } }

    void OnEnable()
    {
        // Runtime-created holders survive a Play Mode script reload, but the
        // readonly C# list does not. Reconnect to the existing objects.
        if(sconces.Count==0 && transform.Find("Torch placement sconce"))RestoreSconces();
    }
    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(sconces.Count==0)BuildSconces();
    }
    void RestoreSconces()
    {
        var first=transform.Find("Torch placement sconce");
        var template=transform.Find("Unlit pillar torch 1");
        if(first && template && !first.Find("Pillar flame"))
        {
            foreach(string name in new[]{"Wooden torch","Pillar flame"})
            {
                var source=template.Find(name);if(!source)continue;
                var copy=Instantiate(source.gameObject,first,false);copy.name=name;
            }
        }
        for(int i=0;i<10;i++)
        {
            var root=transform.Find(i==0?"Torch placement sconce":"Unlit pillar torch "+i);
            if(!root)continue;
            var flame=root.Find("Pillar flame");
            var outer=flame?flame.Find("Outer fire"):null;var inner=flame?flame.Find("Fire core"):null;
            var lightTransform=flame?flame.Find("Pillar torch light"):null;
            sconces.Add(new Sconce{basePosition=root.position,flame=flame?flame.gameObject:null,
                outer=outer,inner=inner,light=lightTransform?lightTransform.GetComponent<Light>():null,start=-1});
        }
        if(placed && placementIndex>=0 && placementIndex<sconces.Count)
        {
            var root=transform.Find(placementIndex==0?"Torch placement sconce":"Unlit pillar torch "+placementIndex);
            var wood=root?root.Find("Wooden torch"):null;if(wood)wood.gameObject.SetActive(false);
        }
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
            // Every pillar can receive the portable torch.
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
    int NearestSconce()
    {
        if(!hero)return -1;
        int nearest=-1;float best=2.3f*2.3f;
        for(int i=0;i<sconces.Count;i++)
        {
            var d=hero.transform.position-sconces[i].basePosition;d.y=0;
            if(d.sqrMagnitude<best){best=d.sqrMagnitude;nearest=i;}
        }
        return nearest;
    }
    public bool CanPlace()
    {
        return !placed && !placing && hero && !hero.IsDead && !hero.UiInputBlocked &&
               AadthiClueChamberDoor.IsBroken && AadthiPortableTorch.IsCarried && NearestSconce()>=0;
    }
    public bool TryPlace()
    {
        if(!CanPlace())return false;
        int chosen=NearestSconce();
        var torch=FindAnyObjectByType<AadthiPortableTorch>();
        if(!torch || chosen<0 || !torch.PlaceInSconce(sconces[chosen].basePosition))return false;
        placementIndex=chosen;placing=true;pendingTorch=torch;
        return true;
    }
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(!entryHintShown && hero && AadthiClueChamberDoor.IsBroken && AadthiClueChamberDoor.ContainsPoint(hero.transform.position))
        { entryHintShown=true;entryHintUntil=Time.unscaledTime+9f; }
        if(placing)
        {
            if(pendingTorch && pendingTorch.IsPlaced)
            {
                placed=true;placedAt=Time.time;placing=false;
                var root=transform.Find(placementIndex==0?"Torch placement sconce":"Unlit pillar torch "+placementIndex);
                var wood=root?root.Find("Wooden torch"):null;if(wood)wood.gameObject.SetActive(false);
            }
            else if(!pendingTorch || !pendingTorch.PlacementActive)placing=false;
        }
#if ENABLE_INPUT_SYSTEM
        if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame && CanPlace())TryPlace();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if(Input.GetKeyDown(KeyCode.F) && CanPlace())TryPlace();
#endif
        if(!placed)return;
        for(int i=0;i<sconces.Count;i++)
        {
            if(i==placementIndex)continue;
            var s=sconces[i];
            if(s.start<0 && Time.time-placedAt >= 1f+i*.4f){s.start=Time.time;if(s.flame)s.flame.SetActive(true);}
            if(s.start<0)continue;
            float strength=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,Time.time-s.start));
            float flicker=Mathf.PerlinNoise(Time.time*5f,i*2.13f);
            if(s.light)s.light.intensity=strength*(.65f+.16f*flicker);
            if(s.outer)s.outer.localScale=new Vector3(.16f,.25f+.06f*flicker,.16f)*strength;
            if(s.inner)s.inner.localScale=new Vector3(.09f,.17f+.04f*flicker,.09f)*strength;
        }
    }
    void OnGUI()
    {
        if(!hero || hero.IsDead || hero.UiInputBlocked || placed || placing || AadthiGameSettings.MenuVisible)return;
        float width=Mathf.Min(620f,Screen.width-30f);
        if(CanPlace())
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.75f,width,48f),"[F] தீப்பந்தத்தைத் தூணில் வைத்து அறையை ஒளிரச் செய்யுங்கள்",16);
        else if(Time.unscaledTime<entryHintUntil)
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.75f,width,48f),AadthiPortableTorch.IsCarried ?
                "அறையை ஒளிரச் செய்ய தீப்பந்தத்தை ஒரு தூணில் வையுங்கள்." :
                "வெளியே உள்ள தீப்பந்தத்தை [K] அழுத்தி எடுத்துவந்து தூணில் வையுங்கள்.",16);
        if(!CanPlace())return;
        var style=new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter};
        AadthiTamilGUI.Box(new Rect(Screen.width*.5f-220,Screen.height*.75f,440,42),"[F] தீப்பந்தத்தைத் தூணில் வைக்கவும்");
    }
    void OnDestroy(){foreach(var material in materials)if(material)Destroy(material);}
}
