#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Replays run in the Editor only. Each run starts on the title screen with a new,
    // empty save directory. The controller may read the farm but can only send input.
    public sealed class RoundLab:MonoBehaviour
    {
        string root,prior;
        float fixedStep;
        int renderStep;
        FarmPilot actor;
        bool active;
        public string Status {get;private set;}
        public static int Seed(int i)=>516+1013*i;
        static string Quote(string t)=>"\""+t.Replace("\"","\"\"")+"\"";
        void Append(string file,string row)=>File.AppendAllText(Path.Combine(root,file+".csv"),row+"\n");
        public void Begin(string label,int first,int samples,int policyCount,int firstPolicy=0,bool detail=false)
        {
            root=Path.GetFullPath("Builds/RoundWork/lab_"+label);
            if(!Application.isPlaying || FarmPilot.Active || Directory.Exists(root) ||
                Path.GetFileName(root)!="lab_"+label || samples<1 || policyCount+firstPolicy>3)
                throw new InvalidOperationException("Invalid or reused experiment");
            Directory.CreateDirectory(root);
            DontDestroyOnLoad(gameObject);
            fixedStep=Time.captureDeltaTime;renderStep=OnDemandRendering.renderFrameInterval;prior=FarmArchive.Session;
            active=true;Status="starting";
            StartCoroutine(Run(first,samples,policyCount,firstPolicy,detail));
        }
        void OnDestroy()=>Release();
        void Release(){
            if(!active)return;
            if(actor)actor.Disconnect();
            Time.captureDeltaTime=fixedStep;
            OnDemandRendering.renderFrameInterval=renderStep;
            FarmArchive.Session=prior;
            active=false;
        }
        void UpdateStatus(string text){
            Status=text;File.WriteAllText(Path.Combine(root,"status.txt"),text);
        }
        IEnumerator Run(int first,int samples,int count,int firstPolicy,bool detail)
        {
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            int done=0;
            Append("runs","policy,seed,survived,lastDay,result,harvest,defeats,food,minutes,peakEnemies,orders,repairs,defences,pits,fieldLosses,arsons,unstuck,inputs,frames");
            Append("days","policy,seed,day,night,visitors,harvest,millet,beans,storedMillet,storedBeans,food,repairs,orders,axe,spear,torch,pike,bow,shield,kills,routed,life,depot,bonus,nightSeconds,totalSeconds,lanesAndEnemies");
            try{
                Time.captureDeltaTime=.05f;OnDemandRendering.renderFrameInterval=120;
                for(int i=first;i<first+samples;i++)for(int k=firstPolicy;k<firstPolicy+count;k++){
                    int seed=Seed(i);
                    var tag=new[]{"full","no_craft","no_farm"}[k];
                    FarmArchive.Session=Path.GetFullPath("Temp/RoundLab-"+Guid.NewGuid().ToString("N"));
                    yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
                    yield return null;
                    var w=FindFirstObjectByType<FarmWatch>();
                    if(!w || !w.AtTitle || w.HasContinue || !w.State.Round || !FarmArchive.SlotPath(w.data).StartsWith(FarmArchive.Session))
                        throw new InvalidOperationException("Expected a new isolated farm");
                    var s=w.State;var box=s.Goods;
                    actor=w.gameObject.AddComponent<FarmPilot>();
                    actor.BeginSurvival(seed,k);
                    int day=1,goods=0,kills=0,orders=0,mends=0,millet=0,beans=0,depot=s.Integrity;
                    double begin=Time.timeAsDouble,dawn=begin,dusk=0;
                    bool night=false;string roster="",weather="";
                    int wave=0;
                    int last=-1;
                    for(;;){
                        yield return null;
                        if(actor.Frames>130000 || Time.timeAsDouble-dawn>375 || actor.Frames==last)
                            throw new InvalidOperationException("Run stalled "+actor.InspectDay());
                        last=actor.Frames;
                        if(!w.AtTitle && s.FarmSeed!=seed)throw new InvalidOperationException("Seed mismatch");
                        if(s.Integrity>depot)mends++;
                        depot=s.Integrity;
                        if(s.Dark && !night){
                            dusk=Time.timeAsDouble;night=true;
                            roster=FarmWatch.Manifest(s.Tonight);weather=s.Tonight.Header;wave=s.Wave;
                            millet=s.Gathered[0];beans=s.Gathered[1];
                        }
                        int purchased=0;
                        for(int id=0;id<6;id++)purchased+=box.Grade(id)+1;
                        purchased--; // The only free item, the starting axe.
                        if((k>0 && purchased!=0) || k==2 && s.farm.Harvested!=0)throw new InvalidOperationException("Policy mismatch");
                        if(detail && (actor.Frames%40==0 || w.EndScreen || s.Day!=day))
                            File.AppendAllText(Path.Combine(root,tag+"-"+seed+".txt"),actor.InspectDay()+"\n");
                        if(actor.Frames%400==0 || w.EndScreen || s.Day!=day)
                            UpdateStatus($"{done}/{samples*count} {tag} {seed} {elapsed.Elapsed.TotalSeconds:F1}s "+actor.InspectDay());
                        if(s.Day==day && !w.EndScreen)continue;
                        if(!night || dusk-dawn<149.99 || !s.Breached && Time.timeAsDouble-dawn<210 ||
                           s.Finished && Time.timeAsDouble-begin<65*60 || s.farm.Harvested-goods!=millet+beans || w.MaxVisitors>w.data.rounds.limit)
                            throw new InvalidOperationException("Calendar mismatch "+actor.InspectDay());
                        double now=Time.timeAsDouble;
                        string prefix=tag+","+seed+",";
                        string grades="";
                        for(int id=0;id<6;id++)grades+=box.Grade(id)+",";
                        Append("days",prefix+$"{day},{weather},{wave},{s.farm.Harvested-goods},{millet},{beans},{box.Amount(0)},{box.Amount(1)},{s.Food},"+
                            $"{mends-actor.RepairsRecorded},{purchased-orders},"+grades+
                            $"{s.TotalDefeats-kills},{s.Routed},{w.LastHealth},{w.LastHome},{(s.Breached?0:s.Bonus)},"+
                            (now-dusk).ToString("F2",CultureInfo.InvariantCulture)+","+(now-dawn).ToString("F2",CultureInfo.InvariantCulture)+","+Quote(roster));
                        day=s.Day;dawn=now;goods=s.farm.Harvested;kills=s.TotalDefeats;orders=purchased;actor.RepairsRecorded=mends;night=false;
                        if(!w.EndScreen)continue;
                        if(!s.Finished && !s.Breached || w.HasContinue || FarmArchive.Read(w.data,out _)!=null)
                            throw new InvalidOperationException("Unsealed run");
                        string reason=s.Finished?"18일 생존":w.Collapse;
                        Append("runs",prefix+$"{s.Survived},{day},{reason},{goods},{kills},{s.Food},"+
                            ((now-begin)/60).ToString("F3",CultureInfo.InvariantCulture)+
                            $",{w.MaxVisitors},{orders},{mends},{w.WallsPlaced},{w.SnaresPlaced},{w.FieldHits},{w.Fires},{w.Rescues},{actor.Presses},{actor.Frames}");
                        break;
                    }
                    actor.Disconnect();actor=null;done++;
                }
            }finally{
                Release();UpdateStatus((done==samples*count?"completed ":"interrupted ")+done+" "+elapsed.Elapsed.TotalSeconds.ToString("F1")+"s");
            }
        }
    }

    public sealed partial class FarmPilot
    {
        int style,order=-1,react,detour,retry;
        Vector3 anchor;
        Raider focus;
        int travel,sideStep,previousLife;
        public int RepairsRecorded;
        public void BeginSurvival(int seed,int strategy)
        {
            Connect("Idle",seed);ScenarioSeed=seed;style=strategy;
            command=Survival;
        }
        public string InspectDay(){
            var g=s.Goods;var p=transform.position;
            string msg=$"frame={Frames} day={s.Day} {(s.Dark?"night":"day")} {s.Remaining:F1} age={s.AgeIndex} hp={s.Health} home={s.Integrity} " +
                $"crop={s.farm.Harvested} bins={g.Amount(0)}/{g.Amount(1)} pos=({p.x:F1},{p.z:F1}) held={w.Mode}/{g.Selected} " +
                $"levels={g.Grade(0)}/{g.Grade(1)}/{g.Grade(2)}/{g.Grade(3)}/{g.Grade(4)} bench={w.Bench}/{order} " +
                $"mend={w.AtStore} goal={j.Row}/{goal}/{step}/{fetching} water={j.WaterLeft} homePos={w.depot.position} " +
                $"fights={w.Spawned}/{w.Resolved} armor={w.Blocking} detour={detour}/{sideStep} {j.Action}";
            foreach(var e in w.Enemies)if(e && e.gameObject.activeSelf && !e.Dead)
                msg+=$" |{e.role.title} {e.hp} {e.transform.position} {(e.retreat?"flee":e==w.Mark?"sight":e==focus?"aim":"")} {e.open:F2}";
            return msg;
        }
        void Survival()
        {
            if(w.AtTitle){Press(w.ConfirmNew?Key.Enter:Key.N);return;}
            if(w.EndScreen)return;
            if(w.Gifts){
                // Prefer food and basic protection without reading future night rolls.
                int best=0,value=-1;
                for(int i=0;i<3;i++){
                    int score=w.GiftId(i) switch {6=>10,11=>9,0=>8,2=>7,1=>6,5=>5,10=>4,8=>3,4=>2,_=>1};
                    if(score>value){value=score;best=i;}
                }
                Press(best==0?Key.Digit1:best==1?Key.Digit2:Key.Digit3);return;
            }
            if(w.Presenting){Press(w.Summary?Key.Enter:Key.Space);return;}
            if(s.AtGate){Press(Key.G);return;}
            if(w.AtBench){
                if(w.Hammering){left=Frames%12==0;return;}
                if(w.Bench==FarmWatch.BenchMode.Menu){
                    if(order<0 || !s.Goods.Affordable(s.Goods.Quote(order)))Press(Key.Escape);
                    else if(w.Pattern!=order)Press(w.Pattern>order?Key.UpArrow:Key.DownArrow);
                    else if(s.Goods.NeedsTrait(order) && w.Approach==WeaponTrait.Plain)Press(Key.RightArrow);
                    else Press(Key.Enter);
                }
                return;
            }
            if(j.Player.Guided || j.Reaching || j.axe.Busy)return;
            if(s.Dark){
                order=goal=-1;fetching=false;
                GuardDepot();
            }else{
                focus=null;react=0;
                PrepareDay();
            }
            // Walk around a post, a fence or an enemy when forward motion has stalled.
            if(sideStep>0){
                sideStep--;keys.Press(detour%2==0?Key.D:Key.A);
                if(sideStep>4)keys.Set(Key.W,false);
            }else if(keyboard.wKey.isPressed){
                if(Vector3.Distance(anchor,transform.position)>.23f){anchor=transform.position;travel=0;}
                else if(++travel>9){travel=0;detour++;sideStep=detour%4==0?15:9;}
            }else travel=0;
        }
        int NextWork(){
            var g=s.Goods;
            int Choose(int id,int reserve){
                var q=g.Quote(id);
                return g.Affordable(q) && g.Total>=reserve+q.cost+q.olderCost?id:-1;
            }
            if(s.AgeIndex==0){
                if(!g.Owns(2))return Choose(2,4);
                if(g.Grade(0)<2)return Choose(0,12);
                if(!g.Owns(1))return Choose(1,14);
                if(g.Grade(2)<2)return Choose(2,22);
                if(g.Grade(0)<5)return Choose(0,s.Day>=7?79:30);
                if(g.Grade(2)<5)return Choose(2,88);
                return -1;
            }
            if(!g.Owns(3))return Choose(3,8);
            if(!g.Owns(4))return Choose(4,16);
            if(g.Grade(3)<3)return Choose(3,20);
            if(g.Grade(4)<3)return Choose(4,24);
            if(g.Grade(3)<5)return Choose(3,26);
            if(g.Grade(4)<5)return Choose(4,30);
            return -1;
        }
        int campDay,campTicks,holdingFarm;
        bool Fortify(){
            if(s.Day<4 || s.Remaining>24 || s.Remaining<=4 || s.Food<16 || w.AtBench)return false;
            if(campDay!=s.Day){campTicks=0;campDay=s.Day;}
            if(++campTicks>300)return false;
            int missing=-1;
            for(int turn=0;turn<4;turn++){
                int side=(w.Side+turn)%4;
                if(s.wall[side]>0 && (s.AgeIndex>0 || s.trap[side]>0))continue;
                missing=side;break;
            }
            if(missing<0)return false;
            goal=-1;fetching=false;
            if(missing==w.Side){
                Press(s.wall[missing]==0?Key.Z:Key.X);return true;
            }
            var radial=transform.position-w.depot.position;radial.y=0;
            // Go round the north of the depot. The bench blocks the southwest corner.
            var heading=Atan2(radial.x,radial.z)*Rad2Deg;
            if(heading< -135)heading+=360;
            float goalAngle=missing==3?-90:missing*90;
            var axis=Quaternion.Euler(0,MoveTowards(heading,goalAngle,43),0)*Vector3.forward;
            Aim(w.depot.position+axis*2.25f+Vector3.up*1.12f,.32f);
            return true;
        }
        void PrepareDay(){
            var g=s.Goods;
            if(s.Remaining<3){
                if(!w.Armed){Press(Key.Digit3);return;}
                StayNearStore();return;
            }
            if(s.Integrity!=previousLife || s.Missing==0)retry=0;
            previousLife=s.Integrity;
            if(s.Missing>0 && s.Food>=s.MendingCost && s.Remaining>9 && retry<160){
                retry++;goal=-1;fetching=false;
                if(w.AtStore){Press(Key.E);return;}
                Aim(w.depot.position+Vector3.up*.8f,1.35f);return;
            }
            if(style==2){if(!w.Armed)Press(Key.Digit3);else StayNearStore();return;}
            if(Fortify())return;
            order=style==0 && s.Remaining>6?NextWork():-1;
            if(order>=0){
                goal=-1;fetching=false;
                if(w.FacingBench){Press(Key.E);return;}
                var point=w.BenchTop;
                if(transform.position.z>-3.61f && transform.position.x<-.97f)point=new(-.62f,1,-4.53f);
                Aim(point,.96f);return;
            }
            if(w.Mode!=0){Press(Key.Digit1);return;}
            if(s.AgeIndex==1){
                int saveMillet=!g.Owns(3)?45:!g.Owns(4)?28:0;
                int seed=g.Amount(0)<saveMillet && style==0?0:1;
                if(s.Seeds!=seed){Press(Key.Q);return;}
            }
            Farm();
            // Release the mouse after a stalled hold, as required when crossing
            // the bank or finishing a harvest while already facing the next bed.
            if(left && lastUse && j.Progress==0){
                if(++holdingFarm>8){left=false;holdingFarm=0;}
            }else holdingFarm=0;
        }
        // A straight pursuit is not viable through the store. Take the clear arc
        // between the store and plots. The southwest corner contains the bench.
        bool BlockedByStore(Vector3 goalPoint){
            Vector3 radial=transform.position-w.depot.position;
            Vector3 target=goalPoint-w.depot.position;
            radial.y=target.y=0;
            var segment=target-radial;
            if(segment.sqrMagnitude<.04f || radial.magnitude>7)return false;
            float closest=Clamp01(-Vector3.Dot(radial,segment)/segment.sqrMagnitude);
            if((radial+segment*closest).sqrMagnitude>1.55f)return false;
            float Bearing(Vector3 ray){
                float a=Atan2(ray.x,ray.z)*Rad2Deg;
                return a< -135?a+360:a;
            }
            float self=Bearing(radial),end=Bearing(target);
            if(Abs(self-end)<48)return false;
            var axis=Quaternion.Euler(0,MoveTowards(self,end,45),0)*Vector3.forward;
            Aim(w.depot.position+axis*2.13f+Vector3.up*1.15f,.22f);
            return true;
        }
        void StayNearStore(){
            var post=w.depot.position+new Vector3(1.6f,1,.84f);
            if(Vector3.Distance(post,w.Eye.position)>1.2f && !BlockedByStore(post))Aim(post,.7f);
        }
        Raider Threat(){
            Raider best=null;
            float nearest=float.PositiveInfinity;
            foreach(var e in w.Enemies){
                if(!e || !e.gameObject.activeSelf || e.Dead || e.retreat || e.role.line==RaidRole.Stranger)continue;
                float home=Vector3.Distance(e.Aim,w.depot.position);
                float here=Vector3.Distance(e.Aim,w.Eye.position);
                if(home>10 && here>8)continue;
                float score=here+.63f*home-(e==focus?1.25f:0)-(e.Ranged?2.1f:0);
                if(score<nearest){nearest=score;best=e;}
            }
            return best;
        }
        void GuardDepot(){
            var g=s.Goods;
            if(s.Health<=62 && s.Food>=w.data.mealCost && Frames%6==0)Press(Key.F);
            var next=Threat();
            if(next!=focus){focus=next;react=5;}
            if(!focus){StayNearStore();return;}
            if(react>0){react--;return;}
            float range=Vector3.Distance(focus.Aim,w.Eye.position);
            int id=g.Owns(3)?3:0;
            // The torch exposes a bear's hide. Swap back to the equipped melee
            // weapon during that window, for both ordinary bears and the chief.
            if(focus.Beast && g.Owns(2) && (focus.role.line!=RaidRole.Bear ||
                focus.open<=0 || focus.open<=.05f && g.Selected!=0))id=2;
            else if((focus.Ranged || range>5.8f && !focus.Beast) && w.Quiver>0 && g.Owns(4))id=4;
            if(!w.Armed || g.Selected!=id){
                Press(id==2?Key.Digit5:id==4?Key.Digit4:Key.Digit3);return;
            }
            var tool=w.HandArm;
            if(BlockedByStore(focus.transform.position))return;
            float a=Aim(focus.Aim,id==2?1.7f:id==4?4.4f:tool.range*.52f);
            if(a>18)pointer.delta=Vector2.ClampMagnitude(pointer.delta,18/(.093f*j.Player.Sensitivity));
            if(id==2){left=a<32 && range<w.TorchReach-.1f;return;}
            if(focus.aimingAtPlayer && focus.wind>0 && focus.wind<=.2f && a<45){
                if(focus.Ranged && w.DodgeReady<=0)Press(Key.LeftCtrl);
                else right=true;
                return;
            }
            if(a<13 && range<tool.range && w.Sighted)left=true;
            obscured=a<18 && !w.Sighted && range<tool.range?obscured+Time.deltaTime:0;
            if(obscured>.35f || range<1.13f){
                keys.Set(Key.W,false);
                keys.Press(range<1.13f?Key.S:(preference==1?Key.A:Key.D));
                if(obscured>1.1f){obscured=0;preference=1-preference;}
            }
        }
    }
}
#endif
