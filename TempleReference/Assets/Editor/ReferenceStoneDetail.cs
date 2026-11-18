using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class ReferenceStoneDetail
{
    static Transform root;
    static Material stone,edge,shadow;
    static int serial;
    static GameObject P(string n,Vector3 p,Vector3 s,Material m,PrimitiveType type=PrimitiveType.Cube) {
        var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(root,false);o.transform.localPosition=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;o.isStatic=true;return o;
    }
    static void B(string n,float x,float y,float z,float w,float h,float d,Material m){P(n,new Vector3(x,y,z),new Vector3(w,h,d),m);}
    static void MeshPart(string n,Vector3 p,List<Vector3> v,List<int> triangles,List<Vector2> uv,Material material) {
        var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,"Assets/Temple/Ancient/ReferenceDetail_"+(serial++)+".asset");
        var o=new GameObject(n);o.transform.SetParent(root,false);o.transform.localPosition=p;o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;o.isStatic=true;
    }
    static void Ring(string name,Vector3 at,float radius,float tube,Material m,int segments=48) {
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();const int sides=8;
        for(int i=0;i<=segments;i++)for(int j=0;j<=sides;j++) {
            float a=i*Mathf.PI*2/segments,b=j*Mathf.PI*2/sides;
            v.Add(new Vector3(Mathf.Cos(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(b)*tube));uv.Add(new Vector2(i/(float)segments,j/(float)sides));
            if(i<segments&&j<sides){int k=i*(sides+1)+j;t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}
        }MeshPart(name,at,v,t,uv,m);
    }
    static void Lotus(float x,float y,float z,float radius) {
        for(int j=0;j<12;j++) {
            float a=j*Mathf.PI/6;var o=P("Lotus relief petal",new Vector3(x+Mathf.Cos(a)*radius*.55f,y+Mathf.Sin(a)*radius*.55f,z),new Vector3(radius*.8f,radius*.26f,.10f),edge,PrimitiveType.Sphere);o.transform.localRotation=Quaternion.Euler(0,0,j*30);
        }
        P("Lotus stone boss",new Vector3(x,y,z-.05f),new Vector3(radius*.5f,radius*.5f,.15f),stone,PrimitiveType.Sphere);
    }
    static void Column(float x,float z) {
        B("Pillar square foot",x,3.65f,z,1.5f,.5f,1.5f,edge);
        B("Pillar carved pedestal",x,4.3f,z,1.15f,.9f,1.15f,stone);
        Lotus(x,4.3f,z-.59f,.36f);
        // Turned shaft: alternating lotus necks, octagonal drums and deeply cut collars.
        float[] heights={4.75f,4.85f,5.05f,5.18f,5.3f,5.5f,5.65f,8.0f,8.15f,8.3f,8.6f,8.75f,8.9f,9.0f};
        float[] radii={.51f,.60f,.60f,.43f,.39f,.50f,.35f,.35f,.49f,.49f,.39f,.60f,.60f,.43f};
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();const int n=32;
        for(int row=0;row<heights.Length;row++)for(int j=0;j<=n;j++) {
            float a=j*Mathf.PI*2/n;float r=radii[row]*(1+.045f*Mathf.Cos(a*8));
            v.Add(new Vector3(r*Mathf.Cos(a),heights[row],r*Mathf.Sin(a)));uv.Add(new Vector2(j/(float)n,heights[row]*.3f));
            if(row<heights.Length-1&&j<n){int k=row*(n+1)+j;t.AddRange(new[]{k,k+n+1,k+1,k+1,k+n+1,k+n+2});}
        }MeshPart("Fluted stone pillar",new Vector3(x,0,z),v,t,uv,stone);
        for(int y=0;y<3;y++)B("Carved capital corbel",x,9.1f+y*.25f,z,1.0f+y*.65f,.25f,1.1f+y*.24f,edge);
    }
    static void Wheel(float x,float y,float z) {
        Ring("Chariot wheel outer carved rim",new Vector3(x,y,z),1.65f,.16f,edge);
        Ring("Chariot wheel inner bead",new Vector3(x,y,z-.07f),1.35f,.075f,stone);
        for(int i=0;i<24;i++) {
            float a=i*Mathf.PI/12;var spoke=P("Chariot carved spoke",new Vector3(x+Mathf.Cos(a)*.83f,y+Mathf.Sin(a)*.83f,z),new Vector3(1.3f,.115f,.18f),edge);spoke.transform.localRotation=Quaternion.Euler(0,0,i*15);
        }
        Lotus(x,y,z-.12f,.44f);
    }
    public static void Apply() {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(!scene.path.EndsWith("AncientForestRuins.unity"))throw new System.Exception("Open AncientForestRuins.unity before applying reference detail");
        var architecture=GameObject.Find("ANCIENT HINDU TEMPLE • 180m precinct");
        var previous=GameObject.Find("Reference-style carved stone detail");if(previous)Object.DestroyImmediate(previous);
        root=new GameObject("Reference-style carved stone detail").transform;root.SetParent(architecture.transform,false);
        stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/Aged granite.mat");edge=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/Worn carved stone.mat");shadow=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/Deep stone recess.mat");
        var panels=new List<Vector3>();var sizes=new List<Vector3>();
        int removed=0;
        foreach(var tr in architecture.GetComponentsInChildren<Transform>()) {
            if(tr.name=="Relief niche shadow") {panels.Add(tr.localPosition);sizes.Add(tr.localScale);}
            if(tr.name=="Stone guardian torso"||tr.name=="Stone guardian head"||tr.name=="Carved headdress"||tr.name=="Guardian arm relief"||tr.name=="Guardian leg relief"||tr.name=="Relief niche shadow"||tr.name=="Relief lotus pedestal") {Object.DestroyImmediate(tr.gameObject);removed++;}
        }
        // Replace primitive humanoids with framed architectural floral panels.
        for(int i=0;i<panels.Count;i++) {
            var p=panels[i];float w=sizes[i].x,h=sizes[i].y;
            B("Recessed carved stone panel",p.x,p.y,p.z,w,h,.10f,stone);
            for(int side=-1;side<=1;side+=2)B("Panel stone jamb",p.x+side*w*.56f,p.y,p.z-.06f,w*.13f,h,.25f,edge);
            B("Panel carved lintel",p.x,p.y+h*.51f,p.z-.06f,w*1.3f,h*.10f,.35f,edge);
            B("Panel carved sill",p.x,p.y-h*.5f,p.z-.06f,w*1.3f,h*.08f,.35f,edge);
            Lotus(p.x,p.y,p.z-.13f,w*.36f);
        }
        foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))if(tr.name=="Deep irregular stone fracture"||tr.name=="Gateway weathered block seam")Object.DestroyImmediate(tr.gameObject);
        // Low chariot mandapam based on the supplied second reference.
        const float cx=39,cz=-6,wid=34,dep=24;
        float[] widths={36,35.4f,34.4f,35.1f,34.5f,35.4f,34.7f,34};
        for(int i=0;i<widths.Length;i++)B("Adhisthana moulded stone course",cx,.24f+i*.42f,cz,widths[i],.42f,dep+widths[i]-wid, i%3==0?edge:stone);
        for(int i=0;i<20;i++) {
            float x=cx-16+i*1.68f;
            B("Plinth recessed relief panel",x,1.8f,cz-dep/2-.60f,1.32f,.74f,.10f,shadow);
            Lotus(x,1.8f,cz-dep/2-.68f,.28f);
        }
        for(int a=0;a<7;a++)for(int b=0;b<4;b++)Column(cx+(a-3)*4.8f,cz+(b-1.5f)*6.3f);
        B("Mandapam granite ceiling",cx,10.1f,cz,wid,1,dep,stone);
        for(int band=0;band<5;band++)B("Deep layered roof cornice",cx,10.5f+band*.24f,cz,wid+1+(band%2)*.6f,.24f,dep+1+(band%2)*.6f,band%2==0?edge:stone);
        B("Weathered temple parapet",cx,12.4f,cz,wid-.5f,1.6f,dep-.5f,stone);
        B("Parapet upper coping",cx,13.25f,cz,wid,.3f,dep,edge);
        for(int i=0;i<35;i++) {
            float x=cx-17+i;
            B("Cornice dentil",x,10.4f,cz-dep/2-.7f,.45f,.45f,.5f,edge);
        }
        for(int i=0;i<9;i++) {
            float x=cx-15+i*3.75f;
            B("Roof ornamental shrine base",x,13.6f,cz-dep/2+.4f,1.9f,.4f,1.6f,edge);
            Ring("Roof horseshoe ornament",new Vector3(x,14.3f,cz-dep/2+.4f),.65f,.16f,edge,24);
            Lotus(x,14.3f,cz-dep/2+.25f,.37f);
            P("Lotus roof finial",new Vector3(x,15.1f,cz-dep/2+.4f),new Vector3(.34f,.58f,.34f),edge,PrimitiveType.Sphere);
        }
        Wheel(cx-11,1.8f,cz-dep/2-1.2f);Wheel(cx+11,1.8f,cz-dep/2-1.2f);
        for(int step=0;step<13;step++)B("Mandapam broad entry stair",cx,.12f+step*.13f,cz-dep/2-7+step*.48f,7,.24f+step*.26f,.54f,edge);
        for(int side=-1;side<=1;side+=2) {
            for(int step=0;step<13;step++)B("Carved stair balustrade",cx+side*4,.45f+step*.26f,cz-dep/2-7+step*.48f,.7f,.85f,.54f,stone);
            Ring("Stair volute",new Vector3(cx+side*4,.9f,cz-dep/2-7.3f),.65f,.16f,edge);
        }
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Temple/Ancient/CarvedStoneMandapam.prefab");
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("REFERENCE_DETAIL_OK: removed "+removed+" unwanted primitive figure parts; added carved mandapam and floral panels.");
    }
    public static void Capture() {
        var c=Camera.main;Vector3 position=c.transform.position;Quaternion rotation=c.transform.rotation;float fov=c.fieldOfView;
        c.transform.position=new Vector3(122,30,-79);c.transform.LookAt(new Vector3(63,13,-5));c.fieldOfView=54;
        AncientTempleBuilder.Capture();System.IO.File.Copy("AncientTemplePreview.png","CarvedMandapamPreview.png",true);
        c.transform.position=position;c.transform.rotation=rotation;c.fieldOfView=fov;
    }
}
