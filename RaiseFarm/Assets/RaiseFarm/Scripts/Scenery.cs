using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    public static class Scenery
    {
        static readonly Color Cream=Ink(0xffe9b3), Slate=Ink(0x344552), Oak=Ink(0x98562d);
        public static void Sky(Camera eye,Shader sky)
        {
            eye.clearFlags=CameraClearFlags.Skybox;
            RenderSettings.skybox=new Material(sky);
            var data=eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            var v=new GameObject("Late summer").AddComponent<Volume>();
            v.isGlobal=true;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            v.sharedProfile=profile;
            var grade=profile.Add<ColorAdjustments>();
            grade.saturation.Override(6); grade.contrast.Override(6);
            grade.postExposure.Override(.06f);
            profile.Add<WhiteBalance>().temperature.Override(0);
            var vignette=profile.Add<Vignette>();
            vignette.intensity.Override(.15f); vignette.smoothness.Override(.43f);
            RenderSettings.fogColor=Ink(0xcde4e0);
            RenderSettings.fogStartDistance=11; RenderSettings.fogEndDistance=67;
        }
        public static void Horizon()
        {
            var distant=new Forms();
            var clouds=new Forms();
            for(int i=0;i<35;i++)
            {
                Vector3 dir=Quaternion.Euler(0,i*137.508f,0)*Vector3.forward;
                float r=Random.Range(31,50f);
                float h=Random.Range(5f,12f);
                var tint=i%3==0?0x629686:0x71959c;
                distant.Oval(dir*r-Vector3.up*2,new(12,h+2,11),Ink(tint),11,7);
                if(i%2==1) continue;
                Vector3 at=dir*37+Vector3.up*Random.Range(11f,22f);
                Vector3 across=Vector3.Cross(dir,Vector3.up);
                for(int j=-3;j<=3;j++)
                {
                    float y=(4-Abs(j))*.57f*Random.Range(.55f,1.4f);
                    clouds.Oval(at+across*j*1.72f+Vector3.up*(y*.74f),new(2.6f,y,2.3f),Ink(0xfffbf4),9,5);
                }
            }
            distant.Build("Blue ridge").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            clouds.Build("Cotton clouds").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        public static void Barn(Forms m,GameObject solids)
        {
            Vector3 V(float x,float y,float z=3.89f)=>new(x+5,y,z);
            for(int i=0;i<32;i++)
            {
                float x=-2.91f+i*.188f;
                float h=5.26f-Abs(x)*.65f;
                Color c=Ink(i%3==0?0xbb5240:0xca5941);
                foreach(float z in new[]{3.99f,8.01f})
                    if(Abs(x)>1.44f || z>6)
                        m.Box(V(x,h/2,z),new(.179f,h,.054f),c);
                    else m.Box(V(x,1.33f+h/2,z),new(.179f,h-2.66f,.054f),c);
            }
            foreach(int sign in new[]{-1,1})
            {
                for(int i=0;i<20;i++)
                    m.Box(V(sign*3,1.63f,4.1f+i*.2f),new(.065f,3.26f,.189f),Ink(i%3==1?0xb34837:0xc8563c));
                foreach(float z in new[]{3.96f,8.04f})
                {
                    m.Box(V(2.96f*sign,1.67f,z),new(.17f,3.34f,.18f),Cream);
                    m.Box(V(0,3.17f,z),new(6,.14f,.12f),Cream);
                    m.Bar(V(0,5.34f,z-.09f),V(sign*3.39f,3.13f,z-.09f),.16f,Cream,.32f);
                }
                var q=Quaternion.Euler(0,0,-33.1f*sign);
                m.Box(V(sign*1.7f,4.29f,6),new(4.16f,.175f,4.91f),Slate,q);
                for(int i=0;i<=16;i++)
                    m.Box(V(sign*1.7f,4.39f,3.57f+i*.303f),new(4.12f,.048f,.042f),Ink(0x516675),q);
                m.Bar(V(0,5.37f,3.52f),V(sign*3.45f,3.12f,3.52f),.154f,Cream,.14f);
                m.Box(V(sign*3.035f,1.63f,6),new(.09f,1.15f,1.68f),Slate);
                foreach(int j in new[]{-1,0,1})
                {
                    m.Box(V(sign*3.10f,1.63f,6+j*.82f),new(.08f,1.26f,.088f),Cream);
                    m.Box(V(sign*3.10f,1.63f+j*.566f,6),new(.08f,.088f,1.77f),Cream);
                }
                for(int j=0;j<3;j++)
                    m.Box(V(sign*1.22f,.54f+j*.81f,3.875f),new(.35f,.068f,.05f),Slate);
                m.Box(V(sign*.613f,3.952f),new(.095f,1.02f,.18f),Cream);
                m.Box(V(0,3.96f+.49f*sign),new(1.33f,.105f,.18f),Cream);
                m.Bar(V(-.565f,3.96f-.45f*sign,3.82f),V(.565f,3.96f+.45f*sign,3.82f),.075f,Cream,.046f);
                m.Tube(V(sign*.115f,1.31f,3.94f),V(sign*.115f,1.31f,3.825f),.047f,.05f,Slate);
            }
            m.Box(V(0,3.96f,3.93f),new(1.14f,.91f,.076f),Slate);
            m.Box(V(0,0,3.877f)+Vector3.up*1.41f,new(.076f,2.34f,.085f),Cream);
            m.Box(V(0,5.418f,6),new(.231f,.154f,4.98f),Slate);
            m.Box(V(0,5.6f,6.5f),new(.91f,.88f,.91f),Cream);
            for(int i=0;i<4;i++) m.Box(V(0,5.51f+i*.124f,6.5f),new(.94f,.052f,.94f),Oak);
            m.Tube(V(0,6.04f,6.5f),V(0,6.75f,6.5f),.94f,.04f,Slate,4);
            m.Tube(V(0,6.69f,6.5f),V(0,7.27f,6.5f),.036f,.02f,Oak);
            m.Tri(V(0,7.25f,6.5f),V(.76f,7.07f,6.5f),V(0,6.94f,6.5f),Ink(0xeb7944));
            for(int i=0;i<3;i++)
            {
                Vector3 p=new(1.34f,.32f+(i==2?.65f:0),5.38f+(i==1?1.17f:i==2?.52f:0));
                m.Box(p,new(.84f,.64f,1.13f),Ink(0xeeb244));
                Farm.Solid(solids,p,new(.84f,.64f,1.13f));
                for(int j=-1;j<=1;j+=2) m.Box(p+Vector3.forward*j*.298f,new(.852f,.652f,.049f),Oak);
                for(int j=0;j<12;j++) m.Box(p+new Vector3(-.422f,Random.Range(-.28f,.28f),Random.Range(-.46f,.46f)),new(.02f,.028f,.17f),Ink(0xffd976));
            }
        }
    }
}