using UnityEngine;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;
namespace RaiseFarm
{
    public enum Kind { Crate, Bucket, Turnip, Log, Branch }
    public sealed class Produce : MonoBehaviour
    {
        public Rigidbody Body {get;private set;}
        public Collider Shape {get;private set;}
        public float Radius {get;private set;}
        public Kind Type {get;private set;}
        public static Produce FromWood(GameObject go, bool small)
        {
            var item=go.AddComponent<Produce>();
            item.Type=small?Kind.Branch:Kind.Log;
            item.Shape=go.GetComponent<Collider>();
            if(item.Shape is CapsuleCollider shaft) shaft.center=Vector3.zero;
            item.Body=go.AddComponent<Rigidbody>();
            item.Body.interpolation=RigidbodyInterpolation.Interpolate;
            item.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            item.Body.angularDamping=3;
            item.Configure(small?.65f:6,small?.51f:.68f,.78f,.015f,new PhysicsMaterial("Wood"));
            return item;
        }
        public static Produce Spawn(Kind kind, Vector3 point, float scale=1)
        {
            Forms m=new();
            if(kind==Kind.Crate) Crate(m);
            else if(kind==Kind.Bucket) Bucket(m);
            else Root(m,Vector3.zero,1);
            var go=m.Build(kind.ToString());
            go.transform.position=point;
            var item=go.AddComponent<Produce>();
            item.Type=kind;
            item.Body=go.AddComponent<Rigidbody>();
            item.Body.interpolation=RigidbodyInterpolation.Interpolate;
            item.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var surface=new PhysicsMaterial(kind.ToString());
            switch(kind)
            {
                case Kind.Crate:
                    item.Shape=Farm.Solid(go,Vector3.zero,new(.74f,.62f,.70f));
                    item.Configure(8,.61f,.81f,.045f,surface);
                    break;
                case Kind.Bucket:
                    var hull=go.AddComponent<MeshCollider>();
                    hull.convex=true;
                    item.Shape=hull;
                    item.Configure(2.1f,.46f,.42f,.19f,surface);
                    break;
                default:
                    var ball=go.AddComponent<SphereCollider>();
                    // Exclude the leaf canopy from Unity's auto-fitted collider centre.
                    ball.center=Vector3.zero;
                    ball.radius=.155f;
                    item.Shape=ball;
                    item.Configure(.45f,.18f,.61f,.32f,surface);
                    item.Body.angularDamping=2.4f;
                    break;
            }
            go.transform.localScale=Vector3.one*scale;
            item.Radius*=scale;
            if(kind==Kind.Turnip) item.Body.centerOfMass=Vector3.down*.066f;
            return item;
        }
        void Configure(float mass,float radius,float friction,float bounce,PhysicsMaterial mat)
        {
            Radius=radius; Body.mass=mass;
            mat.dynamicFriction=friction; mat.staticFriction=friction+.06f;
            mat.bounciness=bounce; mat.bounceCombine=PhysicsMaterialCombine.Maximum;
            Shape.sharedMaterial=mat;
        }
        static void Crate(Forms m)
        {
            m.Box(Vector3.zero,new(.66f,.57f,.62f),Ink(0x714025));
            for(int i=-2;i<=2;i++)
            {
                Color pine=Ink(i%2==0?0xd3934f:0xc07b40);
                m.Box(new(i*.126f,0,0),new(.121f,.59f,.642f),pine);
                m.Box(new(0,0,i*.12f),new(.686f,.53f,.114f),pine);
            }
            Color trim=Ink(0xeeb576);
            for(int j=-1;j<=1;j+=2)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    m.Box(new(i*.321f,0,j*.301f),new(.093f,.62f,.092f),trim);
                    m.Box(new(0,i*.258f,j*.334f),new(.72f,.094f,.03f),trim);
                    m.Box(new(j*.351f,i*.258f,0),new(.033f,.094f,.62f),trim);
                    for(int k=-1;k<=1;k+=2)
                        m.Oval(new(i*.319f,k*.257f,j*.351f),Vector3.one*.014f,Ink(0x573735),5,3);
                }
                m.Bar(new(-.276f,-.203f,j*.332f),new(.276f,.203f,j*.332f),.07f,trim,.027f);
            }
        }
        static void Bucket(Forms m)
        {
            var tin=Ink(0x79afbe); var rim=Ink(0xdae6da);
            Vector3 a=Vector3.down*.228f,b=Vector3.up*.23f;
            m.Tube(a,b,.176f,.241f,tin,14,false);
            Vector3 Edge(int i)=>new(Cos(i*PI/7),0,Sin(i*PI/7));
            for(int i=0;i<14;i++)
            {
                var u=Edge(i); var v=Edge(i+1);
                m.Quad(a+u*.16f,a+v*.16f,b+v*.224f,b+u*.224f,Ink(0x396071));
                m.Quad(b+u*.224f,b+v*.224f,b+v*.241f,b+u*.241f,rim);
            }
            m.Tube(a,a+Vector3.up*.018f,.18f,.18f,Ink(0x395561),14);
            for(int j=0;j<3;j++)
            {
                var p=Vector3.Lerp(a,b,j*.48f); float r=.186f+.031f*j;
                m.Tube(p,p+Vector3.up*.023f,r,r,rim,14,false);
            }
            Vector3 Handle(float t)=>new(.243f*Cos(t),.15f+.20f*Sin(t),-.12f*Sin(t));
            for(int i=0;i<12;i++) m.Tube(Handle(i*PI/12),Handle((i+1)*PI/12),.011f,.011f,rim,6);
            m.Bar(Handle(5*PI/12),Handle(7*PI/12),.037f,Ink(0x784337));
        }
        public static void Root(Forms m,Vector3 p,float s)
        {
            m.Oval(p,new Vector3(.163f,.145f,.16f)*s,Ink(0xfff4ce),10,7);
            m.Tube(p-Vector3.up*.10f*s,p+new Vector3(.03f,-.208f,.02f)*s,.078f*s,.006f*s,Ink(0xffebb9));
            m.Oval(p+Vector3.up*.068f*s,new Vector3(.15f,.093f,.15f)*s,Ink(0xc66896),10);
            for(int i=0;i<6;i++)
            {
                var q=Quaternion.Euler(0,i*137,0)*Quaternion.Euler(30+i%3*13,0,0);
                var tip=p+Vector3.up*.12f*s+q*Vector3.up*.13f*s;
                m.Oval(tip,new Vector3(.06f,.151f,.023f)*s,Ink(i%2==0?0x539334:0x94c43e),6,4,q);
            }
        }
    }
}