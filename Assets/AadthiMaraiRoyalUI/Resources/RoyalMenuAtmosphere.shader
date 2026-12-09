Shader "Aadthi/Royal Menu Atmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        _MenuTime ("Unscaled Menu Time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 localPosition : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            float4 _MainTex_ST, _ClipRect;
            fixed4 _Color, _TextureSampleAdd;
            float _MenuTime;

            v2f vert(appdata_t input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.localPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            float region(float2 uv, float2 center, float2 radius)
            {
                float2 p = (uv - center) / radius;
                return 1.0 - smoothstep(.30, 1.0, dot(p, p));
            }

            float protectedBox(float2 uv, float2 lo, float2 hi)
            {
                float2 edge = min(uv - lo, hi - uv);
                return smoothstep(-.008, 0.0, min(edge.x, edge.y));
            }

            float cloudMask(float2 uv)
            {
                float sky = saturate(region(uv, float2(.115, .805), float2(.095, .085)) +
                                     region(uv, float2(.355, .820), float2(.115, .085)));
                // Protect the complete stepped silhouette and its hill, including
                // the corners which the previous elliptical exclusion missed.
                float temple = protectedBox(uv, float2(.120, .630), float2(.290, .880));
                float2 moonUV = (uv - float2(.275, .883)) / float2(.041, .065);
                float moon = 1.0 - smoothstep(1.0, 1.25, dot(moonUV, moonUV));
                return sky * (1.0 - temple) * (1.0 - moon);
            }

            fixed4 driftingCloud(float2 uv, float offset, fixed4 original)
            {
                float2 sampleUV = clamp(uv + float2(offset, 0), .001, .999);
                // A cloud sample must also be sky. It cannot drag pixels from
                // the fixed temple or moon into the surrounding cloud layer.
                float valid = smoothstep(.04, .35, cloudMask(sampleUV));
                return lerp(original, tex2D(_MainTex, sampleUV), valid);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _MenuTime;
                // Architecture, rocks, trees and shorelines always use their
                // original coordinates. Only the isolated sky layer can scroll.
                fixed4 painted = tex2D(_MainTex, uv);

                // Flowing highlights stay inside the narrow water channels.
                // Moving the whole painted image here also moved its stone ledges.
                float leftFall = region(uv, float2(.269, .585), float2(.016, .058));
                float rightFall = region(uv, float2(.722, .457), float2(.016, .043));
                float stream = region(uv, float2(.779, .226), float2(.042, .026));
                float upperCascade = region(uv, float2(.716, .322), float2(.022, .014));
                float waterHue = smoothstep(.015, .065, painted.b - painted.r);
                float waterLight = smoothstep(.075, .24, max(painted.g, painted.b));
                float water = saturate(leftFall + rightFall + upperCascade + stream * .85) * waterHue * waterLight;
                if (water > .001)
                {
                    // Moving highlights travel down the falls without shifting
                    // their painted outlines or the rocks behind them.
                    float fallWave = sin(uv.y * 165.0 + t * 4.2 + sin(uv.x * 90.0) * .35);
                    float streamWave = sin(uv.y * 78.0 + uv.x * 65.0 + t * 3.0);
                    float wave = lerp(fallWave, streamWave, saturate(stream));
                    painted.rgb *= 1.0 + wave * water * .15;
                }

                // Clouds drift in one direction; the moon and temple stay fixed.
                float cloud = cloudMask(uv) * smoothstep(0.0, .018, painted.b - painted.g);
                if (cloud > .001)
                {
                    float phase = frac(t * .055);
                    float phase2 = frac(phase + .5);
                    float blend = abs(phase * 2.0 - 1.0);
                    fixed4 a = driftingCloud(uv, phase * .018, painted);
                    fixed4 b = driftingCloud(uv, phase2 * .018, painted);
                    painted = lerp(painted, lerp(a, b, blend), cloud * .70);
                }

                fixed4 color = (painted + _TextureSampleAdd) * input.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.localPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
