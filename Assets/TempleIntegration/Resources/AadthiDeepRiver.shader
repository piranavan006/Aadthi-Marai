Shader "Aadthi/DeepFlowingRiver" {
 Properties {
 _BaseColor("Deep water",Color)=(.025,.14,.12,1)
 _ShallowColor("Shallow water",Color)=(.18,.34,.24,1)
 _FoamColor("Foam",Color)=(.8,.86,.78,1)
 _Waterfall("River 0 / waterfall 1 / foam 2",Float)=0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 Blend One Zero
 ZWrite On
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
 V vert(A v) { V o; o.world=TransformObjectToWorld(v.positionOS.xyz);if(_Waterfall<.5)o.world.y+=.10+.025*sin(o.world.x*.42+o.world.z*.17-_Time.y*1.3)+.012*sin(o.world.z*.65-o.world.x*.21-_Time.y*1.8);o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o; }
 half4 frag(V i):SV_Target {
 float time=_Time.y;
 if(_Waterfall>1.5) {float2 p=(i.uv-.5)*2;float radius=length(p);float n=fbm(p*9-float2(0,time*.7));float rings=pow(saturate(.5+.5*sin(radius*37-time*3+n*6)),4);float foam=smoothstep(.23,.67,n)*(1-smoothstep(.25,1,radius));return half4(MixFog(_FoamColor.rgb,i.fog),saturate((foam*.7+rings*.17)*(1-smoothstep(.75,1,radius))));}
 if(_Waterfall>.5) {float2 p=float2(i.uv.x*21,i.uv.y*3+time*1.7);float streak=fbm(p)+noise(p*float2(4,.5))*.28;float breakup=fbm(float2(i.uv.x*9,i.uv.y*15+time*6));float edge=smoothstep(0,.12,i.uv.x)*(1-smoothstep(.88,1,i.uv.x));float alpha=edge*smoothstep(.19,.67,streak)*(.68+breakup*.32);float3 col=lerp(float3(.32,.48,.44),_FoamColor.rgb,saturate(streak*.95+i.uv.y*.18));return half4(MixFog(col,i.fog),alpha);}
 float2 screen=GetNormalizedScreenSpaceUV(i.positionCS);
 float sceneDepth=LinearEyeDepth(SampleSceneDepth(screen),_ZBufferParams);
 float depth=max(0,sceneDepth+TransformWorldToView(i.world).z);
 float2 p=i.world.xz;
 float south=abs(p.y-175),north=abs(p.y-725),west=abs(p.x+559),east=abs(p.x-39);
 float nearest=min(min(south,north),min(west,east));
 float2 flow=nearest==south?float2(-1,0):nearest==north?float2(1,0):nearest==west?float2(0,1):float2(0,-1);
 float2 across=float2(-flow.y,flow.x);
 float along=dot(p,flow),side=dot(p,across);
 float slow=fbm(float2(along*.18-time*.24,side*.48));
 float ripple=fbm(float2(along*.38-time*.72,side*2.2));
 float detail=fbm(float2(along*.75-time*1.15,side*4.5));
 float3 N=normalize(float3(across.x*(ripple-.5)*.11+flow.x*(detail-.5)*.04,1,across.y*(ripple-.5)*.11+flow.y*(detail-.5)*.04));
 float3 view=GetWorldSpaceNormalizeViewDir(i.world);
 float fresnel=pow(1-saturate(dot(N,view)),4);
 float3 tint=lerp(_BaseColor.rgb,_ShallowColor.rgb,saturate(.16+slow*.35));
 float3 reflected=GlossyEnvironmentReflection(reflect(-view,N),i.world,.32,1,screen);
 Light sun=GetMainLight();float3 H=normalize(sun.direction+view);float spec=pow(saturate(dot(N,H)),120)*.18;
 float3 col=lerp(tint,reflected,saturate(.035+fresnel*.30))+sun.color*spec;
 float streak=smoothstep(.68,.82,ripple)*smoothstep(.52,.70,detail)*.10;
 col=lerp(col,_FoamColor.rgb,streak);
 return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }
 }
}
