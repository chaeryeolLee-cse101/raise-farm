using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    public sealed class Farm : MonoBehaviour
    {
        public Shader meadow, sky;
        public Crop turnip;
        public Walker Player {get;private set;}
        UniversalRenderPipelineAsset profile;
        RenderPipelineAsset previous;
        void Awake()
        {
            // Keep the project's shared quality asset untouched.
            previous=QualitySettings.renderPipeline;
            profile=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            profile.renderScale=1; profile.shadowDistance=29;
            profile.mainLightShadowmapResolution=2048;
            QualitySettings.renderPipeline=profile;
            Paint=new Material(meadow);
            var sun=new GameObject("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional; sun.color=Ink(0xffe7bc); sun.intensity=1.07f;
            sun.transform.rotation=Quaternion.Euler(38,-48,0);
            sun.shadows=LightShadows.Hard; sun.shadowBias=.45f; sun.shadowNormalBias=.42f;
            RenderSettings.sun=sun;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=Ink(0xdee6cb); RenderSettings.fogStartDistance=12; RenderSettings.fogEndDistance=68;
            Random.InitState(1877);
            Land();
            Scenery.Horizon();
            Player=new GameObject("Gardener").AddComponent<Walker>();
            Player.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
            Player.gameObject.AddComponent<Foley>();
            Player.gameObject.AddComponent<Grip>();
            Player.gameObject.AddComponent<FarmHud>();
            Player.gameObject.AddComponent<Garden>().crop=turnip;
            Produce.Spawn(Kind.Crate,new(-3.75f,.34f,-2.7f));
            Produce.Spawn(Kind.Bucket,new(-3,.26f,-3.15f));
            Produce.Spawn(Kind.Turnip,new(-3.6f,.19f,-3.45f));
            Player.transform.position=new(-3.2f,.08f,-7.55f);
            Player.Look(new(20,7));
            Scenery.Sky(Player.Eye,sky);
            gameObject.AddComponent<Orchard>().Plant(Player.Eye.transform);
        }
        void OnDestroy()
        {
            if(QualitySettings.renderPipeline==profile) QualitySettings.renderPipeline=previous;
            Destroy(profile);
        }
        public static float Height(float x,float z)
        {
            float t=SmoothStep(0,1,Clamp01((Max(Abs(x),Abs(z))-9)/8));
            return t*(1.9f+1.25f*Sin(x*.33f+z*.17f)+1.15f*Cos(z*.43f-x*.09f));
        }
        public static BoxCollider Solid(GameObject go,Vector3 p,Vector3 size)
        {
            var box=go.AddComponent<BoxCollider>();
            box.center=p; box.size=size;
            return box;
        }
        void Land()
        {
            var ground=new Forms();
            Vector3 V(int x,int z)=>new(x,Height(x,z),z);
            Color Grass(Vector3 v)=>Color.Lerp(Ink(0x539545),Ink(0xb9cc69),PerlinNoise(v.x*.18f+31,v.z*.18f+42));
            for(int x=-44;x<44;x++) for(int z=-44;z<44;z++)
            {
                ground.Turf(V(x,z),V(x,z+1),V(x+1,z+1),V(x+1,z),Grass);
            }
            var land=ground.Build("Orchard meadow");
            land.AddComponent<MeshCollider>().sharedMesh=land.GetComponent<MeshFilter>().sharedMesh;
            var rails=new Forms();
            var walls=new GameObject("Paddock");
            for(int side=0;side<4;side++)
            {
                var q=Quaternion.Euler(0,side*90,0);
                Vector3 P(int i)
                {
                    var v=q*new Vector3(i,0,16);
                    v.y=Height(RoundToInt(v.x),RoundToInt(v.z));
                    return v;
                }
                for(int i=-16;i<16;i+=2)
                {
                    Vector3 a=P(i),b=P(i+2);
                    rails.Box(a+Vector3.up*.52f,new(.16f,1.23f,.16f),Ink(0xad7142));
                    for(int n=0;n<2;n++)
                        rails.Bar(a+Vector3.up*(.42f+n*.45f),b+Vector3.up*(.42f+n*.45f),.12f,Ink(0xce995f));
                    Solid(walls,(a+b)*.5f+Vector3.up*.22f,side%2==0?new(2,1.94f,.18f):new(.18f,1.94f,2));
                }
            }
            rails.Build("Chestnut rails");
            var yard=new Forms();
            void Block(Vector3 p,Vector3 size,int color)
            {
                yard.Box(p,size,Ink(color)); Solid(walls,p,size);
            }
            Block(new(5,1.65f,6),new(6,3.3f,4),0xb95743);
            Block(new(5,.1125f,3.35f),new(3,.225f,1.3f),0xbd884e);
            for(int i=0;i<9;i++)
                yard.Box(new(5+(i-4)*.333f,.211f,3.35f),new(.32f,.037f,1.295f),Ink(i%3==1?0xd5a066:0xc28c56));
            for(int sign=-1;sign<=1;sign+=2)
            {
                float x=5+sign*.7f;
                yard.Box(new(x,1.42f,3.972f),new(1.38f,2.37f,.07f),Ink(0x823e30));
                yard.Box(new(5+sign*1.45f,1.41f,3.92f),new(.12f,2.45f,.13f),Ink(0xffe9b3));
                yard.Bar(new(5+sign*1.32f,.32f,3.918f),new(5+sign*.06f,2.54f,3.918f),.10f,Ink(0xecc994),.045f);
            }
            yard.Box(new(5,2.66f,3.92f),new(3.18f,.15f,.13f),Ink(0xffe9b3));
            Scenery.Barn(yard,walls);
            yard.Build("Red clover barn");
            Trail(walls);
        }
        void Trail(GameObject walls)
        {
            var trail=new Forms();
            for(int i=0;i<50;i++)
            {
                float z=3-i*.31f;
                Vector3 Edge(int j,float sign)
                {
                    float v=3-j*.31f;
                    float x=Orchard.PathX(v)+sign*(.99f+.125f*Sin(j*4+sign));
                    return new(x,Orchard.Ground(x,v)+.015f,v);
                }
                trail.Quad(Edge(i+1,-1),Edge(i,-1),Edge(i,1),Edge(i+1,1),Ink(0xddaa70));
                if(z< -9) continue;
                for(int j=0;j<4;j++)
                {
                    float x=Orchard.PathX(z)+Random.Range(-1,1f);
                    float s=Random.Range(.03f,.114f);
                    trail.Oval(new(x,.018f,z),new(s,.012f,s*.65f),Ink(j==0?0xb68355:0xf1c588),6,3);
                }
            }
            for(int i=0;i<6;i++)
            {
                float x=-9+i*1.8f;
                trail.Box(new(x,.52f,4.74f),new(.19f,1.07f,.19f),Ink(0xb17440));
                trail.Tube(new(x,1.054f,4.74f),new(x,1.194f,4.74f),.134f,.02f,Ink(0xeeba74),4);
                if(i==5) continue;
                for(int j=0;j<2;j++)
                    trail.Box(new(x+.9f,.41f+j*.41f,4.7f),new(1.8f,.17f,.095f),Ink(0xe0a565));
            }
            Solid(walls,new(-4.5f,.51f,4.74f),new(9.18f,1.02f,.19f));
            for(int i=0;i<4;i++)
            {
                var pos=new Vector3(i%2==0?2.79f:-2.79f,0,i<2?-2.79f:2.79f);
                trail.Tube(pos,pos+Vector3.up*.19f,.071f,.065f,Ink(0x995b36),7);
                trail.Tube(pos+Vector3.up*.19f,pos+Vector3.up*.21f,.065f,.055f,Ink(0xeec58a),7);
            }
            // A short hand-painted marker facing the approach to the garden.
            Vector3 sign=new(3.02f,.53f,-2.66f);
            trail.Box(sign-Vector3.up*.21f,new(.074f,.64f,.076f),Ink(0x90482e));
            trail.Box(sign,new(.51f,.35f,.054f),Ink(0xcb843d),Quaternion.Euler(0,0,-6));
            trail.Oval(sign+new Vector3(0,-.032f,-.031f),new(.084f,.081f,.012f),Ink(0xfff2c7),9,5);
            for(int j=-1;j<=1;j++)
                trail.Oval(sign+new Vector3(j*.044f,.068f,-.033f),new(.024f,.055f,.014f),Ink(0x487734),6,4,Quaternion.Euler(0,0,-j*46));
            trail.Build("Sunflower lane");
        }
    }
}