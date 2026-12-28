#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        // Loaded through the test assembly in an isolated play-mode scene and save folder.
        public void CheckInvention(int era)
        {
            void Check(bool ok,string note){if(!ok)throw new InvalidOperationException("Era "+era+" / "+note);}
            NewFarm();
            var r=CaptureFarm();r.age=r.seed=era;r.day=3;r.harvested=40;r.land=9;r.food=r.goods.bins[0]=64;r.points=0;
            if(era<2){r.day=era*data.rounds.days+3;r.survived=r.day-1;}
            foreach(var b in r.beds){b.kind=era;b.phase=Phase.Ground;b.remaining=0;}
            var s=State;
            s.Restore(r);J.RestoreClearing(r);SetEra();
            var a=s.Craft;
            for(int slotId=0;slotId<3;slotId++)PrepareTestWeapon(era*Workshop.Slots+slotId);
            Check(data.ages.Length==5 && data.crops.Length==5 && data.inventions.Length==5 && data.nightSeconds==90 && data.daySeconds==150 && data.rounds.TotalDays==18,"calendar");
            Check(data.crops[era].name==new[]{"조","콩","밀","벼","수수"}[era],"seed");
            Check(data.crops.Select(x=>x.plant).Distinct().Count()==5 && data.ages.Select(x=>x.toolMesh).Distinct().Count()==5,"models");
            Check(a.kit.All(g=>g.shape && g.range>0 && g.period>0) && a.kit.Length==3 && a.kit.Select(g=>g.kind).Distinct().Count()==3,"arms");
            Check(a.structures.Length==2 && a.attackers.Length==(s.Round?4:3) && a.attackers.All(f=>f.era<=era && (int)f.body<=5),"threats");
            Check(data.inventions.Select(e=>e.work).Distinct().Count()==5 && data.inventions.Select(e=>e.harvest).Distinct().Count()==5,"unique strokes");
            foreach(var other in data.inventions){
                if(a==other)continue;
                foreach(bool reap in new[]{false,true}){
                    float path=0;
                    for(int i=0;i<=12;i++){
                        var from=SampleStroke(reap?a.harvest:a.work,i/12f);
                        var to=SampleStroke(reap?other.harvest:other.work,i/12f);
                        path+=Vector3.Distance(from.position,to.position)+Quaternion.Angle(from.rotation,to.rotation)/180f;
                    }
                    Check(path>1,"stroke overlap");
                }
            }
            var roles=new System.Collections.Generic.HashSet<RaidRole>();
            for(int day=1;day<=35;day++){
                for(int j=0;j<a.Count(day,false,false);j++){
                    var normal=a.Enemy(j,day,false,false);
                    Check(normal.era<=era && (int)normal.body<=5,"advance leak");
                    roles.Add(normal.line);
                }
                if(era==4){
                    Check(a.finalAssault.Length==9,"final length");
                    for(int j=0;j<a.Count(day,true,false);j++)Check(a.Enemy(j,day,true,false).era<=era,"future unit");
                }else Check(a.Enemy(a.wave.Length,day,false,true).era==era+1,"scout");
            }
            Check(roles.Count==3 && !s.ForecastRaid && !s.CanAdvance,"normal night");
            if(s.Round){
                for(int local=1;local<=9;local++)
                    foreach(var member in new NightPlan(data,s.FarmSeed,9*era+local).roster)
                        if(member.role.era==era)roles.Add(member.role.line);
                Check(roles.Count==4,"four enemies during current era");
            }
            Check(WorkBeds(1,TaskId.Dig)==new[]{1,1,3,3,9}[era],"dig width");
            for(int i=0;i<9;i++)if(s.farm.rows[i].Phase==Phase.Ground)s.farm.rows[i].Dig();
            Check(WorkBeds(1,TaskId.Sow)==new[]{1,1,3,3,9}[era],"sow width");
            var stage=era>=3?Phase.Wet:era==0?Phase.Seeds:Phase.Buried;
            Check(s.farm.rows[1].Phase==stage && paddies[1].gameObject.activeSelf==(era==3),"irrigation");
            Check(WorkBeds(1,TaskId.Dig)==0 && s.farm.rows[1].Phase==stage,"protect planted");
            if(era>0){s.ChangeSeed();Check(s.cultivar[1]==era && s.Seeds==0,"preserve planted crop");}
            for(int i=0;i<3;i++)s.farm.rows[i].Restore(new BedRecord{phase=Phase.Ripe},Time.timeAsDouble,6);
            Check(WorkBeds(1,TaskId.Reap)==(era==0?1:3),"harvest width");
            Check(s.Round?s.Total==40+data.crops[era].goods*(era==0?1:3) && s.Total==s.Score:s.Score==data.crops[era].points*(era==0?1:3),"harvest record");
            Check(Unlocks.Contains(a.kit[2].label) && Unlocks.Contains(a.sites[0]) && Unlocks.Contains(a.tactic),"summary");
            int side=era==1?(s.Day+RaidSeed)%4:0;
            Check(BuildAt(side,false) && BuildAt(side,true),"build");
            Check(walls[side].GetComponent<MeshFilter>().sharedMesh==a.structures[0] && stakes[side].GetComponent<MeshFilter>().sharedMesh==a.structures[1],"render sites");
            if(era==3)Check(LoadTower(side) && s.bolts[side]==1,"stock");
            if(era==4){
                SelectArm(2);Detonate();Check(s.buried && s.fertilizerSpent==1,"plant charge");
            }
            var record=CaptureFarm();
            Check(FarmArchive.Write(new FarmSlot{current=record,dawn=record},data),"write save");
            var slot=FarmArchive.Read(data,out var issue);Check(slot!=null && string.IsNullOrEmpty(issue),"load save");
            var saved=slot.current;
            Check(saved.age==era && saved.bolts[side]==s.bolts[side] && saved.buried==s.buried && saved.cacheSpot==s.cacheSpot && saved.points==s.Score,"restore equipment");
            saved.points=era==4?10000:s.Age.target;
            if(s.Round){saved.day=era*9+8;saved.survived=saved.day-1;}
            s.Restore(saved);
            Check(!s.Advance() && s.ForecastRaid==(era<4),"cannot skip");
            s.BeginNight();Mode=2;BeginRaid();
            Check(!BuildAt(1,false) && !LoadTower(side),"no building at night");
            Raider Sample(int i){
                if(!s.Round)return NewFoe(i);
                var role=a.attackers[i];
                return SpawnVisitor(i,new WaveMember(role,(side+i)%4,0,0,role.life,false,false));
            }
            var first=Sample(0);
            var second=Sample(1);
            int W(int k,int f,bool heavy=false)=>DuelRules.Wound(a.kit[k],a.attackers[f],heavy,false,false,s.Goods.Power(era*Workshop.Slots+k),false);
            switch(era){
                case 0:
                    Check(W(0,0)>W(0,1) && W(1,1)>W(1,0) && W(0,2)<=1,"animal weapons");
                    Check(Intercept(first,0,1,.1f) && first.Dead && PitFalls==1,"pit");
                    Check(Intercept(second,0,1,.1f) && second.retreat,"hearth");
                    break;
                case 1:
                    Check(W(0,0)>W(0,1) && W(1,1)>W(1,0),"bronze counters");
                    Check(Alerts==1,"bell");
                    int before=s.wall[side];HitHome(side,12,first);
                    Check(s.Integrity==100 && s.wall[side]==before-12,"palisade");
                    int food=s.Food;Plunder(first);Check(s.Food==food-6,"stolen");
                    Hurt(first,999);Check(s.Food==food,"recaptured");
                    SelectArm(2);second.transform.position=transform.position+transform.forward;
                    Wield(.03f,false,true);ReceiveBlow(second,18);
                    Check(Parries==1 && s.Health==100,"parry");break;
                case 2:
                    Check(W(0,0)==0 && W(1,1)>W(0,1) && W(2,2)>W(1,2),"armor");
                    StrikeFoe(first,a.kit[2],true,false);
                    Check(Breaks==1 && first.open>0,"charge");
                    Check(s.wall[0]>=100 && stakes[0].activeSelf,"gate and deck");
                    break;
                case 3:
                    Check(W(1,0)>=first.hp && W(0,0)<=2 && W(2,2)>W(2,1),"bolt");
                    first.transform.position=depot.position+Vector3.forward*3;
                    var pos=first.transform.position;var dir=Vector3.back;bool steered=false;
                    SpecialRoute(first,ref dir,.05f,3,6,ref steered);
                    Check(steered && Diverted==1 && first.transform.position!=pos && first.transform.position.z>=pos.z-.01f,"moat");
                    first.transform.position=walls[0].transform.position+Vector3.forward*1.32f;
                    Operate(.2f);
                    Check(TowerShots==1 && s.bolts[side]==0 && first.hp<first.maxHp,"ballista");
                    var ram=NewFoe(2);ResolveSwing(ram,side,10);
                    Check(s.wall[side]==0 && GateHits==1,"ram");
                    break;
                case 4:
                    Check(W(0,2)>W(0,0) && W(1,0)>=first.maxHp,"blade and gun");
                    RaidSeed=1;SelectArm(1);
                    Check(!Ignite() && !Primed && Misfires==1,"wet wick");
                    StartReload();SeasonInput(false,1.3f);SelectArm(0);
                    var progress=Loading;SeasonInput(false,1);Check(progress>1 && Loading==progress && !Primed,"pause reload");
                    SelectArm(1);SeasonInput(false,2.1f);Check(Primed && Ignite(),"finish reload");
                    int cover=BlockedShots;ResolveSwing(first,0,9);Check(BlockedShots==cover+1,"earth");
                    Side=0;first.transform.position=depot.position+Vector3.forward*3;
                    Cannon();Check(Shells==1 && ChargesLeft==2 && first.Dead,"cannon");
                    var attacker=NewFoe(2);var plot=J.beds[0].transform.position;
                    s.farm.rows[0].Clear();s.farm.rows[0].Dig();s.cacheSpot=plot;attacker.transform.position=plot;
                    SelectArm(2);Detonate();Check(Blasts==1 && !s.buried && attacker.Dead && s.farm.rows[0].Phase==Phase.Ground,"field damage");break;
            }
            if(era<4){
                var herald=NewFoe(s.Wave-1);Check(herald.role.era==era+1 && s.PreviewSeen && !s.Advance(),"scout before dawn");
                if(s.Round){
                    while(!s.ClearedNight)s.Defeat();
                    s.Dawn();Check(s.Tonight.roster.Last().boss && !s.Advance(),"preview alone does not unlock");
                    s.BeginNight();while(!s.ClearedNight)s.Defeat();
                    s.Dawn();
                    if(era==0)Check(s.Advance() && s.AgeIndex==1 && !s.PreviewSeen && s.Forge==0,"advance after leader");
                    else Check(s.Finished && !s.Advance() && s.AgeIndex==1,"eighteen-day gate");
                }else{
                    s.Dawn();Check(s.Advance() && s.AgeIndex==era+1 && !s.PreviewSeen && s.Forge==0,"advance after dawn");
                }
            }else{s.Dawn();Check(!s.Advance() && s.Final && !s.PreviewSeen,"stop at five");}
            EndRaid();
        }
    }
}
#endif
