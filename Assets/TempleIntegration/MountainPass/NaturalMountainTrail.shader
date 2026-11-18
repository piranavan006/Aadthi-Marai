Shader "Jungle/Natural Mountain Trail"
{
    Properties
    {
        _BaseMap("Earth and gravel", 2D) = "white" {}
        _BaseColor("Weathered earth tint", Color) = (.65,.55,.4,1)
        _Scale("Repeats per metre", Float) = .38
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Scale;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; half fog:TEXCOORD2; half4 color:COLOR; };
            V Vert(A a)
            {
                V o; VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);
                o.p=p.positionCS; o.world=p.positionWS; o.normal=TransformObjectToWorldNormal(a.n);
                o.fog=ComputeFogFactor(p.positionCS.z); o.color=a.c; return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 n=normalize(i.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 ambient=max(half3(.14,.14,.14),SampleSH(n)*.6);
                half3 lighting=min(half3(1.5,1.5,1.5),ambient+sun.color*saturate(dot(n,sun.direction))*lerp(.32,1,sun.shadowAttenuation));
                half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.world.xz*_Scale).rgb;
                return half4(MixFog(tex*_BaseColor.rgb*i.color.rgb*lighting,i.fog),i.color.a);
            }
            ENDHLSL
        }
    }
}
