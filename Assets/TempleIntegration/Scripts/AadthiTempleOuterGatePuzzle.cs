using UnityEngine;
using UnityEngine.InputSystem;

// The first temple gate opens when the player follows the inscription across
// the carved stepping stones. Preserve the checkpoint/save public interface.
public sealed class AadthiTempleOuterGatePuzzle : MonoBehaviour
{
    const int GridSide=3;
    const float Spacing=1.24f;
    const string Inscription="இரவு ஒளியிலிருந்து ஊரும் உயிரை நோக்கிச் செல்; பகலை அடைந்ததும் வந்த வழியே திரும்பு.";
    static readonly int[] Sequence={6,7,8,7,6};
    static readonly string[] StoneNames={"வைரம்","சதுரம்","முக்கோணம்","குறுக்கு","அலை","நட்சத்திரம்","நிலவு","பாம்பு","சூரியன்"};
    readonly Vector3[] centres=new Vector3[9];
    readonly Renderer[] stoneFaces=new Renderer[9];
    AadthiTempleDoor door;
    AadthiHeroMovement hero;
    GameObject assembly;
    Material stone,darkStone,bronze,activeStone;
    Vector3 gridRight,gridForward;
    int step,lastTile=-1;
    bool completing,hintShown;
    float completeAt,hintUntil,feedbackUntil;
    string feedback;
    public bool Solved {get;private set;}
    public bool IsOpen=>false;

