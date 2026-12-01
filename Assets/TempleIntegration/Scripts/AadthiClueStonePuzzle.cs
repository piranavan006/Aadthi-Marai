using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Three matching stones unlock the first fragment in the northeast chamber.
public sealed class AadthiClueStonePuzzle : MonoBehaviour
{
    static readonly Vector3[] Sources={new Vector3(-108f,1.56f,510.4f),new Vector3(-104f,1.56f,510.4f),new Vector3(-100f,1.56f,510.4f)};
    static readonly Vector3[] Slots={new Vector3(-93.65f,2.08f,514.55f),new Vector3(-93.65f,2.08f,515.5f),new Vector3(-93.65f,2.08f,516.45f)};
    readonly GameObject[] stones=new GameObject[3];
    readonly bool[] placed=new bool[3];
    readonly List<Mesh> meshes=new List<Mesh>();
    AadthiHeroMovement hero;
    AadthiMapController map;
    Material stone, inset, recess;
    Transform carryAnchor;
    int carried=-1, completed;
    float messageUntil, enteredAt=-1f;
    string message="";
    public bool Solved => completed==3;
    public int Carried => carried;
    public int Completed => completed;
    public static bool IsCarryingStone { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCarry(){IsCarryingStone=false;}

    void Start()
    {
        hero=FindFirstObjectByType<AadthiHeroMovement>();map=FindFirstObjectByType<AadthiMapController>();
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        stone=new Material(shader){color=new Color(.34f,.31f,.25f)};
        inset=new Material(shader){color=new Color(.57f,.42f,.20f)};
        recess=new Material(shader){color=new Color(.075f,.064f,.05f)};
        var holder=new GameObject("Carried puzzle stone");holder.transform.SetParent(transform,false);carryAnchor=holder.transform;
        for(int i=0;i<3;i++)
        {
            var stand=GameObject.CreatePrimitive(PrimitiveType.Cube);stand.name="Stone fragment plinth";stand.transform.SetParent(transform,false);
            stand.transform.position=Sources[i]-Vector3.up*.35f;stand.transform.localScale=new Vector3(.72f,.42f,.72f);stand.GetComponent<Renderer>().sharedMaterial=stone;
            var socket=Shape("Matching socket",i,Slots[i],recess,.62f,.035f);socket.transform.SetParent(transform,true);
            stones[i]=Shape("Loose stone "+(i+1),i,Sources[i],stone,.48f,.15f);stones[i].transform.SetParent(transform,true);
            var symbol=Shape("Carved shape",i,Sources[i]+Vector3.up*.081f,inset,.31f,.012f);symbol.transform.SetParent(stones[i].transform,true);
        }
    }
    GameObject Shape(string name,int kind,Vector3 position,Material material,float width,float height)
    {
        int sides=kind==0?3:kind==1?4:12;
        var vertices=new Vector3[sides*2+2];var triangles=new List<int>();
        vertices[sides*2]=new Vector3(0,-height*.5f,0);vertices[sides*2+1]=new Vector3(0,height*.5f,0);
        for(int i=0;i<sides;i++){
            float a=2f*Mathf.PI*i/sides+(kind==1?Mathf.PI*.25f:0f);
            var p=new Vector3(Mathf.Cos(a)*width*.5f,0,Mathf.Sin(a)*width*.5f);
            vertices[i]=p+Vector3.down*height*.5f;vertices[i+sides]=p+Vector3.up*height*.5f;
            int n=(i+1)%sides;
            triangles.AddRange(new[]{sides*2,i,n,sides*2+1,n+sides,i+sides,i,i+sides,n,n,i+sides,n+sides});
        }
        var mesh=new Mesh{name=name+" mesh"};mesh.vertices=vertices;mesh.triangles=triangles.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.position=position;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return go;
    }
    void Update()
    {
        if(!hero)hero=FindFirstObjectByType<AadthiHeroMovement>();
        if(!hero || hero.IsDead || hero.UiInputBlocked || (map && map.IsOpen) || !AadthiClueChamberDoor.IsBroken)return;
        var p=hero.transform.position;
        bool inside=p.x>-112.8f && p.x< -91.2f && Mathf.Abs(p.z-515.5f)<10f && Mathf.Abs(p.y-1f)<3f;
        if(!inside)return;
        if(enteredAt<0f)enteredAt=Time.time;
        if(carried>=0 && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame){message="வாளை எடுக்கும் முன் கல்லை வைக்கவும்.";messageUntil=Time.time+2.5f;}
        if(Solved || Keyboard.current==null || !Keyboard.current.fKey.wasPressedThisFrame)return;
        if(carried<0){int i=Nearest(Sources,p,false);if(i>=0)Pick(i);}
        else {int i=Nearest(Slots,p,true);if(i>=0)Place(i);}
    }
    static float Horizontal(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
    int Nearest(Vector3[] points,Vector3 p,bool slots)
    {
        int result=-1;float best=slots?2f:1.65f;
        for(int i=0;i<3;i++){if(placed[i])continue;float d=Horizontal(p,points[i]);if(d<best){best=d;result=i;}}
        return result;
    }
    public bool Pick(int index)
    {
        if(index<0 || index>=3 || carried>=0 || placed[index] || Solved || !stones[index])return false;
        if(hero && (hero.IsKatanaDrawn || hero.IsKatanaBusy)){message="கல்லை எடுக்கும் முன் E அழுத்தி வாளை உறையில் இடவும்.";messageUntil=Time.time+3f;return false;}
        carried=index;IsCarryingStone=true;stones[index].transform.SetParent(carryAnchor,true);
        message="கல்லைப் பொருந்தும் வடிவமுள்ள பீடத்திற்குக் கொண்டு செல்லவும்.";messageUntil=Time.time+3f;return true;
    }
    public bool Place(int slot)
    {
        if(slot<0 || slot>=3 || carried<0 || placed[slot] || Solved)return false;
        if(slot!=carried){message="இந்தக் கல் பொருந்தவில்லை. வேறொரு வடிவத்தை முயற்சிக்கவும்.";messageUntil=Time.time+2.5f;return false;}
        stones[carried].transform.SetParent(transform,true);stones[carried].transform.position=Slots[slot]+Vector3.up*.10f;
        stones[carried].transform.rotation=Quaternion.identity;placed[slot]=true;carried=-1;IsCarryingStone=false;completed++;
        message=Solved?"தரை உடைகிறது. பின்னால் ஒரு துண்டு மேலே வருகிறது.":"கல் பொருந்திவிட்டது.";messageUntil=Time.time+(Solved?5f:3f);return true;
    }
    void LateUpdate()
    {
        if(carried<0 || !hero || !carryAnchor)return;
        var hand=hero.animator && hero.animator.isHuman?hero.animator.GetBoneTransform(HumanBodyBones.RightHand):null;
        carryAnchor.SetPositionAndRotation(hand?hand.position+hero.transform.forward*.08f:hero.transform.position+Vector3.up*1.1f,hero.transform.rotation);
        if(stones[carried])stones[carried].transform.localPosition=Vector3.zero;
    }
    void OnGUI()
    {
        if(!hero || hero.IsDead || hero.UiInputBlocked || !AadthiClueChamberDoor.IsBroken || (map && map.IsOpen))return;
        var p=hero.transform.position;if(p.x<=-112.8f || p.x>=-91.2f || Mathf.Abs(p.z-515.5f)>=10f || Mathf.Abs(p.y-1f)>=3f)return;
        string hint=Time.time<messageUntil?message:!Solved && enteredAt>=0 && Time.time-enteredAt<7f?"மூன்று கற்களையும் பீடத்தின் வடிவங்களுடன் பொருத்தவும்.":"";
        if(!Solved && carried<0 && Nearest(Sources,p,false)>=0)hint=hero.IsKatanaDrawn?"[E] வாளை உறையில் இட்டுக் கல்லை எடுக்கவும்":hero.IsKatanaBusy?"கல்லை எடுக்கச் சிறிது காத்திருக்கவும்":"[F] கல்லை எடுக்கவும்";
        else if(!Solved && carried>=0 && Nearest(Slots,p,true)>=0)hint="[F] கல்லைப் பீடத்தில் பொருத்தவும்";
        if(!string.IsNullOrEmpty(hint)){float w=Mathf.Min(600f,Screen.width-20f);AadthiTamilGUI.Box(new Rect((Screen.width-w)*.5f,Screen.height-150f,w,44f),hint);}
    }
    void OnDestroy(){if(carried>=0)IsCarryingStone=false;foreach(var mesh in meshes)if(mesh)Destroy(mesh);if(stone)Destroy(stone);if(inset)Destroy(inset);if(recess)Destroy(recess);}
}
