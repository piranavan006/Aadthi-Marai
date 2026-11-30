using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Four witness records constrain four directional seals. The fifth tablet checks them.
public sealed class AadthiClueMuralPuzzle : MonoBehaviour
{
    sealed class Exhibit
    {
        public Vector3 position;
        public string title, description, tamil;
        public bool fragment;
    }
    readonly List<Exhibit> exhibits = new List<Exhibit>();
    readonly List<Material> materials = new List<Material>();
    AadthiHeroMovement hero;
    AadthiCluePillarTorches torches;
    AadthiMapController map;
    GameObject paintingDetails;
    Material shrineStone, shrineTrim;
    int visited, nearest = -1, page, sequence;
    const int CurrentPuzzleVersion = 3;
    static readonly string[] SealNames = { "சூரியன்", "மரம்", "நிலவு", "நீர்" };
    static readonly string[] DirectionNames = { "வடக்கு", "கிழக்கு", "தெற்கு", "மேற்கு" };
    static readonly int[] SealSolution = { 0, 1, 2, 3 };
    readonly int[] seals = { 2, 3, 1, 0 };
    [SerializeField] int puzzleVersion;
    readonly Dictionary<string, Texture2D> tamilTextures = new Dictionary<string, Texture2D>();
    bool detailsVisible, open, journal, previousBlocked, restoringExhibits;
    string panelTitle, panelText, panelTamil, notice;
    float noticeUntil;
    [field: SerializeField] public bool Solved { get; private set; }
    public int DiscoveredCount { get { int n=0; for(int i=0;i<exhibits.Count;i++)if((visited & (1<<i))!=0)n++; return n; } }
    public int ExhibitCount { get { return exhibits.Count; } }

