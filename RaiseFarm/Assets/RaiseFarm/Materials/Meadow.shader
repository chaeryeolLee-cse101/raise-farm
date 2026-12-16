Shader "RaiseFarm/Meadow"
{
 Properties { _Tint("Tint", Color)=(1,1,1,1) _Wind("Wind",Float)=0 }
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
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Tint;
   float _Wind;
   CBUFFER_END
   struct App { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Vary { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 color:COLOR; half2 lit:TEXCOORD1; };
   Vary vert(App i)
   {
      UNITY_SETUP_INSTANCE_ID(i);
      Vary o;
      o.world=TransformObjectToWorld(i.pos);
      float gust=sin(dot(o.world.xz,float2(.86,.57))+_Time.y*1.85);
      o.world.x+=_Wind*max(i.pos.y,0)*(.68*gust+.32*sin(_Time.y*3.2+o.world.z*2));
      o.clip=TransformWorldToHClip(o.world);
      half3 n=TransformObjectToWorldNormal(i.normal);
      o.lit=half2(saturate(dot(n,_MainLightPosition.xyz)),ComputeFogFactor(o.clip.z));
      o.color=SRGBToLinear(i.color.rgb)*_Tint.rgb;
      return o;
   }
   half4 frag(Vary i):SV_Target
   {
      float4 uv=TransformWorldToShadowCoord(i.world);
      // Four comparison samples soften the edge in the single 2048 sun map.
      float4 tap=float4(.64,.23,0,0)/2048.0;
      half shade=.25*(MainLightRealtimeShadow(uv+tap)+MainLightRealtimeShadow(uv-tap)
                     +MainLightRealtimeShadow(uv+tap.yxzw*float4(1,-1,0,0))
                     +MainLightRealtimeShadow(uv-tap.yxzw*float4(1,-1,0,0)));
      half3 rgb=i.color*(half3(.41,.51,.69)+_MainLightColor.rgb*(i.lit.x*.94+.075)*shade);
      half sunRim = saturate((i.world.y-1.6)*.16);
      rgb+=i.color*sunRim*half3(.26,.21,.105);
      return half4(MixFog(rgb,i.lit.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}