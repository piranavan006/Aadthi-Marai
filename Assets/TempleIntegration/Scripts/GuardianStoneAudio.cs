using UnityEngine;

// Small positional cues shared by the guardian gait and combat sequence.
public static class GuardianStoneAudio
{
    public enum Cue { Footstep, Windup, Impact, Break }
    static readonly AudioClip[] clips = new AudioClip[4];
    static readonly string[] paths = {
        "GuardianAudio/StoneFootstep", "GuardianAudio/StoneSwing",
        "GuardianAudio/StoneImpact", "GuardianAudio/StoneBreak"
    };
    static readonly float[] volumes = { .55f, .52f, .8f, .85f };

    public static void Play(Transform source, Cue cue)
    {
        if (!source) return;
        int index = (int)cue;
        if (index < 0 || index >= clips.Length) return;
        if (!clips[index]) clips[index] = Resources.Load<AudioClip>(paths[index]);
        if (clips[index]) AudioSource.PlayClipAtPoint(clips[index], source.position, volumes[index]);
    }
}
