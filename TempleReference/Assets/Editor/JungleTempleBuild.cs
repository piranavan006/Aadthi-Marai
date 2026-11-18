using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

public static class JungleTempleBuild
{
    const string folder="Assets/Temple/Jungle/";
    static Material bark,leaf,stone,earth,moss;
    static Transform nature;
    static int meshSerial;
    static Material Mat(string name,Color color,string source=null) {
        var previous=source==null?null:AssetDatabase.LoadAssetAtPath<Material>(source);
        var m=previous?new Material(previous):new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);m.color=color;AssetDatabase.CreateAsset(m,folder+name+".mat");return m;
    }
    static GameObject Box(string name,Vector3 p,Vector3 s,Material material,Transform parent=null) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=material;g.isStatic=true;return g;
    }
    static void Tube(List<Vector3> verts,List<int> tris,List<Vector2> uv,Vector3 start,Vector3 mid,Vector3 end,float radius,float endRadius,int steps=9) {
        const int ring=8;int offset=verts.Count;
        for(int i=0;i<=steps;i++) {
            float t=i/(float)steps;Vector3 p=(1-t)*(1-t)*start+2*(1-t)*t*mid+t*t*end;
            Vector3 tangent=(2*(1-t)*(mid-start)+2*t*(end-mid)).normalized;Vector3 right=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.95f?Vector3.forward:Vector3.up).normalized;Vector3 up=Vector3.Cross(tangent,right);
            float r=Mathf.Lerp(radius,endRadius,t);
            for(int j=0;j<=ring;j++){float a=j*Mathf.PI*2/ring;verts.Add(p+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*r*(1+.09f*Mathf.Sin(j*3.7f+i)));uv.Add(new Vector2(j/(float)ring*2,t*Vector3.Distance(start,end)*.3f));if(i<steps&&j<ring){int k=offset+i*(ring+1)+j;tris.AddRange(new[]{k,k+1,k+ring+1,k+1,k+ring+2,k+ring+1});}}
        }
    }
    static void LeafQuad(List<Vector3> v,List<int> t,List<Vector2> uv,Vector3 p,Quaternion rotation,float length,float width) {
        int i=v.Count;Vector3 a=rotation*Vector3.right*width,b=rotation*Vector3.up*length;
        v.Add(p-a-b);v.Add(p+a-b);v.Add(p+a+b);v.Add(p-a+b);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
    }
    static Mesh SaveMesh(string name,List<Vector3> v,List<int> t,List<Vector2> uv) {
        var m=new Mesh();m.indexFormat=IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,folder+name+"_"+(meshSerial++)+".asset");return m;
    }
    static void MeshObject(string name,Mesh mesh,Material material,Transform parent) {
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.isStatic=true;
    }
    static GameObject TreeTemplate(int variant) {
        Random.InitState(780+variant);var root=new GameObject("Twisted ancient tree variant "+variant);
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();var lv=new List<Vector3>();var lt=new List<int>();var lu=new List<Vector2>();
        float height=Random.Range(37f,55f);Vector3 crown=new Vector3(Random.Range(-7,7),height,Random.Range(-5,5));
        Tube(v,t,uv,Vector3.zero,new Vector3(Random.Range(-4,4),height*.6f,Random.Range(-3,3)),crown,2.5f,.65f,16);
        for(int i=0;i<9;i++) {
            float a=i*2.4f;Vector3 end=new Vector3(Mathf.Cos(a)*Random.Range(13f,21f),height*Random.Range(.60f,.95f),Mathf.Sin(a)*Random.Range(13f,21f));
            Vector3 start=Vector3.Lerp(Vector3.zero,crown,Random.Range(.28f,.72f));
            Tube(v,t,uv,start,(start+end)/2+Vector3.down*Random.Range(2,7),end,Random.Range(.7f,1.3f),.23f,10);
            for(int j=0;j<4;j++) {
                Vector3 tip=end+new Vector3(Random.Range(-7,7),Random.Range(3,10),Random.Range(-7,7));
                Tube(v,t,uv,end,(end+tip)/2+new Vector3(Random.Range(-3,3),0,Random.Range(-3,3)),tip,.23f,.035f,6);
                if(variant!=1)for(int k=0;k<75;k++)LeafQuad(lv,lt,lu,tip+Vector3.Scale(Random.insideUnitSphere,new Vector3(5,3,5)),Random.rotation,Random.Range(.35f,.65f),Random.Range(.15f,.3f));
            }
        }
        for(int i=0;i<9;i++) {
            float a=i*2.4f;Vector3 end=new Vector3(Mathf.Cos(a)*Random.Range(6,10),.05f,Mathf.Sin(a)*Random.Range(6,10));Tube(v,t,uv,new Vector3(0,3,0),end*.3f+Vector3.up*.25f,end,.85f,.1f,8);
        }
        MeshObject("Curved trunk boughs and roots",SaveMesh("TreeBark"+variant,v,t,uv),bark,root.transform);
        if(lv.Count>0)MeshObject("Irregular jungle canopy",SaveMesh("TreeLeaves"+variant,lv,lt,lu),leaf,root.transform);
        var collider=root.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,height*.35f,0);collider.height=height*.7f;collider.radius=1.8f;
        root.SetActive(false);return root;
    }
    static Mesh Fern() {
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int frond=0;frond<9;frond++) {
            float angle=frond*2.4f;Vector3 dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));Vector3 side=Vector3.Cross(dir,Vector3.up);
            for(int j=1;j<15;j++) {
                float f=j/15f;Vector3 p=dir*f*2.9f+Vector3.up*(Mathf.Sin(f*Mathf.PI)*1.3f+.15f);float len=(1-f)*.65f+.08f;
                foreach(int s in new[]{-1,1}) {
                    Vector3 end=p+side*s*len+dir*.3f;Vector3 center=(p+end)/2;Vector3 axis=(end-p).normalized;Quaternion q=Quaternion.LookRotation(Vector3.up,axis);
                    LeafQuad(v,t,uv,center,q,Vector3.Distance(p,end)*.52f,.12f*(1-f)+.03f);
                }
            }
        }return SaveMesh("JungleFern",v,t,uv);
    }
    static float Height(float x,float z) {
        float outside=Mathf.SmoothStep(0,1,Mathf.InverseLerp(170,240,Mathf.Abs(x)));
        return -.25f+outside*(Mathf.PerlinNoise(x*.017f+7,z*.018f+2)*5);
    }
    static void LightAt(Vector3 p) {
        var g=new GameObject("Ancient warm oil lamp");g.transform.position=p;var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.63f,.28f);l.intensity=8;l.range=19;l.shadows=LightShadows.None;
    }
    public static void Build() {
        System.IO.Directory.CreateDirectory(folder);EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene("Assets/Temple/Scenes/GrandTempleRealism.unity");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/JungleTempleExplorer.unity");
        var temple=GameObject.Find("ANCIENT HINDU TEMPLE • 180m precinct");if(!temple)throw new System.Exception("Open GrandTempleRealism scene first");
        temple.transform.localScale=Vector3.one*2.2f;temple.name="MONUMENTAL TEMPLE • 350m precinct • enterable";
        var damage=GameObject.Find("Ruin damage and ancient forest");if(damage)damage.transform.localScale=Vector3.one*2.2f;
        foreach(var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())if(g.name=="Dense mature forest surrounding the ruins"||g.name=="Uneven forest landscape"||g.name.StartsWith("Grand outer stone forecourt"))Object.DestroyImmediate(g);
        var approach=GameObject.Find("Expanded pillared temple precinct");if(approach)foreach(var tr in approach.GetComponentsInChildren<Transform>())if(tr&&tr.name.StartsWith("Great approach hall"))Object.DestroyImmediate(tr.gameObject);
        stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Photographic/Scanned carved granite.mat");earth=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Photographic/Scanned forest earth.mat");
        bark=Mat("Damp ancient bark",new Color(.25f,.28f,.25f),"Assets/Temple/Photographic/Scanned carved granite.mat");bark.SetFloat("_Scale",.8f);
        leaf=Mat("Dark broad jungle foliage",new Color(.28f,.40f,.19f),"Assets/Temple/Materials/Living leaves.mat");leaf.SetFloat("_Cull",0);leaf.SetFloat("_Smoothness",.25f);
        moss=Mat("Damp moss",new Color(.16f,.23f,.10f),"Assets/Temple/Photographic/Scanned forest earth.mat");
        nature=new GameObject("Immersive jungle • roots vines ferns and canopy").transform;
        // Terrain stays close to the actual architecture footprint rather than dwarfing it.
        const int n=100;var vertices=new List<Vector3>();var triangles=new List<int>();var uvs=new List<Vector2>();
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){float px=-330+x*6.6f,pz=-260+z*6;vertices.Add(new Vector3(px,Height(px,pz),pz));uvs.Add(new Vector2(px*.1f,pz*.1f));if(x<n&&z<n){int k=z*(n+1)+x;triangles.AddRange(new[]{k,k+n+1,k+1,k+1,k+n+1,k+n+2});}}
        var terrainMesh=SaveMesh("Walkable jungle terrain",vertices,triangles,uvs);var ground=new GameObject("Jungle ground • collision enabled");ground.transform.SetParent(nature);ground.AddComponent<MeshFilter>().sharedMesh=terrainMesh;ground.AddComponent<MeshRenderer>().sharedMaterial=earth;ground.AddComponent<MeshCollider>().sharedMesh=terrainMesh;
        foreach(var tr in temple.GetComponentsInChildren<Transform>()) {
            if(tr.name=="Sacred stone courtyard")tr.gameObject.SetActive(false);
            if(tr.name=="Garbhagriha granite sanctuary"||tr.name=="Sanctum doorway shadow")Object.DestroyImmediate(tr.gameObject);
        }
        // Clear the central aisle of column shafts, pedestals and capitals, not the hall roofs.
        foreach(var tr in temple.GetComponentsInChildren<Transform>()) {
            var p=tr.position;
            if(Mathf.Abs(p.x)<2 && p.z>75&&p.z<165 && (tr.name.Contains("Pillar")||tr.name.Contains("pillar")||tr.name.Contains("capital")||tr.name.Contains("Corbel")||tr.name=="Square carved shaft"||tr.name=="Octagonal neck"))Object.DestroyImmediate(tr.gameObject);
        }
        // Hollow sanctuary with a real doorway and accessible interior.
        var inside=new GameObject("Enterable sanctuary • open door and interior").transform;
        Box("Sanctuary west stone wall",new Vector3(-21,21,185),new Vector3(2,42,48),stone,inside);
        Box("Sanctuary east stone wall",new Vector3(21,21,185),new Vector3(2,42,48),stone,inside);
        Box("Sanctuary rear stone wall",new Vector3(0,21,208),new Vector3(44,42,2),stone,inside);
        for(int side=-1;side<=1;side+=2)Box("Sanctuary entrance jamb",new Vector3(side*13.5f,21,162),new Vector3(17,42,2),stone,inside);
        Box("Sanctuary doorway lintel",new Vector3(0,30,162),new Vector3(10,24,2),stone,inside);
        Box("Sanctuary granite floor",new Vector3(0,2.9f,185),new Vector3(42,.5f,46),stone,inside);
        Box("Sanctuary ceiling",new Vector3(0,40,185),new Vector3(44,2,48),stone,inside);
        Box("Ancient offering altar",new Vector3(0,3.9f,198),new Vector3(4,1.6f,3.4f),stone,inside);
        // Continuous, visibly modelled aisle joins the mandapam floor and sanctuary threshold.
        Box("Central interior stone aisle",new Vector3(0,2.95f,142),new Vector3(8,.4f,44),stone,inside);
        for(int i=0;i<12;i++)Box("Inner hall threshold steps",new Vector3(0,.135f+i*.135f,74.5f+i*.72f),new Vector3(9,.27f+i*.27f,.90f),stone,inside);
        // Forest closes in around the temple. Clear the middle approach so it remains traversable.
        var templates=new GameObject[5];for(int i=0;i<5;i++)templates[i]=TreeTemplate(i);
        Random.InitState(482);int trees=0;
        for(int side=-1;side<=1;side+=2)for(int row=0;row<3;row++)for(int i=0;i<13;i++) {
            float x=side*(186+row*38+Random.Range(-11,11)),z=-180+i*34+Random.Range(-9,9);
            var tree=Object.Instantiate(templates[(i+row)%5],nature);tree.name="Ancient twisted jungle tree "+trees++;tree.transform.position=new Vector3(x,Height(x,z),z);tree.transform.localScale=Vector3.one*Random.Range(.85f,1.6f);tree.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);tree.SetActive(true);
        }
        for(int i=0;i<18;i++) {
            float x=-220+i*26,z=265+Random.Range(-10,26);var tree=Object.Instantiate(templates[i%5],nature);tree.name="Rear canopy jungle tree "+trees++;tree.transform.position=new Vector3(x,Height(x,z),z);tree.transform.localScale=Vector3.one*Random.Range(1.1f,1.7f);tree.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);tree.SetActive(true);
        }
        // Close foreground trunks arch over the approach, like the references.
        foreach(int side in new[]{-1,1})for(int i=0;i<6;i++) {
            float x=side*Random.Range(18f,42f),z=-235+i*22;
            var tree=Object.Instantiate(templates[i%5],nature);tree.name="Approach path giant tree "+trees++;tree.transform.position=new Vector3(x,Height(x,z),z);tree.transform.localScale=Vector3.one*Random.Range(.9f,1.3f);tree.transform.rotation=Quaternion.Euler(0,side*45+i*25,0);tree.SetActive(true);
        }
        foreach(var template in templates)Object.DestroyImmediate(template);
        var fern=Fern();
        for(int i=0;i<1500;i++) {
            float x=Random.Range(-290f,290f),z=Random.Range(-235f,310f);
            if(Mathf.Abs(x)<9&&z<210)continue;
            // Keep halls and tank clear while filling the surrounding jungle and edges.
            if(Mathf.Abs(x)<140&&z>-70&&z<235)continue;
            var g=new GameObject("Fern and broadleaf undergrowth");g.transform.SetParent(nature,false);g.transform.position=new Vector3(x,Height(x,z),z);g.transform.localScale=Vector3.one*Random.Range(.5f,1.4f);g.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);g.AddComponent<MeshFilter>().sharedMesh=fern;g.AddComponent<MeshRenderer>().sharedMaterial=leaf;g.isStatic=true;
        }
        var vv=new List<Vector3>();var tt=new List<int>();var uu=new List<Vector2>();
        for(int i=0;i<150;i++) {
            float side=i%2==0?-1:1,x=side*Random.Range(18,290),z=Random.Range(-220,280),h=Random.Range(20,48);
            if(Mathf.Abs(x)<180&&z>-100)continue;
            Tube(vv,tt,uu,new Vector3(x,h,z),new Vector3(x+Random.Range(-4,4),h*.4f,z+2),new Vector3(x+3,Random.Range(2,7),z+5),.09f,.035f,14);
        }MeshObject("Long hanging jungle lianas",SaveMesh("Lianas",vv,tt,uu),bark,nature);
        // Mossy processional path and a broad main entrance stair, with physical colliders.
        for(int i=0;i<31;i++)Box("Old jungle approach slab",new Vector3(Mathf.Sin(i*.4f)*.25f,-.10f,-240+i*4.8f),new Vector3(7.5f,.23f,4.5f),i%4==0?moss:stone,nature);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            if(r.transform.IsChildOf(nature))continue;
            if(!r.GetComponent<Collider>() && (r.name.Contains("wall")||r.name.Contains("Wall")||r.name.Contains("roof slab")||r.name.Contains("floor")||r.name.Contains("aisle"))) {
                var filter=r.GetComponent<MeshFilter>();if(filter&&filter.sharedMesh){var c=r.gameObject.AddComponent<MeshCollider>();c.sharedMesh=filter.sharedMesh;}
            }
        }
        for(int i=0;i<8;i++){LightAt(new Vector3(-8,6,82+i*16));LightAt(new Vector3(8,6,82+i*16));}
        LightAt(new Vector3(0,7,197));LightAt(new Vector3(0,8,-80));
        var oldCam=Camera.main;oldCam.gameObject.SetActive(false);oldCam.tag="Untagged";
        var player=new GameObject("PLAYER • click Game view to explore");player.transform.position=new Vector3(0,.5f,-155);
        var controller=player.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.35f;controller.center=new Vector3(0,.9f,0);controller.stepOffset=.6f;controller.slopeLimit=50;controller.skinWidth=.04f;
        var cameraObject=new GameObject("Main Camera");cameraObject.tag="MainCamera";cameraObject.transform.SetParent(player.transform,false);cameraObject.transform.localPosition=new Vector3(0,1.65f,0);var camera=cameraObject.AddComponent<Camera>();camera.fieldOfView=72;camera.nearClipPlane=.12f;camera.farClipPlane=800;camera.allowHDR=true;cameraObject.AddComponent<AudioListener>();
        var cameraData=camera.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;cameraData.volumeLayerMask=1;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;cameraData.antialiasingQuality=AntialiasingQuality.High;
        var torchObject=new GameObject("Explorer torch • F");torchObject.transform.SetParent(cameraObject.transform,false);var torch=torchObject.AddComponent<Light>();torch.type=LightType.Spot;torch.color=new Color(.83f,.91f,1);torch.range=45;torch.spotAngle=70;torch.innerSpotAngle=35;torch.intensity=7;torch.shadows=LightShadows.Soft;
        var explorer=player.AddComponent<JungleTempleExplorer>();explorer.view=camera;explorer.torch=torch;
        explorer.verificationRoute=new[]{new Vector3(0,0,-98),new Vector3(0,0,-58),new Vector3(-9,0,-35),new Vector3(-9,0,20),new Vector3(0,0,35),new Vector3(0,0,65),new Vector3(0,0,100),new Vector3(0,0,150),new Vector3(0,0,176),new Vector3(0,0,190)};
        var sun=GameObject.Find("Warm morning sun").GetComponent<Light>();sun.name="Cool canopy moonlight";sun.color=new Color(.49f,.70f,.82f);sun.intensity=1.1f;sun.transform.rotation=Quaternion.Euler(57,-26,0);
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.12f,.23f,.32f));sky.SetColor("_GroundColor",new Color(.025f,.045f,.05f));sky.SetFloat("_Exposure",.5f);sky.SetFloat("_AtmosphereThickness",1.8f);AssetDatabase.CreateAsset(sky,folder+"Jungle twilight sky.mat");RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.21f,.32f,.38f);RenderSettings.ambientEquatorColor=new Color(.12f,.20f,.21f);RenderSettings.ambientGroundColor=new Color(.045f,.07f,.06f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.12f,.23f,.25f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.0038f;
        var volume=GameObject.Find("Natural photographic response").GetComponent<Volume>();var profile=Object.Instantiate(volume.sharedProfile);AssetDatabase.CreateAsset(profile,folder+"Jungle atmosphere volume.asset");volume.sharedProfile=profile;
        if(profile.TryGet<ColorAdjustments>(out var color)){color.postExposure.value=1.1f;color.contrast.value=12;color.saturation.value=-8;}
        if(profile.TryGet<Vignette>(out var vignette))vignette.intensity.value=.18f;
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Temple/Scenes/JungleTempleExplorer.unity",true)};
        Selection.activeGameObject=temple;if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(new Vector3(0,30,-60),Quaternion.Euler(10,0,0),140);}
        Debug.Log("JUNGLE_EXPLORER_READY: temple scaled to 2.2 (350m precinct), "+trees+" twisted trees; open gateway, hollow sanctuary and first-person controls.");
    }
    public static void EnableVerificationTicks(){EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    static void Tick(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    public static void DisableVerificationTicks(){EditorApplication.update-=Tick;}
    public static void Capture(string filename="JungleTempleEntrance.png") {
        ShaderUtil.allowAsyncCompilation=false;var c=Camera.main;var rt=new RenderTexture(1920,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);c.targetTexture=rt;c.Render();RenderTexture.active=rt;var t=new Texture2D(1920,1200,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1200),0,0);t.Apply();System.IO.File.WriteAllBytes(filename,t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);
    }
}
