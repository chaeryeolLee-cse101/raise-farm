Shader "RaiseFarm/Woodland"
{
 Properties
 {
    _Grain("Surface",2D)="white"{}
    _Kind("Surface family",Float)=0
    _Wind("Breeze",Float)=0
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
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
        CBUFFER_START(UnityPerMaterial)
        float _Kind, _Wind;
        CBUFFER_END
        float4 _ForestGap;
        float _ClearedLand;
        float4 _GuideAt;
        float4 _NewLoam;
        struct In { float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Out {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 obj:TEXCOORD1;half3 n:TEXCOORD2;half3 col:COLOR;};
        Out vert(In i)
        {
            UNITY_SETUP_INSTANCE_ID(i);
            Out o;
            o.w=TransformObjectToWorld(i.p);
            o.obj=i.p;
            if(_Kind==6 && abs(o.w.x+3.39)<.55 && abs(o.w.z+1.23)<.55)
            {
                o.w.x+=.089*sin(_Time.y*12+o.w.y*6)*i.p.y;
                o.w.y+=.088*sin(14*_Time.y+o.w.z*14)*saturate(i.p.y*1.7);
            }
            o.w.x+=_Wind*saturate(i.p.y*1.4)*(.66*sin(o.w.x*1.73+_Time.y*1.88)+.34*sin(o.w.z*2.33+_Time.y*3));
            o.pos=TransformWorldToHClip(o.w);
            o.n=TransformObjectToWorldNormal(i.n);
            o.col=SRGBToLinear(i.c.rgb);
            return o;
        }
        half4 tex(float2 st){return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,st);}
        half4 frag(Out i,FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
        {
            float3 w=i.w;
            if(_ClearedLand>1.5 && w.z>7.02 && abs(w.x)<w.z+6 && (_Kind==1 || _Kind==3 || _Kind==4))discard;
            float3 n=normalize(i.n)*IS_FRONT_VFACE(front,1,-1);
            float2 uv=i.obj.xz+i.obj.y*float2(.47,.81);
            float3 view=_WorldSpaceCameraPos-w;
            float dist=length(view);
            float3 lightDir=_MainLightPosition.xyz;
            half3 base=i.col;
            float2 floorUV=w.xz-w.y*lightDir.xz/max(.35,lightDir.y);
            half leaves=tex(floorUV*.124).r*.82+tex(floorUV*.037).g*.18;
            half lace=smoothstep(.45,.72,leaves);
            half noise=tex(uv*.37).r;
            half ao=1;
            half diffuse=saturate(dot(n,lightDir));
            if(_Kind==1) // moist soil and moss
            {
                half4 g=tex(uv*.116);
                half4 fine=tex(uv*1.26);
                half moss=smoothstep(.48,.68,g.r*.78+.22*noise+.12*(fine.g-.5));
                base=lerp(base,half3(.106,.151,.049),moss);
                base*=.35+1.25*fine.r+.56*(fine.b-.5);
                diffuse*=.75+.54*noise;
                ao=.65+.61*g.g;
            }
            else if(_Kind==2) // longitudinal bark fissures
            {
                float2 coord=float2(atan2(i.obj.z,i.obj.x)*2.86,w.y*.76);
                coord.x+=.095*tex(w.xy*.31).g+.043*tex(w.zy*.39).r;
                half4 grain=tex(coord);
                half ridge=smoothstep(.24,.61,grain.r)*(.83+.37*tex(coord*4.26).g);
                half lichen=smoothstep(.59,.79,noise+.2*(grain.b-.5)+.19*saturate(1-w.y));
                base=lerp(base,half3(.102,.142,.051),lichen);
                base*=(.34+ridge*.94+grain.b*.42)*(.58+noise*.8);
                ao=.47+.53*saturate(w.y*1.2);
            }
            else if(_Kind==3) // foliage
            {
                diffuse=.24+.75*abs(dot(n,lightDir));
                base*=.72+noise*.58;
                ao=.56+.44*saturate(w.y*1.9);
            }
            else if(_Kind==4) // shale
            {
                half lichen=smoothstep(.49,.78,noise+.12*n.y);
                base=lerp(base,half3(.11,.142,.052),lichen);
                base*=.45+1.15*tex(uv*1.05).r;
            }
            else if(_Kind==5) // tool
            {
                base*=.56+.67*tex(uv*5.5).r+.23*tex(uv*16).b;
                diffuse=.35+.60*abs(dot(n,lightDir));
            }
            else if(_Kind==6) return half4(base*1.88,1);
            else base*=.55+.73*noise;
            float lightPool=1-smoothstep(.06,2.55,length(w.xz-float2(-3.39,-1.23)));
            base+=base*half3(2.1,.55,.07)*lightPool*lightPool*(1+.16*sin(17*_Time.y));
            float4 sc=TransformWorldToShadowCoord(w);
            half shade=MainLightRealtimeShadow(sc);
            float radial=length(w.xz-_ForestGap.xz);
            half opening=_ForestGap.w*(1-smoothstep(.62,3.7,radial));
            opening=max(opening,_ClearedLand*(1-smoothstep(1.9,6.5,length(w.xz-float2(0,1.25))))*.73);
            half skylight=1-smoothstep(.4,9,length(w.xz+float2(1.5,2)));
            half sun=(.08+.96*lace)*(.26+.74*skylight);
            sun=max(sun,opening*(.61+lace*.44));
            half3 indirect=half3(.27,.344,.376)*(.81+.38*skylight)*ao;
            half3 beam=half3(1.55,1.28,.76)*(sun*shade+.32*opening)*diffuse;
            if(_Kind==5) { indirect=half3(.42,.43,.43); beam=half3(.96,.76,.52)*diffuse; }
            half3 result=base*(indirect+beam);
            if(_Kind==5) result*=.77+.51*tex(uv*37).g;
            half softPatch=(1-smoothstep(.32,1.13,length(w.xz-_NewLoam.xz)))*_NewLoam.w;
            result+=softPatch*base*half3(1.27,.95,.47)*saturate(1-w.y);
            if(_Kind==2) result*=.81+.32*tex(w.xy*4.27).r;
            if(_Kind==5) result+=.047*pow(saturate(dot(n,normalize(normalize(view)+lightDir))),19);
            half3 mist=lerp(half3(.074,.124,.108),half3(.33,.36,.24),saturate(dot(normalize(-view),lightDir))*.82);
            result=lerp(result,mist,1-exp(-.0031*pow(max(0,dist-3),1.85)));
            float3 delta=w-_GuideAt.xyz;
            delta.y*=.71;
            half glint=1-smoothstep(.026,.285,dot(delta,delta));
            result+=half3(1,.58,.11)*_GuideAt.w*glint*(.77+.23*sin(_Time.y*4.2));
            return half4(result,1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}