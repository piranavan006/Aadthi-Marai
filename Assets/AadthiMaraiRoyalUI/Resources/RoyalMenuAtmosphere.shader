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

            fixed4 frag(v2f input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _MenuTime;
                // The existing painted branches bend gently at the upper edges.
                float foliage = saturate(region(uv, float2(.070, .940), float2(.16, .15)) +
                                         region(uv, float2(.705, .925), float2(.18, .15)));
                float2 bend = foliage * float2(.008 * sin(t * .95 + uv.y * 13.0),
                                               .002 * sin(t * .70 + uv.x * 11.0));
                fixed4 painted = tex2D(_MainTex, clamp(uv + bend, .001, .999));

                // Restrict the flow to cool, bright water within the painted falls.
                // A small displacement keeps nearby rock edges from stretching.
                float leftFall = region(uv, float2(.270, .585), float2(.036, .100));
                float rightFall = region(uv, float2(.719, .475), float2(.028, .080));
                float stream = region(uv, float2(.785, .230), float2(.105, .055));
                float waterHue = smoothstep(-.01, .018, painted.b - painted.r);
                float waterLight = smoothstep(.025, .10, max(painted.g, painted.b));
                float water = saturate(leftFall + rightFall + stream * .85) * waterHue * waterLight;
                if (water > .001)
                {
                    float phase = frac(t * .30);
                    float phase2 = frac(phase + .5);
                    float blend = abs(phase * 2.0 - 1.0);
                    float drift = .00035 * sin(uv.y * 45.0 + t * 1.5);
                    float2 flow = float2(drift + stream * .001, .014);
                    fixed4 a = tex2D(_MainTex, clamp(uv + flow * (phase - .5), .001, .999));
                    fixed4 b = tex2D(_MainTex, clamp(uv + flow * (phase2 - .5), .001, .999));
                    painted = lerp(painted, lerp(a, b, blend), water * .45);

                    // Moving highlights travel down the falls without shifting
                    // their painted outlines or the rocks behind them.
                    float fallWave = sin(uv.y * 105.0 + t * 4.2 + sin(uv.x * 90.0) * .35);
                    float streamWave = sin(uv.y * 48.0 + uv.x * 65.0 + t * 3.0);
                    float wave = lerp(fallWave, streamWave, saturate(stream));
                    painted.rgb *= 1.0 + wave * water * .34;
                }

                // Clouds drift in one direction; the moon and temple stay fixed.
                float cloud = saturate(region(uv, float2(.115, .805), float2(.095, .085)) +
                                       region(uv, float2(.355, .820), float2(.115, .085)));
                cloud *= 1.0 - region(uv, float2(.275, .880), float2(.065, .095));
                cloud *= 1.0 - region(uv, float2(.205, .780), float2(.060, .150));
                if (cloud > .001)
                {
                    float phase = frac(t * .105);
                    float phase2 = frac(phase + .5);
                    float blend = abs(phase * 2.0 - 1.0);
                    fixed4 a = tex2D(_MainTex, clamp(uv + float2(phase * .065, 0), .001, .999));
                    fixed4 b = tex2D(_MainTex, clamp(uv + float2(phase2 * .065, 0), .001, .999));
                    painted = lerp(painted, lerp(a, b, blend), cloud * .85);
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
