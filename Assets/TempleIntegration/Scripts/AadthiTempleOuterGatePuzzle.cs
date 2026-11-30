using UnityEngine;
using UnityEngine.InputSystem;

// Four rotating symbols on the southern outer gate. The clues are shown while
// the player is at the gate; no knowledge from a later room is required.
public sealed class AadthiTempleOuterGatePuzzle : MonoBehaviour
{
    static readonly string[] Symbols={"ஆறு","சூரியன்","நிலவு","பாம்பு"};
    static readonly int[] Answer={0,1,2,3};
    readonly int[] dials={2,3,1,0};
    AadthiTempleDoor door;
    AadthiHeroMovement hero;
    AadthiFollowCamera follow;
    bool opened, oldHeroBlock, oldCameraBlock;
    float ignoreUntil, noticeUntil;
    string notice;
    public bool Solved { get; private set; }
    public bool IsOpen => opened;
    void Awake(){door=GetComponent<AadthiTempleDoor>();}
    public void Open()
    {
        if(Solved || opened)return;
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(!hero || hero.IsDead || hero.UiInputBlocked)return;
        oldHeroBlock=hero.UiInputBlocked;hero.UiInputBlocked=true;
        follow=hero.view?hero.view.GetComponent<AadthiFollowCamera>():null;
        if(follow){oldCameraBlock=follow.UiInputBlocked;follow.UiInputBlocked=true;}
        opened=true;ignoreUntil=Time.unscaledTime+.2f;
    }
    void Update()
    {
        if(!opened)return;
        if(!hero || hero.IsDead){Close();return;}
        var k=Keyboard.current;if(k==null || Time.unscaledTime<ignoreUntil)return;
        if(k.digit1Key.wasPressedThisFrame)dials[0]=(dials[0]+1)%Symbols.Length;
        if(k.digit2Key.wasPressedThisFrame)dials[1]=(dials[1]+1)%Symbols.Length;
        if(k.digit3Key.wasPressedThisFrame)dials[2]=(dials[2]+1)%Symbols.Length;
        if(k.digit4Key.wasPressedThisFrame)dials[3]=(dials[3]+1)%Symbols.Length;
        if(k.backspaceKey.wasPressedThisFrame){Close();return;}
        if(k.fKey.wasPressedThisFrame)Submit();
    }
    void Submit()
    {
        for(int i=0;i<Answer.Length;i++)if(dials[i]!=Answer[i])
        {
            notice="பூட்டு திறக்கவில்லை. நான்கு குறிப்புகளையும் மீண்டும் யோசிக்கவும்.";noticeUntil=Time.unscaledTime+3f;return;
        }
        Solved=true;Close();if(door)door.OpenForMission();
    }
    void Close()
    {
        if(!opened)return;opened=false;
        if(hero && !hero.IsDead)hero.UiInputBlocked=oldHeroBlock;
        if(follow && hero && !hero.IsDead)
        {
            follow.UiInputBlocked=oldCameraBlock;
            if(!oldCameraBlock && !oldHeroBlock && Application.isFocused)follow.CaptureCursor();
        }
    }
    void OnDisable(){Close();}
    void OnGUI()
    {
        if(!opened)
        {
            if(!Solved && door && door.CanInteract())
            {
                if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
                if(hero && !hero.IsDead && !hero.UiInputBlocked)
                    AadthiTamilGUI.Box(new Rect(Screen.width*.5f-220,Screen.height-105,440,42),"[F] வெளிவாயில் பூட்டைப் பாருங்கள்");
            }
            return;
        }
        if(!hero)return;
        float w=Mathf.Min(780f,Screen.width-40f),h=Mathf.Min(430f,Screen.height-40f),x=(Screen.width-w)*.5f,y=(Screen.height-h)*.5f;
        GUI.Box(new Rect(x,y,w,h),"");
        var title=new GUIStyle(GUI.skin.label){fontSize=22,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=true};
        var text=new GUIStyle(GUI.skin.label){fontSize=17,alignment=TextAnchor.MiddleCenter,wordWrap=true};
        AadthiTamilGUI.Label(new Rect(x+20,y+15,w-40,35),"வெளிவாயில்: நான்கு காவலர்கள்",22);
        AadthiTamilGUI.Label(new Rect(x+36,y+57,w-72,130),"இரு கரைகளுக்கு இடையில் இருப்பவர் முதலில்.\nநிழல் தரும் ஒளி, இரவின் காவலருக்கு முன் வரும்.\nகால்கள் இல்லாதவர் அனைவருக்கும் பின்னால் வருவார்.\nநான்கு காவலர்களையும் இடமிருந்து வலமாக வரிசைப்படுத்துங்கள்.",17);
        float cw=(w-80f)/4f;
        for(int i=0;i<4;i++)AadthiTamilGUI.Box(new Rect(x+40+i*cw,y+195,cw-8,55),(i+1)+"\n"+Symbols[dials[i]],16);
        AadthiTamilGUI.Label(new Rect(x+25,y+270,w-50,55),"[1] [2] [3] [4] குறிகளை மாற்ற  |  [F] திறக்க  |  [BACKSPACE] வெளியேற",17);
        if(Time.unscaledTime<noticeUntil)AadthiTamilGUI.Label(new Rect(x+25,y+340,w-50,40),notice,17);
    }
}
