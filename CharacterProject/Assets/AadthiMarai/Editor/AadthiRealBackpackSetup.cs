using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AadthiRealBackpackSetup
{
    const string Folder = "Assets/AadthiMarai/Models/Adventure/RealisticBackpack/";
    const string Model = Folder + "Aadthi_Real_Trekking_Backpack.fbx";
    const string VisualName = "Real Trekking Backpack";
    const float PackHeight = .52f;

    [MenuItem("AADTHI MARAI/Use Realistic Trekking Backpack")]
    [MenuItem("AADTHI MARAI/Fit Backpack to Body")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Backpack", "Stop Play mode, then choose Use Realistic Trekking Backpack again.", "OK");
            return;
        }
        var hero = UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();
        Transform bag = null;
        if (hero) foreach (var t in hero.GetComponentsInChildren<Transform>(true))
            if (t.name == "Adventure Backpack") { bag = t; break; }
        if (!bag) { Debug.LogError("Open the character scene first. Adventure Backpack was not found."); return; }
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
        if (importer && (importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None))
        {
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!asset) { Debug.LogError("The new backpack FBX has not imported. Refresh assets first."); return; }
        var weave = ImportTexture("Backpack_Nylon_Weave.png", false);
        var normal = ImportTexture("Backpack_Nylon_Normal.png", true);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace backpack visuals");
        var previous = bag.Find(VisualName);
        if (previous) Undo.DestroyObjectImmediate(previous.gameObject);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, bag);
        Undo.RegisterCreatedObjectUndo(instance, "Add trekking backpack");
        instance.name = VisualName;
        instance.transform.localPosition = Vector3.zero;
        // Fit in the existing bag's local coordinate system, preserving the
        // bone attachment, its scale, and every katana socket transform.
        var bounds = LocalBounds(instance, bag);
        if (bounds.size.y < .0001f) { Undo.DestroyObjectImmediate(instance); throw new InvalidOperationException("Backpack has no usable mesh bounds."); }
        instance.transform.localScale *= PackHeight / bounds.size.y;
        bounds = LocalBounds(instance, bag);
        instance.transform.localPosition -= bounds.center;
        FitToTorso(instance,hero);
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            string name = renderer.gameObject.name;
            Color color = new Color(.20f,.245f,.145f);
            float smoothness = .12f, metallic = 0;
            bool fabric = true;
            if (name.Contains("Reinforced")) color = new Color(.115f,.145f,.09f);
            else if (name.Contains("Webbing")) color = new Color(.028f,.034f,.027f);
            else if (name.Contains("Buckles")) { color = new Color(.022f,.025f,.021f); fabric = false; smoothness = .32f; }
            else if (name.Contains("Metal")) { color = new Color(.22f,.235f,.21f); fabric = false; smoothness = .6f; metallic = .7f; }
            else if (name.Contains("Stitching")) { color = new Color(.35f,.37f,.25f); fabric = false; }
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,path);
            }
            Undo.RecordObject(material, "Backpack material");
            material.SetColor("_BaseColor",color);
            material.SetFloat("_Metallic",metallic);
            material.SetFloat("_Smoothness",smoothness);
            if (fabric)
            {
                material.SetTexture("_BaseMap",weave);
                material.SetTextureScale("_BaseMap",new Vector2(5,5));
                material.SetTexture("_BumpMap",normal);
                material.SetFloat("_BumpScale",.45f);
                material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;
        }
        foreach (var renderer in bag.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.transform.IsChildOf(instance.transform)) continue;
            bool swordPart = false;
            for (var t=renderer.transform; t && t!=bag; t=t.parent)
                if (t.name.Contains("Katana")) { swordPart=true; break; }
            if (swordPart) continue;
            Undo.RecordObject(renderer,"Hide old block backpack");
            renderer.enabled = false;
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = instance;
        Debug.Log("Compact trekking backpack fitted: 52 cm overall height, slimmer width and depth, padded side seated against the torso. Save the scene. Undo restores the old fit.");
    }

    static void FitToTorso(GameObject instance,AadthiHeroMovement hero)
    {
        var animator=hero.animator;
        if(!animator || !animator.isHuman) return;
        var left=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
        if(!left || !right || !hips) return;
        Vector3 up=hero.transform.up;
        Vector3 across=Vector3.ProjectOnPlane(right.position-left.position,up).normalized;
        if(across.sqrMagnitude<.5f) return;
        Vector3 forward=Vector3.Cross(across,up).normalized;
        MeshFilter body=null,webbing=null;
        foreach(var f in instance.GetComponentsInChildren<MeshFilter>())
        {
            if(f.name.Contains("Olive")) body=f;
            if(f.name.Contains("Webbing")) webbing=f;
        }
        if(!body || !webbing) return;
        // Infer the padded side from the authored mesh, including the FBX
        // import conversion, rather than guessing a 180-degree rotation.
        Vector3 bodyLocal=instance.transform.InverseTransformPoint(body.transform.TransformPoint(body.sharedMesh.bounds.center));
        Vector3 padLocal=instance.transform.InverseTransformPoint(webbing.transform.TransformPoint(webbing.sharedMesh.bounds.center));
        Vector3 paddedSide=padLocal.z>=bodyLocal.z ? Vector3.forward : Vector3.back;
        instance.transform.rotation=Quaternion.LookRotation(forward,up)*Quaternion.Inverse(Quaternion.LookRotation(paddedSide,Vector3.up));
        var b=LocalBounds(instance,hero.transform);
        float worldHeight=b.size.y*Mathf.Abs(hero.transform.lossyScale.y);
        if(worldHeight>.0001f) instance.transform.localScale*=PackHeight/worldHeight;
        // This is reapplied to a fresh instance, so repeated fitting never
        // keeps shrinking it. Reduce bulk before seating the back panel.
        instance.transform.localScale=Vector3.Scale(instance.transform.localScale,new Vector3(.94f,1f,.78f));
        Vector3 shoulders=(left.position+right.position)*.5f;
        Vector3 torso=(shoulders+hips.position)*.5f+up*.015f;
        Vector3 center=body.transform.TransformPoint(body.sharedMesh.bounds.center);
        instance.transform.position+=torso-center;
        // Seat the wearer-facing fabric against an estimated back surface.
        // Padding can compress slightly; the backpack centre stays outside.
        float surface=float.NegativeInfinity;
        var bodyBounds=body.sharedMesh.bounds;
        for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
        {
            var corner=bodyBounds.center+Vector3.Scale(bodyBounds.extents,new Vector3(x,y,z));
            surface=Mathf.Max(surface,Vector3.Dot(body.transform.TransformPoint(corner),forward));
        }
        float backPlane=Vector3.Dot(torso-forward*.105f,forward);
        instance.transform.position+=forward*(backPlane-surface);
    }

    static Texture2D ImportTexture(string name, bool normal)
    {
        string path=Folder+name;
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal;
        importer.filterMode = FilterMode.Trilinear;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Bounds LocalBounds(GameObject root, Transform frame)
    {
        Bounds result = new Bounds(); bool started=false;
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if(!filter.sharedMesh) continue;
            var b=filter.sharedMesh.bounds;
            var matrix=frame.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
            {
                var p=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                if(!started) { result=new Bounds(p,Vector3.zero);started=true; }
                else result.Encapsulate(p);
            }
        }
        return result;
    }
}
