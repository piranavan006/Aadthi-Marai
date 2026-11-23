Shader "Temple/Ruined Archaeological Stone" {
 Properties {
  _BaseMap("Scanned Albedo",2D)="white"{}
  _NormalTex("Scanned Normal",2D)="bump"{}
  _ArmTex("AO Roughness Metal",2D)="white"{}
  _BaseColor("Tint",Color)=(1,1,1,1)
  _Scale("Repeats per metre",Float)=0.3
  _NormalStrength("Normal strength",Float)=0.7
  _BlockStrength("Dressed block joints",Range(0,1))=0
  _MossAmount("Sparse moss coverage",Range(0,0.3))=0.03
  _SmoothnessCap("Maximum smoothness",Range(0,0.5))=0.18
 }
 SubShader {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "ScannedForward" Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_NormalTex); SAMPLER(sampler_NormalTex);
   TEXTURE2D(_ArmTex); SAMPLER(sampler_ArmTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor;float _Scale;float _NormalStrength;float _BlockStrength;float _MossAmount;float _SmoothnessCap;
   CBUFFER_END
   struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half fog:TEXCOORD2;};
   Varyings Vert(Attributes a){Varyings o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
   float Noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+1),f.x),f.y),f.z);}
   half4 Frag(Varyings i):SV_Target {
    float3 n=normalize(i.normalWS);float3 weights=pow(abs(n),8);weights/=max(dot(weights,1),.001);
    float3 p=i.positionWS*_Scale;
    half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.zy).rgb*weights.x+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz).rgb*weights.y+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xy).rgb*weights.z;
    float2 faceUV=abs(n.x)>abs(n.z)?i.positionWS.zy:i.positionWS.xy;
    if(abs(n.y)>.7)faceUV=i.positionWS.xz;
    float row=floor(faceUV.y/1.05);faceUV.x+=fmod(abs(row),2)*1.2;
    float2 cell=frac(faceUV/float2(2.4,1.05));
    float joint=smoothstep(0,.012,min(min(cell.x,1-cell.x),min(cell.y,1-cell.y)));
    float variation=.90+.15*frac(sin(dot(floor(faceUV/float2(2.4,1.05)),float2(127.1,311.7)))*43758.5453);
    albedo*=lerp(1,(.65+.35*joint)*variation,_BlockStrength);
    half3 arm=SAMPLE_TEXTURE2D(_ArmTex,sampler_ArmTex,p.zy).rgb*weights.x+SAMPLE_TEXTURE2D(_ArmTex,sampler_ArmTex,p.xz).rgb*weights.y+SAMPLE_TEXTURE2D(_ArmTex,sampler_ArmTex,p.xy).rgb*weights.z;
    float3 nx=UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,p.zy));
    float3 ny=UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,p.xz));
    float3 nz=UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,p.xy));
    float3 bump=float3(0,nx.y,nx.x)*weights.x+float3(ny.x,0,ny.y)*weights.y+float3(nz.x,nz.y,0)*weights.z;
    InputData input=(InputData)0;input.positionWS=i.positionWS;input.normalWS=normalize(n+bump*_NormalStrength);input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);input.shadowCoord=TransformWorldToShadowCoord(i.positionWS);half3 ambient=SampleSH(input.normalWS);input.bakedGI=dot(ambient,half3(.2126,.7152,.0722)).xxx;input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);input.shadowMask=half4(1,1,1,1);input.vertexLighting=VertexLighting(i.positionWS,input.normalWS);
    SurfaceData surface=(SurfaceData)0;float detail=saturate(dot(albedo,half3(.2126,.7152,.0722))*3.4);
    float3 stone=_BaseColor.rgb*lerp(.48,1.65,detail);
    float dirt=lerp(.68,1,saturate(arm.r*1.5));
    float deposits=Noise(i.positionWS*.075)*.65+Noise(i.positionWS*.53)*.35;
    float streaks=Noise(i.positionWS*float3(.22,.016,.22)+17);
    stone*=dirt*lerp(.48,1.12,smoothstep(.12,.86,deposits))*lerp(.72,1,streaks);
    float mossMask=saturate((1-arm.r)*2+.3)*saturate(n.y*.8+.15)*_MossAmount;
    surface.albedo=lerp(stone,half3(.052,.074,.036),mossMask);
    surface.metallic=0;surface.smoothness=lerp(.035,_SmoothnessCap,saturate(1-arm.g));surface.normalTS=half3(0,0,1);surface.occlusion=lerp(.3,1,arm.r);surface.alpha=1;
    half4 color=UniversalFragmentPBR(input,surface);half neutral=dot(color.rgb,half3(.2126,.7152,.0722));color.rgb=lerp(neutral.xxx,color.rgb,.38);color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}



