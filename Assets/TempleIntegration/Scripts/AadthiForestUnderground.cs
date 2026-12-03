using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using TMPro;

// A continuous, walkable underground detour at the existing Dreadwood trail merge.
[DefaultExecutionOrder(450)]
public sealed class AadthiForestUnderground : MonoBehaviour
{
    const string RootName="AADTHI - Dreadwood underground crossroads";
    const float EntryX=-318f, EntryEnd=-338f, ExitStart=-383f, ExitX=-403f, RouteZ=25f, Floor=-8f;
    [System.Serializable] sealed class TerrainSwap { public Terrain terrain; public TerrainData original,copy; public TerrainCollider collider; }
    [System.Serializable] sealed class MeshSwap { public MeshFilter filter; public MeshCollider collider; public Mesh original,copy; }
    [SerializeField] List<TerrainSwap> swaps=new List<TerrainSwap>();
    [SerializeField] List<MeshSwap> meshes=new List<MeshSwap>();
    [SerializeField] List<Renderer> hiddenTrailRenderers=new List<Renderer>();
    [SerializeField] List<Collider> hiddenTrailColliders=new List<Collider>();
    readonly List<Material> materials=new List<Material>();
    AadthiHeroMovement hero;
    Material rock, darkRock, wood, rune;
    bool built, clueOpen, previousBlocked, moonRead, riverRead;
    string clueText;
    float surfaceEntry, surfaceExit;
    bool mapMarked;
    readonly List<GameObject> mapPins=new List<GameObject>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=OnScene;SceneManager.sceneLoaded+=OnScene;}
    static void OnScene(Scene scene,LoadSceneMode mode){if(scene.name=="JungleSanctuary_Temple")Ensure(scene);}
    static void Ensure(Scene scene)
    {
        if(GameObject.Find(RootName))return;
        var root=new GameObject(RootName);SceneManager.MoveGameObjectToScene(root,scene);root.AddComponent<AadthiForestUnderground>();
    }
    void OnEnable(){SceneManager.sceneLoaded-=OnScene;SceneManager.sceneLoaded+=OnScene;}
    void Start(){hero=FindFirstObjectByType<AadthiHeroMovement>();Build();}
    float Height(float x,float z)
    {
        foreach(var t in Terrain.activeTerrains){var p=t.transform.position;var d=t.terrainData;if(!d)continue;
            if(x>=p.x&&x<p.x+d.size.x&&z>=p.z&&z<p.z+d.size.z)return p.y+t.SampleHeight(new Vector3(x,0,z));}
        return 1.15f;
    }
    Material Make(Color color,bool glowing=false)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");var m=new Material(shader);m.color=color;
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.05f);
        if(glowing&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.04f);}
        materials.Add(m);return m;
    }
    void Build()
    {
        if(built)return;built=true;
        surfaceEntry=Height(EntryX,RouteZ);surfaceExit=Height(ExitX,RouteZ);
        rock=Make(new Color(.60f,.57f,.53f),true);darkRock=Make(new Color(.60f,.57f,.51f),true);
        wood=Make(new Color(.20f,.12f,.07f));rune=Make(new Color(.95f,.63f,.24f),true);
        var rockTexture=Resources.Load<Texture2D>("CaveDanger/rock_06") ?? Resources.Load<Texture2D>("ForestCave/ForestSoil");
        var floorTexture=Resources.Load<Texture2D>("CaveDanger/rocky_trail") ?? rockTexture;
        if(rockTexture && rock.HasProperty("_BaseMap"))rock.SetTexture("_BaseMap",rockTexture);
        if(floorTexture && darkRock.HasProperty("_BaseMap"))darkRock.SetTexture("_BaseMap",floorTexture);
        CarveHoles();
        CutHiddenGround();
        HideOldTrailStones();
        AadthiForestTunnelGeometry.Build(transform,surfaceEntry,surfaceExit,rock,darkRock,wood,Height);
        AadthiCaveRidge.Build(transform,rock,Height);
        PlaceMarker(new Vector3(-310f,Height(-310f,29f),29f));
        Physics.SyncTransforms();
    }
    void CarveHoles()
    {
        foreach(var t in Terrain.activeTerrains)
        {
            var d=t.terrainData;var pos=t.transform.position;if(!d)continue;
            bool xover=(pos.x< EntryX+.5f && pos.x+d.size.x>EntryEnd-.5f)||(pos.x<ExitStart+.5f&&pos.x+d.size.x>ExitX-.5f);
            if(!xover||pos.z>=RouteZ+3.15f||pos.z+d.size.z<=RouteZ-3.15f)continue;
            var copy=Instantiate(d);copy.name=d.name+" (underground runtime)";
            int n=copy.holesResolution;var holes=copy.GetHoles(0,0,n,n);
            for(int j=0;j<n;j++)
            {
                float z=pos.z+(j+.5f)*copy.size.z/n;if(z<RouteZ-3.1f||z>RouteZ+3.1f)continue;
                for(int i=0;i<n;i++)
                {
                    float x=pos.x+(i+.5f)*copy.size.x/n;
                    if((x>=EntryEnd-.4f&&x<=EntryX+.4f)||(x>=ExitX-.4f&&x<=ExitStart+.4f))holes[j,i]=false;
                }
            }
            copy.SetHoles(0,0,holes);var col=t.GetComponent<TerrainCollider>();
            swaps.Add(new TerrainSwap{terrain=t,original=d,copy=copy,collider=col});t.terrainData=copy;if(col)col.terrainData=copy;
        }
    }
    struct ClipPoint
    {
        public Vector3 p,n;public Vector2 uv;
        public static ClipPoint Lerp(ClipPoint a,ClipPoint b,float t)=>new ClipPoint{p=Vector3.Lerp(a.p,b.p,t),n=Vector3.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};
    }
    static float Side(ClipPoint p,Transform tr,int edge,float minX,float maxX)
    {
        var w=tr.TransformPoint(p.p);
        switch(edge){case 0:return w.x-minX;case 1:return maxX-w.x;case 2:return w.z-(RouteZ-3.3f);default:return RouteZ+3.3f-w.z;}
    }
    static void AddPolygon(List<ClipPoint> poly,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uvs,List<int> tris)
    {
        if(poly.Count<3)return;int first=vertices.Count;
        foreach(var v in poly){vertices.Add(v.p);normals.Add(v.n);uvs.Add(v.uv);}
        for(int i=1;i+1<poly.Count;i++){tris.Add(first);tris.Add(first+i);tris.Add(first+i+1);}
    }
    static Mesh CutRectangle(Mesh source,Transform tr,float minX,float maxX)
    {
        var p=source.vertices;var n=source.normals;var uv=source.uv;var vertices=new List<Vector3>();var normals=new List<Vector3>();var uvs=new List<Vector2>();
        var all=new List<int>[source.subMeshCount];
        for(int sub=0;sub<all.Length;sub++)
        {
            all[sub]=new List<int>();var triangles=source.GetTriangles(sub);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var inside=new List<ClipPoint>();
                for(int j=0;j<3;j++){int k=triangles[i+j];inside.Add(new ClipPoint{p=p[k],n=n.Length==p.Length?n[k]:Vector3.up,uv=uv.Length==p.Length?uv[k]:Vector2.zero});}
                for(int edge=0;edge<4&&inside.Count>=3;edge++)
                {
                    var next=new List<ClipPoint>();var outside=new List<ClipPoint>();
                    for(int k=0;k<inside.Count;k++)
                    {
                        var a=inside[k];var b=inside[(k+1)%inside.Count];float da=Side(a,tr,edge,minX,maxX),db=Side(b,tr,edge,minX,maxX);
                        if(da>=0)next.Add(a);else outside.Add(a);
                        if((da<0&&db>0)||(da>0&&db<0)){var c=ClipPoint.Lerp(a,b,da/(da-db));next.Add(c);outside.Add(c);}
                        else if(Mathf.Abs(da)<.00001f)outside.Add(a);
                    }
                    AddPolygon(outside,vertices,normals,uvs,all[sub]);inside=next;
                }
            }
        }
        var mesh=new Mesh{name=source.name+" (forest cave opening)",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);mesh.subMeshCount=all.Length;
        for(int i=0;i<all.Length;i++)mesh.SetTriangles(all[i],i);mesh.RecalculateBounds();return mesh;
    }
    void CutHiddenGround()
    {
        // The forest has an extra giant backing plane below the terrain.
        // Clip only the two narrow ramps from a runtime copy.
        foreach(var f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if(f.name!="Surrounding ground - closes exposed underside"||!f.sharedMesh||!f.sharedMesh.isReadable)continue;
            var c=f.GetComponent<MeshCollider>();if(!c)continue;var original=f.sharedMesh;
            var first=CutRectangle(original,f.transform,EntryEnd-.5f,EntryX+.5f);
            var both=CutRectangle(first,f.transform,ExitX-.5f,ExitStart+.5f);Destroy(first);
            meshes.Add(new MeshSwap{filter=f,collider=c,original=original,copy=both});f.sharedMesh=both;c.sharedMesh=both;
        }
    }
    void HideOldTrailStones()
    {
        foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || r.name!="Readable ancient stone path")continue;
            var p=r.bounds.center;
            bool opening=(p.x>=EntryEnd-.5f&&p.x<=EntryX+.5f)||(p.x>=ExitX-.5f&&p.x<=ExitStart+.5f);
            if(!opening||Mathf.Abs(p.z-RouteZ)>3.3f)continue;
            hiddenTrailRenderers.Add(r);r.enabled=false;
            foreach(var c in r.GetComponents<Collider>())if(c.enabled){hiddenTrailColliders.Add(c);c.enabled=false;}
        }
    }
    GameObject Cube(string name,Vector3 pos,Vector3 size,Material material,bool solid=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform,false);go.transform.position=pos;go.transform.localScale=size;
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;
        if(material==rock||material==darkRock)
        {
            var block=new MaterialPropertyBlock();
            float u=Mathf.Max(size.x,size.z)*.32f,v=(size.y<1f?Mathf.Min(size.x,size.z):size.y)*.32f;
            block.SetVector("_BaseMap_ST",new Vector4(Mathf.Max(1f,u),Mathf.Max(1f,v),0,0));renderer.SetPropertyBlock(block);
        }
        if(!solid)Destroy(go.GetComponent<Collider>());return go;
    }
    void Label(string text,Vector3 pos,Quaternion rotation,float size)
    {
        var o=new GameObject("Cave inscription "+text);o.transform.SetParent(transform,false);o.transform.position=pos;o.transform.rotation=rotation;
        var t=o.AddComponent<TextMesh>();t.text=text;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.fontSize=40;t.characterSize=size;t.color=new Color(1f,.76f,.40f);
    }
    void PlaceMarker(Vector3 p)
    {
        var post=Cube("Forest cave waymarker",p+Vector3.up*1.25f,new Vector3(.16f,2.5f,.16f),wood,false);
        var sign=Cube("Trail points towards underground entrance",p+new Vector3(0,2.1f,0),new Vector3(2.0f,.5f,.2f),wood,false);
        Label("CAVE",p+new Vector3(0,2.1f,-.12f),Quaternion.identity,.04f);
    }
    void EnsureMapMarker()
    {
        var map=FindFirstObjectByType<AadthiMapController>();if(!map)return;
        int ready=0;
        foreach(var viewport in new[]{map.minimap,map.paperMap})
        {
            if(!viewport||!viewport.data||viewport.landmarkPins==null||viewport.landmarkPositions==null)continue;
            var existing=viewport.transform.Find("Underground entrance U");if(existing){ready++;continue;}
            RectTransform template=null;
            foreach(var pin in viewport.landmarkPins)if(pin&&pin.name=="Landmark trailhead"){template=pin;break;}
            if(!template)continue;
            var clone=Instantiate(template.gameObject,viewport.transform,false);clone.name="Underground entrance U";clone.SetActive(true);
            var key=clone.transform.Find("Key");var keyText=key?key.GetComponent<TMP_Text>():null;if(keyText)keyText.text="U";
            var detail=clone.transform.Find("Detail label");var detailText=detail?detail.GetComponent<TMP_Text>():null;if(detailText)detailText.text="UNDERGROUND ENTRANCE";
            var pins=new List<RectTransform>(viewport.landmarkPins);pins.Add((RectTransform)clone.transform);viewport.landmarkPins=pins.ToArray();
            var positions=new List<Vector2>(viewport.landmarkPositions);positions.Add(viewport.data.WorldToUV(new Vector3(EntryX,0,RouteZ)));viewport.landmarkPositions=positions.ToArray();
            if(detailText){var labels=new List<TMP_Text>(viewport.landmarkLabels??new TMP_Text[0]);labels.Add(detailText);viewport.landmarkLabels=labels.ToArray();}
            mapPins.Add(clone);ready++;
        }
        mapMarked=ready==2;
    }
    void Update()
    {
        if(!mapMarked)EnsureMapMarker();
    }
    void OnDestroy()
    {
        foreach(var r in hiddenTrailRenderers)if(r)r.enabled=true;
        foreach(var c in hiddenTrailColliders)if(c)c.enabled=true;
        if(clueOpen&&hero)hero.UiInputBlocked=previousBlocked;
        foreach(var s in swaps)if(s.terrain&&s.terrain.terrainData==s.copy){s.terrain.terrainData=s.original;if(s.collider)s.collider.terrainData=s.original;}
        foreach(var s in swaps)if(s.copy)Destroy(s.copy);
        foreach(var m in meshes)if(m.filter&&m.filter.sharedMesh==m.copy){m.filter.sharedMesh=m.original;if(m.collider)m.collider.sharedMesh=m.original;}
        foreach(var m in meshes)if(m.copy)Destroy(m.copy);
        foreach(var m in materials)if(m)Destroy(m);
        foreach(var pin in mapPins)if(pin)Destroy(pin);
    }
}
