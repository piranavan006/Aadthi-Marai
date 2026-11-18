#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public static class BuildJungle
{
    const string Root = "Assets/JungleEnvironment";
    static Transform trees, plants, rocks, water, details;
    static Material bark, leaf, fern, stone, vine, waterMat, fallsMat;
    static Terrain terrain;
    static int meshId;
    static float PathX(float z) => -7 + Mathf.Sin(z * .075f) * 3;
    static float RiverX(float z) => 5 + Mathf.Sin(z * .065f) * 2.5f;
    static float Height(float x, float z)
    {
        float n = Mathf.PerlinNoise((x + 100) * .065f, (z + 100) * .065f);
        float bank = .8f + n * 1.5f;
        float river = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Abs(x - RiverX(z)) - 2.1f) / 2.3f));
        float path = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Abs(x - PathX(z)) - 1.3f) / 2));
        float h = Mathf.Lerp(.05f, Mathf.Lerp(.8f, bank, path), river);
        h += Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - 22) / 24), 2) * (5 + n * 9);
        h += Mathf.Clamp01((z - 40) / 15) * 5;
        return h;
    }
    static Vector3 Ground(float x, float z) => new Vector3(x, Height(x,z), z);
    static Material Mat(string name, Color c, string texture = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new Exception("URP Lit shader missing");
        var m = new Material(shader) { name = name, color = c, enableInstancing = true };
        m.SetFloat("_Smoothness", .18f);
        if (texture != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Source/" + texture));
        AssetDatabase.CreateAsset(m, Root + "/Materials/" + name + ".mat");
        return m;
    }
    static Mesh Mesh(string name, List<Vector3> verts, List<int> tris, List<Vector2> uv)
    {
        var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        m.SetVertices(verts); m.SetTriangles(tris,0); m.SetUVs(0,uv); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, Root + "/Meshes/" + name + "_" + meshId++ + ".asset");
        return m;
    }
    static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent,false); go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat; return go;
    }
    static Mesh Tube(string name, Vector3[] points, float start, float end, int sides=8)
    {
        var v=new List<Vector3>(); var t=new List<int>(); var uv=new List<Vector2>();
        for(int i=0;i<points.Length;i++) {
            var axis=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(i-1,0)]).normalized;
            var a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
            var b=Vector3.Cross(axis,a); float radius=Mathf.Lerp(start,end,(float)i/(points.Length-1));
            for(int j=0;j<=sides;j++) { float ang=j*Mathf.PI*2/sides; v.Add(points[i]+(a*Mathf.Cos(ang)+b*Mathf.Sin(ang))*radius); uv.Add(new Vector2((float)j/sides,i*.8f)); }
        }
        for(int i=0;i<points.Length-1;i++) for(int j=0;j<sides;j++){ int k=i*(sides+1)+j; t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2}); }
        return Mesh(name,v,t,uv);
    }
    static Mesh PlantMesh(bool broad, int seed)
    {
        Random.InitState(seed);
        var v=new List<Vector3>(); var t=new List<int>(); var uv=new List<Vector2>();
        int fronds=broad?9:11;
        for(int f=0;f<fronds;f++) {
            float ang=f*Mathf.PI*2/fronds+Random.value*.25f, len=Random.Range(.9f,1.6f);
            var outwards=new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang)); var side=Vector3.Cross(outwards,Vector3.up);
            if(broad) {
                int first=v.Count;
                for(int s=0;s<=10;s++){ float u=s/10f; var center=outwards*(u*len)+Vector3.up*(Mathf.Sin(u*Mathf.PI*.8f)*len*.7f+.04f); float w=Mathf.Sin(u*Mathf.PI)*len*.19f; v.Add(center-side*w);v.Add(center+Vector3.up*.035f);v.Add(center+side*w);uv.Add(new Vector2(0,u));uv.Add(new Vector2(.5f,u));uv.Add(new Vector2(1,u)); }
                for(int s=0;s<10;s++) for(int j=0;j<2;j++){int k=first+s*3+j;t.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+4});}
            } else {
                for(int s=1;s<14;s++) { float u=s/14f; var c=outwards*(u*len)+Vector3.up*(Mathf.Sin(u*Mathf.PI*.8f)*len*.55f+.05f); float w=Mathf.Sin(u*Mathf.PI)*len*.24f;
                    foreach(int sign in new[]{-1,1}) { int k=v.Count; v.Add(c);v.Add(c+side*w*sign-outwards*len*.13f);v.Add(c+side*w*sign+outwards*len*.05f+Vector3.up*.025f);v.Add(c+outwards*len*.08f);uv.AddRange(new[]{Vector2.zero,new Vector2(0,1),Vector2.one,Vector2.right});t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3}); }
                }
            }
        }
        return Mesh(broad?"Broadleaf":"Fern",v,t,uv);
    }
    static void MakeTerrain()
    {
        var data=new TerrainData { heightmapResolution=257, alphamapResolution=256, size=new Vector3(100,24,120) };
        float[,] heights=new float[257,257];
        for(int z=0;z<257;z++) for(int x=0;x<257;x++) heights[z,x]=Height(x/256f*100-50,z/256f*120-50)/24;
        data.SetHeights(0,0,heights);
        var layers=new List<TerrainLayer>();
        foreach(var name in new[]{"Terrain_Tropical_Grass_Diffuse.png","Terrain_Ochre_Path_Diffuse.png","Terrain_Mountain_Rock_Diffuse.png"}) {
            var layer=new TerrainLayer { diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Source/"+name),tileSize=new Vector2(5,5),smoothness=.05f };
            AssetDatabase.CreateAsset(layer,Root+"/Terrain/"+name+".terrainlayer");layers.Add(layer);
        }
        data.terrainLayers=layers.ToArray();
        float[,,] alpha=new float[256,256,3];
        for(int z=0;z<256;z++) for(int x=0;x<256;x++) { float wx=x/255f*100-50,wz=z/255f*120-50;float path=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(wx-PathX(wz))-1.1f)/1.5f));float stoneWeight=Mathf.Clamp01((Mathf.Abs(wx)-27)/15)*.75f;alpha[z,x,1]=path;alpha[z,x,2]=stoneWeight*(1-path);alpha[z,x,0]=1-alpha[z,x,1]-alpha[z,x,2]; }
        data.SetAlphamaps(0,0,alpha);AssetDatabase.CreateAsset(data,Root+"/Terrain/JungleTerrain.asset");
        var go=Terrain.CreateTerrainGameObject(data);go.name="Jungle Terrain - winding trail and river banks";go.transform.position=new Vector3(-50,0,-50);terrain=go.GetComponent<Terrain>();
        terrain.materialTemplate=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");terrain.heightmapPixelError=4;
    }
    static GameObject Tree(string model, Vector3 p, float height)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Source/"+model+".fbx");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name=model;go.transform.SetParent(trees);
        var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers) bounds.Encapsulate(r.bounds);
        float scale=height/bounds.size.y;go.transform.localScale=Vector3.one*scale;go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);go.transform.position=p-Vector3.up*bounds.min.y*scale;
        foreach(var r in renderers) { var m=r.name.IndexOf("Front",StringComparison.OrdinalIgnoreCase)>=0?leaf:bark; if(model!="ForestTree")m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+model+".mat");r.sharedMaterials=Array.ConvertAll(r.sharedMaterials,unused=>m); }
        var c=go.AddComponent<CapsuleCollider>();c.center=new Vector3(0,height/(2*scale),0);c.height=height/scale;c.radius=.35f/scale;
        return go;
    }
    static void MakeWater()
    {
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<=100;i++){float z=-50+i*.9f;float center=RiverX(z);for(int j=0;j<2;j++){v.Add(new Vector3(center+(j==0?-2.65f:2.65f),.48f,z));uv.Add(new Vector2(j,i*.1f));}if(i<100){int k=i*2;t.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}}
        MeshObject("Flowing jungle river",Mesh("River",v,t,uv),waterMat,water);
        var quad=new Mesh();quad.vertices=new[]{new Vector3(-1.8f,0,0),new Vector3(1.8f,0,0),new Vector3(-1.6f,13,1),new Vector3(1.6f,13,1)};quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};quad.triangles=new[]{0,2,1,1,2,3};quad.RecalculateNormals();AssetDatabase.CreateAsset(quad,Root+"/Meshes/Waterfall.asset");
        var falls=MeshObject("Waterfall - animated falling streams",quad,fallsMat,water);falls.transform.position=new Vector3(RiverX(39),.5f,39);
        for(int i=0;i<16;i++){var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Waterfall cliff";go.transform.SetParent(rocks);go.transform.position=new Vector3(RiverX(39)+(i%4-1.5f)*3,2+(i/4)*3,42+Random.Range(0,2f));go.transform.localScale=new Vector3(Random.Range(3f,5f),Random.Range(3f,5f),4);go.GetComponent<Renderer>().sharedMaterial=stone;}
        var mistGo=new GameObject("Waterfall spray",typeof(ParticleSystem));mistGo.transform.SetParent(water);mistGo.transform.position=new Vector3(RiverX(39),.8f,38);
        var ps=mistGo.GetComponent<ParticleSystem>();var main=ps.main;main.startLifetime=3;main.startSpeed=.6f;main.startSize=2;main.maxParticles=80;main.startColor=new Color(.7f,.85f,.78f,.13f);var emission=ps.emission;emission.rateOverTime=16;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=2;
        var particleMat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));particleMat.SetColor("_BaseColor",new Color(.6f,.8f,.7f,.1f));particleMat.SetFloat("_Surface",1);particleMat.SetFloat("_Blend",0);particleMat.SetFloat("_SrcBlend",5);particleMat.SetFloat("_DstBlend",10);particleMat.SetFloat("_ZWrite",0);particleMat.renderQueue=3000;AssetDatabase.CreateAsset(particleMat,Root+"/Materials/Mist.mat");mistGo.GetComponent<ParticleSystemRenderer>().sharedMaterial=particleMat;
    }
    public static void Build()
    {
        if(File.Exists(Root+"/JungleSanctuary.unity"))throw new Exception("Scene already exists; edit it rather than rebuild.");
        foreach(var folder in new[]{"Materials","Meshes","Terrain"})Directory.CreateDirectory(Root+"/"+folder);AssetDatabase.Refresh();meshId=0;Random.InitState(1847);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        trees=new GameObject("01 - Canopy and ancient trees").transform;plants=new GameObject("02 - Ferns broadleaves and understory").transform;rocks=new GameObject("03 - Mossy rocks and waterfall cliff").transform;water=new GameObject("04 - River waterfall and spray").transform;details=new GameObject("05 - Roots vines and fallen timber").transform;
        bark=Mat("TreeBark",new Color(.66f,.58f,.45f),"ForestTree_BaseBark_diffuse.jpg");
        Mat("BanyanTreeTrunk",new Color(.7f,.68f,.54f),"BanyanTree_3DModel_Custom.jpg");Mat("ButtressTreeTrunk",new Color(.65f,.68f,.48f),"ButtressTree_3DModel_Custom.jpg");
        // Pack the supplied opacity map into the foliage texture's alpha channel.
        foreach(var file in new[]{"ForestTree_Front_01_v2.jpg","ForestTree_Front_01_Opacity.jpg"}){var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/Source/"+file);imp.isReadable=true;imp.SaveAndReimport();}
        var color=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Source/ForestTree_Front_01_v2.jpg");var opacity=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Source/ForestTree_Front_01_Opacity.jpg");var packed=new Texture2D(1024,1024,TextureFormat.RGBA32,true);
        for(int y=0;y<1024;y++)for(int x=0;x<1024;x++){float u=x/1023f,w=y/1023f;var c=color.GetPixelBilinear(u,w);c.a=opacity.GetPixelBilinear(u,w).grayscale;packed.SetPixel(x,y,c);}packed.Apply();AssetDatabase.CreateAsset(packed,Root+"/Materials/LeafRGBA.asset");
        leaf=Mat("CanopyLeaves",new Color(.46f,.65f,.30f));leaf.SetTexture("_BaseMap",packed);leaf.SetFloat("_AlphaClip",1);leaf.SetFloat("_Cutoff",.42f);leaf.SetFloat("_Cull",0);leaf.EnableKeyword("_ALPHATEST_ON");leaf.renderQueue=2450;
        fern=Mat("UnderstoryGreen",new Color(.14f,.33f,.07f));fern.SetFloat("_Cull",0);fern.SetFloat("_Smoothness",.28f);
        stone=Mat("MossyRock",new Color(.39f,.45f,.29f),"Terrain_Mountain_Rock_Diffuse.png");vine=Mat("Vines",new Color(.20f,.24f,.08f));
        waterMat=new Material(Shader.Find("Jungle/FlowingWater"));waterMat.SetColor("_BaseColor",new Color(.045f,.20f,.17f));AssetDatabase.CreateAsset(waterMat,Root+"/Materials/River.mat");fallsMat=new Material(waterMat);fallsMat.SetFloat("_Waterfall",1);fallsMat.SetColor("_BaseColor",new Color(.30f,.48f,.43f));fallsMat.SetColor("_FoamColor",new Color(.85f,.92f,.83f));AssetDatabase.CreateAsset(fallsMat,Root+"/Materials/Waterfall.mat");
        MakeTerrain();Random.InitState(1847);
        for(int i=0;i<145;i++){float x=Random.Range(-42f,42f),z=Random.Range(-43f,62f);if(Mathf.Abs(x-PathX(z))<4||Mathf.Abs(x-RiverX(z))<5|| (z>34&&Mathf.Abs(x-RiverX(z))<8))continue;Tree("ForestTree",Ground(x,z),Random.Range(13f,23f));}
        foreach(var p in new[]{new Vector2(-14,-24),new Vector2(2,-18),new Vector2(-14,4),new Vector2(15,12),new Vector2(-2,25)})Tree("ButtressTreeTrunk",Ground(p.x,p.y),Random.Range(9f,13f));
        var fernMeshes=new[]{PlantMesh(false,101),PlantMesh(false,202),PlantMesh(true,303),PlantMesh(true,404)};Random.InitState(182);
        for(int i=0;i<660;i++){float z=Random.Range(-45f,55f),x=Random.Range(-35f,35f);if(Mathf.Abs(x-PathX(z))<2.3f||Mathf.Abs(x-RiverX(z))<3.3f)continue;var go=MeshObject(i%3==0?"Broadleaf clump":"Fern clump",fernMeshes[i%4],fern,plants);go.transform.position=Ground(x,z);go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);go.transform.localScale=Vector3.one*Random.Range(.55f,1.45f);}
        var rockSource=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Source/JungleRocks.fbx").GetComponentsInChildren<MeshFilter>();
        for(int i=0;i<100;i++){float z=Random.Range(-42f,49f),x=i<55?RiverX(z)+(i%2==0?-1:1)*Random.Range(3f,5f):Random.Range(-30,30);if(Mathf.Abs(x-PathX(z))<2)continue;var source=rockSource[i%rockSource.Length].sharedMesh;var go=MeshObject("Moss-covered boulder",source,stone,rocks);float size=Random.Range(.6f,2.3f);float scale=size/Mathf.Max(source.bounds.size.x,source.bounds.size.z);go.transform.localScale=Vector3.one*scale;go.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);go.transform.position=Ground(x,z)-go.transform.rotation*(source.bounds.center*scale)+Vector3.up*.2f;go.AddComponent<MeshCollider>().sharedMesh=source;}
        for(int i=0;i<28;i++){float z=Random.Range(-30,42),x=i%2==0?Random.Range(-17,-11):Random.Range(11,20);var p=Ground(x,z);var points=new Vector3[17];for(int j=0;j<17;j++){float u=j/16f;points[j]=p+new Vector3(Mathf.Sin(u*6+i)*.5f,3+u*12,Mathf.Sin(u*4)*.4f);}MeshObject("Hanging liana",Tube("Liana",points,.055f,.035f,6),vine,details);}
        for(int i=0;i<12;i++){float z=Random.Range(-32,30),x=PathX(z)+(i%2==0?-4:4);var p=Ground(x,z);var pts=new Vector3[9];for(int j=0;j<9;j++){float u=j/8f;pts[j]=p+new Vector3(u*(i%2==0?3:-3),.12f+Mathf.Sin(u*Mathf.PI)*.18f,u*1.6f);}MeshObject("Exposed buttress root",Tube("Root",pts,.32f,.025f),bark,details);}
        var logPoints=new Vector3[12];for(int i=0;i<12;i++){float u=i/11f;logPoints[i]=new Vector3(-15+u*19,6.8f+Mathf.Sin(u*3)*.6f,-12+u*2);}MeshObject("Fallen trunk arch above trail",Tube("FallenTrunk",logPoints,.65f,.38f,12),bark,details);
        MakeWater();
        var sun=new GameObject("Warm canopy sunlight",typeof(Light)).GetComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.85f,.58f);sun.intensity=2.2f;sun.shadows=LightShadows.Soft;sun.shadowBias=.04f;sun.transform.rotation=Quaternion.Euler(48,-32,0);
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.34f,.43f,.38f);RenderSettings.ambientEquatorColor=new Color(.16f,.22f,.13f);RenderSettings.ambientGroundColor=new Color(.07f,.10f,.06f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.25f,.37f,.29f);RenderSettings.fogDensity=.012f;
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();cam.tag="MainCamera";cam.transform.position=new Vector3(-7.5f,3.1f,-35);cam.transform.LookAt(new Vector3(-.5f,4.5f,23));cam.fieldOfView=63;cam.nearClipPlane=.1f;cam.farClipPlane=160;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.32f,.44f,.37f);cam.allowHDR=true;var cd=cam.GetUniversalAdditionalCameraData();cd.renderPostProcessing=true;cd.volumeLayerMask=1;
        QualitySettings.SetQualityLevel(QualitySettings.names.Length-1,true);var urp=UniversalRenderPipeline.asset;if(urp==null)throw new Exception("URP not active");urp.supportsHDR=true;urp.shadowDistance=75;EditorUtility.SetDirty(urp);
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);var bloom=profile.Add<Bloom>();bloom.intensity.Override(.35f);bloom.threshold.Override(1.1f);var vignette=profile.Add<Vignette>();vignette.intensity.Override(.18f);AssetDatabase.CreateAsset(profile,Root+"/Materials/JungleAtmosphere.asset");foreach(var c in profile.components)AssetDatabase.AddObjectToAsset(c,profile);var vol=new GameObject("Global jungle atmosphere",typeof(Volume)).GetComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=profile;
        var spawn=new GameObject("Player Spawn - trail entrance");spawn.transform.position=new Vector3(PathX(-32),Height(PathX(-32),-32)+1,-32);
        EditorSceneManager.SaveScene(scene,Root+"/JungleSanctuary.unity");AssetDatabase.SaveAssets();Selection.activeGameObject=terrain.gameObject;
        if(SceneView.lastActiveSceneView!=null){SceneView.lastActiveSceneView.in2DMode=false;SceneView.lastActiveSceneView.LookAt(cam.transform.position+cam.transform.forward*15,cam.transform.rotation,15);}
        Debug.Log("Jungle Sanctuary built and saved.");
    }
}
#endif
