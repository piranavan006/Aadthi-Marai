using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AadthiMarai.GuardianAI
{
    [DefaultExecutionOrder(-1000)]
    public sealed class GuardianConversationUI : MonoBehaviour
    {
        public GuardianAnswerService service;
        public Transform guardian;
        public bool laboratory;
        public int laboratoryStage;
        public float interactionRange=3.2f;
        public TMP_FontAsset font;
        public TMP_FontAsset bodyFont;
        [SerializeField] GameObject overlay;
        [SerializeField] RectTransform transcript;
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_InputField question;
        [SerializeField] TMP_Text status,progressLabel,labLabel,prompt;
        [SerializeField] Button send,close;
        [SerializeField] Button previousStage,nextStage;
        [SerializeField] Button[] suggestions;
        readonly Queue<GameObject> turns=new Queue<GameObject>();
        AadthiHeroMovement hero;
        AadthiFollowCamera cameraFollow;
        bool wasBlocked,wasMotionLocked,wasCameraBlocked,wasCursorVisible,wasCursorCaptured,bound;
        CursorLockMode previousCursor;
        float previousTimeScale;
        float nextFind;
        public bool IsOpen => overlay && overlay.activeSelf;
        public static bool HasActiveConversation {get;private set;}
        static int lastCloseFrame=-1;
        public static bool BlocksPauseMenu => HasActiveConversation || lastCloseFrame==Time.frameCount;
        public string LastAnswer {get;private set;}
        public bool LastWasGenerated {get;private set;}
        static readonly Color Ink=new Color(.055f,.067f,.058f,.98f),Gold=new Color(.82f,.64f,.33f),Pale=new Color(.94f,.90f,.78f);

        void Awake(){if(!service)service=GetComponent<GuardianAnswerService>();if(!overlay)BuildView();if(!Object.FindAnyObjectByType<EventSystem>()){var e=new GameObject("GuardianEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));e.transform.SetParent(transform,false);}Bind();overlay.SetActive(false);}
        void Start(){if(laboratory)OpenConversation();}
        void Bind()
        {
            if(bound)return;bound=true;
            send.onClick.AddListener(Submit);close.onClick.AddListener(CloseConversation);
            question.onSubmit.AddListener(_=>Submit());
            string[] qs={"Where should I go next?","Help me with my current clue.","How do I heal?"};
            for(int i=0;i<suggestions.Length;i++){string q=qs[i];suggestions[i].onClick.AddListener(()=>{question.text=q;Submit();});}
            if(previousStage)previousStage.onClick.AddListener(()=>SetLaboratoryStage(laboratoryStage-1));
            if(nextStage)nextStage.onClick.AddListener(()=>SetLaboratoryStage(laboratoryStage+1));
        }
        void Update()
        {
            if(Time.unscaledTime>=nextFind){nextFind=Time.unscaledTime+1f;if(!hero)hero=Object.FindAnyObjectByType<AadthiHeroMovement>();}
            if(IsOpen)
            {
                if(hero && hero.IsDead){CloseConversation();return;}
                if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){CloseConversation();return;}
                send.interactable=service && !service.Busy;
                if(labLabel && laboratory)labLabel.text="TEST LAB  •  "+(service?service.LastDiagnostic:"")+"  •  "+(service?service.LastSeconds.ToString("F1"):"0")+" s";
                return;
            }
            bool near=guardian && hero && !hero.IsDead && !hero.UiInputBlocked && !hero.IsZiplining && !hero.CinematicMovementLocked && !AadthiGameSettings.MenuVisible &&
                Vector3.Distance(hero.transform.position,guardian.position)<=interactionRange;
            if(laboratory && guardian && Camera.main)near=Vector3.ProjectOnPlane(Camera.main.transform.position-guardian.position,Vector3.up).magnitude<=interactionRange;
            if(prompt)prompt.gameObject.SetActive(near);
            if(near && Keyboard.current?.fKey.wasPressedThisFrame==true)OpenConversation();
        }
        public GuardianProgress Progress()=>laboratory?new GuardianProgress{stage=Mathf.Clamp(laboratoryStage,0,10),location="Guardian test sanctuary"}:GuardianGameProgress.Capture();
        public void SetLaboratoryStage(int stage)
        {
            if(!laboratory)return;service?.Cancel();laboratoryStage=Mathf.Clamp(stage,0,10);ClearConversation();
            if(progressLabel)progressLabel.text=Progress().StageName;
            AddTurn("Ancient King","Welcome, traveller. What knowledge do you seek?",false);
            status.text="Memories follow your journey.";question.interactable=true;send.interactable=true;
        }
        public void OpenConversation()
        {
            if(IsOpen || HasActiveConversation)return;
            if(!service)service=GetComponent<GuardianAnswerService>();
            try{service.Initialize();}catch(System.Exception e){Debug.LogError("Guardian knowledge: "+e.Message);return;}
            if(!laboratory && (!hero || hero.IsDead || hero.UiInputBlocked || hero.CinematicMovementLocked))return;
            previousCursor=Cursor.lockState;wasCursorVisible=Cursor.visible;
            cameraFollow=null;wasCursorCaptured=false;wasCameraBlocked=false;
            previousTimeScale=Time.timeScale;Time.timeScale=0f;HasActiveConversation=true;
            if(hero)
            {
                wasBlocked=hero.UiInputBlocked;wasMotionLocked=hero.CinematicMovementLocked;
                hero.UiInputBlocked=true;hero.CinematicMovementLocked=true;
                cameraFollow=hero.view?hero.view.GetComponent<AadthiFollowCamera>():Object.FindAnyObjectByType<AadthiFollowCamera>();
                if(cameraFollow){wasCameraBlocked=cameraFollow.UiInputBlocked;wasCursorCaptured=cameraFollow.HasCapturedCursor;cameraFollow.UiInputBlocked=true;}
            }
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;overlay.SetActive(true);if(prompt)prompt.gameObject.SetActive(false);
            progressLabel.text=Progress().StageName;
            if(turns.Count==0)AddTurn("Ancient King","Welcome, traveller. Ask about the path you have reached.",false);
            status.text="Memories follow your journey.";StartCoroutine(FocusInput());
        }
        IEnumerator FocusInput(){yield return null;if(IsOpen){question.Select();question.ActivateInputField();}}
        public void Submit()
        {
            if(!IsOpen || !service || service.Busy || string.IsNullOrWhiteSpace(question.text))return;
            string text=question.text.Trim();question.SetTextWithoutNotify("");
            AddTurn("You",text,true);status.text="The Guardian is reflecting…";send.interactable=false;
            try{service.Ask(text,Progress(),Receive);}catch(System.Exception e){status.text="That question could not be read. Please try again.";Debug.LogWarning("Guardian question: "+e.Message);}
        }
        public void AskQuestion(string text){if(!IsOpen)OpenConversation();question.text=text;Submit();}
        void Receive(string answer,bool generated)
        {
            if(!IsOpen)return;LastAnswer=answer;LastWasGenerated=generated;
            AddTurn(generated?"Ancient King":"Temple records",answer,false);
            status.text=generated?"The Guardian has spoken.":"Guidance from the temple records.";
            send.interactable=true;StartCoroutine(FocusInput());
        }
        public void CloseConversation()
        {
            if(!IsOpen)return;service?.Cancel();question.DeactivateInputField();
            EventSystem.current?.SetSelectedGameObject(null);overlay.SetActive(false);
            HasActiveConversation=false;Time.timeScale=previousTimeScale;
            lastCloseFrame=Time.frameCount;
            if(hero && !hero.IsDead){hero.UiInputBlocked=wasBlocked;hero.CinematicMovementLocked=wasMotionLocked;}
            if(cameraFollow)cameraFollow.UiInputBlocked=wasCameraBlocked;
            Cursor.lockState=previousCursor;Cursor.visible=wasCursorVisible;
            // The blocked camera released its own cursor ownership while the
            // panel was open. Restoring Unity's lock alone cannot resume look.
            if(cameraFollow && hero && !hero.IsDead && !hero.UiInputBlocked &&
                !hero.CinematicMovementLocked && !cameraFollow.UiInputBlocked &&
                !AadthiGameSettings.MenuVisible && (wasCursorCaptured || previousCursor==CursorLockMode.Locked))
                cameraFollow.CaptureCursor();
        }
        void OnDisable(){CloseConversation();}
        void ClearConversation(){while(turns.Count>0){var g=turns.Dequeue();if(g)Destroy(g);}LastAnswer=null;LastWasGenerated=false;}
        void AddTurn(string speaker,string text,bool player)
        {
            var bubble=Box("ConversationTurn",transcript,new Color(player ? .14f : .095f,player ? .17f : .115f,player ? .135f : .085f,.98f));
            var group=bubble.gameObject.AddComponent<VerticalLayoutGroup>();group.padding=new RectOffset(24,24,16,18);group.spacing=8;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandHeight=false;
            var title=Label("Speaker",bubble,speaker,19,player?Pale:Gold);title.fontStyle=FontStyles.Bold;
            var body=Label("Message",bubble,text,25,Pale);body.textWrappingMode=TextWrappingModes.Normal;
            turns.Enqueue(bubble.gameObject);while(turns.Count>12)Destroy(turns.Dequeue());
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(transcript);scroll.verticalNormalizedPosition=0f;
        }
        RectTransform Rect(string name,Transform parent)
        {
            var o=new GameObject(name,typeof(RectTransform));o.transform.SetParent(parent,false);var r=(RectTransform)o.transform;r.localScale=Vector3.one;return r;
        }
        RectTransform Box(string name,Transform parent,Color color)
        {
            var r=Rect(name,parent);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;return r;
        }
        void Anchors(RectTransform r,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi){r.anchorMin=min;r.anchorMax=max;r.offsetMin=lo;r.offsetMax=hi;}
        TMP_Text Label(string name,Transform parent,string value,float size,Color color)
        {
            var r=Rect(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=bodyFont?bodyFont:TMP_Settings.defaultFontAsset;t.text=value;t.fontSize=size;t.color=color;t.richText=false;
            t.alignment=TextAlignmentOptions.TopLeft;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;
            r.gameObject.AddComponent<AadthiMarai.Royal.RoyalIndicText>();return t;
        }
        Button Button(string name,Transform parent,string value)
        {
            var r=Box(name,parent,new Color(.26f,.21f,.12f));var image=r.GetComponent<UnityEngine.UI.Image>();image.raycastTarget=true;
            var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;var colors=button.colors;
            colors.highlightedColor=new Color(1f,.85f,.54f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.65f,.46f,.22f);colors.disabledColor=new Color(.4f,.4f,.4f,.65f);colors.fadeDuration=.15f;button.colors=colors;
            var text=Label("Label",r,value,23,Pale);text.alignment=TextAlignmentOptions.Center;Anchors(text.rectTransform,Vector2.zero,Vector2.one,new Vector2(12,6),new Vector2(-12,-6));return button;
        }
        public void BuildView()
        {
            if(overlay)return;
            var canvasObject=new GameObject("GuardianCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=160;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var shade=Box("ConversationOverlay",canvas.transform,new Color(0,0,0,.62f));Anchors(shade,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);shade.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;overlay=shade.gameObject;
            var rim=Box("BronzeFrame",shade,Gold);Anchors(rim,new Vector2(.1f,.09f),new Vector2(.9f,.91f),Vector2.zero,Vector2.zero);
            var panel=Box("StonePanel",rim,Ink);Anchors(panel,Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
            var title=Label("Title",panel,"THE ANCIENT GUARDIAN",38,Gold);title.fontStyle=FontStyles.Bold;Anchors(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(36,-72),new Vector2(-270,-22));
            if(font)title.font=font;
            var subtitle=Label("Subtitle",panel,"Keeper of the Hidden Legacy",22,Pale);Anchors(subtitle.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(38,-105),new Vector2(-300,-72));
            close=Button("EndConversation",panel,"End Conversation");Anchors((RectTransform)close.transform,new Vector2(1,1),Vector2.one,new Vector2(-264,-80),new Vector2(-32,-28));
            progressLabel=Label("Journey",panel,"Current journey",20,Gold);Anchors(progressLabel.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(38,-145),new Vector2(-38,-112));
            if(laboratory)
            {
                previousStage=Button("PreviousStage",panel,"Previous stage");nextStage=Button("NextStage",panel,"Next stage");
                Anchors((RectTransform)previousStage.transform,new Vector2(1,1),Vector2.one,new Vector2(-425,-146),new Vector2(-234,-110));
                Anchors((RectTransform)nextStage.transform,new Vector2(1,1),Vector2.one,new Vector2(-220,-146),new Vector2(-32,-110));
                progressLabel.rectTransform.offsetMax=new Vector2(-440,-112);
            }
            var viewport=Box("TranscriptViewport",panel,new Color(.025f,.035f,.03f,.6f));Anchors(viewport,Vector2.zero,Vector2.one,new Vector2(32,252),new Vector2(-32,-158));viewport.gameObject.AddComponent<RectMask2D>();viewport.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35f;scroll.viewport=viewport;
            transcript=Rect("Transcript",viewport);transcript.anchorMin=new Vector2(0,1);transcript.anchorMax=Vector2.one;transcript.pivot=new Vector2(.5f,1);transcript.sizeDelta=Vector2.zero;
            var layout=transcript.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=12;layout.padding=new RectOffset(12,12,12,12);layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            var fitter=transcript.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=transcript;
            suggestions=new Button[3];string[] labels={"Next step","Clue hint","Healing"};
            for(int i=0;i<3;i++){suggestions[i]=Button("SuggestedQuestion"+i,panel,labels[i]);Anchors((RectTransform)suggestions[i].transform,new Vector2(i/3f,0),new Vector2((i+1)/3f,0),new Vector2(i==0?32:8,194),new Vector2(i==2?-32:-8,238));}
            var input=Box("QuestionInput",panel,new Color(.12f,.14f,.115f));Anchors(input,Vector2.zero,new Vector2(1,0),new Vector2(32,90),new Vector2(-220,180));input.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;
            var area=Rect("InputTextArea",input);Anchors(area,Vector2.zero,Vector2.one,new Vector2(18,10),new Vector2(-18,-10));area.gameObject.AddComponent<RectMask2D>();
            var typed=Label("QuestionText",area,"",25,Pale);Anchors(typed.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var placeholder=Label("Placeholder",area,"Ask about your current journey…",25,new Color(.67f,.69f,.60f));Anchors(placeholder.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            question=input.gameObject.AddComponent<TMP_InputField>();question.textViewport=area;question.textComponent=(TextMeshProUGUI)typed;question.placeholder=placeholder;question.characterLimit=512;question.lineType=TMP_InputField.LineType.MultiLineSubmit;question.selectionColor=new Color(.7f,.5f,.2f,.4f);
            send=Button("AskButton",panel,"ASK");Anchors((RectTransform)send.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-204,90),new Vector2(-32,180));
            status=Label("ConversationStatus",panel,"Memories follow your journey.",19,Gold);Anchors(status.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(38,47),new Vector2(-38,80));
            labLabel=Label("LaboratoryStatus",panel,"",16,new Color(.63f,.67f,.60f));Anchors(labLabel.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(38,12),new Vector2(-38,42));labLabel.gameObject.SetActive(laboratory);
            prompt=Label("TalkPrompt",canvas.transform,"[F] Speak to the Ancient King Guardian",24,Pale);prompt.alignment=TextAlignmentOptions.Center;Anchors(prompt.rectTransform,new Vector2(.25f,0),new Vector2(.75f,0),new Vector2(0,86),new Vector2(0,136));prompt.gameObject.SetActive(false);
            overlay.SetActive(false);
        }
    }
}
