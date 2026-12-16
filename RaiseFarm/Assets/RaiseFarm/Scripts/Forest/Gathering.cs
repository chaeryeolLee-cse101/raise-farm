using UnityEngine;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed class Gathering
    {
        struct Particle
        {
            public Transform shape;
            public Vector3 speed;
            public float time;
            public bool grain,edible;
        }
        readonly Particle[] pool=new Particle[96];
        readonly Mesh grain,earth,water;
        int head;
        readonly Transform bird,left,right;
        int meal=-1;
        float drip;
        public Gathering(Material wood)
        {
            var group=new GameObject("Brook life").transform;
            Mesh Bead(Color c,Vector3 scale)
            {
                var f=new Forms(); f.Oval(Vector3.zero,scale,c,6,4);return f.Bake("Scatter");
            }
            grain=Bead(Ink(0xffd35c),new(1,.8f,1.4f));earth=Bead(Ink(0x704532),Vector3.one);water=Bead(Ink(0x88b9c8),new(.64f,1.62f,.64f));
            for(int i=0;i<pool.Length;i++)
            {
                var obj=new GameObject("Particle");obj.transform.SetParent(group);
                obj.AddComponent<MeshFilter>();obj.AddComponent<MeshRenderer>().sharedMaterial=wood;
                obj.SetActive(false);pool[i].shape=obj.transform;
            }
            var body=new Forms();body.Oval(Vector3.zero,new(.096f,.091f,.17f),Ink(0x44362b));
            body.Oval(new(0,.088f,.116f),Vector3.one*.067f,Ink(0x241f1a));
            body.Tube(new(0,.08f,.144f),new(0,.063f,.227f),.031f,.002f,Ink(0xeab35a),6);
            bird=body.Build("Sparrow",group,wood).transform;
            var wing=new Forms();wing.Oval(new(.14f,0,0),new(.16f,.03f,.089f),Ink(0x3b332c));
            left=wing.Build("Wing",bird,wood).transform;right=wing.Build("Wing",bird,wood).transform;
            right.localScale=new(-1,1,1);bird.gameObject.SetActive(false);
        }
        void Emit(Vector3 p,Vector3 v,Mesh mesh,float size,bool edible=false)
        {
            ref var a=ref pool[head];head=(head+1)%pool.Length;
            a.shape.gameObject.SetActive(true);a.shape.GetComponent<MeshFilter>().sharedMesh=mesh;
            a.shape.localScale=Vector3.one*size;a.shape.position=p;a.speed=v;a.time=Time.time;a.grain=mesh==grain;a.edible=edible;
        }
        public void Spill(Vector3 point,int count,bool edible=true)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 dir=Random.insideUnitSphere*1.35f;dir.y=1.56f;dir.x=-Abs(dir.x);
                Emit(point,edible?dir:Vector3.up*.73f+Random.insideUnitSphere*.68f,grain,.039f,edible);
            }
        }
        public void Clear(){foreach(var p in pool)p.shape.gameObject.SetActive(false);meal=-1;bird.gameObject.SetActive(false);}
        public bool Pick(Vector3 p)
        {
            foreach(var a in pool)
                if(a.shape.gameObject.activeSelf && a.edible && Vector3.Distance(p,a.shape.position)<2.33f)
                {a.shape.gameObject.SetActive(false);return true;}
            return false;
        }
        public void Soil(Vector3 point,int n)
        {
            for(int i=0;i<n;i++)Emit(point+Vector3.up*.13f,Vector3.up*1.65f+Random.insideUnitSphere*1.4f,earth,Random.Range(.024f,.074f));
        }
        public void Pour(Transform eye,Vector3 goal)
        {
            for(int i=0;i<22;i++)
            {
                Vector3 a=eye.TransformPoint(.1f,-.1f,.33f);
                float t=Random.Range(.31f,.61f);
                Emit(a,(goal+Random.insideUnitSphere*.24f-a)/t+Vector3.up*t*4.9f,water,.017f);
            }
        }
        public void Tick(float dt,Walker walker,bool carrying)
        {
            if(carrying && Time.time>drip)
            {
                drip=Time.time+.51f;
                Emit(walker.Eye.transform.TransformPoint(.12f,-.13f,.32f),Vector3.down,water,.009f);
            }
            for(int i=0;i<pool.Length;i++)
            {
                ref var a=ref pool[i];if(!a.shape.gameObject.activeSelf)continue;
                a.speed+=Physics.gravity*dt;
                var p=a.shape.position+a.speed*dt;
                if(p.y<.044f)
                {
                    if(!a.grain || Time.time-a.time>48){a.shape.gameObject.SetActive(false);continue;}
                    a.speed=Vector3.zero;p.y=.044f;
                    if(a.edible && meal<0 && Time.time-a.time>4 && Vector3.Distance(p,walker.transform.position)>1.75f)
                    {
                        meal=i;bird.position=p+new Vector3(-2,3,3);bird.gameObject.SetActive(true);
                    }
                }
                a.shape.position=p;
            }
            if(meal<0)return;
            ref var food=ref pool[meal];var target=food.shape.position+Vector3.up*.075f;
            bool flee=Vector3.Distance(walker.transform.position,food.shape.position)<1.65f || !food.shape.gameObject.activeSelf;
            if(flee)target=bird.position+new Vector3(1,2,2);
            bird.position=Vector3.MoveTowards(bird.position,target,dt*2.57f);
            if(bird.position.y>5){bird.gameObject.SetActive(false);meal=-1;return;}
            float flap=Sin(Time.time*30)*57;
            left.localRotation=Quaternion.Euler(0,0,flap);right.localRotation=Quaternion.Euler(0,0,-flap);
            if(!flee && (bird.position-target).sqrMagnitude<.02f)food.shape.gameObject.SetActive(false);
        }
    }
}