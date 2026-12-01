using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(250)]
public sealed class AadthiMarkedClue : MonoBehaviour
{
    public AadthiHeroMovement movement;
    public AadthiMapController map;
    public TempleTreasureHunt sourceQuest;
    public TreasureHuntPoint point;
    public TMP_Text prompt, noteBody;
    public GameObject promptPanel, notePanel;
    public bool Recorded { get; private set; }
    public int ReadCount { get; private set; }
    public bool RevealStarted { get; private set; }
    public bool RevealFinished { get; private set; }

    const float RiseDistance = 2.8f;
    const float CollapseEnd = 6.8f, RiseStart = 7.1f, RiseDuration = 9.0f;
    bool showing;
    bool chapterEnding;
    readonly System.Collections.Generic.List<Renderer> hiddenArchitecture = new System.Collections.Generic.List<Renderer>();
    readonly System.Collections.Generic.List<Collider> hiddenColliders = new System.Collections.Generic.List<Collider>();
    float chapterEndingStarted;
    Vector3 restingPosition;
    float revealTime;
    bool controlsHeld, previousMovementBlock, previousCameraBlock, roomCollapsed, rewardExposed;
    bool previousMotionLock, previousRootMotion;
    Vector3 heldHeroPosition;
    Quaternion heldHeroRotation;
    float rewardRiseTime;
    bool controlsHeld, previousMovementBlock, previousCameraBlock, floorBroken;
    AadthiFollowCamera revealCamera;
    AadthiClueCollapse collapse;
    GameObject revealEffects;
    Light revealLight;
    AudioClip quakeSound;
    LineRenderer[] rays;
    Material rayMaterial;
    Material fragmentMaterial, runeMaterial;
    Mesh fragmentMesh;
    Transform fragmentVisual;
    readonly Quaternion[] boneBase = new Quaternion[2], boneApplied = new Quaternion[2];
    readonly bool[] boneShaken = new bool[2];
    readonly Quaternion[] guardBase = new Quaternion[4], guardApplied = new Quaternion[4];
    readonly bool[] guardActive = new bool[4];
    Vector3 hipBase,hipApplied;bool hipGuardActive;

    void OnEnable()
    {
        if(!Application.isPlaying)return;
        TempleGuardianMission.EnsureInstalled();
        AadthiClueChamberDoor.EnsureInstalled();
        AadthiPortableTorch.EnsureInstalled();
    }
    void Start()
    {
        TempleGuardianMission.EnsureInstalled();
        AadthiClueChamberDoor.EnsureInstalled();
        AadthiPortableTorch.EnsureInstalled();
        if (!point) { RevealFinished = true; return; }
        // Hide the old tablet and its readable text; the room's reward is the
        // first relic fragment, only visible after the mural puzzle is solved.
        foreach(var renderer in point.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
        foreach(var collider in point.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        restingPosition = new Vector3(-104f,1.18f,515.5f);
        point.transform.SetPositionAndRotation(restingPosition,Quaternion.identity);
        CreateFragment();
        // Keep the reward hidden until the collapse is complete.
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        point.message="முடிவிலாச் சாவி — முதல் துண்டு\n\nமறையை அறிந்தாய்; முழு மரபை அல்ல.";
        point.message="முதல் துண்டு கிடைத்தது\n\nபழங்கால மறையின் முதல் துண்டு உங்களிடம் உள்ளது.";
        if(prompt && !prompt.GetComponent<AadthiMarai.Royal.RoyalIndicText>())prompt.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        if(noteBody && !noteBody.GetComponent<AadthiMarai.Royal.RoyalIndicText>())noteBody.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        point.enabled = false;
        point.transform.position = restingPosition;
    }

    public bool CanRead()
    {
        if (!RevealFinished || Recorded || !movement || !point || movement.UiInputBlocked || map && map.IsOpen) return false;
        Vector3 eye = movement.transform.position + Vector3.up * 1.7f, delta = point.FocusPosition - eye;
        if (Vector3.Distance(movement.transform.position, point.transform.position) > 3.8f) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(movement.transform)) continue;
            if (!hit.transform.IsChildOf(point.transform)) return false;
        }
        return true;
    }

