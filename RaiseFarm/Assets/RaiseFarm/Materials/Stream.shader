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
        float4 _HearthHour;
        struct O {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
        O vert(float3 p:POSITION){ O o;o.w=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.w);return o;}
        half4 frag(O i):SV_Target
        {
            float2 p=i.w.xz;
            float sec=_Time.y;
            float2 curl=tex2D(_Grain,p*.63-sec*float2(.016,.19)).rg-.5;
            float2 wave=tex2D(_Grain,p*float2(1.17,3.48)+curl*.32-sec*float2(-.04,.88)).rg-.5;
            float3 n=normalize(float3(curl.x*.32+wave.x*.25,1,wave.y*.35+curl.y*.28));
            float3 eye=normalize(_WorldSpaceCameraPos-i.w);
            float3 ray=reflect(-eye,n);
            float fres=.082+.83*pow(1-saturate(dot(eye,n)),3);
            float2 canopy=p+ray.xz*3.2/max(.23,ray.y);
            half sky=smoothstep(.43,.63,tex2D(_Grain,canopy*.146).r);
            half3 reflected=lerp(half3(.029,.072,.055),half3(.46,.64,.74),sky);
            float sun=pow(saturate(dot(ray,_MainLightPosition.xyz)),89);
            half sparkle=smoothstep(.26,.45,wave.x+curl.y*.4)*sky;
            half3 pool=lerp(half3(.012,.057,.056),half3(.038,.141,.132),.5+curl.x);
            return half4((lerp(pool,reflected,fres)+sun*2.3+sparkle*.28)*lerp(half3(1,1,1),half3(.17,.32,.57),_HearthHour.x),.29+.52*fres+.18*sky+.24*sun);
        }
        ENDHLSL
    }
 }
}
