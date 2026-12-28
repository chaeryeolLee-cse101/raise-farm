Shader "RaiseFarm/Basin sky"
{
 Properties { _Noise("Clouds",2D)="white"{} }
 SubShader
 {
    Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
        ZWrite Off Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        sampler2D _Noise;
        float4 _HearthHour;
        struct V {float4 p:SV_POSITION;float3 ray:TEXCOORD0;};
        V vert(float3 vertex:POSITION){
            V o;o.p=TransformObjectToHClip(vertex);o.ray=vertex;return o;
        }
        half4 frag(V i):SV_Target {
            float3 v=normalize(i.ray);
            float h=max(v.y,0);
            float angle=saturate(dot(v,_MainLightPosition.xyz));
            float2 uv=v.xz/(h+.105)*.183+float2(_Time.y*.0014,0);
            half cloud=tex2D(_Noise,uv).g*.56+tex2D(_Noise,uv*2.7).r*.28+tex2D(_Noise,uv*6.1).g*.16;
            half cover=smoothstep(.524,.625,cloud)*smoothstep(.035,.23,h)*.86;
            half3 sky=lerp(half3(.79,.863,.898),half3(.065,.29,.59),smoothstep(.035,.79,h));
            sky=lerp(sky,lerp(half3(.72,.771,.82),half3(1.19,1.12,.97),smoothstep(.51,.68,cloud)),cover);
            sky+=half3(1,.82,.56)*(pow(angle,16)*.45+pow(angle,440)*.82);
            float2 cell=v.xz/(h+.68)*193;
            float star=frac(sin(dot(floor(cell),float2(76.127,23.391)))*3925.389);
            half3 night=lerp(half3(.085,.15,.255),half3(.005,.012,.047),smoothstep(0,.68,h));
            night+=smoothstep(.991,1,star)*(1-smoothstep(.03,.168,length(frac(cell)-.5)))*.71;
            night+=half3(.105,.194,.34)*(cover*.34+.84*pow(angle,30));
            sky=lerp(sky,night,_HearthHour.x);
            sky=lerp(sky,half3(1.02,.385,.156),_HearthHour.y*(1-smoothstep(.04,.48,h))*.85);
            sky+=smoothstep(.99951,.99962,angle)*lerp(half3(3,2,1.2),half3(.69,.88,1),_HearthHour.x);
            return half4(sky,1);
        }
        ENDHLSL
    }
 }
}