Shader "Temple/Forest Dry Leaf Floor" {
 Properties {
  _BaseMap("Scanned dry leaves",2D)="white"{}
  _NormalTex("Leaf normal",2D)="bump"{}
  _ArmTex("Leaf AO roughness metal",2D)="white"{}
  _SoilMap("Existing forest soil",2D)="white"{}
  _SoilNormal("Soil normal",2D)="bump"{}
  _SoilArm("Soil AO roughness metal",2D)="white"{}
  _BaseColor("Leaf tint",Color)=(.9,.86,.76,1)
  _Scale("Leaf repeats per metre",Float)=.5
  _SoilScale("Soil repeats per metre",Float)=.32
  _LeafAmount("Leaf coverage",Range(0,1))=.85
  _NormalStrength("Normal strength",Range(0,2))=1
  [HideInInspector]_Cull("Cull",Float)=2
 }
 SubShader {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Name "LeafFloorForward" Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_NormalTex);SAMPLER(sampler_NormalTex);TEXTURE2D(_ArmTex);SAMPLER(sampler_ArmTex);
   TEXTURE2D(_SoilMap);SAMPLER(sampler_SoilMap);TEXTURE2D(_SoilNormal);SAMPLER(sampler_SoilNormal);TEXTURE2D(_SoilArm);SAMPLER(sampler_SoilArm);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor;float _Scale,_SoilScale,_LeafAmount,_NormalStrength;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);}
   half4 Frag(V i):SV_Target {
    float2 uv=i.positionWS.xz*_Scale,suv=i.positionWS.xz*_SoilScale;
    float patch=Noise(i.positionWS.xz*.11)*.7+Noise(i.positionWS.xz*.033+5)*.3;
    float coverage=smoothstep(.18,.72,saturate(patch+_LeafAmount-.53));
    half3 leaf=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb*_BaseColor.rgb;
    half3 soil=SAMPLE_TEXTURE2D(_SoilMap,sampler_SoilMap,suv).rgb*half3(.50,.47,.38);
    half3 arm=lerp(SAMPLE_TEXTURE2D(_SoilArm,sampler_SoilArm,suv).rgb,SAMPLE_TEXTURE2D(_ArmTex,sampler_ArmTex,uv).rgb,coverage);
    float3 normal=normalize(lerp(UnpackNormal(SAMPLE_TEXTURE2D(_SoilNormal,sampler_SoilNormal,suv)),UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,uv)),coverage));
    InputData input=(InputData)0;input.positionWS=i.positionWS;input.normalWS=normalize(i.normalWS+float3(normal.x,0,normal.y)*_NormalStrength);input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);input.shadowCoord=TransformWorldToShadowCoord(i.positionWS);input.bakedGI=SampleSH(input.normalWS);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);input.shadowMask=half4(1,1,1,1);input.vertexLighting=VertexLighting(i.positionWS,input.normalWS);
    SurfaceData s=(SurfaceData)0;s.albedo=lerp(soil,leaf,coverage);s.metallic=0;s.smoothness=min(.14,saturate(1-arm.g)*.4);s.normalTS=half3(0,0,1);s.occlusion=lerp(.45,1,arm.r);s.alpha=1;
    half4 c=UniversalFragmentPBR(input,s);c.rgb=MixFog(c.rgb,i.fog);return c;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
