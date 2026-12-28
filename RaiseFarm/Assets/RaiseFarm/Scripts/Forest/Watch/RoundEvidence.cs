#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public void CheckAnimalApproach()
        {
            var s=State;
            // The same charge has to choose based on the field, regardless of stored food.
            var day=CaptureFarm();day.day=3;day.survived=2;
            s.Restore(day);s.BeginNight();BeginRaid();
            for(int i=0;i<s.farm.Land;i++)s.farm.rows[i].Clear();
            var hog=s.Craft.attackers[1];
            Raider Hog(int i){
                var r=SpawnVisitor(i,new WaveMember(hog,1,0,0,hog.life,false,false));
                r.transform.position=depot.position+Vector3.right*1.36f;
                r.cell=paths.FreeCell(r.transform.position);return r;
            }
            s.Credit(0,33);
            var first=Hog(0);
            var look=Vector3.left;
            int before=s.Integrity;
            RequireRound(Behaviour(first,ref look,.02f,1.36f,5) && first.rushed && s.Integrity==before-hog.damage,"empty plot charge");
            Behaviour(first,ref look,.02f,1.36f,5);
            RequireRound(s.Integrity==before-hog.damage,"charge only once");
            var second=Hog(1);s.trap[1]=1;
            RequireRound(Intercept(second,1,1.36f,.02f) && second.Dead && s.trap[1]==0 && s.Integrity==before-hog.damage,"pit catches charge");
            var third=Hog(2);int target=(third.bed+1)%s.farm.Land;
            s.farm.rows[target].Dig();s.farm.rows[target].Sow(1);
            Behaviour(third,ref look,.02f,1.36f,4);
            RequireRound(!third.rushed && third.bed==target && s.Integrity==before-hog.damage,"seeded target");
            var bear=s.Craft.attackers[2];
            var enemy=SpawnVisitor(3,new WaveMember(bear,3,2,0,400,true,false));
            enemy.wind=.4f;enemy.delay=.08f;Hurt(enemy,20);
            RequireRound(enemy.hp==380 && enemy.wind==.4f && enemy.delay==.08f && enemy.stagger<=0,"leader wind-up");
            enemy.wind=0;s.trap[3]=1;
            RequireRound(Intercept(enemy,3,1.8f,.02f) && enemy.open>=5 && enemy.stagger>0,"leader trap still works");
            RequireRound(!ClearRay(depot.position+new Vector3(1.65f,1.43f,0),depot.position+new Vector3(-1.4f,.54f,0)),"solid store");
            EndRaid();
        }

        public void CheckTorchAndCover()
        {
            PrepareTestWeapon(2);EquipWeapon(2);
            var s=State;
            s.BeginNight();BeginRaid();
            J.Player.Body.enabled=false;
            transform.position=depot.position+Vector3.right*1.52f+Vector3.up*.03f;
            J.Player.Body.enabled=true;
            Raider TestAnimal(int i,int n){
                var role=s.Craft.attackers[i];
                var animal=SpawnVisitor(n,new WaveMember(role,1,0,0,role.life,false,false));
                animal.transform.position=transform.position+new Vector3(1.62f,-.03f,0);
                return animal;
            }
            var wolf=TestAnimal(0,0);
            wolf.transform.position=depot.position-Vector3.right*1.38f;
            RequireRound(Flat(wolf.transform.position-transform.position)<TorchReach,"within torch radius");
            SweepFire(wolf);
            RequireRound(!wolf.retreat,"torch through store");
            var hog=TestAnimal(1,1);var bear=TestAnimal(2,2);
            wolf.transform.position=hog.transform.position;
            SweepFire(wolf);SweepFire(hog);SweepFire(bear);
            RequireRound(wolf.retreat && hog.retreat && !bear.retreat && bear.open>0,"torch behavior");
            int hp=bear.hp;EquipWeapon(0);
            StrikeFoe(bear,HandArm,false,false);
            RequireRound(hp-bear.hp==s.Goods.Power(0),"axe after torch");
            bear.Animate(data.rounds.torchOpening+.1f,false);hp=bear.hp;
            StrikeFoe(bear,HandArm,false,false);
            RequireRound(hp-bear.hp==1,"thick hide after window");
            EndRaid();
        }

        public AsyncOperation RestartLoad {get;private set;}
        public void InspectLoss()
        {
            var state=State;
            Best=4;Options.sensitivity=.83f;
            state.Credit(0,77);PrepareTestWeapon(1);Grant(11,true);
            state.Tick(data.daySeconds);
            InputAndTime(.05f,FarmPilot.Keys,false);
            state.TakeHit(data.baseLife,true);
            InputAndTime(.05f,FarmPilot.Keys,false);
            RequireRound(EndScreen && !HasContinue,"loss setup");
        }
        public void InspectFresh()
        {
            RequireRound(!AtTitle && !EndScreen && Best==4 && HasMedal(11) && Math.Abs(Options.sensitivity-.83f)<.001f,"restart profile");
            RequireRound(State.Survived==0 && State.Health==data.playerLife && State.Integrity==data.baseLife &&
                State.Day==1 && State.Food==data.startFood && State.TotalDefeats==0 &&
                !State.Goods.Owns(1) && State.Goods.Grade(0)==0 && State.farm.Harvested==0,"restart empty");
        }

        // Short staged camera checks, separate from the timed input-only survival trials.
        // All captures use the actual camera, lighting, canvas and held meshes.
        public IEnumerator InspectRoundFrames(string folder,bool terminal)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Use an empty test slot");
            Directory.CreateDirectory(folder);
            var actor=gameObject.AddComponent<FarmPilot>();actor.Connect("Idle",516);actor.ScenarioSeed=516;
            var camera=gameObject.AddComponent<RoundCamera>();
            float before=Time.captureDeltaTime;
            int step=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            void Shot(string title,int width=1920)=>camera.Queue(this,folder+"/"+title,width);
            var s=State;
            void Day(int day,SpecialNight weather=SpecialNight.None,int integrity=100){
                var r=CaptureFarm();r.age=r.seed=(day-1)/9;r.survived=day-1;r.day=day;
                r.health=data.playerLife;r.integrity=integrity;r.seconds=data.daySeconds;
                r.survived=day-1;r.lesson=5;r.total=r.harvested=r.points=74*(day-1);
                r.defeats=(day-1)*4;r.goods.bins[0]=91;r.goods.bins[1]=r.age==1?175:0;
                r.food=r.goods.bins[0]+r.goods.bins[1];r.gathered=new int[5];r.farmSeed=516;
                if(weather!=SpecialNight.None)
                    while(new NightPlan(data,r.farmSeed,day).special!=weather)r.farmSeed++;
                s.Restore(r);RaidSeed=s.FarmSeed%10007;Lesson=5;MessageUntil=0;SetEra();SaveDawn();
            }
            try{
                NewFarm();
                for(int i=0;i<5;i++)yield return null;
                if(terminal){
                    Day(18);
                    PrepareTestWeapon(3);EquipWeapon(3);
                    s.Goods.Used();Best=17;
                    s.Tick(data.daySeconds);InputAndTime(.04f,FarmPilot.Keys,false);
                    for(int i=0;i<s.Wave;i++){var f=NewFoe(i);Hurt(f,f.hp);}
                    for(int i=0;i<10;i++)yield return null;
                    RequireRound(EndScreen && s.Finished && Best==18,"last result");
                    Shot("limit");
                }else{
                    Day(7,SpecialNight.Fog,68);
                    J.Player.Body.enabled=false;transform.position=depot.position+new Vector3(1.82f,.03f,.41f);J.Player.Body.enabled=true;
                    Best=8;J.Player.Face(depot.position+Vector3.up*.8f-Eye.position);
                    for(int i=0;i<10;i++)yield return null;
                    RequireRound(AtStore,"repair in focus");
                    Shot("repair",1280);yield return null;
                    actor.TestKey=Key.E;yield return null;actor.TestKey=Key.None;yield return null;
                    RequireRound(s.Integrity==78 && s.Food==91-s.MendingCost,"paid for ten");
                    Day(9);s.BeginNight();BeginRaid();
                    for(int i=0;i<s.Wave;i++){var f=NewFoe(i);Hurt(f,f.hp);}
                    CloseRound();
                    RequireRound(Gifts,"ninth day gifts");
                    for(int i=0;i<4;i++)yield return null;
                    Shot("gifts",1280);yield return null;
                    PickGift(0);
                    for(int i=0;i<4;i++)yield return null;
                    RequireRound(s.AtGate && Time.timeScale==0,"gate");
                    Shot("gate");yield return null;
                    actor.TestKey=Key.G;yield return null;actor.TestKey=Key.None;
                    for(int i=0;i<9 && !Summary;i++)yield return null;
                    if(!Summary){actor.TestKey=Key.Space;yield return null;actor.TestKey=Key.None;}
                    for(int i=0;i<6;i++)yield return null;
                    RequireRound(Summary,"summary");
                    Shot("unlock");yield return null;NextSlide();
                    Day(17);
                    J.Player.Body.enabled=false;transform.position=new Vector3(-2.75f,.03f,-4.42f);J.Player.Body.enabled=true;
                    J.Player.Face(BenchTop-Eye.position);
                    for(int i=0;i<10;i++)yield return null;
                    RequireRound(FacingBench,"all roles bench");
                    actor.TestKey=Key.E;yield return null;actor.TestKey=Key.None;
                    for(int i=0;i<9;i++)yield return null;
                    RequireRound(AtBench,"menu opened");
                    Shot("list",1280);Shot("listHD");yield return null;
                    actor.TestKey=Key.Escape;yield return null;actor.TestKey=Key.None;yield return null;
                    Day(18);Best=17;PrepareTestWeapon(3);EquipWeapon(3);s.Goods.Used();
                    J.Player.Body.enabled=false;transform.position=new Vector3(-1.25f,.03f,-1.89f);J.Player.Body.enabled=true;
                    J.Player.Face(Vector3.right-Vector3.up*.085f);
                    s.Tick(data.daySeconds);InputAndTime(.04f,FarmPilot.Keys,false);
                    dusk=1;Lighting(0);
                    for(int i=0;i<12;i++)yield return null;
                    Shot("warning");yield return null;
                    for(int i=0;i<s.Wave-1;i++){var f=NewFoe(i);Hurt(f,f.hp);}
                    var chief=NewFoe(s.Wave-1);
                    chief.transform.position=transform.position+new Vector3(4.26f,-.03f,-.21f);
                    chief.transform.rotation=Quaternion.LookRotation(Vector3.left);
                    J.Player.Face(chief.Aim-Eye.position);
                    spawnCursor=Spawned;
                    s.Tick(68);elapsedNight=68;
                    for(int i=0;i<16;i++)yield return null;
                    Shot("leader");yield return null;
                    s.TakeHit(76,true);CheckDepot();
                    for(int i=0;i<10;i++)yield return null;
                    Shot("danger",1280);yield return null;
                    s.TakeHit(25,true);
                    for(int i=0;i<10;i++)yield return null;
                    RequireRound(EndScreen && !HasContinue && !s.Finished,"loss");
                    Shot("loss");
                }
                yield return null;
                RequireRound(camera.Error==null,camera.Error);
            }finally{
                actor.TestKey=Key.None;actor.Disconnect();
                OnDemandRendering.renderFrameInterval=step;Time.captureDeltaTime=before;
            }
        }
    }
}
#endif
