using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The visible columns are part of a single batched temple mesh. Extract only
// the small column regions inside the clue chamber, preserving the rest of the
// temple and reusing its original materials. Everything is runtime-only.
public sealed class AadthiClueCollapse : MonoBehaviour
{
    sealed class Fragment
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        public readonly List<Vector3> normals=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public List<int>[] triangles;
        public Vector3 pivot;
        public Transform transform;
        public Mesh mesh;
        public Collider settledCollider;
        public int column, section;
    }
    readonly List<Fragment> fragments=new List<Fragment>();
    sealed class Sconce { public Transform root; public Vector3 origin; public int column; public bool portable; }
    readonly List<Sconce> sconces=new List<Sconce>();
    sealed class RoomPiece { public Transform root; public Vector3 start, end; public Quaternion endRotation; public float begins, duration; public Collider settledCollider; }
    sealed class RoomPiece { public Transform root; public Vector3 start, end; public Quaternion endRotation; public float begins, duration; }
    readonly List<RoomPiece> roomPieces=new List<RoomPiece>();
    readonly List<Transform> supports=new List<Transform>();
    readonly List<Vector3> supportPositions=new List<Vector3>();
    Renderer ceilingRenderer; Collider ceilingCollider;
    bool ceilingWasEnabled, ceilingColliderWasEnabled, roomBroken;
    AadthiPortableTorch portableTorch;
    MeshFilter sourceFilter;
    MeshCollider sourceCollider;
    Mesh originalMesh, cutMesh;
    bool swapped;
    readonly List<Collider> waitingForClearance=new List<Collider>();
    static readonly float[] ColumnsX={-109f,-105.5f,-102f,-98.5f,-95f};

    public void Begin()
    {
        BuildRoomDebris();
        foreach(var collider in Physics.OverlapSphere(new Vector3(-109.5f,2.42f,508.4f),.8f,~0,QueryTriggerInteraction.Ignore))
        {
            if(collider.name!="Low ruined assembly hall • replaces surplus tower")continue;
            var filter=collider.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable)continue;
            sourceFilter=filter;sourceCollider=collider as MeshCollider;break;
        }
        if(!sourceFilter)return;
        originalMesh=sourceFilter.sharedMesh;
        var renderer=sourceFilter.GetComponent<Renderer>();
        if(!renderer)return;
        int subCount=originalMesh.subMeshCount;
        for(int i=0;i<20;i++)
        {
            int column=i/2,section=i%2;
            var part=new Fragment {column=column,section=section,pivot=new Vector3(ColumnsX[column%5],section==0?2.15f:4.25f,column<5?509.4f:523.7f),triangles=new List<int>[subCount]};
            for(int sub=0;sub<subCount;sub++)part.triangles[sub]=new List<int>();
            fragments.Add(part);
        }
        var positions=originalMesh.vertices;var sourceNormals=originalMesh.normals;var sourceUv=originalMesh.uv;
        Matrix4x4 normalMatrix=sourceFilter.transform.localToWorldMatrix.inverse.transpose;
        cutMesh=Instantiate(originalMesh);cutMesh.name="Clue chamber after pillar collapse";
        for(int sub=0;sub<subCount;sub++)
        {
            int[] triangles=originalMesh.GetTriangles(sub);
            var keep=new List<int>(triangles.Length);
            for(int i=0;i<triangles.Length;i+=3)
            {
                int ia=triangles[i],ib=triangles[i+1],ic=triangles[i+2];
                Vector3 centre=sourceFilter.transform.TransformPoint((positions[ia]+positions[ib]+positions[ic])/3f);
                int column=ColumnAt(centre);
                if(column>=0)
                {
                    Vector3 a=sourceFilter.transform.TransformPoint(positions[ia]),b=sourceFilter.transform.TransformPoint(positions[ib]),c=sourceFilter.transform.TransformPoint(positions[ic]);
                    // The shaft has long vertical triangles. Accept those only
                    // when all three vertices remain inside this pillar's footprint.
                    if(InFootprint(a,column) && InFootprint(b,column) && InFootprint(c,column))
                    {
                        int section=centre.y<4.25f?0:1;
                        var part=fragments[column*2+section];
                        AddVertex(part,sub,ia,a,sourceNormals,sourceUv,normalMatrix);
                        AddVertex(part,sub,ib,b,sourceNormals,sourceUv,normalMatrix);
                        AddVertex(part,sub,ic,c,sourceNormals,sourceUv,normalMatrix);
                        continue;
                    }
                }
                keep.Add(ia);keep.Add(ib);keep.Add(ic);
            }
            cutMesh.SetTriangles(keep,sub,false);
        }
        cutMesh.RecalculateBounds();
        foreach(var part in fragments)
        {
            if(part.vertices.Count==0)continue;
            part.mesh=new Mesh {name="Broken temple pillar section",indexFormat=IndexFormat.UInt32};
            part.mesh.SetVertices(part.vertices);part.mesh.SetNormals(part.normals);part.mesh.SetUVs(0,part.uv);
            part.mesh.subMeshCount=subCount;
            for(int sub=0;sub<subCount;sub++)part.mesh.SetTriangles(part.triangles[sub],sub,false);
            part.mesh.RecalculateBounds();
            var go=new GameObject("Collapsing pillar "+(part.column+1)+" section "+(part.section+1),typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.position=part.pivot;go.transform.SetParent(transform,true);part.transform=go.transform;
            go.GetComponent<MeshFilter>().sharedMesh=part.mesh;go.GetComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
            go.SetActive(false);
        }
        var holders=FindAnyObjectByType<AadthiCluePillarTorches>();
        if(holders)foreach(Transform holder in holders.transform)
        {
            bool first=holder.name=="Torch placement sconce";
            if(!first && !holder.name.StartsWith("Unlit pillar torch "))continue;
            int chosen=holders.PlacedSconceIndex;
            bool isPortable=chosen==0?first:holder.name=="Unlit pillar torch "+chosen;
            var p=holder.position;int nearest=0;float best=float.MaxValue;
            for(int i=0;i<10;i++)
            {
                float z=i<5?509.4f:523.7f;
                float d=(p.x-ColumnsX[i%5])*(p.x-ColumnsX[i%5])+(p.z-z)*(p.z-z);
                if(d<best){best=d;nearest=i;}
            }
            sconces.Add(new Sconce{root=holder,origin=p,column=nearest,portable=isPortable});
        }
        portableTorch=FindAnyObjectByType<AadthiPortableTorch>();
    }

    void BuildRoomDebris()
    {
        var chamber=FindAnyObjectByType<AadthiClueChamberDoor>();
        if(!chamber)return;
        foreach(Transform child in chamber.transform)
        {
            if(child.name=="Chamber ceiling")
            {
                ceilingRenderer=child.GetComponent<Renderer>(); ceilingCollider=child.GetComponent<Collider>();
                if(ceilingRenderer)ceilingWasEnabled=ceilingRenderer.enabled;
                if(ceilingCollider)ceilingColliderWasEnabled=ceilingCollider.enabled;
            }
            else if(child.name=="Grounded column support") { supports.Add(child); supportPositions.Add(child.position); }
        }
        if(!ceilingRenderer)return;
        Material stone=ceilingRenderer.sharedMaterial;
        // Replace the unbroken ceiling with surviving panels and falling slabs.
        // Pieces settle at the room edge, away from the reward and main route.
        for(int x=0;x<4;x++)for(int z=0;z<4;z++)
        {
            bool falling=true;
            bool falling=(x+z)%2==0;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=falling?"Falling broken ceiling stone":"Surviving cracked ceiling panel";
            go.transform.SetParent(transform,true);
            go.transform.position=new Vector3(-110.25f+x*5.4f,6.65f,507.95f+z*5.03f);
            go.transform.localScale=falling?new Vector3(2.6f,.38f,1.8f):new Vector3(5.34f,.25f,4.98f);
            go.GetComponent<Renderer>().sharedMaterial=stone;
            var collider=go.GetComponent<Collider>(); if(collider)Destroy(collider);
            go.SetActive(false);
            if(falling)
            {
                bool north=z<2;
                roomPieces.Add(new RoomPiece {root=go.transform,start=go.transform.position,
                    end=new Vector3(-110.1f+x*5.1f,1.2f,north?507.3f:523.7f),
                    endRotation=Quaternion.Euler(north?7f:-8f,x*13f, (x%2==0?1f:-1f)*12f),
                    begins=1.05f+(x*2+z)*.35f,duration=1.25f});
            }
        }
        // Pieces also peel from the side walls, making the whole room feel
        // unstable while keeping the centre and both exits clear for the hero.
        for(int side=0;side<2;side++)for(int i=0;i<4;i++)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Falling broken wall stone"; go.transform.SetParent(transform,true);
            float x=side==0?-112f:-92.1f;
            go.transform.position=new Vector3(x,4.35f,509.3f+i*4.05f);
            go.transform.localScale=new Vector3(.35f,1.35f,1.5f);
            go.GetComponent<Renderer>().sharedMaterial=stone;
            var collider=go.GetComponent<Collider>();if(collider)Destroy(collider);
            go.SetActive(false);
            roomPieces.Add(new RoomPiece {root=go.transform,start=go.transform.position,
                end=new Vector3(side==0?-111.7f:-92.4f,1.25f,509.3f+i*4.05f),
                endRotation=Quaternion.Euler(i*7f,side==0?-12f:12f,side==0?72f:-72f),
                begins=1.5f+i*.48f+side*.25f,duration=1.4f});
        }
    }
    void UpdateRoom(float elapsed)
    {
        if(!roomBroken && elapsed>=.7f)
        {
            roomBroken=true;
            if(ceilingRenderer)ceilingRenderer.enabled=false;
            if(ceilingCollider)ceilingCollider.enabled=false;
            foreach(Transform child in transform)
                if(child.name=="Falling broken ceiling stone" || child.name=="Surviving cracked ceiling panel" || child.name=="Falling broken wall stone")child.gameObject.SetActive(true);
        }
        if(!roomBroken)return;
        foreach(var piece in roomPieces)
        {
            if(!piece.root)continue;
            float u=Mathf.Clamp01((elapsed-piece.begins)/piece.duration);
            float fall=SettlingFall(u);
            piece.root.position=Vector3.Lerp(piece.start,piece.end,fall);
            piece.root.rotation=Quaternion.Slerp(Quaternion.identity,piece.endRotation,fall);
            if(u>=1f && !piece.settledCollider){
                piece.settledCollider=piece.root.gameObject.AddComponent<BoxCollider>();
                QueueWhenClear(piece.settledCollider);
            }
        }
        for(int i=0;i<supports.Count;i++)
        {
            if(!supports[i])continue;
            float u=Mathf.Clamp01((elapsed-(.9f+i*.32f))/1.35f);
            float fall=u*u*(3f-2f*u), side=i<5?1f:-1f;
            supports[i].position=supportPositions[i]+new Vector3(0,-.4f*fall,side*.25f*fall);
            supports[i].rotation=Quaternion.Euler(side*78f*fall,0f,0f);
        }
    }
    static float SettlingFall(float u)
    {
        // Accelerate into the impact, then make a small, damped settling bounce.
        if(u<.78f){float t=u/.78f;return t*t;}
        float t2=(u-.78f)/.22f;
        return 1f-.055f*Mathf.Sin(t2*Mathf.PI)*Mathf.Exp(-2f*t2);
    }
    static int ColumnAt(Vector3 centre)
    {
        if(centre.y<2.05f || centre.y>12.8f)return -1;
        for(int i=0;i<10;i++)
        {
            float z=i<5?509.4f:523.7f;
            // Include the wide decorative lip of the original pillar. Leaving
            // it in the batched hall mesh makes a black spiked shape float
            // where the column used to stand after the room collapses.
            if(Mathf.Abs(centre.x-ColumnsX[i%5])<1.7f && Mathf.Abs(centre.z-z)<1.7f)return i;
            if(Mathf.Abs(centre.x-ColumnsX[i%5])<1.3f && Mathf.Abs(centre.z-z)<1.3f)return i;
        }
        return -1;
    }
    static bool InFootprint(Vector3 p,int column)
    {
        float z=column<5?509.4f:523.7f;
        return Mathf.Abs(p.x-ColumnsX[column%5])<1.9f && Mathf.Abs(p.z-z)<1.9f;
        return Mathf.Abs(p.x-ColumnsX[column%5])<1.5f && Mathf.Abs(p.z-z)<1.5f;
    }
    static void AddVertex(Fragment part,int sub,int index,Vector3 world,Vector3[] normals,Vector2[] uv,Matrix4x4 normalMatrix)
    {
        int local=part.vertices.Count;part.vertices.Add(world-part.pivot);
        part.normals.Add(normals.Length>index?normalMatrix.MultiplyVector(normals[index]).normalized:Vector3.up);
        part.uv.Add(uv.Length>index?uv[index]:Vector2.zero);
        part.triangles[sub].Add(local);
    }
    public void SetProgress(float elapsed)
    {
        UpdateRoom(elapsed);
        if(!sourceFilter || !cutMesh)return;
        if(!swapped && elapsed>=.45f)
        {
            sourceFilter.sharedMesh=cutMesh;
            if(sourceCollider)sourceCollider.sharedMesh=cutMesh;
            foreach(var part in fragments)if(part.transform)part.transform.gameObject.SetActive(true);
            swapped=true;
        }
        if(!swapped)return;
        foreach(var part in fragments)
        {
            if(!part.transform)continue;
            // Alternate the two sides; upper pieces follow their lower section.
            int order=(part.column%5)*2+(part.column<5?0:1);
            float start=.85f+order*.43f+part.section*.28f;
            float u=Mathf.Clamp01((elapsed-start)/1.55f);
            float fall=u*u*(2f-u);
            float side=part.column<5?1f:-1f;
            // Bring each section down along its row, leaving the central
            // opening and the fragment visible to the cinematic camera.
            float direction=part.column%5<2?-1f:1f;
            float angle=direction*(78f+(part.column%3)*5f)*fall;
            part.transform.rotation=Quaternion.AngleAxis(angle,Vector3.forward)*Quaternion.AngleAxis(side*6f*fall,Vector3.right);
            part.transform.position=part.pivot+new Vector3(-direction*.3f*fall,-(part.pivot.y-1.1f)*fall,side*.1f*fall);
            if(u>=1f && !part.settledCollider){
                var collider=part.transform.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=part.mesh;part.settledCollider=collider;
                QueueWhenClear(collider);
            }
        }
        foreach(var sconce in sconces)
        {
            if(!sconce.root)continue;
            int order=(sconce.column%5)*2+(sconce.column<5?0:1);
            float u=Mathf.Clamp01((elapsed-(.85f+order*.43f))/1.55f);
            float fall=u*u*(2f-u),side=sconce.column<5?1f:-1f;
            Vector3 offset=new Vector3(0,-(sconce.origin.y-1.1f)*fall,side*.3f*fall);
            Quaternion rotation=Quaternion.AngleAxis(side*80f*fall,Vector3.right);
            sconce.root.SetPositionAndRotation(sconce.origin+offset,rotation);
            if(sconce.portable && portableTorch)portableTorch.SetSconceCollapse(offset,rotation);
        }
    }
    void QueueWhenClear(Collider collider)
    {
        collider.enabled=false;
        waitingForClearance.Add(collider);
    }
    void Update()
    {
        if(waitingForClearance.Count==0)return;
        var hero=FindAnyObjectByType<AadthiHeroMovement>();
        var controller=hero?hero.GetComponent<CharacterController>():null;
        for(int i=waitingForClearance.Count-1;i>=0;i--){
            var collider=waitingForClearance[i];
            if(!collider){waitingForClearance.RemoveAt(i);continue;}
            var visual=collider.GetComponent<Renderer>();
            // Never switch on a solid inside the player during the cinematic.
            if(controller && controller.enabled && visual && visual.bounds.Intersects(controller.bounds))continue;
            collider.enabled=true;waitingForClearance.RemoveAt(i);
        }
    }
    void OnDestroy()
    {
        if(roomBroken && ceilingRenderer)ceilingRenderer.enabled=ceilingWasEnabled;
        if(roomBroken && ceilingCollider)ceilingCollider.enabled=ceilingColliderWasEnabled;
        for(int i=0;i<supports.Count;i++)if(supports[i])supports[i].SetPositionAndRotation(supportPositions[i],Quaternion.identity);
        foreach(var sconce in sconces)if(sconce.root)sconce.root.SetPositionAndRotation(sconce.origin,Quaternion.identity);
        if(portableTorch)portableTorch.SetSconceCollapse(Vector3.zero,Quaternion.identity);
        if(swapped && sourceFilter && sourceFilter.sharedMesh==cutMesh)sourceFilter.sharedMesh=originalMesh;
        if(swapped && sourceCollider && sourceCollider.sharedMesh==cutMesh)sourceCollider.sharedMesh=originalMesh;
        foreach(var part in fragments){if(part.transform)Destroy(part.transform.gameObject);if(part.mesh)Destroy(part.mesh);}
        if(cutMesh)Destroy(cutMesh);
    }
}
