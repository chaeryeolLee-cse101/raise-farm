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
            if(_Layer==1)
            {
                float wind=.021*sin(o.world.x*1.2+o.world.z*.44+_Time.y*2)+.009*sin(o.world.z*2.1+_Time.y*3.4);
                o.world.x+=wind;
                o.world.z+=wind*.53;
            }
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
                half3 sky=lerp(half3(.85,.796,.692),half3(.117,.342,.613),smoothstep(.03,.58,sight.y));
                half clouds=sampleWind(sight.xy*float2(.74,3)+sight.z*.5+float2(.003*_Time.y,0)).r;
                sky=lerp(sky,half3(1,.921,.831),.38*smoothstep(.46,.76,clouds));
                sky+=(.33*exp(-6*flare)+.62*exp(-22*flare)+1-smoothstep(.017,.019,flare))*cream;
                return half4(sky,1);
            }
            if(_Layer==2)
            {
                half crag=sampleWind(world.xz*.22+.025*world.y).r;
                half haze=saturate(.43-.018*world.y);
                half3 ridge=i.tint*(.87+.29*crag);
                return half4(lerp(ridge,half3(.68,.694,.657),haze)+cream*.19*exp(-5.3*flare),1);
            }
            float2 st=world.xz;
            half wind=sampleWind(st*.069+_Time.y*float2(.017,.004)).r;
            half fleck=sampleWind(st*.72).r;
            half sun=sampleWind(st*.017).r;
            half3 ground=i.tint*(.34+.69*sun+.37*wind+.29*fleck);
            ground+=half3(.095,.062,.012)*smoothstep(.51,.68,wind);
            if(_Layer==0)
            {
                float road=abs(world.x-.95*sin(world.z*.27))+.44*(fleck-.5);
                half path=1-smoothstep(.82,1.49,road);
                half3 earth=half3(.285,.182,.107)*(.39+fleck*1.04+wind*.34);
                half3 scrub=ground*half3(.51,.61,.56);
                half edge=smoothstep(6.1,8.7,world.z+.38*fleck);
                ground=lerp(earth*.74,lerp(scrub,earth,path),edge);
            }
            else ground*=.68+.64*fleck;
            half d=smoothstep(9,97,length(world-_WorldSpaceCameraPos));
            return half4(lerp(ground,half3(.702,.64,.438),d*.66)+cream*.165*exp(-5*flare),1);
        }
        ENDHLSL
    }
 }
}