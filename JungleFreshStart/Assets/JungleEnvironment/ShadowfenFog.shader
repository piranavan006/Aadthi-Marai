Shader "Jungle/BoundedShadowfenMist" {
 Properties { _FogColor("Mist colour",Color)=(.18,.32,.39,1) _Density("Density",Float)=.035 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+100" "RenderType"="Transparent" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Front
 ZWrite Off
 ZTest Always
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 struct A { float4 p:POSITION; };
 struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;};
 CBUFFER_START(UnityPerMaterial)
 float4 _FogColor;float _Density;
 CBUFFER_END
 V vert(A v){V o;o.world=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.world);return o;}
 float hash(float3 p){return frac(sin(dot(p,float3(12.9898,78.233,43.231)))*43758.5453);}
 float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);float a=lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y);float b=lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y);return lerp(a,b,f.z);}
 half4 frag(V i):SV_Target {
 float3 origin=_WorldSpaceCameraPos;float3 dir=normalize(i.world-origin);
 float3 inverse=rcp(dir+1e-7);float3 t0=(float3(-130,-1,-50)-origin)*inverse;float3 t1=(float3(-50,29,70)-origin)*inverse;
 float3 lo=min(t0,t1),hi=max(t0,t1);float nearT=max(0,max(lo.x,max(lo.y,lo.z)));float farT=min(hi.x,min(hi.y,hi.z));
 float2 screen=GetNormalizedScreenSpaceUV(i.p);float depth=SampleSceneDepth(screen);
 #if !UNITY_REVERSED_Z
 depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
 #endif
 float3 scene=ComputeWorldSpacePosition(screen,depth,UNITY_MATRIX_I_VP);farT=min(farT,distance(origin,scene));
 if(farT<=nearT)return 0;
 float stepLength=(farT-nearT)/16;float extinction=0;float beam=0;
 for(int j=0;j<16;j++){float3 p=origin+dir*(nearT+(j+.5)*stepLength);float edge=min(min(p.x+130,-50-p.x),min(p.z+50,70-p.z));float fade=smoothstep(0,12,edge)*(1-smoothstep(14,28,p.y))*smoothstep(-1,0,p.y);float n=noise(p*.18+float3(_Time.y*.025,0,_Time.y*.015));float d=_Density*exp(-max(p.y,0)*.085)*(.55+n*.75)*fade;extinction+=d*stepLength;beam+=pow(saturate(sin(p.x*.42+p.z*.2)),16)*d*stepLength;}
 float alpha=1-exp(-extinction);return half4(_FogColor.rgb+float3(.15,.22,.28)*beam*.7,alpha);
 }
 ENDHLSL
 }
 }
}
