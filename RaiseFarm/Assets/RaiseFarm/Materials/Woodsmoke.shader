Shader "RaiseFarm/Woodsmoke"
{
 Properties { _Grain("Surface",2D)="white"{} }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
    Pass
    {
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
        struct V {float3 p:POSITION;};
        struct O {float4 c:SV_POSITION; float3 obj:TEXCOORD0; float3 w:TEXCOORD1;};
        O vert(V v)
        {
            O o; o.obj=v.p; o.w=TransformObjectToWorld(v.p);
            o.c=TransformWorldToHClip(o.w);
            return o;
        }
        half4 frag(O i):SV_Target
        {
            float d=dot(normalize(_WorldSpaceCameraPos-i.w),normalize(i.obj));
            half n=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.w.xy*.42-_Time.y*.12).r;
            return half4(.59,.541,.41,saturate(d*d)*.38*n);
        }
        ENDHLSL
    }
 }
}