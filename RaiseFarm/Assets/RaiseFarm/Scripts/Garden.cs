using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    [DefaultExecutionOrder(30)]
    public sealed class Garden : MonoBehaviour
    {
        public sealed class Bed
        {
            public readonly Plot plot=new();
            public Vector3 point;
            public GameObject flat,tilled,seeds;
            public Transform plant;
            public MeshRenderer dirt;
            public float stage, visual, wet;
        }
        public Bed[] Beds {get;}=new Bed[25];
        public Tool Current {get;private set;}
        public Bed Aim {get;private set;}
        public bool Busy => working!=null;
        public bool Ripe => Aim!=null && Aim.stage>=3;
        public Crop crop;
        Foley sound;
        Walker player;
        Grip grip;
        Transform focus;
        HandTools tools;
        Spray spray;
        Bed working;
        float phase,equip,waterClock;
        bool struck;
        MaterialPropertyBlock tint;
        static readonly int Tint=Shader.PropertyToID("_Tint");

        void Start()
        {
            sound=GetComponent<Foley>();
            tint=new MaterialPropertyBlock();
            player=GetComponent<Walker>(); grip=GetComponent<Grip>();
            var parent=new GameObject("Kitchen garden").transform;
            tools=new HandTools(player.Eye.transform);
            spray=new Spray(parent);
            var rim=new Forms();
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
            {
                rim.Box(new(i*.505f,.16f,j*.393f),new(.028f,.014f,.25f),Ink(0xffea8d));
                rim.Box(new(i*.393f,.16f,j*.505f),new(.25f,.014f,.028f),Ink(0xffea8d));
            }
            focus=rim.Build("Selected plot",parent).transform;
            focus.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var baseSoil=new Forms();
            baseSoil.Box(new(0,-.03f,0),new(5.67f,.096f,5.67f),Ink(0x825235));
            for(int i=0;i<25;i++)
            {
                var b=Beds[i]=new Bed {point=new((i%5-2)*1.1f,0,(i/5-2)*1.1f)};
                var tile=new GameObject($"Row {i/5+1} plot {i%5+1}").transform;
                tile.SetParent(parent,false); tile.position=b.point;
                Farm.Solid(tile.gameObject,new(0,.02f,0),new(1.1f,.094f,1.1f));
                var soil=new Forms(); var furrows=new Forms();
                // Taper each bed and break up the edges of the tilled border.
                Vector3 Edge(int n)
                {
                    float a=(n+.5f)*PI/8;
                    var v=new Vector3(Cos(a),0,Sin(a));
                    return v/Max(Abs(v.x),Abs(v.z));
                }
                var earth=Ink(i%3==1?0xb67b4c:0xac744b);
                for(int j=0;j<16;j++)
                {
                    Vector3 a=Edge(j), c=Edge(j+1);
                    Vector3 Top(Vector3 v)=>v*(.467f+.018f*Sin(v.z*17+i+v.x*5))+Vector3.up*.075f;
                    soil.Tri(Vector3.up*.087f,Top(c),Top(a),earth);
                    soil.Quad(a*.548f,Top(a),Top(c),c*.548f,earth*.93f);
                }
                furrows.Box(new(0,.013f,0),new(1.054f,.062f,1.054f),Ink(0x94603e));
                for(int k=-2;k<=2;k++)
                    furrows.Oval(new(k*.207f,.041f,0),new(.125f,.096f,.535f),Ink(k%2==0?0xbd794c:0xb16b43),9,5);
                for(int j=0;j<8;j++)
                {
                    float x=Random.Range(-.46f,.46f),z=Random.Range(-.45f,.45f);
                    soil.Oval(new(x,.079f,z),new(.04f,.021f,.024f),Ink(j%2==0?0x986143:0xcd9461),5,3);
                }
                b.flat=soil.Build("Loam",tile);
                b.tilled=furrows.Build("Ridges",tile); b.tilled.SetActive(false);
                b.dirt=b.tilled.GetComponent<MeshRenderer>();
                var seed=new Forms();
                for(int j=-1;j<=1;j++) seed.Oval(new(0,.141f,.089f*j),new(.028f,.021f,.04f),Ink(0xfede89),6,4);
                b.seeds=seed.Build("Seeds",tile); b.seeds.SetActive(false);
                var plant=new Forms(); Produce.Root(plant,Vector3.zero,1.55f);
                b.plant=plant.Build("Turnip",tile).transform;
                b.plant.localRotation=Quaternion.Euler(0,i*137,0);
                b.plant.gameObject.SetActive(false);
            }
            baseSoil.Build("Garden edge",parent);
            InvokeRepeating(nameof(CheckGrowth),.1f,.1f);
        }
        void CheckGrowth()
        {
            foreach(var b in Beds)
                if(b.plot.State==Soil.Growing) b.stage=b.plot.Growth(Time.timeAsDouble,crop.secondsPerStage);
        }
        void Sprout(Bed b)
        {
            if(b.plot.State!=Soil.Growing) return;
            if(b.wet<1)
            {
                b.wet=Min(1,b.wet+Time.deltaTime*.72f);
                tint.SetColor(Tint,Color.Lerp(Color.white,Ink(0x927e84),SmoothStep(0,1,b.wet)));
                b.dirt.SetPropertyBlock(tint);
            }
            if(b.visual>=3) return;
            b.visual=MoveTowards(b.visual,b.stage,Time.deltaTime*.13f);
            float t=b.visual;
            if(t>.03f && !b.plant.gameObject.activeSelf)
            {
                b.seeds.SetActive(false); b.plant.gameObject.SetActive(true);
            }
            float size=.05f+.35f*SmoothStep(0,1,t)+.33f*SmoothStep(0,1,t-1)+.27f*SmoothStep(0,1,t-2);
            b.plant.localScale=Vector3.one*size;
            b.plant.localPosition=Vector3.up*(.125f-size*.17f+.295f*SmoothStep(0,1,(t-1.25f)/1.75f));
        }
        Bed Select()
        {
            if(grip.Held || grip.Target) return null;
            Transform eye=player.Eye.transform;
            const float reach=3.65f;
            bool blocked=Physics.Raycast(eye.position,eye.forward,out var hit,reach);
            float nearest=blocked?hit.distance:reach;
            Bed picked=null;
            // Foliage is selectable without making a solid obstacle in the row.
            foreach(var bed in Beds)
            {
                if(bed.stage<3) continue;
                for(int i=0;i<2;i++)
                {
                    Vector3 offset=bed.plant.position+Vector3.up*(i*.28f)-eye.position;
                    float d=Vector3.Dot(offset,eye.forward);
                    if(d<0 || d>nearest || (offset-eye.forward*d).sqrMagnitude>.056f) continue;
                    nearest=d;
                    picked=bed;
                }
            }
            if(picked!=null) return picked;
            if(!blocked) return null;
            Vector3 p=hit.point;
            if(Abs(p.x)>=2.75f || Abs(p.z)>=2.75f || p.y>.12f || hit.rigidbody!=null) return null;
            return Beds[RoundToInt(p.x/1.1f)+2+5*(RoundToInt(p.z/1.1f)+2)];
        }
        public void Choose(Tool t)
        {
            if(Busy || Current==t) return;
            Current=t; equip=1;
        }
        public bool Use()
        {
            if(Aim==null || Busy || grip.Held || !Aim.plot.Accepts(Current)) return false;
            phase=waterClock=0; struck=false;
            working=Aim;
            return true;
        }
        public bool Harvest()
        {
            if(Busy || Aim==null || grip.Held || !Aim.plot.Pull(Time.timeAsDouble,crop.secondsPerStage)) return false;
            var b=Aim;
            b.stage=b.visual=b.wet=0;
            b.tilled.SetActive(false); b.flat.SetActive(true);
            b.dirt.SetPropertyBlock(null);
            b.plant.gameObject.SetActive(false);
            var root=Produce.Spawn(crop.harvest,b.point+Vector3.up*.34f,1.55f);
            root.Body.linearVelocity=Vector3.up*3.55f+transform.right*.35f;
            root.Body.angularVelocity=transform.forward*3;
            sound.Play(Sound.Pull);
            spray.Dig(b.point,14);
            return true;
        }
        void Strike()
        {
            var b=working;
            if(!b.plot.Apply(Current,Time.timeAsDouble)) return;
            if(Current==Tool.Hoe)
            {
                b.flat.SetActive(false); b.tilled.SetActive(true);
                sound.Play(Sound.Hoe);
                spray.Dig(b.point,23);
            }
            if(Current==Tool.Seed) {sound.Play(Sound.Seeds); b.seeds.SetActive(true);}
        }
        void LateUpdate()
        {
            Aim=Select();
            if(focus.gameObject.activeSelf!=(Aim!=null)) focus.gameObject.SetActive(Aim!=null);
            if(Aim!=null) focus.position=Aim.point;
            var k=Keyboard.current;
            if(player.Active && k!=null && Mouse.current!=null && !grip.Held && grip.LastUse!=Time.frameCount)
            {
                if(k.digit1Key.wasPressedThisFrame) Choose(Tool.Hoe);
                if(k.digit2Key.wasPressedThisFrame) Choose(Tool.Seed);
                if(k.digit3Key.wasPressedThisFrame) Choose(Tool.Water);
                if(Mouse.current.leftButton.wasPressedThisFrame) Use();
                if(k.eKey.wasPressedThisFrame) Harvest();
            }
            float dt=Time.deltaTime;
            equip=MoveTowards(equip,0,dt*6);
            tools.Pose(Current,player,!grip.Held,phase,equip);
            if(Busy)
            {
                if(Current==Tool.Water && phase==0) sound.Play(Sound.Stream);
                phase+=dt/(Current==Tool.Water?1.42f:.59f);
                if(Current==Tool.Water && phase>.16f && phase<.69f)
                {
                    waterClock+=dt;
                    while(waterClock>.019f)
                    {
                        spray.Drop(tools.Spout,working.point);
                        waterClock-=.019f;
                    }
                }
                if(!struck && phase>=(Current==Tool.Hoe?.6f:.48f)) { struck=true; Strike(); }
                if(phase>=1) { working=null; phase=0; }
            }
            foreach(var bed in Beds) Sprout(bed);
            spray.Tick(dt);
        }
    }
}