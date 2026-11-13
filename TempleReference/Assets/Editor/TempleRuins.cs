using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static class TempleRuins
{
    static Transform ruins;
    static Material stone,moss,dark,soil,leaves,wood;
    static Material Mat(string n,Color c) {
        var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/"+n+".mat");
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,"Assets/Temple/Ancient/"+n+".mat");}
        m.color=c;m.SetFloat("_Smoothness",.08f);return m;
    }
    static GameObject Part(string n,Vector3 p,Vector3 s,Material m,PrimitiveType type=PrimitiveType.Cube) {
        var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(ruins,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());g.isStatic=true;return g;
    }
    static void Stain(Material m) {
        const int size=512;var t=new Texture2D(size,size,TextureFormat.RGBA32,true);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++) {
            float n=Mathf.PerlinNoise(x*.023f,y*.023f),small=Mathf.PerlinNoise(x*.19f,y*.19f);
            float veins=Mathf.Abs(Mathf.PerlinNoise(x*.035f,y*.057f)-.48f);
            Color c=Color.Lerp(new Color(.30f,.32f,.22f),new Color(.83f,.79f,.67f),Mathf.SmoothStep(.34f,.70f,n));
            c*=.78f+small*.30f;if(veins<.012f)c*=.6f;
            if(y%64<2 || (x+(y/64%2)*64)%128<2)c*=.65f;
            t.SetPixel(x,y,c);
        }
        t.Apply();string path="Assets/Temple/Ancient/"+m.name+"_Erosion.png";System.IO.File.WriteAllBytes(path,t.EncodeToPNG());AssetDatabase.ImportAsset(path);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));EditorUtility.SetDirty(m);Object.DestroyImmediate(t);
    }
    static void Line(string n,Vector3 a,Vector3 b,float width,Material material) {
        var g=Part(n,(a+b)/2,new Vector3(width,(b-a).magnitude/2,width),material,PrimitiveType.Cylinder);g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
    }
    static void LeafQuad(List<Vector3> v,List<int> t,List<Vector2> uv,Vector3 p,Quaternion rot,float size) {
        int i=v.Count;Vector3 a=rot*Vector3.right*size,b=rot*Vector3.up*size*.5f;
        v.Add(p-a-b);v.Add(p+a-b);v.Add(p+a+b);v.Add(p-a+b);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
    }
    static Mesh Canopy(int variant) {
        var v=new List<Vector3>();var tr=new List<int>();var uv=new List<Vector2>();
        Random.InitState(809+variant);
        for(int cl=0;cl<28;cl++) {
            float angle=cl*2.4f;Vector3 center=new Vector3(Mathf.Cos(angle)*Random.Range(4f,11f),Random.Range(20f,30f),Mathf.Sin(angle)*Random.Range(4f,11f));
            for(int j=0;j<300;j++)LeafQuad(v,tr,uv,center+Vector3.Scale(Random.insideUnitSphere,new Vector3(5.5f,3.5f,5.5f)),Random.rotation,Random.Range(.25f,.65f));
        }
        var m=new Mesh();m.indexFormat=IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(tr,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,"Assets/Temple/Ancient/ForestCanopy"+variant+".asset");return m;
    }
    static void Tree(Vector3 at,float scale,int index,Mesh crown) {
        var tree=new GameObject("Old forest tree "+index).transform;tree.SetParent(ruins,false);tree.localPosition=at;tree.localScale=Vector3.one*scale;tree.localRotation=Quaternion.Euler(0,Random.Range(0,360),0);
        Transform old=ruins;ruins=tree;
        Line("Ancient buttressed trunk",Vector3.zero,new Vector3(.6f,21,0),1.4f,wood);
        for(int i=0;i<11;i++) {
            float a=i*2.4f;Vector3 end=new Vector3(Mathf.Cos(a)*Random.Range(5f,10f),Random.Range(21f,28f),Mathf.Sin(a)*Random.Range(5f,10f));
            Vector3 fork=new Vector3(.3f,Random.Range(9f,16f),0);
            Line("Spreading bough",fork,end,.50f,wood);
            Line("Buttress roots",new Vector3(Mathf.Cos(a)*4.5f,.16f,Mathf.Sin(a)*4.5f),new Vector3(0,3.5f,0),.6f,wood);
        }
        var g=new GameObject("Dense leafy crown");g.transform.SetParent(tree,false);g.AddComponent<MeshFilter>().sharedMesh=crown;g.AddComponent<MeshRenderer>().sharedMaterial=leaves;g.isStatic=true;
        ruins=old;
    }
    public static void Build() {
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene("Assets/Temple/Scenes/AncientHinduTemple.unity");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/AncientForestRuins.unity");
        var architecture=GameObject.Find("ANCIENT HINDU TEMPLE • 180m precinct");
        if(!architecture)throw new System.Exception("Ancient temple root missing");
        Random.InitState(982);
        stone=Mat("Broken dark granite",new Color(.38f,.36f,.29f));moss=Mat("Deep creeping moss",new Color(.19f,.23f,.10f));dark=Mat("Fracture shadows",new Color(.075f,.08f,.06f));soil=Mat("Forest floor",new Color(.17f,.18f,.11f));wood=Mat("Ancient tree bark",new Color(.20f,.17f,.115f));
        var oldLeaf=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Living leaves.mat");
        leaves=new Material(oldLeaf);leaves.color=new Color(.27f,.39f,.13f);AssetDatabase.CreateAsset(leaves,"Assets/Temple/Ancient/Forest leaves.mat");
        foreach(string name in new[]{"Aged granite","Worn carved stone","Sculpture granite","Aged limewash","Weathered oxide red"}){
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Ancient/"+name+".mat");if(material){Stain(material);material.color*=.85f;}
        }
        Stain(stone);Stain(wood);
        ruins=new GameObject("Ruin damage and ancient forest").transform;
        // Work in the original temple's coordinates, then enlarge both together.
        foreach(var tr in architecture.GetComponentsInChildren<Transform>()) {
            string n=tr.name;Vector3 p=tr.localPosition,s=tr.localScale;
            if(n=="Entrance enclosure wall" || n=="Entrance wall coping" || n=="Outer prakara wall" || n=="Prakara coping") {
                bool lengthX=s.x>s.z;float length=lengthX?s.x:s.z;int count=Mathf.CeilToInt(length/4);
                for(int i=0;i<count;i++) {
                    float offset=(i+.5f)*length/count-length/2;
                    if(Random.value<.13f)continue;
                    float h=s.y*(Random.value<.34f?Random.Range(.24f,.7f):Random.Range(.88f,1f));
                    var q=Part("Ragged breached enclosure",p+new Vector3(lengthX?offset:0,(h-s.y)/2, lengthX?0:offset),new Vector3(lengthX?length/count-.08f:s.x,h,lengthX?s.z:length/count-.08f),stone);
                    q.transform.localRotation=Quaternion.Euler(0,Random.Range(-2f,2f),Random.Range(-1f,1f));
                }
                Object.DestroyImmediate(tr.gameObject);
            }
            else if(n=="Faded red white temple wall stripe" && Random.value<.40f)Object.DestroyImmediate(tr.gameObject);
            else if(n=="Deep projecting kapota" && Random.value<.58f) {
                int count=7;for(int i=0;i<count;i++) {
                    if(Random.value<.21f)continue;
                    float w=s.x/count;
                    var block=Part("Chipped overhanging cornice",p+new Vector3((i-3)*w,Random.Range(-.10f,.04f),0),new Vector3(w*.94f,s.y*Random.Range(.55f,1),s.z*Random.Range(.92f,1)),stone);
                    block.transform.localRotation=Quaternion.Euler(0,Random.Range(-1f,1f),Random.Range(-2f,2f));
                }Object.DestroyImmediate(tr.gameObject);
            }
            else if(n=="Heavy granite mandapam roof" || n=="Mandapam roof drip course") {
                // Two missing slab bays form real holes in the hall roof.
                for(int a=0;a<5;a++)for(int b=0;b<5;b++) {
                    if((a==1 && b==1)||(a==2 && b==1)||(a==4 && b==3))continue;
                    Part("Surviving cracked roof slab",p+new Vector3((a-2)*s.x/5,Random.Range(-.07f,.02f),(b-2)*s.z/5),new Vector3(s.x/5-.06f,s.y,s.z/5-.06f),stone);
                }Object.DestroyImmediate(tr.gameObject);
            }
            else if((n=="Stone kalasha finial"||n=="Kudu lotus"||n=="Guardian arm relief") && Random.value<.17f)Object.DestroyImmediate(tr.gameObject);
        }
        // Collapsed stonework concentrated at wall breaches and hall edges.
        for(int i=0;i<420;i++) {
            bool front=i<240;float x=front?Random.Range(-76f,76f):(i%2==0?-1:1)*Random.Range(68f,84f);
            float z=front?Random.Range(-47f,-35f):Random.Range(-20f,105f);
            if(Mathf.Abs(x)<6&&front)continue;
            var g=Part("Fallen masonry rubble",new Vector3(x,Random.Range(.12f,.7f),z),new Vector3(Random.Range(.3f,1.8f),Random.Range(.25f,1.1f),Random.Range(.3f,1.3f)),Random.value<.35f?moss:stone);g.transform.localRotation=Random.rotation;
        }
        for(int i=0;i<15;i++) {
            float x=(i%2==0?-1:1)*Random.Range(22f,61f),z=Random.Range(3f,70f);
            var col=Part("Collapsed granite pillar",new Vector3(x,.65f,z),new Vector3(.9f,Random.Range(2,4),.9f),stone);col.transform.localRotation=Quaternion.Euler(88,Random.Range(0,360),Random.Range(-7f,7f));
            Part("Broken pillar capital",new Vector3(x+2,.5f,z+1),new Vector3(1.8f,.7f,1.2f),moss).transform.localRotation=Random.rotation;
        }
        // Branching crack strips on the front gateway piers: visibly fractured, not regular seams.
        for(int side=-1;side<=1;side+=2)for(int c=0;c<5;c++) {
            Vector3 point=new Vector3(side*Random.Range(7f,16f),Random.Range(5f,11f),-49.58f);
            for(int j=0;j<7;j++) {Vector3 next=point+new Vector3(Random.Range(-.5f,.5f),-Random.Range(.35f,.85f),0);Line("Deep irregular stone fracture",point,next,.035f,dark);point=next;}
        }
        // Moss spreads in irregular low clusters at damp joints, with vines spilling off cornices.
        for(int i=0;i<300;i++) {
            float x=Random.Range(-77,77),z=Random.Range(-38,107);
            if(Mathf.Abs(x)<5)continue;
            Part("Moss in courtyard cracks",new Vector3(x,.10f,z),new Vector3(Random.Range(.4f,2.1f),.035f,Random.Range(.25f,1.3f)),moss,PrimitiveType.Sphere);
        }
        for(int i=0;i<75;i++) {
            int tier=Random.Range(0,9);float y=13.4f+tier*4.368f,depth=(17-tier*.85f)*1.12f,width=(32-tier*2.15f)*1.12f;
            float x=Random.Range(-width*.46f,width*.46f),z=-40-depth/2-.45f;
            float len=Random.Range(.8f,3.2f);
            for(int j=0;j<5;j++)Part("Hanging creeping vegetation",new Vector3(x+Mathf.Sin(j)*.12f,y-j*len/5,z),new Vector3(Random.Range(.18f,.48f),len*.3f,.14f),moss,PrimitiveType.Sphere);
        }
        // Enlarge the entire precinct from 158m to about 260m; gateway now about 92m.
        architecture.transform.localScale=Vector3.one*1.65f;ruins.localScale=Vector3.one*1.65f;
        foreach(var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())if(g.name=="Ancient courtyard trees" || g.name=="Eastern sacred grove")Object.DestroyImmediate(g);
        var forest=new GameObject("Dense mature forest surrounding the ruins").transform;ruins=forest;
        Part("Broad forest landscape",new Vector3(0,-1.2f,70),new Vector3(900,1,850),soil);
        Mesh[] crowns={Canopy(0),Canopy(1),Canopy(2)};Random.InitState(747);
        int index=0;
        // A dense back belt and both sides, leaving the entrance readable.
        for(int row=0;row<3;row++)for(int i=0;i<15;i++)Tree(new Vector3(-220+i*31+Random.Range(-8,8),0,210+row*35+Random.Range(-10,10)),Random.Range(1.3f,2.2f),index++,crowns[i%3]);
        for(int side=-1;side<=1;side+=2)for(int row=0;row<2;row++)for(int j=0;j<10;j++)Tree(new Vector3(side*(155+row*40+Random.Range(-10,10)),0,-77+j*28+Random.Range(-7,7)),Random.Range(1.25f,2.0f),index++,crowns[j%3]);
        Tree(new Vector3(-104,0,110),1.4f,index++,crowns[0]);Tree(new Vector3(103,0,148),1.55f,index++,crowns[1]);
        Tree(new Vector3(-163,0,-124),1.6f,index++,crowns[2]);Tree(new Vector3(174,0,-107),1.5f,index++,crowns[0]);
        var sun=GameObject.Find("Warm morning sun").GetComponent<Light>();sun.intensity=2.2f;sun.color=new Color(.97f,.96f,.83f);sun.transform.rotation=Quaternion.Euler(42,-30,0);
        RenderSettings.fogColor=new Color(.44f,.49f,.42f);RenderSettings.fogDensity=.00045f;RenderSettings.ambientEquatorColor=new Color(.39f,.40f,.33f);QualitySettings.shadowDistance=450;
        var cam=Camera.main;cam.transform.position=new Vector3(155,102,-240);cam.transform.LookAt(new Vector3(0,18,46));cam.fieldOfView=53;cam.farClipPlane=1100;
        var so=new SerializedObject(GraphicsSettings.currentRenderPipeline);var shadowProperty=so.FindProperty("m_ShadowDistance");if(shadowProperty!=null)shadowProperty.floatValue=450;so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        Selection.activeGameObject=architecture;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("FOREST_RUINS_SAVED: 260m temple precinct, 92m gateway, "+index+" large mature trees");
    }
    public static void Capture() {
        AncientTempleBuilder.Capture();System.IO.File.Copy("AncientTemplePreview.png","AncientForestRuinsPreview.png",true);
    }
}
