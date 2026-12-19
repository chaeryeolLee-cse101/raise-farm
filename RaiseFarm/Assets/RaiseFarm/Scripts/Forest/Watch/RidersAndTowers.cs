using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        Vector3 footOfTower;
        int towerSide=-1;
        partial void SiegeEquipment(Raider r);
        partial void SiegeOrders(bool active,float dt);
        partial void SpecialRoute(Raider r,ref Vector3 look,float dt,float distance,float near,ref bool routed);
        partial void DressInvader(Raider r)
        {
            if(r.role.line is RaidRole.Rider or RaidRole.Cavalry){
                var m=Detail(r.transform,Resources.Load<Mesh>("Five/Mount"),"War horse",Vector3.zero);
                r.mount=m;r.hooves=new Transform[4];
                for(int i=0;i<4;i++)
                    r.hooves[i]=Detail(m,Resources.Load<Mesh>("Five/MountLeg"),"Hoof",new Vector3(i%2==0?-.16f:.16f,.803f,i<2?.302f:-.428f));
                r.transform.localScale=Vector3.one*.92f;
                Ride(r,0,false);
            }
            SiegeEquipment(r);
        }
        void Ride(Raider r,float dt,bool moving)
        {
            if(!r.mount)return;
            r.stridePhase+=dt*(moving?10.4f:0);
            r.body.localPosition+=Vector3.up*(.65f+(moving?.044f*Sin(r.stridePhase*2):0));
            for(int i=0;i<4;i++){
                r.hooves[i].localRotation=Quaternion.Euler(moving?32*Sin(r.stridePhase+(i==0 || i==3?0:PI)):0,0,0);
                if(i<r.legs.Length)r.legs[i].localRotation=Quaternion.Euler(-33,0,i==0?-24:24);
            }
        }
        partial void RouteInvader(Raider r,ref Vector3 look,float dt,float distance,float near,ref bool routed)
        {
            if(r.role.line==RaidRole.Rider && r.onField<1.22f && distance>3){
                var pos=r.transform.position;
                var side=Vector3.Cross(Vector3.up,(depot.position-pos).normalized);
                var next=pos+side*r.pace*dt;
                if(paths.Passable(pos,next)){
                    r.transform.position=next;r.cell=paths.Closest(next);
                    r.route.Push(r.cell);look=side;routed=true;return;
                }
            }
            SpecialRoute(r,ref look,dt,distance,near,ref routed);
        }
        partial void ApproachSites(bool active,float dt)
        {
            SiegeOrders(active,dt);
            if(State.AgeIndex!=2 || !active || !FarmInput.Pressed(Key.E))return;
            if(OnTower){LeaveTower();return;}
            for(int i=0;i<4;i++){
                if(State.trap[i]==0 || Flat(transform.position-stakes[i].transform.position)>2.3f)continue;
                var top=stakes[i].transform.position+Vector3.up*1.73f;
                if(Physics.CheckCapsule(top+Vector3.up*.46f,top+Vector3.up*1.44f,.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                    Notice("위에 장애물이 있어요. 다른 방향의 망루를 쓰세요.");return;
                }
                footOfTower=transform.position;towerSide=i;
                var deck=stakes[i].GetComponent<BoxCollider>();
                if(!deck)deck=stakes[i].AddComponent<BoxCollider>();
                deck.center=new(0,1.66f,0);deck.size=new(1.21f,.12f,1.14f);deck.enabled=true;
                J.Player.Body.enabled=false;transform.position=top;J.Player.Body.enabled=true;
                OnTower=true;Notice("망루   ·   사거리 증가   E 내려가기");
                return;
            }
        }
        partial void LeaveTower()
        {
            if(!OnTower)return;
            var deck=stakes[towerSide].GetComponent<BoxCollider>();
            if(deck)deck.enabled=false;
            if(transform.position.y>1.2f){
                J.Player.Body.enabled=false;transform.position=footOfTower;J.Player.Body.enabled=true;
            }
            towerSide=-1;OnTower=false;
        }
    }
}
