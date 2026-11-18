using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public static class TempleBuilder
{
    static Transform root;
    static Material stone, trim, dark, roof, green, bark;
    static Material Mat(string name, Color c, float metallic=0) {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=name; m.color=c;
        m.SetFloat("_Metallic",metallic); m.SetFloat("_Smoothness",.28f);
        AssetDatabase.CreateAsset(m,"Assets/Temple/Materials/"+name+".mat"); return m;
    }
    static GameObject Shape(string name, Vector3 p, Vector3 s, Material m, PrimitiveType type=PrimitiveType.Cube) {
        var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(root,false); g.transform.localPosition=p; g.transform.localScale=s; g.GetComponent<Renderer>().sharedMaterial=m; return g;
    }
    static void Box(string n,float x,float y,float z,float w,float h,float d,Material m) {Shape(n,new Vector3(x,y,z),new Vector3(w,h,d),m);}
    static void Column(float x,float z,float bottom,float height,float width=.6f) {
        Box("Carved plinth",x,bottom+.22f,z,width*1.8f,.44f,width*1.8f,trim);
        Box("Pillar shaft",x,bottom+height/2,z,width,height,width,stone);
        Box("Pillar inset",x,bottom+height/2,z-width/2-.015f,width*.52f,height*.7f,.06f,trim);
        Box("Lotus capital",x,bottom+height-.18f,z,width*1.8f,.36f,width*1.8f,trim);
    }
    static void Tower(float x,float z,float width,float bottom,float height) {
        Box("Sanctum",x,bottom+height*.35f,z,width,height*.7f,width*.85f,stone);
        for(int k=0;k<4;k++) {
            float xx=x+(k-1.5f)*width*.24f;
            Box("Sanctum pilaster",xx,bottom+height*.35f,z-width*.43f,width*.055f,height*.67f,.32f,trim);
        }
        Box("Sanctum cornice",x,bottom+height*.7f,z,width*1.15f,.4f,width,trim);
        for(int i=0;i<7;i++) {
            float w=width*(1.13f-i*.135f), y=bottom+height*.72f+i*height*.042f;
            Box("Stepped vimana roof",x,y,z,w,height*.045f,w*.88f,roof);
            Box("Gilded roof course",x,y+.16f,z,w*1.04f,.13f,w*.92f,trim);
            for(int j=-1;j<=1;j++) Box("Roof ornament",x+j*w*.33f,y+.3f,z-w*.44f,.23f,.25f,.25f,trim);
        }
        Shape("Crown finial",new Vector3(x,bottom+height*1.04f,z),new Vector3(.45f,1.5f,.45f),trim,PrimitiveType.Sphere);
        Box("Flagstaff",x,bottom+height*1.13f,z,.09f,2.2f,.09f,trim);
        var flag=Shape("Saffron pennant",new Vector3(x+.5f,bottom+height*1.17f,z),new Vector3(1,.48f,.04f),roof);
        flag.transform.localRotation=Quaternion.Euler(0,0,-15);
    }
    [MenuItem("Temple/Build Reference Temple")]
    public static void Build() {
        System.IO.Directory.CreateDirectory("Assets/Temple/Materials");
        System.IO.Directory.CreateDirectory("Assets/Temple/Scenes");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject("REFERENCE TEMPLE • editable architecture").transform;
        stone=Mat("Warm sandstone",new Color(.55f,.29f,.13f)); trim=Mat("Antique gold",new Color(.79f,.51f,.19f),.45f);
        dark=Mat("Recessed stone",new Color(.16f,.085f,.045f)); roof=Mat("Terracotta",new Color(.4f,.17f,.065f));
        green=Mat("Olive foliage",new Color(.19f,.27f,.055f)); bark=Mat("Tree bark",new Color(.12f,.075f,.028f));
        Box("Courtyard earth",0,-.3f,0,130,.5f,110,dark);
        Box("Temple foundation",0,.65f,9,79,1.3f,39,stone);
        for(int i=0;i<4;i++) Box("Foundation molding",0,.3f+i*.36f,9,80-i*.4f,.15f,40-i*.4f,trim);
        for(int side=-1;side<=1;side+=2) {
            Box("Colonnade rear wall",side*24,4.4f,13,29,6,1.3f,stone);
            Box("Colonnade roof",side*24,7.8f,4,30,.6f,19,stone);
            Box("Colonnade golden fascia",side*24,7.42f,-5.1f,30,.34f,.6f,trim);
            for(int j=0;j<12;j++) Column(side*(10.5f+j*2.5f),-4.5f,1.4f,5.8f);
            Tower(side*20,11,12,7.9f,12);
            Tower(side*33,19,8,7.9f,8);
            Tower(side*12,25,9,8,16);
            Tower(side*21,-2,5,7.9f,4);
            Column(side*34,-9,1.4f,23,1.05f);
            Shape("Pillar crown",new Vector3(side*34,25,-9),new Vector3(1.3f,2.4f,1.3f),trim,PrimitiveType.Sphere);
            Column(side*14,-7,1.4f,17,.85f);
            // Forecourt lamps.
            for(int j=0;j<4;j++) {
                float z=-15-j*5;
                Shape("Oil bowl",new Vector3(side*10,1,z),new Vector3(.8f,.2f,.8f),trim,PrimitiveType.Sphere);
                var lamp=new GameObject("Warm oil lamp"); lamp.transform.parent=root; lamp.transform.position=new Vector3(side*10,1.35f,z);
                var l=lamp.AddComponent<Light>(); l.type=LightType.Point; l.color=new Color(1,.43f,.1f); l.intensity=2; l.range=4;
            }
        }
        Tower(0,13,17,7.9f,22);
        Box("Entrance hall",0,5,0,17,7.4f,12,stone);
        Box("Entrance shadow",0,4.6f,-6.05f,4.6f,5.7f,.1f,dark);
        for(int side=-1;side<=1;side+=2) {Column(side*3.1f,-6.5f,1.4f,6.4f,.9f); Column(side*7,-6.5f,1.4f,6.4f,.85f);}
        Box("Door lintel",0,7.3f,-6.4f,7.4f,.7f,1,trim);
        Box("Entrance entablature",0,8.5f,-.5f,19,.65f,14,trim);
        for(int i=0;i<12;i++) Box("Broad entrance stair",0,.08f+i*.12f,-15+i*.65f,15,.16f+i*.24f,.72f,stone);
        Box("Processional path",0,.015f,-30,5,.1f,30,trim);
        for(int j=0;j<12;j++) Box("Path paving",0,.08f,-44+j*2.5f,4.8f,.05f,2.35f,stone);
        // Sun medallion on the central tower.
        var sun=Shape("Sun medallion",new Vector3(0,20,5.58f),new Vector3(3.3f,3.3f,.24f),trim,PrimitiveType.Sphere);
        for(int i=0;i<16;i++) {
            float a=i*Mathf.PI/8; var ray=Shape("Sun ray",new Vector3(Mathf.Sin(a)*2.1f,20+Mathf.Cos(a)*2.1f,5.6f),new Vector3(.2f,.9f,.18f),trim);
            ray.transform.localRotation=Quaternion.Euler(0,0,-i*22.5f);
        }
        Random.InitState(18);
        Shape("Courtyard tree trunk",new Vector3(12,2.6f,-16),new Vector3(.95f,2.6f,.95f),bark,PrimitiveType.Cylinder);
        for(int i=0;i<28;i++) {
            Vector3 p=new Vector3(12+Random.Range(-4f,4f),Random.Range(5f,7.1f),-16+Random.Range(-2.3f,2.3f));
            Shape("Leaf canopy",p,new Vector3(Random.Range(2.3f,4f),Random.Range(1.7f,3f),2.8f),green,PrimitiveType.Sphere);
        }
        var light=new GameObject("Late afternoon sun").AddComponent<Light>(); light.type=LightType.Directional; light.color=new Color(1,.76f,.47f); light.intensity=2.1f; light.shadows=LightShadows.Soft; light.transform.rotation=Quaternion.Euler(32,-32,0);
        RenderSettings.ambientMode=AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.5f,.39f,.27f); RenderSettings.ambientEquatorColor=new Color(.3f,.23f,.16f); RenderSettings.ambientGroundColor=new Color(.12f,.09f,.06f);
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.47f,.34f,.21f); RenderSettings.fogMode=FogMode.Exponential; RenderSettings.fogDensity=.004f;
        var camera=new GameObject("Main Camera").AddComponent<Camera>(); camera.tag="MainCamera"; camera.transform.position=new Vector3(0,16,-79); camera.transform.LookAt(new Vector3(0,12,7)); camera.fieldOfView=53; camera.farClipPlane=300; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=RenderSettings.fogColor;
        camera.gameObject.AddComponent<AudioListener>();
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Temple/Temple.prefab");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/ReferenceTemple.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Temple/Scenes/ReferenceTemple.unity",true)};
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=root.gameObject;
        if(SceneView.lastActiveSceneView!=null) SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("TEMPLE_BUILD_OK: "+root.childCount+" editable architectural elements");
    }
    public static void Capture() {
        var c=Camera.main; var rt=new RenderTexture(1600,1000,24); c.targetTexture=rt; c.Render();
        RenderTexture.active=rt; var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1600,1000),0,0); tex.Apply();
        System.IO.File.WriteAllBytes("TemplePreview.png",tex.EncodeToPNG()); c.targetTexture=null; RenderTexture.active=null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
}
