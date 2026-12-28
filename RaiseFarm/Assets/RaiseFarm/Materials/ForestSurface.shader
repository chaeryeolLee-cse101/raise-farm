Shader "RaiseFarm/Woodland"
{
 Properties
 {
    _Grain("Surface",2D)="white"{}
    _Relief("Slope and cavity",2D)="gray"{}
    _Footprint("Root shade",2D)="white"{}
    _Albedo("Field colour",2D)="white"{}
    _Tangent("Field normal GL",2D)="bump"{}
    _Kind("Surface family",Float)=0
    _Wind("Breeze",Float)=0
    [HideInInspector] _RaidDye("Fur and cloth",Vector)=(0,0,0,0)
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
        #pragma shader_feature_local _LEAF_SPRAYS
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
        TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
        TEXTURE2D(_Footprint); SAMPLER(sampler_Footprint);
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo);
        TEXTURE2D(_Tangent); SAMPLER(sampler_Tangent);
        CBUFFER_START(UnityPerMaterial)
        float _Kind, _Wind;
        float4 _RaidDye;
        float4 _BarkCuts[4];
        float4 _Sheaf, _SheafMotion;
        CBUFFER_END
        float4 _ForestGap;
        float _ClearedLand, _OpenPlots;
        float4 _GuideAt;
        float4 _Furrow, _FingerStroke;
        float4 _HearthHour, _HearthCenter, _EpochSun, _FarmSky;
        static const half3 nightFog=half3(.034,.072,.115);
        half3 watchLight(half3 c,float3 w)
        {
            if(_HearthHour.x<.001)return c;
            float3 fire=w-float3(-3.39,.62,-1.23);
            float3 store=w-(_HearthCenter.xyz+float3(0,1.16,0));
            float3 player=w-_WorldSpaceCameraPos;
            float reach=dot(player,player);
            half flame=1.74/(.78+.77*dot(fire,fire))+.91/(1+.65*dot(store,store));
            half lamp=.72/(1+.17*reach);
            half3 moon=c*half3(.21,.37,.71)+half3(.006,.015,.038);
            moon+=(c+.021)*half3(1,.51,.19)*(flame+lamp);
            moon=lerp(moon,nightFog,saturate(reach*(.002+.009*_HearthHour.z)));
            return lerp(c,moon,_HearthHour.x)+c*half3(.66,.16,.003)*_HearthHour.y;
        }
        float4 _NewLoam;
        struct In { float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; float2 surface:TEXCOORD1; float4 stalk:TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Out {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 obj:TEXCOORD1;half3 n:TEXCOORD2;half3 col:COLOR; float3 craft:TEXCOORD3;};
        Out vert(In i)
        {
            UNITY_SETUP_INSTANCE_ID(i);
            Out o;
            o.w=TransformObjectToWorld(i.p);
            o.obj=i.p;
            o.craft=float3(i.uv,i.surface.x);
            // Keep the grain continuous across the stump, rotatable notch and hinged trunk.
            if(_Sheaf.w>0){
                // Stem bases stay planted until the cut passes below the fingers.
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float3 stem=o.w-root;
                float h=stem.y-_SheafMotion.z;
                float release=_SheafMotion.w;
                float tie=smoothstep(0,_SheafMotion.z*.89,stem.y);
                float3 gathered=_Sheaf.xyz;
                // Compress the distance between stems, not the widths of pods
                // or leaves. The baked axis follows each plant's natural lean.
                float2 center=i.stalk.xy+i.stalk.zw*i.p.y;
                float2 axis=TransformObjectToWorldDir(float3(center.x,0,center.y),false).xz;
                float2 leaf=stem.xz-axis;
                gathered.xz+=axis*(.072+.41*abs(h))+leaf*(.69+.29*saturate(abs(h)*4));
                gathered.xz+=_SheafMotion.xy*max(0,h);
                float baseLength=min(h+.132,0);
                gathered.y+=(h-baseLength*release*.81)*.835;
                o.w=lerp(o.w,gathered,_Sheaf.w*lerp(tie,1,release));
            }
            if(_Kind==2)
            {
                float3 axis=TransformObjectToWorldDir(i.p,false);
                float3 pivot=TransformObjectToWorld(float3(0,0,0));
                // Sink the outer root tips at the wet edge, leaving the pivot and trunk intact.
                float bank=4.08+sin(o.w.z*.68)*.58+sin(o.w.z*.35)*.53;
                if(pivot.x>2.4 && abs(o.w.x-bank)<1.18)
                    o.w.y-=.29*(1-smoothstep(.03,.29,o.w.y))*smoothstep(.39,.83,length(i.p.xz));
                if(abs(pivot.y-.65)<.015) o.obj.y+=.65;
                else if(abs(pivot.y)<.015) o.obj.xz=axis.xz;
            }
            if(_Kind==7 || _Kind==8)
            {
                // The second and third rows are opened one tree at a time.
                float x=o.w.x;
                float3 cell=float3(clamp(round(x/1.5),-1,1)*1.5,-1.64,0);
                float column=clamp(round(x/1.64),-1,1);
                if(o.w.z>-.99)
                {
                    cell.xy=float2(column*1.64,o.w.z<.885?-.35:2.12);
                    cell.z=o.w.z<.885?(column==0?1:column<0?2:3):column+5;
                }
                float clear=smoothstep(.49,.77,length(o.w.xz-cell.xy));
                bool open=_OpenPlots>0 ? fmod(floor(_OpenPlots/exp2(cell.z)),2)>.5 : _ClearedLand*6+.05>=cell.z;
                if(open)o.w.y-=(1-clear)*.67;
                if(_Kind==8)o.w.y*=.79;
            }
            if(_Kind==6 && abs(o.w.x+3.39)<.55 && abs(o.w.z+1.23)<.55)
            {
                o.w.x+=.089*sin(_Time.y*12+o.w.y*6)*i.p.y;
                o.w.y+=.088*sin(14*_Time.y+o.w.z*14)*saturate(i.p.y*1.7);
            }
            o.w.x+=_Wind*saturate(i.p.y*1.4)*(.66*sin(o.w.x*1.73+_Time.y*1.88)+.34*sin(o.w.z*2.33+_Time.y*3));
            o.pos=TransformWorldToHClip(o.w);
            o.n=TransformObjectToWorldNormal(i.n);
            o.col=SRGBToLinear(i.c.rgb);
            #if defined(_LEAF_SPRAYS)
            // Crown layers overlap heavily when a tree falls. Shade each leaflet
            // corner once, reserving only the cutout and veins for each pixel.
            float3 eye=o.w-_WorldSpaceCameraPos, sun=_MainLightPosition.xyz;
            float2 spot=o.w.xz-o.w.y*sun.xz/max(.35,sun.y);
            half gate=SAMPLE_TEXTURE2D_LOD(_Grain,sampler_Grain,spot*.124,2).r;
            half pool=1-smoothstep(.4,9,length(o.w.xz+float2(1.5,2)));
            half gap=_ForestGap.w*(1-smoothstep(.62,3.7,length(o.w.xz-_ForestGap.xz)));
            gap=max(gap,_ClearedLand*(1-smoothstep(1.9,6.5,length(o.w.xz-float2(0,1.25))))*.73);
            half sunlit=max((.04+1.13*smoothstep(.39,.66,gate))*(.43+.57*pool),gap*.78);
            half warm=saturate(dot(normalize(eye),sun));
            half through=.28+.64*abs(dot(o.n,sun))+.51*warm*warm;
            half3 sky=half3(.198,.263,.296)*(.81+.38*pool);
            half3 bounce=half3(2.34,2.08,1.52)*through*.76*(sunlit+.32*gap);
            if(_EpochSun.w>0){
                sky=_FarmSky.rgb*(.62+.42*pool);
                bounce*=_EpochSun.rgb*_FarmSky.w;
            }
            half mist=1-exp(-.0037*pow(max(0,length(eye)-3.3),1.76));
            o.col*=half3(1.05,1.04,.88)*(sky+bounce)*(1-mist);
            o.n=lerp(half3(.122,.17,.19),half3(.48,.435,.351),warm*.82)*mist*1.3;
            #endif
            return o;
        }
        half4 tex(float2 st){return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,st);}
        // The bed, split trunk and rounded rocks have no authored UVs.
        // Differentiate the projection to orient the normal, also on falling pieces.
        half3 field(float2 uv, float3 w, inout float3 n)
        {
            float3 dx=ddx(w), dy=ddy(w);
            float2 tx=ddx(uv),ty=ddy(uv);
            float3 a=cross(dy,n), b=cross(n,dx);
            float3 t=a*tx.x+b*ty.x, v=a*tx.y+b*ty.y;
            float scale=rsqrt(max(dot(t,t),max(dot(v,v),1e-15)))*sign(dot(dx,a));
            half3 relief=SAMPLE_TEXTURE2D(_Tangent,sampler_Tangent,uv).xyz*2-1;
            n=normalize(n*max(.48,relief.z)+scale*(t*relief.x+v*relief.y)*1.34);
            return SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,uv).rgb;
        }
        half4 frag(Out i,FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
        {
            float3 w=i.w;
            if(_ClearedLand>1.5 && w.z>7.02 && abs(w.x)<w.z+6 && (_Kind==1 || _Kind==3 || _Kind==4 || _Kind==7 || _Kind==8 || _Kind==10))discard;
            #if defined(_LEAF_SPRAYS)
            float2 spray=i.obj.xz*1.9+i.obj.y*float2(.71,.83);
            half veins=tex(spray).r*.69+tex(spray*2.14).g*.31;
            clip(veins-.426);
            return half4(watchLight(i.col*(.42+1.81*veins*veins)+i.n,w),1);
            #else
            float3 n=normalize(i.n)*IS_FRONT_VFACE(front,1,-1);
            float2 uv=i.obj.xz+i.obj.y*float2(.47,.81);
            float3 view=_WorldSpaceCameraPos-w;
            float dist=length(view);
            float3 lightDir=_MainLightPosition.xyz;
            half3 base=i.col;
            float2 floorUV=w.xz-w.y*lightDir.xz/max(.35,lightDir.y);
            half leaves=tex(floorUV*.124).r*.82+tex(floorUV*.037).g*.18;
            half lace=smoothstep(.408,.63,leaves+.18*(tex(floorUV*.51).r-.5));
            half noise=tex(uv*.37).r;
            half ao=1;
            half diffuse=saturate(dot(n,lightDir));
            half cavity=1;
            half sheen=0;
            // Blender's hand-aligned grain, surface channel and baked crevice shading.
            if(_Kind==15)
            {
                float2 st=i.craft.xy;
                half family=i.craft.z;
                half wood=1-step(.5,family);
                half strand=step(.5,family)*(1-step(1.5,family))+step(4.5,family)*(1-step(5.5,family));
                half metal=step(1.5,family)*(1-step(2.5,family));
                half leaf=step(3.5,family)*(1-step(4.5,family));
                half weave=step(2.5,family)*(1-step(3.5,family));
                half3 g=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,st).rgb;
                half3 grain=SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,st*float2(2.31,1.89)+.325).rgb;
                half pattern=lerp(g.g,g.r,wood);
                pattern=lerp(pattern,g.b,strand);
                half loft=.5+.5*sin(653*st.x)*sin(615*st.y);
                half fibre=(pattern-.51)*1.86+(grain.g-.5)*.82;
                base*=max(.18,1+fibre*(1.04-.46*metal-.35*leaf)+weave*(loft-.5)*.37);
                base*=lerp(half3(.84,.86,.9),half3(1.1,1.05,.93),g.g);
                float3 reliefN=n;
                field(st,w,reliefN);
                n=normalize(lerp(n,reliefN,.31+.5*wood+.19*strand));
                diffuse=saturate((dot(n,lightDir)+.13)*.925);
                diffuse+=leaf*.34*saturate(dot(-n,lightDir));
                sheen=.011+.41*metal*saturate(g.g+.12)+.033*leaf;
                ao=lerp(.53,1,smoothstep(-.04,.32,w.y));
                half rim=1-saturate(dot(n,normalize(view)));
                base+=metal*(.012+.043*rim*rim)*half3(.76,.85,1);
                if(abs(family-6)<.3)return half4(base*half3(1.59,1.54,1.35)*(.92+.08*sin(_Time.y*8.5+w.y*5)),1);
            }
            else if(_Kind==1 || _Kind==4)
            {
                float2 ground=_Kind==1?w.xz:uv*1.4;
                half3 dirt=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,ground*.54).rgb;
                half3 detail=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,ground*1.68).rgb;
                half2 granules=(dirt.rg-.5)*.68+(detail.rg-.5)*.32;
                float2 mapUV=_Kind==1 ? w.xz*.426 + .036*tex(w.xz*.22).rg :
                    (w.xz + float2(.59,.88)*w.y)*.83;
                half3 pigment=field(mapUV,w,n);
                half hummock=tex(ground*.18).r;
                half damp=smoothstep(.31,.66,noise*.7+hummock*.3);
                half moss=smoothstep(.48,.74,hummock*.6+noise*.4+.2*(detail.b-.52)+.18*(dirt.b-.5));
                half shadeRoot=SAMPLE_TEXTURE2D(_Footprint,sampler_Footprint,w.xz/32+.5).r;
                if(_Kind==1)
                {
                    half bare=smoothstep(.22,.56,hummock+.21*(dirt.b-.5));
                    half3 loam=lerp(base*half3(.86,.69,.53),pigment*half3(.84,.76,.74),.23+.75*bare);
                    base=lerp(loam,loam*half3(.38,1.08,.36)+half3(.019,.044,.004),moss*.86);
                    base*=.46+.71*damp;
                    ao=(.74+.35*hummock)*lerp(.24,1,shadeRoot);
                    sheen=.052*(1-damp);
                }
                else
                {
                    base=pigment*lerp(half3(.51,.57,.61),half3(.81,.98,.65),saturate(moss+n.y*.33));
                    ao=.51+.46*saturate(n.y+.21);
                    sheen=.033;
                }
                n=normalize(n+float3(granules.x,0,granules.y));
                diffuse=saturate(dot(n,lightDir));
                cavity=clamp(.32+1.24*dirt.b+.57*(detail.b-.52),.31,1.5);
                base*=.77+.48*noise;
            }
            else if(_Kind==2)
            {
                float2 radial=i.obj.xz;
                float yaw=atan2(radial.y,radial.x)*.15915494;
                float2 coord=float2(yaw*2,i.obj.y*.63);
                // Mirror the second repeat at the wrap to keep derivatives bounded.
                coord.x=abs(coord.x);
                coord.x+=.037*tex(i.obj.xy*.51).g+.021*tex(i.obj.zy*.89).r;
                half3 bark=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,coord).rgb;
                half3 vein=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,coord*2.0).rgb;
                float2 grainUV=float2(yaw*2,i.obj.y*.565)+.015*tex(coord*.71).rg;
                half3 timber=field(grainUV,w,n);
                half2 slope=(bark.rg-.5)*.57+(vein.rg-.5)*.26;
                n=normalize(n+float3(-n.z*slope.x,slope.y,n.x*slope.x));
                diffuse=saturate(dot(n,lightDir));
                half foot=1-smoothstep(.12,.84,w.y);
                noise=tex(i.obj.xz*.64+i.obj.y*float2(.31,.47)).r*.7+tex(coord*.21).r*.3;
                half lichen=smoothstep(.54,.695,noise+.36*(vein.b-.5)+.18*(bark.b-.5)+.18*foot);
                base=timber*half3(.76,.90,1.19);
                base=lerp(base,base*half3(.56,.81,.39)+half3(.006,.017,.004),lichen*.88);
                cavity=clamp(.37+1.02*bark.b+.25*(vein.b-.5),.24,1.36);
                base*=.68+noise*.67;
                ao=.42+.58*saturate(w.y*2.85);
                sheen=.022;
                // A lens of exposed sapwood on the struck face. The shallow upper
                // bevel catches light, the lower lip and inner seam trap shadow.
                if(_BarkCuts[0].w>0){
                    [unroll] for(int k=0;k<4;k++){
                        float4 cut=_BarkCuts[k];
                        float3 d=w-cut.xyz;
                        float size=.104+cut.w*.047;
                        float ridge=d.y-.11*dot(d.xz,float2(.8,.6))+.009*(vein.b-.5);
                        float bevel=ridge/(.022+.013*cut.w);
                        float edge=abs(bevel)+dot(d.xz,d.xz)/(size*size);
                        half mask=(1-smoothstep(.91,1.07,edge)) * step(.5,cut.w);
                        half3 fibre=half3(.58,.325,.114)*(.78+.42*noise+.25*vein.b);
                        half3 face=normalize(n+float3(0,bevel<0?.95:-.95,0));
                        base=lerp(base,fibre,mask);
                        diffuse=lerp(diffuse,.28+.72*saturate(dot(face,lightDir)),mask);
                        cavity=lerp(cavity,.36+.64*smoothstep(0,.29,abs(bevel)),mask);
                    }
                }
            }
            else if(_Kind==3 || _Kind==7 || _Kind==8)
            {
                half tip=saturate(w.y*3.4);
                half sunward=saturate(dot(normalize(-view),lightDir));
                diffuse=.28+.64*abs(dot(n,lightDir))+.51*sunward*sunward;
                base*=lerp(half3(.49,.71,.52),half3(1.05,1.04,.88),tip)*(.63+noise*.72);
                ao=.35+.65*tip;
                if(_Kind==7 || _Kind==8)
                {
                    half height=saturate(w.y*3.3);
                    half bed=tex(w.xz*.65).r;
                    base*=lerp(half3(.56,.64,.53),half3(1.16,1.18,1.04),height);
                    base*=.69+.59*bed;
                    diffuse=.36+.48*abs(dot(n,lightDir))+.68*sunward*sunward;
                }
            }
            else if(_Kind==15)
            {
                float2 cut=i.obj.xz;
                half fibre=tex(cut*3.9).b;
                half scratch=tex(cut*float2(8,1.5)+i.obj.y*2).r;
                float growth=length((cut-float2(.014,-.025))*float2(1,.94))+.009*fibre+.006*scratch;
                half rings=sin(growth*435+2.6*sin(growth*42));
                half grain=1-smoothstep(.005,.024,fwidth(growth));
                half edge=smoothstep(.261,.325,growth);
                half3 split=base*(.58+.37*fibre+.22*scratch);
                split*=1-.27*grain*smoothstep(.28,.925,rings);
                base=split*lerp(half3(.92,.86,.78),half3(.53,.45,.39),edge);
                ao=.72+.23*fibre;
                diffuse=.11+.62*saturate(dot(n,lightDir));
            }
            else if(_Kind==14)
            {
                half weave=tex(i.obj.xy*float2(7,21)+i.obj.z*6).r;
                half lint=tex(i.obj.zy*1.46+i.obj.x).g;
                base*=.64+.35*weave+.29*lint;
                diffuse=.35+.65*saturate(dot(n,lightDir)*.82+.18);
                ao=.73+.21*n.y;
                sheen=.022;
            }
            else if(_Kind==13)
            {
                half sunlight=saturate(dot(normalize(-view),lightDir));
                half height=saturate(w.y*1.54+.08);
                half vein=tex(float2(uv.x*31+uv.y*.72,uv.y*.56)).g;
                half husk=saturate((base.r-base.g)*4.2);
                half fleck=tex(uv*21).r;
                base*=lerp(half3(.38,.51,.49),half3(.94,.97,.78),height);
                base*=.58+.47*vein+.32*fleck;
                base*=1+husk*.22;
                diffuse=(.18+.69*abs(dot(n,lightDir))+.52*sunlight*sunlight)*(.59+.45*height);
                ao=.29+.69*height;
                sheen=.026;
            }
            else if(_Kind==9)
            {
                float2 soil=w.xz*1.12;
                half3 clay=field(soil,w,n);
                half grit=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,soil*1.6).b;
                half lightness=dot(clay,half3(.27,.58,.15));
                base*=clamp(.38+lightness*3.6+1.7*(grit-.49),.19,2.28);
                diffuse=saturate(dot(n,lightDir));
                ao=.73+.27*noise;
                sheen=.058;
            }
            else if(_Kind==11 || _Kind==12)
            {
                float2 timber=float2(i.obj.x*2.73+i.obj.z*2.52,i.obj.y*.96);
                if(_Kind==12)timber=float2(i.obj.x*6.7+i.obj.z*2.1,i.obj.y*1.57+i.obj.z*.51);
                half3 wood=field(timber,w,n);
                half3 stone=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv*2.3).rgb;
                half blade=1-smoothstep(.023,.11,abs(base.r-base.b));
                half3 worn=base*(.39+wood.rrg*2.4);
                base=_Kind==11?worn*.69:lerp(worn*.74,base*(.34+stone*2.28),blade);
                diffuse=saturate(dot(n,lightDir));
                sheen=.021;
            }
            else if(_Kind==5) // hand
            {
                base*=.82+.28*tex(uv*6.5).r+.058*tex(uv*34).b;
                diffuse=.16+.67*saturate(dot(n,normalize(lightDir+float3(-.3,.25,-.26))))+.13*saturate(n.y);
            }
            else if(_Kind==6) return half4(base*1.88,1);
            else base*=.55+.73*noise;
            float lightPool=1-smoothstep(.06,2.55,length(w.xz-float2(-3.39,-1.23)));
            base+=base*half3(3.14,.91,.14)*lightPool*lightPool*(1+.16*sin(17*_Time.y));
            float4 sc=TransformWorldToShadowCoord(w);
            half shade=MainLightRealtimeShadow(sc);
            float radial=length(w.xz-_ForestGap.xz);
            half opening=_ForestGap.w*(1-smoothstep(.62,3.7,radial));
            opening=max(opening,_ClearedLand*(1-smoothstep(1.9,6.5,length(w.xz-float2(0,1.25))))*.73);
            half skylight=1-smoothstep(.4,9,length(w.xz+float2(1.5,2)));
            half sun=(.04+1.21*lace)*(.43+.57*skylight);
            sun=max(sun,opening*(.61+lace*.44));
            half3 indirect=half3(.198,.263,.296)*(.81+.38*skylight)*ao;
            half3 beam=half3(2.34,2.08,1.52)*(sun*shade+.32*opening)*diffuse;
            if(_EpochSun.w>0){
                half skyMask=saturate(.59+.37*skylight+.18*n.y);
                beam*=_EpochSun.rgb*_EpochSun.w*_FarmSky.w;
                indirect=_FarmSky.rgb*skyMask*ao;
                // Diffuse light through the canopy varies with the local gap.
                indirect*=.89+.24*lace;
            }
            if(_Kind==5 || _Kind==12)
            {
                half cuff=saturate(1.19-1.22*length(i.obj));
                indirect=half3(.25,.27,.303)*(.69+.31*cuff);
                beam=half3(.74,.61,.47)*diffuse*(.53+.58*sun);
            }
            half3 result=base*(indirect+beam)*cavity;
            if(_Kind==14)result=base*(half3(.51,.47,.42)+.62*diffuse)*ao;
            if(_Kind==11)result+=base*lightPool*half3(.81,.28,.04);
            if(sheen>0) result+=sheen*shade*sun*pow(saturate(dot(n,normalize(normalize(view)+lightDir))),16)*cavity;
            if(_Kind==5)
            {
                half fine=tex(uv*104).g;
                half creases=tex(uv*float2(26,61)).r;
                half facing=abs(dot(n,normalize(view)));
                half tint=saturate(base.r*2-base.g*2);
                result*=.72+.23*fine+.29*creases;
                result+=half3(.044,.013,.009)*tint*(1-facing)*(1-facing);
                result*=.85+.18*facing;
                half cloth=1-smoothstep(.08,.15,base.r-base.g);
                result*=1+cloth*(.17*sin(uv.x*910)+.14*sin(uv.y*688));
            }
            half softPatch=(1-smoothstep(.32,1.13,length(w.xz-_NewLoam.xz)))*_NewLoam.w;
            result+=softPatch*base*half3(.57,.42,.19)*saturate(1-w.y);

            if(_Kind==5) result+=.031*pow(saturate(dot(n,normalize(normalize(view)+lightDir))),19);
            half3 mist=lerp(half3(.122,.17,.19),half3(.48,.435,.351),saturate(dot(normalize(-view),lightDir))*.82);
            mist*=.80+.5*saturate(w.y*.24);
            result=lerp(dot(result,half3(.26,.6,.14)).xxx,result,.88);
            result=lerp(result,mist,1-exp(-.0037*pow(max(0,dist-3.3),1.76)));
            float3 delta=w-_GuideAt.xyz;
            delta.y*=.71;
            half glint=1-smoothstep(.026,.285,dot(delta,delta));
            result+=half3(.43,.26,.073)*_GuideAt.w*glint*(.77+.23*sin(_Time.y*4.2));
            if(_Furrow.w>.001 && w.y<.225)
            {
                float2 d=w.xz-_Furrow.xz;
                float2 p=float2(dot(d,_FingerStroke.xy),dot(d,float2(-_FingerStroke.y,_FingerStroke.x)));
                float2 u=(p+float2(-.041,.043))*float2(6.1,5.4);
                half shadow=(1-smoothstep(.03,1,dot(u,u)))*_Furrow.w;
                float trace=abs(p.x)-.067;
                half stroke=(1-smoothstep(-.018,.014,trace))*(1-smoothstep(.04,.155,abs(p.y-.04)));
                half ridges=sin(196*p.x+p.y*17);
                result*=1-.56*shadow+stroke*(ridges*.28-.22)*_FingerStroke.w;
            }
            result*=lerp(half3(1,1,1),_RaidDye.rgb,_RaidDye.a);
            half3 lit=watchLight(result,w);
            if(_RaidDye.a>0 && _HearthHour.x>.001)
            {
                // Moonlight on an exposed shoulder or crest. This only shades the
                // visible surface, so the silhouette cannot show through cover.
                // Keep unlit fur and cloth darker than the neighbouring path.
                // Faces turned to the sky catch a broader, cooler glancing light.
                half rim=1-saturate(abs(dot(n,normalize(view))));
                half sky=saturate(.35+.65*n.y);
                half contour=smoothstep(.245,.90,rim)*(.34+.66*sky);
                half reach=1-smoothstep(6,lerp(22,11,_HearthHour.z),dist);
                // A shoulder or the top of the muzzle separates first as it
                // comes out of the fog. Leave the distant bank buried in mist.
                half bank=_HearthHour.z*smoothstep(7,8.7,dist)*(1-smoothstep(8.7,9.85,dist));
                half moon=_HearthHour.x*(reach+.24*bank);
                half recess=1-smoothstep(.09,.32,max(lit.r,max(lit.g,lit.b)));
                lit*=1-moon*recess*(.64-.32*sky*sky);
                lit*=1-.09*bank*recess*(1-sky*sky);
                lit+=moon*(half3(.113,.176,.224)*contour+half3(.014,.027,.045)*sky*sky);
                // Restore some depth only to mid-tones close to the fog colour.
                // Preserve dark hollows and specular highlights on wet fur.
                half3 veil=lit-nightFog;
                half mid=saturate(1-abs(dot(veil,half3(.21,.72,.07)))*31);
                lit+=veil*(bank*mid*.94);
            }
            return half4(lit,1);
            #endif
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
