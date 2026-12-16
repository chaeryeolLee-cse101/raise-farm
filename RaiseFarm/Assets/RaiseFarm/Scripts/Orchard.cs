using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    // Two explicit instance batches per species. Draw only occupied groups.
    public sealed class Orchard : MonoBehaviour
    {
        sealed class Grove
        {
            readonly List<Matrix4x4> all=new();
            readonly Matrix4x4[] near=new Matrix4x4[500], far=new Matrix4x4[500];
            readonly Mesh full, simple;
            readonly float split, limit;
            RenderParams draw;
            public Grove(Forms a,Forms b,float wind,float detail,float range,bool shadows)
            {
                full=a.Bake("Near"); simple=b.Bake("Far");
                var mat=new Material(Paint){enableInstancing=true};
                mat.SetFloat("_Wind",wind);
                draw=new RenderParams(mat){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,
                    receiveShadows=true,lightProbeUsage=LightProbeUsage.Off};
                split=detail*detail; limit=range*range;
            }
            public void Add(Vector3 p,float scale) => all.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,Random.Range(0,360),0),Vector3.one*scale));
            public void Render(Vector3 eye)
            {
                int n=0,f=0;
                for(int i=0;i<all.Count;i++)
                {
                    var matrix=all[i];
                    float d=(matrix.GetPosition()-eye).sqrMagnitude;
                    if(d>limit) continue;
                    if(d<split)
                    {
                        near[n++]=matrix;
                        if(n==near.Length) {Graphics.RenderMeshInstanced(draw,full,0,near,n); n=0;}
                    }
                    else
                    {
                        far[f++]=matrix;
                        if(f==far.Length) {Graphics.RenderMeshInstanced(draw,simple,0,far,f); f=0;}
                    }
                }
                if(n>0) Graphics.RenderMeshInstanced(draw,full,0,near,n);
                if(f>0) Graphics.RenderMeshInstanced(draw,simple,0,far,f);
            }
        }
        Grove grass,deciduous,pines,flowers;
        Transform eye;
        static Forms Tree(bool simple,bool pine)
        {
            var tree=new Forms();
            tree.Tube(Vector3.down*.27f,Vector3.up*3.65f,.34f,.13f,Ink(0x80472f),simple?5:9);
            for(int i=0;i<3;i++)
            {
                var q=Quaternion.Euler(0,i*128,0);
                if(pine)
                {
                    tree.Tube(Vector3.up*(1.45f+i*1.19f),Vector3.up*(4.43f+i*1.02f),1.72f-i*.36f,.064f,
                        Ink(i==0?0x34786a:i==1?0x418967:0x70a456),simple?6:10);
                    continue;
                }
                var p=Vector3.up*(3.37f+i*.34f)+q*Vector3.right*1.14f;
                tree.Tube(Vector3.up*(1.41f+i*.2f),p,.17f,.081f,Ink(0x975635),6);
                tree.Oval(p,new(1.59f,1.46f,1.58f),Ink(i==0?0x398241:i==1?0x64a43d:0x8dbb41),simple?6:9,simple?4:6);
                if(simple) continue;
                tree.Tube(Vector3.up*.57f,q*Vector3.forward*.59f-Vector3.up*.046f,.20f,.097f,Ink(0x74462d),6);
                for(int j=-1;j<=1;j++)
                {
                    var fruit=p+q*new Vector3(.98f,-.91f,.72f*j);
                    tree.Oval(fruit,new(.119f,.135f,.12f),Ink(j==1?0xffbd45:0xee5a31),7,4);
                    tree.Tube(fruit,fruit+Vector3.up*.22f,.018f,.01f,Ink(0x694534),4);
                }
                tree.Oval(p+q*new Vector3(.45f,.98f,.16f),new(1.31f,.91f,1.35f),Ink(0xa5c947),8);
            }
            if(!pine) tree.Oval(Vector3.up*5.02f,new(1.73f,1.35f,1.71f),Ink(0x9fcc50),simple?6:10,simple?4:6);
            return tree;
        }
        static Forms Tuft(bool simple,bool blossom)
        {
            var m=new Forms();
            for(int i=0;i<(simple?4:11);i++)
            {
                var q=Quaternion.Euler(0,i*137,0);
                var a=q*Vector3.right*(.035f*(i%6))-Vector3.up*.026f;
                var b=a+q*new Vector3(.083f,.12f+i%4*.041f,.01f);
                var w=q*Vector3.forward*.036f;
                Color c=Ink(i%3==0?0x508934:i%3==1?0xa1be45:0xccd955);
                m.Tri(a-w,a+w,b,c); m.Tri(a+w,a-w,b,c);
            }
            if(blossom)
            {
                for(int i=0;i<(simple?1:3);i++)
                {
                    var p=new Vector3(i*.138f-.12f,.247f+.054f*i,.08f*(i%2));
                    m.Tube(new(p.x,0,p.z),p,.013f,.007f,Ink(0x50853f),4);
                    Color c=Ink(i==1?0xffad12:i==2?0xff8051:0xfff9e7);
                    if(simple) m.Oval(p,new(.098f,.042f,.098f),c,5,3);
                    else
                    {
                        for(int j=0;j<5;j++) m.Oval(p+Quaternion.Euler(0,j*72,0)*Vector3.forward*.052f,new(.043f,.024f,.043f),c,5,3);
                        m.Oval(p+Vector3.up*.019f,new(.035f,.03f,.035f),Ink(0xff9514),6,3);
                    }
                }
            }
            return m;
        }
        public static float PathX(float z)=>4.9f+.95f*Sin(z*.38f-1.23f);
        public static float Ground(float x,float z)
        {
            int i=FloorToInt(x),j=FloorToInt(z);
            float a=x-i,b=z-j;
            return (1-Max(a,b))*Farm.Height(i,j)+Min(a,b)*Farm.Height(i+1,j+1)
                +(a>b?(a-b)*Farm.Height(i+1,j):(b-a)*Farm.Height(i,j+1));
        }
        public void Plant(Transform cameraEye)
        {
            eye=cameraEye;
            grass=new(Tuft(false,false),Tuft(true,false),.27f,8,24,false);
            flowers=new(Tuft(false,true),Tuft(true,true),.18f,10,23,false);
            deciduous=new(Tree(false,false),Tree(true,false),.015f,17,52,true);
            pines=new(Tree(false,true),Tree(true,true),.012f,18,54,true);
            var trunks=new GameObject("Trunks");
            void PlantTree(float x,float z,float scale,bool pine=false)
            {
                var p=new Vector3(x,Ground(x,z),z);
                (pine?pines:deciduous).Add(p,scale);
                if(Max(Abs(x),Abs(z))>16) return;
                var col=trunks.AddComponent<CapsuleCollider>();
                col.center=p+Vector3.up*1.45f*scale; col.height=3.45f*scale; col.radius=.325f*scale;
            }
            PlantTree(-5.65f,1,.97f); PlantTree(-3.82f,9.54f,.79f); PlantTree(-8.5f,6,.89f);
            PlantTree(8.85f,-1.05f,1.04f); PlantTree(11,4,.81f); PlantTree(1,-10.2f,.92f);
            PlantTree(-9,-6,1.19f); PlantTree(-6,-11,.88f);
            for(int i=0;i<140;i++)
            {
                float r=Random.Range(19f,39f);
                Vector3 pos=Quaternion.Euler(0,i*137.5f,0)*Vector3.forward*r;
                PlantTree(pos.x,pos.z,Random.Range(.55f,1.32f),i%3!=1);
            }
            foreach(var at in new[]{new Vector3(-4.85f,0,-3.6f),new Vector3(1,0,-4.6f),new Vector3(3.24f,0,-1.1f),new Vector3(-4.7f,0,1.1f)})
                for(int j=0;j<10;j++)
                {
                    var offset=Random.insideUnitCircle;
                    flowers.Add(at+new Vector3(offset.x*.43f,0,offset.y*.69f),Random.Range(.56f,1.04f));
                }
            for(int i=0;i<6500;i++)
            {
                float x=Random.Range(-19f,19),z=Random.Range(-19f,19);
                if((Abs(x)<3 && Abs(z)<3) || (z<4 && Abs(x-PathX(z))<1.16f) ||
                    (x>1 && x<8.4f && z>3.7f && z<8.4f) || (x< -2.8f && x> -4.2f && z> -4 && z< -2)) continue;
                float noise=PerlinNoise(x*.44f+83,z*.44f+46);
                if(noise<.33f) continue;
                bool flower=noise>.58f && i%4==0;
                var p=new Vector3(x,Ground(x,z),z);
                (flower?flowers:grass).Add(p,Random.Range(.55f,1.44f)*(z< -3 && Abs(x)<2.9f?.54f:1));
            }
        }
        void LateUpdate()
        {
            Vector3 p=eye.position;
            grass.Render(p); flowers.Render(p); deciduous.Render(p); pines.Render(p);
        }
    }
}