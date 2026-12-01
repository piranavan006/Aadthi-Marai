using UnityEngine;

// Shared, positional one-shot effects. Clips are created once, not per enemy.
// AudioListener.volume remains the game's master-volume control.
public static class AadthiEncounterAudio
{
    public enum Cue { MetalStone, BoneHit, BoneRise, GateClose, GateOpen, StoneTurn, StoneBridge, StoneBreak, WoodBreak, BoneDeath }
    static readonly AudioClip[] clips = new AudioClip[10];

    static AudioClip Load(Cue cue)
    {
        string[] names={"SwordImpact","BoneHit","BoneRise","GateClose","GateOpen",
                        "StoneMove","StoneMove","StoneImpact","WoodBreak","BoneDeath"};
        return Resources.Load<AudioClip>("RealisticSfx/"+names[(int)cue]);
    }

    public static void Prewarm()
    {
        for (int i=0;i<clips.Length;i++) if(!clips[i]) clips[i]=Load((Cue)i) ?? Build((Cue)i);
    public enum Cue { MetalStone, BoneHit, BoneRise, GateClose, GateOpen, StoneTurn, StoneBridge, StoneBreak, WoodBreak }
    static readonly AudioClip[] clips = new AudioClip[9];

    public static void Prewarm()
    {
        for (int i=0;i<clips.Length;i++) if(!clips[i]) clips[i]=Build((Cue)i);
    }

    public static void Play(Vector3 position,Cue cue,float volume=1f)
    {
        int i=(int)cue;
        if(i<0 || i>=clips.Length)return;
        if(!clips[i])clips[i]=Load(cue) ?? Build(cue);
        if(!clips[i])clips[i]=Build(cue);
        var obj=new GameObject("Encounter sound - "+cue);
        obj.transform.position=position;
        var source=obj.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=.85f;
        source.minDistance=5f;source.maxDistance=48f;source.rolloffMode=AudioRolloffMode.Linear;
        source.volume=Mathf.Clamp01(volume);source.pitch=Random.Range(.94f,1.06f);
        source.clip=clips[i];source.Play();
        Object.Destroy(obj,clips[i].length/source.pitch+.15f);
    }

    static AudioClip Build(Cue cue)
    {
        const int rate=22050;
        float duration=cue==Cue.BoneRise?1.45f:cue==Cue.StoneBridge?2.1f:
            cue==Cue.GateClose||cue==Cue.GateOpen?1.15f:cue==Cue.StoneBreak||cue==Cue.WoodBreak?1.6f:.65f;
        var data=new float[Mathf.CeilToInt(rate*duration)];
        var random=new System.Random(2107+(int)cue*131);
        float bass=0f,mid=0f;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate,p=t/duration;
            float n=(float)random.NextDouble()*2f-1f;
            bass+=(n-bass)*.025f;mid+=(n-mid)*.18f;
            float fade=Mathf.Clamp01(t/.04f)*Mathf.Clamp01((duration-t)/.10f);
            float click=Mathf.Exp(-t*16f), body=Mathf.Exp(-t*4.5f);
            float pulse=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*23f)),8f);
            float value;
            switch(cue)
            {
                case Cue.MetalStone:
                    value=(n*.32f+mid*.32f)*click + Mathf.Sin(t*2f*Mathf.PI*610f)*Mathf.Exp(-t*9f)*.18f + bass*body*.7f;break;
                case Cue.BoneHit:
                    value=(n*.28f+mid*.55f)*click + Mathf.Sin(t*2f*Mathf.PI*205f)*body*.13f;break;
                case Cue.BoneRise:
                    value=(bass*.85f+mid*.28f+ n*.13f*pulse)*fade*(.65f+.35f*Mathf.Sin(Mathf.PI*p));break;
                case Cue.GateClose:
                case Cue.GateOpen:
                    float creak=Mathf.Sin(2f*Mathf.PI*(58f*t+2.5f*Mathf.Sin(t*2.8f)))*.09f;
                    float end=cue==Cue.GateClose?Mathf.Exp(-Mathf.Abs(t-duration*.78f)*20f):0f;
                    value=(bass*1.05f+mid*.22f*(.4f+pulse)+creak)*fade+end*(bass*.9f+mid*.5f);break;
                case Cue.StoneTurn:
                    value=(bass*.9f+mid*(.22f+.15f*pulse))*fade;break;
                case Cue.StoneBridge:
                    value=(bass*1.35f+mid*(.20f+.22f*pulse))*fade;break;
                case Cue.WoodBreak:
                    float splinters=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*43f+Mathf.Sin(t*8f))),12f);
                    value=(bass*1.05f+mid*(.2f+.65f*splinters)+n*.3f*splinters)*Mathf.Exp(-t*1.3f)*fade;break;
                default:
                    value=(bass*1.4f+mid*(.28f+.3f*pulse)+n*.12f*pulse)*Mathf.Exp(-t*1.5f)*fade;break;
            }
            data[i]=Mathf.Clamp(value,-.85f,.85f);
        }
        var clip=AudioClip.Create("Encounter "+cue,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
}
