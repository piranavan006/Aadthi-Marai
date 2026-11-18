using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static class TempleRealism
{
    static Transform garden;
    static Material bark,leaf,grass;
    static Material Surface(string name, Color color) {
        string path="Assets/Temple/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path);}
        m.color=color; m.SetFloat("_Smoothness",.15f); return m;
    }
    static void Texture(Material m,Color tint,bool masonry) {
        int size=512; var tex=new Texture2D(size,size,TextureFormat.RGBA32,true); var normal=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
        var pixels=new Color[size*size]; var heights=new float[size*size];
        for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
            float n=Mathf.PerlinNoise(x*.065f,y*.065f)*.15f+Mathf.PerlinNoise(x*.3f,y*.3f)*.055f+Mathf.PerlinNoise(x*.014f,y*.014f)*.15f;
            int row=y/64; bool joint=masonry && (y%64<2 || (x+(row%2)*64)%128<2);
            float v=joint?.36f:.66f+n; pixels[y*size+x]=new Color(v,v*.97f,v*.9f); heights[y*size+x]=v;
        }
        for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
            float dx=heights[y*size+(x+1)%size]-heights[y*size+(x+size-1)%size];
            float dy=heights[((y+1)%size)*size+x]-heights[((y+size-1)%size)*size+x];
            Vector3 n=new Vector3(-dx*2,-dy*2,1).normalized; normal.SetPixel(x,y,new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f));
        }
        tex.SetPixels(pixels); tex.Apply();normal.Apply();
        string prefix="Assets/Temple/Materials/"+m.name;
        System.IO.File.WriteAllBytes(prefix+"_Albedo.png",tex.EncodeToPNG()); System.IO.File.WriteAllBytes(prefix+"_Normal.png",normal.EncodeToPNG()); AssetDatabase.Refresh();
        var importer=(TextureImporter)AssetImporter.GetAtPath(prefix+"_Normal.png"); importer.textureType=TextureImporterType.NormalMap; importer.SaveAndReimport();
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_Albedo.png"));m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_Normal.png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.6f);m.color=tint;
        Object.DestroyImmediate(tex);Object.DestroyImmediate(normal);EditorUtility.SetDirty(m);
    }
    static GameObject Part(string name,Vector3 p,Vector3 scale,Material mat,PrimitiveType kind=PrimitiveType.Cube) {
        var o=GameObject.CreatePrimitive(kind);o.name=name;o.transform.SetParent(garden);o.transform.position=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(o.GetComponent<Collider>());return o;
    }
    static void Branch(Vector3 a,Vector3 b,float r) {
        var o=Part("Tapered tree branch",(a+b)/2,new Vector3(r,(b-a).magnitude/2,r),bark,PrimitiveType.Cylinder);o.transform.up=(b-a).normalized;
    }
    static void Quad(List<Vector3> v,List<int> t,List<Vector2> uv,Vector3 p,Vector3 a,Vector3 b) {
        int i=v.Count;v.Add(p-a-b);v.Add(p+a-b);v.Add(p+a+b);v.Add(p-a+b);
        uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
        t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
    }
    static void MeshObject(string name,List<Vector3> v,List<int> t,List<Vector2> uv,Material mat) {
        var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,"Assets/Temple/Materials/"+name+".asset");
        var o=new GameObject(name);o.transform.SetParent(garden);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static void Tree(Vector3 origin,float scale,int index) {
        Branch(origin,origin+new Vector3(.25f,5.7f,0)*scale,.55f*scale);
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int j=0;j<15;j++) {
            float angle=j*2.4f; Vector3 tip=origin+new Vector3(Mathf.Cos(angle)*Random.Range(2.2f,4.2f),Random.Range(5f,8f),Mathf.Sin(angle)*Random.Range(2.2f,4.2f))*scale;
            Vector3 fork=origin+new Vector3(.2f,Random.Range(2.8f,4.7f),0)*scale;Branch(fork,tip,.18f*scale);
            for(int k=0;k<180;k++) {
                Vector3 p=tip+Vector3.Scale(Random.insideUnitSphere,new Vector3(2,1.15f,2))*scale;
                Quaternion q=Random.rotation;float s=Random.Range(.13f,.30f)*scale;
                Quad(v,t,uv,p,q*Vector3.right*s,q*Vector3.up*s*.55f);
            }
        }
        MeshObject("Leaf canopy "+index,v,t,uv,leaf);
    }
    [MenuItem("Temple/Improve Natural Detail")]
    public static void Apply() {
        Random.InitState(419);
        var architecture=GameObject.Find("REFERENCE TEMPLE • editable architecture");
        foreach(var tr in architecture.GetComponentsInChildren<Transform>()) if(tr.name=="Courtyard tree trunk" || tr.name=="Leaf canopy")Object.DestroyImmediate(tr.gameObject);
        garden=new GameObject("Natural garden • trees shrubs groundcover").transform;
        bark=Surface("Natural bark",new Color(.24f,.18f,.115f));leaf=Surface("Living leaves",new Color(.19f,.31f,.075f));grass=Surface("Groundcover",new Color(.22f,.29f,.10f));
        leaf.SetFloat("_Cull",0);grass.SetFloat("_Cull",0);
        // Leaf silhouette provides porous canopies rather than solid spheres.
        var mask=new Texture2D(64,64,TextureFormat.RGBA32,true);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++) {
            float u=(x-31.5f)/31.5f, w=(y-31.5f)/31.5f;float edge=1-Mathf.Abs(w);
            float alpha=Mathf.Abs(u)<Mathf.Sin(edge*Mathf.PI*.5f)*.66f?1:0;
            float shade=.65f+.35f*Mathf.PerlinNoise(x*.17f,y*.17f);
            mask.SetPixel(x,y,new Color(shade,shade,shade*.85f,alpha));
        }
        mask.Apply();System.IO.File.WriteAllBytes("Assets/Temple/Materials/LeafMask.png",mask.EncodeToPNG());AssetDatabase.Refresh();
        leaf.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Temple/Materials/LeafMask.png"));leaf.SetFloat("_AlphaClip",1);leaf.EnableKeyword("_ALPHATEST_ON");leaf.SetFloat("_Cutoff",.5f);Object.DestroyImmediate(mask);
        Texture(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Warm sandstone.mat"),new Color(.66f,.53f,.36f),true);
        Texture(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Terracotta.mat"),new Color(.43f,.27f,.14f),true);
        Texture(bark,new Color(.27f,.21f,.14f),false);
        var gold=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Antique gold.mat");gold.color=new Color(.63f,.45f,.21f);gold.SetFloat("_Metallic",.25f);
        Texture(AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Materials/Recessed stone.mat"),new Color(.23f,.20f,.15f),false);
        Tree(new Vector3(13,0,-17),1.05f,0);
        Tree(new Vector3(-28,0,-14),1.3f,1);Tree(new Vector3(37,0,-13),1.3f,2);
        Tree(new Vector3(-45,0,6),1.8f,3);Tree(new Vector3(46,0,13),1.8f,4);
        Tree(new Vector3(-42,0,-29),1.35f,5);Tree(new Vector3(41,0,-32),1.3f,6);
        var verts=new List<Vector3>();var tris=new List<int>();var uvs=new List<Vector2>();
        for(int i=0;i<8500;i++) {
            float x=Random.Range(-58f,58f),z=Random.Range(-45f,36f);
            if((Mathf.Abs(x)<40 && z>-12) || Mathf.Abs(x)<7)continue;
            float h=Random.Range(.15f,.65f);Vector3 p=new Vector3(x,h/2,z);float a=Random.Range(0,6.28f);
            Quad(verts,tris,uvs,p,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.04f,Vector3.up*h/2);
        }
        MeshObject("Courtyard grass",verts,tris,uvs,grass);
        for(int i=0;i<65;i++) {
            float side=i%2==0?-1:1;float x=side*Random.Range(20f,52f),z=Random.Range(-40f,-13f);
            var rock=Part("Weathered courtyard rock",new Vector3(x,.15f,z),new Vector3(Random.Range(.4f,1.2f),Random.Range(.25f,.65f),Random.Range(.4f,1f)),bark,PrimitiveType.Sphere);rock.transform.rotation=Random.rotation;
        }
        var sun=GameObject.Find("Late afternoon sun").GetComponent<Light>();sun.color=new Color(1,.90f,.72f);sun.intensity=1.65f;sun.transform.rotation=Quaternion.Euler(24,-38,0);sun.shadowBias=.025f;sun.shadowNormalBias=.2f;
        RenderSettings.ambientSkyColor=new Color(.40f,.47f,.55f);RenderSettings.ambientEquatorColor=new Color(.30f,.29f,.25f);RenderSettings.ambientGroundColor=new Color(.14f,.12f,.09f);
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetFloat("_SunSize",.025f);sky.SetFloat("_AtmosphereThickness",1.25f);sky.SetColor("_SkyTint",new Color(.55f,.57f,.6f));sky.SetColor("_GroundColor",new Color(.32f,.29f,.24f));AssetDatabase.CreateAsset(sky,"Assets/Temple/Materials/Evening sky.mat");RenderSettings.skybox=sky;RenderSettings.sun=sun;
        RenderSettings.fogColor=new Color(.60f,.58f,.49f);RenderSettings.fogDensity=.0025f;
        Camera.main.clearFlags=CameraClearFlags.Skybox;Camera.main.transform.position=new Vector3(4,12,-73);Camera.main.transform.LookAt(new Vector3(0,12,7));
        QualitySettings.shadowDistance=180;QualitySettings.shadows=ShadowQuality.All;
        PrefabUtility.SaveAsPrefabAsset(garden.gameObject,"Assets/Temple/NaturalGarden.prefab");
        PrefabUtility.SaveAsPrefabAsset(architecture,"Assets/Temple/Temple.prefab");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        ShaderUtil.allowAsyncCompilation=false;TempleBuilder.Capture();
        Debug.Log("Natural temple detail saved.");
    }
}
