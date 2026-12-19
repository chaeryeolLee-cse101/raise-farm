using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed class Raider:MonoBehaviour
    {
        public Transform body,head;
        public Transform[] legs,forelegs;
        public GameObject warning;
        public RaiderKind kind;
        internal int hp,maxHp,cell;
        internal float pace,hit,wind,delay,stagger,stride,down;
        internal bool aimingAtPlayer;
        internal int flank,carry;
        internal float flankTime,open,engaged;
        internal bool retreat;
        internal readonly System.Collections.Generic.Stack<int> route=new();
        public bool Machine=>Flying || kind==RaiderKind.Walker;
        public bool Ranged=>Machine || kind==RaiderKind.Gunner;
        public bool Shielded=>(kind==RaiderKind.Knight || kind==RaiderKind.Soldier) && open<=0;
        public Vector3 Weak=>Aim+Vector3.up*(Flying?.275f:.34f);
        public bool Dead=>hp<=0;
        public float Fraction=>hp/(float)maxHp;
        public bool Beast=>kind==RaiderKind.Wolf || kind==RaiderKind.Boar;
        public bool Flying=>kind==RaiderKind.Drone;
        public Vector3 Aim=>transform.position+Vector3.up*(Flying?1.61f:Beast?.54f:1.07f);
        internal void Wake(int health,float speed,int route,Vector3 pos)
        {
            hp=maxHp=health;cell=route;pace=speed;wind=stagger=hit=down=0;delay=.42f;
            transform.position=pos;transform.localScale=Vector3.one;
            carry=0;retreat=false;flank=Beast?(route%2==0?-1:1):0;flankTime=open=0;engaged=-1;
            this.route.Clear();this.route.Push(cell);
            gameObject.SetActive(true);warning.SetActive(false);
            Animate(0,false);
        }
        internal void Animate(float dt,bool moving)
        {
            if(Dead){
                down+=dt;
                body.localRotation=Quaternion.Euler(0,0,SmoothStep(0,78,down*3));
                transform.localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.32f,.72f,down)));
                if(down>=.72f)gameObject.SetActive(false);
                return;
            }
            delay-=dt;stagger-=dt;open-=dt;hit=MoveTowards(hit,0,dt*4);
            if(moving)stride+=dt*pace*(Beast?6.9f:5.3f);
            float step=moving?Sin(stride):0;
            float lunge=wind>0?SmoothStep(0,1,1-wind/.61f):0;
            float sway=Sin(Time.time*3+cell*.1f);
            var pos=new Vector3(0,Flying?1.58f+.12f*sway:Abs(step)*.055f+.005f*sway, -.14f*hit-.09f*lunge);
            body.localPosition=pos;
            body.localRotation=Quaternion.Euler(-16*hit-10*lunge,3*step,6*hit);
            head.localRotation=Quaternion.Euler(7*step-15*lunge,6*sway,0);
            for(int i=0;i<legs.Length;i++)
            {
                float beat=((i==0||i==3)?1:-1)*step;
                legs[i].localRotation=Quaternion.Euler(beat*(Beast?29:24),0,0);
                if(i<forelegs.Length)
                    forelegs[i].localRotation=Quaternion.Euler(-18*Max(0,beat),0,0);
            }
            if(!Beast && !Flying){
                body.Find("Strike").localRotation=Quaternion.Euler(-39-105*lunge-26*step,0,-10);
                body.Find("Guard").localRotation=Quaternion.Euler(-33+23*step,0,16);
            }
            warning.SetActive(wind>0);
        }
    }
}
