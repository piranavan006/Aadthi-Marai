Shader "Jungle/FlowingWater" {
 Properties {
 _BaseColor("Deep water",Color)=(.025,.14,.12,1)
 _ShallowColor("Shallow water",Color)=(.18,.34,.24,1)
 _FoamColor("Foam",Color)=(.8,.86,.78,1)
 _Waterfall("River 0 / waterfall 1 / foam 2",Float)=0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
 struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float fog:TEXCOORD2; };
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor, _ShallowColor, _FoamColor; float _Waterfall;
 CBUFFER_END
 float hash21(float2 p) { p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
 float noise(float2 p) { float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y); }
 float fbm(float2 p) { return noise(p)*.57+noise(p*2.07+8)*.28+noise(p*4.19+13)*.15; }
 V vert(A v) { V o; o.world=TransformObjectToWorld(v.positionOS.xyz);if(_Waterfall<.5)o.world.y+=sin(o.world.x*2.7+o.world.z*1.8+_Time.y*2.2)*.027+sin(o.world.z*4.4+_Time.y*3)*.017;o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o; }
 half4 frag(V i):SV_Target {
 float time=_Time.y;
 if(_Waterfall>1.5) {float2 p=(i.uv-.5)*2;float radius=length(p);float n=fbm(p*9-float2(0,time*.7));float rings=pow(saturate(.5+.5*sin(radius*37-time*3+n*6)),4);float foam=smoothstep(.23,.67,n)*(1-smoothstep(.25,1,radius));return half4(MixFog(_FoamColor.rgb,i.fog),saturate((foam*.7+rings*.17)*(1-smoothstep(.75,1,radius))));}
 if(_Waterfall>.5) {float2 p=float2(i.uv.x*21,i.uv.y*3+time*1.7);float streak=fbm(p)+noise(p*float2(4,.5))*.28;float breakup=fbm(float2(i.uv.x*9,i.uv.y*15+time*6));float edge=smoothstep(0,.12,i.uv.x)*(1-smoothstep(.88,1,i.uv.x));float alpha=edge*smoothstep(.19,.67,streak)*(.68+breakup*.32);float3 col=lerp(float3(.32,.48,.44),_FoamColor.rgb,saturate(streak*.95+i.uv.y*.18));return half4(MixFog(col,i.fog),alpha);}
 float2 screen=GetNormalizedScreenSpaceUV(i.positionCS);
 float sceneDepth=LinearEyeDepth(SampleSceneDepth(screen),_ZBufferParams);
 float depth=max(0,sceneDepth+TransformWorldToView(i.world).z);
 float2 p=i.world.xz;float a=fbm(p*2.5+float2(time*.24,time*1.2));float b=fbm(p*4.7+float2(-time*.18,time*.9));
 float3 N=normalize(float3((a-.5)*.12,1,(b-.5)*.12));float3 view=GetWorldSpaceNormalizeViewDir(i.world);
 float fresnel=.025+.975*pow(1-saturate(dot(N,view)),5);
 float3 bed=SampleSceneColor(saturate(screen+N.xz*.012*saturate(depth*3)));
 float3 tint=lerp(_ShallowColor.rgb,_BaseColor.rgb,1-exp(-depth*.8));
 float3 transmitted=lerp(bed,tint,(1-exp(-depth*.85))*.83+.1);
 float3 reflected=GlossyEnvironmentReflection(reflect(-view,N),i.world,.15,1,screen);
 Light sun=GetMainLight();float3 H=normalize(sun.direction+view);float spec=pow(saturate(dot(N,H)),160)*.65;
 float3 col=lerp(transmitted,reflected,saturate(fresnel*.8+.06))+sun.color*spec;
 float shore=1-smoothstep(.015,.2,depth);float foam=shore*smoothstep(.52,.75,fbm(p*8+float2(time*.1,time*1.4)))*.5;
 float current=smoothstep(.63,.8,fbm(float2(p.x*6,p.y*.9+time*1.1)))*.12;
 col+=current*float3(.25,.3,.26);
 return half4(MixFog(lerp(col,_FoamColor.rgb,foam),i.fog),.98);
 }
 ENDHLSL
 }
 }
}
