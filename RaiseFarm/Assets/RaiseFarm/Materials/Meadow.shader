Shader "RaiseFarm/Meadow"
{
 Properties
 {
    _Grain("Grain",2D)="white"{}
    _Layer("Layer",Float)=0
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass
    {
        Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
        CBUFFER_START(UnityPerMaterial)
        float _Layer;
        CBUFFER_END
        struct In {float3 p:POSITION; float4 c:COLOR;};
        struct Out {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 tint:COLOR;};
        Out vert(In v)
        {
            Out o;
            o.world=TransformObjectToWorld(v.p);
            if(_Layer==1)o.world.x+=.11*sin(o.world.x*1.2+o.world.z*.44+_Time.y*2)*v.c.a;
            o.pos=TransformWorldToHClip(o.world);
            o.tint=SRGBToLinear(v.c.rgb);
            return o;
        }
        half4 sampleWind(float2 p){return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p);}
        half4 frag(Out i):SV_Target
        {
            float3 world=i.world;
            float3 sight=normalize(world-_WorldSpaceCameraPos);
            float flare=distance(sight,normalize(float3(.38,.218,1)));
            half3 cream=half3(1,.76,.41);
            if(_Layer==3)
            {
                half3 sky=lerp(half3(1,.806,.51),half3(.13,.395,.578),smoothstep(.03,.58,sight.y));
                half clouds=sampleWind(sight.xy*float2(.74,3)+sight.z*.5+float2(.003*_Time.y,0)).r;
                sky=lerp(sky,half3(1,.901,.69),.65*smoothstep(.52,.75,clouds));
                sky+=(.33*exp(-6*flare)+.62*exp(-22*flare)+1-smoothstep(.034,.036,flare))*cream;
                return half4(sky,1);
            }
            if(_Layer==2)return half4(i.tint+cream*.29*exp(-4.2*flare),1);
            float2 st=world.xz;
            half wind=sampleWind(st*.069+_Time.y*float2(.017,.004)).r;
            half fleck=sampleWind(st*.72).r;
            half sun=sampleWind(st*.017).r;
            half3 ground=i.tint*(.34+.69*sun+.37*wind+.29*fleck);
            ground+=half3(.23,.132,.014)*smoothstep(.51,.68,wind);
            half d=smoothstep(9,97,length(world-_WorldSpaceCameraPos));
            return half4(lerp(ground,half3(.923,.691,.347),d*.74)+cream*.4*exp(-5*flare),1);
        }
        ENDHLSL
    }
 }
}