    void OnEnable()
    {
        if(puzzleVersion!=CurrentPuzzleVersion)
        {
            if(!Solved){visited=0;sequence=0;for(int i=0;i<seals.Length;i++)seals[i]=(i+2)%4;}
            puzzleVersion=CurrentPuzzleVersion;
        }
        if(exhibits.Count==0 && transform.Find("Paint revealed by the pillar torches"))
        {
            if(!transform.Find("Verse and witness displays v3"))
            {
                // Migrate old picture boards in an already-running game, without
                // resetting discovered clues or the player's puzzle progress.
                foreach(string name in new[]{"The Bow King","The Tiger King","The Fish King: Moonlit Gate","The Fish King: Sunlit Gate",
                    "Record: The Transfer","Record: The Night Watch","Record: The Gatekeeper","Record: The Scribe",
                    "The keepers' record","The river witness","The gate witness","The night witness","The scribe's record",
                    "Verse fragment I","Verse fragment II","Verse fragment III","Verse fragment IV","Verse fragment V",
                    "Paint revealed by the pillar torches"})
                {
                    var old=transform.Find(name);if(!old)continue;
                    old.gameObject.SetActive(false);Destroy(old.gameObject);
                }
                BuildExhibits();
            }
            else {restoringExhibits=true;BuildExhibits();restoringExhibits=false;}
        }
        // Display panels also block the camera, preventing their backs from
        // filling the screen when the player walks past them.
        foreach(Transform child in transform)
            if((child.name.StartsWith("Record: ") || child.name.StartsWith("Verse fragment ")) && !child.GetComponent<BoxCollider>())
            {
                var panel=child.GetComponentInChildren<Renderer>();
                if(panel){var c=child.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(0,0,.03f);c.size=child.name.StartsWith("Record: ")?new Vector3(1.75f,1.1f,.16f):new Vector3(1.55f,.65f,.16f);}
            }
    }
    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        torches=GetComponent<AadthiCluePillarTorches>();
        map=FindAnyObjectByType<AadthiMapController>();
        if(exhibits.Count==0)BuildExhibits();
    }

    Material MaterialOf(Color color, bool unlit=false)
    {
        Shader shader=unlit ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")) : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        var m=new Material(shader); m.color=color; materials.Add(m); return m;
    }
    void BuildExhibits()
    {
        Material backing=null,frame=null,paint=null,faded=null;
        if(restoringExhibits)
        {
            var existing=transform.Find("Paint revealed by the pillar torches");
            paintingDetails=existing?existing.gameObject:null;
        }
        else
        {
            backing=MaterialOf(new Color(.17f,.11f,.075f));
            frame=MaterialOf(new Color(.38f,.27f,.15f));
            paint=MaterialOf(new Color(.92f,.60f,.26f),true);
            faded=MaterialOf(new Color(.66f,.33f,.17f),true);
            var marker=new GameObject("Verse and witness displays v3");marker.transform.SetParent(transform,false);
            paintingDetails=new GameObject("Paint revealed by the pillar torches");
            paintingDetails.transform.SetParent(transform,false);
        }

        // Four witness records and five separate palm-leaf fragments.
        Mural("Record: The Transfer", "The bow keeper passed the relic to the tiger keeper beside the river. The tiger keeper later entrusted it to the twin-fish keeper.", new Vector3(-110f,2.2f,511.2f), Vector3.forward, 0,backing,frame,paint,faded,
            "சூரியனுக்கு எதிரே நிலவு இருக்கிறது. மரத்துக்கு எதிரே நீர் இருக்கிறது.");
        Mural("Record: The Night Watch", "The last keeper began the final journey only after the sun had set.", new Vector3(-105f,2.2f,511.2f), Vector3.forward, 1,backing,frame,paint,faded,
            "வடக்குக் கல்லில் நிலவும் இல்லை; நீரும் இல்லை.");
        Mural("Record: The Gatekeeper", "Only the last keeper hid the relic. The gate was sealed before sunrise.", new Vector3(-99.5f,2.2f,511.2f), Vector3.forward, 2,backing,frame,paint,faded,
            "கிழக்குக் கல்லில் சூரியன் அல்லது மரம் இருக்கும்.");
        Mural("Record: The Scribe", "One of the five lines was added later. In the genuine story, the journey came before the hiding.", new Vector3(-94f,2.2f,511.2f), Vector3.forward, 3,backing,frame,paint,faded,
            "சூரியன் கிழக்கிலும் இல்லை; தெற்கிலும் இல்லை. நான்கு குறிகளும் வெவ்வேறானவை.");

        // The fragment numbers are deliberately not their chronological order.
        Tablet("Verse fragment I", "After dusk, the twin-fish keeper carried the relic onward.", new Vector3(-110f,2.2f,519.8f),Vector3.back,backing,frame,paint,
            "இது வடக்குத் திசைக் கல். அருகில் நின்று P அழுத்திக் குறியை மாற்றவும்.");
        Tablet("Verse fragment II", "At sunrise, the tiger keeper hid the relic beyond an open gate.", new Vector3(-106f,2.2f,519.8f),Vector3.back,backing,frame,paint,
            "இது கிழக்குத் திசைக் கல். அருகில் நின்று P அழுத்திக் குறியை மாற்றவும்.");
        Tablet("Verse fragment III", "The bow keeper entrusted the relic to the tiger keeper.", new Vector3(-102f,2.2f,519.8f),Vector3.back,backing,frame,paint,
            "இது தெற்குத் திசைக் கல். அருகில் நின்று P அழுத்திக் குறியை மாற்றவும்.");
        Tablet("Verse fragment IV", "Beyond the sealed gate, the twin-fish keeper hid the relic.", new Vector3(-98f,2.2f,519.8f),Vector3.back,backing,frame,paint,
            "இது மேற்குத் திசைக் கல். அருகில் நின்று P அழுத்திக் குறியை மாற்றவும்.");
        Tablet("Verse fragment V", "Beside the river, the tiger keeper received the relic.", new Vector3(-94f,2.2f,519.8f),Vector3.back,backing,frame,paint,
            "இது சரிபார்ப்புக் கல். நான்கு திசைக் கற்களையும் அமைத்த பின் அருகில் நின்று P அழுத்தவும்.");
        if(!restoringExhibits && paintingDetails)paintingDetails.SetActive(false);
    }
    void Mural(string title,string description,Vector3 pos,Vector3 inward,int kind,Material backing,Material frame,Material paint,Material faded,string tamil)
    {
        exhibits.Add(new Exhibit{position=pos,title=title,description=description,tamil=tamil,fragment=false});
        if(!restoringExhibits)MakeManuscript(title,pos,inward,false,kind,backing,frame);
    }
    void Tablet(string title,string description,Vector3 pos,Vector3 inward,Material backing,Material frame,Material paint,string tamil)
    {
        exhibits.Add(new Exhibit{position=pos,title=title,description=description,tamil=tamil,fragment=true});
        if(!restoringExhibits)MakeManuscript(title,pos,inward,true,exhibits.Count-5,backing,frame);
    }
    void MakeManuscript(string title,Vector3 pos,Vector3 inward,bool fragment,int number,Material backing,Material frame)
    {
        // Two clearly different physical clue types: narrow palm-leaf verses
        // and larger witness records. Their complete text opens with F.
        float w=fragment?1.55f:1.75f, h=fragment?.65f:1.10f;
        Transform root=Board(title,pos,inward,w,h,backing,frame);
        var collision=root.gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,0,.03f);collision.size=new Vector3(w,h,.16f);
        Box("Manuscript stand",root,new Vector3(0,-h*.5f-.48f,0),new Vector3(.14f,.90f,.14f),frame);
        Box("Manuscript stand foot",root,new Vector3(0,-h*.5f-.92f,0),new Vector3(.62f,.08f,.46f),backing);
        Transform art=new GameObject(title+" parchment").transform;art.SetParent(root,false);art.SetParent(paintingDetails.transform,true);
        var parchment=MaterialOf(fragment?new Color(.65f,.43f,.20f):new Color(.73f,.59f,.36f),true);
        var ink=MaterialOf(new Color(.15f,.075f,.032f),true);
        Box(fragment?"Palm leaf verse":"Witness record parchment",art,new Vector3(0,0,.11f),new Vector3(w-.14f,h-.14f,.035f),parchment);
        int lines=fragment?3:5;
        for(int y=0;y<lines;y++)
        {
            float yy=(h-.30f)*.5f-y*(h-.30f)/(lines-1);
            Line(art,ink,.025f,new Vector2(-w*.39f,yy),new Vector2(w*(y%2==0?.32f:.22f),yy));
        }
        var label=new GameObject("Clue label");label.transform.SetParent(art,false);
        label.transform.localPosition=new Vector3(0,h*.5f+.24f,.12f);
        string worldLabel=fragment?(number<4?DirectionNames[number]:"சரி பார்க்க"):"பதிவு "+(number+1);
        AadthiTamilGUI.WorldLabel(label.transform, worldLabel, Vector3.zero, Quaternion.identity, new Vector2(fragment?.8f:.50f,.14f), new Color(1f,.82f,.42f));
        label.transform.localRotation=Quaternion.Euler(0,180,0);
    }
    Transform Board(string name,Vector3 pos,Vector3 inward,float w,float h,Material backing,Material frame)
    {
        var root=new GameObject(name);root.transform.SetParent(transform,false);root.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(inward,Vector3.up));
        Box("Painted wall panel",root.transform,new Vector3(0,0,.03f),new Vector3(w,h,.12f),backing);
        Box("Upper carved border",root.transform,new Vector3(0,h*.5f,.12f),new Vector3(w+.12f,.10f,.14f),frame);
        Box("Lower carved border",root.transform,new Vector3(0,-h*.5f,.12f),new Vector3(w+.12f,.10f,.14f),frame);
        Box("Left carved border",root.transform,new Vector3(-w*.5f,0,.12f),new Vector3(.10f,h,.14f),frame);
        Box("Right carved border",root.transform,new Vector3(w*.5f,0,.12f),new Vector3(.10f,h,.14f),frame);
        return root.transform;
    }
    void Box(string name,Transform root,Vector3 p,Vector3 s,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);go.transform.localPosition=p;go.transform.localScale=s;go.GetComponent<Renderer>().sharedMaterial=material;Destroy(go.GetComponent<Collider>());
    }
    void Line(Transform root,Material material,float width,params Vector2[] points)
    {
        var line=new GameObject("Ancient painted stroke").AddComponent<LineRenderer>();line.transform.SetParent(root,false);line.useWorldSpace=false;line.positionCount=points.Length;line.startWidth=line.endWidth=width;line.numCapVertices=3;line.sharedMaterial=material;
        for(int i=0;i<points.Length;i++)line.SetPosition(i,new Vector3(points[i].x,points[i].y,.16f));
    }
    void Circle(Transform root,Material mat,Vector2 centre,float radius)
    {
        var points=new Vector2[17];for(int i=0;i<points.Length;i++){float a=i*Mathf.PI*2f/16f;points[i]=centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;}Line(root,mat,.04f,points);
    }
    void Fish(Transform root,Material mat,Vector2 c)
    {
        Line(root,mat,.05f,c+new Vector2(-.22f,0),c+new Vector2(0,.13f),c+new Vector2(.18f,0),c+new Vector2(0,-.13f),c+new Vector2(-.22f,0),c+new Vector2(-.34f,.12f),c+new Vector2(-.34f,-.12f),c+new Vector2(-.22f,0));
    }
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        bool lit=torches && torches.FullyLit;
        if(paintingDetails && paintingDetails.activeSelf!=lit)paintingDetails.SetActive(lit);
        var k=Keyboard.current;
        if(!hero || k==null)return;
        if(open)
        {
            if(hero.IsDead){Close();return;}
            if(journal && (k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame))page=1-page;
            if(k.hKey.wasPressedThisFrame && !journal){Close();Show("களக் குறிப்புகள்",null,true);}
            else if(k.fKey.wasPressedThisFrame || k.hKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)Close();
            return;
        }
        nearest=-1;
        if(Solved || !lit || !AadthiClueChamberDoor.IsBroken || hero.IsDead || hero.UiInputBlocked || (map && map.IsOpen))return;
        var position=hero.transform.position;
        if(position.x < -113f || position.x > -91.2f || Mathf.Abs(position.z-515.5f)>10.1f)return;
        float best=2.65f*2.65f;
        for(int i=0;i<exhibits.Count;i++)
        {
            Vector3 d=position-exhibits[i].position;d.y=0;
            if(d.sqrMagnitude<best){best=d.sqrMagnitude;nearest=i;}
        }
        if(k.hKey.wasPressedThisFrame){Show("களக் குறிப்புகள்",null,true);return;}
        if(k.fKey.wasPressedThisFrame && nearest>=0)
        {
            var item=exhibits[nearest];
            visited|=1<<nearest;
            Show(item.title,item.description,false,item.tamil);
            return;
        }
        if(k.pKey.wasPressedThisFrame && nearest>=0 && exhibits[nearest].fragment)
        {
            if(DiscoveredCount<ExhibitCount)
            {
                notice="முதலில் நான்கு பதிவுகளையும் ஐந்து கற்களையும் F அழுத்திப் படிக்கவும். [H] குறிப்புகள்";
                noticeUntil=Time.time+4f;return;
            }
            SelectFragment(nearest);
        }
    }
    void SelectFragment(int fragmentIndex)
    {
        int stone=fragmentIndex-4;
        if(stone<0 || stone>4)return;
        if(stone<4)
        {
            seals[stone]=(seals[stone]+1)%SealNames.Length;
            notice=DirectionNames[stone]+" : "+SealNames[seals[stone]];
        }
        else
        {
            bool correct=true;
            for(int i=0;i<SealSolution.Length;i++)if(seals[i]!=SealSolution[i])correct=false;
            if(correct){Solved=true;notice="நான்கு திசைகளும் பொருந்தின. அறை அதிரத் தொடங்குகிறது...";}
            else notice="குறிகள் இன்னும் பொருந்தவில்லை. பதிவுகளை ஒப்பிட்டுக் கற்களை மாற்றவும். [H] குறிப்புகள்";
        }
        noticeUntil=Time.time+5f;
    }
    void Show(string title,string text,bool showJournal,string tamil=null)
    {
        panelTitle=title;panelText=text;panelTamil=tamil;journal=showJournal;page=0;previousBlocked=hero.UiInputBlocked;hero.UiInputBlocked=true;open=true;
    }
    void Close(){open=false;if(hero && !hero.IsDead)hero.UiInputBlocked=previousBlocked;}
    void OnDisable(){if(open)Close();}
    void OnDestroy()
    {
        if(open)Close();foreach(var m in materials)if(m)Destroy(m);
        foreach(var texture in tamilTextures.Values)if(texture)Destroy(texture);
    }
    // The project already contains Windows Indic shaping for its UI. Render
    // these Tamil verses with that same shaper; English stays as a fallback.
    bool DrawTamil(Rect rect,string value,int size)
    {
        if(string.IsNullOrEmpty(value) || (Application.platform!=RuntimePlatform.WindowsEditor && Application.platform!=RuntimePlatform.WindowsPlayer))return false;
        int w=Mathf.Clamp(Mathf.CeilToInt(rect.width*1.5f),1,2400),h=Mathf.Clamp(Mathf.CeilToInt(rect.height*1.5f),1,1200);
        string key=value+"|"+w+"|"+h+"|"+size;
        if(!tamilTextures.TryGetValue(key,out var texture) || !texture)
        {
            var method=typeof(AadthiMarai.Royal.RoyalIndicText).GetMethod("Raster",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            if(method==null)return false;
            try{texture=method.Invoke(null,new object[]{value,w,h,Mathf.RoundToInt(size*1.5f),0,400}) as Texture2D;}
            catch(System.Exception){return false;}
            if(!texture)return false;
            tamilTextures[key]=texture;
        }
        GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill,true);return true;
    }
    static string TamilTitle(string title)
    {
        switch(title)
        {
            case "Record: The Transfer": return "பதிவு 1: எதிர் குறிகள்";
            case "Record: The Night Watch": return "பதிவு 2: வடக்கு";
            case "Record: The Gatekeeper": return "பதிவு 3: கிழக்கு";
            case "Record: The Scribe": return "பதிவு 4: சூரியன்";
            case "Verse fragment I": return "வடக்குக் கல்";
            case "Verse fragment II": return "கிழக்குக் கல்";
            case "Verse fragment III": return "தெற்குக் கல்";
            case "Verse fragment IV": return "மேற்குக் கல்";
            case "Verse fragment V": return "சரிபார்ப்புக் கல்";
            default: return title;
        }
    }
    void OnGUI()
    {
        if(!hero)return;
        var centered=new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter,wordWrap=true};
        if(open)
        {
            float w=Mathf.Min(780f,Screen.width-40f),h=Mathf.Min(560f,Screen.height-40f),x=(Screen.width-w)*.5f,y=(Screen.height-h)*.5f;
            GUI.Box(new Rect(x,y,w,h),"");
            var title=new GUIStyle(GUI.skin.label){fontSize=22,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            var body=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true,alignment=TextAnchor.UpperLeft};
            AadthiTamilGUI.Label(new Rect(x+20,y+18,w-40,40),TamilTitle(panelTitle),22);
            if(journal)
            {
                AadthiTamilGUI.Label(new Rect(x+30,y+65,w-60,34),(page==0?"திசைப் பதிவுகள்":"திசைக் கற்கள்")+"  -  "+DiscoveredCount+" / "+ExhibitCount+" கண்டுபிடிக்கப்பட்டன",17,false);
                int from=page==0?0:4,to=page==0?4:exhibits.Count;
                float row=(h-155f)/(to-from);
                for(int i=from;i<to;i++)
                {
                    bool seen=(visited&(1<<i))!=0;
                    var item=exhibits[i];
                    var rowRect=new Rect(x+30,y+105+(i-from)*row,w-60,row-4);
                    if(seen)
                    {
                        AadthiTamilGUI.Label(new Rect(rowRect.x,rowRect.y,rowRect.width,22),TamilTitle(item.title),16,false);
                        AadthiTamilGUI.Label(new Rect(rowRect.x,rowRect.y+22,rowRect.width,rowRect.height-22),item.tamil,15,false);
                    }
                    else AadthiTamilGUI.Label(rowRect,"இன்னும் கண்டுபிடிக்கவில்லை - அறையை ஆராயவும்.",16,false);
                }
                AadthiTamilGUI.Label(new Rect(x+30,y+h-42,w-60,30),"இடது / வலது: பக்கத்தை மாற்ற  |  [H] அல்லது [F]: மூடு",16,false);
            }
            else
            {
                AadthiTamilGUI.Label(new Rect(x+45,y+95,w-90,h-180),panelTamil,21,false);
                AadthiTamilGUI.Label(new Rect(x+45,y+h-70,w-90,50),"கண்டுபிடித்தவை "+DiscoveredCount+" / "+ExhibitCount+"    |    [F] மூடு    [H] களக் குறிப்புகள்",17,false);
            }
            return;
        }
        if(Time.time<noticeUntil)AadthiTamilGUI.Box(new Rect(Screen.width*.5f-320,Screen.height*.19f,640,60),notice,17);
        if(Solved || !torches || !torches.FullyLit || hero.UiInputBlocked || (map && map.IsOpen))return;
        Vector3 pos=hero.transform.position;if(pos.x < -113f || pos.x > -91.2f || Mathf.Abs(pos.z-515.5f)>10.1f)return;
        string instruction=DiscoveredCount<ExhibitCount ? "நான்கு பதிவுகளையும் ஐந்து கற்களையும் படிக்கவும்  "+DiscoveredCount+" / "+ExhibitCount+"   |   [H] குறிப்புகள்" :
            "திசைக் கற்களை அமைத்துச் சரிபார்க்கவும்  |  [H] குறிப்புகள்";
        AadthiTamilGUI.Box(new Rect(Screen.width*.5f-295,45,590,44),instruction,16);
        if(nearest>=0)
        {
            bool fragment=exhibits[nearest].fragment;
            bool choosing=DiscoveredCount==ExhibitCount && fragment;
            int stone=nearest-4;
            string action=choosing?(stone<4?"[F] படி  |  [P] மாற்று  :  "+DirectionNames[stone]+" — "+SealNames[seals[stone]]:"[F] படி  |  [P] நான்கு குறிகளையும் சரிபார்"):
                "[F] படிக்க: "+(fragment?"திசைக் கல்":"திசைப் பதிவு");
            AadthiTamilGUI.Box(new Rect(Screen.width*.5f-300,Screen.height*.77f,600,46),action,16);
        }
    }
}
