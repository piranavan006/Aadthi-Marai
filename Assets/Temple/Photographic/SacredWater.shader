Shader "Temple/Living Water" {
 Properties{_Tint("Water tint",Color)=(.08,.35,.30,.72) _Fall("Waterfall",Float)=0}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass{
   Tags{"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float fog:TEXCOORD2;};
   CBUFFER_START(UnityPerMaterial)float4 _Tint;float _Fall;CBUFFER_END
   V vert(A i){V o;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);o.uv=i.uv;o.fog=ComputeFogFactor(o.p.z);return o;}
   half4 frag(V i):SV_Target{float ripple=sin(i.w.x*1.6+_Time.y*.7)*sin(i.w.z*1.7-_Time.y*.8);float streak=pow(saturate(sin(i.uv.x*163+sin(i.uv.x*49)*8)),5);float flow=.55+.45*sin(i.uv.y*67+_Time.y*8+i.uv.x*19);float3 c=lerp(_Tint.rgb+(.03+ripple*.018),float3(.55,.75,.69)*(streak*.6+flow*.4),_Fall);return half4(MixFog(c,i.fog),lerp(_Tint.a,.38+streak*.45,_Fall));}
   ENDHLSL
  }
 }
}