    public bool Read()
    {
        if (!CanRead()) return false;
        Recorded = true; ReadCount++; point.used = true;
        // Once the fragment is taken, the next update starts the collapse.
        RevealFinished = false; point.enabled = false;
        if (sourceQuest) { sourceQuest.inscriptionRead = true; sourceQuest.interactionCount++; }
        if (noteBody) noteBody.text = point.message;
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        if(revealEffects){Destroy(revealEffects);revealEffects=null;revealLight=null;}
        // Capture the exact pickup pose before another movement frame runs.
        HoldControls();
        showing = false;
        return true;
    }

    public void RestoreRecorded()
    {
        Recorded=true;RevealStarted=true;RevealFinished=true;roomCollapsed=true;showing=false;
        if(point){point.used=true;point.enabled=false;}
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
    }

    void Update()
    {
        if(chapterEnding)
        {
            var keys=Keyboard.current;
            if(Time.unscaledTime-chapterEndingStarted>3f && keys!=null && (keys.fKey.wasPressedThisFrame||keys.enterKey.wasPressedThisFrame))
            {
                chapterEnding=false;if(movement)movement.UiInputBlocked=false;
                var checkpoint=movement?movement.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>():null;
                if(checkpoint)checkpoint.SaveBeforeExit();
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("RoyalManuscriptUI");
            }
            return;
        }
        UpdateReveal();
        UpdateEscape();
        bool reachable = CanRead();
        if (promptPanel) promptPanel.SetActive(reachable && !(map && map.IsOpen));
        if (prompt) prompt.text = "[G] முதல் துண்டை எடுக்கவும்";
        var k = Keyboard.current;
        if (k != null && !(map && map.IsOpen))
        {
            if (k.gKey.wasPressedThisFrame) Read();
            if (k.jKey.wasPressedThisFrame && Recorded) showing = !showing;
        }
        if (notePanel) notePanel.SetActive(showing && !(map && map.IsOpen));
    }

