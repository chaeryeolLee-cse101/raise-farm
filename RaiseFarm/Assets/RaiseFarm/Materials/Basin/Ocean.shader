Shader "RaiseFarm/Eastern sea"
{
 Properties
 {
    _Noise("Foam",2D)="gray"{}
    _Center("Crossroads",Vector)=(0,0,0,0)
 }
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
    Pass
    {
        Cull Off ZWrite On
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        sampler2D _Noise;
        CBUFFER_START(UnityPerMaterial)
        float4 _Center;
        CBUFFER_END
        float4 _HearthHour;
        struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float beach:TEXCOORD1;};
        V vert(float3 p:POSITION,float2 shore:TEXCOORD0){
            V o;
            float3 w=TransformObjectToWorld(p);
            float t=_Time.y;
            float swell=sin(w.x*2.45+w.z*.34+t*1.65)+.6*sin(w.x*3.81-w.z*.57+t*2.2);
            w.y+=swell*(.035+.045*smoothstep(2,12,shore.x))*(1-smoothstep(30,62,shore.x));
            // Bring only the distant edge to eye level so the finite mesh ends at the horizon.
            float horizon=smoothstep(38,82,length(w.xz-_Center.xz));
            w.y=lerp(w.y,_WorldSpaceCameraPos.y,horizon);
            o.w=w;o.pos=TransformWorldToHClip(w);o.beach=shore.x;return o;
        }
        half4 frag(V i):SV_Target{
            float2 p=i.w.xz-_Center.xz;
            float t=_Time.y;
            float2 a=tex2D(_Noise,p*float2(.27,.094)+float2(t*.031,.016*t)).rg-.5;
            float2 b=tex2D(_Noise,p.yx*float2(.16,.38)+a*.046+float2(.012*t,t*.065)).gr-.5;
            float2 c=tex2D(_Noise,p*float2(.047,.024)+float2(t*.013,0)).rg-.5;
            float2 wave=a*.46+b*.29+c*.26;
            float3 normal=normalize(float3(wave.x,1,wave.y));
            float3 view=normalize(_WorldSpaceCameraPos-i.w);
            float3 ray=reflect(-view,normal);
            float glint=saturate(dot(ray,normalize(float3(.96,.245,.135))));
            float dark=_HearthHour.x;
            float evening=_HearthHour.y;
            float far=smoothstep(12,91,i.beach);
            float crest=i.beach+wave.x*.61+c.y*.67;
            half3 sea=lerp(half3(.047,.536,.472),half3(.007,.224,.321),smoothstep(.25,6,crest));
            sea=lerp(sea,half3(.018,.125,.237),smoothstep(4,18,crest));
            sea*=1.04+.68*wave.x+.47*c.x;
            half3 reflection=lerp(half3(.56,.76,.88),half3(.88,.49,.222),evening);
            sea=lerp(sea,reflection,.36*pow(1-saturate(dot(normal,view)),5));
            float cycle=frac(crest*.383+t*.188+wave.y*.074);
            float lace=1-smoothstep(.01,.17,abs(cycle-.51)+b.y*.13);
            float foam=max(lace*(1-smoothstep(.58,5,crest)),1-smoothstep(.02,.67,crest));
            sea=lerp(sea,half3(.89,.965,.92),saturate(foam*(.82+b.x+a.x*.62)));
            sea+=lerp(half3(1,.935,.705),half3(1,.53,.16),evening)*(pow(glint,255)*.92+pow(glint,28)*.095);
            sea=lerp(sea,half3(.162,.378,.516),far*.84);
            sea=lerp(sea,sea*half3(.087,.192,.286)+half3(.004,.013,.041),dark);
            sea=lerp(sea,half3(.046,.085,.152),_HearthHour.z*smoothstep(3,20,crest));
            return half4(sea,1);
        }
        ENDHLSL
    }
 }
}
