Shader "RaiseFarm/Meadow"
{
 Properties { _Tint("Tint", Color)=(1,1,1,1) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Tint;
   CBUFFER_END
   struct App { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
   struct Vary { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 color:COLOR; half2 lit:TEXCOORD1; };
   Vary vert(App i)
   {
      Vary o;
      o.world=TransformObjectToWorld(i.pos);
      o.clip=TransformWorldToHClip(o.world);
      half3 n=TransformObjectToWorldNormal(i.normal);
      o.lit=half2(saturate(dot(n,_MainLightPosition.xyz)),ComputeFogFactor(o.clip.z));
      o.color=SRGBToLinear(i.color.rgb)*_Tint.rgb;
      return o;
   }
   half4 frag(Vary i):SV_Target
   {
      half shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
      half3 rgb=i.color*(half3(.49,.52,.62)+_MainLightColor.rgb*i.lit.x*shade);
      return half4(MixFog(rgb,i.lit.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}