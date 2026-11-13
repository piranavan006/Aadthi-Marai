using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

public static class SacredJungleTemple
{
    const string dir="Assets/Temple/SacredJungle/";
    static Transform temple,forest,interior;
    static Material rock,trim,moss,bark,leaf,soil,brass,black,white,flame,water,fall;
    static Mesh columnMesh,fernMesh;
    static int serial;
    static List<Light> lamps;
    static Material Clone(string name,string source,Color tint) {
        var old=AssetDatabase.LoadAssetAtPath<Material>(source);var m=old?new Material(old):new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",tint);AssetDatabase.CreateAsset(m,dir+name+".mat");return m;
    }
    static GameObject Block(string name,Vector3 p,Vector3 size,Material material,Transform parent=null,bool collision=true) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent?parent:temple,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;
        if(size.x>.15f&&size.y>.15f&&size.z>.15f)g.GetComponent<MeshFilter>().sharedMesh=TemplePhotographic.Bevel(size);
        if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());g.isStatic=true;return g;
    }
    static Mesh SaveMesh(string name,List<Vector3> v,List<int> t,List<Vector2> uv) {
        var m=new Mesh();m.indexFormat=IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,dir+name+"_"+(serial++)+".asset");return m;
    }
    static GameObject MeshObject(string name,Mesh mesh,Vector3 p,Vector3 scale,Material mat,Transform parent=null,bool collision=false) {
        var g=new GameObject(name);g.transform.SetParent(parent?parent:temple,false);g.transform.localPosition=p;g.transform.localScale=scale;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;g.isStatic=true;return g;
    }
    static Mesh Lathe(string name,Vector2[] profile,int sides=40) {
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<profile.Length;i++)for(int j=0;j<=sides;j++) {
            float a=j*Mathf.PI*2/sides;v.Add(new Vector3(Mathf.Cos(a)*profile[i].x,profile[i].y,Mathf.Sin(a)*profile[i].x));uv.Add(new Vector2(j/(float)sides,profile[i].y));
            if(i<profile.Length-1&&j<sides){int k=i*(sides+1)+j;t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}
        }return SaveMesh(name,v,t,uv);
    }
    static void Lotus(Vector3 p,float radius) {
        for(int i=0;i<12;i++) {
            float a=i*Mathf.PI/6;var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Carved lotus stone relief";g.transform.SetParent(temple,false);g.transform.localPosition=p+new Vector3(Mathf.Cos(a)*radius*.55f,Mathf.Sin(a)*radius*.55f,0);g.transform.localScale=new Vector3(radius*.80f,radius*.24f,.17f);g.transform.localRotation=Quaternion.Euler(0,0,i*30);g.GetComponent<Renderer>().sharedMaterial=trim;Object.DestroyImmediate(g.GetComponent<Collider>());
        }
    }
    static void Column(float x,float z,float baseY=6,float height=28,float radius=2.0f) {
        Block("Moulded pillar foot",new Vector3(x,baseY+.5f,z),new Vector3(radius*3,1,radius*3),rock);
        Block("Carved square pedestal",new Vector3(x,baseY+1.8f,z),new Vector3(radius*2.3f,1.6f,radius*2.3f),trim);
        Lotus(new Vector3(x,baseY+1.8f,z-radius*1.16f),radius*.63f);
        MeshObject("Ancient ring-carved granite pillar",columnMesh,new Vector3(x,baseY+2.6f,z),new Vector3(radius,height-4.1f,radius),rock,null,true);
        for(int i=0;i<4;i++)Block("Lotus corbel capital",new Vector3(x,baseY+height-.7f+i*.4f,z),new Vector3(radius*(2.0f+i*.8f),.4f,radius*(2+i*.3f)),i%2==0?trim:moss);
    }
    static void Tower(Vector3 at,float width,float depth,int tiers,float rise) {
        for(int i=0;i<tiers;i++) {
            float w=width-i*width*.105f,d=depth-i*depth*.10f,y=at.y+i*rise;
            Block("Massive tiered temple masonry",new Vector3(at.x,y+rise*.43f,at.z),new Vector3(w,rise*.86f,d),rock);
            for(int k=0;k<3;k++)Block("Weathered projecting cornice",new Vector3(at.x,y+rise*.87f+k*.3f,at.z),new Vector3(w+3+k*.4f,.35f,d+3+k*.4f),k==2?moss:trim);
            int bays=Mathf.Max(3,11-i);
            for(int j=0;j<bays;j++) {
                float xx=at.x+(j-(bays-1)*.5f)*(w-6)/bays;
                Block("Carved tower pilaster",new Vector3(xx,y+rise*.43f,at.z-d*.5f-.3f),new Vector3(.6f,rise*.62f,.8f),trim,null,false);
                Block("Deep architectural tower recess",new Vector3(xx+1.7f,y+rise*.44f,at.z-d*.5f-.05f),new Vector3(1.4f,rise*.45f,.13f),black,null,false);
                if(i<3&&j%2==0)Lotus(new Vector3(xx+1.7f,y+rise*.45f,at.z-d*.5f-.16f),.55f);
            }
        }
        float top=at.y+tiers*rise,wtop=width*(1-(tiers-1)*.105f);
        Block("Stone shala crown base",new Vector3(at.x,top+.8f,at.z),new Vector3(wtop+2,1.6f,depth*.45f),trim);
        var crown=Lathe("Curved shala roof",new[]{new Vector2(0,-.5f),new Vector2(1,0),new Vector2(1,.5f),new Vector2(.9f,1),new Vector2(.65f,1.5f),new Vector2(0,1.8f)},32);
        MeshObject("Mossy crowned temple roof",crown,new Vector3(at.x,top+1.7f,at.z),new Vector3(wtop*.5f,3,depth*.25f),moss);
        for(int i=-3;i<=3;i++)MeshObject("Stone kalasha finial",Lathe("Kalasha",new[]{new Vector2(0,0),new Vector2(.5f,.1f),new Vector2(.4f,.5f),new Vector2(.15f,.8f),new Vector2(.35f,1),new Vector2(.25f,1.4f),new Vector2(0,1.7f)},16),new Vector3(at.x+i*wtop*.12f,top+7,at.z),Vector3.one*1.4f,trim);
    }
    static void Tube(List<Vector3> v,List<int> t,List<Vector2> uv,Vector3 a,Vector3 b,Vector3 c,float radius,int steps=12) {
        const int sides=7;int offset=v.Count;
        for(int i=0;i<=steps;i++) {
            float f=i/(float)steps;Vector3 p=(1-f)*(1-f)*a+2*(1-f)*f*b+f*f*c;Vector3 tangent=((b-a)*(1-f)+(c-b)*f).normalized;Vector3 right=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.95f?Vector3.forward:Vector3.up).normalized;Vector3 up=Vector3.Cross(tangent,right);
            for(int j=0;j<=sides;j++){float angle=j*Mathf.PI*2/sides;v.Add(p+(right*Mathf.Cos(angle)+up*Mathf.Sin(angle))*radius*(1-f*.65f));uv.Add(new Vector2(j/(float)sides,f*8));if(i<steps&&j<sides){int k=offset+i*(sides+1)+j;t.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}}
        }
    }
    static void Lamp(Vector3 p,bool standing) {
        var root=new GameObject(standing?"Standing kuthuvilakku":"Burning stone oil vilakku").transform;root.SetParent(interior,false);root.position=p;
        float h=standing?2.4f:.35f;
        var shape=Lathe("Vilakku shaped bronze",standing?new[]{new Vector2(0,0),new Vector2(.5f,0),new Vector2(.5f,.12f),new Vector2(.25f,.22f),new Vector2(.1f,.7f),new Vector2(.18f,1),new Vector2(.09f,1.8f),new Vector2(.55f,2),new Vector2(.62f,2.2f),new Vector2(.53f,2.3f),new Vector2(.15f,2.2f),new Vector2(0,2.22f)}:new[]{new Vector2(0,0),new Vector2(.45f,0),new Vector2(.55f,.15f),new Vector2(.48f,.3f),new Vector2(.4f,.22f),new Vector2(0,.2f)},24);
        MeshObject("Bronze oil lamp bowl and stem",shape,Vector3.zero,Vector3.one,brass,root);
        int flames=standing?5:1;
        for(int i=0;i<flames;i++) {
            float a=i*Mathf.PI*2/flames;Vector3 fp=new Vector3(Mathf.Cos(a)*(standing?.5f:.2f),h,Mathf.Sin(a)*(standing?.5f:.2f));
            var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Living oil flame";g.transform.SetParent(root,false);g.transform.localPosition=fp;g.transform.localScale=new Vector3(.10f,.27f,.10f);g.GetComponent<Renderer>().sharedMaterial=flame;Object.DestroyImmediate(g.GetComponent<Collider>());
        }
        var light=new GameObject("Warm vilakku light").AddComponent<Light>();light.transform.SetParent(root,false);light.transform.localPosition=Vector3.up*(h+.3f);light.type=LightType.Point;light.color=new Color(1,.58f,.20f);light.intensity=standing?30:12;light.range=standing?19:12;lamps.Add(light);
    }
    static Mesh FindMesh(string start) {
        foreach(string guid in AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/Temple/Jungle"})){string path=AssetDatabase.GUIDToAssetPath(guid);if(System.IO.Path.GetFileName(path).StartsWith(start))return AssetDatabase.LoadAssetAtPath<Mesh>(path);}return null;
    }
    static void Pool(string name,Vector3 at,Vector2 size) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Plane);g.name=name;g.transform.SetParent(temple,false);g.transform.localPosition=at;g.transform.localScale=new Vector3(size.x/10,1,size.y/10);g.GetComponent<Renderer>().sharedMaterial=water;Object.DestroyImmediate(g.GetComponent<Collider>());
    }
    static void Forest() {
        forest=new GameObject("GIANT JUNGLE • dense canopy roots and lianas").transform;
        Mesh[] wood=new Mesh[5],leaves=new Mesh[5];for(int i=0;i<5;i++){wood[i]=FindMesh("TreeBark"+i+"_");leaves[i]=FindMesh("TreeLeaves"+i+"_");}fernMesh=FindMesh("JungleFern_");
        Random.InitState(7474);int count=0;
        System.Action<Vector3,float,int> tree=(at,size,variant)=> {
            var root=new GameObject("Giant ancient jungle tree "+count++).transform;root.SetParent(forest,false);root.localPosition=at;root.localScale=Vector3.one*size;root.localRotation=Quaternion.Euler(0,Random.Range(0,360),0);
            MeshObject("Twisting trunk and buttress roots",wood[variant],Vector3.zero,Vector3.one,bark,root);
            if(leaves[variant])MeshObject("Dense irregular living canopy",leaves[variant],Vector3.zero,Vector3.one,leaf,root);
            var c=root.gameObject.AddComponent<CapsuleCollider>();c.center=Vector3.up*16;c.height=32;c.radius=1.8f;
        };
        for(int side=-1;side<=1;side+=2)for(int row=0;row<3;row++)for(int i=0;i<16;i++)tree(new Vector3(side*(248+row*43+Random.Range(-12,12)),0,-190+i*36+Random.Range(-10,10)),Random.Range(1.5f,2.5f),i%5);
        for(int row=0;row<2;row++)for(int i=0;i<19;i++)tree(new Vector3(-365+i*40,0,335+row*44+Random.Range(-10,10)),Random.Range(1.7f,2.7f),(i+row)%5);
        foreach(int side in new[]{-1,1})for(int i=0;i<6;i++)tree(new Vector3(side*(31+i*9+Random.Range(-3,3)),0,-185+i*20),Random.Range(1.6f,2.15f),i%5);
        for(int i=0;i<2200;i++) {
            float x=Random.Range(-410,410),z=Random.Range(-220,420);if(Mathf.Abs(x)<15&&z<280)continue;
            if(Mathf.Abs(x)<220&&z>-20&&z<310)continue;
            var root=new GameObject("Dense jungle fern").transform;root.SetParent(forest,false);root.localPosition=new Vector3(x,0,z);root.localScale=Vector3.one*Random.Range(.6f,1.6f);root.localRotation=Quaternion.Euler(0,Random.Range(0,360),0);if(fernMesh)MeshObject("Fern fronds",fernMesh,Vector3.zero,Vector3.one,leaf,root);
        }
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<230;i++) {
            float x=(i%2==0?-1:1)*Random.Range(22,390),z=Random.Range(-185,350),height=Random.Range(35,95);if(Mathf.Abs(x)<225&&z>0)continue;
            Tube(v,t,uv,new Vector3(x,height,z),new Vector3(x+5,height*.5f,z+3),new Vector3(x-3,2,z+9),.12f);
        }
        for(int i=0;i<110;i++) {
            float x=(i%2==0?-1:1)*Random.Range(15,100),z=Random.Range(-20,160),h=Random.Range(33,52);
            Tube(v,t,uv,new Vector3(x,h,z),new Vector3(x+3,18,z-4),new Vector3(x+Random.Range(-5,5),5,z-11),.17f);
        }
        MeshObject("Long hanging lianas and temple roots",SaveMesh("Lianas",v,t,uv),Vector3.zero,Vector3.one,bark,forest);
    }
    public static void Build() {
        System.IO.Directory.CreateDirectory(dir);EditorSceneManager.SaveOpenScenes();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);serial=0;lamps=new List<Light>();
        temple=new GameObject("NEW SACRED JUNGLE TEMPLE • 440m architecture").transform;interior=new GameObject("ENTERABLE TEMPLE • lamps and Shivalingam").transform;
        rock=Clone("Ancient mossy carved stone","Assets/Temple/Photographic/Scanned ancient masonry.mat",new Color(.82f,.87f,.76f));
        foreach(string key in new[]{"Diffuse","nor_gl","arm"}) {
            string path="Assets/Temple/Photographic/mossy_rock_"+key+".jpg";AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new System.Exception("Moss scan missing");importer.textureType=key=="nor_gl"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=key=="Diffuse";importer.anisoLevel=8;importer.SaveAndReimport();rock.SetTexture(key=="Diffuse"?"_BaseMap":key=="nor_gl"?"_NormalTex":"_ArmTex",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        rock.SetFloat("_Scale",.35f);rock.SetFloat("_BlockStrength",.2f);
        trim=Clone("Weathered carved granite trim","Assets/Temple/Photographic/Scanned carved granite.mat",new Color(.68f,.73f,.64f));moss=Clone("Thick moss on temple ledges",dir+"Ancient mossy carved stone.mat",new Color(.44f,.64f,.29f));moss.SetFloat("_Scale",.7f);
        bark=Clone("Wet giant tree bark","Assets/Temple/Jungle/Damp ancient bark.mat",new Color(.30f,.35f,.28f));leaf=Clone("Emerald jungle canopy","Assets/Temple/Jungle/Dark broad jungle foliage.mat",new Color(.26f,.43f,.16f));soil=Clone("Damp jungle ground","Assets/Temple/Photographic/Scanned forest earth.mat",new Color(.72f,.82f,.66f));
        brass=Clone("Aged brass lamps",null,new Color(.37f,.23f,.065f));brass.SetFloat("_Metallic",.8f);brass.SetFloat("_Smoothness",.48f);
        black=Clone("Polished black granite Shivalingam",null,new Color(.032f,.038f,.034f));black.SetFloat("_Smoothness",.70f);
        white=Clone("Sacred vibhuti white",null,new Color(.78f,.79f,.70f));flame=Clone("Oil flame emission",null,new Color(1,.45f,.04f));flame.EnableKeyword("_EMISSION");flame.SetColor("_EmissionColor",new Color(8,3,.3f));
        water=new Material(Shader.Find("Temple/Living Water"));water.SetColor("_Tint",new Color(.07f,.30f,.25f,.82f));AssetDatabase.CreateAsset(water,dir+"Jungle pools.mat");fall=new Material(water);fall.SetFloat("_Fall",1);AssetDatabase.CreateAsset(fall,dir+"Flowing waterfalls.mat");
        columnMesh=Lathe("Ring carved temple column",new[]{new Vector2(.85f,0),new Vector2(1,.025f),new Vector2(1,.045f),new Vector2(.7f,.07f),new Vector2(.7f,.09f),new Vector2(.9f,.11f),new Vector2(.9f,.13f),new Vector2(.65f,.15f),new Vector2(.62f,.80f),new Vector2(.84f,.82f),new Vector2(.84f,.85f),new Vector2(.65f,.87f),new Vector2(.95f,.90f),new Vector2(.95f,.94f),new Vector2(.72f,.96f),new Vector2(.75f,1)},40);
        // Main hall is a large actual building with a traversable interior, not an enlarged ground plane.
        Block("Grand mandapam raised foundation",new Vector3(0,2.9f,86),new Vector3(220,6,220),rock);
        for(int i=0;i<5;i++)Block("Mandapam deeply moulded plinth",new Vector3(0,.45f+i*1.1f,86),new Vector3(225-i*.7f,.5f,225-i*.7f),i%2==0?moss:trim);
        for(int side=-1;side<=1;side+=2) {
            Block("Great entrance gateway pier",new Vector3(side*48,26,0),new Vector3(78,40,26),rock);
            foreach(float x in new[]{20f,42f,64f,86f})Column(side*x,-17,6,34,2.7f);
            for(int x=0;x<4;x++)for(int z=0;z<8;z++)Column(side*(22+x*23),28+z*22,6,28,2);
        }
        Block("Open gateway massive lintel",new Vector3(0,46,0),new Vector3(19,12,26),trim);
        Tower(new Vector3(0,48,0),210,38,6,8.5f);
        // Roof bays and coffers retain a few openings for canopy daylight.
        for(int x=0;x<6;x++)for(int z=0;z<7;z++) {
            if((x==2&&z==3)||(x==3&&z==3)||(x==1&&z==5))continue;
            Block("Ancient mandapam roof slab",new Vector3((x-2.5f)*36.5f,38,28+z*24),new Vector3(36.4f,3.5f,23.9f),rock);
            Block("Moss-covered roof layer",new Vector3((x-2.5f)*36.5f,40,28+z*24),new Vector3(36.6f,.35f,24.1f),moss);
        }
        for(int z=0;z<8;z++)Block("Interior stone ceiling crossbeam",new Vector3(0,35.9f,28+z*22),new Vector3(220,1.3f,2.6f),trim);
        // Wide, walkable staircase: 30 real steps, each 20 cm high.
        for(int i=0;i<30;i++)Block("Great mossy entrance stair",new Vector3(0,.1f+i*.1f,-70+i*1.5f),new Vector3(24,.2f+i*.2f,1.6f),i%6==0?moss:rock);
        Block("Stair top stone landing",new Vector3(0,3,-25),new Vector3(25,6,6),rock);
        for(int side=-1;side<=1;side+=2)for(int i=0;i<15;i++)Block("Broken stepped stair balustrade",new Vector3(side*14,.7f+i*.20f,-70+i*3),new Vector3(2.2f,1.4f+i*.4f,3),moss);
        // Side wings give the temple a 440m-wide architectural presence.
        for(int side=-1;side<=1;side+=2) {
            Block("Large side mandapam foundation",new Vector3(side*164,2.9f,80),new Vector3(68,6,170),rock);
            Block("Covered connecting stone bridge",new Vector3(side*120,2.9f,75),new Vector3(25,6,24),rock);
            for(int a=0;a<3;a++)for(int b=0;b<9;b++)Column(side*164+(a-1)*24,b*19+4,6,23,1.8f);
            for(int i=0;i<4;i++)Block("Side hall roof cornice",new Vector3(side*164,31+i*.5f,80),new Vector3(72+i,1,174+i),i%2==0?rock:moss);
            Tower(new Vector3(side*164,34,80),61,61,4,5.4f);
            Block("Outer ancient temple boundary",new Vector3(side*219,9,105),new Vector3(4,18,310),rock);
            for(int i=0;i<18;i++)Block("Boundary carved buttress",new Vector3(side*216,11,-38+i*17),new Vector3(5,22,3),trim);
        }
        Block("Rear enclosure stone wall",new Vector3(0,9,260),new Vector3(440,18,4),rock);
        // Fully hollow sanctuary: split front wall creates a genuine doorway.
        Block("Sanctum floor",new Vector3(0,5.6f,220),new Vector3(80,1,80),trim,interior);
        foreach(int side in new[]{-1,1}) {
            Block("Sanctum side wall",new Vector3(side*39,26,220),new Vector3(3,40,80),rock,interior);
            Block("Sanctum doorway jamb",new Vector3(side*24,26,181),new Vector3(32,40,3),rock,interior);
            for(int i=0;i<3;i++)Column(side*26,196+i*22,6,28,1.7f);
        }
        Block("Sanctum open doorway lintel",new Vector3(0,38,181),new Vector3(16,16,3),trim,interior);
        Block("Sanctum rear wall",new Vector3(0,26,259),new Vector3(80,40,3),rock,interior);
        Block("Sanctum ceiling",new Vector3(0,45,220),new Vector3(82,2,82),trim,interior);
        Tower(new Vector3(0,47,220),92,92,7,11);
        // Shivalingam: rounded vertical black granite linga, elliptical yoni and drainage spout.
        var yoni=Lathe("Yoni peetham turned granite",new[]{new Vector2(0,0),new Vector2(5.5f,0),new Vector2(6.3f,.25f),new Vector2(6.3f,.65f),new Vector2(5.8f,.9f),new Vector2(6.5f,1.15f),new Vector2(6.5f,1.45f),new Vector2(5.9f,1.6f),new Vector2(0,1.6f)},64);
        Block("Sivalingam sacred pedestal",new Vector3(0,6.7f,236),new Vector3(14,1.3f,13),trim,interior);
        MeshObject("SIVALINGAM • elliptical yoni peetham",yoni,new Vector3(0,7.35f,236),new Vector3(1.1f,1,1),black,interior,true);
        var lingam=Lathe("Rounded Shiva linga mesh",new[]{new Vector2(0,0),new Vector2(2.2f,0),new Vector2(2.2f,4.7f),new Vector2(2.16f,5.2f),new Vector2(2.0f,5.8f),new Vector2(1.6f,6.4f),new Vector2(.9f,6.9f),new Vector2(0,7.1f)},64);
        MeshObject("SIVALINGAM • polished sacred black stone",lingam,new Vector3(0,8.95f,236),Vector3.one,black,interior,true);
        Block("Yoni drainage spout",new Vector3(0,8.15f,228),new Vector3(2.3f,.65f,7),black,interior);
        for(int side=-1;side<=1;side+=2)Block("Yoni channel raised rim",new Vector3(side*1.1f,8.65f,228),new Vector3(.2f,.45f,7),black,interior);
        for(int band=0;band<3;band++) {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            for(int j=0;j<=32;j++){float a=Mathf.Lerp(-.80f,.80f,j/32f);for(int k=0;k<2;k++){v.Add(new Vector3(Mathf.Sin(a)*2.215f,3.55f+band*.42f+k*.20f,-Mathf.Cos(a)*2.215f));uv.Add(new Vector2(j/32f,k));}if(j<32){int ix=j*2;t.AddRange(new[]{ix,ix+1,ix+2,ix+1,ix+3,ix+2});}}
            MeshObject("Three sacred vibhuti bands",SaveMesh("Vibhuti",v,t,uv),new Vector3(0,8.95f,236),Vector3.one,white,interior);
        }
        var red=Clone("Kumkum",null,new Color(.52f,.028f,.012f));var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);dot.name="Sacred kumkum mark";dot.transform.SetParent(interior,false);dot.transform.localPosition=new Vector3(0,13.25f,233.77f);dot.transform.localScale=new Vector3(.40f,.4f,.07f);dot.GetComponent<Renderer>().sharedMaterial=red;Object.DestroyImmediate(dot.GetComponent<Collider>());
        // Actual visible burning vilakkus line the entrance and illuminate the interior.
        for(int z=-5;z<=165;z+=22)foreach(int side in new[]{-1,1})Lamp(new Vector3(side*11,6,z),true);
        foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)Lamp(new Vector3(side*7.8f,6,204+i*11),true);
        for(int i=0;i<22;i++)foreach(int side in new[]{-1,1})Lamp(new Vector3(side*13,.1f+Mathf.Clamp((i*7-95)/1.5f,0,30)*.2f,-165+i*7),false);
        var life=interior.gameObject.AddComponent<SacredTempleLife>();life.lamps=lamps.ToArray();
        // Ground is mostly jungle, with a narrow processional route and two cool pools.
        var ground=Block("Jungle earth with terrain collision",new Vector3(0,-1,90),new Vector3(900,1.6f,800),soil,null);ground.transform.SetParent(null);
        for(int i=0;i<26;i++)Block("Worn approach flagstone",new Vector3(Mathf.Sin(i)*.25f,-.05f,-185+i*4.5f),new Vector3(14,.25f,4.25f),i%5==0?moss:trim);
        for(int side=-1;side<=1;side+=2)Pool("Emerald jungle pool",new Vector3(side*45,-.10f,-82),new Vector2(55,55));
        Forest();Random.InitState(320);
        for(int i=0;i<600;i++) {
            float x=Random.Range(-220,220),z=Random.Range(-40,280);if(Mathf.Abs(x)<17)continue;
            var g=Block("Weathered fallen temple block",new Vector3(x,Random.Range(.15f,.8f),z),new Vector3(Random.Range(.7f,3.3f),Random.Range(.4f,1.6f),Random.Range(.6f,2.2f)),i%3==0?moss:rock,null,false);g.transform.localRotation=Quaternion.Euler(Random.Range(-18,18),Random.Range(0,360),Random.Range(-15,15));
        }
        // Ferns grow from masonry ledges and roof joints, not a clean newly-built silhouette.
        for(int i=0;i<420;i++) {
            float side=i%2==0?-1:1,x=side*Random.Range(16,100),z=Random.Range(18,175);
            if(fernMesh)MeshObject("Roof and ledge overgrowth",fernMesh,new Vector3(x,40.2f,z),Vector3.one*Random.Range(.45f,1.2f),leaf);
        }
        // Waterfalls sit beside and behind the temple, leaving the route dry and traversable.
        foreach(int side in new[]{-1,1}) {
            Block("Jungle rock escarpment",new Vector3(side*258,48,295),new Vector3(48,96,50),rock);
            Block("Flowing waterfall curtain",new Vector3(side*258,51,268),new Vector3(15,91,.1f),fall,null,false);
            Pool("Waterfall plunge pool",new Vector3(side*258,0,257),new Vector2(56,45));
        }
        var sun=new GameObject("Soft jungle canopy sunlight").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(.92f,.98f,.86f);sun.intensity=2;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(42,-32,0);sun.shadowBias=.02f;sun.shadowNormalBias=.12f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/Photographic/Photographed daylight sky.mat");RenderSettings.skybox=sky;RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.35f,.44f,.39f);RenderSettings.ambientEquatorColor=new Color(.19f,.28f,.22f);RenderSettings.ambientGroundColor=new Color(.08f,.12f,.09f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.28f,.40f,.34f);RenderSettings.fogDensity=.0027f;
        var player=new GameObject("PLAYER • explore the new sacred jungle temple");player.transform.position=new Vector3(0,.4f,-166);var controller=player.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.35f;controller.center=Vector3.up*.9f;controller.stepOffset=.5f;controller.skinWidth=.04f;controller.slopeLimit=50;
        var cg=new GameObject("Main Camera");cg.tag="MainCamera";cg.transform.SetParent(player.transform,false);cg.transform.localPosition=Vector3.up*1.65f;var cam=cg.AddComponent<Camera>();cam.fieldOfView=70;cam.nearClipPlane=.12f;cam.farClipPlane=1000;cam.allowHDR=true;cg.AddComponent<AudioListener>();
        var cd=cam.GetUniversalAdditionalCameraData();cd.renderPostProcessing=true;cd.volumeLayerMask=1;cd.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;cd.antialiasingQuality=AntialiasingQuality.High;
        var torch=cg.AddComponent<Light>();torch.type=LightType.Spot;torch.range=40;torch.intensity=7;torch.spotAngle=65;torch.color=new Color(.88f,.96f,.88f);torch.shadows=LightShadows.Soft;
        var explorer=player.AddComponent<JungleTempleExplorer>();explorer.view=cam;explorer.torch=torch;explorer.verificationRoute=new[]{new Vector3(0,0,-72),new Vector3(0,6,-24),new Vector3(0,6,22),new Vector3(0,6,92),new Vector3(0,6,165),new Vector3(0,6,197),new Vector3(0,6,216)};
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,dir+"Emerald jungle atmosphere.asset");profile.Add<Tonemapping>(true).mode.value=TonemappingMode.ACES;var color=profile.Add<ColorAdjustments>(true);color.postExposure.value=.75f;color.contrast.value=10;color.saturation.value=-6;profile.Add<Vignette>(true).intensity.value=.14f;var bloom=profile.Add<Bloom>(true);bloom.threshold.value=1.5f;bloom.intensity.value=.12f;
        var volume=new GameObject("Emerald jungle light response").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        var urp=UniversalRenderPipeline.asset;urp.supportsHDR=true;urp.shadowDistance=350;urp.shadowCascadeCount=4;QualitySettings.shadowDistance=350;
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/SacredJungleShivaTemple.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Temple/Scenes/SacredJungleShivaTemple.unity",true)};
        Selection.activeGameObject=temple.gameObject;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,45,35),Quaternion.Euler(12,0,0),220);
        Debug.Log("SACRED_JUNGLE_READY: completely new 440m-wide architecture, accessible halls, rounded Shivalingam and "+lamps.Count+" burning vilakkus.");
    }
    public static void RemoveSupersededScenes() {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Temple/Scenes/SacredJungleShivaTemple.unity")throw new System.Exception("Replacement temple must be active before removing superseded scenes");
        foreach(string name in new[]{"ReferenceTemple","AncientHinduTemple","AncientForestRuins","GrandTempleRealism","JungleTempleExplorer"})AssetDatabase.DeleteAsset("Assets/Temple/Scenes/"+name+".unity");
        foreach(string path in new[]{"Assets/Temple/Temple.prefab","Assets/Temple/Ancient/AncientTemple.prefab","Assets/Temple/Ancient/CarvedStoneMandapam.prefab"})AssetDatabase.DeleteAsset(path);
        AssetDatabase.SaveAssets();
    }
    public static void FinishStoneDetail() {
        temple=GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture").transform;
        rock=AssetDatabase.LoadAssetAtPath<Material>(dir+"Ancient mossy carved stone.mat");trim=AssetDatabase.LoadAssetAtPath<Material>(dir+"Weathered carved granite trim.mat");moss=AssetDatabase.LoadAssetAtPath<Material>(dir+"Thick moss on temple ledges.mat");leaf=AssetDatabase.LoadAssetAtPath<Material>(dir+"Emerald jungle canopy.mat");soil=AssetDatabase.LoadAssetAtPath<Material>(dir+"Damp jungle ground.mat");fernMesh=FindMesh("JungleFern_");
        rock.SetColor("_BaseColor",new Color(.66f,.72f,.59f));trim.SetColor("_BaseColor",new Color(.70f,.71f,.60f));moss.SetColor("_BaseColor",new Color(.30f,.46f,.19f));soil.SetColor("_BaseColor",new Color(.43f,.56f,.36f));
        var shadow=Clone("Deep aged architectural recess",null,new Color(.10f,.14f,.10f));shadow.SetFloat("_Smoothness",.08f);
        foreach(var r in temple.GetComponentsInChildren<Renderer>())if(r.name=="Deep architectural tower recess")r.sharedMaterial=shadow;
        // Stone arch mouldings replace the plain thin-window impression of the tower bays.
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        const int segments=24,sides=8;
        for(int i=0;i<=segments;i++)for(int j=0;j<=sides;j++) {
            float a=i*Mathf.PI/segments,b=j*Mathf.PI*2/sides;
            v.Add(new Vector3(Mathf.Cos(a)*(1.7f+Mathf.Cos(b)*.24f),Mathf.Sin(a)*(1.7f+Mathf.Cos(b)*.24f),Mathf.Sin(b)*.24f));uv.Add(new Vector2(i/(float)segments,j/(float)sides));
            if(i<segments&&j<sides){int k=i*(sides+1)+j;t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}
        }
        var arch=SaveMesh("Carved horseshoe arch",v,t,uv);
        for(int tier=0;tier<6;tier++) {
            float w=210-tier*210*.105f,d=38-tier*38*.10f,y=48+tier*8.5f;int bays=Mathf.Max(3,11-tier);
            for(int j=0;j<bays;j++) {
                float xx=(j-(bays-1)*.5f)*(w-6)/bays+1.7f;
                MeshObject("Traditional carved kudu arch",arch,new Vector3(xx,y+5.6f,-d*.5f-.42f),Vector3.one,trim);
                for(int side=-1;side<=1;side+=2)Block("Kudu carved jamb",new Vector3(xx+side*1.7f,y+4.2f,-d*.5f-.42f),new Vector3(.48f,2.8f,.48f),trim,null,false);
                Block("Kudu moulded sill",new Vector3(xx,y+2.8f,-d*.5f-.42f),new Vector3(4,.45f,.8f),moss,null,false);
            }
        }
        foreach(int side in new[]{-1,1})for(int i=0;i<4;i++) {
            float x=side*(28+i*17),z=-13.16f;
            Block("Gateway framed floral panel",new Vector3(x,23,z),new Vector3(7,14,.15f),shadow,null,false);
            for(int jamb=-1;jamb<=1;jamb+=2)Block("Carved floral panel jamb",new Vector3(x+jamb*3.8f,23,z-.2f),new Vector3(.9f,15,.8f),trim,null,false);
            Block("Floral panel heavy lintel",new Vector3(x,31,z-.3f),new Vector3(9,1.2f,1.4f),moss,null,false);
            Lotus(new Vector3(x,23,z-.3f),2.2f);
        }
        Random.InitState(57);
        for(int i=0;i<180;i++) {
            float side=i%2==0?-1:1,x=side*Random.Range(17f,55f),z=Random.Range(-175f,-62f);
            if(fernMesh)MeshObject("Near-path lush fern",fernMesh,new Vector3(x,.02f,z),Vector3.one*Random.Range(.7f,1.6f),leaf,temple);
        }
        var sanctum=GameObject.Find("ENTERABLE TEMPLE • lamps and Shivalingam").transform;
        // Warm stone bays and mouldings give the large interior walls architectural scale.
        foreach(int side in new[]{-1,1})for(int bay=0;bay<5;bay++) {
            float z=190+bay*14;
            Block("Sanctum wall carved pilaster",new Vector3(side*36.7f,23,z),new Vector3(1.8f,34,3),trim,sanctum);
            Block("Sanctum moss-lined cornice",new Vector3(side*36,39,z),new Vector3(3,.8f,14),moss,sanctum);
        }
        EditorUtility.SetDirty(rock);EditorUtility.SetDirty(trim);EditorUtility.SetDirty(moss);EditorUtility.SetDirty(soil);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
    public static void Capture(string filename) {
        ShaderUtil.allowAsyncCompilation=false;var camera=Camera.main;var rt=new RenderTexture(1920,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1920,1200,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1920,1200),0,0);tex.Apply();System.IO.File.WriteAllBytes(filename,tex.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);
    }
}
