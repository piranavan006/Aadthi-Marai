using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AadthiHeroSetup
{
    const string Root = "Assets/AadthiMarai";
    [MenuItem("AADTHI MARAI/Create Character Test Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before setup.");
        if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before setup.");
        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Textures");
        AssetDatabase.Refresh();
        string[] names = { "Idle", "Walk", "Run" };
        AnimationClip[] clips = new AnimationClip[3];
        for (int i = 0; i < names.Length; i++)
        {
            string path = Root + "/Models/Aadthi_Marai_" + names[i] + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.ExtractTextures(Root + "/Textures");
            var settings = importer.defaultClipAnimations;
            foreach (var clip in settings)
            {
                clip.name = names[i];
                clip.loopTime = true;
                clip.loopPose = true;
                clip.lockRootPositionXZ = true;
                clip.lockRootHeightY = true;
                clip.lockRootRotation = true;
            }
            importer.clipAnimations = settings;
            importer.SaveAndReimport();
            clips[i] = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        }
        string controllerPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/HeroMovement.controller");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var state = controller.layers[0].stateMachine.AddState("Idle Walk Run");
        var tree = new BlendTree { name = "Movement", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(tree, controller);
        for (int i = 0; i < clips.Length; i++) tree.AddChild(clips[i], i);
        state.motion = tree;
        controller.layers[0].stateMachine.defaultState = state;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var player = new GameObject("AADTHI MARAI - Player");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Aadthi_Marai_Idle.fbx"));
        model.transform.SetParent(player.transform, false);
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                var original = mats[i];
                string matPath = Root + "/Materials/" + original.name.Replace('/', '_') + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!material)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.name = original.name;
                    material.SetColor("_BaseColor", original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white);
                    material.SetTexture("_BaseMap", original.mainTexture);
                    material.SetFloat("_Smoothness", .2f);
                    material.SetFloat("_Cull", 0);
                    AssetDatabase.CreateAsset(material, matPath);
                }
                mats[i] = material;
            }
            renderer.sharedMaterials = mats;
        }
        var motor = player.AddComponent<CharacterController>();
        motor.height = 1.8f; motor.radius = .22f; motor.center = new Vector3(0, .92f, 0);
        var movement = player.AddComponent<AadthiHeroMovement>();
        movement.animator = animator;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Practice Ground"; floor.transform.localScale = Vector3.one * 5;
        var groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        groundMat.SetColor("_BaseColor", new Color(.16f, .23f, .20f));
        string groundPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/Materials/PracticeGround.mat");
        AssetDatabase.CreateAsset(groundMat, groundPath);
        floor.GetComponent<Renderer>().sharedMaterial = groundMat;
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var follow = cameraObject.AddComponent<AadthiFollowCamera>(); follow.target = player.transform;
        cameraObject.transform.position = follow.offset;
        cameraObject.transform.LookAt(player.transform.position + Vector3.up);
        cameraObject.GetComponent<Camera>().fieldOfView = 45;
        movement.view = cameraObject.transform;
        var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional; light.intensity = 2; light.transform.rotation = Quaternion.Euler(45, -35, 0);
        RenderSettings.ambientLight = new Color(.6f,.65f,.7f);
        string scenePath = AssetDatabase.GenerateUniqueAssetPath(Root + "/AadthiCharacterTest.unity");
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;
        Debug.Log("AADTHI_READY " + scenePath + " | WASD/arrows: walk. Shift: run.");
    }
}
