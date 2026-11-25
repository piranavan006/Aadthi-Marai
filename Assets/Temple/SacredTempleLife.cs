using UnityEngine;

public class SacredTempleLife : MonoBehaviour
{
    public Light[] lamps;
    float[] levels;
    void Start(){levels=new float[lamps.Length];for(int i=0;i<lamps.Length;i++)if(lamps[i])levels[i]=lamps[i].intensity;}
    void Update(){for(int i=0;i<lamps.Length;i++)if(lamps[i])lamps[i].intensity=levels[i]*(.93f+.07f*Mathf.PerlinNoise(i*1.7f,Time.time*2));}
}
