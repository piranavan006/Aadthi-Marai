#ifndef JUNGLE_TREE_WIND_INCLUDED
#define JUNGLE_TREE_WIND_INCLUDED
float _TreeRootY;
float _TreeHeight;
float _TreePhase;
float _TreeFlex;
float _LeafFlutter;
float2 JungleWindDirection(){return normalize(float2(.85,.42));}
float JungleWindGust(){return .65*sin(_Time.y*.85+_TreePhase)+.35*sin(_Time.y*1.43+_TreePhase*.7);}
float3 JungleWindPosition(float3 p)
{
 float3 w=TransformObjectToWorld(p);
 float height=saturate((w.y-_TreeRootY)/max(_TreeHeight,1));
 float sway=_TreeFlex*height*height*JungleWindGust();
 float flutter=_LeafFlutter*height*sin(_Time.y*3.1+w.x*.61+w.z*.47)*sin(_Time.y*2.3+w.y*.8);
 w.xz+=JungleWindDirection()*sway+float2(flutter,flutter*.45);
 w.y+=flutter*.2;
 return TransformWorldToObject(w);
}
float3 JungleWindNormal(float3 p,float3 n)
{
 float3 w=TransformObjectToWorld(p);
 float height=saturate((w.y-_TreeRootY)/max(_TreeHeight,1));
 float slope=2*_TreeFlex*height*JungleWindGust()/max(_TreeHeight,1);
 float3 worldNormal=TransformObjectToWorldNormal(n);
 worldNormal.y-=dot(worldNormal.xz,JungleWindDirection())*slope;
 return normalize(TransformWorldToObjectNormal(normalize(worldNormal)));
}
#endif
