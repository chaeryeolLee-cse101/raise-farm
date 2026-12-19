using UnityEngine;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly float[] shotClock=new float[4];
        public int TowerShots,Diverted;
        public bool LoadTower(int side)
        {
            if(side<0 || side>3 || State.Dark || State.AgeIndex!=3 || State.wall[side]<=0 ||
                State.bolts[side]>=4 || !State.Spend(1))return false;
            State.bolts[side]++;Emit(Chirp.Build);return true;
        }
        partial void SiegeEquipment(Raider r)
        {
            if(r.role.line==RaidRole.Ram)
                Detail(r.transform,Resources.Load<Mesh>("Five/SiegeRam"),"Battering ram",Vector3.zero);
        }
        partial void PrimeSites()
        {
            System.Array.Clear(shotClock,0,4);dampCheck=false;
        }
        partial void Operate(float dt)
        {
            if(State.AgeIndex!=3)return;
            for(int i=0;i<4;i++){
                if(State.wall[i]<=0 || State.bolts[i]<=0 || (shotClock[i]-=dt)>0)continue;
                var src=walls[i].transform.position+Vector3.up*1.62f;
                var closest=9.5f;Raider target=null;
                foreach(var e in pack){
                    if(!Live(e) || Bearing(e.transform.position-depot.position)!=i)continue;
                    var d=Vector3.Distance(e.Aim,src);
                    if(d<closest && ClearRay(src,e.Aim)){closest=d;target=e;}
                }
                if(!target)continue;
                shotClock[i]=2.54f;State.bolts[i]--;TowerShots++;
                incoming.SetPosition(0,src);incoming.SetPosition(1,target.Aim);
                incoming.enabled=true;incomingUntil=Time.time+.19f;
                Hurt(target,101);Emit(Chirp.Attack,volley);
            }
        }
        partial void SpecialRoute(Raider r,ref Vector3 look,float dt,float distance,float near,ref bool routed)
        {
            if(r.role.line==RaidRole.Rush && !Primed && near>r.role.reach && near<8){
                var at=r.transform.position;
                var path=transform.position-at;path.y=0;
                var step=Vector3.MoveTowards(at,at+path,dt*r.pace*1.61f);
                if(paths.Passable(at,step)){look=path;r.transform.position=step;r.cell=paths.Closest(step);routed=true;return;}
            }
            if(r.role.line is not (RaidRole.Cavalry or RaidRole.Ram) || distance>3.55f)return;
            var pos=r.transform.position;
            var dir=pos-depot.position;dir.y=0;
            var side=Bearing(dir);
            if(State.trap[side]<=0)return;
            routed=true;look=Vector3.zero;
            if(!r.rushed){Diverted++;r.rushed=true;}
            if(State.trap[(side+1)%4]>0 && State.trap[(side+3)%4]>0 && State.trap[(side+2)%4]>0)return;
            int sign=State.trap[(side+1)%4]==0 || State.trap[(side+3)%4]>0?1:-1;
            var steer=Vector3.Cross(Vector3.up,dir.normalized)*sign;
            var next=pos+steer*dt*r.pace;
            if(!paths.Passable(pos,next))return;
            look=steer;r.transform.position=next;r.cell=paths.Closest(next);
        }
    }
}
