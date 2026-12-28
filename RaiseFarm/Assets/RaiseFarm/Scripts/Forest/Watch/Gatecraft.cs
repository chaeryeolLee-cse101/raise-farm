using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        partial void DressInvader(Raider r);
        void PrepareFoe(Raider r)=>DressInvader(r);
        partial void RouteInvader(Raider r,ref Vector3 look,float dt,float distance,float near,ref bool routed);
        bool ExtraBehaviour(Raider r,ref Vector3 face,float dt,float d,float dist){
            bool routed=false;
            RouteInvader(r,ref face,dt,d,dist,ref routed);
            return routed;
        }
        partial void ApproachSites(bool active,float dt);
        partial void LeaveTower();
        partial void Detonate();
        partial void PrimeSites();
        partial void Operate(float dt);
        partial void FireGun(ref bool ignition);
        void ResetSites()=>PrimeSites();
        void UpdateEmplacements(float dt)=>Operate(dt);
        void SiteInput(bool active,float dt)=>ApproachSites(active,dt);
        bool Ignite(){bool lit=false;FireGun(ref lit);return lit;}
        bool Sheltered(Raider r)
        {
            if(!ClearRay(r.Aim,Eye.position))return true;
            if(State.AgeIndex<2)return false;
            for(int side=0;side<4;side++){
                bool bank=State.Final && State.trap[side]>0;
                if(!bank && State.wall[side]<=0)continue;
                var point=(bank?stakes:walls)[side].transform.position;
                var ray=r.Aim-Eye.position;ray.y=0;
                var offset=point-Eye.position;offset.y=0;
                float t=Vector3.Dot(ray,offset)/Max(.001f,ray.sqrMagnitude);
                if(t>0 && t<1 && (offset-ray*t).magnitude<.98f)return true;
            }
            return false;
        }
        bool Intercept(Raider r,int side,float distance,float dt)
        {
            if(distance>2.24f || r.role.era>State.AgeIndex)return false;
            if(State.AgeIndex==0 && r.Beast){
                if(State.trap[side]>0){
                    State.trap[side]--;PitFalls++;
                    r.open=5;Hurt(r,r.leader?r.maxHp/5:r.maxHp);r.stagger=3.2f;Emit(Chirp.Build);
                    return true;
                }
                if(State.wall[side]>0 && !r.leader){
                    State.wall[side]=Max(0,State.wall[side]-10);HerdScared++;Repel(r);return true;
                }
            }
            return false;
        }
    }
}
