#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void ProveChoice(FarmWatch w,int id)
        {
            var s=w.State;s.farm.Stored=90;
            int BeforeAndAfter(bool take)
            {
                s.farm.Day=2+id%6; // same forecast on either side of the choice
                if(take){
                    w.OfferGifts();
                    Check(w.PickGift(id/6) && s.Rewards[id]==1,"card not granted "+id);
                }
                s.farm.Stored=90;
                if(id<6){
                    if(id==3)return Mathf.RoundToInt(w.FarmReach*100);
                    int start=s.Score;
                    int n=id==2?3:1;w.DayYield=0;
                    for(int k=0;k<n;k++){
                        for(int i=0;i<2;i++){
                            var f=s.farm.rows[i];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);f.Growth(10,6);
                        }
                        w.WorkBeds(0,TaskId.Reap);
                    }
                    if(id==1)return (int)s.farm.rows[0].Phase;
                    if(id==5)return s.Score-start;
                    return w.DayYield;
                }
                if(id==6)return s.Damage;
                if(id>=12 && id<17){
                    s.wall[0]=s.wall[2]=s.trap[0]=0;
                    w.BuildAt(0,id==13);
                    if(id==13)return s.trap[0];
                    if(id==14)return s.wall[2];
                    if(id==15){s.wall[0]=3;w.Repair();return s.wall[0];}
                    if(id==16)return s.Food;
                    return s.wall[0];
                }
                s.Tick(s.Remaining);w.InputAndTime(.01f,null,false);
                var a=w.Spawn();a.transform.position=w.transform.position+w.transform.forward*1.65f;
                int result;
                if(id==7){
                    w.Dodge(Vector3.right);result=w.CounterReady?1:0;
                }else if(id==8){
                    w.CombatPose(.02f,false,true);
                    w.ReceiveBlow(a,25);result=a.maxHp-a.hp;
                }else if(id==9){
                    var b=w.Spawn();b.transform.position=a.transform.position+Vector3.right;
                    w.Impact(a,3,true);result=b.maxHp-b.hp;
                }else if(id==17){
                    s.wall[0]=40;w.HitHome(0,12,a);result=a.maxHp-a.hp;
                }else{
                    s.TakeHit(id==10?83:14,false);result=s.Health;
                }
                s.TakeHit(500,true);w.InputAndTime(.01f,null,false);
                return result;
            }
            int from=BeforeAndAfter(false),to=BeforeAndAfter(true);
            Check(to>from,"no change "+id+" "+from+" -> "+to);
            Debug.Log($"gift {id}: {from} -> {to}");
        }
        public static void Offer(FarmWatch w)
        {
            var s=w.State;s.Tick(108);w.InputAndTime(.01f,null,false);
            s.Tick(38);w.InputAndTime(.01f,null,false);
            Check(w.Gifts && Time.timeScale==0 && s.Day==2,"morning");
            for(int i=0;i<3;i++)Check(w.GiftId(i)==6*i && w.GiftLabel(i).Length>3,"three branches");
        }
        public static void RepeatAndGrant(FarmWatch w)
        {
            Check(w.Gifts && w.PickGift(2) && !w.Gifts && !w.PickGift(1),"one choice");
            int food=w.State.Food;
            w.State.farm.Day+=6;
            w.OfferGifts();
            Check(w.GiftLabel(2).Contains("4") && w.PickGift(2) && w.State.Food==food+4 && w.State.Rewards[12]==1,"repeat");
        }
        public static void BranchTable()
        {
            var lines=File.ReadAllLines("Evidence/rewards.csv");
            Check(lines.Length==1+3*6,"three six-night runs");
            int[] crop=new int[3],won=new int[3];
            for(int branch=0;branch<3;branch++)for(int night=0;night<6;night++){
                var row=lines[1+branch*6+night].Split(',');
                Check(int.Parse(row[0])==branch && int.Parse(row[1])==night+1 && int.Parse(row[4])==night+1,"wrong policy");
                crop[branch]+=int.Parse(row[2]);won[branch]+=int.Parse(row[3]);
                Check(int.Parse(row[9])==branch*6+night,"missing or wrong gift");
                Check(row[5]=="0","errors");
            }
            for(int i=0;i<3;i++){
                bool both=true;
                for(int j=0;j<3;j++)if(i!=j && (crop[i]<=crop[j] || won[i]<=won[j]))both=false;
                Check(!both && crop[i]>0,"dominant reward branch "+i);
            }
        }
    }
}
#endif
