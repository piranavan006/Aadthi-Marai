using UnityEngine;

[RequireComponent(typeof(AudioSource)),DisallowMultipleComponent]
public sealed class AadthiBackgroundAudioGain : MonoBehaviour
{
    // Unity's source volume ends at 1. The background slider's additional
    // 100–150% range is applied to its audio samples on the audio thread.
    volatile float boost=1f;
    public float Boost
    {
        get=>boost;
        set=>boost=value<1f?1f:value>1.5f?1.5f:value;
    }

    void OnAudioFilterRead(float[] data,int channels)
    {
        float gain=boost;
        if(gain<=1f)return;
        for(int i=0;i<data.Length;i++)data[i]*=gain;
    }
}
