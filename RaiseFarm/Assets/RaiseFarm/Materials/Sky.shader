Shader "RaiseFarm/ButtermilkSky"
{
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _HearthHour;
   struct Sky {float4 clip:SV_POSITION; float3 dir:TEXCOORD0;};
   Sky vert(float3 p:POSITION)
   {
       Sky o;
       o.dir=p; o.clip=TransformObjectToHClip(p);
       return o;
   }
   half4 frag(Sky i):SV_Target
   {
       float3 d=normalize(i.dir);
       half3 horizon=half3(1,.86,.62);
       half3 blue=lerp(half3(.24,.66,.89),half3(.07,.30,.66),saturate(d.y));
       half3 sky=lerp(horizon,blue,smoothstep(-.07,.43,d.y));
       float sun=saturate(dot(d,normalize(float3(.58,.615,-.53))));
       sky+=half3(1,.72,.31)*(.44*pow(sun,12)+.95*pow(sun,180)+2*smoothstep(.998,.9985,sun));
       half moon=dot(d,normalize(float3(.11,.54,.82)));
       float2 cell=d.xz/max(.02,d.y)*148;
       half star=step(.992,frac(sin(dot(floor(cell),float2(41.3,96.5)))*355.1))*(1-smoothstep(.01,.17,length(frac(cell)-.5)));
       half3 night=lerp(half3(.053,.096,.15),half3(.006,.015,.053),saturate(d.y*1.6));
       night+=half3(.69,.84,1)*(star*.56+smoothstep(.9984,.9988,moon)+.26*pow(saturate(moon),96));
       return half4(lerp(sky,night,_HearthHour.x)+half3(.48,.105,.02)*_HearthHour.y,1);
   }
   ENDHLSL
  }
 }
}
