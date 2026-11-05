#ifndef JUNGLE_SWIM_DEFORM_INCLUDED
#define JUNGLE_SWIM_DEFORM_INCLUDED
// Shared by the lit, shadow, depth and depth-normal passes, so silhouettes agree.
float3 JungleSwimPosition(float3 p)
{
 float phase=unity_ObjectToWorld._m03*.61+unity_ObjectToWorld._m23*.37;
 float tail=saturate((-p.z-.05)/1.22);
 float body=1-smoothstep(.2,.75,p.z);
 p.x+=.17*pow(tail,1.65)*sin(_Time.y*3.8-tail*5+phase);
 p.x+=.012*body*sin(_Time.y*2.1+phase);
 p.y+=.004*body*sin(_Time.y*2.2+phase)*saturate(p.y*7);
 return p;
}
float3 JungleSwimNormal(float3 p,float3 n)
{
 float h=.005;
 float slope=(JungleSwimPosition(p+float3(0,0,h)).x-JungleSwimPosition(p-float3(0,0,h)).x)/(2*h);
 return normalize(float3(n.x,n.y,n.z-slope*n.x));
}
#endif
