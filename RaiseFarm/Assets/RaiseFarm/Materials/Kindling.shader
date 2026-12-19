Shader "RaiseFarm/Kindling"
{
 Properties{_Grain("Eddies",2D)="white"{}}
 SubShader
 {
    Tags{"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
    Pass
    {
        ZWrite Off Cull Off Blend One One
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        sampler2D _Grain;
        struct O {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
        O vert(float3 p:POSITION)
        {
            O o;
            float h=p.y;
            p.xz+=h*float2(.1*sin(h*17+_Time.y*13+p.z*11),.12*sin(_Time.y*9+h*15+p.x*9));
            p.y*=.9+.22*sin(_Time.y*8+p.x*14);
            o.w=p;
            o.p=TransformObjectToHClip(p);
            return o;
        }
        half4 frag(O i):SV_Target
        {
            float2 q=float2(i.w.x+i.w.z*.53,i.w.y);
            half a=tex2D(_Grain,q*float2(4,1.37)-_Time.y*float2(.033,1.29)).r;
            half b=tex2D(_Grain,q*float2(7,2.79)-_Time.y*float2(-.17,2.33)).g;
            half heat=saturate((a*.63+b*.37-.26)*2.43+.62-i.w.y*1.45);
            half fade=1-smoothstep(.29,.79,i.w.y);
            half3 color=lerp(half3(.47,.033,.002),half3(1,.52,.123),heat*heat);
            return half4(color*fade*heat*.84,0);
        }
        ENDHLSL
    }
 }
}