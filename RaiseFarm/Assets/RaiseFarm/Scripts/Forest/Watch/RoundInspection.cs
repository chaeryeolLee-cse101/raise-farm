#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static void RequireRound(bool ok,string where)
        {
            if(!ok)throw new InvalidOperationException("Round / "+where);
        }
        internal static string Manifest(NightPlan n)=>n.special+"|"+string.Join(",",n.roster.Select(m=>
            m.role.title+"@"+m.side+"/"+m.at+"/"+m.hp+(m.boss?"!":"")));
        public void CheckVisitors()
        {
            var s=State;
            var r=CaptureFarm();r.day=7;r.survived=6;
            s.Restore(r);s.BeginNight();BeginRaid();
            var guide=SpawnVisitor(0,new WaveMember(s.Craft.attackers[3],1,0,0,61,false,false));
            var wolf=SpawnVisitor(1,new WaveMember(s.Craft.attackers[0],1,0,0,39,false,false));
            wolf.transform.position=guide.transform.position+Vector3.right;
            DirectVisitor(wolf,.05f);
            RequireRound(wolf.pace>wolf.basePace && wolf.called,"pack speed");
            Hurt(guide,guide.hp);DirectVisitor(wolf,.05f);
            RequireRound(!wolf.called && wolf.pace==wolf.basePace,"howler defeated");
            wolf.delay=0;wolf.stepOrigin=wolf.transform.position;
            for(int i=0;i<202;i++)DirectVisitor(wolf,.05f);
            RequireRound(Rescues==1 && paths.Next(wolf.cell)>=0,"stuck relocation");
            s.Tick(91);DirectVisitor(wolf,.05f);
            RequireRound(Rush && wolf.rushing && wolf.pace>=data.rounds.rushPace,"charge");
            EndRaid();
            r.day=16;r.age=r.seed=1;r.survived=15;
            while(new NightPlan(data,r.farmSeed,r.day).special!=SpecialNight.Rain)r.farmSeed++;
            r.beds[1].phase=Phase.Ripe;s.Restore(r);SetEra();PrepareTestWeapon(2);s.Goods.Select(2);
            float normal=TorchReach;s.BeginNight();BeginRaid();
            RequireRound(s.Weather==FieldWeather.Drizzle && TorchReach<normal && TorchReach>0,"rain vs old torch");
            var fire=SpawnVisitor(0,new WaveMember(s.Craft.attackers[3],2,0,0,85,false,false));
            fire.transform.position=J.beds[1].transform.position+Vector3.right*.5f;
            var face=Vector3.zero;
            RequireRound(VisitField(fire,ref face,.04f) && !fire.trampled && fire.plot==1,"ripe selection");
            for(int i=0;i<60 && !fire.trampled;i++)VisitField(fire,ref face,.05f);
            RequireRound(Fires==1 && s.farm.rows[1].Phase==Phase.Ground,"fire");
            EndRaid();r.day=13;r.survived=12;
            while(new NightPlan(data,r.farmSeed,r.day).special!=SpecialNight.Hungry)r.farmSeed++;
            r.beds[1].phase=Phase.Seeds;s.Restore(r);s.BeginNight();BeginRaid();
            RequireRound(NextAttack=="" && Spawned==0,"dusk before first signal");
            RoundArrival();RequireRound(NextAttack.Contains("3초") && Spawned==0,"direction three seconds ahead");
            var thief=SpawnVisitor(0,new WaveMember(s.Craft.attackers[0],1,0,0,63,false,false));
            thief.transform.position=J.beds[1].transform.position;
            RequireRound(VisitField(thief,ref face,.04f) && thief.plot==1 && thief.fire>0,"hungry diversion");
            EndRaid();r.day=18;r.survived=17;s.Restore(r);s.BeginNight();BeginRaid();
            var boss=NewFoe(s.Wave-1);
            RequireRound(Leader==boss && boss.leader && boss.hp==s.Tonight.roster.Last().hp &&
                Mathf.Abs(boss.transform.localScale.x-data.rounds.bossSize)<.001f,"chief size");
            EndRaid();
        }
        public void CheckRoundCalendar()
        {
            var p=data.rounds;
            RequireRound(State.Round && p.days==9 && p.TotalDays==18 && p.limit==12 && p.stuckSeconds==10,"plan");
            RequireRound(data.crops.Select(c=>c.seconds).SequenceEqual(new float[]{20,22,24,26,28}),"growth");
            var seen=new HashSet<SpecialNight>();
            var openings=new HashSet<string>();
            for(int seed=1;seed<=100;seed++){
                string previous=null;
                for(int day=1;day<=18;day++){
                    var n=new NightPlan(data,seed,day);
                    int d=(day-1)%9+1,age=(day-1)/9;
                    string signature=Manifest(n);
                    RequireRound(signature==Manifest(new NightPlan(data,seed,day)) && previous!=signature,"repeat "+day);
                    previous=signature;
                    if(day==1)openings.Add(signature);
                    bool special=d==4 || d==7;
                    RequireRound((n.special!=SpecialNight.None)==special,"forecast "+day);
                    if(special)seen.Add(n.special);
                    int amount=new[]{3,4,5,6,6,7,8,10,9}[d-1]+(n.special==SpecialNight.RedMoon?p.extraRaiders:0);
                    RequireRound(n.roster.Length==amount && n.roster.Length<=p.limit &&
                        n.roster.Select(v=>v.group).Distinct().Count() is 2 or 3,"size");
                    RequireRound(n.roster.Last().boss==(d==9) && n.Preview==(d==8),"leader and scout");
                    if(d==9)RequireRound(n.roster.Last().hp==Mathf.RoundToInt(n.roster.Last().role.life*1.4f*3),"chief life");
                    if(age==1 && d==2)RequireRound(n.roster.Any(v=>v.role.era==0) && n.roster.Any(v=>v.role.era==1),"mixed");
                    if(n.special==SpecialNight.OneGate)RequireRound(n.roster.All(m=>m.side==n.lanes[0]),"one lane");
                    if(d==6)RequireRound(n.roster.GroupBy(a=>a.at).Any(g=>g.Select(m=>m.side).Distinct().Count()>=2),"pincer");
                    if(d==8)RequireRound(n.roster.Where(m=>!m.scout).Select(m=>m.role.line).Distinct().Count()==4*(age+1),"all roles");
                    for(int j=0;j<4;j++){
                        int first=new[]{1,3,5,7}[j];
                        if(d>first)continue;
                        bool appears=n.roster.Any(m=>m.role.line==data.inventions[age].attackers[j].line);
                        RequireRound(appears==(d==first),"introduction "+day+" "+j);
                    }
                }
            }
            RequireRound(seen.Count==5 && openings.Count>3,"random farms");
            var s=State;
            int start=0;
            for(int day=1;day<=18;day++){
                RequireRound(s.Day==day && !s.AtGate,"day "+day);
                s.BeginNight();s.TakeHit(9,true);s.TakeHit(15,false);
                s.Tick(100);s.Dawn();
                RequireRound(s.Dark && s.Due && !s.ClearedNight,"time cannot win");
                s.Route();
                for(int i=1;i<s.Wave;i++)s.Defeat();
                s.Dawn();start++;
                RequireRound(s.Health==data.playerLife && s.Integrity==data.baseLife-9 && s.Survived==start,"damage");
                if(day==18){
                    RequireRound(s.Finished && !s.Mend() && s.Missing==9 && !s.Advance(),"no purchases after final night");
                    continue;
                }
                s.Credit(s.AgeIndex,s.MendingCost);
                int count=s.Food;RequireRound(s.Mend() && s.Food==count-s.MendingCost && s.Missing==0 && !s.Mend(),"repairs");
                if(day==9){
                    s.Tick(190);s.BeginNight();RequireRound(!s.Dark && s.CanAdvance && s.Advance() && s.AgeIndex==1,"gate");
                }else RequireRound(!s.Advance(),"skip");
            }
            RequireRound(s.Finished && s.Survived==18 && s.AgeIndex==1,"cap");
        }
        public void CheckRoundDuel()
        {
            var rules=data.rounds;
            var b=data.inventions[1];
            var g=new Workshop(data);
            g.Add(0,b.kit[0].olderCost);g.Add(1,b.kit[0].cropCost);
            RequireRound(g.Finish(g.Quote(3),1),"bronze order");
            int n=0;
            foreach(var trait in new[]{WeaponTrait.Weight,WeaponTrait.Swift}){
                var a=new Workshop(data);
                for(int x=0;x<5;x++){
                    var order=a.Quote(0,a.NeedsTrait(0)?trait:WeaponTrait.Plain);
                    a.Add(0,order.cost);RequireRound(a.Finish(order,1),"axe temper");
                }
                for(int day=10;day<=18;day++){
                    int d=day-10;
                    for(int i=0;i<=b.attackers.Length;i++){
                        bool boss=i==b.attackers.Length;
                        if(boss && day!=18 || !boss && d+1<rules.introductions[i])continue;
                        var e=b.attackers[boss?rules.bossIndex[1]:i];
                        int hp=Mathf.RoundToInt(e.life*rules.vitality[d]*(boss?rules.bossLife:1));
                        float TimeToWin(Workshop box,int id){
                            int damage=DuelRules.Wound(box.Tool(id),e,false,false,true,box.Power(id),false);
                            int hits=(hp+damage-1)/damage;
                            return (hits-1+WeaponMotion.Contact)*box.Interval(id);
                        }
                        RequireRound(TimeToWin(g,3)<TimeToWin(a,0),day+" "+trait+" "+e.title);
                        n++;
                    }
                }
            }
            RequireRound(n==50,"all bronze matchups");
        }
        public void CheckRoundStorage()
        {
            var s=State;
            string path=FarmArchive.SlotPath(data);
            RequireRound(!string.IsNullOrEmpty(FarmArchive.Session) && path.StartsWith(Path.GetFullPath(FarmArchive.Session)),"isolated");
            string[] probes={"main-half","main-flushed","main-published","backup-half","backup-flushed","backup-published"};
            foreach(string stage in probes){
                int previous=s.Food;s.Credit(0,1);
                try{
                    bool touched=false;
                    FarmArchive.WriteProbe=name=>{
                        if(name!=stage)return;
                        touched=true;throw new IOException("test interruption");
                    };
                    RequireRound(!SaveNow() && touched,"interrupt "+stage);
                }finally{FarmArchive.WriteProbe=null;}
                var slot=FarmArchive.Read(data,out _);
                RequireRound(slot!=null && slot.current.food==(stage=="main-half"?previous:previous+1),"torn write "+stage);
                RequireRound(SaveNow(),"replacement "+stage+" "+FarmArchive.LastError);
            }
            File.WriteAllText(path,"{broken");
            var recovered=FarmArchive.Read(data,out var hint);
            RequireRound(recovered?.current.food==s.Food && hint.Contains("백업"),"fallback");
            RequireRound(SaveNow(),"restore durable mirror");
        }
        public string RoundDusk(bool reload)
        {
            if(reload)ContinueFarm();
            var s=State;
            if(!reload){
                s.Credit(0,4);s.Tick(data.daySeconds);
                InputAndTime(.05f,FarmPilot.Keys,false);
                RequireRound(s.Dark && duskRecord!=null,"dusk snapshot");
            }
            var fingerprint=Manifest(s.Tonight)+" / "+s.Food+" / "+s.Integrity+" / "+s.FarmSeed;
            RequireRound(s.Dark && s.Day==1 && s.Kills==0 && Spawned==0 && s.Remaining>data.nightSeconds-.1f,"night restart");
            if(!reload){
                s.Spend(3);s.TakeHit(29,true);s.Tick(45);s.Defeat();
                // No quit callback: reload the scene while a fight is unfinished.
            }
            return fingerprint;
        }
        public void NightQuitAndLoss(int stage)
        {
            string path=FarmArchive.SlotPath(data);
            RequireRound(!string.IsNullOrEmpty(FarmArchive.Session) && path.StartsWith(Path.GetFullPath(FarmArchive.Session)),"isolated");
            if(stage==0){
                Best=7;Options.sensitivity=.89f;State.Credit(0,80);PrepareTestWeapon(1);Grant(11,true);
                State.Tick(200);InputAndTime(.05f,FarmPilot.Keys,false);
                State.Spend(9);State.TakeHit(54,true);State.Tick(56);State.Defeat();
                OnApplicationQuit();
            }else if(stage==1){
                ContinueFarm();
                RequireRound(State.Dark && State.Integrity==100 && State.Kills==0 && State.Food==data.startFood+80 && State.Remaining==90,"quit");
                State.TakeHit(73,true);CheckDepot();
                RequireRound(DepotInDanger && warnedDepot,"warning");
                State.TakeHit(27,true);InputAndTime(.02f,FarmPilot.Keys,false);
                RequireRound(EndScreen && Collapse.Contains("저장고") && !HasContinue && !SaveNow(),"permadeath");
                RequireRound(FarmArchive.Read(data,out _)==null && File.ReadAllText(path)==File.ReadAllText(path+".bak"),"seal both");
                File.WriteAllText(path,"{corrupt");
                RequireRound(FarmArchive.Read(data,out _)==null,"no backup resurrection");
            }else if(stage==2){
                RequireRound(!HasContinue && Best==7 && HasMedal(11) && Math.Abs(Options.sensitivity-.89f)<.001,"retained profile");
                NewFarm();
                RequireRound(State.Survived==0 && State.Day==1 && State.Health==100 && State.Food==data.startFood &&
                    !State.Goods.Owns(1) && State.Goods.Grade(0)==0 && State.Rewards.All(k=>k==0),"fresh");
                State.Tick(200);InputAndTime(.05f,FarmPilot.Keys,false);
                State.TakeHit(150,false);InputAndTime(.02f,FarmPilot.Keys,false);
                RequireRound(EndScreen && Collapse.Contains("체력") && FarmArchive.Read(data,out _)==null,"player death");
            }
        }
        public void CheckThreeDawns()
        {
            var s=State;
            for(int day=1;day<=18;day++){
                s.BeginNight();BeginRaid();
                for(int n=0;n<s.Wave;n++){var r=NewFoe(n);Hurt(r,r.hp);}
                RequireRound(Cleared && s.ClearedNight,"finish "+day);
                CloseRound();
                if(day==18)break;
                RequireRound(Gifts==(day%3==0),"gift cycle "+day);
                if(Gifts){
                    int id=GiftId(0);
                    RequireRound(!s.Has(id) && GiftId(1)!=id && GiftId(2)!=id,"unique gift");
                    RequireRound(PickGift(0) && s.Has(id),"gift choice");
                }
                if(day==9)RequireRound(AdvanceEra(),"bronze");
            }
            RequireRound(s.Finished && EndScreen && Best==18 && !HasContinue && !s.Advance(),"terminal");
            ContinueEndless();
            RequireRound(EndScreen && s.Day==18 && s.EndlessNight==0,"no act three");
        }
        public void CheckResearchAndRedMoon()
        {
            var s=State;s.Rewards[5]=1;
            RequireRound(Mathf.Abs(s.GrowthSeconds(0)-18)<.001f && Mathf.Abs(s.GrowthSeconds(1)-19.8f)<.001f,"seed science");
            var r=CaptureFarm();r.day=4;r.survived=3;
            do{r.farmSeed++;}while(new NightPlan(data,r.farmSeed,4).special!=SpecialNight.RedMoon);
            s.Restore(r);s.Gathered[0]=32;int before=s.Food;
            s.BeginNight();for(int i=0;i<s.Wave;i++)s.Route();s.Dawn();
            RequireRound(s.Bonus==16 && s.Food==before+16 && s.Gathered[0]==0,"moon bonus");
            Array.Fill(s.Rewards,1);before=s.Food;OfferGifts();
            RequireRound(!Gifts && s.Food==before+Mathf.RoundToInt(.15f*s.EstimatedHarvest),"all owned");
        }
    }
    public sealed partial class FarmPilot
    {
        // Begin at the tenth dawn with bare plots and *no* savings. Once the scene
        // has been set up, only virtual device input is allowed, including G and Q.
        public IEnumerator EmptyBronze(string folder)
        {
            Connect("Idle",516);ScenarioSeed=516;
            float fixedStep=Time.captureDeltaTime;
            int rendering=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;
            OnDemandRendering.renderFrameInterval=folder==null?30:1;
            var shot=folder==null?null:w.gameObject.AddComponent<RoundCamera>();
            void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text+" "+InspectDay());}
            try{
                w.NewFarm();
                var saved=w.CaptureFarm();
                saved.day=10;saved.survived=9;saved.goods.bins[0]=saved.food=0;
                for(int i=0;i<saved.beds.Length;i++)saved.beds[i]=new BedRecord();
                s.Restore(saved);
                for(int i=0;i<s.farm.Land;i++)w.RefreshCrop(i);
                var box=s.Goods;
                var plan=box.Quote(3);
                Check(s.AtGate && s.Food==0 && s.farm.Harvested==0 && s.farm.Land==3 && !box.Owns(3),"zero carryover");
                int seedSwaps=0;bool gates=false,cash=false,made=false;
                command=()=>{
                    if(s.AtGate){gates=true;Press(Key.G);return;}
                    if(w.Presenting){Press(w.Summary?Key.Enter:Key.Space);return;}
                    if(w.AtBench){
                        if(w.Bench==FarmWatch.BenchMode.Menu)Press(Key.Enter);
                        if(w.Hammering)left=Frames%18==0;
                        return;
                    }
                    if(j.Player.Guided || j.Reaching || j.axe.Busy || box.Owns(3))return;
                    if(box.Affordable(plan)){
                        cash=true;
                        if(w.FacingBench)Press(Key.E);
                        else Aim(transform.position.z>-3.61f && transform.position.x<-.97f?new Vector3(-.62f,1,-4.53f):w.BenchTop,.96f);
                        return;
                    }
                    int planted=box.Amount(0);
                    for(int i=0;i<s.farm.Land;i++)
                        if(s.cultivar[i]==0 && s.farm.rows[i].Phase>=Phase.Seeds)planted+=w.data.crops[0].goods;
                    int seed=planted<plan.olderCost?0:1;
                    if(s.Seeds!=seed){Press(Key.Q);seedSwaps++;return;}
                    Farm();
                };
                for(int i=0;i<4800 && !s.Dark;i++){
                    yield return null;
                    if(folder!=null && Frames%300==0)File.AppendAllText(folder+"/zero.txt",InspectDay()+"\n");
                    if(!made && w.Bench==FarmWatch.BenchMode.Menu && shot)shot.Queue(w,folder+"/ready");
                    if(!made && w.Bench==FarmWatch.BenchMode.Inspect){
                        made=true;
                        if(shot){for(int n=0;n<8;n++)yield return null;shot.Queue(w,folder+"/bronze");}
                    }
                    if(box.Owns(3) && !w.AtBench)break;
                }
                Check(gates && s.Day==10 && !s.Dark && seedSwaps>=2 && cash && made,"craft during first day");
                Check(s.AgeIndex==1 && box.Grade(3)==0 && box.Owns(0) && box.Selected==3 && w.Armed && w.Blows==3,"pike ready");
                Check(s.Gathered[0]>=plan.olderCost && s.Gathered[1]>=plan.cost &&
                    s.farm.Harvested==box.Total+plan.olderCost+plan.cost,"paid from todays crops");
                if(folder!=null){
                    File.AppendAllText(folder+"/zero.txt",$"millet {s.Gathered[0]} beans {s.Gathered[1]} left {s.Remaining:F2}s\n"+InspectDay());
                    Check(shot.Error==null,shot.Error);
                }
            }finally{
                command=null;Disconnect();Time.captureDeltaTime=fixedStep;OnDemandRendering.renderFrameInterval=rendering;
            }
        }
    }

}
#endif
