using UnityEngine;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public sealed class ForestEffects
    {
        struct Chip
        {
            public Transform t;
            public Vector3 speed;
            public float life;
        }
        readonly Chip[] chips=new Chip[90];
        readonly Transform[] birds=new Transform[7],wings=new Transform[14];
        readonly Vector3[] start=new Vector3[7];
        readonly Transform[] flecks=new Transform[44];
        readonly AudioClip[] clips=new AudioClip[5];
        readonly AudioSource voice;
        float lift=-100;
        public void Dispose(){foreach(var clip in clips)if(clip)Object.Destroy(clip);}
        int next;
        public ForestEffects(Material wood,Material glow,GameObject owner)
        {
            voice=owner.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            var group=new GameObject("Forest movement").transform;
            var chip=new Forms();
            chip.Tube(new(-.46f,0,0),new(.48f,.06f,0),.154f,.041f,Ink(0xc9955c),4);
            chip.Tri(new(-.42f,-.04f,-.116f),new(-.36f,.09f,.112f),new(.4f,.12f,.21f),Ink(0xc39861));
            var first=chip.Build("Splinter",group,wood);
            first.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            first.SetActive(false);
            for(int i=0;i<chips.Length;i++)
                chips[i].t=(i==0?first:Object.Instantiate(first,group)).transform;
            var wing=new Forms();
            wing.Tri(Vector3.zero,new(.43f,.14f,-.16f),new(.15f,0,.109f),Ink(0x272421));
            wing.Tri(Vector3.zero,new(0,0,-.11f),new(.43f,.14f,-.16f),Ink(0x383026));
            var body=new Forms();body.Oval(Vector3.zero,new(.061f,.055f,.195f),Ink(0x211d16));
            for(int i=0;i<birds.Length;i++)
            {
                birds[i]=body.Build("Blackbird",group,wood).transform;
                for(int j=0;j<2;j++)
                {
                    var t=wing.Build("Wing",birds[i],wood).transform;
                    wings[2*i+j]=t;t.localScale=new(j==0?1:-1,1,1);
                }
                birds[i].gameObject.SetActive(false);
            }
            var fleck=new Forms();
            fleck.Oval(Vector3.zero,Vector3.one,Ink(0xffc970),5,3);
            var pollen=fleck.Build("Sun dust",group,glow);
            for(int i=0;i<flecks.Length;i++)
            {
                flecks[i]=i==0?pollen.transform:Object.Instantiate(pollen,group).transform;
                flecks[i].GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for(int i=0;i<5;i++) clips[i]=Make(i);
        }
        AudioClip Make(int id)
        {
            int hz=32000;
            float length=id switch {0=>.44f,1=>.46f,2=>1.96f,3=>1.71f,_=>1.3f};
            float[] pcm=new float[(int)(hz*length)];
            var rand=new System.Random(id+552);
            float low=0,mid=0,crackle=0;
            for(int i=0;i<pcm.Length;i++)
            {
                float t=i/(float)hz;
                float n=(float)rand.NextDouble()*2-1;
                low+=(n-low)*.04f;mid+=(n-mid)*.26f;
                float Wave(float f)=>Sin(2*PI*f*t);
                crackle=rand.NextDouble()<.0018?1:crackle*.992f;
                float sample=id switch
                {
                    0=>low*Exp(-Pow((t-.306f)*14,2))*1.32f,
                    1=>(.45f*Wave(163-130*t)+.24f*Wave(346)+.15f*Wave(568)+.46f*mid)*Exp(-19*t)+.43f*n*Exp(-97*t),
                    2=>(mid*.66f+n*.28f+low)*crackle*(.46f+.6f*t)+(.11f*Wave(71+14*t)+.06f*Wave(145+26*t)+.36f*low)*Sin(t*PI/length),
                    3=>(1.8f*low+.39f*Wave(65-12*t))*Exp(-3.7f*t)+crackle*mid*.51f*Exp(-2*t),
                    _=>(.125f*Wave(583)+.096f*Wave(874)+.07f*Wave(1166))*Exp(-3*t)
                };
                pcm[i]=Clamp(sample*Clamp01(t*660)*Clamp01((length-t)*15),-1,1);
            }
            var clip=AudioClip.Create("Grove "+id,pcm.Length,1,hz,false);
            clip.SetData(pcm,0);return clip;
        }
        public void Play(int i,float level)
        {
            if(!clips[i] || clips[i].samples==0) clips[i]=Make(i);
            voice.pitch=i==1?Random.Range(.92f,1.07f):1;
            voice.PlayOneShot(clips[i],level);
        }
        void Throw(Vector3 p,Vector3 v,float size)
        {
            ref Chip c=ref chips[next];next=(next+1)%chips.Length;
            c.life=1.37f;c.t.position=p;c.t.localScale=Vector3.one*size;
            c.t.gameObject.SetActive(true);c.speed=v;
        }
        public void Hit(Vector3 p,Vector3 d,int count,FarmWatch watch=null)
        {
            if(watch)watch.Emit(Chirp.Chop,clips[1]);else Play(1,.91f);
            for(int i=0;i<8+count*3;i++)
                Throw(p,d*Random.Range(.31f,1.42f)+Random.insideUnitSphere*2.14f+Vector3.up*1.47f,Random.Range(.023f,.105f));
        }
        public void Land(Vector3 p,Vector3 d)
        {
            sung=false;Play(3,.98f); lift=Time.time;
            for(int i=0;i<41;i++)
                Throw(p+d*Random.Range(.8f,4.25f)+Vector3.up*.15f,Random.insideUnitSphere*2.04f+Vector3.up*1.23f,Random.Range(.05f,.14f));
            for(int i=0;i<7;i++)
            {
                start[i]=p+Random.insideUnitSphere*1.29f+Vector3.up*1.22f;
                birds[i].gameObject.SetActive(true);
            }
        }
        bool sung;
        public void Tick(float dt,Light fire,ForestTree tree,float opening)
        {
            float t=Time.time;
            fire.intensity=1.9f+.44f*Sin(23*t);
            fire.transform.parent.GetChild(1).localScale=new(1,.91f+.14f*Sin(18*t)+.09f*Cos(t*29),1);
            for(int i=0;i<chips.Length;i++)
            {
                ref Chip c=ref chips[i];if(c.life<=0) continue;
                c.speed+=Physics.gravity*dt;
                c.t.position+=c.speed*dt;
                c.t.Rotate(573*dt,371*dt,160*dt);
                c.life-=dt;
                if(c.life<=0 || c.t.position.y<.033f){c.life=0;c.t.gameObject.SetActive(false);}
            }
            for(int i=0;i<flecks.Length;i++)
            {
                bool ember=i<10;
                float phase=t*(ember?.82f:.21f)+i*.617f;
                float u=phase-Floor(phase);
                var pos=ember?fire.transform.position:tree.Hinge;
                float r=ember?.15f:1.9f;
                flecks[i].position=pos+new Vector3(Sin(i*5.23f+phase)*r,u*(ember?.86f:2.39f),Cos(i*3.67f+phase*.7f)*r);
                flecks[i].localScale=Vector3.one*((ember?.014f:.008f*opening)*Sin(u*PI));
            }
            float age=t-lift;
            if(age>4.2f)return;
            if(!sung && age>.54f){sung=true;Play(4,.58f);}
            for(int i=0;i<7;i++)
            {
                float a=Max(0,age-i*.049f);
                var v=Quaternion.Euler(0,27*i-103,0)*Vector3.forward;
                birds[i].position=start[i]+v*a*3.51f+Vector3.up*(2.27f*a+.48f*Sin(2*a));
                birds[i].rotation=Quaternion.LookRotation(v);
                for(int j=0;j<2;j++) wings[2*i+j].localRotation=Quaternion.Euler(0,0,(j==0?1:-1)*Sin(35*a+i)*57);
                if(age>4) birds[i].gameObject.SetActive(false);
            }
        }
    }
}