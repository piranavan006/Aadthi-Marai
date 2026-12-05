using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// The northeast marked path crosses a deep opening in the temple floor.
public sealed class AadthiTempleChasm : MonoBehaviour
{
    const float MinX = -355f, MaxX = -90f, MinZ = 397f, MaxZ = 610f;
    const float Rim = .37f, Bottom = -18f, FailsafeDeathHeight = Bottom - 3f;
    const string RootName = "AADTHI - Northeast temple chasm";
    AadthiHeroMovement hero;
    JungleHealth health;
    MeshCollider ravineFloorCollider;
    float previousFallY, stalledFallTime;
    bool trackingFall;
    Material fractureMaterial;
    Mesh fractureMesh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == RootName) return;
        var go = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<AadthiTempleChasm>();
    }

    void Start()
    {
        hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (hero) health = hero.GetComponent<JungleHealth>();
        foreach (var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!filter.gameObject.activeInHierarchy || !filter.sharedMesh) continue;
            string n = filter.name;
            if (n != "TempleClearingGround" && n != "Additional jungle ground patch" &&
                n != "Surrounding ground - closes exposed underside") continue;
            var renderer = filter.GetComponent<Renderer>();
            if (!renderer || !renderer.bounds.Intersects(new Bounds(new Vector3((MinX+MaxX)*.5f, 0, (MinZ+MaxZ)*.5f),
                    new Vector3(MaxX-MinX, 20, MaxZ-MinZ)))) continue;
            var oldMesh = filter.sharedMesh;
            if (!oldMesh.isReadable) { Debug.LogError("Temple chasm ground mesh is not readable: " + n); continue; }
            var cutMesh = CutOpening(oldMesh, filter.transform);
            filter.sharedMesh = cutMesh;
            var meshCollider = filter.GetComponent<MeshCollider>();
            if (meshCollider) meshCollider.sharedMesh = cutMesh;
            else
            {
                var box = filter.GetComponent<BoxCollider>();
                if (box) { box.enabled = false; var replacement = filter.gameObject.AddComponent<MeshCollider>(); replacement.sharedMesh = cutMesh; }
            }
        }
        CutRoomMoatFloors();
        BuildWalls();
        Physics.SyncTransforms();
    }

    void Update()
    {
        if (!hero || !health || health.IsDefeated || hero.IsDead) return;
        Vector3 p = hero.transform.position;
        if (p.x < MinX || p.x > MaxX || p.z < MinZ || p.z > MaxZ || p.y >= Rim-2.5f)
        { trackingFall=false;stalledFallTime=0f;return; }

        // The visible bottom is uneven. Wait for the hero's feet to reach the
        // actual rock floor instead of stopping the fall at a fixed height.
        var motor = hero.GetComponent<CharacterController>();
        float feetY = motor && motor.enabled ? motor.bounds.min.y : p.y;
        var floorProbe = new Vector3(p.x, feetY + .5f, p.z);
        bool reachedFloor = p.y < -9f && motor && motor.enabled && motor.isGrounded && ravineFloorCollider &&
            ravineFloorCollider.Raycast(new Ray(floorProbe, Vector3.down), out var hit, 1.5f) &&
            feetY <= hit.point.y + Mathf.Max(.12f, motor.skinWidth + .05f);
        // A fallen hero can land on older geometry or catch on a pillar before
        // reaching the generated ravine floor. Do not leave them hanging there.
        if(!trackingFall){trackingFall=true;previousFallY=p.y;stalledFallTime=0f;}
        if(Time.deltaTime>0f) {
            if(p.y < previousFallY-.015f)stalledFallTime=0f;
            else stalledFallTime+=Time.deltaTime;
            previousFallY=p.y;
        }
        bool landedOnOtherSurface=motor && motor.enabled && motor.isGrounded;
        if (reachedFloor || landedOnOtherSurface || stalledFallTime>.65f || p.y < FailsafeDeathHeight)
            health.DamageImpact(health.maximumHealth + 1f);
    }

    struct Point
    {
        public Vector3 position, normal;
        public Vector2 uv;
        public static Point Lerp(Point a, Point b, float t)
        {
            return new Point { position = Vector3.Lerp(a.position,b.position,t),
                normal = Vector3.Lerp(a.normal,b.normal,t).normalized, uv = Vector2.Lerp(a.uv,b.uv,t) };
        }
    }

    // Remove only the old, low floor surfaces around the chamber. The
    // chamber's own floor and the narrow front approach are separate objects.
    void CutRoomMoatFloors()
    {
        var region=new Bounds(new Vector3(-103.5f,1f,515.5f),new Vector3(30f,8f,26f));
        foreach(var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if(!filter.gameObject.activeInHierarchy || !filter.sharedMesh || !filter.sharedMesh.isReadable)continue;
            if(filter.name!="Low ruined assembly hall • replaces surplus tower" && filter.name!="Outer temple stone courtyard")continue;
            var renderer=filter.GetComponent<Renderer>();if(!renderer || !renderer.bounds.Intersects(region))continue;
            var original=filter.sharedMesh;var positions=original.vertices;var normals=original.normals;var uvs=original.uv;
            var vertices=new List<Vector3>();var normalOut=new List<Vector3>();var uvOut=new List<Vector2>();
            var indices=new List<int>[original.subMeshCount];
            for(int sub=0;sub<indices.Length;sub++)
            {
                indices[sub]=new List<int>();var triangles=original.GetTriangles(sub);
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var polygon=new List<Point>(3);bool low=true;
                    for(int j=0;j<3;j++) {int k=triangles[i+j];var p=positions[k];
                        if(filter.transform.TransformPoint(p).y>2.05f)low=false;
                        polygon.Add(new Point {position=p,normal=normals.Length==positions.Length?normals[k]:Vector3.up,uv=uvs.Length==positions.Length?uvs[k]:Vector2.zero});}
                    if(!low){Emit(polygon,vertices,normalOut,uvOut,indices[sub]);continue;}
                    for(int edge=0;edge<4 && polygon.Count>=3;edge++) {
                        SplitRoom(polygon,filter.transform,edge,out var keep,out var outside);
                        Emit(outside,vertices,normalOut,uvOut,indices[sub]);polygon=keep;
                    }
                }
            }
            var mesh=new Mesh {name=original.name+" (clue chamber moat)",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(normalOut);mesh.SetUVs(0,uvOut);mesh.subMeshCount=indices.Length;
            for(int sub=0;sub<indices.Length;sub++)mesh.SetTriangles(indices[sub],sub);mesh.RecalculateBounds();
            filter.sharedMesh=mesh;
            var existing=filter.GetComponent<MeshCollider>();
            if(existing)existing.sharedMesh=mesh;
            else {var box=filter.GetComponent<BoxCollider>();if(box){box.enabled=false;filter.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;}}
        }
    }
    static float RoomSide(Point p,Transform tr,int edge)
    {
        var w=tr.TransformPoint(p.position);
        switch(edge){case 0:return w.x+118.5f;case 1:return -88.5f-w.x;case 2:return w.z-502.5f;default:return 528.5f-w.z;}
    }
    static void SplitRoom(List<Point> polygon,Transform tr,int edge,out List<Point> inside,out List<Point> outside)
    {
        inside=new List<Point>();outside=new List<Point>();
        for(int i=0;i<polygon.Count;i++) {Point a=polygon[i],b=polygon[(i+1)%polygon.Count];
            float da=RoomSide(a,tr,edge),db=RoomSide(b,tr,edge);
            if(da>=0)inside.Add(a);else outside.Add(a);
            if((da<0&&db>0)||(da>0&&db<0)){Point cross=Point.Lerp(a,b,da/(da-db));inside.Add(cross);outside.Add(cross);}
            else if(Mathf.Abs(da)<.00001f)outside.Add(a);
        }
    }

    // Split each triangle at the four world-space edges; retain everything
    // outside the opening, including all remaining submeshes and UVs.
    static Mesh CutOpening(Mesh source, Transform tr)
    {
        var positions = source.vertices; var normals = source.normals; var uv = source.uv;
        var vertices = new List<Vector3>(); var normalOut = new List<Vector3>(); var uvOut = new List<Vector2>();
        var indices = new List<int>[source.subMeshCount];
        for (int sub = 0; sub < source.subMeshCount; sub++)
        {
            indices[sub] = new List<int>();
            var triangles = source.GetTriangles(sub);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var inside = new List<Point>(3);
                for (int j = 0; j < 3; j++)
                {
                    int k = triangles[i+j];
                    inside.Add(new Point { position = positions[k], normal = normals.Length == positions.Length ? normals[k] : Vector3.up,
                        uv = uv.Length == positions.Length ? uv[k] : Vector2.zero });
                }
                for (int edge = 0; edge < 4 && inside.Count >= 3; edge++)
                {
                    Split(inside, tr, edge, out var keep, out var outside);
                    Emit(outside, vertices, normalOut, uvOut, indices[sub]);
                    inside = keep;
                }
            }
        }
        var result = new Mesh { name = source.name + " (temple chasm opening)", indexFormat = IndexFormat.UInt32 };
        result.SetVertices(vertices); result.SetNormals(normalOut); result.SetUVs(0,uvOut);
        result.subMeshCount = indices.Length;
        for (int i = 0; i < indices.Length; i++) result.SetTriangles(indices[i],i);
        result.RecalculateBounds();
        return result;
    }

    static float Side(Point p, Transform tr, int edge)
    {
        var w = tr.TransformPoint(p.position);
        switch(edge) { case 0:return w.x-MinX; case 1:return MaxX-w.x; case 2:return w.z-MinZ; default:return MaxZ-w.z; }
    }
    static void Split(List<Point> polygon, Transform tr, int edge, out List<Point> inside, out List<Point> outside)
    {
        inside = new List<Point>(); outside = new List<Point>();
        for (int i = 0; i < polygon.Count; i++)
        {
            Point a = polygon[i], b = polygon[(i+1)%polygon.Count];
            float da = Side(a,tr,edge), db = Side(b,tr,edge);
            if (da >= 0) inside.Add(a); else outside.Add(a);
            if ((da < 0 && db > 0) || (da > 0 && db < 0))
            {
                Point cross = Point.Lerp(a,b,da/(da-db));
                inside.Add(cross); outside.Add(cross);
            }
            else if (Mathf.Abs(da) < .00001f) outside.Add(a);
        }
    }
    static void Emit(List<Point> polygon, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv, List<int> indices)
    {
        if (polygon.Count < 3) return;
        int first = vertices.Count;
        foreach (var p in polygon) { vertices.Add(p.position); normals.Add(p.normal); uv.Add(p.uv); }
        for (int i = 1; i+1 < polygon.Count; i++) { indices.Add(first); indices.Add(first+i); indices.Add(first+i+1); }
    }

    void BuildWalls()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) return;
        var rock = new Material(shader) { name = "Temple ravine weathered rock", color = new Color(.36f, .34f, .30f) };
        var source = System.Array.Find(Resources.FindObjectsOfTypeAll<Material>(), m => m && m.name == "MountainGranite");
        if (source && source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap") && rock.HasProperty("_BaseMap"))
            rock.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
        if (rock.HasProperty("_Smoothness")) rock.SetFloat("_Smoothness", .03f);
        // A faint ambient lift keeps the distant rock visible under the temple roof.
        if (rock.HasProperty("_EmissionColor")) { rock.EnableKeyword("_EMISSION"); rock.SetColor("_EmissionColor", new Color(.055f,.05f,.043f)); }
        BuildRockFloor(rock);
        Wall(new Vector3(MinX,Rim,MinZ),new Vector3(MaxX,Rim,MinZ),rock);
        Wall(new Vector3(MaxX,Rim,MinZ),new Vector3(MaxX,Rim,MaxZ),rock);
        Wall(new Vector3(MaxX,Rim,MaxZ),new Vector3(MinX,Rim,MaxZ),rock);
        Wall(new Vector3(MinX,Rim,MaxZ),new Vector3(MinX,Rim,MinZ),rock);
        BuildBridgeSupports(rock);
        SupportOtherRoutesAndTrees(rock);
        BuildTempleBridgeJumpGap();
        BuildBrokenRock(rock);
        BuildDangerSpikes(rock);
        BuildBrokenClueCauseway(rock);
    }

    void BuildRockFloor(Material material)
    {
        var go = new GameObject("Deep uneven ravine floor", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform,false);
        const int nx=96, nz=80;
        var v=new List<Vector3>((nx+1)*(nz+1)); var uv=new List<Vector2>(v.Capacity); var tri=new List<int>(nx*nz*6);
        for(int z=0;z<=nz;z++) for(int x=0;x<=nx;x++) {
            float wx=Mathf.Lerp(MinX,MaxX,x/(float)nx), wz=Mathf.Lerp(MinZ,MaxZ,z/(float)nz);
            float height=Bottom+1.2f+Mathf.PerlinNoise(wx*.045f+19f,wz*.045f+32f)*2.5f+Mathf.PerlinNoise(wx*.12f+7f,wz*.12f+11f)*.55f;
            v.Add(new Vector3(wx,height,wz));uv.Add(new Vector2((wx-MinX)/12f,(wz-MinZ)/12f));
        }
        for(int z=0;z<nz;z++)for(int x=0;x<nx;x++) {int i=z*(nx+1)+x;tri.AddRange(new[]{i,i+nx+1,i+1,i+1,i+nx+1,i+nx+2});}
        var mesh=new Mesh {name="Uneven temple ravine floor"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
        go.GetComponent<MeshFilter>().sharedMesh=mesh;ravineFloorCollider=go.AddComponent<MeshCollider>();ravineFloorCollider.sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    void Wall(Vector3 a, Vector3 b, Material material)
    {
        var go = new GameObject("Jagged ravine rock face",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(transform,false);
        int across=Mathf.CeilToInt(Vector3.Distance(a,b)/3f);const int down=10;
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>();
        var outward=Vector3.Cross((b-a).normalized,Vector3.up);
        for(int y=0;y<=down;y++) for(int x=0;x<=across;x++)
        {
            float u=x/(float)across, d=y/(float)down;
            var p=Vector3.Lerp(a,b,u); p.y=Mathf.Lerp(Rim,Bottom,d);
            float rough=(Mathf.PerlinNoise(x*.37f+3f,y*.56f+11f)-.5f)*2.1f;
            p+=outward*(d*(.6f+rough));
            v.Add(p); uv.Add(new Vector2(u*Vector3.Distance(a,b)/10f,d*3f));
        }
        for(int y=0;y<down;y++)for(int x=0;x<across;x++)
        { int i=y*(across+1)+x; triangles.AddRange(new[]{i,i+across+1,i+1,i+1,i+across+1,i+across+2}); }
        var mesh=new Mesh { name="Jagged ravine rock" }; mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals();
        go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    void BuildBridgeSupports(Material rock)
    {
        var route=GameObject.Find("Continuous temple floors and northeast clue route");
        if(!route)return;
        Material stone=null;
        foreach(Transform child in route.transform)
            if(child.name=="Northeast processional path flagstone") {var r=child.GetComponent<Renderer>();if(r&&r.sharedMaterial){stone=r.sharedMaterial;break;}}
        if(!stone)stone=rock;
        Vector3 previous=new Vector3(float.PositiveInfinity,0,0);
        foreach(Transform slab in route.transform)
        {
            if(slab.name!="Northeast processional path flagstone")continue;
            Vector3 p=slab.position;
            if(p.x<MinX+1||p.x>MaxX-1||p.z<MinZ+1||p.z>MaxZ-1)continue;
            // This historical route was hidden when the flat ground was used;
            // reactivate its walkable slabs now that they span a real opening.
            slab.gameObject.SetActive(true);
            if(!float.IsInfinity(previous.x)&&Vector3.Distance(p,previous)<7.2f)continue;
            previous=p;
            float top=p.y-.09f, bottom=Bottom+1f;
            if(top<=bottom)continue;
            Box("Ravine bridge stone pier",new Vector3(p.x,(top+bottom)*.5f,p.z),new Vector3(.95f,top-bottom,.95f),stone,slab.rotation);
            Box("Ravine bridge pier cap",new Vector3(p.x,top-.10f,p.z),new Vector3(1.45f,.20f,1.45f),stone,slab.rotation);
            Box("Ravine bridge pier footing",new Vector3(p.x,bottom+.3f,p.z),new Vector3(1.75f,.6f,1.75f),rock,slab.rotation);
        }
    }

    void BuildBrokenRock(Material rock)
    {
        var random=new System.Random(20479);
        for(int i=0;i<75;i++) {
            float x=Mathf.Lerp(MinX+4,MaxX-4,(float)random.NextDouble()),z=Mathf.Lerp(MinZ+4,MaxZ-4,(float)random.NextDouble());
            float width=1.2f+(float)random.NextDouble()*3.2f, height=1.5f+(float)random.NextDouble()*4.2f;
            Box("Broken rock at ravine bottom",new Vector3(x,Bottom+height*.5f+2.4f,z),new Vector3(width,height,width*.8f),rock,Quaternion.Euler((float)random.NextDouble()*12f,(float)random.NextDouble()*180f,(float)random.NextDouble()*10f));
        }
    }

    bool OverOpening(Vector3 p) { return p.x > MinX + 1f && p.x < MaxX - 1f && p.z > MinZ + 1f && p.z < MaxZ - 1f; }

    void BuildTempleBridgeJumpGap()
    {
        if(transform.Find("Temple bridge broken landing east"))return;
        var slabs=new List<MeshRenderer>();
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r || !r.gameObject.activeInHierarchy || r.name!="Black marked route continuous worn paving")continue;
            Vector3 p=r.bounds.center;
            if(p.x>-193.1f && p.x<-188f && p.z>423f && p.z<428f && p.y>0f && p.y<1f)slabs.Add(r);
        }
        if(slabs.Count!=4 || !slabs[0].sharedMaterial)return;
        var stone=slabs[0].sharedMaterial;
        foreach(var slab in slabs)slab.gameObject.SetActive(false);
        // Replace overlapping slabs and colliders with two uneven stone edges.
        // The 2.6 m opening remains clear across the full width of the route.
        BuildGapLanding("Temple bridge broken landing east",-189.4f,-185.6f,425.35f,426.0f,stone);
        BuildGapLanding("Temple bridge broken landing west",-192f,-195.2f,425.35f,424.65f,stone);
        foreach(Transform child in transform)
        {
            if(child.name!="Additional causeway stone support" && child.name!="Additional causeway support footing")continue;
            Vector3 p=child.position;
            if(p.x>-192.1f && p.x<-189.3f && p.z>423f && p.z<428f)child.gameObject.SetActive(false);
        }
        Physics.SyncTransforms();
    }

    void BuildGapLanding(string name,float edgeX,float outerX,float edgeZ,float outerZ,Material stone)
    {
        const float half=1.2f, top=.51f, bottom=.32f;
        float side=Mathf.Sign(outerX-edgeX);
        var polygon=new List<Vector3>{
            new Vector3(edgeX,top,edgeZ-half),new Vector3(outerX,top,outerZ-half),
            new Vector3(outerX,top,outerZ+half),new Vector3(edgeX,top,edgeZ+half),
            new Vector3(edgeX+side*.16f,top,edgeZ+.60f),new Vector3(edgeX+side*.04f,top,edgeZ),
            new Vector3(edgeX+side*.20f,top,edgeZ-.60f)};
        Vector3 centre=new Vector3(Mathf.Lerp(edgeX,outerX,.52f),top,Mathf.Lerp(edgeZ,outerZ,.52f));
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        for(int i=0;i<polygon.Count;i++)
        {
            Vector3 a=polygon[i],b=polygon[(i+1)%polygon.Count];
            AddLandingTriangle(vertices,uv,indices,centre,a,b,Vector3.up);
            Vector3 lowA=new Vector3(a.x,bottom,a.z),lowB=new Vector3(b.x,bottom,b.z),lowCentre=new Vector3(centre.x,bottom,centre.z);
            AddLandingTriangle(vertices,uv,indices,lowCentre,lowA,lowB,Vector3.down);
            Vector3 outward=(a+b)*.5f-centre;outward.y=0f;
            AddLandingTriangle(vertices,uv,indices,a,lowA,b,outward);
            AddLandingTriangle(vertices,uv,indices,b,lowA,lowB,outward);
        }
        var mesh=new Mesh{name=name+" jagged masonry"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(transform,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=stone;go.GetComponent<MeshCollider>().sharedMesh=mesh;
    }

    void AddLandingTriangle(List<Vector3> vertices,List<Vector2> uv,List<int> indices,Vector3 a,Vector3 b,Vector3 c,Vector3 facing)
    {
        if(Vector3.Dot(Vector3.Cross(b-a,c-a),facing)<0f){var tmp=b;b=c;c=tmp;}
        int i=vertices.Count;
        foreach(var p in new[]{a,b,c}){vertices.Add(transform.InverseTransformPoint(p));uv.Add(new Vector2(p.x*.35f,p.z*.35f));}
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
    }

    void SupportOtherRoutesAndTrees(Material rock)
    {
        var occupied = new HashSet<Vector2Int>();
        foreach (Transform child in transform)
            if (child.name == "Ravine bridge stone pier")
                occupied.Add(new Vector2Int(Mathf.RoundToInt(child.position.x / 5f), Mathf.RoundToInt(child.position.z / 5f)));
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            string n = r.name;
            if (n != "Black marked route continuous worn paving" && n != "Connecting stone processional causeway" && n != "Annex processional flagstone") continue;
            var b = r.bounds; var p = b.center;
            if (!OverOpening(p) || b.min.y > 4f || b.min.y < -.5f) continue;
            // Some visible route meshes were authored without a collider. Give
            // those exact meshes a walkable surface, without filling the gaps.
            var filter=r.GetComponent<MeshFilter>();
            if(filter && filter.sharedMesh && filter.sharedMesh.isReadable && !r.GetComponent<Collider>())
            { var surface=r.gameObject.AddComponent<MeshCollider>();surface.sharedMesh=filter.sharedMesh; }
            var key = new Vector2Int(Mathf.RoundToInt(p.x / 5f), Mathf.RoundToInt(p.z / 5f));
            if (!occupied.Add(key)) continue;
            float baseY = Bottom + 2f, top = b.min.y;
            if (top <= baseY) continue;
            float width = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * .75f, .65f, 1.5f);
            Box("Additional causeway stone support", new Vector3(p.x, (top + baseY) * .5f, p.z), new Vector3(width, top - baseY, width), r.sharedMaterial ? r.sharedMaterial : rock, Quaternion.identity);
            Box("Additional causeway support footing", new Vector3(p.x, baseY + .25f, p.z), new Vector3(width * 1.5f, .5f, width * 1.5f), rock, Quaternion.identity);
        }
        // Retain trees as landmarks, but root each suspended trunk in a visible rock island.
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.name != "Scanned tropical canopy tree" && r.name != "Additional scanned perimeter tree") continue;
            var p = r.transform.position;
            if (!OverOpening(p) || p.y < -.5f || p.y > 3f) continue;
            var key = new Vector2Int(Mathf.RoundToInt(p.x / 5f), Mathf.RoundToInt(p.z / 5f));
            if (!occupied.Add(key)) continue;
            float baseY = Bottom + 2f, top = p.y - .05f;
            Box("Rock island beneath tree", new Vector3(p.x, (top + baseY) * .5f, p.z), new Vector3(4.2f, top - baseY, 4.2f), rock, Quaternion.Euler(0, 19f, 0));
            Box("Tree root shelf", new Vector3(p.x, top - .18f, p.z), new Vector3(5.5f, .35f, 5.2f), rock, Quaternion.Euler(0, 19f, 0), true);
        }
    }

    void BuildDangerSpikes(Material rock)
    {
        var imported = Resources.Load<GameObject>("CaveDanger/cave_stalag1");
        var importedFilter = imported ? imported.GetComponentInChildren<MeshFilter>() : null;
        var importedMesh = importedFilter ? importedFilter.sharedMesh : null;
        var vertices = new [] { new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(.5f,0,.5f), new Vector3(-.5f,0,.5f), new Vector3(0,1,0) };
        var mesh = new Mesh { name = "Broken pointed ravine rock" };
        mesh.vertices = vertices; mesh.triangles = new [] {0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,2, 0,2,3}; mesh.RecalculateNormals();
        var random = new System.Random(6521);
        for (int i=0;i<90;i++)
        {
            float x=Mathf.Lerp(MinX+4,MaxX-4,(float)random.NextDouble());
            float z=Mathf.Lerp(MinZ+4,MaxZ-4,(float)random.NextDouble());
            var g=new GameObject("Sharp fallen rock",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(transform,false);
            g.transform.position=new Vector3(x,Bottom+2f,z);
            g.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*180f,(float)random.NextDouble()*12f-6f);
            var chosen = importedMesh ? importedMesh : mesh;
            var size = chosen.bounds.size;
            float width=1.2f+(float)random.NextDouble()*1.8f,height=2f+(float)random.NextDouble()*4f,depth=1.2f+(float)random.NextDouble()*1.8f;
            g.transform.localScale=new Vector3(width/Mathf.Max(.01f,size.x),height/Mathf.Max(.01f,size.y),depth/Mathf.Max(.01f,size.z));
            g.transform.position += Vector3.up * (-chosen.bounds.min.y * g.transform.localScale.y);
            g.GetComponent<MeshFilter>().sharedMesh=chosen;g.GetComponent<MeshRenderer>().sharedMaterial=rock;
        }
    }

    void BuildBrokenClueCauseway(Material rock)
    {
        // Draw irregular dark fissures on the existing marked bridge. These are
        // visual only: preserve the tested path and its collision geometry.
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (!shader) return;
        fractureMaterial = new Material(shader) { name = "Dark cracks in ancient stone", color = new Color(.055f,.045f,.035f) };
        if (fractureMaterial.HasProperty("_Smoothness")) fractureMaterial.SetFloat("_Smoothness", .02f);
        var vertices = new List<Vector3>(); var indices = new List<int>();
        var pieces = new List<Renderer>();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r || !r.gameObject.activeInHierarchy || r.name != "Black marked route continuous worn paving") continue;
            Vector3 p=r.bounds.center;
            if (p.x < -170f || p.x > -113f || p.z < 480f || p.z > 518f) continue;
            pieces.Add(r);
        }
        pieces.Sort((a,b) => { int c=a.bounds.center.z.CompareTo(b.bounds.center.z); return c!=0 ? c : a.bounds.center.x.CompareTo(b.bounds.center.x); });
        var debrisAsset=Resources.Load<GameObject>("CaveDanger/cave_stalag1");
        var filter=debrisAsset ? debrisAsset.GetComponentInChildren<MeshFilter>() : null;
        var debrisMesh=filter ? filter.sharedMesh : null;
        for(int i=0;i<pieces.Count;i++)
        {
            var bounds=pieces[i].bounds; var centre=bounds.center;
            bool alongX=bounds.size.x>bounds.size.z;
            Vector3 across=alongX ? Vector3.right : Vector3.forward;
            Vector3 forward=alongX ? Vector3.forward : Vector3.right;
            float half=Mathf.Min(alongX ? bounds.extents.x : bounds.extents.z,1.0f);
            if (i%3==0)
            {
                Vector3 start=centre-across*half*.78f;
                start.y=bounds.max.y+.018f;
                Vector3 middle=centre+forward*.09f;middle.y=start.y;
                Vector3 end=centre+across*half*.72f-forward*.05f;end.y=start.y;
                AddCrack(vertices,indices,start,middle,.028f);
                AddCrack(vertices,indices,middle,end,.021f);
                AddCrack(vertices,indices,middle,middle+across*.25f+forward*.13f,.012f);
            }
            if (debrisMesh && i%5==0)
            {
                int side=(i/5)%2==0?1:-1;
                var fragment=new GameObject("Broken stone hanging from clue causeway",typeof(MeshFilter),typeof(MeshRenderer));
                fragment.transform.SetParent(transform,false);
                fragment.transform.position=centre+across*(side*(half+.10f))+Vector3.down*.27f;
                fragment.transform.rotation=Quaternion.Euler(0,i*37f,side*82f);
                fragment.transform.localScale=new Vector3(.19f,.22f,.19f);
                fragment.GetComponent<MeshFilter>().sharedMesh=debrisMesh;
                var renderer=fragment.GetComponent<MeshRenderer>();renderer.sharedMaterial=rock;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        if(vertices.Count==0)return;
        fractureMesh=new Mesh { name="Clue causeway fractured surface" };
        fractureMesh.SetVertices(vertices);fractureMesh.SetTriangles(indices,0);fractureMesh.RecalculateNormals();fractureMesh.RecalculateBounds();
        var cracks=new GameObject("Clue causeway fissures",typeof(MeshFilter),typeof(MeshRenderer));
        cracks.transform.SetParent(transform,false);cracks.GetComponent<MeshFilter>().sharedMesh=fractureMesh;
        var crackRenderer=cracks.GetComponent<MeshRenderer>();crackRenderer.sharedMaterial=fractureMaterial;crackRenderer.shadowCastingMode=ShadowCastingMode.Off;
    }
    static void AddCrack(List<Vector3> vertices,List<int> indices,Vector3 a,Vector3 b,float width)
    {
        Vector3 side=Vector3.Cross(Vector3.up,(b-a).normalized)*width;
        int n=vertices.Count;
        vertices.Add(a-side);vertices.Add(a+side);vertices.Add(b-side);vertices.Add(b+side);
        indices.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});
    }
    void OnDestroy() { if(fractureMaterial)Destroy(fractureMaterial);if(fractureMesh)Destroy(fractureMesh); }

    void Box(string label,Vector3 position,Vector3 size,Material material,Quaternion rotation,bool solid=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(transform,false);
        go.transform.SetPositionAndRotation(position,rotation);go.transform.localScale=size;
        var collider=go.GetComponent<Collider>();if(collider && !solid)Destroy(collider);
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
}
