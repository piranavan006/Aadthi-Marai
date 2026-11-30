using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;

[DefaultExecutionOrder(300)]
public sealed class AadthiGameSettings : MonoBehaviour
{
    static string restartScenePath, restartPlayerId;
    static readonly Color Background = new Color(.055f,.085f,.071f,.98f);
    static readonly Color Accent = new Color(.70f,.68f,.42f,1f);
    static readonly Color TextColor = new Color(.96f,.93f,.79f,1f);
    AadthiHeroMovement hero;
    AadthiFollowCamera follow;
    AadthiMapController map;
    GameObject canvasObject, menu, confirm, gearObject, restartNotice, controlsPanel;
    UnityEngine.UI.ScrollRect controlsScroll;
    TMPro.TMP_Text stopLabel, volumeValue, musicValue;
    UnityEngine.UI.Slider volumeSlider, musicSlider;
    public static bool MenuVisible { get; private set; }
    UnityEngine.UI.Button closeButton;
    bool isOpen, isPaused, isRestarting, hadMovementBlock, hadCameraBlock, mapWasEnabled, cursorWasLocked, previousAudioPause;
    float previousTimeScale = 1f;
    Sprite gearSprite;
    public bool IsOpen => isOpen;
    public bool IsPaused => isPaused;
    public bool ConfirmingExit => confirm && confirm.activeSelf;

    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        follow=FindAnyObjectByType<AadthiFollowCamera>();
        map=FindAnyObjectByType<AadthiMapController>();
        if (!EventSystem.current)
        {
            var es=new GameObject("Settings Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform,false);
        }
        AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("AM.Royal.Master",.8f));
        BuildUi();
    }
    void Update()
    {
        if (!gearObject || isRestarting) return;
        bool canShow=!map || !map.IsOpen;
        if (gearObject.activeSelf!=canShow) gearObject.SetActive(canShow);
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && canShow)
        {
            if (controlsPanel && controlsPanel.activeSelf) CloseControls();
            else if (ConfirmingExit) CancelExit();
            else if (isOpen) CloseMenu();
            else OpenMenu();
        }
    }
    public void OpenMenu()
    {
        if (isRestarting || isOpen || (map && map.IsOpen) || (hero && (hero.IsDead || hero.UiInputBlocked))) return;
        isOpen=true; MenuVisible=true;
        hadMovementBlock=hero && hero.UiInputBlocked;
        hadCameraBlock=follow && follow.UiInputBlocked;
        cursorWasLocked=Cursor.lockState==CursorLockMode.Locked;
        if (hero) hero.UiInputBlocked=true;
        if (follow) follow.UiInputBlocked=true;
        mapWasEnabled=map && map.enabled;
        if (mapWasEnabled) map.enabled=false;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        menu.SetActive(true);
    }
    public void CloseMenu()
    {
        if (!isOpen) return;
        if (isPaused) Resume();
        if (controlsPanel) controlsPanel.SetActive(false);
        confirm.SetActive(false); menu.SetActive(false); isOpen=false; MenuVisible=false;
        PlayerPrefs.Save();
        if (hero) hero.UiInputBlocked=hadMovementBlock;
        if (follow) follow.UiInputBlocked=hadCameraBlock;
        if (map && mapWasEnabled) map.enabled=true;
        if (cursorWasLocked && follow) follow.CaptureCursor();
        else { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }
    public void ToggleStop()
    {
        if (isPaused) { Resume(); return; }
        previousTimeScale=Time.timeScale;
        previousAudioPause=AudioListener.pause;
        Time.timeScale=0f; AudioListener.pause=true; isPaused=true;
        stopLabel.text="START";
    }
    void Resume()
    {
        if (!isPaused) return;
        Time.timeScale=previousTimeScale; AudioListener.pause=previousAudioPause; isPaused=false;
        if (stopLabel) stopLabel.text="STOP";
    }
    public void RestartGame()
    {
        if (isRestarting) return;
        var scene=SceneManager.GetActiveScene();
        int index=SceneUtility.GetBuildIndexByScenePath(scene.path);
#if !UNITY_EDITOR
        if (index < 0) { Debug.LogError("Cannot restart: gameplay scene is not included in the build settings."); return; }
#endif
        // Release the menu's input and cursor locks before the large scene reload begins.
        CloseMenu();
        isRestarting=true;
        if (gearObject) gearObject.SetActive(false);
        if (restartNotice) restartNotice.SetActive(true);
        restartScenePath=scene.path;
        restartPlayerId=PlayerPrefs.GetString("AM.Royal.PlayerId","");
        SceneManager.sceneLoaded-=CompleteFreshRestart;
        SceneManager.sceneLoaded+=CompleteFreshRestart;
        try
        {
            if(index>=0)
            {
                var load=SceneManager.LoadSceneAsync(index,LoadSceneMode.Single);
                if(load==null) throw new System.InvalidOperationException("Scene reload did not start.");
            }
#if UNITY_EDITOR
            else
            {
                var loaded=UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,new LoadSceneParameters(LoadSceneMode.Single));
                if(!loaded.IsValid()) throw new System.InvalidOperationException("Scene reload did not start.");
            }
#endif
        }
        catch(System.Exception e)
        {
            SceneManager.sceneLoaded-=CompleteFreshRestart;
            restartScenePath=restartPlayerId=null;
            isRestarting=false;
            if (gearObject) gearObject.SetActive(true);
            if (restartNotice) restartNotice.SetActive(false);
            Debug.LogError("Cannot restart adventure: "+e.Message);
        }
    }
    static void CompleteFreshRestart(Scene scene, LoadSceneMode mode)
    {
        if (scene.path!=restartScenePath) return;
        SceneManager.sceneLoaded-=CompleteFreshRestart;
        TempleGuardianMission.ResetAdventureProgress();
        AadthiMarai.Royal.RoyalAdventureSession.TakePendingLaunch();
        if(!string.IsNullOrEmpty(restartPlayerId))
            AadthiMarai.Royal.RoyalAdventureSaveStore.Clear(restartPlayerId);
        restartScenePath=restartPlayerId=null;
    }
    public void AskExit() { if(confirm) confirm.SetActive(true); }
    public void CancelExit() { if(confirm) confirm.SetActive(false); }
    public void OpenControls()
    {
        if (!isOpen || !controlsPanel) return;
        controlsPanel.SetActive(true);
        if (controlsScroll) { Canvas.ForceUpdateCanvases(); controlsScroll.verticalNormalizedPosition=1f; }
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }
    public void CloseControls() { if (controlsPanel) controlsPanel.SetActive(false); }
    public void ConfirmExit()
    {
        if(isPaused) Resume();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy()
    {
        MenuVisible=false;
        if(isPaused) { Time.timeScale=previousTimeScale; AudioListener.pause=previousAudioPause; }
        if (gearSprite) { var tex=gearSprite.texture; Destroy(gearSprite); if(tex) Destroy(tex); }
    }
    void BuildUi()
    {
        canvasObject=new GameObject("Game Settings Canvas",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
        canvasObject.transform.SetParent(transform,false);
        var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=250;
        var scaler=canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
        var root=canvasObject.transform;
        var gear=CreateButton(root,"SettingsButton","",new Vector2(1,1),new Vector2(-46,-46),new Vector2(62,62),OpenMenu);
        gearObject=gear.gameObject;
        gearSprite=MakeGear();
        var icon=Panel(gear.transform,"SettingsIcon",Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(32,32));
        icon.GetComponent<UnityEngine.UI.Image>().sprite=gearSprite;
        var menuRect=Panel(root,"SettingsPanel",Background,new Vector2(1,1),new Vector2(-16,-88),new Vector2(314,550));
        menu=menuRect.gameObject;
        Panel(menuRect,"GoldRule",Accent,new Vector2(.5f,1),new Vector2(0,-2),new Vector2(314,3));
        Label(menuRect,"Heading","GAME SETTINGS",new Vector2(.5f,1),new Vector2(-20,-35),new Vector2(225,32),22,TextAlignmentOptions.MidlineLeft);
        closeButton=CreateButton(menuRect,"CloseButton","×",new Vector2(1,1),new Vector2(-19,-33),new Vector2(40,40),CloseMenu);
        Label(menuRect,"VolumeTitle","ALL SOUND",new Vector2(.5f,1),new Vector2(-58,-85),new Vector2(165,24),16,TextAlignmentOptions.MidlineLeft);
        volumeValue=Label(menuRect,"VolumeValue","",new Vector2(.5f,1),new Vector2(108,-85),new Vector2(58,24),16,TextAlignmentOptions.Right);
        volumeSlider=CreateVolumeSlider(menuRect,"SoundVolumeSlider",-119);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume); UpdateVolumeLabel(AudioListener.volume);
        volumeSlider.onValueChanged.AddListener(SetVolume);
        Label(menuRect,"MusicTitle","MUSIC",new Vector2(.5f,1),new Vector2(-58,-145),new Vector2(165,24),16,TextAlignmentOptions.MidlineLeft);
        musicValue=Label(menuRect,"MusicValue","",new Vector2(.5f,1),new Vector2(108,-145),new Vector2(58,24),16,TextAlignmentOptions.Right);
        musicSlider=CreateVolumeSlider(menuRect,"MusicVolumeSlider",-179);
        float savedMusic=Mathf.Clamp01(PlayerPrefs.GetFloat("AM.Royal.Music",.65f));musicSlider.SetValueWithoutNotify(savedMusic);UpdateMusicLabel(savedMusic);
        musicSlider.onValueChanged.AddListener(SetMusic);
        var stop=CreateButton(menuRect,"StopButton","STOP",new Vector2(.5f,1),new Vector2(0,-237),new Vector2(264,50),ToggleStop);
        stopLabel=stop.GetComponentInChildren<TMP_Text>();
        CreateButton(menuRect,"RestartButton","RESTART",new Vector2(.5f,1),new Vector2(0,-302),new Vector2(264,50),RestartGame);
        CreateButton(menuRect,"ControlsButton","CONTROLS",new Vector2(.5f,1),new Vector2(0,-367),new Vector2(264,50),OpenControls);
        CreateButton(menuRect,"ExitButton","EXIT",new Vector2(.5f,1),new Vector2(0,-432),new Vector2(264,50),AskExit);
        Label(menuRect,"Help","ESC  ·  CLOSE MENU",new Vector2(.5f,0),new Vector2(0,22),new Vector2(250,20),14,TextAlignmentOptions.Center);
        menu.SetActive(false);
        BuildControls(root);
        var overlay=Panel(root,"ExitConfirmation",new Color(0,0,0,.72f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        overlay.anchorMin=Vector2.zero; overlay.anchorMax=Vector2.one; overlay.offsetMin=Vector2.zero; overlay.offsetMax=Vector2.zero;
        overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget=true; confirm=overlay.gameObject;
        var dialog=Panel(overlay,"Dialog",Background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(510,240));
        Panel(dialog,"GoldRule",Accent,new Vector2(.5f,1),new Vector2(0,-2),new Vector2(510,3));
        Label(dialog,"ExitHeading","EXIT GAME?",new Vector2(.5f,1),new Vector2(0,-42),new Vector2(440,40),27,TextAlignmentOptions.Center);
        Label(dialog,"ExitPrompt","Are you sure you want to quit?",new Vector2(.5f,.5f),new Vector2(0,6),new Vector2(440,40),20,TextAlignmentOptions.Center);
        CreateButton(dialog,"CancelExitButton","NO",new Vector2(.5f,0),new Vector2(-100,50),new Vector2(176,48),CancelExit);
        CreateButton(dialog,"ConfirmExitButton","YES, EXIT",new Vector2(.5f,0),new Vector2(100,50),new Vector2(176,48),ConfirmExit);
        confirm.SetActive(false);
        var loading=Panel(root,"RestartNotice",Background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(400,112));
        restartNotice=loading.gameObject;
        Panel(loading,"GoldRule",Accent,new Vector2(.5f,1),new Vector2(0,-2),new Vector2(400,3));
        Label(loading,"RestartTitle","RESTARTING GAME",new Vector2(.5f,.5f),new Vector2(0,20),new Vector2(360,35),22,TextAlignmentOptions.Center);
        Label(loading,"RestartHint","Loading, please wait...",new Vector2(.5f,.5f),new Vector2(0,-20),new Vector2(360,28),16,TextAlignmentOptions.Center);
        restartNotice.SetActive(false);
    }
    void BuildControls(Transform root)
    {
        var overlay=Panel(root,"ControlsOverlay",new Color(0,0,0,.72f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=Vector2.zero;overlay.offsetMax=Vector2.zero;
        overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;controlsPanel=overlay.gameObject;
        var dialog=Panel(overlay,"ControlsDialog",Background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(820,800));
        Panel(dialog,"GoldRule",Accent,new Vector2(.5f,1),new Vector2(0,-2),new Vector2(820,3));
        int language=AadthiControlsCatalog.Language;
        var heading=Label(dialog,"Heading",language==1?"விளையாட்டு கட்டுப்பாடுகள்":language==2?"ක්‍රීඩා පාලන":"GAME CONTROLS",new Vector2(.5f,1),new Vector2(0,-42),new Vector2(680,42),25,TextAlignmentOptions.Center);
        heading.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        var viewport=Panel(dialog,"ControlsViewport",new Color(.08f,.12f,.10f,1),new Vector2(.5f,.5f),new Vector2(-8,0),new Vector2(744,600));
        viewport.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
        viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        controlsScroll=viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        controlsScroll.viewport=viewport;controlsScroll.horizontal=false;controlsScroll.vertical=true;
        controlsScroll.scrollSensitivity=40;controlsScroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
        var content=new GameObject("ControlsContent",typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport,false);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
        const float rowHeight=54f;content.sizeDelta=new Vector2(0,AadthiControlsCatalog.Entries.Length*rowHeight);content.anchoredPosition=Vector2.zero;
        controlsScroll.content=content;
        for(int i=0;i<AadthiControlsCatalog.Entries.Length;i++)
        {
            var entry=AadthiControlsCatalog.Entries[i];
            var row=Panel(content,"Control "+i,i%2==0?new Color(.14f,.19f,.15f,1):new Color(.10f,.15f,.12f,1),new Vector2(.5f,1),new Vector2(0,-i*rowHeight-rowHeight*.5f),new Vector2(726,50));
            row.pivot=new Vector2(.5f,.5f);
            var key=Label(row,"Key",entry.key,new Vector2(.5f,.5f),new Vector2(-229,0),new Vector2(235,44),18,TextAlignmentOptions.MidlineLeft);
            key.enableAutoSizing=true;key.fontSizeMin=13;key.fontSizeMax=18;
            var action=Label(row,"Action",entry.Description(language),new Vector2(.5f,.5f),new Vector2(125,0),new Vector2(440,46),19,TextAlignmentOptions.MidlineLeft);
            action.enableAutoSizing=true;action.fontSizeMin=13;action.fontSizeMax=19;
            action.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();
        }
        var bar=Panel(dialog,"ControlsScrollbar",new Color(.18f,.22f,.16f),new Vector2(.5f,.5f),new Vector2(376,0),new Vector2(12,600));
        bar.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
        var scrollbar=bar.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
        var handle=Panel(bar,"Handle",Accent,new Vector2(.5f,.5f),Vector2.zero,new Vector2(12,90));
        handle.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;scrollbar.handleRect=handle;scrollbar.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();
        scrollbar.direction=UnityEngine.UI.Scrollbar.Direction.BottomToTop;controlsScroll.verticalScrollbar=scrollbar;
        CreateButton(dialog,"ControlsBack","BACK",new Vector2(.5f,0),new Vector2(0,45),new Vector2(220,48),CloseControls);
        controlsPanel.SetActive(false);
    }
    static RectTransform Panel(Transform parent,string name,Color color,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=anchor; rect.pivot=anchor; rect.anchoredPosition=position; rect.sizeDelta=size;
        var image=go.GetComponent<UnityEngine.UI.Image>(); image.color=color; image.raycastTarget=false; return rect;
    }
    static TMP_Text Label(Transform parent,string name,string text,Vector2 anchor,Vector2 position,Vector2 size,int fontSize,TextAlignmentOptions alignment)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=anchor; rect.pivot=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
        var label=go.GetComponent<TextMeshProUGUI>(); label.text=text; label.fontSize=fontSize; label.fontStyle=FontStyles.Bold; label.color=TextColor; label.alignment=alignment; label.raycastTarget=false; label.textWrappingMode=TextWrappingModes.NoWrap;
        return label;
    }
    static UnityEngine.UI.Button CreateButton(Transform parent,string name,string title,Vector2 anchor,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action)
    {
        var r=Panel(parent,name,new Color(.14f,.19f,.15f,1f),anchor,position,size); r.pivot=new Vector2(.5f,.5f);
        var image=r.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget=true;
        var button=r.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
        var colors=button.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1.35f,1.35f,1.15f,1); colors.pressedColor=new Color(.7f,.72f,.6f,1); colors.selectedColor=colors.highlightedColor; button.colors=colors; button.onClick.AddListener(action);
        if (!string.IsNullOrEmpty(title)) Label(r,"Label",title,new Vector2(.5f,.5f),Vector2.zero,size,20,TextAlignmentOptions.Center);
        return button;
    }
    void SetVolume(float value)
    {
        value=Mathf.Clamp01(value); AudioListener.volume=value;
        PlayerPrefs.SetFloat("AM.Royal.Master",value); UpdateVolumeLabel(value);
    }
    void UpdateVolumeLabel(float value){if(volumeValue)volumeValue.text=Mathf.RoundToInt(value*100f)+"%";}
    void SetMusic(float value)
    {
        value=Mathf.Clamp01(value);PlayerPrefs.SetFloat("AM.Royal.Music",value);UpdateMusicLabel(value);
        var royal=FindAnyObjectByType<AadthiMarai.Royal.RoyalUI>();
        if(royal && royal.musicSource)royal.musicSource.volume=value;
    }
    void UpdateMusicLabel(float value){if(musicValue)musicValue.text=Mathf.RoundToInt(value*100f)+"%";}
    static UnityEngine.UI.Slider CreateVolumeSlider(Transform parent,string name,float y)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Slider));
        var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,1f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(0,y);rect.sizeDelta=new Vector2(264,32);
        var background=Panel(rect,"Track",new Color(.10f,.15f,.11f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(246,10));
        var fillArea=new GameObject("FillArea",typeof(RectTransform)).GetComponent<RectTransform>();fillArea.SetParent(rect,false);fillArea.anchorMin=new Vector2(0,.5f);fillArea.anchorMax=new Vector2(1,.5f);fillArea.offsetMin=new Vector2(9,-5);fillArea.offsetMax=new Vector2(-9,5);
        var fill=Panel(fillArea,"Fill",Accent,new Vector2(0,.5f),Vector2.zero,new Vector2(0,10));
        var handleArea=new GameObject("HandleArea",typeof(RectTransform)).GetComponent<RectTransform>();handleArea.SetParent(rect,false);handleArea.anchorMin=Vector2.zero;handleArea.anchorMax=Vector2.one;handleArea.offsetMin=new Vector2(9,0);handleArea.offsetMax=new Vector2(-9,0);
        var handle=Panel(handleArea,"Handle",TextColor,new Vector2(0,.5f),Vector2.zero,new Vector2(18,-6));handle.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
        var slider=go.GetComponent<UnityEngine.UI.Slider>();slider.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();slider.fillRect=fill;slider.handleRect=handle;slider.minValue=0;slider.maxValue=1;slider.direction=UnityEngine.UI.Slider.Direction.LeftToRight;
        background.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
        return slider;
    }
    static Sprite MakeGear()
    {
        const int n=64; var texture=new Texture2D(n,n,TextureFormat.RGBA32,false); texture.name="Settings gear";
        for(int y=0;y<n;y++) for(int x=0;x<n;x++)
        {
            float dx=x-(n-1)*.5f, dy=y-(n-1)*.5f; float radius=Mathf.Sqrt(dx*dx+dy*dy);
            float angle=Mathf.Atan2(dy,dx); float edge=23f+(Mathf.Cos(angle*8)>0.15f ? 6f : 0f);
            bool fill=radius<edge && radius>8f;
            texture.SetPixel(x,y,fill ? TextColor : Color.clear);
        }
        texture.Apply(); return Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);
    }
}


