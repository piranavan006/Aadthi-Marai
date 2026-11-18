using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

public static class TemplePhotographic
{
    const string folder="Assets/Temple/Photographic/";
    static readonly Dictionary<string,Mesh> bevels=new Dictionary<string,Mesh>();
    static Texture2D Tex(string name,bool normal=false,bool linear=false) {
        string path=folder+name+".jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer==null)throw new System.Exception("Missing scanned texture "+path);
        importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!normal&&!linear;importer.anisoLevel=8;importer.maxTextureSize=2048;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Scan(string name,string scan,float scale,Color tint) {
        var shader=Shader.Find("Temple/Scanned World Stone");if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception("Scanned stone shader has errors");
        var m=new Material(shader);m.name=name;m.SetTexture("_BaseMap",Tex(scan+"_Diffuse"));m.SetTexture("_NormalTex",Tex(scan+"_nor_gl",true));m.SetTexture("_ArmTex",Tex(scan+"_arm",false,true));m.SetFloat("_Scale",scale);m.SetColor("_BaseColor",tint);m.SetFloat("_NormalStrength",.55f);AssetDatabase.CreateAsset(m,folder+name+".mat");return m;
    }
    static void Face(List<Vector3> vertices,List<int> triangles,List<Vector2> uv,Vector3[] points,Vector3 size) {
        Vector3 center=Vector3.zero;foreach(var p in points)center+=p;center/=points.Length;
        if(Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),center)<0)System.Array.Reverse(points);
        int index=vertices.Count;foreach(var p in points){vertices.Add(new Vector3(p.x/size.x,p.y/size.y,p.z/size.z));uv.Add(new Vector2(p.x+p.z,p.y+p.z));}
        for(int i=1;i<points.Length-1;i++)triangles.AddRange(new[]{index,index+i,index+i+1});
    }
    public static Mesh Bevel(Vector3 s) {
        string key=s.x.ToString("F2")+"_"+s.y.ToString("F2")+"_"+s.z.ToString("F2");if(bevels.ContainsKey(key))return bevels[key];var saved=AssetDatabase.LoadAssetAtPath<Mesh>(folder+"Beveled_"+key+".asset");if(saved){bevels[key]=saved;return saved;}
        Vector3 h=s*.5f;float b=Mathf.Min(.07f,Mathf.Min(s.x,Mathf.Min(s.y,s.z))*.13f);Vector3 q=h-Vector3.one*b;
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int axis=0;axis<3;axis++)for(int side=-1;side<=1;side+=2) {
            int a=(axis+1)%3,c=(axis+2)%3;Vector3[] points=new Vector3[4];int[] aa={-1,1,1,-1},bb={-1,-1,1,1};
            for(int i=0;i<4;i++){Vector3 p=Vector3.zero;p[axis]=side*h[axis];p[a]=aa[i]*q[a];p[c]=bb[i]*q[c];points[i]=p;}Face(v,t,uv,points,s);
        }
        for(int axis=0;axis<3;axis++)for(int a=-1;a<=1;a+=2)for(int c=-1;c<=1;c+=2) {
            int ax=(axis+1)%3,bx=(axis+2)%3;Vector3 p=Vector3.zero;p[axis]=-q[axis];p[ax]=a*h[ax];p[bx]=c*q[bx];Vector3 p2=p;p2[axis]=q[axis];Vector3 p3=p2;p3[ax]=a*q[ax];p3[bx]=c*h[bx];Vector3 p4=p3;p4[axis]=-q[axis];Face(v,t,uv,new[]{p,p2,p3,p4},s);
        }
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)Face(v,t,uv,new[]{new Vector3(x*h.x,y*q.y,z*q.z),new Vector3(x*q.x,y*h.y,z*q.z),new Vector3(x*q.x,y*q.y,z*h.z)},s);
        var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,folder+"Beveled_"+key+".asset");bevels.Add(key,m);return m;
    }
    static bool IsHallPart(string name) {
        return !name.StartsWith("Panel ") && name!="Recessed carved stone panel";
    }
    static float GroundHeight(float x,float z) {
        float radius=new Vector2(x,z-60).magnitude;float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(180,290,radius));
        return -.8f+blend*(Mathf.PerlinNoise(x*.005f+4,z*.005f+7)*24+Mathf.PerlinNoise(x*.017f,z*.017f)*4);
    }
    public static void Apply() {
        if(!UniversalRenderPipeline.asset)throw new System.Exception("URP must be active");
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Temple/Scenes/GrandTempleRealism.unity");
        AssetDatabase.Refresh();
        var masonry=Scan("Scanned ancient masonry","rock_surface",.50f,new Color(.93f,.91f,.85f));masonry.SetFloat("_BlockStrength",.8f);
        var dressed=Scan("Scanned carved granite","rock_surface",.7f,new Color(.78f,.74f,.67f));
        var paving=Scan("Scanned courtyard paving","monastery_stone_floor",.19f,new Color(.87f,.85f,.79f));
        var forest=Scan("Scanned forest earth","forest_ground_04",.22f,Color.white);
        int changed=0,beveled=0;
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            var mat=r.sharedMaterial;if(!mat)continue;string name=mat.name;
            if(name.Contains("Aged granite")||name.Contains("Aged limewash"))r.sharedMaterial=masonry;
            else if(name.Contains("Worn carved stone")||name.Contains("Sculpture granite")||name.Contains("Broken dark granite"))r.sharedMaterial=dressed;
            else if(name.Contains("Forest floor")||name.Contains("Earth and courtyard"))r.sharedMaterial=forest;
            if(r.name=="Sacred stone courtyard"||r.name.Contains("Path paving"))r.sharedMaterial=paving;
            if(r.sharedMaterial==masonry||r.sharedMaterial==dressed||r.sharedMaterial==paving) {
                changed++;var mf=r.GetComponent<MeshFilter>();var s=r.transform.localScale;
                if(mf&&mf.sharedMesh&&mf.sharedMesh.name=="Cube"&&s.x>.18f&&s.y>.18f&&s.z>.18f&&Mathf.Max(s.x,Mathf.Max(s.y,s.z))<180) {mf.sharedMesh=Bevel(s);beveled++;}
            }
        }
        // Remove the black grid that made the courtyard look like a drawing.
        foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))if(tr.name=="Courtyard long paving joint"||tr.name=="Courtyard cross paving joint"||tr.name=="Moss in courtyard cracks")Object.DestroyImmediate(tr.gameObject);
        var temple=GameObject.Find("ANCIENT HINDU TEMPLE • 180m precinct").transform;
        var source=GameObject.Find("Reference-style carved stone detail").transform;
        var wings=new GameObject("Expanded pillared temple precinct").transform;wings.SetParent(temple,false);
        // A matching west hall and two connected great halls extend the precinct, not just its scale.
        Vector3[] offsets={new Vector3(-78,0,0),new Vector3(-39,0,-76),new Vector3(-39,0,-101)};
        for(int wing=0;wing<offsets.Length;wing++) {
            var parent=new GameObject(wing==0?"Western carved mandapam":"Great approach hall "+wing).transform;parent.SetParent(wings,false);parent.localPosition=offsets[wing];
            foreach(Transform part in source)if(IsHallPart(part.name)&&part.localPosition.x>20&&part.localPosition.x<58&&part.localPosition.z>-26&&part.localPosition.z<8){var copy=Object.Instantiate(part.gameObject,parent);copy.name=part.name;}
        }
        // A separate large outer courtyard gives the gate and halls a monumental setting.
        var outer=GameObject.CreatePrimitive(PrimitiveType.Cube);outer.name="Grand outer stone forecourt • 310 x 160m";outer.transform.position=new Vector3(0,-.32f,-120);outer.transform.localScale=new Vector3(310,.4f,160);outer.GetComponent<Renderer>().sharedMaterial=paving;
        // Uneven forest terrain replaces the featureless horizon plane.
        const int n=120;var verts=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){float px=-600+x*10,pz=-500+z*10;verts.Add(new Vector3(px,GroundHeight(px,pz),pz));uv.Add(new Vector2(px*.1f,pz*.1f));if(x<n&&z<n){int k=z*(n+1)+x;tris.AddRange(new[]{k,k+n+1,k+1,k+1,k+n+1,k+n+2});}}
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"ForestTerrain.asset");var terrain=new GameObject("Uneven forest landscape");terrain.AddComponent<MeshFilter>().sharedMesh=mesh;terrain.AddComponent<MeshRenderer>().sharedMaterial=forest;
        foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
            if(tr.name.StartsWith("Old forest tree")) {var p=tr.position;p.y=GroundHeight(p.x,p.z);tr.position=p;}
            if(tr.name=="Broad forest landscape"||tr.name=="Landscape")tr.gameObject.SetActive(false);
            if(tr.name=="Buttress roots")tr.gameObject.SetActive(false);
        }
        // HDR sky drives reflection and diffuse environment lighting.
        var hi=(TextureImporter)AssetImporter.GetAtPath(folder+"overcast_soil.hdr");hi.textureShape=TextureImporterShape.Texture2D;hi.sRGBTexture=false;hi.maxTextureSize=2048;hi.SaveAndReimport();
        var sky=new Material(Shader.Find("Skybox/Panoramic"));sky.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture>(folder+"overcast_soil.hdr"));sky.SetFloat("_Exposure",.9f);sky.SetFloat("_Rotation",135);AssetDatabase.CreateAsset(sky,folder+"Photographed daylight sky.mat");RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1.05f;RenderSettings.reflectionIntensity=.8f;
        var sun=GameObject.Find("Warm morning sun").GetComponent<Light>();sun.intensity=1.65f;sun.color=new Color(1,.97f,.9f);sun.transform.rotation=Quaternion.Euler(46,-42,0);sun.shadowBias=.02f;sun.shadowNormalBias=.12f;sun.shadowStrength=.85f;
        RenderSettings.fogDensity=.00032f;RenderSettings.fogColor=new Color(.66f,.69f,.68f);DynamicGI.UpdateEnvironment();
        var urp=UniversalRenderPipeline.asset;urp.supportsHDR=true;urp.shadowDistance=400;urp.shadowCascadeCount=4;urp.renderScale=1;
        var cam=Camera.main;cam.allowHDR=true;cam.farClipPlane=1500;cam.nearClipPlane=.25f;
        cam.transform.position=new Vector3(113,12,-151);cam.transform.LookAt(new Vector3(0,35,-13));cam.fieldOfView=64;
        var cameraData=cam.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;cameraData.volumeLayerMask=1;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;cameraData.antialiasingQuality=AntialiasingQuality.High;cameraData.renderShadows=true;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,folder+"Natural camera response.asset");
        profile.Add<Tonemapping>(true).mode.value=TonemappingMode.ACES;
        var color=profile.Add<ColorAdjustments>(true);color.postExposure.value=.55f;color.contrast.value=8;color.saturation.value=-8;
        var vignette=profile.Add<Vignette>(true);vignette.intensity.value=.12f;vignette.smoothness.value=.65f;
        var volume=new GameObject("Natural photographic response").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        // Existing PC renderer already includes SSAO; tune contact shading at architectural scale.
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        foreach(var feature in renderer.rendererFeatures)if(feature&&feature.GetType().Name=="ScreenSpaceAmbientOcclusion") {
            feature.SetActive(true);var settings=new SerializedObject(feature);var p=settings.FindProperty("m_Settings.Intensity");if(p!=null)p.floatValue=1.25f;p=settings.FindProperty("m_Settings.Radius");if(p!=null)p.floatValue=.7f;p=settings.FindProperty("m_Settings.DirectLightingStrength");if(p!=null)p.floatValue=.2f;p=settings.FindProperty("m_Settings.Falloff");if(p!=null)p.floatValue=250;settings.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(urp);EditorUtility.SetDirty(renderer);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("REALISM_PASS_OK: "+changed+" scanned stone surfaces; "+beveled+" softened stone meshes; expanded outer forecourt and three mandapam wings.");
    }
    public static void Capture() {
        ShaderUtil.allowAsyncCompilation=false;var c=Camera.main;var rt=new RenderTexture(2200,1400,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var t=new Texture2D(2200,1400,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,2200,1400),0,0);t.Apply();System.IO.File.WriteAllBytes("GrandTempleRealism.png",t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);
    }
}
