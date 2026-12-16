Shader "RaiseFarm/ForestLight"
{
 Properties{_Grain("Mist",2D)="white"{} _Strength("Power",Float)=.25 _Gap("Requires opening",Float)=0 }
 SubShader
 {
    Tags{"Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline"}
    Pass
    {
        ZWrite Off Cull Off Blend One One
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 _ForestGap;
        float _Strength,_Gap;
        sampler2D _Grain;
        struct Out {float4 pos:SV_POSITION;float3 obj:TEXCOORD0;float3 w:TEXCOORD1;};
        Out vert(float3 p:POSITION)
        {
            Out o; o.w=TransformObjectToWorld(p); o.w.x+=p.y*4.02; o.w.z+=p.y*1.7; o.obj=p; o.pos=TransformWorldToHClip(o.w);return o;
        }
        half4 frag(Out i):SV_Target
        {
            float2 p=i.obj.xy;
            float t=p.y;
            float x=p.x-.57*t;
            half cloud=tex2D(_Grain,i.w.xy*.12+_Time.y*.006).r;
            float alpha=pow(saturate(1-abs(x)),2.6)*smoothstep(0,.185,t)*(1-smoothstep(.69,1,t));
            alpha*=saturate(length(_WorldSpaceCameraPos-i.w)-.32);
            return half4(1,.815,.46,1)*alpha*_Strength*.36*lerp(1,_ForestGap.w,_Gap)*(.45+.85*cloud)*(.89+.44*sin(x*9+cloud+_Time.y*.29));
        }
        ENDHLSL
    }
 }
}