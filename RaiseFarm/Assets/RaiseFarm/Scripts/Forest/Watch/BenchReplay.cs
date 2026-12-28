#if UNITY_EDITOR
using System.Collections;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmPilot
    {
        Action command;
        partial void Playback(){command?.Invoke();}
        public string EvidenceLog {get;private set;}
        // This separate fixture starts in bronze to cover the two-crop screen, trait and dusk edge.
        // BenchDay below always starts at the title with a real empty save.
        public IEnumerator BronzeWorkshop(string dir)
        {
            Connect("Idle",673);
            float old=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            var camera=dir!=null?w.gameObject.AddComponent<RoundCamera>():null;
            void Check(bool ok,string note){if(!ok)throw new InvalidOperationException(note+" "+w.Bench+" "+w.Pattern+" "+w.Blows);}
            IEnumerator Tap(Key key){
                TestKey=key;yield return null;TestKey=Key.None;yield return null;
            }
            try{
                w.NewFarm();
                var r=w.CaptureFarm();
                r.age=r.seed=1;r.day=10;r.survived=9;
                r.goods.bins[0]=119;r.goods.bins[1]=446;r.food=565;
                s.Restore(r);
                var box=s.Goods;
                command=()=>Aim(w.BenchTop,.97f);
                for(int n=0;n<130 && !w.FacingBench;n++)yield return null;
                for(int n=0;n<9;n++)yield return null;
                Check(w.FacingBench,"approach");command=null;
                var sample=new GameObject("Dropped branch fixture");
                sample.transform.position=w.Eye.position+w.Eye.right*.55f;
                var wood=sample.AddComponent<CapsuleCollider>();wood.radius=.032f;wood.height=.46f;
                var twig=Produce.FromWood(sample,true);
                Check(twig!=null,"branch");
                j.axe.Grip.Take(twig);
                yield return Tap(Key.E);
                Check(!w.AtBench && !j.axe.Grip.Held,"put down first");
                for(int n=0;n<25;n++)yield return null;
                if(!w.FacingBench){
                    command=()=>Aim(w.BenchTop,.92f);
                    for(int n=0;n<40 && !w.FacingBench;n++)yield return null;
                    command=null;
                }
                yield return Tap(Key.E);
                Check(w.AtBench && w.Pattern==3,"bronze list");
                if(camera){
                    camera.Queue(w,dir+"/bronze1080");camera.Queue(w,dir+"/bronze720",1280);
                    yield return null;
                }
                yield return Tap(Key.Escape);
                Check(!w.AtBench,"exit");
                var recipe=box.Quote(3);
                Check(box.Finish(recipe,1),"bronze price");
                for(int i=0;i<2;i++)Check(box.Finish(box.Quote(3),1),"upgrades");
                var funds=box.Total;
                yield return Tap(Key.R);
                Check(box.Total==funds && box.Grade(3)==2,"R must not upgrade");
                yield return Tap(Key.E);yield return Tap(Key.UpArrow);
                Check(w.Pattern==3 && box.NeedsTrait(3),"choice");
                yield return Tap(Key.Enter);
                Check(w.Bench==FarmWatch.BenchMode.Menu && box.Total==funds,"require explicit choice");
                yield return Tap(Key.RightArrow);
                Check(w.Approach==WeaponTrait.Weight,"weight");
                if(camera){camera.Queue(w,dir+"/weight720",1280);yield return null;}
                int price=w.Offer.cost;
                yield return Tap(Key.Enter);
                Check(w.Hammering,"start");
                s.Tick(s.Remaining-.04f);
                command=()=>left=Frames%6==0;
                for(int i=0;i<100 && w.AtBench;i++){
                    Check(!s.Dark,"dusk interrupted work");yield return null;
                }
                command=null;
                Check(s.Due || s.Dark,"clock still running");
                yield return null;yield return null;
                Check(s.Dark && !w.AtBench && box.Total==funds-price && box.Grade(3)==3 &&
                    box.Trait(3)==WeaponTrait.Weight && w.HandArm.kind==ActionKind.BronzePike,"dusk and charge");
                if(camera){
                    for(int n=0;n<115;n++)yield return null;
                    camera.Queue(w,dir+"/lamp");yield return null;
                    Check(camera.Error==null,camera.Error);
                }
            }finally{
                command=null;Disconnect();Time.captureDeltaTime=old;
            }
        }

        public IEnumerator BenchDay(string dir)
        {
            Connect("Idle",516);ScenarioSeed=516;
            float old=Time.captureDeltaTime;
            int drawing=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=dir==null?25:1;
            string Description()=>$"frame={Frames} day={s.Day} time={s.Remaining:F2} cash={s.Food} harvest={s.Total} "+
                $"pos={w.transform.position} mode={w.Mode} row={j.Row}/{goal}/{j.WaterLeft} bench={w.Bench} {w.Pattern} strikes={w.Blows} "+
                $"kills={s.Kills}/{s.TotalDefeats} title={w.AtTitle} task={j.Action}";
            void Note(string msg){
                EvidenceLog+=msg+"   "+Description()+"\n";
                if(dir!=null){Directory.CreateDirectory(dir);File.WriteAllText(dir+"/play.txt",EvidenceLog);}
            }
            void Require(bool pass,string msg){
                if(!pass){Note("FAILED "+msg);throw new InvalidOperationException(msg+" "+Description());}
            }
            var camera=dir!=null?w.gameObject.AddComponent<RoundCamera>():null;
            void Capture(string name,int width=1920){
                if(dir!=null){
                    camera.Queue(w,dir+"/"+name,width);
                }
            }
            int stage=0;float last=-1;
            try{
                Require(w.AtTitle && !w.HasContinue,"must begin in title, no loaded farm");
                command=()=>{if(w.AtTitle)Press(w.ConfirmNew?Key.Enter:Key.N);};
                for(int i=0;i<12 && w.AtTitle;i++)yield return null;
                Require(!w.AtTitle && s.Goods.Owns(0) && !s.Goods.Owns(1),"new farm");
                Note("Fresh farm");
                int price=s.Goods.Quote(1).cost;int initial=s.Food;
                command=()=>{if(s.Food<price && !j.Reaching)Farm();};
                for(int i=0;i<4300 && s.Food<price && !s.Dark;i++){
                    if(i%150==0)Note("Harvest");
                    yield return null;
                }
                Require(s.Food>=price && w.DayYield>=price-initial && s.Day==1 && !s.Dark && !s.Goods.Owns(1),"earn spear in day 1");
                int before=s.Food;
                Note("All ingredients earned");
                command=()=>{
                    if(w.FacingBench || w.AtBench)return;
                    var point=w.BenchTop;
                    if(w.transform.position.z>-3.61f && w.transform.position.x<-.97f)point=new(-.62f,1,-4.53f);
                    Aim(point,.96f);
                };
                for(int i=0;i<360 && !w.FacingBench;i++)yield return null;
                Require(w.FacingBench,"walk to bench");
                command=()=>Aim(w.BenchTop,1.03f);
                for(int i=0;i<12;i++)yield return null;
                Note("At bench");Capture("bench");
                command=()=>{if(!w.AtBench)Press(Key.E);};
                for(int i=0;i<8 && !w.AtBench;i++)yield return null;
                command=null;
                Require(w.Bench==FarmWatch.BenchMode.Menu && Time.timeScale==0,"keyboard E");
                float paused=s.Remaining;
                for(int i=0;i<10;i++)yield return null;
                Require(paused==s.Remaining && w.Pattern==1,"menu time");
                Capture("order1080");Capture("order720",1280);
                command=()=>{if(!w.Hammering)Press(Key.Enter);else if(w.Blows<2 && Frames%18==0)left=true;};
                for(int i=0;i<96 && w.Blows<2;i++)yield return null;
                Require(w.Blows==2 && s.Food==before && !s.Goods.Owns(1),"two hits free");
                command=()=>Press(Key.Escape);
                yield return null;yield return null;command=null;
                Require(!w.AtBench && !w.Paused && Time.timeScale==1 && s.Food==before && !s.Goods.Owns(1),"cancel without charge");
                Note("Two hits cancelled");yield return null;
                ConnectPad();
                int padStep=0;
                command=()=>{
                    PadState=default;
                    if(Frames%4!=0)return;
                    if(!w.AtBench)PadState=new GamepadState(GamepadButton.North);
                    else if(!w.Hammering){
                        if(padStep==0){PadState=new GamepadState(GamepadButton.DpadDown);padStep++;}
                        else if(w.Pattern==2){PadState=new GamepadState(GamepadButton.DpadUp);padStep++;}
                        else if(padStep==2)PadState=new GamepadState(GamepadButton.South);
                    }
                };
                for(int i=0;i<50 && !w.Hammering;i++){
                    if(w.AtBench && w.Pattern==2 && stage==0){Capture("pad720",1280);stage++;}
                    yield return null;
                }
                Require(w.Hammering && padStep==2 && FarmInput.UsingPad,"controller Y, down, up, A");
                int start=Frames;int triggers=0;
                command=()=>{
                    PadState=default;
                    if(triggers<3 && Frames-start==1+triggers*18){PadState=new GamepadState{rightTrigger=1};triggers++;}
                };
                for(int i=0;i<100 && w.AtBench;i++){
                    if(Frames-start==17)Capture("lift");
                    if(dir!=null && Frames-start is 1 or 5 or 8 or 10 or 13 or 15 or 19 or 23 or 29 or 47)
                        Capture("mallet"+(Frames-start));
                    if(Frames-start==13 || Frames-start==19)
                        Require(j.liveHands && j.liveHands.ContactGap(w.mallet,.033f)<.015f,"fingers within 15 mm of the haft");
                    if(w.Blows!=last){
                        Note("Controller taps "+triggers);
                        last=w.Blows;
                        if(w.Blows==1)Capture("hammer");
                        if(w.Blows<3)Require(!s.Goods.Owns(1) && s.Food==before,"early charge");
                    }
                    if(w.Bench==FarmWatch.BenchMode.Inspect && stage==1 && Frames-start>=62){
                        Capture("finished");stage++;
                    }
                    yield return null;
                }
                Require(!w.AtBench && triggers==3 && w.Blows==3 && s.Goods.Owns(1) && s.Food==before-price && w.Armed &&
                        w.HandArm.kind==ActionKind.StoneSpear,"three contacts paid once");
                Require(Frames-start>=60 && Frames-start<84,"duration");
                Note("Ready in "+(Frames-start)+" frames");
                DisconnectPad();
                int baseCount=s.TotalDefeats;
                Raider target=null;
                command=()=>{
                    if(!s.Dark){if(s.Day==1)Press(Key.N);return;}
                    if(w.SpearLanded){Press(Key.E);return;}
                    float range=float.MaxValue;target=null;
                    foreach(var e in w.Enemies){
                        if(!e || !e.gameObject.activeSelf || e.Dead || e.retreat)continue;
                        float d=(e.Aim-w.Eye.position).magnitude;
                        if(range>d){range=d;target=e;}
                    }
                    if(!target){Aim(w.depot.position+new Vector3(1.29f,1,-.41f),.55f);return;}
                    float angle=Aim(target.Aim,1.42f);
                    left=angle<12 && w.Sighted && range<2.36f;
                };
                bool night=false;
                for(int i=0;i<3400 && s.TotalDefeats==baseCount && s.Day==1;i++){
                    if(s.Dark && !night){night=true;Note("Night");}
                    if(i%120==0)Note("Hunt");
                    if(s.Dark && target && stage==2 && Vector3.Distance(target.Aim,w.Eye.position)<5){
                        Capture("night");stage++;
                    }
                    yield return null;
                }
                Require(night && s.TotalDefeats>baseCount && s.Goods.Uses(0)==0 && s.Goods.Uses(1)>0 && s.Day==1,"first-night spear kill");
                Note("Spear kill, no other weapons");Capture("kill");
                yield return null;
                if(camera)Require(camera.Error==null,camera.Error);
            }finally{
                command=null;Disconnect();Time.captureDeltaTime=old;OnDemandRendering.renderFrameInterval=drawing;
            }
        }
    }
}
#endif
