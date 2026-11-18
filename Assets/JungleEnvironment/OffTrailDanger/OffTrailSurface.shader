Shader "Jungle/Off Trail Earth and Wood"
{
    Properties
    {
        _BaseColor("Natural tint", Color) = (.18,.12,.06,1)
        _BaseMap("Surface texture", 2D) = "white" {}
        _Scale("Texture repeats per metre", Float) = .7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForestSurfaceForward"
            Tags { "LightMode"="UniversalForwardOnly" }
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
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; half fog : TEXCOORD2; };
            V Vert(A a)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(a.p.xyz);
                o.p=p.positionCS; o.world=p.positionWS; o.normal=TransformObjectToWorldNormal(a.n);
                o.fog=ComputeFogFactor(p.positionCS.z); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 normal=normalize(i.normal);
                Light sunlight=GetMainLight(TransformWorldToShadowCoord(i.world));
                half light=saturate(dot(normal,sunlight.direction));
                half3 ambient=max(half3(.14,.14,.14),SampleSH(normal)*.6);
                half3 illumination=min(half3(1.5,1.5,1.5),ambient+sunlight.color*light*lerp(.32,1,sunlight.shadowAttenuation));
                half3 surfaceTex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.world.xz*_Scale).rgb;
                half3 color=_BaseColor.rgb*surfaceTex*illumination;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
