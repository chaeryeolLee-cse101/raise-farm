Shader "RaiseFarm/PalmWater"
{
 Properties { _Grain("Ripples",2D)="gray"{} }
 SubShader
 {
    Tags {"Queue"="Transparent+8" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
    Pass
    {
        ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
        struct Out {float4 p:SV_POSITION;float3 local:TEXCOORD0;float3 view:TEXCOORD1;};
        Out vert(float3 p:POSITION)
        {
            Out o;
            float3 l=p/float3(.042,.010,.049);
            float t=_Time.y;
            p.x*=1+.076*sin(4.6*l.z+t*2.5);
            p.y+=.0016*l.x*sin(4*t+l.z*3)+.0011*cos(l.x*4+t*3.2);
            p.z+=.0025*cos(4.5*l.x-1.7*t);
            o.p=TransformObjectToHClip(p);
            o.local=l;
            o.view=TransformWorldToObjectDir(_WorldSpaceCameraPos-TransformObjectToWorld(p));
            return o;
        }
        half4 frag(Out i):SV_Target
        {
            float2 uv=i.local.xz;
            float t=_Time.y;
            half2 wave=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*.39+t*float2(.023,.09)).rg-.5;
            half2 ripples=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*.8+wave*.19-t*float2(.061,.045)).gr-.5;
            half2 slope=uv*.26+wave*.35+ripples*.18;
            half3 normal=normalize(half3(slope.x,max(.14,i.local.y),slope.y));
            half3 ray=reflect(-normalize(i.view),normal);
            half grazing=1-saturate(dot(normal,normalize(i.view)));
            half fres=pow(grazing,4);
            half opening=smoothstep(.42,.58,SAMPLE_TEXTURE2D(_Grain,sampler_Grain,ray.xz*.94+uv*.12).g);
            half glint=pow(saturate(dot(ray,half3(-.33,.46,.824))),120);
            half3 reflected=lerp(half3(.042,.103,.071),half3(.56,.78,.97),opening);
            half3 c=lerp(half3(.044,.138,.14),reflected,.18+.72*fres);
            return half4(c+half3(1,.92,.69)*glint*1.62,saturate(.35+.39*fres+.35*glint));
        }
        ENDHLSL
    }
 }
}
