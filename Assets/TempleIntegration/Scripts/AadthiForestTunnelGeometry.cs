using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A single continuous earthen tunnel, joining the two existing forest trails.
public static class AadthiForestTunnelGeometry
{
    struct Station { public Vector3 p; public float d; }
    static float Shelter(int index)
    {
        float a=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(18f,8f,Mathf.Abs(index-175f)));
        float b=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(18f,8f,Mathf.Abs(index-138f)));
        return Mathf.Max(a,b);
    }
    static Vector3 Point(Vector3[] p, float t)
    {
        int i = Mathf.Min(Mathf.FloorToInt(t), p.Length - 2);
        float u = Mathf.Clamp01(t - i);
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
        return .5f * ((2f*b) + (-a+c)*u + (2f*a-5f*b+4f*c-d)*u*u + (-a+3f*b-3f*c+d)*u*u*u);
    }
    static void AddMesh(Transform parent, string name, List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Material mat)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        obj.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
    // Fill the exposed sides of both cut ramps up to the surrounding ground.
    static void BuildEntranceBanks(Transform parent, List<Station> path, Material material, System.Func<float,float,float> groundHeight)
    {
        foreach (int end in new[] { 0, 1 })
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            bool havePrevious=false;
            for(int i=0;i<path.Count;i++)
            {
                var p=path[i].p;
                bool onRamp=end==0 ? p.x>=-338.5f : p.x<=-382.5f;
                if(!onRamp){havePrevious=false;continue;}
                var tangent=path[Mathf.Min(i+1,path.Count-1)].p-path[Mathf.Max(i-1,0)].p;
                tangent.y=0;tangent.Normalize();var across=Vector3.Cross(Vector3.up,tangent).normalized;
                // Overlap the floor and intact terrain on either side of the opening.
                for(int side=-1;side<=1;side+=2)
                {
                    var bottom=p+across*(side*3.42f)+Vector3.down*.12f;
                    var top=p+across*(side*4.6f);
                    top.y=Mathf.Max(p.y-.08f,groundHeight(top.x,top.z)+.12f);
                    vertices.Add(bottom);vertices.Add(top);
                    uv.Add(new Vector2(path[i].d*.26f,0));uv.Add(new Vector2(path[i].d*.26f,(top.y-bottom.y)*.26f+1));
                }
                if(havePrevious)
                {
                    int a=vertices.Count-8,b=vertices.Count-4;
                    foreach(int offset in new[]{0,2})
                    {
                        int x=a+offset,y=b+offset;
                        triangles.AddRange(new[]{x,y,x+1,x+1,y,y+1});
                    }
                }
                havePrevious=true;
            }
            if(triangles.Count>0)
            {
                // Separate vertices keep proper normals on the reverse faces.
                int vc=vertices.Count,tc=triangles.Count;
                vertices.AddRange(vertices.GetRange(0,vc));uv.AddRange(uv.GetRange(0,vc));
                for(int i=0;i<tc;i+=3){triangles.Add(triangles[i]+vc);triangles.Add(triangles[i+2]+vc);triangles.Add(triangles[i+1]+vc);}
                AddMesh(parent,end==0?"East cave entrance earth banks":"West cave entrance earth banks",vertices,uv,triangles,material);
            }
            // An upright soil face closes sightlines from the bank into the
            // sky behind the excavated ramp without narrowing the centre path.
            vertices.Clear();uv.Clear();triangles.Clear();havePrevious=false;
            for(int i=0;i<path.Count;i++)
            {
                var p=path[i].p;bool onRamp=end==0?p.x>=-338.5f:p.x<=-382.5f;
                if(!onRamp){havePrevious=false;continue;}
                var tangent=path[Mathf.Min(i+1,path.Count-1)].p-path[Mathf.Max(i-1,0)].p;
                tangent.y=0;tangent.Normalize();var across=Vector3.Cross(Vector3.up,tangent).normalized;
                for(int side=-1;side<=1;side+=2){
                    var bottom=p+across*(side*3.42f)+Vector3.down*.12f;var top=bottom;
                    top.y=Mathf.Max(bottom.y+.3f,groundHeight(top.x,top.z)+2.6f);
                    vertices.Add(bottom);vertices.Add(top);
                    uv.Add(new Vector2(path[i].d*.26f,0));uv.Add(new Vector2(path[i].d*.26f,(top.y-bottom.y)*.26f));
                }
                if(havePrevious){int a=vertices.Count-8,b=vertices.Count-4;
                    foreach(int offset in new[]{0,2}){int x=a+offset,y=b+offset;triangles.AddRange(new[]{x,y,x+1,x+1,y,y+1});}}
                havePrevious=true;
            }
            if(triangles.Count>0){int vc=vertices.Count,tc=triangles.Count;
                vertices.AddRange(vertices.GetRange(0,vc));uv.AddRange(uv.GetRange(0,vc));
                for(int i=0;i<tc;i+=3){triangles.Add(triangles[i]+vc);triangles.Add(triangles[i+2]+vc);triangles.Add(triangles[i+1]+vc);}
                AddMesh(parent,end==0?"East entrance retaining faces":"West entrance retaining faces",vertices,uv,triangles,material);}
        }
    }
    // Solid earth beneath and beside each open ramp prevents slipping through
    // the space between the cut terrain and the tunnel shell.
    static void BuildSolidEntranceSides(Transform parent, List<Station> path, Material material, System.Func<float,float,float> groundHeight)
    {
        // Continue the retaining banks beyond the tunnel shell. The excavated
        // terrain extends past the shell endpoints, otherwise an exposed wedge
        // remains beside each mouth even though the ramp itself is enclosed.
        var bankPath=new List<Station>();
        Vector3 firstDirection=path[0].p-path[1].p;firstDirection.y=0;firstDirection.Normalize();
        Vector3 lastDirection=path[path.Count-1].p-path[path.Count-2].p;lastDirection.y=0;lastDirection.Normalize();
        const float apron=5f;
        for(int n=10;n>=1;n--){
            float d=apron*n/10f;var p=path[0].p+firstDirection*d;
            p.y=Mathf.Lerp(path[0].p.y,groundHeight(p.x,p.z)+.08f,d/apron);
            bankPath.Add(new Station{p=p,d=path[0].d-d});
        }
        bankPath.AddRange(path);
        for(int n=1;n<=10;n++){
            float d=apron*n/10f;var p=path[path.Count-1].p+lastDirection*d;
            p.y=Mathf.Lerp(path[path.Count-1].p.y,groundHeight(p.x,p.z)+.08f,d/apron);
            bankPath.Add(new Station{p=p,d=path[path.Count-1].d+d});
        }
        foreach (int end in new[]{0,1}) foreach (int sign in new[]{-1,1}) {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<bankPath.Count;i++) {
                var p=bankPath[i].p;
                bool onRamp=end==0 ? p.x>=-338.5f : p.x<=-382.5f;
                if(!onRamp)continue;
                var tangent=bankPath[Mathf.Min(i+1,bankPath.Count-1)].p-bankPath[Mathf.Max(i-1,0)].p;
                tangent.y=0;tangent.Normalize();
                var across=Vector3.Cross(Vector3.up,tangent).normalized*sign;
                var inner=p+across*3.50f;var outer=p+across*8.0f;
        foreach (int end in new[]{0,1}) foreach (int sign in new[]{-1,1}) {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<path.Count;i++) {
                var p=path[i].p;
                bool onRamp=end==0 ? p.x>=-338.5f : p.x<=-382.5f;
                if(!onRamp)continue;
                var tangent=path[Mathf.Min(i+1,path.Count-1)].p-path[Mathf.Max(i-1,0)].p;
                tangent.y=0;tangent.Normalize();
                var across=Vector3.Cross(Vector3.up,tangent).normalized*sign;
                var inner=p+across*3.70f;var outer=p+across*8.0f;
                float innerTop=Mathf.Max(p.y+2f,groundHeight(inner.x,inner.z)+1.15f);
                float outerTop=Mathf.Max(p.y+.15f,groundHeight(outer.x,outer.z)+.15f);
                float bottom=Mathf.Min(p.y-1.2f,Mathf.Min(innerTop,outerTop)-1.2f);
                vertices.Add(new Vector3(inner.x,bottom,inner.z));
                vertices.Add(new Vector3(inner.x,innerTop,inner.z));
                vertices.Add(new Vector3(outer.x,outerTop,outer.z));
                vertices.Add(new Vector3(outer.x,bottom,outer.z));
                uv.Add(new Vector2(bankPath[i].d*.2f,0));uv.Add(new Vector2(bankPath[i].d*.2f,1));
                uv.Add(new Vector2(bankPath[i].d*.2f,2));uv.Add(new Vector2(bankPath[i].d*.2f,3));
                uv.Add(new Vector2(path[i].d*.2f,0));uv.Add(new Vector2(path[i].d*.2f,1));
                uv.Add(new Vector2(path[i].d*.2f,2));uv.Add(new Vector2(path[i].d*.2f,3));
                if(vertices.Count>4) {
                    int a=vertices.Count-8,b=vertices.Count-4;
                    for(int k=0;k<4;k++) {int next=(k+1)%4;triangles.AddRange(new[]{a+k,b+k,a+next,a+next,b+k,b+next});}
                }
            }
            if(vertices.Count<8)continue;
            int last=vertices.Count-4;
            triangles.AddRange(new[]{0,2,1,0,3,2,last,last+1,last+2,last,last+2,last+3});
            int vc=vertices.Count,tc=triangles.Count;
            vertices.AddRange(vertices.GetRange(0,vc));uv.AddRange(uv.GetRange(0,vc));
            for(int i=0;i<tc;i+=3)triangles.AddRange(new[]{triangles[i]+vc,triangles[i+2]+vc,triangles[i+1]+vc});
            AddMesh(parent,(end==0?"East":"West")+" solid entrance side "+sign,vertices,uv,triangles,material);
        }
    }
    // Seal the terrain cut beside each ramp all the way down to its floor.
    // The middle remains clear for the existing walkable tunnel and boulder.
    static void SealSideVoids(Transform parent, Material material, System.Func<float,float,float> groundHeight)
    {
        foreach(int end in new[]{0,1}) foreach(int sign in new[]{-1,1})
        {
            float start=end==0?-338.5f:-407.5f, finish=end==0?-313.5f:-382.5f;
            const float inner=3.25f, outer=8.5f, bottom=-10.5f;
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            const int samples=51;
            for(int i=0;i<samples;i++)
            {
                float x=Mathf.Lerp(start,finish,i/(float)(samples-1));
                float z0=25f+sign*inner,z1=25f+sign*outer;
                float near=Mathf.Max(-6f,groundHeight(x,z0)+.55f),far=Mathf.Max(-6f,groundHeight(x,z1)+.20f);
                v.Add(new Vector3(x,bottom,z0));v.Add(new Vector3(x,near,z0));
                v.Add(new Vector3(x,far,z1));v.Add(new Vector3(x,bottom,z1));
                for(int k=0;k<4;k++)uv.Add(new Vector2((x-start)*.24f,k*.5f));
                if(i>0){int a=(i-1)*4,b=i*4;for(int k=0;k<4;k++){int n=(k+1)%4;triangles.AddRange(new[]{a+k,b+k,a+n,a+n,b+k,b+n});}}
            }
            int last=(samples-1)*4;
            triangles.AddRange(new[]{0,2,1,0,3,2,last,last+1,last+2,last,last+2,last+3});
            int count=v.Count, faces=triangles.Count;v.AddRange(v.GetRange(0,count));uv.AddRange(uv.GetRange(0,count));
            for(int i=0;i<faces;i+=3)triangles.AddRange(new[]{triangles[i]+count,triangles[i+2]+count,triangles[i+1]+count});
            AddMesh(parent,(end==0?"East":"West")+" sealed side void "+sign,v,uv,triangles,material);
        }
    }
    // The old shell ended at the terrain cut, leaving a step and a hole at
    // the mouth. Extend its walkable floor across the forest edge, following
    // the actual surface height rather than floating above the low bank.
    static void BuildWestEntranceApron(Transform parent, Material material, System.Func<float,float,float> groundHeight, List<Vector3> floorVertices)
    {
        const int rows=33,columns=17;
        var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int i=0;i<rows;i++){
            float x=Mathf.Lerp(-409f,-403.2f,i/(float)(rows-1));
            for(int j=0;j<columns;j++){
                float z=Mathf.Lerp(21.5f,28.5f,j/(float)(columns-1));
                float y=groundHeight(x,z)+.04f;
                // Join and slightly overlap the actual last two floor rows.
                // Sampling their five vertices avoids a visible gap where the
                // high-resolution terrain changes sharply across the mouth.
                if(x> -404.4f && floorVertices.Count>=10){
                    int last=floorVertices.Count-5,prev=last-5;
                    float q=Mathf.Clamp(Mathf.InverseLerp(floorVertices[last].z,floorVertices[last+4].z,z)*4f,0f,3.9999f);
                    int k=Mathf.FloorToInt(q);float w=q-k;
                    Vector3 a=Vector3.Lerp(floorVertices[last+k],floorVertices[last+k+1],w);
                    Vector3 b=Vector3.Lerp(floorVertices[prev+k],floorVertices[prev+k+1],w);
                    float slope=Mathf.Abs(b.x-a.x)>.001f?(b.y-a.y)/(b.x-a.x):0f;
                    float joint=a.y+slope*(x-a.x)+.015f;
                    float blend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-404.4f,-403.55f,x));
                    y=Mathf.Lerp(y,joint,blend);
                }
                v.Add(new Vector3(x,y,z));uv.Add(new Vector2((x+409f)*.26f,j*.2f));
                if(i>0&&j>0){int a=(i-1)*columns+j-1,b=i*columns+j-1,c=a+1,d=b+1;tri.AddRange(new[]{a,c,b,c,d,b});}
            }
        }
        AddMesh(parent,"West cave entrance continuous earth approach",v,uv,tri,material);
    }
    public static void Build(Transform parent, float entry, float exit, Material rock, Material floor, Material wood, System.Func<float,float,float> groundHeight)
    {
        var points = new[] {
            new Vector3(-317.3f,entry+.08f,25), new Vector3(-320.5f,entry-.65f,25),
            new Vector3(-328,-3.1f,25), new Vector3(-337.8f,-8,25),
            new Vector3(-343,-8,25.4f), new Vector3(-351,-8,28),
            new Vector3(-358,-8,28.8f), new Vector3(-366,-8,26),
            new Vector3(-374,-8,23.4f), new Vector3(-383,-8,25),
            new Vector3(-389,-5.8f,25), new Vector3(-396,-2.3f,25),
            new Vector3(-403.6f,exit+.08f,25)
        };
        var path = new List<Station>(); float distance = 0;
        for (int n=0;n<=260;n++) {
            float t=(points.Length-1)*n/260f; var p=Point(points,t);
            if(n>0) distance+=Vector3.Distance(path[path.Count-1].p,p);
            path.Add(new Station {p=p,d=distance});
        }
        // The cross-section encloses the hole with uneven stone walls and a rounded ceiling.
        float[] side={-3.5f,-3.65f,-3.52f,-3.05f,-2.05f,0,2.05f,3.05f,3.52f,3.65f,3.5f};
        float[] height={-.15f,1.1f,2.4f,3.45f,4.2f,4.5f,4.2f,3.45f,2.4f,1.1f,-.15f};
        var wallV=new List<Vector3>();var wallUv=new List<Vector2>();var wallT=new List<int>();
        var floorV=new List<Vector3>();var floorUv=new List<Vector2>();var floorT=new List<int>();
        for(int i=0;i<path.Count;i++) {
            var current=path[i];
            var tangent=(path[Mathf.Min(i+1,path.Count-1)].p-path[Mathf.Max(0,i-1)].p); tangent.y=0;tangent.Normalize();
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            float recess=Shelter(i)*2.8f;
            for(int j=0;j<side.Length;j++) {
                float n=Mathf.PerlinNoise(current.d*.22f,j*.43f)-.5f;
                float lateral=side[j]+(j==5?0:n*.55f);
                if(j>5)lateral+=recess*Mathf.Clamp01((j-5)/3f);
                float raised=height[j]+(j==0||j==side.Length-1?0:n*.65f);
                wallV.Add(current.p+across*lateral+Vector3.up*raised);
                wallUv.Add(new Vector2(current.d*.24f,j*.25f));
            }
            // A gently uneven but traversable floor, continuous from end to end.
            for(int j=0;j<5;j++) {
                float lateral=(j-2)*1.75f;
                if(j>2)lateral+=recess*(j-2)/2f;
                float lift=(j==0||j==4)?-.08f:0f;
                Vector3 floorPoint=current.p+across*lateral+Vector3.up*lift;
                // At the western entrance, match the uneven forest surface at
                // every width before gradually joining the cave descent.
                if(current.p.x < -396f){
                    float remaining=1f-Mathf.InverseLerp(-403.6f,-396f,current.p.x);
                    float entranceHeight=groundHeight(-403.6f,floorPoint.z)+.04f;
                    floorPoint.y+=(entranceHeight-(exit+.08f))*remaining;
                }
                floorV.Add(floorPoint);
                floorV.Add(current.p+across*lateral+Vector3.up*lift);
                floorUv.Add(new Vector2(current.d*.26f,j*.48f));
            }
            if(i==0)continue;
            for(int j=0;j<side.Length-1;j++) {
                int a=(i-1)*side.Length+j,b=i*side.Length+j,c=a+1,d=b+1;
                wallT.Add(a);wallT.Add(c);wallT.Add(b);wallT.Add(c);wallT.Add(d);wallT.Add(b);
            }
            for(int j=0;j<4;j++) {
                int a=(i-1)*5+j,b=i*5+j,c=a+1,d=b+1;
                floorT.Add(a);floorT.Add(b);floorT.Add(c);floorT.Add(c);floorT.Add(b);floorT.Add(d);
            }
        }
        // The entrance is visible from the forest as well as from the cave;
        // render the reverse side too so the back of the shell is not a hole.
        int wallVertexCount=wallV.Count;
        wallV.AddRange(wallV.GetRange(0,wallVertexCount));
        wallUv.AddRange(wallUv.GetRange(0,wallVertexCount));
        int wallFaceCount=wallT.Count;
        for(int i=0;i<wallFaceCount;i+=3){wallT.Add(wallT[i]+wallVertexCount);wallT.Add(wallT[i+2]+wallVertexCount);wallT.Add(wallT[i+1]+wallVertexCount);}
        AddMesh(parent,"Natural tunnel walls and vaulted ceiling",wallV,wallUv,wallT,rock);
        AddMesh(parent,"Continuous sloping cave floor",floorV,floorUv,floorT,floor);
        BuildWestEntranceApron(parent,floor,groundHeight,floorV);
        BuildEntranceBanks(parent,path,rock,groundHeight);
        BuildSolidEntranceSides(parent,path,rock,groundHeight);
        SealSideVoids(parent,rock,groundHeight);
        BuildEntranceBanks(parent,path,rock,groundHeight);
        BuildSolidEntranceSides(parent,path,rock,groundHeight);
        // Dim, local reflected light keeps the floor readable without turning the cave bright.
        for(int i=24;i<path.Count-15;i+=38) {
            var lightObj=new GameObject("Dim reflected cave light");lightObj.transform.SetParent(parent,false);
            lightObj.transform.position=path[i].p+Vector3.up*2.8f;
            var light=lightObj.AddComponent<Light>();light.type=LightType.Point;light.range=11;light.intensity=1.25f;
            light.color=new Color(.62f,.67f,.53f);light.shadows=LightShadows.None;
        }
        // Uneven roots hang above the route without blocking the character or camera.
        for(int i=38;i<path.Count-25;i+=13) {
            var tangent=path[i+1].p-path[i-1].p;tangent.y=0;tangent.Normalize();
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            var root=GameObject.CreatePrimitive(PrimitiveType.Cylinder);root.name="Exposed tree root";
            root.transform.SetParent(parent,false);root.transform.position=path[i].p+across*((i%2==0?1:-1)*2.3f)+Vector3.up*3.8f;
            root.transform.localScale=new Vector3(.12f,.46f,.12f);root.transform.rotation=Quaternion.Euler(12,0,(i%3-1)*17);
            root.GetComponent<Renderer>().sharedMaterial=wood;Object.Destroy(root.GetComponent<Collider>());
        }
        // Reuse the project's scanned rock meshes for partly embedded wall outcrops.
        var caveRocks=Resources.LoadAll<Mesh>("ForestCave/MossRocks");
        // Frame both entrances with irregular scanned rocks, keeping the full
        // tunnel and boulder clearance open between the two banks.
        if(caveRocks.Length>0) foreach(int index in new[]{7,18,29,231,242,253}) {
            var tangent=path[index+1].p-path[index-1].p;tangent.y=0;tangent.Normalize();
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            foreach(int sign in new[]{-1,1}) {
                var mesh=caveRocks[(index+(sign>0?3:0))%caveRocks.Length];
                var size=mesh.bounds.size;
                var obj=new GameObject("Natural entrance rock");obj.transform.SetParent(parent,false);
                float width=1.65f+(index%3)*.12f, rockHeight=1.5f+(index%4)*.25f;
                obj.transform.position=path[index].p+across*(sign*5.2f)+Vector3.up*(rockHeight*.36f);
                obj.transform.localScale=new Vector3(width/Mathf.Max(.001f,size.x),rockHeight/Mathf.Max(.001f,size.y),1.8f/Mathf.Max(.001f,size.z));
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=rock;
                obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
        }
        for(int i=18;i<path.Count-12;i+=11) {
            if(caveRocks.Length==0)break;
            if(Shelter(i)>.15f)continue;
            var tangent=path[i+1].p-path[i-1].p;tangent.y=0;tangent.Normalize();
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            int sideSign=(i/11)%2==0?1:-1;
            var mesh=caveRocks[(i/11)%caveRocks.Length];var size=mesh.bounds.size;
            var boulder=new GameObject("Embedded cavern boulder");boulder.AddComponent<MeshFilter>().sharedMesh=mesh;
            boulder.AddComponent<MeshRenderer>().sharedMaterial=rock;
            boulder.transform.SetParent(parent,false);
            boulder.transform.position=path[i].p+across*(sideSign*3.6f)+Vector3.up*(.55f+(i%3)*.45f);
            boulder.transform.localScale=new Vector3(1.3f/Mathf.Max(.001f,size.x),1.1f/Mathf.Max(.001f,size.y),1.2f/Mathf.Max(.001f,size.z));
            boulder.transform.rotation=Quaternion.Euler((i*17)%37,(i*47)%180,(i*13)%41);
        }
        // A warm glimmer marks the two recesses even when the chamber is dark.
        foreach(int i in new[]{175,138}){
            var tangent=path[i+1].p-path[i-1].p;tangent.y=0;tangent.Normalize();
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            var glow=new GameObject("Side recess warm glimmer");glow.transform.SetParent(parent,false);
            glow.transform.position=path[i].p+across*4.8f+Vector3.up*2.3f;
            var light=glow.AddComponent<Light>();light.type=LightType.Point;light.range=7f;
            light.intensity=1.4f;light.color=new Color(1f,.55f,.2f);light.shadows=LightShadows.None;
            var shaft=GameObject.CreatePrimitive(PrimitiveType.Cylinder);shaft.name="Refuge marker stand";
            shaft.transform.SetParent(parent,false);shaft.transform.position=path[i].p+across*5.65f+Vector3.up*1.06f;
            shaft.transform.localScale=new Vector3(.08f,.5f,.08f);shaft.GetComponent<Renderer>().sharedMaterial=wood;
            Object.Destroy(shaft.GetComponent<Collider>());
            var flame=GameObject.CreatePrimitive(PrimitiveType.Sphere);flame.name="Glowing refuge marker";
            flame.transform.SetParent(parent,false);flame.transform.position=path[i].p+across*5.65f+Vector3.up*1.65f;
            flame.transform.localScale=new Vector3(.14f,.25f,.14f);
            var renderer=flame.GetComponent<Renderer>();renderer.sharedMaterial=rock;
            var properties=new MaterialPropertyBlock();properties.SetColor("_BaseColor",new Color(1f,.38f,.06f));
            properties.SetColor("_EmissionColor",new Color(1.7f,.45f,.05f));renderer.SetPropertyBlock(properties);
            Object.Destroy(flame.GetComponent<Collider>());
        }
        var eventRoot=new GameObject("Cave rolling boulder encounter");eventRoot.transform.SetParent(parent,false);
        eventRoot.AddComponent<AadthiCaveRollingBoulder>().Setup(path.ConvertAll(s=>s.p).ToArray(),rock);
    }
}