    void OnGUI()
    {
        if(!chapterEnding){
            if(Recorded && RevealFinished && movement && !movement.IsDead)
                AadthiTamilGUI.Box(new Rect(Screen.width*.5f-300,Screen.height*.15f,600,45),"துண்டை எடுத்துவிட்டீர்கள். அறையிலிருந்து வெளியேறுங்கள்.",16);
            return;
        }
        float t=Time.unscaledTime-chapterEndingStarted;
        var previous=GUI.color;GUI.color=new Color(0,0,0,Mathf.Clamp01(t/1.5f)*.9f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=previous;
        if(t>1f){AadthiTamilGUI.Label(new Rect(40,Screen.height*.34f,Screen.width-80,60),"மறையை அறிந்தாய்; முழு மரபை அல்ல.",25);
            AadthiTamilGUI.Label(new Rect(40,Screen.height*.48f,Screen.width-80,55),"முடிவிலாச் சாவி  •  முதல் துண்டு",23);
            AadthiTamilGUI.Label(new Rect(40,Screen.height*.60f,Screen.width-80,45),"அத்தியாயம் 1 நிறைவடைந்தது",21);
            if(t>3f)AadthiTamilGUI.Label(new Rect(40,Screen.height*.79f,Screen.width-80,40),"[F] / [ENTER] முதன்மை மெனு",16);}
    }

    void UpdateReveal()
    {
        if (!point || !movement) return;
        if (!RevealStarted && !Recorded)
        {
            var puzzle=FindFirstObjectByType<AadthiClueMuralPuzzle>();
            if (!AadthiClueChamberDoor.IsBroken || !puzzle || !puzzle.Solved) return;
            if(!rewardExposed)
            {
                rewardExposed=true;rewardRiseTime=0f;
                if(fragmentVisual)fragmentVisual.gameObject.SetActive(true);
                AadthiEncounterAudio.Play(restingPosition,AadthiEncounterAudio.Cue.StoneTurn,.65f);
            }
            rewardRiseTime+=Time.deltaTime;
            float rewardRise=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(rewardRiseTime/1.4f));
            point.transform.position=restingPosition+Vector3.up*(rewardRise*.45f);
            if(fragmentVisual)fragmentVisual.localScale=Vector3.one*Mathf.Max(.001f,rewardRise);
            if(rewardRiseTime>=1.4f){RevealFinished=true;point.enabled=true;}
            return;
        }
        if (RevealFinished) return;
        if (!RevealStarted)
        {
            if (!Recorded || !AadthiClueChamberDoor.IsBroken) return;
            Vector3 delta = movement.transform.position - restingPosition;
            delta.y = 0f;
            var puzzle=FindFirstObjectByType<AadthiClueMuralPuzzle>();
            if (!AadthiClueChamberDoor.IsBroken || !puzzle || !puzzle.Solved || delta.sqrMagnitude > 225f || Mathf.Abs(movement.transform.position.y - restingPosition.y) > 5f) return;
            RevealStarted = true;
            HoldControls();
            collapse=gameObject.AddComponent<AadthiClueCollapse>();
            collapse.Begin();
            PlayFloorRumble();
            CreateRisingDust(new Vector3(-105f,1.1f,509f));
            CreateRisingDust(new Vector3(-98f,1.1f,523f));
        }
        revealTime += Time.deltaTime;
        if(collapse)collapse.SetProgress(revealTime);
        if(revealTime>=5.5f && !roomCollapsed)
        if(revealTime>=5.5f && !floorBroken)
        {
            floorBroken=true;
            CreateFloorBreak();
            CreateRisingDust(restingPosition);
        }
        if(revealTime>=RiseStart && !revealEffects)
        {
            if(fragmentVisual)fragmentVisual.gameObject.SetActive(true);
            CreateSunEffect();
        }
        // Face the opening while the camera is locked against player input.
        if(revealTime<2.8f)
        {
            roomCollapsed=true;
            CollapseUpperChamber();
            CreateRisingDust(restingPosition);
        }
        float t = Mathf.Clamp01(revealTime / RiseDuration);
        float rise = Mathf.InverseLerp(RiseStart, RiseDuration-.25f, revealTime);
        float ease = rise * rise * (3f - 2f * rise);
        point.transform.position = restingPosition + Vector3.up * .45f;
        point.transform.position = restingPosition;
        if(fragmentVisual)fragmentVisual.localScale=Vector3.one*Mathf.Max(.001f,ease);
        for(int i=0;i<rubble.Count;i++)if(rubble[i]) {
            float angle=i*Mathf.PI*2f/Mathf.Max(1,rubble.Count);
            float fall=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.55f+i*.025f,6.6f+i*.025f,revealTime));
            rubble[i].position=rubbleOrigins[i]+new Vector3(Mathf.Cos(angle)*fall*.16f,-fall*.8f,Mathf.Sin(angle)*fall*.16f);
            rubble[i].rotation=Quaternion.Euler(Mathf.Sin(angle)*fall*20f,0f,-Mathf.Cos(angle)*fall*20f);
            if(fall>=1f)rubble[i].gameObject.SetActive(false);
        }
        if (revealEffects)
        {
            revealEffects.transform.position = Vector3.Lerp(restingPosition+Vector3.up*.18f,point.FocusPosition,Mathf.Clamp01(rise*2f));
            var camera = Camera.main;
            if (camera)
            {
                Vector3 towardCamera = camera.transform.position - revealEffects.transform.position;
                if (towardCamera.sqrMagnitude > .01f) revealEffects.transform.rotation = Quaternion.LookRotation(towardCamera, Vector3.up);
            }
            float envelope = Mathf.Sin(rise * Mathf.PI);
            if (revealLight) revealLight.intensity = Mathf.Lerp(.15f,2.4f,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(RiseStart,RiseStart+1.3f,revealTime))) - .9f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(RiseDuration-1f,RiseDuration,revealTime));
            if (rays != null)
            {
                for (int i = 0; i < rays.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / rays.Length + Time.time * .08f;
                    Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    rays[i].SetPosition(0, d * .35f);
                    rays[i].SetPosition(1, d * (1.1f + envelope * (1.3f + .3f * (i % 3))));
                    Color c = new Color(1f, .66f, .18f, envelope * .38f);
                    rays[i].startColor = c; c.a = 0f; rays[i].endColor = c;
                }
            }
        }
        if (t >= 1f)
        {
            point.transform.position = restingPosition + Vector3.up*.45f;
            RevealFinished = true;
            point.enabled = false;
            ReleaseControls();
            point.enabled = true;
            ReleaseControls();
        }
    }

    void HoldControls()
    {
        if(controlsHeld || !movement)return;
        previousMovementBlock=movement.UiInputBlocked;
        revealCamera=movement.view?movement.view.GetComponent<AadthiFollowCamera>():null;
        previousCameraBlock=revealCamera && revealCamera.UiInputBlocked;
        movement.UiInputBlocked=true;
        if(revealCamera)revealCamera.UiInputBlocked=true;
        controlsHeld=true;
    }
    void ReleaseControls()
    {
        if(!controlsHeld)return;
        controlsHeld=false;
        if(movement && !movement.IsDead)movement.UiInputBlocked=previousMovementBlock;
        if(revealCamera && movement && !movement.IsDead)
        {
            revealCamera.UiInputBlocked=previousCameraBlock;
            if(!previousCameraBlock && Application.isFocused)revealCamera.CaptureCursor();
        }
    }

    void CollapseUpperChamber()
    {
        var chamber=FindAnyObjectByType<AadthiClueChamberDoor>();
        if(chamber)foreach(Transform child in chamber.transform){
            // The entire original floor, including its collider, stays intact.
            if(child.name=="North wall"||child.name=="South wall"||child.name=="Far wall"||child.name=="Entrance left jamb"||child.name=="Entrance right jamb"||child.name=="Entrance lintel"||child.name=="Clue chamber column collision"||child.name=="Grounded column plinth"||child.name=="Grounded column support"){
                var r=child.GetComponent<Renderer>();if(r&&r.enabled){hiddenArchitecture.Add(r);r.enabled=false;}
                var c=child.GetComponent<Collider>();if(c&&c.enabled){hiddenColliders.Add(c);c.enabled=false;}
            }
        }
    }
    void UpdateEscape()
    {
        if(!RevealFinished || !roomCollapsed || !movement || movement.IsDead || chapterEnding)return;
        var p=movement.transform.position;
        if(Recorded && p.x < -113.6f && Mathf.Abs(p.z-515.5f)<1.3f){
            var checkpoint=movement.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
            if(checkpoint){checkpoint.MarkChapterComplete();checkpoint.SaveBeforeExit();}
            chapterEnding=true;chapterEndingStarted=Time.unscaledTime;movement.UiInputBlocked=true;return;
        }
    }
    void HoldControls()
    {
        if(controlsHeld || !movement)return;
        previousMovementBlock=movement.UiInputBlocked;
        previousMotionLock=movement.CinematicMovementLocked;
        heldHeroPosition=movement.transform.position;heldHeroRotation=movement.transform.rotation;
        movement.CinematicMovementLocked=true;
        if(movement.animator){previousRootMotion=movement.animator.applyRootMotion;movement.animator.applyRootMotion=false;}
        revealCamera=movement.view?movement.view.GetComponent<AadthiFollowCamera>():null;
        previousCameraBlock=revealCamera && revealCamera.UiInputBlocked;
        movement.UiInputBlocked=true;
        if(revealCamera){revealCamera.UiInputBlocked=true;revealCamera.HoldCinematicView();}
        controlsHeld=true;
    }
    void ReleaseControls()
    {
        if(!controlsHeld)return;
        controlsHeld=false;
        if(movement){movement.CinematicMovementLocked=previousMotionLock;if(movement.animator)movement.animator.applyRootMotion=previousRootMotion;}
        if(revealCamera)revealCamera.ReleaseCinematicView();
        if(movement && !movement.IsDead)movement.UiInputBlocked=previousMovementBlock;
        if(revealCamera && movement && !movement.IsDead)
        {
            revealCamera.UiInputBlocked=previousCameraBlock;
            if(!previousCameraBlock && Application.isFocused)revealCamera.CaptureCursor();
        float shake=RevealStarted && !RevealFinished ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,revealTime))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-1.3f,CollapseEnd,revealTime))) : 0f;
        var camera=movement && movement.view ? movement.view.GetComponent<Camera>() : Camera.main;
        // Frame the room from its far end; the regular follow camera resumes
        // as soon as the cinematic releases the controls.
        if(camera && controlsHeld && movement && !movement.IsDead)
        {
            var cameraPosition=new Vector3(-94.3f,4.1f,515.5f);
            float lookAtFragment=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-.3f,RiseStart+1f,revealTime));
            var focus=Vector3.Lerp(new Vector3(-103f,2.5f,515.5f),restingPosition+Vector3.up*.5f,lookAtFragment);
            camera.transform.SetPositionAndRotation(cameraPosition,Quaternion.LookRotation(focus-cameraPosition,Vector3.up));
        }
    }

    void LateUpdate()
    {
        // Moving geometry and other gameplay systems must not carry the hero
        // out of the room while the collapse is playing.
        if(controlsHeld && movement && !movement.IsDead)
            movement.transform.SetPositionAndRotation(heldHeroPosition,heldHeroRotation);
        float shake=RevealStarted && !RevealFinished ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,revealTime))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-1.3f,CollapseEnd,revealTime))) : 0f;
        var camera=movement && movement.view ? movement.view.GetComponent<Camera>() : Camera.main;
        // Keep the normal follow-camera position; never fly it across the room.
        if(camera && shake>0f && movement && !movement.IsDead)
        {
            float phase=revealTime*21f;
            camera.transform.position+=camera.transform.right*(Mathf.Sin(phase)*.09f*shake)+camera.transform.up*(Mathf.Sin(phase*1.37f)*.055f*shake);
            camera.transform.rotation*=Quaternion.Euler(Mathf.Sin(phase*1.13f)*1.0f*shake,0f,Mathf.Sin(phase*.9f)*1.4f*shake);
        }
        if(!movement || !movement.animator || !movement.animator.isHuman || !movement.animator.enabled)return;
        var bones=new[]{HumanBodyBones.Chest,HumanBodyBones.Head};
        for(int i=0;i<bones.Length;i++)
        {
            var bone=movement.animator.GetBoneTransform(bones[i]);if(!bone)continue;
            Quaternion current=bone.localRotation;
            if(boneShaken[i] && Quaternion.Angle(current,boneApplied[i])<.05f)current=boneBase[i];
            if(shake<=0f || movement.IsDead){if(boneShaken[i])bone.localRotation=current;boneShaken[i]=false;continue;}
            boneBase[i]=current;
            // Look around in place while the chamber shakes. Rotate around
            // world-up converted into this particular rig's bone space.
            float look=Mathf.Sin(revealTime*1.15f)*shake*(i==0?9f:28f);
            Vector3 localUp=bone.InverseTransformDirection(Vector3.up);
            boneApplied[i]=current*Quaternion.AngleAxis(look,localUp)*Quaternion.Euler((i==0?6f:0f)*shake+Mathf.Sin(revealTime*16f+i)*shake*1.2f,0f,Mathf.Sin(revealTime*18f+i)*shake*1.8f);
            bone.localRotation=boneApplied[i];boneShaken[i]=true;
        }
        // Brace against the falling masonry: lower the body and bring both
        // hands toward the head while the room shakes, then restore the pose.
        var anim=movement.animator;var hips=anim.GetBoneTransform(HumanBodyBones.Hips);
        if(hips)
        {
            Vector3 current=hips.localPosition;
            if(hipGuardActive && Vector3.Distance(current,hipApplied)<.0001f)current=hipBase;
            // This avatar's hips have a strongly scaled, rotated parent.
            // A local 0.16 offset sent the visible body ~22 metres sideways.
            // Convert the intended small world-space crouch into parent space.
            Vector3 crouchWorld=Vector3.down*(shake*.10f);
            hipBase=current;hipApplied=current+(hips.parent?hips.parent.InverseTransformVector(crouchWorld):crouchWorld);
            hips.localPosition=shake>0f?hipApplied:current;hipGuardActive=shake>0f;
        }
        var head=anim.GetBoneTransform(HumanBodyBones.Head);
        GuardArm(anim,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,head,-1f,0,shake);
        GuardArm(anim,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,head,1f,2,shake);
    }

    void GuardArm(Animator anim,HumanBodyBones upperId,HumanBodyBones lowerId,HumanBodyBones handId,Transform head,float side,int index,float weight)
    {
        var upper=anim.GetBoneTransform(upperId);var lower=anim.GetBoneTransform(lowerId);var hand=anim.GetBoneTransform(handId);
        if(!upper||!lower||!hand||!head)return;
        var joints=new[]{upper,lower};
        for(int j=0;j<2;j++)
        {
            int k=index+j;var current=joints[j].localRotation;
            if(guardActive[k] && Quaternion.Angle(current,guardApplied[k])<.05f)current=guardBase[k];
            joints[j].localRotation=current;guardBase[k]=current;guardActive[k]=false;
        }
        if(weight<=0f || movement.IsDead)return;
        Vector3 target=head.position+head.right*(side*.17f)+Vector3.up*.06f;
        for(int j=0;j<2;j++)
        {
            var joint=joints[j];Vector3 from=hand.position-joint.position,to=target-joint.position;
            if(from.sqrMagnitude>.0001f && to.sqrMagnitude>.0001f)
                joint.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,to),weight*(j==0?.7f:.5f))*joint.rotation;
            guardApplied[index+j]=joint.localRotation;guardActive[index+j]=true;
        }
    }

    void CreateFragment()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        fragmentMaterial=new Material(shader){color=new Color(.49f,.34f,.16f)};
        if(fragmentMaterial.HasProperty("_EmissionColor")){fragmentMaterial.EnableKeyword("_EMISSION");fragmentMaterial.SetColor("_EmissionColor",new Color(.16f,.055f,.008f));}
        var go=new GameObject("First ancient relic fragment",typeof(MeshFilter),typeof(MeshRenderer));
        fragmentVisual=go.transform;fragmentVisual.SetParent(point.transform,false);fragmentVisual.localPosition=Vector3.zero;fragmentVisual.localRotation=Quaternion.Euler(0f,90f,0f);
        var vertices=new[]{new Vector3(-.34f,.05f,-.09f),new Vector3(.30f,.05f,-.09f),new Vector3(.42f,.54f,-.07f),new Vector3(.08f,1.25f,-.05f),new Vector3(-.37f,.77f,-.08f),new Vector3(0,.60f,-.18f),
                           new Vector3(-.34f,.05f,.09f),new Vector3(.30f,.05f,.09f),new Vector3(.42f,.54f,.07f),new Vector3(.08f,1.25f,.05f),new Vector3(-.37f,.77f,.08f),new Vector3(0,.60f,.18f)};
        var triangles=new System.Collections.Generic.List<int>();
        for(int i=0;i<5;i++){int n=(i+1)%5;triangles.AddRange(new[]{5,n,i,11,i+6,n+6,i,n,i+6,n,n+6,i+6});}
        fragmentMesh=new Mesh{name="First fragment faceted stone"};fragmentMesh.vertices=vertices;fragmentMesh.triangles=triangles.ToArray();fragmentMesh.RecalculateNormals();fragmentMesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh=fragmentMesh;go.GetComponent<MeshRenderer>().sharedMaterial=fragmentMaterial;
        CreateFragmentSymbol();
        var focus=new GameObject("Fragment interaction focus").transform;focus.SetParent(fragmentVisual,false);focus.localPosition=Vector3.up*.62f;point.focus=focus;
    }
    void CreateFragmentSymbol()
    {
        var shader=Shader.Find("Sprites/Default");if(!shader)return;
        runeMaterial=new Material(shader){name="Golden sun inscription"};
        var ring=new GameObject("Engraved sun ring").AddComponent<LineRenderer>();
        ring.transform.SetParent(fragmentVisual,false);ring.useWorldSpace=false;ring.loop=true;ring.positionCount=24;
        ring.startWidth=ring.endWidth=.025f;ring.material=runeMaterial;
        ring.startColor=ring.endColor=new Color(1f,.67f,.22f,1f);
        for(int i=0;i<24;i++){float a=i*Mathf.PI*2f/24f;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*.16f,.59f+Mathf.Sin(a)*.16f,-.19f));}
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4f;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f);
            var line=new GameObject("Engraved sun ray").AddComponent<LineRenderer>();line.transform.SetParent(fragmentVisual,false);
            line.useWorldSpace=false;line.positionCount=2;line.startWidth=line.endWidth=.018f;line.material=runeMaterial;
            line.startColor=line.endColor=new Color(1f,.67f,.22f,1f);
            var center=new Vector3(0,.59f,-.19f);line.SetPosition(0,center+d*.19f);line.SetPosition(1,center+d*.27f);
        }
    }
    void CreateSunEffect()
    {
        revealEffects = new GameObject("Sun clue reveal glow");
        revealEffects.transform.position = point.FocusPosition;
        revealLight = revealEffects.AddComponent<Light>();
        revealLight.type = LightType.Point;
        revealLight.color = new Color(1f, .64f, .23f);
        revealLight.range = 6f;
        revealLight.intensity = 0f;
        revealLight.shadows = LightShadows.None;
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) return;
        rayMaterial = new Material(shader);
        rays = new LineRenderer[8];
        for (int i = 0; i < rays.Length; i++)
        {
            var beam = new GameObject("Sun ray " + (i + 1));
            beam.transform.SetParent(revealEffects.transform, false);
            var line = beam.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.startWidth = .035f; line.endWidth = .005f;
            line.material = rayMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            rays[i] = line;
        }
    }

    void PlayFloorRumble()
    {
        const int rate=22050;var data=new float[rate*9];var random=new System.Random(4711);float low=0f;
        float[] impacts={1.15f,1.95f,2.8f,3.55f,4.4f,5.25f,6.55f,7.3f};
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate,noise=(float)random.NextDouble()*2f-1f;
            low+=(noise-low)*.055f;
            float envelope=Mathf.Clamp01(t*2f)*Mathf.Clamp01((8.7f-t)*.8f);
            float impact=0f;
            for(int j=0;j<impacts.Length;j++)if(t>=impacts[j])impact+=Mathf.Exp(-(t-impacts[j])*5.5f);
            data[i]=Mathf.Clamp(low*1.0f*envelope+noise*.21f*impact+Mathf.Sin(t*95f)*.22f*impact,-.9f,.9f);
        }
        quakeSound=AudioClip.Create("Temple collapse and stone impacts",data.Length,1,rate,false);quakeSound.SetData(data,0);
        var soundObject=new GameObject("Temple collapse audio");soundObject.transform.SetParent(transform,false);
        var sound=soundObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0f;sound.PlayOneShot(quakeSound,.8f);
        Destroy(soundObject,9.5f);
    }

    void CreateRisingDust(Vector3 position)
    {
        var dust = new GameObject("Dust from rising clue");
        dust.SetActive(false);
        dust.transform.position = position + Vector3.up * .15f;
        var particles = dust.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, .8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.15f, .38f);
        main.startColor = new Color(.48f, .37f, .25f, .3f);
        main.gravityModifier = -.08f;
        main.maxParticles = 64;
        // Unity's built-in default particle material is unsupported by URP
        // and otherwise renders as bright pink squares.
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (!shader) { Destroy(dust); return; }
        var material = new Material(shader);
        var texture = new Texture2D(32,32,TextureFormat.RGBA32,false);
        var pixels = new Color[32*32];
        for (int y=0;y<32;y++) for (int x=0;x<32;x++)
        {
            float dx=(x-15.5f)/15.5f, dy=(y-15.5f)/15.5f;
            float alpha=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.7f);
            pixels[y*32+x]=new Color(1f,1f,1f,alpha);
        }
        texture.SetPixels(pixels);texture.Apply();
        if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);
        if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",texture);
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",Color.white);
        if(material.HasProperty("_Surface"))material.SetFloat("_Surface",1f);
        if(material.HasProperty("_SrcBlend"))material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if(material.HasProperty("_DstBlend"))material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if(material.HasProperty("_ZWrite"))material.SetFloat("_ZWrite",0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
        Destroy(material,5f);Destroy(texture,5f);
        var emission = particles.emission;
        emission.rateOverTime = 18f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 55f;
        shape.radius = .8f;
        dust.SetActive(true);
        particles.Play();
        Destroy(dust, 5f);
    }

    public void CloseNote() { showing = false; }
    void OnDestroy()
    {
        ReleaseControls();
        foreach(var r in hiddenArchitecture)if(r)r.enabled=true;
        foreach(var c in hiddenColliders)if(c)c.enabled=true;
        foreach(var part in rubble)if(part)Destroy(part.gameObject);
        if(floorOpening)Destroy(floorOpening);foreach(var mesh in floorMeshes)if(mesh)Destroy(mesh);
        if(fragmentMesh)Destroy(fragmentMesh);
        if(fragmentMaterial)Destroy(fragmentMaterial);if(runeMaterial)Destroy(runeMaterial);
        if(revealEffects)Destroy(revealEffects);if(rayMaterial)Destroy(rayMaterial);if(quakeSound)Destroy(quakeSound);
    }
}


