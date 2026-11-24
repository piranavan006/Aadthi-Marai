#ifndef TEMPLE_JUNGLE_WIND_INCLUDED
#define TEMPLE_JUNGLE_WIND_INCLUDED
// One shared clock/direction; object-position phases keep trees out of lockstep.
float4 _TempleJungleWind;
float4 _TempleJungleWindDetail;
float3 TempleWindPositionOS(float3 positionOS)
{
    float3 p=TransformObjectToWorld(positionOS);
    float3 origin=TransformObjectToWorld(float3(0,0,0));
    float phase=dot(origin.xz,float2(.037,.061));
    float t=_TempleJungleWind.w;
    float height=saturate((p.y-_PlantRootY)/max(_PlantWindHeight,.1));
    float anchored=height*height;
    float gust=1+_TempleJungleWindDetail.x*sin(t*.31+phase*.23);
    float sway=sin(t*.83+phase)*.72+sin(t*1.37+phase*.71)*.28;
    float amount=_TempleJungleWind.z*_PlantWindAmplitude*anchored*gust;
    float2 dir=_TempleJungleWind.xy;
    p.xz+=dir*(sway*amount);
    p.xz+=float2(-dir.y,dir.x)*(sin(t*.61+phase+1.4)*amount*.27);
    float flutter=sin(t*4.1+dot(p,float3(1.3,2.1,.7)))*sin(t*2.7+phase+p.z);
    p.xz+=float2(-dir.y,dir.x)*flutter*_PlantFlutter*_TempleJungleWindDetail.y*_TempleJungleWind.z*anchored;
    return TransformWorldToObject(p);
}
#endif