// One side of the floor is struck after a visible warning; the opposite side stays clear.
public sealed class AadthiCaveRockfall : MonoBehaviour
{
    Vector3 target; Material material; AadthiHeroMovement hero; JungleHealth health;
    bool triggered, impacted; float elapsed; GameObject stone; AudioSource source; AudioClip rumble;
    public void Setup(Vector3 centre, Material m) { target=centre+new Vector3(0,0,1.65f);material=m; }
    void Start() {
        hero=FindFirstObjectByType<AadthiHeroMovement>();health=hero?hero.GetComponent<JungleHealth>():null;
        source=gameObject.AddComponent<AudioSource>();source.spatialBlend=.8f;source.maxDistance=22;source.volume=.55f;
        const int rate=22050;var samples=new float[rate];var random=new System.Random(191);float smooth=0;
        for(int i=0;i<samples.Length;i++){smooth=smooth*.96f+((float)random.NextDouble()*2-1)*.04f;samples[i]=smooth*Mathf.Sin(Mathf.PI*i/samples.Length)*2;}
        rumble=AudioClip.Create("Cave ceiling rumble",samples.Length,1,rate,false);rumble.SetData(samples,0);source.clip=rumble;
    }
    void Update() {
        if(!hero)return;
        if(!triggered) {
            Vector3 delta=hero.transform.position-target;
            if(Mathf.Abs(delta.x)>6 || Mathf.Abs(delta.z)>4 || Mathf.Abs(delta.y)>3)return;
            triggered=true;transform.position=target;source.Play();
            var meshes=Resources.LoadAll<Mesh>("ForestCave/MossRocks");
            if(meshes.Length>0){
                var m=meshes[0];var s=m.bounds.size;stone=new GameObject("Falling cave stone");
                stone.AddComponent<MeshFilter>().sharedMesh=m;stone.AddComponent<MeshRenderer>().sharedMaterial=material;
                stone.transform.localScale=new Vector3(1.25f/Mathf.Max(.001f,s.x),1.05f/Mathf.Max(.001f,s.y),1.15f/Mathf.Max(.001f,s.z));
            } else {
                stone=GameObject.CreatePrimitive(PrimitiveType.Sphere);stone.name="Falling cave stone";
                stone.transform.localScale=new Vector3(1.25f,1.05f,1.15f);stone.GetComponent<Renderer>().sharedMaterial=material;
                Destroy(stone.GetComponent<Collider>());
            }
            stone.transform.SetParent(transform,false);
        }
        elapsed+=Time.deltaTime;
        if(stone) {
            float fall=Mathf.Clamp01((elapsed-1.6f)/.45f);stone.transform.position=target+Vector3.up*Mathf.Lerp(4f,.55f,fall*fall);
            stone.transform.Rotate(40*Time.deltaTime,0,70*Time.deltaTime);
            if(fall>=1 && !impacted) {
                impacted=true;source.Play();Vector3 d=hero.transform.position-target;d.y=0;
                if(d.magnitude<1f&&health&&!health.IsDefeated)health.DamageImpact(health.maximumHealth*.12f);
            }
            if(elapsed>5f)Destroy(stone);
        }
    }
    void OnGUI() {
        if(triggered&&!impacted&&elapsed<2.1f) {
            var style=new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(Screen.width*.5f-170,50,340,38),"ROCKFALL — MOVE ASIDE",style);
        }
    }
    void OnDestroy(){if(rumble)Destroy(rumble);}
}

