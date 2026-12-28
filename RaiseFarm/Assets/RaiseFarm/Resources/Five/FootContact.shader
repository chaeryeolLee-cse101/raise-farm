Shader "RaiseFarm/FootContact"
{
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent"}
        Pass
        {
            Blend Zero OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            ColorMask RGB
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In {float3 positionWS:POSITION; float3 spot:TEXCOORD0;};
            struct Out {float4 clip:SV_POSITION; half3 spot:TEXCOORD0;};
            Out vert(In v)
            {
                Out o;
                o.clip=TransformWorldToHClip(v.positionWS);
                o.spot=v.spot;
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                half feather=saturate(1-dot(i.spot.xy,i.spot.xy));
                return half4(0,0,0,feather*feather*i.spot.z);
            }
            ENDHLSL
        }
    }
}
