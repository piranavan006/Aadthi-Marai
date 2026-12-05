using System;
using System.Collections.Generic;
using UnityEngine;

// Bake the actual posed warrior, then split its triangles by their dominant
// anatomical bone. The intact skinned renderer is never torn or stretched.
public static class AadthiSkeletonFragments
{
    sealed class Part
    {
        public Material material;
        public readonly Dictionary<int,int> indices=new Dictionary<int,int>();
        public readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<int> triangles=new List<int>();
        public bool hasNormals,hasUv;
    }

    static int BoneGroup(Transform bone)
    {
        if(!bone)return 0;
        string n=bone.name.ToLowerInvariant();
        if(n.Contains("head") || n.Contains("neck"))return 1;
        bool left=n.Contains("left"),right=n.Contains("right");
        if(!left && !right)return 0;
        int side=right?3:0;
        if(n.Contains("hand") || n.Contains("finger") || n.Contains("thumb"))return 4+side;
        if(n.Contains("forearm") || n.Contains("lowerarm"))return 3+side;
        if(n.Contains("arm") || n.Contains("shoulder"))return 2+side;
        side=right?3:0;
        if(n.Contains("foot") || n.Contains("toe"))return 10+side;
        if(n.Contains("upleg") || n.Contains("upperleg") || n.Contains("thigh"))return 8+side;
        if(n.Contains("leg") || n.Contains("calf") || n.Contains("shin"))return 9+side;
        return 0;
    }
    static int DominantGroup(BoneWeight weight,Transform[] bones)
    {
        int index=weight.boneIndex0;float best=weight.weight0;
        if(weight.weight1>best){best=weight.weight1;index=weight.boneIndex1;}
        if(weight.weight2>best){best=weight.weight2;index=weight.boneIndex2;}
        if(weight.weight3>best)index=weight.boneIndex3;
        return index>=0 && index<bones.Length?BoneGroup(bones[index]):0;
    }
    static void AddVertex(Part part,int index,Vector3[] vertices,Vector3[] normals,Vector2[] uv,Transform source)
    {
        if(!part.indices.TryGetValue(index,out int next))
        {
            next=part.vertices.Count;part.indices.Add(index,next);
            part.vertices.Add(source.TransformPoint(vertices[index]));
            if(part.hasNormals)part.normals.Add(source.TransformDirection(normals[index]).normalized);
            if(part.hasUv)part.uv.Add(uv[index]);
        }
        part.triangles.Add(next);
    }

