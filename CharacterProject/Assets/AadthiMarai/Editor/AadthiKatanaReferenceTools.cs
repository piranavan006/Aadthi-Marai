using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AadthiKatanaReferenceTools
{
    public const string Work = "C:/Users/user.TICS24/Documents/Codex/2026-11-11/c-users-user-tics24-desktop-charecter/work/katana-pose";
    static bool frontView;
    static string Output => "C:/Users/user.TICS24/Documents/Codex/2026-11-11/c-users-user-tics24-desktop-charecter/outputs/katana-pose"+(frontView?"-front":"");
    [Serializable] class BoneInfo { public string name; public Vector3 position, localPosition, right, up, forward; public Quaternion localRotation; }
    [Serializable] class PartInfo { public string name, parent, mesh; public Vector3 position, localPosition, scale, up, forward, boundsSize; public Quaternion rotation, localRotation; public bool enabled; }
    [Serializable] class Inspection { public string scene; public bool playing, dirty; public List<BoneInfo> bones = new List<BoneInfo>(); public List<PartInfo> parts = new List<PartInfo>(); }
    [InitializeOnLoadMethod] static void Loaded() { EditorApplication.delayCall += Inspect; }
    [MenuItem("AADTHI MARAI/Katana Reference/Inspect")]
    public static void Inspect()
    {
        var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();
        if (!hero || !hero.animator || EditorApplication.isCompiling) return;
        Directory.CreateDirectory(Work); Directory.CreateDirectory(Output);
        var report=new Inspection { scene=hero.gameObject.scene.path, playing=EditorApplication.isPlaying, dirty=hero.gameObject.scene.isDirty };
        foreach (HumanBodyBones id in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if(id==HumanBodyBones.LastBone) continue;
            var t=hero.animator.GetBoneTransform(id); if(!t)continue;
            report.bones.Add(new BoneInfo {name=id+"/"+t.name,position=t.position,localPosition=t.localPosition,localRotation=t.localRotation,right=t.right,up=t.up,forward=t.forward});
        }
        foreach(var t in hero.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("Katana")))
        {
            var r=t.GetComponent<Renderer>();var f=t.GetComponent<MeshFilter>();
            report.parts.Add(new PartInfo {name=t.name,parent=t.parent?t.parent.name:"",mesh=f&&f.sharedMesh?f.sharedMesh.name:"",position=t.position,localPosition=t.localPosition,rotation=t.rotation,localRotation=t.localRotation,scale=t.lossyScale,up=t.up,forward=t.forward,enabled=r&&r.enabled,boundsSize=r?r.bounds.size:Vector3.zero});
        }
        File.WriteAllText(Work+"/unity-inspect.json",JsonUtility.ToJson(report,true));
        Debug.Log("Katana reference: scene and hand inspection saved.");
    }

    const string AssetsRoot="Assets/AadthiMarai/KatanaReference";
    [MenuItem("AADTHI MARAI/Katana Reference/Apply and Verify")]
    public static void ApplyAndVerify(){Apply();EditorApplication.delayCall+=Verify;}
    [MenuItem("AADTHI MARAI/Katana Reference/Apply Draw and Grip")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        var hero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();if(!hero)throw new InvalidOperationException("Character scene must be open.");
        Directory.CreateDirectory(AssetsRoot);AssetDatabase.Refresh();
        const string backup=AssetsRoot+"/BeforeTenPoseReference.unity";
        if(!File.Exists(backup))EditorSceneManager.SaveScene(hero.gameObject.scene,backup,true);
        const string frontBackup=AssetsRoot+"/BeforeFrontPoseReference.unity";
        if(!File.Exists(frontBackup))EditorSceneManager.SaveScene(hero.gameObject.scene,frontBackup,true);
        Undo.RegisterFullObjectHierarchyUndo(hero.gameObject,"Reference katana draw and hand grip");
        BuildMaterialsAndMeshes();Configure(hero.transform);
        EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);EditorSceneManager.SaveScene(hero.gameObject.scene);
        foreach(var path in new[]{"Assets/AadthiMarai/AadthiHero.prefab","Assets/AadthiMarai/Outfits/LeatherAdventurer/Aadthi_LeatherAdventurer.prefab"})
        {
            if(!File.Exists(path))continue;var prefab=PrefabUtility.LoadPrefabContents(path);
            try{Configure(prefab.transform);PrefabUtility.SaveAsPrefabAsset(prefab,path);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }
        AssetDatabase.SaveAssets();Inspect();File.WriteAllText(Work+"/apply-status.txt","APPLIED "+DateTime.UtcNow.ToString("O"));
        Debug.Log("Katana reference applied. E: draw from the back / sheath. Closed right-hand grip follows the wrist.");
    }
    static Transform Find(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
    static Material Material(string name,Color color,float metal,float smooth)
    {
        string path=AssetsRoot+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",0);EditorUtility.SetDirty(m);return m;
    }
    static void SaveMesh(string name,Mesh mesh)
    {
        mesh.name=name;string path=AssetsRoot+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(mesh,path);
    }
    static void BuildMaterialsAndMeshes()
    {
        Material("Steel",new Color(.63f,.68f,.72f),.65f,.7f);Material("Sharp edge",new Color(.85f,.88f,.9f),.5f,.8f);
        Material("Antique gold",new Color(.50f,.29f,.08f),.4f,.55f);Material("Black handle wrap",new Color(.018f,.022f,.023f),.05f,.2f);
        Material("Ivory ray skin",new Color(.72f,.67f,.52f),0,.18f);Material("Black lacquer sheath",new Color(.025f,.03f,.032f),.2f,.45f);
        var v=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
        // A slightly curved, tapered diamond-section blade with a pointed kissaki.
        for(int j=0;j<=32;j++)
        {
            float t=j/32f,y=.024f+t*.625f,x=.022f*t*t;
            float w=.030f*(1-.18f*t)*(t>.88f?Mathf.Max(.015f,(1-t)/.12f):1);
            foreach(var p in new[]{new Vector3(-w/2,0,0),new Vector3(0,0,.0032f),new Vector3(w/2,0,0),new Vector3(0,0,-.0032f)})
            {v.Add(p+new Vector3(x,y,0));uv.Add(new Vector2(p.x/.03f+.5f,t));}
        }
        for(int j=0;j<32;j++)for(int s=0;s<4;s++){int a=j*4+s,b=j*4+(s+1)%4,c=b+4,d=a+4;triangles.AddRange(new[]{a,b,c,a,c,d});}
        var blade=new Mesh();blade.SetVertices(v);blade.SetUVs(0,uv);blade.SetTriangles(triangles,0);blade.RecalculateNormals();blade.RecalculateBounds();SaveMesh("Curved katana blade",blade);
        // Oval grip, pommel, habaki and rounded tsuba are actual metre-sized meshes.
        SaveMesh("Oval wrapped grip",Cylinder(.014f,.011f,-.222f,.010f));
        SaveMesh("Oval brass tsuba",Cylinder(.044f,.033f,.010f,.018f));
        SaveMesh("Pommel",Cylinder(.015f,.012f,-.23f,-.220f));
        SaveMesh("Habaki",Cylinder(.017f,.006f,.018f,.04f));
        SaveMesh("Hilt collar",Cylinder(.013f,.0105f,-.024f,.018f));
        var sheathV=new List<Vector3>();var sheathT=new List<int>();
        for(int j=0;j<=32;j++)for(int s=0;s<32;s++){float a=s*2*Mathf.PI/32,t=j/32f;sheathV.Add(new Vector3(-.022f*t*t+Mathf.Sin(a)*.020f,.279f-t*.66f,Mathf.Cos(a)*.0095f));}
        for(int j=0;j<32;j++)for(int s=0;s<32;s++){int a=j*32+s,b=j*32+(s+1)%32;sheathT.AddRange(new[]{a,a+32,b+32,a,b+32,b});}
        var sheathMesh=new Mesh();sheathMesh.SetVertices(sheathV);sheathMesh.SetTriangles(sheathT,0);sheathMesh.RecalculateNormals();sheathMesh.RecalculateBounds();SaveMesh("Curved katana sheath",sheathMesh);
        v.Clear();triangles.Clear();uv.Clear();
        // Light diamond inlays show between the black tsuka-ito bands.
        for(int side=-1;side<=1;side+=2)for(int i=0;i<8;i++)
        {
            float y=-.027f-i*.025f,z=side*.0112f;int b=v.Count;
            v.Add(new Vector3(0,y+.009f,z));v.Add(new Vector3(.007f,y,z));v.Add(new Vector3(0,y-.009f,z));v.Add(new Vector3(-.007f,y,z));
            uv.AddRange(new[]{Vector2.up,Vector2.right,Vector2.zero,Vector2.left});triangles.AddRange(new[]{b,b+1,b+2,b,b+2,b+3});
        }
        var inlay=new Mesh();inlay.SetVertices(v);inlay.SetUVs(0,uv);inlay.SetTriangles(triangles,0);inlay.RecalculateNormals();inlay.RecalculateBounds();SaveMesh("Handle diamond inlays",inlay);
    }
    static Mesh Cylinder(float rx,float rz,float bottom,float top)
    {
        var v=new List<Vector3>();var t=new List<int>();const int n=40;
        for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n;v.Add(new Vector3(Mathf.Sin(a)*rx,bottom,Mathf.Cos(a)*rz));v.Add(new Vector3(Mathf.Sin(a)*rx,top,Mathf.Cos(a)*rz));}
        for(int j=0;j<n;j++){int a=j*2,b=((j+1)%n)*2;t.AddRange(new[]{a,b,b+1,a,b+1,a+1});}
        v.Add(new Vector3(0,bottom,0));v.Add(new Vector3(0,top,0));for(int j=0;j<n;j++){int a=j*2,b=((j+1)%n)*2;t.AddRange(new[]{n*2,b,a,n*2+1,a+1,b+1});}
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    static void Part(Transform parent,string name,string mesh,string material)
    {
        var p=parent.Find(name);if(!p){p=new GameObject(name).transform;p.SetParent(parent,false);}
        p.localPosition=Vector3.zero;p.localRotation=Quaternion.identity;p.localScale=Vector3.one;
        var f=p.GetComponent<MeshFilter>();if(!f)f=p.gameObject.AddComponent<MeshFilter>();f.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(AssetsRoot+"/"+mesh+".asset");
        var r=p.GetComponent<MeshRenderer>();if(!r)r=p.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot+"/"+material+".mat");r.enabled=true;
        var collider=p.GetComponent<Collider>();if(collider)UnityEngine.Object.DestroyImmediate(collider);
    }
    static void Configure(Transform hero)
    {
        var mount=Find(hero,"Visible Katana");var sword=Find(hero,"Drawn Katana");if(!mount||!sword)throw new Exception("Existing katana mount missing.");
        foreach(Transform t in mount)if(t.name=="Katana Handle"||t.name=="Katana Guard")foreach(var r in t.GetComponentsInChildren<Renderer>())r.enabled=false;
        sword.SetParent(mount,false);sword.localPosition=new Vector3(0,.30f,0);sword.localRotation=Quaternion.Euler(0,0,180);sword.localScale=Vector3.one;
        Part(sword,"Katana Blade","Curved katana blade","Steel");Part(sword,"Katana Grip","Oval wrapped grip","Black handle wrap");
        Part(sword,"Katana Guard","Oval brass tsuba","Antique gold");Part(sword,"Katana Pommel","Pommel","Antique gold");
        Part(sword,"Katana Habaki","Habaki","Antique gold");Part(sword,"Katana Handle Inlays","Handle diamond inlays","Ivory ray skin");
        Part(sword,"Katana Hilt Collar","Hilt collar","Antique gold");
        var socket=sword.Find("Katana Palm Socket");if(!socket){socket=new GameObject("Katana Palm Socket").transform;socket.SetParent(sword,false);}socket.localPosition=new Vector3(0,-.10f,0);
        var target=mount.Find("Katana Grip Target");if(!target){target=new GameObject("Katana Grip Target").transform;target.SetParent(mount,false);}target.localPosition=sword.localPosition+sword.localRotation*socket.localPosition;
        var sheath=Find(mount,"Katana Sheath");if(sheath){sheath.localPosition=Vector3.zero;sheath.localRotation=Quaternion.identity;sheath.localScale=Vector3.one;sheath.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(AssetsRoot+"/Curved katana sheath.asset");sheath.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot+"/Black lacquer sheath.mat");}
        var movement=hero.GetComponent<AadthiHeroMovement>();if(movement&&movement.animator){var grip=movement.animator.GetComponent<AadthiKatanaGrip>();if(!grip)grip=movement.animator.gameObject.AddComponent<AadthiKatanaGrip>();}
    }

    static bool oldOptionsEnabled,oldBackground;static EnterPlayModeOptions oldOptions;
    static int stage,lastFrame,startFrame,sample,movieFrame,storyFrame;static double started;
    static float maxWrist,holdTime;static bool poseChecks;
    static AadthiHeroMovement testHero;static readonly List<string> checks=new List<string>();
    [MenuItem("AADTHI MARAI/Katana Reference/Verify Draw Grip and Sheath")]
    public static void Verify(){VerifyCore(false);}
    [MenuItem("AADTHI MARAI/Katana Reference/Verify Front Storyboard")]
    public static void VerifyFront(){VerifyCore(true);}
    static void VerifyCore(bool front)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        frontView=front;
        oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;oldBackground=Application.runInBackground;
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;Application.runInBackground=true;
        checks.Clear();poseChecks=true;stage=0;sample=0;movieFrame=0;storyFrame=1;maxWrist=0;holdTime=0;lastFrame=-1;started=EditorApplication.timeSinceStartup;
        Directory.CreateDirectory(Output);File.WriteAllText(Work+"/verify-status.txt","RUNNING");
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        try
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if(EditorApplication.timeSinceStartup-started>55)throw new Exception("Timed out; stage="+stage);
            if(stage==5){if(EditorApplication.isPlaying)return;Finish(true);return;}
            if(!EditorApplication.isPlaying)return;
            if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            if(stage==0){testHero=UnityEngine.Object.FindFirstObjectByType<AadthiHeroMovement>();if(!testHero)return;Time.timeScale=.5f;startFrame=lastFrame;Capture("pose-00",false,true);testHero.ToggleKatana();stage=1;return;}
            var reach=testHero.animator.GetComponent<AadthiKatanaReach>();if(!reach)return;
            float phase=(float)typeof(AadthiKatanaReach).GetField("phase",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(reach);
            maxWrist=Mathf.Max(maxWrist,reach.WristDeviation);if(maxWrist>70f)throw new Exception("Wrist exceeded storyboard pose limit: "+maxWrist);
            if(stage==1)
            {
                if(storyFrame<9&&phase>=AadthiKatanaReach.PoseTimes[storyFrame])
                {
                    Capture("pose-"+storyFrame.ToString("D2"),false,true);
                    checks.Add("Reference pose "+(storyFrame+1)+": palm error="+Vector3.Distance(reach.GripCenter,reach.CurrentPalmTarget).ToString("F4")+"m, blade axis error="+reach.SwordAxisError.ToString("F2")+"deg");storyFrame++;
                }
                float[] phases={.29f,.35f,.53f,.72f,.90f};
                if(movieFrame<=24 && phase>=movieFrame/24f){Capture("motion-"+movieFrame.ToString("D2"),false,false);movieFrame++;}
                if(sample<phases.Length&&phase>=phases[sample]){Capture("draw-"+sample,false,true);float error=Vector3.Distance(reach.GripCenter,reach.CurrentPalmTarget);checks.Add("draw phase="+phase.ToString("F3")+" palmError="+error.ToString("F4")+" wrist="+reach.WristDeviation.ToString("F2")+" frame="+lastFrame);if(phase>=.33f&&phase<=.42f&&error>.03f)throw new Exception("Hand did not reach the stored grip");sample++;}
                if(!testHero.IsKatanaBusy){if(!testHero.IsKatanaDrawn)throw new Exception("Draw did not finish");stage=2;sample=0;}
            }
            else if(stage==2)
            {
                holdTime+=Time.unscaledDeltaTime;if(holdTime<.25f)return;Capture("held-full",false,false);Capture("held-grip",true,false);Capture("pose-09",false,true);
                var socket=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t=>t.name=="Katana Palm Socket"&&t.gameObject.activeInHierarchy);float error=Vector3.Distance(socket.position,reach.GripCenter);
                checks.Add("Held handle-to-palm error="+error.ToString("F5")+"m; held wrist deviation="+reach.WristDeviation.ToString("F2")+"deg; frames advanced="+(lastFrame-startFrame));
                if(testHero.katanaDrawClip&&testHero.katanaDrawClip.name=="Katana_Draw")
                {
                    checks.Add("Animator Katana_Draw active="+testHero.IsUsingKatanaDrawClip+"; reference pose-generator frames="+reach.IKFrameCount+"; grip-only constraint frames="+reach.ContactConstraintFrameCount+"; handover position jump="+testHero.KatanaTransferPositionJump.ToString("F5")+"m; rotation jump="+testHero.KatanaTransferRotationJump.ToString("F2")+"deg.");
                    if(!testHero.IsUsingKatanaDrawClip||reach.IKFrameCount!=0)throw new Exception("Draw was not driven by the authored animation clip.");
                    if(testHero.KatanaTransferPositionJump>.008f||testHero.KatanaTransferRotationJump>3)throw new Exception("Visible weapon jump at the handover.");
                    int layer=testHero.animator.GetLayerIndex(AadthiHeroMovement.KatanaDrawLayer);var state=testHero.animator.GetCurrentAnimatorStateInfo(layer);
                    checks.Add("Draw state non-looping="+!state.loop+"; final ready pose held after 0.25 seconds.");
                    if(state.loop)throw new Exception("Draw clip loops.");
                    int swords=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t=>t.name=="Drawn Katana"&&t.gameObject.activeInHierarchy);
                    if(swords!=1)throw new Exception("Katana duplicated.");
                }
                if(error>.006f)throw new Exception("Held sword detached from palm");testHero.ToggleKatana();stage=3;
            }
            else if(stage==3&&!testHero.IsKatanaBusy)
            {
                if(testHero.IsKatanaDrawn)throw new Exception("Sheath did not finish");Capture("stored",false,true);
                var sword=Find(testHero.transform,"Drawn Katana");if(sword.parent.name!="Visible Katana")throw new Exception("Weapon did not return to backpack");
                checks.Add("Same katana returned to back socket; draw and sheath complete. Maximum wrist deviation="+maxWrist.ToString("F2")+"deg.");
                if(testHero.katanaDrawClip&&testHero.katanaDrawClip.name=="Katana_Draw"){testHero.ToggleKatana();stage=4;}else{stage=5;Time.timeScale=1;EditorApplication.isPlaying=false;}
            }
            else if(stage==4&&!testHero.IsKatanaBusy)
            {
                if(!testHero.IsKatanaDrawn||!testHero.IsUsingKatanaDrawClip||reach.IKFrameCount!=0)throw new Exception("Repeat equip did not restart the authored clip.");
                if(testHero.KatanaTransferPositionJump>.008f||testHero.KatanaTransferRotationJump>3)throw new Exception("Repeat equip jumped at handover.");
                checks.Add("Repeat equip restarted Katana_Draw correctly; handover position jump="+testHero.KatanaTransferPositionJump.ToString("F5")+"m.");
                stage=5;Time.timeScale=1;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){checks.Add("FAIL: "+e);Time.timeScale=1;if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;Finish(false);}
    }
    static void Finish(bool success)
    {
        success=success&&poseChecks;
        EditorApplication.update-=Tick;EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;
        File.WriteAllText(Output+"/verification.txt",(success?"PASS\n":"FAIL\n")+string.Join("\n",checks));File.WriteAllText(Work+"/verify-status.txt",success?"PASS":"FAIL");
        Debug.Log("Katana reference verification "+(success?"PASS":"FAIL")+". Play settings restored.");
    }
    static void Capture(string name,bool close,bool back)
    {
        var model=testHero.animator.transform;var f=Vector3.ProjectOnPlane(model.forward,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,f);
        var go=new GameObject("Temporary katana reference capture");var camera=go.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.fieldOfView=38;
        Vector3 target=testHero.transform.position+Vector3.up*1.03f;
        go.transform.position=target+(back?-f*2.7f+right*1.6f:f*3.25f+right*1.45f)+Vector3.up*.14f;
        if(name.StartsWith("pose-")||name.StartsWith("motion-")){target=testHero.transform.position+Vector3.up*.965f+right*.085f;go.transform.position=target+(frontView?f:-f)*3.80f+Vector3.up*.70f;camera.fieldOfView=31.5f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.10f,.16f,.21f);}
        if(close){var grip=testHero.animator.GetComponent<AadthiKatanaGrip>();target=grip.Center;Vector3 face=grip.SwordRotation*Vector3.forward;go.transform.position=target-face*.46f+right*.18f+Vector3.up*.055f;camera.fieldOfView=35;}
        bool sheet=name.StartsWith("pose-")||name.StartsWith("motion-");int width=sheet?400:1000,height=sheet?500:1100;
        go.transform.LookAt(target);camera.aspect=(float)width/height;
        if(name.StartsWith("pose-"))
        {
            var lines=new List<string>();
            var reach=testHero.animator.GetComponent<AadthiKatanaReach>();
            foreach(var bone in new[]{HumanBodyBones.Head,HumanBodyBones.RightShoulder,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand})
            {var b=testHero.animator.GetBoneTransform(bone);var p=camera.WorldToViewportPoint(b.position);lines.Add(bone+","+(p.x*width).ToString("F2")+","+((1-p.y)*height).ToString("F2")+","+b.position.ToString("F4"));}
            var palm=camera.WorldToViewportPoint(reach?reach.GripCenter:testHero.transform.position);lines.Add("Palm,"+(palm.x*width).ToString("F2")+","+((1-palm.y)*height).ToString("F2"));
            int index=int.Parse(name.Substring(5));
            if(index>0&&reach&&!frontView)
            {
                // Landmarks measured on the supplied 400x500-normalized panels,
                // relative to the head joint to ignore framing differences.
                var expected=new[]{Vector2.zero,new Vector2(68,119),new Vector2(82,45),new Vector2(48,26),new Vector2(66,20),new Vector2(65,-5),new Vector2(93,-36),new Vector2(79,-50),new Vector2(126,50),new Vector2(77,170)};
                var head=camera.WorldToViewportPoint(testHero.animator.GetBoneTransform(HumanBodyBones.Head).position);
                Vector2 delta=new Vector2((palm.x-head.x)*width,(head.y-palm.y)*height);
                float mismatch=Vector2.Distance(delta,expected[index]);
                bool pass=mismatch<=23f&&(index<3||reach.SwordAxisError<=12f);
                checks.Add("Pose "+(index+1)+" reference palm landmark: "+mismatch.ToString("F1")+" pixels; "+(pass?"PASS":"FAIL"));poseChecks&=pass;
            }
            File.WriteAllLines(Work+"/"+(frontView?"front-":"")+name+"-joints.csv",lines);
        }
        var floor=GameObject.Find("Practice Ground");var hiddenFloor=floor?floor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray():new Renderer[0];
        if(sheet)foreach(var renderer in hiddenFloor)renderer.enabled=false;
        var rt=new RenderTexture(width,height,24);var old=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(Output+"/"+name+".png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);}
        finally{if(sheet)foreach(var renderer in hiddenFloor)if(renderer)renderer.enabled=true;RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
    }
}
