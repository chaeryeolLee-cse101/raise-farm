using UnityEngine;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Gathering
    {
        struct Particle
        {
            public Transform shape;
            public MeshRenderer surface;
            public Vector3 speed,spin;
            public float time;
            public bool grain,edible,stream;
        }
        const float Ground=.044f;
        readonly Particle[] pool=new Particle[96];
        readonly Mesh grain,earth,water,pebble;
        readonly Transform scoop;
        readonly Material fragments;
        Material film;
        int head;
        readonly Transform bird,left,right;
        int meal=-1;
        float drip;
        public Gathering(Material wood)
        {
            fragments=wood;
            var group=new GameObject("Brook life").transform;
            Mesh Bead(Color c,Vector3 scale)
            {
                var f=new Forms(); f.Oval(Vector3.zero,scale,c,6,4);return f.Bake("Scatter");
            }
            grain=Bead(Ink(0xffd35c),new(1,.8f,1.4f));earth=Bead(Ink(0x704532),Vector3.one);water=Bead(Ink(0x88b9c8),new(.64f,1.62f,.64f));
            // A rough clump is held between the curled fingers until the hand
            // rolls over. Its broken pieces use the existing particle pool.
            var clod=new Forms();
            clod.Oval(Vector3.zero,new(.94f,.72f,1),Ink(0x66402a),7,5);
            clod.Oval(new(.46f,.22f,.33f),new(.63f,.55f,.71f),Ink(0x875335),6,4);
            clod.Oval(new(-.46f,.05f,-.29f),new(.69f,.57f,.79f),Ink(0x835233),6,4);
            clod.Oval(new(-.21f,.43f,.16f),new(.58f,.42f,.54f),Ink(0x93674b),6,4);
            for(int i=0;i<11;i++)
            {
                float a=i*2.4f;
                clod.Oval(new(.84f*Cos(a),.31f*Sin(a*1.4f)+.32f,.85f*Sin(a)),new(.30f,.27f,.31f),
                    Ink(i%3==1?0x825731:i%3==0?0x67432c:0x976c42),5,3);
            }
            scoop=clod.Build("Handful of loam",group,wood).transform;
            pebble=scoop.GetComponent<MeshFilter>().sharedMesh;
            scoop.gameObject.SetActive(false);
            for(int i=0;i<pool.Length;i++)
            {
                var obj=new GameObject("Particle");obj.transform.SetParent(group);
                obj.AddComponent<MeshFilter>();
                pool[i].surface=obj.AddComponent<MeshRenderer>();
                pool[i].surface.sharedMaterial=wood;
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
            if(a.stream)a.surface.sharedMaterial=fragments;
            if(a.spin!=Vector3.zero || a.stream){
                a.stream=false;a.spin=Vector3.zero;a.shape.localRotation=Quaternion.identity;
            }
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
        public void Clear(){scoop.gameObject.SetActive(false);foreach(var p in pool)p.shape.gameObject.SetActive(false);meal=-1;bird.gameObject.SetActive(false);}
        public bool Pick(Vector3 p)
        {
            foreach(var a in pool)
                if(a.shape.gameObject.activeSelf && a.edible && Vector3.Distance(p,a.shape.position)<2.33f)
                {a.shape.gameObject.SetActive(false);return true;}
            return false;
        }
        // Re-use the rough clods and the existing pool. The angle sequence is
        // local to a stroke, so it doesn't draw from the global gameplay RNG.
        public void Disturb(Vector3 surface,Vector3 pull,Vector3 across,float halfWidth,int beat)
        {
            bool hoe=beat is 3 or 4;
            bool scrape=beat==4 || beat>=5;
            int count=scrape?4:hoe?10:5;
            for(int i=0;i<count;i++){
                float phi=2.399963f*i+beat*1.65f;
                float x=Sin(phi),z=Cos(phi);
                float speed=Repeat(i*.381966f+beat*.217f,1);
                Vector3 origin=surface+across*(x*halfWidth)+pull*(z*.015f);
                float up=scrape?.84f+speed*.53f:hoe?1.28f+speed*.68f:.94f+speed*.63f;
                Vector3 kick=pull*(hoe?.65f+.32f*z:.42f*z)+across*(x*(hoe?.67f:.47f));
                if(beat>=5)kick=pull*(.72f+.228f*z)+across*(.32f*x);
                float size=(hoe?.014f:.009f)+speed*(hoe?.012f:.009f);
                ref var clod=ref pool[head];
                Emit(origin,kick+Vector3.up*up,pebble,size);
                clod.shape.localScale=new Vector3(1+.27f*z,.57f+.26f*x,.68f+.22f*z)*size;
                clod.shape.localRotation=Quaternion.Euler(54*z,61*phi,67*x);
                clod.spin=(across*(hoe?620:370)+pull*(230*x))*(.75f+speed*.5f);
            }
        }
        public void Chaff(Vector3 point,Vector3 across,Vector3 along)
        {
            for(int i=0;i<12;i++){
                float v=Sin(i*2.39996f),u=Cos(i*2.39996f);
                ref var husk=ref pool[head];
                Emit(point+across*(v*.069f)+Vector3.up*(.046f+.018f*u),
                    Vector3.up*(.74f+.45f*u)+across*(-.37f+.41f*v)+along*(.36f*u),grain,.011f);
                husk.shape.localScale=Vector3.Scale(husk.shape.localScale,new Vector3(.54f,.68f,1.51f));
                husk.spin=(across*(540*v)+along*(420*u));
            }
        }
        public void Soil(Vector3 point,int n)
        {
            for(int i=0;i<n;i++)Emit(point+Vector3.up*.13f,Vector3.up*1.65f+Random.insideUnitSphere*1.4f,earth,Random.Range(.024f,.074f));
        }
        public void CupSoil(Vector3 point,float amount,int beat)
        {
            if(!scoop.gameObject.activeSelf)scoop.gameObject.SetActive(true);
            scoop.SetPositionAndRotation(point,Quaternion.Euler(amount*47,beat*116,-29*amount));
            scoop.localScale=new Vector3(1.07f,.88f,1)*((.054f+.007f*Sin(beat*1.84f))*Sqrt(amount));
        }

        public void HideSoil()
        {
            if(scoop)scoop.gameObject.SetActive(false);
        }

        public void ReleaseSoil(Vector3 speed)
        {
            if(!scoop || !scoop.gameObject.activeSelf)return;
            scoop.gameObject.SetActive(false);
            float size=scoop.localScale.x;
            for(int i=0;i<8;i++)
            {
                float phi=i*2.4f;
                var scatter=new Vector3(Cos(phi),.48f*Sin(1.3f*phi),Sin(phi));
                Emit(scoop.position+scatter*(size*.55f),speed+scatter*.38f,
                    i<3?pebble:earth,size*(i==0?.56f:i<3?.38f:.185f));
            }
        }
        public void Rake(Vector3 point,Vector3 direction,float lift)
        {
            for(int i=0;i<5;i++)
            {
                var origin=point+Random.insideUnitSphere*.039f;
                origin.y=Max(.078f,point.y);
                var v=direction*Random.Range(.34f,.88f)+Random.insideUnitSphere*.29f;
                v.y+=Random.Range(.46f,.94f)+lift*.26f;
                Emit(origin,v,earth,Random.Range(.006f,.021f));
            }
        }
        // Integrate the same 22 drops over the tipping motion. Use the actual
        // work interval, so interrupted actions and different frame rates don't
        // replay an emission or leave a second burst at the end.
        internal void Tip(Transform cup,Vector3 goal,float from,float through,float dt)
        {
            const int drops=22;
            int count(float p)=>RoundToInt(drops*InverseLerp(.29f,.85f,p));
            int first=count(from),last=count(through);
            if(first>=last)return;
            if(!film)film=cup.GetComponent<MeshRenderer>().sharedMaterial;
            var rim=cup.TransformPoint(0,0,.047f);
            goal.y=Ground;
            Vector3 ahead=Vector3.ProjectOnPlane(goal-rim,Vector3.up).normalized;
            Vector3 across=Vector3.Cross(Vector3.up,ahead);
            for(int i=first;i<last;i++){
                float f=(i+.5f)/drops;
                float line=Sin(i*2.4f),weight=Sin(PI*f);
                var fromLip=rim+across*(line*.012f);
                var land=goal+across*(line*(.067f+.084f*f))+ahead*(.092f*Cos(i*1.8f)-.034f);
                float flight=.411f-.057f*f+.013f*Cos(i*1.43f);
                // Tick applies gravity before moving. Account for that step.
                Vector3 v=(land-fromLip)/flight-Physics.gravity*((flight+dt)*.5f);
                v.y=Min(v.y,-.07f);
                float radius=.0107f+.0029f*weight+.00082f*line;
                int slot=head;
                Emit(fromLip,v,water,radius);
                ref var a=ref pool[slot];
                a.stream=true;
                a.surface.sharedMaterial=film;
                a.shape.localScale=new Vector3(radius,radius*(1.19f+.68f*weight),radius);
                a.shape.up=v;
            }
        }

        public void Pour(Transform eye,Vector3 goal,Vector3? source=null)
        {
            for(int i=0;i<22;i++)
            {
                Vector3 a=source??eye.TransformPoint(.004f,-.118f,.46f);
                float t=Random.Range(.31f,.61f);
                Emit(a,(goal+Random.insideUnitSphere*.24f-a)/t+Vector3.up*t*4.9f,water,.017f);
            }
        }
        public void Tick(float dt,Walker walker,bool carrying)
        {
            if(carrying && Time.time>drip)
            {
                drip=Time.time+.51f;
                Emit(walker.Eye.transform.TransformPoint(.009f,-.145f,.432f),Vector3.down,water,.009f);
            }
            for(int i=0;i<pool.Length;i++)
            {
                ref var a=ref pool[i];if(!a.shape.gameObject.activeSelf)continue;
                if(a.spin!=Vector3.zero)a.shape.Rotate(a.spin*dt,Space.World);
                a.speed+=Physics.gravity*dt;
                if(a.stream)a.shape.up=a.speed;
                var p=a.shape.position+a.speed*dt;
                if(p.y<Ground)
                {
                    if(!a.grain || Time.time-a.time>48){a.shape.gameObject.SetActive(false);continue;}
                    a.speed=Vector3.zero;p.y=Ground;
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
