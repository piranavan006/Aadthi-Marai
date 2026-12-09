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
    public bool SymbolCollected { get; private set; }
    public bool SymbolPlaced { get; private set; }

    static readonly Vector3 SymbolSource = new Vector3(-104f,1.18f,515.5f);
    static readonly Vector3 WallSocketPosition = new Vector3(-91.46f,2.50f,519f);
    static readonly Vector3 CentralRewardPosition = SymbolSource + Vector3.up*.45f;
    const float RiseDistance = 2.8f;
    const float RewardVisualScale = .36f;
    const float CollapseEnd = 6.8f, RiseStart = 7.1f, RiseDuration = 9.0f;
    bool showing, fragmentMigrationChecked;
    bool firstRevealStarted, firstRevealFinished;
    bool symbolInteraction;
    float symbolReachWeight;
    Vector3 symbolReachTarget;
    AadthiCluePlacementView placementView;
    float placementTime, symbolTransfer;
    bool transferringSymbol;
    bool placingSymbol;
    Vector3 placementStandStart,placementStandGoal;
    Vector3 symbolTransferStart, symbolTransferScale, symbolLocalCentre;
    Quaternion symbolTransferRotation;
    Transform symbolFitTarget;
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
    const float RewardRevealDuration=11f;
    const float FirstRevealDuration=7.5f;
    bool rewardCinematic;
    Camera rewardCamera;
    Vector3 rewardCameraStart, rewardCameraShot;
    Vector3 rewardStepDirection;
    float rewardStepApplied;
    Quaternion rewardCameraStartRotation;
    bool collapseCameraActive;
    Camera collapseCamera;
    Vector3 collapseCameraStartPosition;
    Quaternion collapseCameraStartRotation;
    float collapseCameraStartFov;
    AadthiFollowCamera revealCamera;
    AadthiClueCollapse collapse;
    GameObject revealEffects;
    Light revealLight;
    AudioClip quakeSound;
    LineRenderer[] rays;
    Material rayMaterial;
    Material fragmentMaterial, runeMaterial;
    Mesh fragmentMesh;
    Material infinityMaterial, infinityTrimMaterial, infinityCrackMaterial;
    Mesh infinityMesh;
    Transform fragmentVisual;
    Transform pickupSymbol, wallSymbol, wallSocketRoot;
    Material symbolGold, symbolDark;
    GameObject keyLightRoot;
    bool keyEffectsUpgraded;
    Light keySpotlight, keyFillLight;
    Material keyBeamMaterial;
    Material keySparkMaterial;
    Texture2D keyBeamTexture;
    Texture2D keySparkTexture;
    Mesh keyBeamMesh;
    readonly Quaternion[] boneBase = new Quaternion[2], boneApplied = new Quaternion[2];
    readonly bool[] boneShaken = new bool[2];

    void OnEnable()
    {
        if(!Application.isPlaying)return;
        fragmentMigrationChecked=false;
        keyEffectsUpgraded=false;
        TempleGuardianMission.EnsureInstalled();
        AadthiClueChamberDoor.EnsureInstalled();
        AadthiPortableTorch.EnsureInstalled();
        RefreshCentralRewardLayout();
    }

    void RefreshCentralRewardLayout()
    {
        if(fragmentVisual)
        {
            SetRewardWorldScale();
            CenterGeometryOnPivot(fragmentVisual,fragmentVisual.Find("First half of infinity key"));
        }
        if(pickupSymbol && point && pickupSymbol.parent==point.transform)
            CenterGeometryOnPivot(pickupSymbol,pickupSymbol.Find("Gold tiger and serpent relic"));
        AlignWallClue();
    }

    void AlignWallClue()
    {
        if(!wallSymbol || SymbolPlaced)return;
        var fitted=wallSymbol.Find("Original clue fitted into matching wall recess");
        var carving=fitted?fitted.Find("Gold tiger and serpent relic"):null;
        if(!carving)return;
        var renderers=carving.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0)return;
        var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        fitted.position+=wallSymbol.position-bounds.center;
    }

    static void CenterGeometryOnPivot(Transform pivot,Transform geometry)
    {
        if(!pivot || !geometry || geometry.parent!=pivot)return;
        // Use the visible model's local bounds, not its imported pivot or
        // a world-space box which changes as the reveal spins the model.
        Bounds bounds=default;bool found=false;
        foreach(var filter in geometry.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.sharedMesh)continue;
            var source=filter.sharedMesh.bounds;
            for(int corner=0;corner<8;corner++)
            {
                var p=source.center+Vector3.Scale(source.extents,new Vector3((corner&1)==0?-1f:1f,(corner&2)==0?-1f:1f,(corner&4)==0?-1f:1f));
                p=pivot.InverseTransformPoint(filter.transform.TransformPoint(p));
                if(!found){bounds=new Bounds(p,Vector3.zero);found=true;}else bounds.Encapsulate(p);
            }
        }
        if(found)geometry.localPosition-=new Vector3(bounds.center.x,0f,bounds.center.z);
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
        restingPosition = SymbolSource;
        point.transform.SetPositionAndRotation(restingPosition,Quaternion.identity);
        CreateFragment();
        CreateSymbolAndWallSocket();
        // The wall releases the relic only after the smaller symbol is placed.
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        point.message="முடிவிலாச் சாவி — முதல் துண்டு\n\nமறையை அறிந்தாய்; முழு மரபை அல்ல.";
        if(prompt && !prompt.GetComponent<AadthiMarai.Royal.RoyalIndicText>())prompt.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        if(noteBody && !noteBody.GetComponent<AadthiMarai.Royal.RoyalIndicText>())noteBody.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        point.enabled = false;
        point.transform.position = restingPosition;
    }

    public bool CanRead()
    {
        if (Recorded || symbolInteraction || !movement || !point || movement.IsDead || movement.UiInputBlocked || map && map.IsOpen) return false;
        if(!SymbolCollected)
        {
            var puzzle=FindFirstObjectByType<AadthiClueMuralPuzzle>();
            // The central mechanism has a solid rim almost three metres wide;
            // interaction must be reachable from outside that rim.
            return firstRevealFinished && AadthiClueChamberDoor.IsBroken && puzzle && puzzle.Solved && NearSymbol(SymbolSource,3.8f);
        }
        if(!SymbolPlaced || !RevealFinished) return false;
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
        if(!SymbolCollected)
        {
            StartCoroutine(PickUpSymbol());
            return true;
        }
        Recorded = true; ReadCount++; point.used = true;
        // Once the fragment is taken, the next update starts the collapse.
        RevealFinished = false; point.enabled = false;
        if (sourceQuest) { sourceQuest.inscriptionRead = true; sourceQuest.interactionCount++; }
        if (noteBody) noteBody.text = point.message;
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        HideKeyLight();
        if(revealEffects){Destroy(revealEffects);revealEffects=null;revealLight=null;}
        // Capture the exact pickup pose before another movement frame runs.
        HoldControls();
        showing = false;
        return true;
    }

    public void RestoreRecorded()
    {
        EndRewardCinematic();
        EndCollapseCamera();
        SymbolCollected=SymbolPlaced=true;
        if(pickupSymbol)pickupSymbol.gameObject.SetActive(false);
        if(wallSymbol)wallSymbol.gameObject.SetActive(false);
        if(wallSocketRoot)wallSocketRoot.gameObject.SetActive(false);
        Recorded=true;RevealStarted=true;RevealFinished=true;roomCollapsed=true;showing=false;
        if(point){point.used=true;point.enabled=false;}
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(false);
        HideKeyLight();
    }

    public void RestoreSymbolProgress(bool collected,bool placed)
    {
        if(Recorded)return;
        SymbolCollected=collected || placed;SymbolPlaced=placed;
        firstRevealStarted=firstRevealFinished=SymbolCollected;
        if(pickupSymbol)pickupSymbol.gameObject.SetActive(false);
        if(SymbolCollected && !SymbolPlaced)AttachSymbolToHand();
        if(wallSymbol)wallSymbol.gameObject.SetActive(false);
        if(wallSocketRoot)wallSocketRoot.gameObject.SetActive(!SymbolPlaced);
        if(SymbolPlaced)restingPosition=CentralRewardPosition;
    }
    void SaveSymbolProgress()
    {
        var checkpoint=movement?movement.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>():null;
        if(checkpoint)checkpoint.MarkPuzzleSolved();
    }
    bool NearSymbol(Vector3 location,float range)
    {
        if(!movement || Mathf.Abs(movement.transform.position.y-location.y)>2.6f)return false;
        Vector3 delta=movement.transform.position-location;delta.y=0f;
        return delta.sqrMagnitude<range*range;
    }
    void PlaceSymbol()
    {
        if(!SymbolCollected || SymbolPlaced || symbolInteraction || !movement || movement.IsDead || movement.UiInputBlocked || !NearSymbol(WallSocketPosition,.85f))return;
        StartCoroutine(InsertSymbol());
    }

    Transform RightHand()
    {
        var a=movement?movement.animator:null;
        return a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.RightHand) : null;
    }
    void AttachSymbolToHand()
    {
        if(!pickupSymbol || !movement)return;
        var hand=RightHand();
        if(!hand)return;
        pickupSymbol.gameObject.SetActive(true);
        pickupSymbol.SetParent(hand,true);
        // Place the centre of the actual rendered carving at the palm rather
        // than assuming that the imported model's pivot is in its middle.
        var renderers=pickupSymbol.GetComponentsInChildren<Renderer>(false);
        if(renderers.Length>0){
            Bounds bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
            pickupSymbol.position+=hand.position+movement.transform.forward*.07f-bounds.center;
        } else pickupSymbol.position=hand.position;
    }
    IEnumerator PickUpSymbol()
    {
        if(symbolInteraction || !pickupSymbol || !RightHand())yield break;
        symbolInteraction=true;HoldControls();HideKeyLight();
        Vector3 origin=pickupSymbol.position;
        var r=pickupSymbol.GetComponentInChildren<Renderer>(false);
        Vector3 offset=r?r.bounds.center-origin:Vector3.zero;
        float time=0f;
        while(time<1.45f && movement && !movement.IsDead){
            time+=Time.deltaTime;
            var hand=RightHand();if(!hand)break;
            float reach=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.5f,time));
            symbolReachWeight=reach*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.15f,1.45f,time)));
            symbolReachTarget=Vector3.Lerp(hand.position,SymbolSource+Vector3.up*1.1f,.7f);
            float take=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,1.2f,time));
            pickupSymbol.position=Vector3.Lerp(origin,hand.position+movement.transform.forward*.07f-offset,take);
            yield return null;
        }
        symbolReachWeight=0f;
        if(movement && !movement.IsDead && RightHand()){
            SymbolCollected=true;AttachSymbolToHand();
            AadthiEncounterAudio.Play(movement.transform.position,AadthiEncounterAudio.Cue.MetalStone,.55f);
            SaveSymbolProgress();
        } else if(pickupSymbol)pickupSymbol.position=origin;
        symbolInteraction=false;ReleaseControls();
    }
    IEnumerator InsertSymbol()
    {
        if(symbolInteraction || !pickupSymbol || !RightHand())yield break;
        symbolInteraction=true;HoldControls();
        placingSymbol=true;placementStandStart=movement.transform.position;
        placementStandGoal=WallSocketPosition+Vector3.left*.54f+Vector3.forward*.18f;
        placementStandGoal.y=placementStandStart.y;
        var camera=movement.view?movement.view.GetComponent<Camera>():Camera.main;
        if(camera)placementView=new AadthiCluePlacementView(camera,movement.transform,point.transform,WallSocketPosition,SymbolSource);
        symbolFitTarget=wallSymbol?wallSymbol.Find("Original clue fitted into matching wall recess"):null;
        placementTime=0f;transferringSymbol=false;
        Vector3 face=Vector3.ProjectOnPlane(WallSocketPosition-movement.transform.position,Vector3.up);
        if(face.sqrMagnitude>.001f)heldHeroRotation=Quaternion.LookRotation(face,Vector3.up);
        float time=0f;bool fitted=false;
        while(time<2.65f && movement && !movement.IsDead){
            time+=Time.deltaTime;placementTime=time;
            symbolReachWeight=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,1.15f,time))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2f,2.65f,time)));
            symbolReachTarget=fitted && symbolFitTarget ? symbolFitTarget.TransformPoint(symbolLocalCentre)-movement.transform.forward*.06f : WallSocketPosition+Vector3.left*.12f;
            if(!transferringSymbol && !fitted && time>=.85f && symbolFitTarget){
                symbolTransferStart=pickupSymbol.position;symbolTransferRotation=pickupSymbol.rotation;
                symbolTransferScale=pickupSymbol.lossyScale;
                var renderers=pickupSymbol.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);symbolLocalCentre=pickupSymbol.InverseTransformPoint(bounds.center);}
                pickupSymbol.SetParent(null,true);transferringSymbol=true;
            }
            symbolTransfer=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.85f,1.95f,time));
            if(!fitted && time>=1.95f){
                if(transferringSymbol)UpdateSymbolTransfer();
                fitted=true;
                pickupSymbol.gameObject.SetActive(false);
                pickupSymbol.SetParent(point.transform,true);
                transferringSymbol=false;
                if(wallSymbol){wallSymbol.localPosition=Vector3.forward*.055f;wallSymbol.gameObject.SetActive(true);}
                AadthiEncounterAudio.Play(WallSocketPosition,AadthiEncounterAudio.Cue.MetalStone,.65f);
            }
            yield return null;
        }
        symbolReachWeight=0f;symbolInteraction=false;transferringSymbol=false;placingSymbol=false;
        if(fitted && movement && !movement.IsDead){
            SymbolPlaced=true;restingPosition=CentralRewardPosition;
            AadthiEncounterAudio.Play(WallSocketPosition,AadthiEncounterAudio.Cue.StoneBridge,.85f);
            SaveSymbolProgress();
        }else{
            if(pickupSymbol){pickupSymbol.gameObject.SetActive(true);AttachSymbolToHand();}
            if(placementView!=null){placementView.Restore(revealCamera);placementView=null;}
            ReleaseControls();
        }
    }

    void UpdateSymbolTransfer()
    {
        if(!transferringSymbol || !pickupSymbol || !symbolFitTarget)return;
        pickupSymbol.SetPositionAndRotation(Vector3.Lerp(symbolTransferStart,symbolFitTarget.position,symbolTransfer),
            Quaternion.Slerp(symbolTransferRotation,symbolFitTarget.rotation,symbolTransfer));
        // Detached from the scaled clue parent, so interpolate world scales.
        pickupSymbol.localScale=Vector3.Lerp(symbolTransferScale,symbolFitTarget.lossyScale,symbolTransfer);
        symbolReachTarget=pickupSymbol.TransformPoint(symbolLocalCentre)-movement.transform.forward*.06f;
    }

    void Update()
    {
        ReplaceOldFragmentAfterReload();
        if(rewardCinematic && (!movement || movement.IsDead || !point))EndRewardCinematic();
        if(collapseCameraActive && (!movement || movement.IsDead)){EndCollapseCamera();ReleaseControls();}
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
        UpdateKeyLight();
        UpdateEscape();
        bool reachable = CanRead();
        if (promptPanel) promptPanel.SetActive(reachable && !(map && map.IsOpen));
        if (prompt) prompt.text = !SymbolCollected ? "[G] சின்னத்தை எடுக்கவும்" : "[G] முதல் துண்டை எடுக்கவும்";
        var k = Keyboard.current;
        if (k != null && !(map && map.IsOpen))
        {
            if (k.gKey.wasPressedThisFrame)
            {
                if(SymbolCollected && !SymbolPlaced)PlaceSymbol();
                else Read();
            }
            if (k.jKey.wasPressedThisFrame && Recorded) showing = !showing;
        }
        if (notePanel) notePanel.SetActive(showing && !(map && map.IsOpen));
    }

    void ReplaceOldFragmentAfterReload()
    {
        if(fragmentMigrationChecked || !point || !fragmentVisual) return;
        fragmentMigrationChecked=true;
        if(fragmentVisual.name=="Tiger and serpent central relic fragment") { SetRewardWorldScale();return; }
        if(fragmentVisual.name!="First ancient relic fragment" ||
           !Resources.Load<GameObject>("CholaCentralRelic/CholaCentralRelic") ||
           !Resources.Load<Texture2D>("CholaCentralRelic/relic_front")) return;
        var old=fragmentVisual.gameObject;bool visible=old.activeSelf;
        var oldMaterial=fragmentMaterial;var oldMesh=fragmentMesh;var oldRune=runeMaterial;
        CreateFragment();
        if(fragmentVisual)fragmentVisual.gameObject.SetActive(visible);
        old.SetActive(false);Destroy(old);
        if(oldMaterial)Destroy(oldMaterial);if(oldMesh)Destroy(oldMesh);if(oldRune)Destroy(oldRune);
        fragmentMesh=null;runeMaterial=null;
    }

    void OnGUI()
    {
        if(movement && movement.IsDead)return;
        if(!chapterEnding){
            if(Recorded && RevealFinished && movement && !movement.IsDead)
                AadthiTamilGUI.Box(new Rect(Screen.width*.5f-300,Screen.height*.15f,600,45),"துண்டை எடுத்துவிட்டீர்கள். அறையிலிருந்து வெளியேறுங்கள்.",16);
            else if(SymbolCollected && !SymbolPlaced && movement && AadthiClueChamberDoor.ContainsPoint(movement.transform.position))
                AadthiTamilGUI.Box(new Rect(Screen.width*.5f-330,Screen.height-110f,660,45),NearSymbol(WallSocketPosition,.85f)?"[G] கையிலுள்ள சின்னத்தைச் சுவரில் பொருத்துங்கள்":"கையிலுள்ள சின்னத்தைச் சுவர் அடையாளத்தின் அருகே கொண்டு செல்லுங்கள்.",16);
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
            if(!SymbolCollected)
            {
                if(!firstRevealStarted)
                {
                    // Do not play this once-only reveal while a restored save is
                    // loading or the player is elsewhere in the temple.
                    if(!NearSymbol(SymbolSource,5.2f) || movement.IsDead || movement.UiInputBlocked || (map && map.IsOpen))return;
                    firstRevealStarted=true;rewardRiseTime=0f;restingPosition=SymbolSource;
                    // Start fully below the lid before making the clue visible.
                    point.transform.position=SymbolSource-Vector3.up*1.85f;
                    if(pickupSymbol)pickupSymbol.gameObject.SetActive(true);
                    BeginRewardCinematic();
                    AadthiEncounterAudio.Play(SymbolSource,AadthiEncounterAudio.Cue.StoneTurn,.65f);
                    CreateRisingDust(SymbolSource);
                }
                if(!firstRevealFinished)
                {
                    rewardRiseTime+=Time.deltaTime;
                    puzzle.SetRevealRingAnimation(1,rewardRiseTime,FirstRevealDuration);
                    float firstRise=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.8f,5.1f,rewardRiseTime));
                    point.transform.position=SymbolSource+Vector3.up*Mathf.Lerp(-1.85f,.45f,firstRise);
                    if(pickupSymbol)pickupSymbol.localRotation=Quaternion.Euler(0f,90f+360f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.6f,5.6f,rewardRiseTime)),0f);
                    if(rewardRiseTime>=FirstRevealDuration){firstRevealFinished=true;EndRewardCinematic();}
                }
                return;
            }
            if(!SymbolPlaced)return;
            if(!rewardExposed)
            {
                // A restored save must not play the reveal while the player
                // is somewhere else in the world.
                if(!AadthiClueChamberDoor.ContainsPoint(movement.transform.position) || (movement.UiInputBlocked && !controlsHeld))return;
                rewardExposed=true;rewardRiseTime=0f;
                point.transform.position=restingPosition-Vector3.up*2.25f;
                if(fragmentVisual)fragmentVisual.gameObject.SetActive(true);
                BeginRewardCinematic();
                AadthiEncounterAudio.Play(WallSocketPosition,AadthiEncounterAudio.Cue.StoneTurn,.7f);
            }
            rewardRiseTime+=Time.deltaTime;
            puzzle.SetRevealRingAnimation(2,rewardRiseTime,RewardRevealDuration);
            // The inserted clue slides into the wall, then the much larger
            // half-infinity rises from the same central mechanism as the clue.
            if(wallSymbol && wallSymbol.gameObject.activeSelf){
                float inset=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.2f,1.5f,rewardRiseTime));
                wallSymbol.localPosition=Vector3.forward*Mathf.Lerp(.055f,-.45f,inset);
                if(inset>=1f){wallSymbol.gameObject.SetActive(false);if(wallSocketRoot)wallSocketRoot.gameObject.SetActive(false);}
            }
            float rewardRise=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3f,7.2f,rewardRiseTime));
            float bob=Mathf.Sin(Mathf.Max(0f,rewardRiseTime-7.2f)*2.4f)*.035f *
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(7.2f,8.1f,rewardRiseTime));
            point.transform.position=restingPosition-Vector3.up*(2.25f*(1f-rewardRise))+Vector3.up*bob;
            if(fragmentVisual)
            {
                float spin=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.4f,7.5f,rewardRiseTime));
                fragmentVisual.localRotation=Quaternion.Euler(0f,90f+360f*spin,0f);
            }
            if(rewardRiseTime>=2.3f && rewardRiseTime-Time.deltaTime<2.3f)
            {
                AadthiEncounterAudio.Play(SymbolSource,AadthiEncounterAudio.Cue.StoneBridge,1f);
                CreateRisingDust(SymbolSource);
            }
            if(rewardRiseTime>=1.1f && rewardRiseTime-Time.deltaTime<1.1f)
                AadthiEncounterAudio.Play(SymbolSource,AadthiEncounterAudio.Cue.StoneTurn,.75f);
            if(rewardRiseTime>=4.2f && rewardRiseTime-Time.deltaTime<4.2f)
                AadthiEncounterAudio.Play(restingPosition,AadthiEncounterAudio.Cue.BoneRise,.7f);
            if(rewardRiseTime>=5.6f && rewardRiseTime-Time.deltaTime<5.6f)
                AadthiEncounterAudio.Play(SymbolSource,AadthiEncounterAudio.Cue.StoneTurn,.65f);
            if(rewardRiseTime>=7f && rewardRiseTime-Time.deltaTime<7f)
                AadthiEncounterAudio.Play(restingPosition,AadthiEncounterAudio.Cue.MetalStone,.8f);
            if(rewardRiseTime>=RewardRevealDuration && !RevealFinished)
            {RevealFinished=true;point.enabled=true;EndRewardCinematic();}
            return;
        }
        if (RevealFinished) return;
        if (!RevealStarted)
        {
            if (!Recorded || !AadthiClueChamberDoor.IsBroken) return;
            RevealStarted = true;
            HoldControls();
            BeginCollapseCamera();
            collapse=gameObject.AddComponent<AadthiClueCollapse>();
            collapse.Begin();
            PlayFloorRumble();
            CreateRisingDust(new Vector3(-105f,1.1f,509f));
            CreateRisingDust(new Vector3(-98f,1.1f,523f));
        }
        revealTime += Time.deltaTime;
        if(collapse)collapse.SetProgress(revealTime);
        if(revealTime>=5.5f && !roomCollapsed)
        {
            roomCollapsed=true;
            CollapseUpperChamber();
            CreateRisingDust(restingPosition);
        }
        float t = Mathf.Clamp01(revealTime / RiseDuration);
        float rise = Mathf.InverseLerp(RiseStart, RiseDuration-.25f, revealTime);
        float ease = rise * rise * (3f - 2f * rise);
        point.transform.position = restingPosition;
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
            point.transform.position = restingPosition;
            RevealFinished = true;
            point.enabled = false;
            EndCollapseCamera();
            ReleaseControls();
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

    void BeginRewardCinematic()
    {
        if(rewardCinematic || !movement || movement.IsDead || ((movement.UiInputBlocked || movement.CinematicMovementLocked) && !controlsHeld))return;
        rewardCamera=movement.view?movement.view.GetComponent<Camera>():Camera.main;
        if(!rewardCamera)return;
        rewardCameraStart=rewardCamera.transform.position;rewardCameraStartRotation=rewardCamera.transform.rotation;
        if(SymbolPlaced)
        {
            Vector3 fromCentre=Vector3.ProjectOnPlane(movement.transform.position-SymbolSource,Vector3.up).normalized;
            if(fromCentre.sqrMagnitude<.01f)fromCentre=Vector3.right;
            if(placementView==null)placementView=new AadthiCluePlacementView(rewardCamera,movement.transform,point.transform,WallSocketPosition,SymbolSource);
            HoldControls();rewardCinematic=controlsHeld;
            rewardStepDirection=-fromCentre;rewardStepApplied=0f;
            return;
        }
        Vector3 focus=restingPosition+Vector3.up*1f;
        Vector3 towardViewer=Vector3.ProjectOnPlane(rewardCameraStart-focus,Vector3.up).normalized;
        if(towardViewer.sqrMagnitude<.01f)towardViewer=fragmentVisual?-fragmentVisual.forward:Vector3.left;
        Vector3 front=fragmentVisual?Vector3.ProjectOnPlane(-fragmentVisual.forward,Vector3.up).normalized:towardViewer;
        if(Vector3.Dot(towardViewer,front)<.5f)towardViewer=(front*.85f+towardViewer*.15f).normalized;
        Vector3 desired=focus+towardViewer*2.6f+Vector3.up*.6f;
        // Never place the shot beyond an opaque wall or inside the hero.
        Vector3 direction=desired-focus;float distance=direction.magnitude;
        foreach(var hit in Physics.SphereCastAll(focus,.16f,direction.normalized,distance,~0,QueryTriggerInteraction.Ignore))
        {
            if(!hit.collider || hit.collider.transform.IsChildOf(point.transform) || hit.collider.transform.IsChildOf(movement.transform))continue;
            distance=Mathf.Min(distance,Mathf.Max(.75f,hit.distance-.12f));
        }
        rewardCameraShot=focus+direction.normalized*distance;
        HoldControls();rewardCinematic=controlsHeld;
    }

    void EndRewardCinematic()
    {
        if(!rewardCinematic && placementView==null)return;
        rewardCinematic=false;
        if(placementView!=null){placementView.Restore(revealCamera);placementView=null;}
        if(rewardCamera && !SymbolPlaced)rewardCamera.transform.SetPositionAndRotation(rewardCameraStart,rewardCameraStartRotation);
        if(SymbolPlaced && movement)heldHeroRotation=movement.transform.rotation;
        rewardCamera=null;ReleaseControls();
    }

    void BeginCollapseCamera()
    {
        if(collapseCameraActive || !movement || movement.IsDead)return;
        collapseCamera=movement.view?movement.view.GetComponent<Camera>():Camera.main;
        if(!collapseCamera)return;
        collapseCameraStartPosition=collapseCamera.transform.position;
        collapseCameraStartRotation=collapseCamera.transform.rotation;
        collapseCameraStartFov=collapseCamera.fieldOfView;
        collapseCameraActive=true;
    }

    void EndCollapseCamera()
    {
        if(!collapseCameraActive)return;
        collapseCameraActive=false;
        if(collapseCamera)
        {
            collapseCamera.transform.SetPositionAndRotation(collapseCameraStartPosition,collapseCameraStartRotation);
            collapseCamera.fieldOfView=collapseCameraStartFov;
        }
        collapseCamera=null;
    }

    static Vector3 CollapseLookTarget(float time)
    {
        // Follow the two rows of pillars in the same order they begin to fall.
        Vector3 first=new Vector3(-109f,3.0f,509.4f);
        Vector3 second=new Vector3(-105.5f,3.1f,523.7f);
        Vector3 third=new Vector3(-102f,2.8f,509.4f);
        Vector3 fourth=new Vector3(-98.5f,2.7f,523.7f);
        if(time<1.5f)return first;
        if(time<2.8f)return Vector3.Lerp(first,second,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.5f,2.8f,time)));
        if(time<4.2f)return Vector3.Lerp(second,third,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.8f,4.2f,time)));
        return Vector3.Lerp(third,fourth,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.2f,5.7f,time)));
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
        }
    }

    void ReachWithRightHand(Vector3 target,float weight)
    {
        var a=movement?movement.animator:null;
        if(!a || !a.isHuman || !a.enabled || weight<=0f)return;
        var upper=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lower=a.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var hand=a.GetBoneTransform(HumanBodyBones.RightHand);
        if(!upper || !lower || !hand)return;
        Vector3 shoulder=upper.position,to=target-shoulder;if(to.sqrMagnitude<.0001f)return;
        float u=Vector3.Distance(shoulder,lower.position),l=Vector3.Distance(lower.position,hand.position);
        float distance=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,u+l-.015f));
        Vector3 direction=to.normalized;
        float along=(u*u-l*l+distance*distance)/(2f*distance),bend=Mathf.Sqrt(Mathf.Max(0f,u*u-along*along));
        Vector3 hint=Vector3.ProjectOnPlane(-movement.transform.right*.7f-Vector3.up*.4f,direction).normalized;
        if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(movement.transform.forward,direction).normalized;
        Vector3 elbow=shoulder+direction*along+hint*bend,from=lower.position-shoulder;
        if(from.sqrMagnitude>.0001f)upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,elbow-shoulder),weight)*upper.rotation;
        from=hand.position-lower.position;Vector3 desired=shoulder+direction*distance;
        if(from.sqrMagnitude>.0001f)lower.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,desired-lower.position),weight)*lower.rotation;
    }

    void LateUpdate()
    {
        // Moving geometry and other gameplay systems must not carry the hero
        // out of the room while the collapse is playing.
        if(controlsHeld && movement && !movement.IsDead)
        {
            if(placingSymbol){
                float stand=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.65f,placementTime));
                Vector3 desired=Vector3.Lerp(placementStandStart,placementStandGoal,stand);
                var controller=movement.GetComponent<CharacterController>();
                if(controller && controller.enabled){controller.Move(desired-movement.transform.position);heldHeroPosition=movement.transform.position;}
                if(movement.animator && stand<1f)movement.animator.SetFloat("Speed",.45f);
            }
            Quaternion pose=heldHeroRotation;
            if(rewardCinematic && SymbolPlaced){
                Vector3 look=Vector3.ProjectOnPlane(SymbolSource-heldHeroPosition,Vector3.up);
                if(look.sqrMagnitude>.001f)pose=Quaternion.Slerp(heldHeroRotation,Quaternion.LookRotation(look,Vector3.up),Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.2f,1.7f,rewardRiseTime)));
                float distance=.65f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1f,2.3f,rewardRiseTime));
                float step=distance-rewardStepApplied;rewardStepApplied=distance;
                var controller=movement.GetComponent<CharacterController>();
                if(controller && controller.enabled && step>0f){controller.Move(rewardStepDirection*step);heldHeroPosition=movement.transform.position;}
                if(movement.animator && rewardRiseTime>=1f && rewardRiseTime<2.3f)movement.animator.SetFloat("Speed",.7f);
            }
            movement.transform.SetPositionAndRotation(heldHeroPosition,pose);
        }
        if(symbolInteraction && movement && !movement.IsDead){UpdateSymbolTransfer();ReachWithRightHand(symbolReachTarget,symbolReachWeight);}
        if(placementView!=null && movement && !movement.IsDead)
        {
            if(symbolInteraction)placementView.ShowInsertion(placementTime);
            else if(rewardCinematic)placementView.ShowReveal(rewardRiseTime,RewardRevealDuration);
        }
        if(placementView==null && rewardCinematic && rewardCamera && point && movement && !movement.IsDead)
        {
            float inBlend=SymbolPlaced?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.8f,rewardRiseTime)):
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.15f,1.25f,rewardRiseTime));
            float duration=SymbolPlaced?RewardRevealDuration:FirstRevealDuration;
            float outBlend=SymbolPlaced?0f:Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(duration-1.2f,duration,rewardRiseTime));
            float blend=inBlend*(1f-outBlend);
            Vector3 aim=SymbolPlaced?Vector3.Lerp(heldHeroPosition+Vector3.up*1.5f,SymbolSource+Vector3.up*1.5f,.68f):
                Vector3.Lerp(restingPosition+Vector3.up*.95f,point.FocusPosition,Mathf.Clamp01(rewardRiseTime/2f));
            Vector3 look=aim-rewardCameraShot;
            Quaternion shot=look.sqrMagnitude>.001f?Quaternion.LookRotation(look,Vector3.up):rewardCameraStartRotation;
            rewardCamera.transform.SetPositionAndRotation(Vector3.Lerp(rewardCameraStart,rewardCameraShot,blend),Quaternion.Slerp(rewardCameraStartRotation,shot,blend));
            float tremorStart=SymbolPlaced?2.1f:.3f;
            float tremorEnd=SymbolPlaced?RewardRevealDuration:FirstRevealDuration;
            float tremor=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(tremorStart,tremorStart+.8f,rewardRiseTime)) *
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(tremorEnd-1.4f,tremorEnd,rewardRiseTime)));
            float strength=SymbolPlaced?.045f:.022f;
            float phase=rewardRiseTime*20f;
            rewardCamera.transform.position+=rewardCamera.transform.right*(Mathf.Sin(phase)*strength*tremor)+rewardCamera.transform.up*(Mathf.Sin(phase*1.31f)*strength*.65f*tremor);
            rewardCamera.transform.rotation*=Quaternion.Euler(Mathf.Sin(phase*.9f)*.35f*tremor,0f,Mathf.Sin(phase*1.15f)*.25f*tremor);
        }
        float shake=RevealStarted && !RevealFinished ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.4f,revealTime))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CollapseEnd-1.3f,CollapseEnd,revealTime))) : 0f;
        var camera=movement && movement.view ? movement.view.GetComponent<Camera>() : Camera.main;
        // Pan from the hero's original viewpoint toward the falling pillars;
        // keep the camera in place so it cannot travel through the walls.
        if(camera && movement && !movement.IsDead)
        {
            float phase=revealTime*21f;
            if(collapseCameraActive && camera==collapseCamera)
            {
                Vector3 look=CollapseLookTarget(revealTime)-collapseCameraStartPosition;
                Quaternion target=look.sqrMagnitude>.001f?Quaternion.LookRotation(look,Vector3.up):collapseCameraStartRotation;
                float enter=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,1.25f,revealTime));
                float exit=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.7f,8.6f,revealTime));
                float blend=enter*exit;
                camera.transform.SetPositionAndRotation(collapseCameraStartPosition,Quaternion.Slerp(collapseCameraStartRotation,target,blend));
                camera.fieldOfView=Mathf.Lerp(collapseCameraStartFov,Mathf.Min(85f,collapseCameraStartFov+5f),blend);
            }
            if(shake>0f)
            {
                camera.transform.position+=camera.transform.right*(Mathf.Sin(phase)*.055f*shake)+camera.transform.up*(Mathf.Sin(phase*1.37f)*.035f*shake);
                camera.transform.rotation*=Quaternion.Euler(Mathf.Sin(phase*1.13f)*.8f*shake,0f,Mathf.Sin(phase*.9f)*1.1f*shake);
            }
        }
        if(!movement || !movement.animator || !movement.animator.isHuman || !movement.animator.enabled)return;
        float surprise=rewardCinematic && SymbolPlaced ?
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2f,3.2f,rewardRiseTime))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(8.8f,10.5f,rewardRiseTime))) : 0f;
        var bones=new[]{HumanBodyBones.Chest,HumanBodyBones.Head};
        for(int i=0;i<bones.Length;i++)
        {
            var bone=movement.animator.GetBoneTransform(bones[i]);if(!bone)continue;
            Quaternion current=bone.localRotation;
            if(boneShaken[i] && Quaternion.Angle(current,boneApplied[i])<.05f)current=boneBase[i];
            if((shake<=0f && surprise<=0f) || movement.IsDead){if(boneShaken[i])bone.localRotation=current;boneShaken[i]=false;continue;}
            boneBase[i]=current;
            // Look around in place while the chamber shakes. Rotate around
            // world-up converted into this particular rig's bone space.
            Vector3 direction=(surprise>0f?SymbolSource+Vector3.up*1.8f:CollapseLookTarget(revealTime))-bone.position;
            Vector3 flat=Vector3.ProjectOnPlane(direction,movement.transform.up);
            float angle=flat.sqrMagnitude>.001f?Vector3.SignedAngle(movement.transform.forward,flat,movement.transform.up):0f;
            float look=Mathf.Clamp(angle,-60f,60f)*Mathf.Max(shake,surprise)*(i==0?.15f:.50f);
            Vector3 localUp=bone.InverseTransformDirection(Vector3.up);
            boneApplied[i]=current*Quaternion.AngleAxis(look,localUp)*Quaternion.Euler((i==0?6f:0f)*shake+Mathf.Sin(revealTime*16f+i)*shake*1.2f-(i==1?7f:3f)*surprise,0f,Mathf.Sin(revealTime*18f+i)*shake*1.8f);
            bone.localRotation=boneApplied[i];boneShaken[i]=true;
        }
        // Keep the authored idle arms: the procedural hand-to-head IK put
        // both gloves through the face and could twist the scaled avatar rig.
    }

    void UpdateKeyLight()
    {
        bool visible=!Recorded && point && ((!symbolInteraction && firstRevealStarted && !SymbolCollected && pickupSymbol && pickupSymbol.gameObject.activeInHierarchy) || (rewardExposed && fragmentVisual && fragmentVisual.gameObject.activeInHierarchy));
        if(!visible){HideKeyLight();return;}
        if(!keyEffectsUpgraded)
        {
            keyEffectsUpgraded=true;
            if(keyLightRoot && !keyLightRoot.GetComponentInChildren<ParticleSystem>())HideKeyLight();
        }
        if(!keyLightRoot)CreateKeyLight();
        if(!keyLightRoot)return;
        Vector3 target=point.FocusPosition;
        keyLightRoot.transform.position=target;
        // Ease in alongside the rising relic; keep the glow until it is taken.
        float fade=(RevealFinished || firstRevealFinished && !SymbolCollected)?1f:
            SymbolPlaced?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.4f,4f,rewardRiseTime)):
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.5f,2.8f,rewardRiseTime));
        float pulse=.95f+.05f*Mathf.Sin(Time.time*1.6f);
        if(keySpotlight)keySpotlight.intensity=(SymbolPlaced?5.8f:3.2f)*fade*pulse;
        if(keyFillLight){keyFillLight.range=SymbolPlaced?5.5f:2.2f;keyFillLight.intensity=(SymbolPlaced?2.8f:1.3f)*fade*pulse;}
        if(keyBeamMaterial)
        {
            var colour=new Color(1f,.68f,.28f,fade*pulse);
            if(keyBeamMaterial.HasProperty("_BaseColor"))keyBeamMaterial.SetColor("_BaseColor",colour);
            if(keyBeamMaterial.HasProperty("_Color"))keyBeamMaterial.SetColor("_Color",colour);
        }
    }

    void HideKeyLight()
    {
        if(keyLightRoot)Destroy(keyLightRoot);
        keyLightRoot=null;keySpotlight=null;keyFillLight=null;
        if(keyBeamMaterial)Destroy(keyBeamMaterial);if(keyBeamTexture)Destroy(keyBeamTexture);if(keyBeamMesh)Destroy(keyBeamMesh);
        if(keySparkMaterial)Destroy(keySparkMaterial);
        if(keySparkTexture)Destroy(keySparkTexture);
        keyBeamMaterial=null;keyBeamTexture=null;keyBeamMesh=null;keySparkMaterial=null;keySparkTexture=null;
    }

    void CreateSymbolAndWallSocket()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!shader || !point)return;
        symbolGold=new Material(shader){name="Aged gold sun symbol",color=new Color(.72f,.48f,.17f)};
        if(symbolGold.HasProperty("_Metallic"))symbolGold.SetFloat("_Metallic",.5f);
        if(symbolGold.HasProperty("_Smoothness"))symbolGold.SetFloat("_Smoothness",.28f);
        symbolDark=new Material(shader){name="Recessed dark stone symbol",color=new Color(.13f,.105f,.075f)};
        // The original Chola clue returns from the central mechanism first.
        var pickup=Instantiate(fragmentVisual.gameObject,point.transform,false);
        pickup.name="Original Chola clue from central mechanism";
        pickupSymbol=pickup.transform;
        // The pickup keeps its original size; the wall piece is sized
        // separately to match the full infinity carved into the socket.
        pickupSymbol.localScale=Vector3.one*1.5f;
        var clueArtifact=pickupSymbol.Find("Gold tiger and serpent relic");
        if(clueArtifact){
            clueArtifact.localScale*=.42f/.68f;
            clueArtifact.localPosition=new Vector3(.38f,.40f,.02f);
            clueArtifact.gameObject.SetActive(true);
        }
        pickupSymbol.localPosition=Vector3.zero;pickupSymbol.localRotation=Quaternion.Euler(0f,90f,0f);
        var firstFrame=pickupSymbol.Find("First half of infinity key");
        if(firstFrame)firstFrame.gameObject.SetActive(false);
        CenterGeometryOnPivot(pickupSymbol,clueArtifact);
        pickup.SetActive(false);
        // The reward is the complete first lobe with its Chola relief; it is
        // kept separate from the small clue which was copied above.
        var rewardRelief=fragmentVisual.Find("Gold tiger and serpent relic");
        // The loose clue retains its carving. The larger infinity fragment is
        // the bare carved stone-and-gold band shown in the reference.
        if(rewardRelief)rewardRelief.gameObject.SetActive(false);
        var socket=new GameObject("Matching sun recess on chamber wall").transform;
        wallSocketRoot=socket;
        var chamber=FindFirstObjectByType<AadthiClueChamberDoor>();
        if(chamber)socket.SetParent(chamber.transform,false);
        socket.position=WallSocketPosition;socket.rotation=Quaternion.Euler(0,-90f,0);
        MakeSunDisc(socket,.52f,false);
        CreateInfinityGuide(socket);
        wallSymbol=new GameObject("Sun symbol fitted in wall").transform;
        wallSymbol.SetParent(socket,false);wallSymbol.localPosition=Vector3.forward*.055f;
        var inserted=Instantiate(pickupSymbol.gameObject,wallSymbol,false);
        inserted.name="Original clue fitted into matching wall recess";
        inserted.transform.localPosition=new Vector3(0f,-.22f,0f);
        inserted.transform.localRotation=Quaternion.identity;
        inserted.transform.localScale=Vector3.one*.65f;
        inserted.SetActive(true);
        wallSymbol.gameObject.SetActive(false);
        AlignWallClue();
    }
    void CreateInfinityGuide(Transform socket)
    {
        if(!runeMaterial)return;
        var guide=new GameObject("Faint carved complete infinity outline").AddComponent<LineRenderer>();
        guide.transform.SetParent(socket,false);guide.useWorldSpace=false;guide.loop=true;
        guide.positionCount=120;guide.startWidth=guide.endWidth=.018f;guide.sharedMaterial=runeMaterial;
        guide.startColor=guide.endColor=new Color(.76f,.43f,.14f,.55f);
        for(int i=0;i<guide.positionCount;i++){
            float t=i*Mathf.PI*2f/guide.positionCount;
            guide.SetPosition(i,new Vector3(1.12f*Mathf.Sin(t),.53f*Mathf.Sin(2f*t),.035f));
        }
    }
    void MakeSunDisc(Transform parent,float radius,bool filled)
    {
        var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disc.name=filled?"Ancient sun medallion":"Empty circular sun socket";
        disc.transform.SetParent(parent,false);disc.transform.localRotation=Quaternion.Euler(90,0,0);
        disc.transform.localScale=new Vector3(radius*2f,.025f,radius*2f);
        disc.GetComponent<Renderer>().sharedMaterial=filled?symbolGold:symbolDark;
        var collider=disc.GetComponent<Collider>();if(collider){collider.enabled=false;Destroy(collider);}
        var lineShader=Shader.Find("Sprites/Default");if(!lineShader)return;
        var lineMaterial=new Material(lineShader){name="Sun socket inscription",color=new Color(.95f,.67f,.27f)};
        // Lines share one owned material and are restored with the clue object.
        if(!runeMaterial)runeMaterial=lineMaterial;else Destroy(lineMaterial);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4f;Vector3 d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            var mark=new GameObject("Matching engraved sun ray").AddComponent<LineRenderer>();
            mark.transform.SetParent(parent,false);mark.useWorldSpace=false;mark.positionCount=2;
            mark.startWidth=mark.endWidth=radius*.065f;mark.sharedMaterial=runeMaterial;
            mark.startColor=mark.endColor=new Color(1f,.68f,.24f,1f);
            mark.SetPosition(0,d*(radius*.56f)+Vector3.forward*.03f);
            mark.SetPosition(1,d*(radius*.88f)+Vector3.forward*.03f);
        }
        var ring=new GameObject("Matching engraved sun circle").AddComponent<LineRenderer>();
        ring.transform.SetParent(parent,false);ring.useWorldSpace=false;ring.loop=true;ring.positionCount=24;
        ring.startWidth=ring.endWidth=radius*.055f;ring.sharedMaterial=runeMaterial;
        ring.startColor=ring.endColor=new Color(1f,.68f,.24f,1f);
        for(int i=0;i<24;i++){float a=i*Mathf.PI*2f/24f;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius*.44f,Mathf.Sin(a)*radius*.44f,.03f));}
    }

    void CreateKeyLight()
    {
        keyLightRoot=new GameObject("Golden light focused on relic");
        keyLightRoot.transform.SetParent(transform,true);
        keyLightRoot.transform.position=point.FocusPosition;
        Vector3 front=fragmentVisual ? -fragmentVisual.forward : Vector3.left;
        var spot=new GameObject("Golden overhead spotlight");spot.transform.SetParent(keyLightRoot.transform,false);
        spot.transform.position=point.FocusPosition+Vector3.up*3.6f+front*1.15f;
        spot.transform.rotation=Quaternion.LookRotation(point.FocusPosition-spot.transform.position,Vector3.up);
        keySpotlight=spot.AddComponent<Light>();keySpotlight.type=LightType.Spot;
        keySpotlight.color=new Color(1f,.69f,.32f);keySpotlight.range=6f;keySpotlight.spotAngle=32f;
        keySpotlight.shadows=LightShadows.None;keySpotlight.intensity=0f;
        var fill=new GameObject("Warm relic detail light");fill.transform.SetParent(keyLightRoot.transform,false);
        fill.transform.position=point.FocusPosition+front*.65f+Vector3.up*.15f;
        keyFillLight=fill.AddComponent<Light>();keyFillLight.type=LightType.Point;
        keyFillLight.color=new Color(1f,.68f,.32f);keyFillLight.range=2.2f;keyFillLight.intensity=0f;
        keyFillLight.shadows=LightShadows.None;

        var shader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
        if(!shader)return;
        keyBeamMaterial=new Material(shader){name="Soft golden relic light shafts"};
        keyBeamTexture=new Texture2D(32,64,TextureFormat.RGBA32,false){name="Soft key light gradient",wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[32*64];
        for(int y=0;y<64;y++)for(int x=0;x<32;x++)
        {
            float across=Mathf.Abs((x+0.5f)/16f-1f),vertical=(y+.5f)/64f;
            float edge=Mathf.Pow(Mathf.Clamp01(1f-across),1.7f);
            float ends=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.13f,vertical))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.78f,1f,vertical)));
            pixels[y*32+x]=new Color(1f,.72f,.3f,.23f*edge*ends);
        }
        keyBeamTexture.SetPixels(pixels);keyBeamTexture.Apply();
        if(keyBeamMaterial.HasProperty("_BaseMap"))keyBeamMaterial.SetTexture("_BaseMap",keyBeamTexture);
        if(keyBeamMaterial.HasProperty("_MainTex"))keyBeamMaterial.SetTexture("_MainTex",keyBeamTexture);
        if(keyBeamMaterial.HasProperty("_Surface"))keyBeamMaterial.SetFloat("_Surface",1f);
        if(keyBeamMaterial.HasProperty("_SrcBlend"))keyBeamMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if(keyBeamMaterial.HasProperty("_DstBlend"))keyBeamMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);
        if(keyBeamMaterial.HasProperty("_ZWrite"))keyBeamMaterial.SetFloat("_ZWrite",0f);
        if(keyBeamMaterial.HasProperty("_Cull"))keyBeamMaterial.SetFloat("_Cull",0f);
        keyBeamMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        keyBeamMaterial.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        keyBeamMesh=new Mesh{name="Tapered golden light shaft"};
        keyBeamMesh.vertices=new[]{new Vector3(-.22f,-.35f,0f),new Vector3(.22f,-.35f,0f),new Vector3(-.75f,4f,0f),new Vector3(.75f,4f,0f)};
        keyBeamMesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};
        keyBeamMesh.triangles=new[]{0,2,1,1,2,3};keyBeamMesh.RecalculateBounds();
        for(int i=0;i<3;i++)
        {
            var beam=new GameObject("Golden light ray "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));
            beam.transform.SetParent(keyLightRoot.transform,false);beam.transform.localRotation=Quaternion.Euler(0f,i*60f,0f);
            beam.GetComponent<MeshFilter>().sharedMesh=keyBeamMesh;
            var renderer=beam.GetComponent<MeshRenderer>();renderer.sharedMaterial=keyBeamMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        var particleShader=Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if(particleShader)
        {
            var dust=new GameObject("Golden motes around the key");dust.SetActive(false);
            dust.transform.SetParent(keyLightRoot.transform,false);dust.transform.localPosition=Vector3.down*.32f;
            var particles=dust.AddComponent<ParticleSystem>();var main=particles.main;
            main.playOnAwake=false;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.4f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.15f,.45f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.055f);
            main.startColor=new Color(1f,.72f,.25f,.65f);main.maxParticles=32;main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=particles.emission;emission.rateOverTime=12f;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=12f;shape.radius=.30f;
            dust.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
            keySparkMaterial=new Material(particleShader){name="Golden key motes"};
            keySparkTexture=new Texture2D(16,16,TextureFormat.RGBA32,false){name="Soft golden mote",wrapMode=TextureWrapMode.Clamp};
            var dots=new Color[16*16];for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {float dx=(x-7.5f)/7.5f,dy=(y-7.5f)/7.5f;float alpha=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.7f);dots[y*16+x]=new Color(1f,1f,1f,alpha);}
            keySparkTexture.SetPixels(dots);keySparkTexture.Apply();
            if(keySparkMaterial.HasProperty("_BaseMap"))keySparkMaterial.SetTexture("_BaseMap",keySparkTexture);
            if(keySparkMaterial.HasProperty("_MainTex"))keySparkMaterial.SetTexture("_MainTex",keySparkTexture);
            if(keySparkMaterial.HasProperty("_Surface"))keySparkMaterial.SetFloat("_Surface",1f);
            if(keySparkMaterial.HasProperty("_SrcBlend"))keySparkMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if(keySparkMaterial.HasProperty("_DstBlend"))keySparkMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);
            if(keySparkMaterial.HasProperty("_ZWrite"))keySparkMaterial.SetFloat("_ZWrite",0f);
            keySparkMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");keySparkMaterial.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=keySparkMaterial;
            dust.SetActive(true);particles.Play();
        }
    }

    void CreateFragment()
    {
        var model=Resources.Load<GameObject>("CholaCentralRelic/CholaCentralRelic");
        var texture=Resources.Load<Texture2D>("CholaCentralRelic/relic_front");
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!model || !texture || !shader){CreateLegacyFragment();return;}
        var go=new GameObject("Tiger and serpent central relic fragment");
        fragmentVisual=go.transform;fragmentVisual.SetParent(point.transform,false);
        fragmentVisual.localPosition=Vector3.zero;fragmentVisual.localRotation=Quaternion.Euler(0f,90f,0f);SetRewardWorldScale();
        fragmentMaterial=new Material(shader){name="Ancient Chola gold relief",color=Color.white};
        if(fragmentMaterial.HasProperty("_BaseMap"))fragmentMaterial.SetTexture("_BaseMap",texture);
        if(fragmentMaterial.HasProperty("_MainTex"))fragmentMaterial.SetTexture("_MainTex",texture);
        if(fragmentMaterial.HasProperty("_Metallic"))fragmentMaterial.SetFloat("_Metallic",.28f);
        if(fragmentMaterial.HasProperty("_Smoothness"))fragmentMaterial.SetFloat("_Smoothness",.35f);
        if(fragmentMaterial.HasProperty("_EmissionColor")){
            fragmentMaterial.EnableKeyword("_EMISSION");
            fragmentMaterial.SetColor("_EmissionColor",new Color(.18f,.10f,.04f));
            if(fragmentMaterial.HasProperty("_EmissionMap"))fragmentMaterial.SetTexture("_EmissionMap",texture);
        }
        var artifact=Instantiate(model,fragmentVisual,false);
        artifact.name="Gold tiger and serpent relic";
        artifact.SetActive(false);
        artifact.transform.localScale*=.68f;
        artifact.transform.localPosition=new Vector3(0f,.21f,.02f);
        foreach(var renderer in artifact.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=fragmentMaterial;
        foreach(var col in artifact.GetComponentsInChildren<Collider>(true))col.enabled=false;
        CreateInfinityHalf();
        var focus=new GameObject("Fragment interaction focus").transform;
        focus.SetParent(fragmentVisual,false);focus.localPosition=Vector3.up*.70f;point.focus=focus;
    }
    void SetRewardWorldScale()
    {
        if(!fragmentVisual || !point)return;
        float parentScale=Mathf.Abs(point.transform.lossyScale.x);
        fragmentVisual.localScale=Vector3.one*(RewardVisualScale/(parentScale>.001f?parentScale:1f));
    }
    void CreateInfinityHalf()
    {
        // Only the left bend and its short rising end are the first piece.
        // The rest of the infinity shape belongs to later pieces.
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!shader || !fragmentVisual)return;
        infinityMaterial=new Material(shader){name="Weathered warm carved stone",color=new Color(.72f,.59f,.43f)};
        var rock=Resources.Load<Texture2D>("CaveDanger/rock_06");
        if(rock && infinityMaterial.HasProperty("_BaseMap"))infinityMaterial.SetTexture("_BaseMap",rock);
        if(rock && infinityMaterial.HasProperty("_MainTex"))infinityMaterial.SetTexture("_MainTex",rock);
        if(infinityMaterial.HasProperty("_Metallic"))infinityMaterial.SetFloat("_Metallic",.08f);
        if(infinityMaterial.HasProperty("_Smoothness"))infinityMaterial.SetFloat("_Smoothness",.18f);
        infinityTrimMaterial=new Material(shader){name="Worn bright gold edges on stone",color=new Color(.97f,.57f,.13f)};
        if(infinityTrimMaterial.HasProperty("_Metallic"))infinityTrimMaterial.SetFloat("_Metallic",.78f);
        if(infinityTrimMaterial.HasProperty("_Smoothness"))infinityTrimMaterial.SetFloat("_Smoothness",.43f);
        if(infinityTrimMaterial.HasProperty("_EmissionColor")){infinityTrimMaterial.EnableKeyword("_EMISSION");infinityTrimMaterial.SetColor("_EmissionColor",new Color(.75f,.23f,.025f));}
        var crackShader=Shader.Find("Sprites/Default") ?? shader;
        infinityCrackMaterial=new Material(crackShader){name="Golden light inside ancient cracks",color=new Color(1f,.48f,.06f,1f)};
        const int steps=72,sides=8;var vertices=new Vector3[(steps+1)*sides];var uv=new Vector2[(steps+1)*sides];var triangles=new int[steps*sides*6];
        Vector2[] bevel={new Vector2(-.16f,-.055f),new Vector2(-.13f,-.085f),new Vector2(.13f,-.085f),new Vector2(.16f,-.055f),new Vector2(.16f,.055f),new Vector2(.13f,.085f),new Vector2(-.13f,.085f),new Vector2(-.16f,.055f)};
        for(int i=0;i<=steps;i++)
        {
            float t=Mathf.Lerp(-Mathf.PI*.5f+.025f,.14f,i/(float)steps);
            var centre=new Vector3(1.12f*Mathf.Sin(t),.70f+.53f*Mathf.Sin(2f*t),0f);
            var tangent=new Vector3(1.12f*Mathf.Cos(t),1.06f*Mathf.Cos(2f*t),0f).normalized;
            var normal=new Vector3(-tangent.y,tangent.x,0f);
            for(int j=0;j<sides;j++)
            {
                vertices[i*sides+j]=centre+normal*bevel[j].x+Vector3.forward*bevel[j].y;
                uv[i*sides+j]=new Vector2(i/(float)steps*2.2f,(j==2||j==3||j==4||j==5)?1f:0f);
                if(i==steps)continue;
                int next=(j+1)%sides,k=(i*sides+j)*6;
                triangles[k]=i*sides+j;triangles[k+1]=(i+1)*sides+j;triangles[k+2]=i*sides+next;
                triangles[k+3]=i*sides+next;triangles[k+4]=(i+1)*sides+j;triangles[k+5]=(i+1)*sides+next;
            }
        }
        infinityMesh=new Mesh{name="Left infinity curve carved stone"};infinityMesh.vertices=vertices;infinityMesh.uv=uv;infinityMesh.triangles=triangles;infinityMesh.RecalculateNormals();infinityMesh.RecalculateBounds();
        var frame=new GameObject("First half of infinity key",typeof(MeshFilter),typeof(MeshRenderer));frame.transform.SetParent(fragmentVisual,false);
        frame.GetComponent<MeshFilter>().sharedMesh=infinityMesh;frame.GetComponent<MeshRenderer>().sharedMaterial=infinityMaterial;
        // Fine parallel borders and short incised marks make the quarter feel
        // like a carved relic instead of a smooth bent tube.
        for(int edge=-1;edge<=1;edge+=2){
            var trim=new GameObject("Raised gold edge").AddComponent<LineRenderer>();
            trim.transform.SetParent(frame.transform,false);trim.useWorldSpace=false;trim.positionCount=steps+1;
            trim.startWidth=trim.endWidth=.022f;trim.sharedMaterial=infinityTrimMaterial;
            for(int i=0;i<=steps;i++){
                float t=Mathf.Lerp(-Mathf.PI*.5f+.025f,.14f,i/(float)steps);
                var c=new Vector3(1.12f*Mathf.Sin(t),.70f+.53f*Mathf.Sin(2f*t),-.088f);
                var d=new Vector3(1.12f*Mathf.Cos(t),1.06f*Mathf.Cos(2f*t),0).normalized;
                trim.SetPosition(i,c+new Vector3(-d.y,d.x,0)*(.132f*edge));
            }
        }
        for(int i=1;i<8;i++){
            float t=Mathf.Lerp(-Mathf.PI*.5f+.10f,.06f,i/8f);
            var c=new Vector3(1.12f*Mathf.Sin(t),.70f+.53f*Mathf.Sin(2f*t),-.091f);
            var d=new Vector3(1.12f*Mathf.Cos(t),1.06f*Mathf.Cos(2f*t),0).normalized;
            var normal=new Vector3(-d.y,d.x,0);
            var mark=new GameObject("Ancient engraved notch").AddComponent<LineRenderer>();
            mark.transform.SetParent(frame.transform,false);mark.useWorldSpace=false;mark.positionCount=7;
            mark.startWidth=mark.endWidth=.012f;mark.sharedMaterial=infinityTrimMaterial;
            mark.SetPosition(0,c-normal*.090f-d*.047f);mark.SetPosition(1,c+normal*.085f-d*.047f);
            mark.SetPosition(2,c+normal*.085f+d*.045f);mark.SetPosition(3,c-normal*.055f+d*.045f);
            mark.SetPosition(4,c-normal*.055f-d*.012f);mark.SetPosition(5,c+normal*.042f-d*.012f);mark.SetPosition(6,c+normal*.042f+d*.018f);
        }
        for(int i=0;i<3;i++){
            float t=Mathf.Lerp(-Mathf.PI*.5f+.17f,.02f,(i+.55f)/3f);
            var c=new Vector3(1.12f*Mathf.Sin(t),.70f+.53f*Mathf.Sin(2f*t),-.093f);
            var d=new Vector3(1.12f*Mathf.Cos(t),1.06f*Mathf.Cos(2f*t),0).normalized;
            var n=new Vector3(-d.y,d.x,0);
            var crack=new GameObject("Glowing fracture in the stone").AddComponent<LineRenderer>();
            crack.transform.SetParent(frame.transform,false);crack.useWorldSpace=false;crack.positionCount=6;
            crack.startWidth=.015f;crack.endWidth=.008f;crack.sharedMaterial=infinityCrackMaterial;
            crack.startColor=crack.endColor=new Color(1f,.53f,.10f,1f);
            crack.SetPosition(0,c-n*.15f-d*.015f);crack.SetPosition(1,c-n*.095f+d*.006f);
            crack.SetPosition(2,c-n*.04f-d*.02f);crack.SetPosition(3,c+n*.018f+d*.017f);
            crack.SetPosition(4,c+n*.075f-d*.008f);crack.SetPosition(5,c+n*.15f+d*.02f);
        }
        CenterGeometryOnPivot(fragmentVisual,frame.transform);
    }
    void CreateLegacyFragment()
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
    void OnDisable()
    {
        EndRewardCinematic();
        if(collapseCameraActive){EndCollapseCamera();ReleaseControls();}
        if(symbolInteraction){
            StopAllCoroutines();symbolInteraction=false;symbolReachWeight=0f;transferringSymbol=false;placingSymbol=false;
            if(!SymbolPlaced && wallSymbol)wallSymbol.gameObject.SetActive(false);
            if(SymbolCollected && !SymbolPlaced && movement && !movement.IsDead)AttachSymbolToHand();
            else if(pickupSymbol && !SymbolPlaced)pickupSymbol.SetParent(point?point.transform:transform,true);
            ReleaseControls();
        }
    }
    void OnDestroy()
    {
        EndRewardCinematic();
        EndCollapseCamera();
        ReleaseControls();
        if(pickupSymbol && (transferringSymbol || (movement && pickupSymbol.IsChildOf(movement.transform))))Destroy(pickupSymbol.gameObject);
        foreach(var r in hiddenArchitecture)if(r)r.enabled=true;
        foreach(var c in hiddenColliders)if(c)c.enabled=true;
        if(fragmentMesh)Destroy(fragmentMesh);if(infinityMesh)Destroy(infinityMesh);if(infinityMaterial)Destroy(infinityMaterial);if(infinityTrimMaterial)Destroy(infinityTrimMaterial);if(infinityCrackMaterial)Destroy(infinityCrackMaterial);
        if(fragmentMaterial)Destroy(fragmentMaterial);if(runeMaterial)Destroy(runeMaterial);
        if(symbolGold)Destroy(symbolGold);if(symbolDark)Destroy(symbolDark);
        if(wallSocketRoot)Destroy(wallSocketRoot.gameObject);
        HideKeyLight();
        if(revealEffects)Destroy(revealEffects);if(rayMaterial)Destroy(rayMaterial);if(quakeSound)Destroy(quakeSound);
    }
}


