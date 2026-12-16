using UnityEngine;
using static RaiseFarm.Forms;

namespace RaiseFarm
{
    // Bounded pool for ballistic droplets and clods.
    public sealed class Spray
    {
        struct Fleck
        {
            public Transform shape;
            public Vector3 speed;
            public float life;
        }
        readonly Fleck[] flecks=new Fleck[96];
        readonly Mesh soil,water;
        int next;
        public Spray(Transform parent)
        {
            Mesh Piece(Color c,Vector3 size)
            {
                var form=new Forms(); form.Oval(Vector3.zero,size,c,5,3);
                return form.Bake("Fleck");
            }
            soil=Piece(Ink(0x84472a),Vector3.one);
            water=Piece(Ink(0x88e6ff),new(.67f,1.52f,.67f));
            for(int i=0;i<flecks.Length;i++)
            {
                var go=new GameObject("Fleck");
                go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial=Paint;
                go.SetActive(false);
                flecks[i].shape=go.transform;
            }
        }
        void Emit(Vector3 point,Vector3 speed,float size,bool wet,float life)
        {
            ref var f=ref flecks[next];
            next=(next+1)%flecks.Length;
            f.shape.gameObject.SetActive(true);
            f.shape.GetComponent<MeshFilter>().sharedMesh=wet?water:soil;
            f.shape.position=point; f.shape.localScale=Vector3.one*size;
            f.life=life; f.speed=speed;
        }
        public void Dig(Vector3 point,int count)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 v=Random.insideUnitSphere*1.55f;
                v.y=Random.Range(1.4f,3.1f);
                Emit(point+Vector3.up*.08f,v,Random.Range(.017f,.072f),false,1);
            }
        }
        public void Drop(Vector3 start,Vector3 goal)
        {
            float t=Random.Range(.42f,.52f);
            goal+=Vector3.Scale(Random.insideUnitSphere,new(.39f,0,.39f));
            Emit(start,(goal-start)/t+Vector3.up*(4.905f*t),Random.Range(.007f,.014f),true,.7f);
        }
        public void Tick(float dt)
        {
            for(int i=0;i<flecks.Length;i++)
            {
                ref var f=ref flecks[i];
                if(f.life<=0) continue;
                f.speed+=Physics.gravity*dt;
                f.shape.position+=f.speed*dt;
                f.shape.up=f.speed.normalized;
                f.life-=dt;
                if(f.life<=0 || f.shape.position.y<.052f)
                {
                    f.life=0; f.shape.gameObject.SetActive(false);
                }
            }
        }
    }
}