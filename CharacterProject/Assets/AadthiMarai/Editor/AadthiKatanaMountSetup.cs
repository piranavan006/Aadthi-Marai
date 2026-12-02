using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AadthiKatanaMountSetup
{
    [MenuItem("AADTHI MARAI/Attach Katana to Backpack")]
    public static void ApplyFromMenu() { Debug.Log(Apply()); }
    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        var hero = UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();
        if (!hero) throw new InvalidOperationException("Character scene must be open.");
        Configure(hero.transform);
        EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);
        EditorSceneManager.SaveScene(hero.gameObject.scene);
        const string path = "Assets/AadthiMarai/AadthiHero.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try { Configure(prefab.transform); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
        return "Diagonal katana and backpack mounts saved in scene and prefab.";
    }
    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    static void Configure(Transform hero)
    {
        var bag = Find(hero, "Adventure Backpack");
        var mount = Find(hero, "Visible Katana");
        mount.SetParent(bag, false);
        mount.localPosition = new Vector3(0f, 0f, -.17f);
        mount.localRotation = Quaternion.Euler(0, 0, -32f);
        mount.localScale = Vector3.one;
        Set(Find(mount,"Katana Sheath"), new Vector3(0,-.14f,0), Quaternion.identity, new Vector3(.035f,.43f,.028f));
        Set(Find(mount,"Katana Guard"), new Vector3(0,.30f,0), Quaternion.identity, new Vector3(.095f,.018f,.065f));
        Set(Find(mount,"Katana Handle"), new Vector3(0,.445f,0), Quaternion.identity, new Vector3(.022f,.14f,.022f));
        var material = Find(mount,"Katana Sheath").GetComponent<Renderer>().sharedMaterial;
        for (int i=0; i<2; i++)
        {
            string name = "Katana Bag Clamp " + i;
            var clamp = bag.Find(name);
            if (!clamp)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                clamp = go.transform;
                clamp.SetParent(bag, false);
            }
            float y = i == 0 ? .16f : -.23f;
            clamp.localPosition = mount.localPosition + mount.localRotation * new Vector3(0,y,0);
            clamp.localRotation = mount.localRotation;
            clamp.localScale = new Vector3(.075f,.045f,.075f);
            clamp.GetComponent<Renderer>().sharedMaterial = material;
        }
        var sword=Find(hero,"Drawn Katana");
        sword.SetParent(mount,false);
        sword.localPosition=new Vector3(0,.28f,0);
        sword.localRotation=Quaternion.Euler(0,0,180);
        sword.localScale=Vector3.one;
        foreach(var r in sword.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
    }
    static void Set(Transform t, Vector3 p, Quaternion r, Vector3 s)
    { t.localPosition=p; t.localRotation=r; t.localScale=s; }
    public static string Preview(string path)
    {
        var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>().transform;
        var go=new GameObject("Temporary Katana Preview Camera");
        var cam=go.AddComponent<Camera>();
        var rt=new RenderTexture(900,1000,24);
        Texture2D tex=null;
        var previous=RenderTexture.active;
        try {
            var movement=hero.GetComponent<AadthiHeroMovement>();
            var activeBones=movement.animator.GetComponentsInChildren<Transform>();
            var right=activeBones.First(t=>t.name=="upperarm01.R");
            var left=activeBones.First(t=>t.name=="upperarm01.L");
            Vector3 anatomicalRight=Vector3.ProjectOnPlane(right.position-left.position,Vector3.up).normalized;
            Vector3 anatomicalForward=Vector3.Cross(anatomicalRight,Vector3.up).normalized;
            go.transform.position=hero.position+Vector3.up*1.25f-anatomicalForward*2.8f;
            go.transform.LookAt(hero.TransformPoint(new Vector3(0,1.08f,0)));
            if(path.Contains("runtime-held"))
            {
                var wrist=movement.animator.GetBoneTransform(HumanBodyBones.RightHand);
                go.transform.position=wrist.position+anatomicalForward*1.65f+anatomicalRight*.20f+Vector3.up*.12f;
                go.transform.LookAt(wrist.position+Vector3.down*.28f);
            }
            cam.fieldOfView=40;
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            tex=new Texture2D(900,1000,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,900,1000),0,0);
            tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToPNG());
        } finally { RenderTexture.active=previous; cam.targetTexture=null; UnityEngine.Object.DestroyImmediate(go); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); if(tex)UnityEngine.Object.DestroyImmediate(tex); }
        return path;
    }
}



