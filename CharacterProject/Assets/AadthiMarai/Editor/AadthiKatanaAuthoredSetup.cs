using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AadthiKatanaAuthoredSetup
{
    const string Root="Assets/AadthiMarai/Animations/Katana/";
    const string Layer="Katana Authored";
    static bool configuring;
    [InitializeOnLoadMethod]
    static void Loaded()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += Install;
    }
    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Install;
    }
    [MenuItem("AADTHI MARAI/Apply Blender Katana v3")]
    public static void ApplyBlenderV3() { Install(); }
    [MenuItem("AADTHI MARAI/Install Authored Katana Animation")]
    public static void Install()
    {
        if(configuring || EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        var hero=Object.FindFirstObjectByType<AadthiHeroMovement>();
        if(!hero || !hero.animator)return;
        configuring=true;
        try {
            var draw=Import("Katana_Shoulder_Draw.fbx");
            var sheath=Import("Katana_Shoulder_Sheathe.fbx");
            if(!draw || !sheath)return;
            var controller=hero.animator.runtimeAnimatorController as AnimatorController;
            if(!controller)throw new System.InvalidOperationException("Character needs its editable AnimatorController.");
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Root+"Katana Upper Body.mask");
            if(!mask) {
                mask=new AvatarMask();
                for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
                foreach(var part in new[]{AvatarMaskBodyPart.Body,AvatarMaskBodyPart.Head,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers})mask.SetHumanoidBodyPartActive(part,true);
                AssetDatabase.CreateAsset(mask,Root+"Katana Upper Body.mask");
            }
            int index=System.Array.FindIndex(controller.layers,l=>l.name==Layer);
            if(index<0) {controller.AddLayer(Layer);index=controller.layers.Length-1;}
            var layers=controller.layers;
            layers[index].defaultWeight=0;layers[index].avatarMask=mask;layers[index].iKPass=false;
            var sm=layers[index].stateMachine;
            var empty=State(sm,"Rest");empty.motion=null;sm.defaultState=empty;
            State(sm,"Draw").motion=draw;State(sm,"Sheathe").motion=sheath;
            controller.layers=layers;
            EditorUtility.SetDirty(controller);
            bool hasNewDraw=hero.katanaDrawClip&&hero.katanaDrawClip.name=="Katana_Draw";
            bool changed=(!hasNewDraw&&hero.katanaDrawClip!=draw) || hero.katanaSheatheClip!=sheath;
            if(!hasNewDraw)hero.katanaDrawClip=draw;hero.katanaSheatheClip=sheath;
            if(changed) {
                EditorUtility.SetDirty(hero);
                EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);
                if(hero.gameObject.scene.path=="Assets/AadthiMarai/AadthiCharacterTest.unity")EditorSceneManager.SaveScene(hero.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
                        string report="Blender v3 setup applied\nController: "+AssetDatabase.GetAssetPath(controller)+"\nDraw duration: "+draw.length+"\nSheathe duration: "+sheath.length+"\nDraw avatar setup: "+((ModelImporter)AssetImporter.GetAtPath(Root+"Katana_Shoulder_Draw.fbx")).avatarSetup+"\nProcedural body solver: not used\n";
            System.IO.File.WriteAllText(@"C:\Users\user.TICS24\Documents\Codex\2026-11-02\ehy\outputs\Unity_Katana_Setup.txt",report);
            Debug.Log(report);
        } finally {configuring=false;}
    }
    static AnimatorState State(AnimatorStateMachine sm,string name)
    {
        var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name) ?? sm.AddState(name);
        state.writeDefaultValues=false;return state;
    }
    static AnimationClip Import(string name)
    {
        string path=Root+name;
        var importer=AssetImporter.GetAtPath(path) as ModelImporter;
        if(!importer)return null;
        var avatar=AssetDatabase.LoadAllAssetsAtPath("Assets/AadthiMarai/Models/Humanoid/Aadthi_Marai_Idle.fbx").OfType<Avatar>().FirstOrDefault();
        if(!avatar || !avatar.isHuman || !avatar.isValid)throw new System.InvalidOperationException("Source humanoid avatar is invalid.");
        if(importer.animationType!=ModelImporterAnimationType.Human || importer.avatarSetup!=ModelImporterAvatarSetup.CreateFromThisModel || importer.clipAnimations.Length==0) {
            importer.animationType=ModelImporterAnimationType.Human;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            var sourceImporter=AssetImporter.GetAtPath("Assets/AadthiMarai/Models/Humanoid/Aadthi_Marai_Idle.fbx") as ModelImporter;
            if(sourceImporter) importer.humanDescription=sourceImporter.humanDescription;
            importer.sourceAvatar=null;importer.importAnimation=true;
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips) {clip.loopTime=false;clip.loopPose=false;clip.lockRootPositionXZ=true;clip.lockRootHeightY=true;clip.lockRootRotation=true;}
            importer.clipAnimations=clips;importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__"));
    }
}
