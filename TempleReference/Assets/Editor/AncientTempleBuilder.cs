using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;

// An independent scene: rebuilding never replaces the earlier ReferenceTemple asset.
public static class AncientTempleBuilder
{
    static Transform root;
    static Material stone,edge,recess,carving,red,plaster,earth,moss;
    static Material Material(string name,Color color,string source=null) {
        string path="Assets/Temple/Ancient/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { var old=source==null?null:AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/"+source+".mat"); m=old?new Material(old):new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path); }
        m.color=color;m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.12f);return m;
    }
    static GameObject P(string name,Vector3 p,Vector3 scale,Material m,PrimitiveType kind=PrimitiveType.Cube) {
        var g=GameObject.CreatePrimitive(kind);g.name=name;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;g.isStatic=true;return g;
    }
    static void B(string name,float x,float y,float z,float w,float h,float d,Material m) {P(name,new Vector3(x,y,z),new Vector3(w,h,d),m);}
    static void Frustum(string name,float x,float z,float y,float w,float d,float topw,float topd,float h,Material mat) {
        Vector3[] v={new Vector3(-w/2,0,-d/2),new Vector3(w/2,0,-d/2),new Vector3(w/2,0,d/2),new Vector3(-w/2,0,d/2),new Vector3(-topw/2,h,-topd/2),new Vector3(topw/2,h,-topd/2),new Vector3(topw/2,h,topd/2),new Vector3(-topw/2,h,topd/2)};
        int[] faces={0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0,4,7,6,4,6,5,0,1,2,0,2,3};
        // Unshared vertices keep the dressed-stone planes sharp.
        var vv=new List<Vector3>();var tt=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<faces.Length;i++){vv.Add(v[faces[i]]);tt.Add(i);uv.Add(new Vector2(v[faces[i]].x*.15f,v[faces[i]].y*.15f+v[faces[i]].z*.15f));}
        var mesh=new Mesh();mesh.SetVertices(vv);mesh.SetTriangles(tt,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,"Assets/Temple/Ancient/"+name+"_"+x+"_"+z+"_"+y+".asset");
        var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.localPosition=new Vector3(x,y,z);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.isStatic=true;
    }
    static void Pillar(float x,float z,float y,float h,float w=1) {
        B("Granite pillar plinth",x,y+.3f,z,w*1.65f,.6f,w*1.65f,edge);
        B("Square carved shaft",x,y+h/2,z,w,h,w,stone);
        B("Pillar recessed panel",x,y+h*.50f,z-w*.51f,w*.55f,h*.55f,.04f,recess);
        P("Octagonal neck",new Vector3(x,y+h-.65f,z),new Vector3(w*.7f,.45f,w*.7f),edge,PrimitiveType.Cylinder);
        B("Corbel capital",x,y+h,z,w*2.2f,.45f,w*1.5f,edge);
        B("Corbel upper bracket",x,y+h+.3f,z,w*2.7f,.25f,w*1.7f,stone);
    }
    static void Figure(float x,float y,float z,float s) {
        // Architectural floral relief; never substitute capsule figures for carved statues.
        B("Floral relief backing",x,y+s*.85f,z,s*.8f,s*1.65f,.12f,stone);
        B("Relief lotus pedestal",x,y,z-.15f,s,.15f*s,.5f*s,edge);
        for(int side=-1;side<=1;side+=2) {
            B("Carved niche jamb",x+side*s*.43f,y+s*.85f,z-.1f,s*.14f,s*1.8f,s*.3f,edge);
        }
        B("Carved niche lintel",x,y+s*1.8f,z-.1f,s*1.1f,s*.18f,s*.4f,edge);
        for(int i=0;i<8;i++) {
            float a=i*Mathf.PI/4;
            var petal=P("Carved lotus petal",new Vector3(x+Mathf.Sin(a)*s*.18f,y+s*.9f+Mathf.Cos(a)*s*.18f,z-.16f),new Vector3(s*.14f,s*.31f,s*.08f),carving,PrimitiveType.Sphere);
            petal.transform.localRotation=Quaternion.Euler(0,0,-i*45);
        }
    }
    static void Kudu(float x,float y,float z,float s) {
        // Horseshoe-like dormer silhouette with recessed centre and lotus finial.
        P("Kudu stone arch",new Vector3(x,y,z),new Vector3(s,s*1.1f,.32f),edge,PrimitiveType.Sphere);
        P("Kudu recessed eye",new Vector3(x,y-.07f*s,z-.18f),new Vector3(s*.55f,s*.66f,.12f),recess,PrimitiveType.Sphere);
        B("Kudu sill",x,y-s*.48f,z,s*1.3f,.18f,.5f,edge);
        P("Kudu lotus",new Vector3(x,y+s*.58f,z),new Vector3(s*.2f,s*.3f,s*.2f),carving,PrimitiveType.Sphere);
    }
    static void Gopuram(float x,float z,float scale,int levels,string label) {
        float w=32*scale,d=17*scale,baseH=12*scale;
        float door=7*scale;
        for(int side=-1;side<=1;side+=2) {
            float px=x+side*(w+door)/4;
            B(label+" gateway pier",px,baseH/2,z,(w-door)/2,baseH,d,stone);
            for(int k=0;k<4;k++) B("Gateway basement courses",px,.25f+k*.45f*scale,z,(w-door)/2+.4f*scale,.25f*scale,d+.6f*scale,edge);
            Pillar(x+side*(door/2+1.2f*scale),z-d/2-.4f*scale,1*scale,9*scale,1.1f*scale);
            Figure(x+side*(w*.34f),1.5f*scale,z-d/2-.1f,3*scale);
        }
        B("Massive gateway lintel",x,baseH-.9f*scale,z,door,1.8f*scale,d,edge);
        B("Gateway cornice",x,baseH+.2f*scale,z,w+2*scale,.8f*scale,d+2*scale,edge);
        for(int tier=0;tier<levels;tier++) {
            float y=baseH+1*scale+tier*3.9f*scale;
            float tw=(32-tier*2.15f)*scale,td=(17-tier*.85f)*scale;
            Frustum(label+" taper tier "+tier,x,z,y,tw,td,tw-1.6f*scale,td-.7f*scale,3.3f*scale,stone);
            B("Deep projecting kapota",x,y+3.25f*scale,z,tw+.9f*scale,.42f*scale,td+1.1f*scale,edge);
            B("Dark cornice undercut",x,y+2.9f*scale,z,tw+.7f*scale,.17f*scale,td+.9f*scale,recess);
            int bays=Mathf.Max(3,9-tier/2);
            for(int j=0;j<bays;j++) {
                float xx=x+(j-(bays-1)/2f)*(tw-2*scale)/bays;
                Figure(xx,y+.2f*scale,z-td/2-.12f,1.05f*scale);
                Kudu(xx,y+2.55f*scale,z-td/2-.3f*scale,.72f*scale);
                B("Tier miniature pilaster",xx+tw/bays*.46f,y+1.2f*scale,z-td/2,.18f*scale,2.1f*scale,.5f*scale,edge);
            }
            // Corner pavilion crowns are characteristic of the stacked temple storeys.
            foreach(int side in new[]{-1,1}) {
                B("Corner shrine",x+side*(tw/2-.6f*scale),y+1.3f*scale,z,.8f*scale,2.5f*scale,td+.5f*scale,edge);
                Kudu(x+side*(tw/2-.5f*scale),y+2.2f*scale,z-td/2-.4f*scale,.85f*scale);
            }
        }
        float top=baseH+1*scale+levels*3.9f*scale,topW=(34-levels*2.15f)*scale;
        B("Crown base",x,top,z,topW,1*scale,8*scale,edge);
        var ridge=P("Barrel shala crown",new Vector3(x,top+1.2f*scale,z),new Vector3(4.4f*scale,topW/2,4.4f*scale),stone,PrimitiveType.Cylinder);ridge.transform.localRotation=Quaternion.Euler(0,0,90);
        for(int i=0;i<7;i++)P("Stone kalasha finial",new Vector3(x+(i-3)*topW/8,top+3.6f*scale,z),new Vector3(.7f*scale,1.2f*scale,.7f*scale),edge,PrimitiveType.Capsule);
    }
    static void Mandapam(float x,float z,float w,float d) {
        for(int i=0;i<4;i++)B("Mandapam stepped plinth",x,.25f+i*.35f,z,w+2-i*.4f,.35f,d+2-i*.4f,edge);
        for(int a=0;a<7;a++)for(int b=0;b<5;b++)Pillar(x+(a-3)*(w-4)/6,z+(b-2)*(d-4)/4,1.4f,7,.8f);
        B("Heavy granite mandapam roof",x,9.1f,z,w,1,d,stone);B("Mandapam roof drip course",x,9.7f,z,w+1,.35f,d+1,edge);
        for(int i=0;i<6;i++)B("Mandapam entry stairs",x,.1f+i*.12f,z-d/2-3+i*.45f,10,.2f+i*.23f,.55f,edge);
    }
    public static void Build() {
        System.IO.Directory.CreateDirectory("Assets/Temple/Ancient");
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject("ANCIENT HINDU TEMPLE • 180m precinct").transform;
        stone=Material("Aged granite",new Color(.43f,.40f,.32f),"Warm sandstone");edge=Material("Worn carved stone",new Color(.57f,.53f,.43f),"Warm sandstone");
        carving=Material("Sculpture granite",new Color(.50f,.48f,.40f),"Warm sandstone");recess=Material("Deep stone recess",new Color(.18f,.18f,.15f));
        red=Material("Weathered oxide red",new Color(.40f,.16f,.105f),"Terracotta");plaster=Material("Aged limewash",new Color(.68f,.64f,.52f),"Warm sandstone");earth=Material("Earth and courtyard",new Color(.30f,.27f,.20f),"Recessed stone");moss=Material("Mossy stone",new Color(.27f,.30f,.17f),"Warm sandstone");
        B("Landscape",0,-.6f,35,350,1,340,earth);
        B("Sacred stone courtyard",0,-.03f,35,156,.15f,150,stone);
        // Pavement joints define human scale across the large precinct.
        for(int i=-19;i<=19;i++)B("Courtyard long paving joint",i*4,.055f,35,.045f,.025f,150,recess);
        for(int j=-10;j<=27;j++)B("Courtyard cross paving joint",0,.055f,j*4,156,.025f,.045f,recess);
        for(int side=-1;side<=1;side+=2) {
            B("Outer prakara wall",side*79,3,35,2.5f,6,150,stone);
            B("Prakara coping",side*79,6.3f,35,3.2f,.6f,152,edge);
            B("Entrance enclosure wall",side*49,3,-40,61,6,2.5f,stone);
            B("Entrance wall coping",side*49,6.2f,-40,61.8f,.6f,3.2f,edge);
            for(int i=0;i<25;i++)B("Faded red white temple wall stripe",side*(20+i*2.35f),3,-41.28f,1.15f,5.4f,.045f,i%2==0?red:plaster);
            for(int i=0;i<16;i++)Pillar(side*71,-29+i*8,0,5.7f,.8f);
            B("Covered circumambulatory corridor",side*73,6.5f,35,11,.7f,146,stone);
            Mandapam(side*44,29,28,32);
            Gopuram(side*79,40,.52f,6,"Side gopuram");
        }
        B("Rear enclosure wall",0,3,110,160,6,2.5f,stone);B("Rear coping",0,6.2f,110,161,.5f,3,edge);
        Gopuram(0,-40,1.12f,10,"Rajagopuram");
        Gopuram(0,20,.65f,7,"Inner gateway");
        Mandapam(0,55,35,35);
        // Inner sanctum vimana, visibly distinct from the entrance gopuram.
        B("Garbhagriha granite sanctuary",0,9,84,20,18,22,stone);
        B("Sanctum doorway shadow",0,5,72.9f,4,8,.08f,recess);
        for(int i=0;i<8;i++) {
            float w=23-i*2.25f,y=18+i*2.8f;
            Frustum("Sanctum vimana "+i,0,84,y,w,w,w-1.8f,w-1.8f,2.4f,stone);
            B("Vimana carved cornice",0,y+2.4f,84,w+.7f,.4f,w+.7f,edge);
            for(int j=-1;j<=1;j++)Kudu(j*w*.3f,y+1,84-w/2-.3f,.9f);
        }
        P("Sanctum octagonal crown",new Vector3(0,42,84),new Vector3(4,2.8f,4),edge,PrimitiveType.Sphere);
        P("Sanctum kalasha",new Vector3(0,45,84),new Vector3(1.3f,2.2f,1.3f),edge,PrimitiveType.Capsule);
        B("Bali peetam offering platform",0,1.1f,3,4,2.2f,4,edge);
        P("Dhwajastambha stone base",new Vector3(0,1.1f,-7),new Vector3(2.8f,1.1f,2.8f),edge,PrimitiveType.Cylinder);
        P("Temple flagstaff",new Vector3(0,10,-7),new Vector3(.35f,9,.35f),edge,PrimitiveType.Cylinder);
        // Sacred tank with descending stone steps in the southeast court.
        B("Temple tank dark water",47,.2f,80,30,.15f,32,recess);
        for(int step=0;step<5;step++) {
            float size=34-step*1.2f,y=.4f+step*.18f;
            foreach(int side in new[]{-1,1}) {B("Tank edge steps",47+side*size/2,y,80,1.2f,.3f,size,edge);B("Tank cross steps",47,y,80+side*size/2,size,.3f,1.2f,edge);}
        }
        // Reuse the leaf-and-branch garden, keeping the great gateway unobstructed.
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Temple/NaturalGarden.prefab");
        if(prefab) {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab);g.name="Ancient courtyard trees";g.transform.position=new Vector3(0,0,0);g.transform.localScale=Vector3.one*1.4f;
            foreach(var tr in g.GetComponentsInChildren<Transform>())if(tr.name.StartsWith("Weathered courtyard rock") || tr.name=="Courtyard grass")Object.DestroyImmediate(tr.gameObject);
            // Move garden to the side precincts so the entrance remains legible.
            g.transform.position=new Vector3(-85,0,45);
            var g2=Object.Instantiate(g);g2.name="Eastern sacred grove";g2.transform.position=new Vector3(91,0,66);
        }
        Random.InitState(734);
        for(int i=0;i<120;i++) {
            float side=i%2==0?-1:1,x=side*Random.Range(84f,130f),z=Random.Range(-55f,120f);
            P("Mossy scattered stone",new Vector3(x,.15f,z),new Vector3(Random.Range(.4f,1.7f),Random.Range(.3f,.9f),Random.Range(.4f,1.6f)),moss,PrimitiveType.Sphere);
        }
        // A few chips and stone seams break the perfect new construction surfaces.
        for(int i=0;i<65;i++) {
            float x=Random.Range(-16f,16f);if(Mathf.Abs(x)<4.2f)continue;
            B("Gateway weathered block seam",x,Random.Range(1f,11f),-49.6f,Random.Range(.4f,1.8f),.045f,.025f,recess);
        }
        var sun=new GameObject("Warm morning sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.8f;sun.color=new Color(1,.91f,.76f);sun.transform.rotation=Quaternion.Euler(32,-38,0);sun.shadows=LightShadows.Soft;sun.shadowBias=.025f;sun.shadowNormalBias=.2f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Evening sky.mat");RenderSettings.skybox=sky;RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.46f,.51f,.56f);RenderSettings.ambientEquatorColor=new Color(.34f,.33f,.29f);RenderSettings.ambientGroundColor=new Color(.17f,.15f,.11f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.00065f;RenderSettings.fogColor=new Color(.65f,.65f,.59f);
        QualitySettings.shadowDistance=260;QualitySettings.shadows=ShadowQuality.All;
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.position=new Vector3(86,47,-139);camera.transform.LookAt(new Vector3(0,22,15));camera.fieldOfView=53;camera.farClipPlane=650;camera.clearFlags=CameraClearFlags.Skybox;camera.gameObject.AddComponent<AudioListener>();
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Temple/Ancient/AncientTemple.prefab");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/AncientHinduTemple.unity");
        var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);scenes.Insert(0,new EditorBuildSettingsScene("Assets/Temple/Scenes/AncientHinduTemple.unity",true));EditorBuildSettings.scenes=scenes.ToArray();
        AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("ANCIENT_TEMPLE_BUILT: "+root.childCount+" elements; 158 x 150m enclosure; 56m gateway.");
    }
    public static void Capture() {
        ShaderUtil.allowAsyncCompilation=false;
        var c=Camera.main;var rt=new RenderTexture(1800,1200,24);c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var t=new Texture2D(1800,1200,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1800,1200),0,0);t.Apply();System.IO.File.WriteAllBytes("AncientTemplePreview.png",t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);
    }
}
