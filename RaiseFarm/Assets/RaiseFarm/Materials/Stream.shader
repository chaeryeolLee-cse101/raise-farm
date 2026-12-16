Shader "RaiseFarm/Shallows"
{
 Properties{_Grain("Current",2D)="white"{}}
 SubShader
 {
    Tags{"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
    Pass
    {
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        sampler2D _Grain;
        struct O {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
        O vert(float3 p:POSITION){ O o;o.w=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.w);return o;}
        half4 frag(O i):SV_Target
        {
            float2 p=i.w.xz;
            float h=tex2D(_Grain,p*float2(1,.45)+_Time.y*float2(.01,.14)).r;
            float k=tex2D(_Grain,p*.44+_Time.y*float2(-.05,.03)).g;
            float fres=pow(1-saturate(normalize(_WorldSpaceCameraPos-i.w).y),3);
            float glint=smoothstep(.66,.81,h*.69+k*.31);
            return half4(lerp(half3(.028,.129,.13),half3(.31,.49,.48),fres*k)+glint*.55,.37+.34*fres+.28*glint);
        }
        ENDHLSL
    }
 }
}