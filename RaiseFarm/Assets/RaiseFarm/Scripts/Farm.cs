using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    public sealed class Farm : MonoBehaviour
    {
        public Shader meadow;
        public Crop turnip;
        public Walker Player {get;private set;}
        UniversalRenderPipelineAsset profile;
        void Awake()
        {
            // Keep the project's shared quality asset untouched.
            profile=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            profile.renderScale=1; profile.shadowDistance=23;
            QualitySettings.renderPipeline=profile;
            Paint=new Material(meadow);
            var sun=new GameObject("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional; sun.color=Ink(0xffe7bc); sun.intensity=1.07f;
            sun.transform.rotation=Quaternion.Euler(38,-48,0);
            sun.shadows=LightShadows.Hard; sun.shadowBias=.45f; sun.shadowNormalBias=.42f;
            RenderSettings.sun=sun;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=Ink(0xdee6cb); RenderSettings.fogStartDistance=12; RenderSettings.fogEndDistance=68;
            Land();
            Player=new GameObject("Gardener").AddComponent<Walker>();
            Player.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
            Player.gameObject.AddComponent<Grip>();
            Player.gameObject.AddComponent<Garden>().crop=turnip;
            Produce.Spawn(Kind.Crate,new(-3.75f,.34f,-2.7f));
            Produce.Spawn(Kind.Bucket,new(-3,.26f,-3.15f));
            Produce.Spawn(Kind.Turnip,new(-3.6f,.19f,-3.45f));
            Player.transform.position=new(0,.08f,-6);
        }
        void OnDestroy()
        {
            if(QualitySettings.renderPipeline==profile) QualitySettings.renderPipeline=null;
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
            Color Grass(Vector3 v)=>Color.Lerp(Ink(0x86a74e),Ink(0xb2c666),PerlinNoise(v.x*.18f+31,v.z*.18f+42));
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
            yard.Build("Barn footprint");
        }
    }
}