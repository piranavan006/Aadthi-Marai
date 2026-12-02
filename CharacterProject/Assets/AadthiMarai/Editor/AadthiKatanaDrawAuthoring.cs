using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class AadthiKatanaDrawAuthoring
{
    const string Work="C:/Users/user.TICS24/Documents/Codex/2026-11-11/c-users-user-tics24-desktop-charecter/work/katana-draw-clip";
    const string Root="Assets/AadthiMarai/Animations/Katana";
    public const string ClipPath=Root+"/Katana_Draw.anim";
    const string MaskPath=Root+"/Katana_Draw_UpperBody.mask";
    const float Duration=2.15f;
    [Serializable] class RigReport { public string avatar,controller;public bool humanoid,valid;public string[] clips,layers,states,muscles; }
    class LocalPose { public Transform t;public Vector3 p,s;public Quaternion q;public LocalPose(Transform value){t=value;p=t.localPosition;q=t.localRotation;s=t.localScale;}public void Restore(){if(t){t.localPosition=p;t.localRotation=q;t.localScale=s;}} }
    struct Sample {public float time;public Vector3 palm,hand,leftFoot,rightFoot;public Quaternion wrist;}
    static readonly List<string> report=new List<string>();
    [InitializeOnLoadMethod] static void Loaded(){EditorApplication.delayCall+=Inspect;}
    [MenuItem("AADTHI MARAI/Katana Draw Clip/Inspect Existing Rig")]
    public static void Inspect()
    {
        if(EditorApplication.isCompiling)return;
        var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();if(!hero||!hero.animator)return;
        Directory.CreateDirectory(Work);var a=hero.animator;var c=a.runtimeAnimatorController as AnimatorController;
        var r=new RigReport{avatar=AssetDatabase.GetAssetPath(a.avatar),controller=AssetDatabase.GetAssetPath(c),humanoid=a.isHuman,valid=a.avatar&&a.avatar.isValid,
            clips=a.runtimeAnimatorController?a.runtimeAnimatorController.animationClips.Select(x=>x.name+" | "+AssetDatabase.GetAssetPath(x)).Distinct().ToArray():new string[0],
            layers=c?c.layers.Select(l=>l.name+" | weight="+l.defaultWeight+" | mask="+AssetDatabase.GetAssetPath(l.avatarMask)).ToArray():new string[0],
            states=c?c.layers.SelectMany(l=>StateNames(l.stateMachine,l.name)).ToArray():new string[0],muscles=HumanTrait.MuscleName};
        File.WriteAllText(Work+"/rig-inspection.json",JsonUtility.ToJson(r,true));
    }
    static IEnumerable<string> StateNames(AnimatorStateMachine sm,string prefix)
    {
        foreach(var s in sm.states)yield return prefix+"."+s.state.name+" | "+(s.state.motion?s.state.motion.name:"empty");
        foreach(var child in sm.stateMachines)foreach(var s in StateNames(child.stateMachine,prefix+"."+child.stateMachine.name))yield return s;
    }
    static Transform Find(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
    static AnimationClip Idle(Animator a)=>a.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name.IndexOf("Idle",StringComparison.OrdinalIgnoreCase)>=0);
    static string BindingName(string name)
    {
        foreach(string side in new[]{"Right","Left"})foreach(string digit in new[]{"Thumb","Index","Middle","Ring","Little"})
        {string prefix=side+" "+digit+" ";if(name.StartsWith(prefix,StringComparison.Ordinal))return side+"Hand."+digit+"."+name.Substring(prefix.Length);}
        return name;
    }
    static int[] UpperMuscles()
    {
        var result=new HashSet<int>();
        var bones=new List<HumanBodyBones>{HumanBodyBones.Spine,HumanBodyBones.Chest,HumanBodyBones.UpperChest,HumanBodyBones.RightShoulder,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand};
        for(int i=(int)HumanBodyBones.RightThumbProximal;i<=(int)HumanBodyBones.RightLittleDistal;i++)bones.Add((HumanBodyBones)i);
        foreach(var bone in bones)for(int axis=0;axis<3;axis++){int index=HumanTrait.MuscleFromBone((int)bone,axis);if(index>=0)result.Add(index);}
        return result.OrderBy(i=>i).ToArray();
    }
    [MenuItem("AADTHI MARAI/Katana Draw Clip/Create Katana_Draw")]
    public static void Create()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before authoring.");
        Directory.CreateDirectory(Work);report.Clear();
        var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();if(!hero||!hero.animator||!hero.animator.isHuman||!hero.animator.avatar.isValid)throw new InvalidOperationException("Existing valid Humanoid rig required.");
        var animator=hero.animator;var idle=Idle(animator);if(!idle)throw new InvalidOperationException("Existing idle clip could not be identified.");
        var saved=hero.GetComponentsInChildren<Transform>(true).Select(t=>new LocalPose(t)).ToArray();
        var reach=animator.GetComponent<AadthiKatanaReach>();bool addedReach=!reach;if(!reach)reach=animator.gameObject.AddComponent<AadthiKatanaReach>();
        var grip=animator.GetComponent<AadthiKatanaGrip>();bool addedGrip=!grip;if(!grip)grip=animator.gameObject.AddComponent<AadthiKatanaGrip>();
        var mount=Find(hero.transform,"Visible Katana");var sword=Find(hero.transform,"Drawn Katana");
        if(!mount||!sword)throw new InvalidOperationException("Existing katana and back mount required.");
        HumanPoseHandler handler=null;
        try
        {
            idle.SampleAnimation(animator.gameObject,0);
            var baseline=hero.GetComponentsInChildren<Transform>(true).Select(t=>new LocalPose(t)).ToArray();
            if(!reach.Begin(animator,animator.GetBoneTransform(HumanBodyBones.RightHand),mount,sword.localPosition,sword.localRotation))throw new InvalidOperationException("Rig binding failed.");
            reach.UseKatanaDrawTargets(true);
            handler=new HumanPoseHandler(animator.avatar,animator.transform);var pose=new HumanPose();
            int[] muscleIndices=UpperMuscles();var keys=muscleIndices.Select(i=>new List<Keyframe>()).ToArray();
            var times=new SortedSet<float>();for(int i=0;i<=129;i++)times.Add(i/60f);foreach(float p in AadthiKatanaReach.PoseTimes)times.Add(p*Duration);
            var samples=new List<Sample>();float maxMuscle=0;var peak=new float[HumanTrait.MuscleCount];
            foreach(float time in times)
            {
                foreach(var p in baseline)p.Restore();float phase=time/Duration;
                // A small thoracic turn supports the shoulder reach. Hips, root,
                // legs and feet are left in the existing idle pose.
                float turn=Mathf.Sin(Mathf.PI*phase)*6f;
                var spine=animator.GetBoneTransform(HumanBodyBones.Spine);var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
                if(spine)spine.rotation=Quaternion.AngleAxis(turn*.55f,hero.transform.up)*spine.rotation;
                if(chest)chest.rotation=Quaternion.AngleAxis(turn*.45f,hero.transform.up)*chest.rotation;
                reach.SetPhase(phase);reach.EvaluatePose();handler.GetHumanPose(ref pose);
                for(int k=0;k<muscleIndices.Length;k++)
                {
                    string muscleName=HumanTrait.MuscleName[muscleIndices[k]];float value=pose.muscles[muscleIndices[k]];
                    peak[muscleIndices[k]]=Mathf.Max(peak[muscleIndices[k]],Mathf.Abs(value));
                    if(muscleName.StartsWith("Right Thumb ")||muscleName.StartsWith("Right Index ")||muscleName.StartsWith("Right Middle ")||muscleName.StartsWith("Right Ring ")||muscleName.StartsWith("Right Little "))value=Mathf.Clamp(value,-1,1);
                    maxMuscle=Mathf.Max(maxMuscle,Mathf.Abs(value));keys[k].Add(new Keyframe(time,value));
                }
                samples.Add(new Sample{time=time,palm=grip.Center,hand=animator.GetBoneTransform(HumanBodyBones.RightHand).position,wrist=animator.GetBoneTransform(HumanBodyBones.RightHand).rotation,
                    leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot).position,rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot).position});
            }
            var clip=new AnimationClip{name="Katana_Draw",frameRate=60,wrapMode=WrapMode.ClampForever};
            var bindings=muscleIndices.Select(i=>EditorCurveBinding.FloatCurve("",typeof(Animator),BindingName(HumanTrait.MuscleName[i]))).ToArray();
            var curves=keys.Select(k=>new AnimationCurve(k.ToArray())).ToArray();
            foreach(var curve in curves)for(int i=0;i<curve.length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);}
            AnimationUtility.SetEditorCurves(clip,bindings,curves);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;settings.loopBlend=false;settings.keepOriginalOrientation=true;settings.keepOriginalPositionXZ=true;settings.keepOriginalPositionY=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{time=Duration*AadthiKatanaReach.GripPhase,functionName="KatanaDrawContact",messageOptions=SendMessageOptions.DontRequireReceiver}});
            if(!Directory.Exists(Root))Directory.CreateDirectory(Root);
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if(existing){if(!File.Exists(Work+"/created.txt"))throw new InvalidOperationException("Katana_Draw already exists and was not created by this task.");EditorUtility.CopySerialized(clip,existing);UnityEngine.Object.DestroyImmediate(clip);clip=existing;EditorUtility.SetDirty(clip);}
            else AssetDatabase.CreateAsset(clip,ClipPath);
            File.WriteAllText(Work+"/created.txt",ClipPath);AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(ClipPath,ImportAssetOptions.ForceUpdate);
            clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            report.Add("Clip: "+ClipPath+"; length="+clip.length.ToString("F3")+"; humanMotion="+clip.humanMotion+"; curves="+bindings.Length+"; samples="+times.Count+"; maximum muscle="+maxMuscle.ToString("F3"));
            foreach(int index in muscleIndices.OrderByDescending(i=>peak[i]).Take(8))report.Add("Peak "+HumanTrait.MuscleName[index]+"="+peak[index].ToString("F3"));
            if(!clip.humanMotion)throw new InvalidOperationException("Generated clip did not import as Humanoid muscle animation.");
            foreach(var p in baseline)p.Restore();
            var mask=Mask();VerifyReplay(animator,idle,clip,mask,samples,grip);
            foreach(var p in saved)p.Restore();reach.End();
            if(addedReach){UnityEngine.Object.DestroyImmediate(reach);reach=null;}
            if(addedGrip){UnityEngine.Object.DestroyImmediate(grip);grip=null;}
            IntegrateHero(hero,clip,mask);
            foreach(string path in new[]{"Assets/AadthiMarai/AadthiHero.prefab","Assets/AadthiMarai/Outfits/LeatherAdventurer/Aadthi_LeatherAdventurer.prefab"})
            {
                if(!File.Exists(path))continue;var prefab=PrefabUtility.LoadPrefabContents(path);
                try{var movement=prefab.GetComponent<AadthiHeroMovement>();if(movement){IntegrateHero(movement,clip,mask);PrefabUtility.SaveAsPrefabAsset(prefab,path);}}
                finally{PrefabUtility.UnloadPrefabContents(prefab);}
            }
            EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);EditorSceneManager.SaveScene(hero.gameObject.scene);AssetDatabase.SaveAssets();
            report.Add("Existing states, transitions, parameters and layer settings preserved. Added only the Katana Draw layer.");
            report.Add("No combat-ready idle was present; the non-looping draw holds its final ready pose.");
            File.WriteAllText(Work+"/status.txt","PASS");
        }
        catch(Exception e){report.Add("FAIL: "+e);File.WriteAllText(Work+"/status.txt","FAIL");Debug.LogException(e);}
        finally
        {
            handler?.Dispose();if(reach)reach.End();foreach(var p in saved)p.Restore();
            if(addedReach&&reach)UnityEngine.Object.DestroyImmediate(reach);
            if(addedGrip&&grip)UnityEngine.Object.DestroyImmediate(grip);
            File.WriteAllLines(Work+"/authoring-report.txt",report);Inspect();Debug.Log(string.Join("\n",report));
        }
    }
    static AvatarMask Mask()
    {
        var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);if(mask)return mask;
        mask=new AvatarMask{name="Katana_Draw_UpperBody"};for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
        foreach(var part in new[]{AvatarMaskBodyPart.Body,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers})mask.SetHumanoidBodyPartActive(part,true);
        AssetDatabase.CreateAsset(mask,MaskPath);return mask;
    }
    static void VerifyReplay(Animator animator,AnimationClip idle,AnimationClip clip,AvatarMask mask,List<Sample> samples,AadthiKatanaGrip grip)
    {
        var graph=PlayableGraph.Create("Temporary Katana_Draw validation");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        float maxPalm=0,maxFoot=0,contact=0;
        try
        {
            var mixer=AnimationLayerMixerPlayable.Create(graph,2);var baseClip=AnimationClipPlayable.Create(graph,idle);var draw=AnimationClipPlayable.Create(graph,clip);
            baseClip.SetApplyFootIK(false);draw.SetApplyFootIK(false);graph.Connect(baseClip,0,mixer,0);graph.Connect(draw,0,mixer,1);mixer.SetInputWeight(0,1);mixer.SetInputWeight(1,1);mixer.SetLayerMaskFromAvatarMask(1,mask);
            var output=AnimationPlayableOutput.Create(graph,"Existing character",animator);output.SetSourcePlayable(mixer);graph.Play();
            mixer.SetInputWeight(1,0);baseClip.SetTime(0);graph.Evaluate(0);
            Vector3 leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot).position,rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
            mixer.SetInputWeight(1,1);
            foreach(var sample in samples)
            {
                baseClip.SetTime(0);draw.SetTime(sample.time);graph.Evaluate(0);
                float palm=Vector3.Distance(grip.Center,sample.palm);maxPalm=Mathf.Max(maxPalm,palm);
                maxFoot=Mathf.Max(maxFoot,Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position,leftFoot),Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightFoot).position,rightFoot));
                if(Mathf.Abs(sample.time-Duration*AadthiKatanaReach.GripPhase)<.018f)contact=Mathf.Max(contact,palm);
            }
        }
        finally{graph.Destroy();}
        report.Add("Humanoid replay: maximum palm error="+maxPalm.ToString("F4")+"m; contact error="+contact.ToString("F4")+"m; foot drift="+maxFoot.ToString("F4")+"m.");
        if(contact>.035f||maxPalm>.08f||maxFoot>.008f)throw new InvalidOperationException("Muscle-clip replay did not reproduce the authored rig pose accurately enough.");
    }
    static string ExistingLayer(AnimatorControllerLayer layer)
    {
        string text=layer.name+"|"+layer.defaultWeight+"|"+layer.blendingMode+"|"+layer.iKPass+"|"+layer.syncedLayerIndex+"|"+AssetDatabase.GetAssetPath(layer.avatarMask)+"|"+EditorJsonUtility.ToJson(layer.stateMachine);
        foreach(var state in layer.stateMachine.states){text+="|"+EditorJsonUtility.ToJson(state.state);foreach(var transition in state.state.transitions)text+="|"+EditorJsonUtility.ToJson(transition);}
        return text;
    }
    static void IntegrateHero(AadthiHeroMovement hero,AnimationClip clip,AvatarMask mask)
    {
        var animator=hero.animator;var controller=animator.runtimeAnimatorController as AnimatorController;if(!controller)throw new InvalidOperationException("Existing editable AnimatorController required.");
        var before=controller.layers.Where(l=>l.name!=AadthiHeroMovement.KatanaDrawLayer).Select(ExistingLayer).ToArray();
        int index=Array.FindIndex(controller.layers,l=>l.name==AadthiHeroMovement.KatanaDrawLayer);
        if(index<0){controller.AddLayer(AadthiHeroMovement.KatanaDrawLayer);index=controller.layers.Length-1;}
        var layers=controller.layers;layers[index].defaultWeight=0;layers[index].avatarMask=mask;layers[index].blendingMode=AnimatorLayerBlendingMode.Override;layers[index].iKPass=false;
        var sm=layers[index].stateMachine;var rest=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Rest")??sm.AddState("Rest");rest.writeDefaultValues=false;sm.defaultState=rest;
        var draw=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Katana_Draw")??sm.AddState("Katana_Draw");draw.motion=clip;draw.writeDefaultValues=false;controller.layers=layers;
        var after=controller.layers.Where(l=>l.name!=AadthiHeroMovement.KatanaDrawLayer).Select(ExistingLayer).ToArray();
        if(!before.SequenceEqual(after))throw new InvalidOperationException("An existing Animator layer changed unexpectedly.");
        hero.katanaDrawClip=clip;if(!animator.GetComponent<AadthiKatanaDrawRelay>())animator.gameObject.AddComponent<AadthiKatanaDrawRelay>();
        EditorUtility.SetDirty(hero);EditorUtility.SetDirty(controller);
    }
}
