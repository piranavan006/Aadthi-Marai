using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A continuous forest rock ridge joins the existing world boundaries.
// Its lower edge remains above the deep tunnel so the cave stays traversable.
public static class AadthiCaveRidge
{
    const float X=-360f, Bottom=-2.75f, South=-130f, North=150f;
    public static void Build(Transform parent, Material rock, Func<float,float,float> groundHeight)
    {
        var root=new GameObject("Forest ridge - cave is the only crossing");root.transform.SetParent(parent,false);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        const float step=2f;int count=Mathf.RoundToInt((North-South)/step);
        for(int i=0;i<=count;i++) {
            float z=South+i*step;
            float h=groundHeight(X,z)+8.5f+(Mathf.PerlinNoise(z*.035f+30,4)-.5f)*2f;
            for(int side=0;side<2;side++)for(int level=0;level<5;level++){
                float part=level/4f;
                float depth=3.65f+Mathf.PerlinNoise(z*.12f+45,level*.73f+side*13f)*1.15f;
                float x=X+(side==0?-depth:depth);
                float y=Mathf.Lerp(Bottom,h,part);
                verts.Add(new Vector3(x,y,z));uv.Add(new Vector2(z*.18f,(y-Bottom)*.18f));
            }
            if(i==0)continue;
            int a=(i-1)*10;
            for(int j=0;j<4;j++){
                tris.AddRange(new[]{a+j,a+10+j,a+j+1,a+j+1,a+10+j,a+11+j});
                int b=a+5+j;tris.AddRange(new[]{b,b+1,b+10,b+1,b+11,b+10});
            }
            tris.AddRange(new[]{a+4,a+14,a+9,a+9,a+14,a+19});
        }
        var mesh=new Mesh{name="Rough continuous forest ridge",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=rock;
        // Match collision to the visible cliff face; the boxes below still seal the core.
        root.AddComponent<MeshCollider>().sharedMesh=mesh;
        // Overlapping boxes have no seams and sit inside the visible rock.
        for(int i=0;i<count;i+=2) {
            float z=South+(i+1)*step;
            float top=Mathf.Max(groundHeight(X,z-2),groundHeight(X,z),groundHeight(X,z+2))+8f;
            var segment=new GameObject("Solid cliff section");segment.transform.SetParent(root.transform,false);
            segment.transform.position=new Vector3(X,(top+Bottom)*.5f,z);
            segment.AddComponent<BoxCollider>().size=new Vector3(6.3f,top-Bottom,4.05f);
        }
        // Scanned rocks soften the face of the ridge where it crosses the forest.
        var rocks=Resources.LoadAll<Mesh>("ForestCave/MossRocks");
        if(rocks.Length>0)for(int i=0;i<24;i++){
            float z=-48+i*5f;int side=i%2==0?-1:1;var m=rocks[i%rocks.Length];var b=m.bounds.size;
            var obj=new GameObject("Exposed rock on blocked forest trail");obj.transform.SetParent(root.transform,false);
            obj.transform.position=new Vector3(X+side*4f,groundHeight(X,z)+1.25f,z);
            obj.transform.rotation=Quaternion.Euler((i*17)%25,(i*53)%180,(i*11)%20);
            obj.transform.localScale=new Vector3(3.2f/Mathf.Max(.001f,b.x),3.3f/Mathf.Max(.001f,b.y),3.8f/Mathf.Max(.001f,b.z));
            obj.AddComponent<MeshFilter>().sharedMesh=m;obj.AddComponent<MeshRenderer>().sharedMaterial=rock;
            obj.AddComponent<MeshCollider>().sharedMesh=m;
        }
    }
}