    void Awake(){door=GetComponent<AadthiTempleDoor>();}
    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        BuildPuzzle();
    }
    public void RestoreSolved()
    {
        Solved=true;completing=false;step=Sequence.Length;
        if(!door)door=GetComponent<AadthiTempleDoor>();
        if(door)door.OpenForMission();
        if(assembly)RefreshFaces();
    }
    // AadthiTempleDoor calls this when the player presses F at the gate.
    public void Open()
    {
        if(Solved || completing || !hero || hero.IsDead || hero.UiInputBlocked)return;
        hintUntil=Time.unscaledTime+12f;hintShown=true;
    }
    void Update()
    {
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(!assembly || !hero)return;
        if(completing && Time.time>=completeAt){Complete();return;}
        if(Solved || completing || hero.IsDead || hero.UiInputBlocked || Time.timeScale<=0f)return;
        if(!hintShown && NearPuzzle(5f)){hintShown=true;hintUntil=Time.unscaledTime+12f;}
        // Entering a new stone counts once; staying on it cannot repeat a step.
        int tile=StoneUnderPlayer();
        if(tile==lastTile)return;
        lastTile=tile;
        if(tile<0)return;
        if(tile==Sequence[step])
        {
            step++;
            feedback=StoneNames[tile]+"  •  சரி  ("+step+"/"+Sequence.Length+")";
            AadthiEncounterAudio.Play(centres[tile],AadthiEncounterAudio.Cue.StoneTurn,.4f);
            RefreshFaces();feedbackUntil=Time.unscaledTime+2.5f;
            if(step==Sequence.Length){completing=true;completeAt=Time.time+.7f;}
        }
        else
        {
            // A fresh step on the first stone can immediately restart the path.
            step=tile==Sequence[0]?1:0;
            feedback=step==1?"பாதை மீண்டும் தொடங்கியது  (1/5)":"தவறான கல். கல்வெட்டைப் பார்த்து மீண்டும் தொடங்கு.";
            feedbackUntil=Time.unscaledTime+3f;
            AadthiEncounterAudio.Play(centres[tile],AadthiEncounterAudio.Cue.StoneBreak,.2f);
            RefreshFaces();
        }
    }
    void Complete()
    {
        if(Solved || step!=Sequence.Length)return;
        Solved=true;completing=false;
        if(door)door.OpenForMission();
        var checkpoint=hero?hero.GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>():null;
        if(checkpoint)checkpoint.MarkPuzzleSolved();
        feedback="கல்வெட்டின் பாதை சரி. கதவு திறக்கிறது.";feedbackUntil=Time.unscaledTime+5f;
        RefreshFaces();
    }
    int StoneUnderPlayer()
    {
        Vector3 position=hero.transform.position;
        for(int i=0;i<centres.Length;i++)
        {
            Vector3 d=position-centres[i];
            if(Mathf.Abs(d.y)>1.3f)continue;
            if(Mathf.Abs(Vector3.Dot(d,gridRight))<.46f && Mathf.Abs(Vector3.Dot(d,gridForward))<.46f)return i;
        }
        return -1;
    }
    bool NearPuzzle(float radius)
    {
        if(!hero)return false;
        Vector3 d=hero.transform.position-centres[4];
        if(Mathf.Abs(d.y)>2f)return false;
        d.y=0;return d.sqrMagnitude<radius*radius;
    }
    void RefreshFaces()
    {
        for(int i=0;i<stoneFaces.Length;i++)if(stoneFaces[i])
        {
            bool used=false;
            for(int n=0;n<step;n++)if(Sequence[n]==i)used=true;
            stoneFaces[i].sharedMaterial=used?activeStone:darkStone;
        }
    }
    void BuildPuzzle()
    {
        if(!door)return;
        assembly=new GameObject("First gate - inscription stepping stones");
        assembly.transform.SetParent(transform,true);
        gridRight=Vector3.ProjectOnPlane(transform.right,Vector3.up).normalized;
        Vector3 forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
        Vector3 landing=new Vector3(-260f,transform.position.y,190f);
        gridForward=forward*(Vector3.Dot(landing-transform.position,forward)<0f?-1f:1f);
        Vector3 centre=transform.position+gridRight*2f+gridForward*4.6f;
        stone=MakeMaterial("Weathered stepping stone",new Color(.34f,.31f,.26f));
        darkStone=MakeMaterial("Dark carved stone",new Color(.19f,.19f,.16f));
        bronze=MakeMaterial("Old bronze inscriptions",new Color(.72f,.53f,.25f));
        activeStone=MakeMaterial("Pressed warm stone",new Color(.43f,.33f,.20f));
        for(int row=0;row<GridSide;row++)for(int col=0;col<GridSide;col++)
        {
            int i=row*GridSide+col;
            centres[i]=Floor(centre+gridRight*((col-1)*Spacing)+gridForward*((row-1)*Spacing));
            var baseObject=new GameObject("Inscribed stepping stone "+(i+1));
            baseObject.transform.SetParent(assembly.transform,true);
            baseObject.transform.position=centres[i];
            baseObject.transform.rotation=Quaternion.LookRotation(gridForward);
            Piece(baseObject.transform,PrimitiveType.Cube,"Solid stone plinth",new Vector3(0,.075f,0),new Vector3(1.03f,.15f,1.03f),stone,true);
            var face=Piece(baseObject.transform,PrimitiveType.Cube,"Inscribed top",new Vector3(0,.16f,0),new Vector3(.96f,.035f,.96f),darkStone,false);
            stoneFaces[i]=face.GetComponent<Renderer>();
            DrawSymbol(baseObject.transform,i);
        }
        RefreshFaces();
    }
    void Stroke(Transform parent,Vector2 a,Vector2 b,float width=.035f)
    {
        Vector2 delta=b-a;
        var line=Piece(parent,PrimitiveType.Cube,"Engraved symbol",new Vector3((a.x+b.x)*.5f,.187f,(a.y+b.y)*.5f),new Vector3(width,.022f,delta.magnitude),bronze,false);
        line.localRotation=Quaternion.Euler(0,Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg,0);
    }
    void Polygon(Transform p,Vector2[] points)
    {
        for(int i=0;i<points.Length;i++)Stroke(p,points[i],points[(i+1)%points.Length]);
    }
    void DrawSymbol(Transform p,int index)
    {
        if(index==6)
        {
            // Crescent: two curves meet at their tips.
            for(int i=0;i<12;i++)
            {
                float a=(-90f+i*15f)*Mathf.Deg2Rad,b=(-90f+(i+1)*15f)*Mathf.Deg2Rad;
                Stroke(p,new Vector2(-.17f*Mathf.Cos(a),.25f*Mathf.Sin(a)),new Vector2(-.17f*Mathf.Cos(b),.25f*Mathf.Sin(b)));
                Stroke(p,new Vector2(.07f*Mathf.Cos(a),.25f*Mathf.Sin(a)),new Vector2(.07f*Mathf.Cos(b),.25f*Mathf.Sin(b)));
            }
        }
        else if(index==7)
        {
            for(int i=0;i<12;i++)
            {
                float z=-.25f+i/24f;
                Stroke(p,new Vector2(Mathf.Sin(i*Mathf.PI/3f)*.10f,z),new Vector2(Mathf.Sin((i+1)*Mathf.PI/3f)*.10f,z+1f/24f),.045f);
            }
        }
        else if(index==8)
        {
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8f,b=(i+1)*Mathf.PI/8f;
                Stroke(p,new Vector2(Mathf.Cos(a)*.14f,Mathf.Sin(a)*.14f),new Vector2(Mathf.Cos(b)*.14f,Mathf.Sin(b)*.14f));
                if(i%2==0)Stroke(p,new Vector2(Mathf.Cos(a)*.19f,Mathf.Sin(a)*.19f),new Vector2(Mathf.Cos(a)*.28f,Mathf.Sin(a)*.28f));
            }
        }
        else if(index==0)Polygon(p,new[]{new Vector2(0,.27f),new Vector2(.22f,0),new Vector2(0,-.27f),new Vector2(-.22f,0)});
        else if(index==1)Polygon(p,new[]{new Vector2(-.22f,-.22f),new Vector2(-.22f,.22f),new Vector2(.22f,.22f),new Vector2(.22f,-.22f)});
        else if(index==2)Polygon(p,new[]{new Vector2(0,.27f),new Vector2(.25f,-.20f),new Vector2(-.25f,-.20f)});
        else if(index==3){Stroke(p,new Vector2(-.22f,-.22f),new Vector2(.22f,.22f));Stroke(p,new Vector2(-.22f,.22f),new Vector2(.22f,-.22f));}
        else if(index==4)
        {
            for(int n=-1;n<=1;n++)Stroke(p,new Vector2(-.24f,n*.12f),new Vector2(.24f,n*.12f));
        }
        else
        {
            for(int n=0;n<4;n++)
            {float a=n*Mathf.PI/4f;Stroke(p,new Vector2(-Mathf.Sin(a)*.24f,-Mathf.Cos(a)*.24f),new Vector2(Mathf.Sin(a)*.24f,Mathf.Cos(a)*.24f));}
        }
    }
    Vector3 Floor(Vector3 position)
    {
        float closest=2.5f,height=position.y;
        foreach(var hit in Physics.RaycastAll(position+Vector3.up*5f,Vector3.down,9f,~0,QueryTriggerInteraction.Ignore))
            if(hit.collider && !hit.collider.transform.IsChildOf(transform) && (!hero || !hit.collider.transform.IsChildOf(hero.transform)) && hit.normal.y>.6f)
            {float difference=Mathf.Abs(hit.point.y-position.y);if(difference<closest){closest=difference;height=hit.point.y;}}
        position.y=height;return position;
    }
    static Material MakeMaterial(string name,Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");if(!shader)return null;
        var m=new Material(shader){name=name,color=color};if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.15f);return m;
    }
    Transform Piece(Transform parent,PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material material,bool solid)
    {
        var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;obj.transform.localScale=scale;
        if(material)obj.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid){var col=obj.GetComponent<Collider>();if(col){col.enabled=false;Destroy(col);}}
        return obj.transform;
    }
    void OnGUI()
    {
        if(!hero || hero.IsDead || hero.UiInputBlocked || AadthiGameSettings.MenuVisible)return;
        float width=Mathf.Min(820f,Screen.width-30f);
        if(Time.unscaledTime<hintUntil)
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.16f,width,65f),"கல்வெட்டு: "+Inscription,17);
        if(Time.unscaledTime<feedbackUntil && !string.IsNullOrEmpty(feedback))
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-170f,width,44f),feedback,17);
        if(Solved)return;
        if(NearPuzzle(5f))
            AadthiTamilGUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-110f,width,44f),"கற்களை மிதியுங்கள் ("+step+"/"+Sequence.Length+")  •  கதவு அருகில் [F] கல்வெட்டு",17);
        else if(door && door.CanInteract())
            AadthiTamilGUI.Box(new Rect((Screen.width-450f)*.5f,Screen.height-110f,450f,45f),"[F] வாயிலின் கல்வெட்டைப் படியுங்கள்",17);
    }
    void OnDestroy()
    {
        if(assembly)Destroy(assembly);if(stone)Destroy(stone);if(darkStone)Destroy(darkStone);if(bronze)Destroy(bronze);if(activeStone)Destroy(activeStone);
    }
}
