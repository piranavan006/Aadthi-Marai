using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RefineJungle
{
    const string Root="Assets/JungleEnvironment";
    static Texture2D GroundTexture(string name, bool dirt)
    {
        var tex=new Texture2D(512,512,TextureFormat.RGB24,true);tex.name=name;tex.wrapMode=TextureWrapMode.Repeat;
        var rng=new System.Random(dirt?42:91);
        for(int y=0;y<512;y++)for(int x=0;x<512;x++){
            float n=Mathf.PerlinNoise(x*.04f,y*.04f)*.5f+Mathf.PerlinNoise(x*.13f+90,y*.13f)*.3f+(float)rng.NextDouble()*.2f;
            Color a=dirt?new Color(.18f,.13f,.075f):new Color(.10f,.14f,.045f);
            Color b=dirt?new Color(.39f,.29f,.16f):new Color(.27f,.31f,.12f);
            var c=Color.Lerp(a,b,n);
            if(rng.NextDouble()<.025)c*=1.4f;
            tex.SetPixel(x,y,c);
        }
        tex.Apply();AssetDatabase.CreateAsset(tex,Root+"/Terrain/"+name+".asset");return tex;
    }
    public static void Apply()
    {
        var terrain=Object.FindFirstObjectByType<Terrain>();var layers=terrain.terrainData.terrainLayers;
        layers[0].diffuseTexture=GroundTexture("ForestFloor_MossAndLitter",false);layers[0].tileSize=new Vector2(3,3);
        layers[1].diffuseTexture=GroundTexture("DampEarthTrail",true);layers[1].tileSize=new Vector2(3,3);
        EditorUtility.SetDirty(layers[0]);EditorUtility.SetDirty(layers[1]);
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.55f,.62f,.54f));sky.SetColor("_GroundColor",new Color(.22f,.27f,.16f));sky.SetFloat("_Exposure",1.1f);sky.SetFloat("_AtmosphereThickness",1.2f);AssetDatabase.CreateAsset(sky,Root+"/Materials/JungleSky.mat");RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.56f,.61f,.48f);RenderSettings.ambientIntensity=1.2f;RenderSettings.fogColor=new Color(.39f,.47f,.35f);RenderSettings.fogDensity=.009f;
        var sun=RenderSettings.sun;sun.intensity=2.6f;sun.shadowStrength=.65f;sun.transform.rotation=Quaternion.Euler(57,-26,0);
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/Materials/JungleAtmosphere.asset");var grade=profile.Add<ColorAdjustments>();grade.postExposure.Override(.65f);grade.saturation.Override(-12);grade.contrast.Override(7);AssetDatabase.AddObjectToAsset(grade,profile);EditorUtility.SetDirty(profile);
        var understory=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/UnderstoryGreen.mat");understory.color=new Color(.29f,.48f,.13f);understory.SetFloat("_Smoothness",.13f);EditorUtility.SetDirty(understory);
        var canopy=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/CanopyLeaves.mat");canopy.color=new Color(.7f,.84f,.46f);EditorUtility.SetDirty(canopy);
        var camera=Camera.main;camera.clearFlags=CameraClearFlags.Skybox;camera.transform.position=new Vector3(-6,3.1f,-27);camera.transform.LookAt(new Vector3(1,4.2f,31));camera.fieldOfView=64;
        foreach(var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
            if(go.name=="ButtressTreeTrunk")go.localScale*=.65f;
            if(go.name=="Waterfall - animated falling streams")go.localScale=new Vector3(1.4f,1.1f,1);
        }
        DynamicGI.UpdateEnvironment();EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);EditorSceneManager.SaveScene(camera.gameObject.scene);AssetDatabase.SaveAssets();
    }
}
