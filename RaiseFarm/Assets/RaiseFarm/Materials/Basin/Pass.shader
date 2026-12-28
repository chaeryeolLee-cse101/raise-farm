Shader "RaiseFarm/Highland pass"
{
 Properties
 {
    _Rock("Rock",2D)="white"{}
    _FaceNormal("Stone relief",2D)="gray"{}
    _Soil("Dirt",2D)="white"{}
    _Noise("Grain",2D)="gray"{}
    _Surface("Floor / Stone / Grasses / Cloth / Peaks / Leaves",Float)=0
    _SandStart("Beach offset",Float)=4.8
    _Center("Crossroads",Vector)=(0,0,0,0)
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _Center;
    float _Surface;
    float _SandStart;
    CBUFFER_END
    float4 _HearthHour;
    struct Input {float3 pos:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;float2 cloth:TEXCOORD1;};
    float3 outdoorPosition(Input i){
        float3 w=TransformObjectToWorld(i.pos);
        if(_Surface==2 || _Surface==3 || _Surface==5){
            float ripple=sin(w.z*2.9+w.x*1.7+_Time.y*2.8)+.34*sin(w.y*7+w.x*3-_Time.y*5);
            w.xz+=float2(.068,.04)*ripple*i.uv.x;
        }else if(_Surface==4){
            // The ends of the two offshore ridges should disappear underwater.
            float2 coast=w.xz-_Center.xz;
            w.y=lerp(w.y,-2.4,smoothstep(.29,.49,coast.x/max(1,length(coast))));
        }
        return w;
    }
    ENDHLSL
    Pass
    {
        Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;half3 normal:TEXCOORD1;half4 c:COLOR;float2 uv:TEXCOORD2;float2 cloth:TEXCOORD3;};
        sampler2D _Rock, _Soil, _Noise, _FaceNormal;
        float thread(float dist,float thickness) {
            float aa=max(fwidth(dist)*.58,.0008);
            return 1-smoothstep(thickness-aa,thickness+aa,abs(dist));
        }
        // Evaluate the dye and embroidery in cloth space. Analytic outlines stay smooth up close.
        half3 embroidery(float2 uv,half3 dye) {
            float2 q=(uv-float2(.5,.367))*float2(1,1.78);
            float r=length(q);
            float edge=min(.5-abs(q.x),min(uv.y,1-uv.y)*1.78);
            float a=atan2(q.y,q.x+.00001);
            float band=thread(edge-.042,.012)+thread(edge-.073,.004)+thread(edge-.014,.009);
            float medallion=thread(r-.296,.012)+thread(r-.325,.004);
            medallion+=thread(r-.356,.007)*smoothstep(.45,.8,cos(24*a));
            float pattern;
            if(dye.r>dye.g*3.1) {
                pattern=thread(r-.123,.019)+thread(r,.078)+thread(r-.206-.041*cos(10*a),.018);
            }else if(dye.g>dye.r*2){
                float waves=q.y-.054*sin(q.x*17);
                pattern=thread(waves,.021)+thread(abs(waves)-.10,.014)+thread(r-.232,.008);
            }else if(dye.r>dye.b){
                float2 v=float2(abs(q.x)-.065,q.y);
                float ear=length(float2(v.x*1.75,v.y-.62*v.x));
                pattern=thread(q.x,.012)+thread(ear-.154,.023)+thread(ear-.093,.012);
            }else{
                pattern=thread(length(q),.214)*(1-thread(length(q-float2(.092,.056)),.181));
                pattern+=thread(abs(q.x-.103)+abs(q.y-.074)*.69,.061);
            }
            float tail=thread(abs(q.x)+1.6*abs(q.y-.608)-.104,.015)+thread(abs(q.x)+1.6*abs(q.y-.608),.044);
            tail+=thread(q.x,.008)*smoothstep(.335,.39,q.y)*(1-smoothstep(.69,.75,q.y));
            tail+=thread(abs(q.x)-.162+.08*cos(q.y*10),.009)*smoothstep(.34,.49,q.y)*(1-smoothstep(.73,.84,q.y));
            float sewn=saturate(band+medallion+tail+pattern*(1-smoothstep(.229,.259,r)));
            half nap=tex2D(_Noise,uv*float2(3.6,1.4)).r;
            half3 gilding=lerp(half3(.84,.38,.076),half3(1.2,1,.54),nap);
            return lerp(dye*(.62+.74*nap),gilding,sewn);
        }
        V vert(Input i){
            V o;
            o.w=outdoorPosition(i);
            o.p=TransformWorldToHClip(o.w);
            o.normal=TransformObjectToWorldNormal(i.normal);
            o.c=i.color;
            o.uv=i.uv;o.cloth=i.cloth;return o;
        }
        half4 frag(V i):SV_Target {
            float3 w=i.w;
            float2 p=w.xz-_Center.xz;
            float3 eye=w-_WorldSpaceCameraPos;
            float d=length(eye);
            half3 n=normalize(i.normal);
            half3 base=SRGBToLinear(i.c.rgb);
            half shade=1;
            half dark=_HearthHour.x;
            half3 sunDir=_MainLightPosition.xyz;
            half3 fog=lerp(half3(.65,.78,.85),half3(.047,.084,.154),dark);
            fog+=half3(.25,.035,-.044)*_HearthHour.y;
            if(_Surface==0){
                half3 soil=tex2D(_Soil,w.xz*.45).rgb;
                half3 gravel=tex2D(_Rock,w.xz*.39).rgb;
                half grain=tex2D(_Noise,w.xz*.25).r;
                half patch=tex2D(_Noise,w.zx*.061).g;
                float2 a=abs(p);
                float lane=min(a.x,a.y);
                float verge=lane+.32*(grain-.5)+.84*(patch-.5);
                float orchard=max(abs(w.x)*.92,abs(w.z-.4)*.78);
                half paths=1-smoothstep(.76,1.63,verge);
                paths=max(paths,(1-smoothstep(2.1,3.2,orchard+.58*grain)));
                half lum=dot(soil,half3(.9,1.3,.4))+.14;
                half chips=dot(gravel,half3(.7,.92,.35))+.33;
                half3 grass=lerp(half3(.119,.15,.045),half3(.48,.39,.133),saturate(patch*1.9+grain*.38-.72));
                half3 road=lerp(half3(.34,.20,.095),half3(.61,.435,.25),grain);
                base=lerp(grass*lum,road*(.47*lum+.53*chips),paths);
                float track=abs(lane+.095*sin(max(a.x,a.y)*2)-.59);
                base*=1-.19*(1-smoothstep(.022,.119,track))*smoothstep(3.3,5,max(a.x,a.y));
                base*=i.c.r*(.81+.29*grain);
                base*=1-.64*smoothstep(.004,.1,-w.y);
                float beach=smoothstep(7.85,10.8,p.x-_SandStart+grain*.55);
                half3 sand=half3(.69,.513,.30)*(.75+.22*chips+.19*grain);
                sand*=1-.53*smoothstep(0,.21,-w.y);
                base=lerp(base,sand,beach);
            }else if(_Surface==1){
                float3 weights=n*n;weights*=weights;
                weights/=max(dot(weights,1),.01);
                float3 t=w*.38;
                half3 rock=tex2D(_Rock,t.zy).rgb*weights.x+tex2D(_Rock,t.xz).rgb*weights.y+tex2D(_Rock,t.xy).rgb*weights.z;
                half strata=tex2D(_Noise,float2((w.x+w.z)*.046,w.y*.37+.065*sin(w.z*1.2))).g;
                half2 yz=tex2D(_FaceNormal,t.zy).rg*2-1;
                half2 xz=tex2D(_FaceNormal,t.xz).rg*2-1;
                half2 xy=tex2D(_FaceNormal,t.xy).rg*2-1;
                n=normalize(n+half3(0,yz.y,yz.x)*weights.x+half3(xz.x,0,xz.y)*weights.y+half3(xy,0)*weights.z);
                half stone=dot(rock,half3(1.02,1.44,.75));
                base*=clamp(.14+stone*1.38,.22,1.68)*(.49+.97*strata);
                base=lerp(base,base*half3(.64,.92,.51),smoothstep(.64,.82,strata)*saturate(n.y+.32));
            }else if(_Surface==3){
                if(i.cloth.x>=0)base=embroidery(i.cloth,base);
                else base*=.73+.53*tex2D(_Noise,w.xz*1.2+w.yy*.42).g;
            }else if(_Surface==4){
                half ice=smoothstep(10.1,13,w.y+tex2D(_Noise,w.xz*.05).g*4+n.y*2);
                base=lerp(base,half3(.96,.934,.85),ice*saturate(n.y+.54));
                base*=.62+.58*saturate(dot(sunDir,n));
                base=lerp(base,fog,smoothstep(15,78,d)*.79);
                return half4(base*lerp(1,.076,dark)+fog*dark*.14,1);
            }else if(_Surface==5){
                // A fine midrib and a slight fold on the sunny side, fading
                // before the vein can flicker at sub-pixel widths.
                half across=abs(i.cloth.x);
                half along=i.cloth.y;
                half vein=1-smoothstep(.012,.065,across);
                half edge=1-smoothstep(.47,.91,across);
                half close=1-smoothstep(1.3,4.1,d);
                half mid=vein*close*saturate((1-along)*3);
                half wrap=saturate(1-dot(n,sunDir))*.15;
                base*=lerp(half3(.88,.904,.84),half3(1.06,1.1,.95),edge);
                base*=1+mid*.36+wrap*.37;
                base+=half3(.048,.047,.018)*mid;
                base*=lerp(half3(1,1,1),half3(.57,.78,1.12),dark);
            }
            half lighting=saturate(dot(n,sunDir));
            if(_Surface>=2)lighting=.34+.59*abs(dot(n,sunDir));
            if(d<18)shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(w));
            half3 ambient=half3(.29,.352,.42)*(.74+.23*n.y);
            half3 noon=base*(ambient+half3(1.25,1.08,.817)*lighting*shade);
            noon+=base*half3(.56,.12,.005)*_HearthHour.y;
            half warmth=1.38/(1+dot(p,p)*.23)+.9/(1+d*d*.18);
            half3 night=base*(half3(.17,.27,.48)*(.66+.62*lighting)+half3(.77,.341,.113)*warmth)+half3(.004,.009,.022);
            half3 col=lerp(noon,night,dark);
            col=lerp(col,fog,saturate(smoothstep(7,67,d)*.53+_HearthHour.z*smoothstep(3,19,d)*.86));
            col+=base*i.uv.y*(1.65+dark*1.8);
            return half4(col,1);
        }
        ENDHLSL
    }
    Pass
    {
        Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ColorMask 0 Cull Off
        HLSLPROGRAM
        #pragma vertex shadow
        #pragma fragment shade
        float3 _LightDirection;
        float4 shadow(Input i):SV_POSITION {
            float3 v=ApplyShadowBias(outdoorPosition(i),TransformObjectToWorldNormal(i.normal),_LightDirection);
            return TransformWorldToHClip(v);
        }
        half4 shade():SV_Target {return 0;}
        ENDHLSL
    }
 }
}
