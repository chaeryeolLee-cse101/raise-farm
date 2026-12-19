#if UNITY_EDITOR
using System;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static void RequireMotion(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException(detail);
        }

        public void CheckGripPaths()
        {
            int count=0;
            foreach(var era in data.inventions)foreach(var gear in era.kit){
                var kind=gear.kind;
                if(!WeaponMotion.Driven(kind))continue;
                count++;
                var first=WeaponMotion.Sample(kind,0,true);
                var prev=first;
                float speed=0,when=0;
                for(int i=1;i<=120;i++){
                    float t=i/120f;
                    var pose=WeaponMotion.Sample(kind,t,true);
                    float step=Vector3.Distance(pose.position,prev.position);
                    RequireMotion(step<.031f && Quaternion.Angle(pose.rotation,prev.rotation)<7,kind+" discontinuity "+t);
                    if(step>speed){speed=step;when=t;}
                    prev=pose;
                }
                RequireMotion(Vector3.Distance(first.position,prev.position)<.0001f &&
                    Quaternion.Angle(first.rotation,prev.rotation)<.1f,kind+" recovery");
                RequireMotion(when>.25f && when<.62f,kind+" peak speed "+when);
            }
            RequireMotion(count==9,"arsenal coverage");
        }

        public void CheckReplayArchive()
        {
            NewFarm();
            RequireMotion(SaveNow(),"isolated save");
            var scope=FarmArchive.Session;
            try{
                FarmArchive.Session="Temp/Unexpected-"+Guid.NewGuid().ToString("N");
                RequireMotion(!SaveNow() && FarmArchive.Read(data,out _)==null,"save callback escaped its session");
            }finally{FarmArchive.Session=scope;}
        }

        public void CheckWeaponContact(int hz)
        {
            NewFarm();State.BeginNight();Mode=2;BeginRaid();
            var target=NewFoe(0);
            J.Player.Body.enabled=false;
            try{
                transform.position=new Vector3(-1.8f,0,-1.61f);
                float dt=1f/hz;
                foreach(int trial in new[]{0,1,2,3}){
                    bool axe=trial==0,cast=trial==2,evade=trial==3;
                    ResetArsenal();StrikeReset();SelectArm(axe?0:1);shotAt=0;
                    target.Wake(500,0,0,transform.position+Vector3.right*(cast?3.87f:1.36f));
                    Eye.rotation=Quaternion.LookRotation(target.Aim-Eye.position);
                    Physics.SyncTransforms();
                    bool released=false;
                    int hits=0;
                    for(int i=0;i<hz*2;i++){
                        if(evade && i==2){
                            // Turning towards an enemy outside jab range mid-thrust
                            // must not silently turn the jab into a ranged hit.
                            target.transform.position+=Vector3.right*3;
                            Eye.rotation=Quaternion.LookRotation(target.Aim-Eye.position);
                        }
                        int before=target.hp;
                        FlySpear(dt,false);
                        Wield(dt,i==0,false);
                        if(cast && SpearLanded && !released){
                            released=true;
                            RequireMotion(thrown && !Shooting && EmptySpearHand && InFlight,"ownership at release");
                            RequireMotion(Vector3.Distance(thrown.position,weapon.position)<.0001f &&
                                Quaternion.Angle(thrown.rotation,weapon.rotation)<.1f,"discontinuous release");
                        }
                        if(target.hp!=before){
                            hits++;
                            RequireMotion(cast?released && elapsed>=travel:connected,"early damage");
                        }
                    }
                    RequireMotion(hits==(evade?0:1) && released==cast && SpearLanded==cast,"trial "+trial+" at "+hz+" Hz / hits "+hits);
                    if(cast){
                        RequireMotion(!InFlight && Vector3.Distance(thrown.position+thrown.up*tipLength,groundTip)<.001f &&
                            groundTip.y<target.Aim.y-.15f,"spear suspended at target");
                        Wield(dt,false,true);
                        RequireMotion(!Blocking,"empty hand guard");
                    }
                }
            }finally{ResetArsenal();J.Player.Body.enabled=true;}
        }
    }
}
#endif
