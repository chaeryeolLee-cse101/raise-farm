Shader "RaiseFarm/ForagerSkin"
{
 Properties
 {
    _Skin("Colour",2D)="white"{}
    _SkinGrain("Fine texture",2D)="gray"{}
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass
    {
        Cull Back
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Skin); SAMPLER(sampler_Skin);
        TEXTURE2D(_SkinGrain); SAMPLER(sampler_SkinGrain);
        float4 _Shaft, _Along;
        float4 _Fingers[20];
        float _Wet,_Dirt,_BothHands;
        float4 _HearthHour;
        struct In {float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 crease:TEXCOORD2;};
        struct Out {float4 p:SV_POSITION;float3 w:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 crease:TEXCOORD3;half shade:TEXCOORD4;};
        Out vert(In i)
        {
            Out o;
            o.w=TransformObjectToWorld(i.p);
            o.p=TransformWorldToHClip(o.w);
            o.n=TransformObjectToWorldNormal(i.n);
            float occlusion=0;
            [unroll] for(int k=0;k<20;k++)
            {
                if(k>=10 && _BothHands<.5)break;
                float3 delta=_Fingers[k].xyz-o.w;
                float r=_Fingers[k].w;
                float inv=rsqrt(dot(delta,delta)+.000009);
                occlusion+=saturate(dot(delta,o.n)*inv+.22)*saturate(r*r*inv*inv);
            }
            o.shade=rcp(1+occlusion*1.09);
            o.uv=i.uv;o.crease=i.crease;
            return o;
        }
        half4 frag(Out i):SV_Target
        {
            half3 n=normalize(i.n);
            float3 view=normalize(_WorldSpaceCameraPos-i.w);
            half3 sun=_MainLightPosition.xyz;
            half3 skin=SAMPLE_TEXTURE2D(_Skin,sampler_Skin,i.uv).rgb;
            if(_Dirt>0)
            {
                float nearFinger=1;
                [unroll] for(int finger=1;finger<10;finger+=2)
                {
                    float3 diff=i.w-_Fingers[finger].xyz;
                    nearFinger=min(nearFinger,dot(diff,diff));
                }
                half mud=SAMPLE_TEXTURE2D(_SkinGrain,sampler_SkinGrain,i.uv*10.4).g;
                half smear=(1-smoothstep(.00018,.00132,nearFinger))*
                    smoothstep(.18,.67,mud)*_Dirt;
                skin=lerp(skin,skin*half3(.33,.26,.22),smear);
            }
            half2 pore=SAMPLE_TEXTURE2D(_SkinGrain,sampler_SkinGrain,i.uv*13.7).rg;
            half3 variation=SAMPLE_TEXTURE2D(_SkinGrain,sampler_SkinGrain,i.uv*3.1).rgb;
            half sky=saturate(.5+.5*n.y);
            half wrap=saturate((dot(n,sun)+.36)/1.36);
            float2 ground=i.w.xz-i.w.y*sun.xz/max(.35,sun.y);
            half sunlit=smoothstep(.38,.68,SAMPLE_TEXTURE2D(_SkinGrain,sampler_SkinGrain,ground*.124).r);
            half face=saturate(dot(n,view));
            half3 bounce=lerp(half3(.187,.116,.085),half3(.52,.59,.66),sky);
            half3 warm=half3(1,.79,.55)*wrap*(.15+sunlit*.69);
            half sheen=pow(saturate(dot(n,normalize(view+sun))),32)*(.015+.051*sunlit);
            half3 c=skin*half3(1.05,.852,.717)*(bounce+warm+.086*face);
            c*=.65+.28*pore.x+.38*variation.g;
            float3 fromGrip=i.w-_Shaft.xyz;
            float axial=dot(fromGrip,_Along.xyz);
            float3 radial=fromGrip-axial*_Along.xyz;
            half nearShaft=1-smoothstep(.002,.048,length(radial)-_Shaft.w);
            half turnsIn=saturate(.34-.7*dot(n,normalize(radial+.00001)));
            if(_Shaft.w>0)c*=1-nearShaft*(.19+.43*turnsIn);
            half key=saturate(dot(n,normalize(float3(-.45,.85,-.25))));
            c*=.73+.54*key;
            half3 light=normalize(float3(-.42,.54,-.41)+view*.78);
            half gloss=pow(saturate(dot(n,light)),42);
            c+=gloss*(.044+.15*_Wet)+_Wet*.064*pow(1-face,3);
            c*=lerp(half3(1.06,.98,.95),1,i.shade)*i.shade;
            // Subtle warm folds at the joints, occlusion beneath the cuff.
            c*=lerp(half3(.94,.83,.79),1,i.crease.x)*(1-.47*i.crease.y);
            half grain=SAMPLE_TEXTURE2D(_SkinGrain,sampler_SkinGrain,i.uv*49).r;
            c*=.926+.147*grain;
            c+=half3(.05,.019,.009)*pow(1-face,3)*sky+(1+.86*_Wet)*sheen*i.shade;
            return half4(c*lerp(half3(1,1,1),half3(.71,.65,.67),_HearthHour.x),1);
        }
        ENDHLSL
    }
 }
}