    public static bool TryCreate(Transform model,Transform owner,Collider player)
    {
        var parts=new List<Part>();
        var skinned=model.GetComponentsInChildren<SkinnedMeshRenderer>(false);
        if(skinned.Length==0)return false;
        try
        {
            foreach(var skin in skinned)
            {
                if(!skin || !skin.enabled || !skin.sharedMesh)continue;
                var original=skin.sharedMesh;
                if(!original.isReadable)return false;
                BoneWeight[] weights=original.boneWeights;
                if(weights==null || weights.Length!=original.vertexCount)return false;
                var baked=new Mesh();
                try
                {
                    // The baked vertices are transformed to world space below;
                    // compensate for the renderer scale so it is applied only once.
                    skin.BakeMesh(baked, true);
                    var vertices=baked.vertices;var normals=baked.normals;var uv=baked.uv;
                    if(vertices.Length!=weights.Length)return false;
                    int[] groups=new int[vertices.Length];
                    for(int i=0;i<groups.Length;i++)groups[i]=DominantGroup(weights[i],skin.bones);
                    var materials=skin.sharedMaterials;
                    for(int sub=0;sub<baked.subMeshCount;sub++)
                    {
                        var buckets=new Dictionary<int,Part>();var tris=baked.GetTriangles(sub);
                        for(int t=0;t+2<tris.Length;t+=3)
                        {
                            int a=tris[t],b=tris[t+1],c=tris[t+2];
                            int group=groups[a]==groups[b] || groups[a]==groups[c] ? groups[a] : groups[b]==groups[c] ? groups[b] : groups[a];
                            if(!buckets.TryGetValue(group,out var part))
                            {
                                part=new Part{material=materials.Length>0?materials[Mathf.Min(sub,materials.Length-1)]:null,
                                    hasNormals=normals.Length==vertices.Length,hasUv=uv.Length==vertices.Length};
                                buckets.Add(group,part);
                            }
                            AddVertex(part,a,vertices,normals,uv,skin.transform);
                            AddVertex(part,b,vertices,normals,uv,skin.transform);
                            AddVertex(part,c,vertices,normals,uv,skin.transform);
                        }
                        foreach(var part in buckets.Values)if(part.triangles.Count>=3)parts.Add(part);
                    }
                }
                finally {UnityEngine.Object.Destroy(baked);}
            }
        }
        catch(Exception e){Debug.LogWarning("Skeleton fragments: using fallback death pose: "+e.Message);return false;}
        if(parts.Count<3)return false;

        var created=new List<GameObject>();var collisions=new List<Collider>();
        try
        {
            for(int i=0;i<parts.Count;i++)
            {
                var part=parts[i];Vector3 centre=Vector3.zero;
                foreach(var vertex in part.vertices)centre+=vertex;
                centre/=part.vertices.Count;
                for(int v=0;v<part.vertices.Count;v++)part.vertices[v]-=centre;
                var mesh=new Mesh{name="Skeleton death fragment"};
                if(part.vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(part.vertices);if(part.hasNormals)mesh.SetNormals(part.normals);if(part.hasUv)mesh.SetUVs(0,part.uv);
                mesh.SetTriangles(part.triangles,0);if(!part.hasNormals)mesh.RecalculateNormals();mesh.RecalculateBounds();
                var piece=new GameObject("Skeleton death fragment "+(i+1));created.Add(piece);
                piece.transform.SetParent(owner,true);piece.transform.position=centre;
                piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial=part.material;
                piece.AddComponent<AadthiOwnedFragmentMesh>().mesh=mesh;
                var collider=piece.AddComponent<SphereCollider>();collider.center=mesh.bounds.center;
                var e=mesh.bounds.extents;collider.radius=Mathf.Clamp(Mathf.Min(e.x,Mathf.Min(e.y,e.z)),.035f,.16f);
                foreach(var other in collisions)if(other)Physics.IgnoreCollision(collider,other,true);
                if(player)Physics.IgnoreCollision(collider,player,true);collisions.Add(collider);
                var body=piece.AddComponent<Rigidbody>();body.mass=.24f;body.interpolation=RigidbodyInterpolation.Interpolate;
                Vector3 outward=centre-(owner.position+Vector3.up);outward.y=0f;
                if(outward.sqrMagnitude<.0025f)outward=owner.right*(i%2==0?1f:-1f);
                body.linearVelocity=outward.normalized*(.35f+(i%3)*.12f)+Vector3.up*(.16f+(i%4)*.05f);
                body.angularVelocity=new Vector3((i%3-1)*1.5f,(i%5-2)*1.1f,(i%4-1.5f)*1.3f);
            }
            // Some Unity FBX import settings leave equipment as rigid meshes
            // attached to a bone rather than as skinned meshes.
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(false))
            {
                if(!renderer || !renderer.enabled)continue;
                var source=renderer.GetComponent<MeshFilter>();
                if(!source || !source.sharedMesh)continue;
                var piece=new GameObject("Skeleton fallen equipment");created.Add(piece);
                piece.transform.SetPositionAndRotation(renderer.transform.position,renderer.transform.rotation);
                piece.transform.localScale=renderer.transform.lossyScale;
                piece.transform.SetParent(owner,true);
                piece.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
                var collider=piece.AddComponent<SphereCollider>();collider.center=source.sharedMesh.bounds.center;
                var extents=source.sharedMesh.bounds.extents;
                collider.radius=Mathf.Clamp(Mathf.Min(extents.x,Mathf.Min(extents.y,extents.z)),.035f,.16f);
                foreach(var other in collisions)if(other)Physics.IgnoreCollision(collider,other,true);
                if(player)Physics.IgnoreCollision(collider,player,true);collisions.Add(collider);
                var body=piece.AddComponent<Rigidbody>();body.mass=.3f;body.interpolation=RigidbodyInterpolation.Interpolate;
                body.linearVelocity=owner.right*.3f+Vector3.up*.15f;
                body.angularVelocity=new Vector3(1f,1.5f,1f);
            }
            return true;
        }
        catch(Exception e)
        {
            foreach(var obj in created)if(obj)UnityEngine.Object.Destroy(obj);
            Debug.LogWarning("Skeleton fragments: using fallback death pose: "+e.Message);return false;
        }
    }
}

public sealed class AadthiOwnedFragmentMesh : MonoBehaviour
{
    public Mesh mesh;
    void OnDestroy(){if(mesh)Destroy(mesh);}
}
