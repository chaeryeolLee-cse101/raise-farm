using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Jobs.LowLevel.Unsafe;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        internal void RestoreClearing(FarmRecord r)
        {
            WaterLeft=r.water;Wood=r.wood;
            if(watch.State.Round)RestoreGrove(r);
            if(Wood>0){stack.gameObject.SetActive(true);stack.localScale=new Vector3(1,Mathf.Clamp(Wood/12f,.35f,1),1);}
            for(int i=0;i<r.land-3;i++){
                var t=grove[i];
                t.standing.enabled=false;t.bole.gameObject.SetActive(false);
                t.gameObject.SetActive(false);
                t.notch.gameObject.SetActive(false);t.arrow.gameObject.SetActive(false);
                for(int side=0;side<t.cutFaces.Length;side++)t.cutFaces[side].SetActive(side==t.cutFaces.Length-1);
            }
            for(int i=0;i<r.land;i++)beds[i].transform.parent.gameObject.SetActive(true);
            if(r.land<9)axe.Prepare(grove[r.land-3],beds[r.land].transform.position);
            Shader.SetGlobalFloat(Sky,(r.land-3)/6f);
            for(int i=0;i<sites.Length && i<r.collected.Length;i++)
                if(r.collected[i] && sites[i].prop)sites[i].prop.gameObject.SetActive(false);
            Book.Recall(r);
        }
    }

    public sealed partial class FarmWatch
    {
        public int Best;
        public FarmOptions Options=new();
        FarmRecord morning,duskRecord;
        bool sealedRun;
        FarmSlot slot;
        bool started;
        public bool AtTitle {get;private set;}
        public bool ConfirmNew {get;private set;}
        public bool HasContinue=>slot!=null;
        public string ArchiveHint {get;private set;}
#if UNITY_EDITOR
        string editorArchive;
#endif
        internal void StartSession()
        {
#if UNITY_EDITOR
            editorArchive=FarmArchive.MainFile;
#endif
            beforeVolume=AudioListener.volume;
            var last=FarmArchive.Open(data,out var hint);
            slot=last?.retired==true?null:last;
            if(slot!=null && State.Round && slot.current.age>=data.rounds.eras)slot=null;
            ArchiveHint=hint;
            if(last!=null){medalBits=last.current.medals;Best=last.current.best;Options=last.current.options;}
            if(slot!=null){Lesson=slot.current.lesson;guideBed=Mathf.Clamp(slot.current.guideBed,0,8);}
            FarmInput.Attach(this);
            ApplyOptions(last!=null);
            AtTitle=true;
#if !UNITY_EDITOR
            // A frame budget prevents this integrated GPU from queueing excess work.
            if(State.Round && QualitySettings.vSyncCount==0)Application.targetFrameRate=72;
#if UNITY_STANDALONE_WIN
            // Reserve time for the main and render threads on small shared CPUs.
            // Preserve a lower worker count requested at launch.
            if(State.Round && SystemInfo.processorCount<=6 && JobsUtility.JobWorkerCount>3 &&
                QualitySettings.names[QualitySettings.GetQualityLevel()]=="Mobile"){
                int workers=JobsUtility.JobWorkerCount;
                JobsUtility.JobWorkerCount=3;
                Debug.Log($"Round player job workers {workers} -> {JobsUtility.JobWorkerCount}");
            }
#endif
            if(ReleaseMeter.Crowd && State.Round)gameObject.AddComponent<RoundMeter>();
            else if(ReleaseMeter.Running)gameObject.AddComponent<ReleaseMeter>();
#endif
            J.Player.Guided=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
            if(State.Round && beginAgain){beginAgain=false;NewFarm();}
        }
        public FarmRecord CaptureFarm()
        {
            var s=State;
            var r=new FarmRecord{
                standing=s.Round?transform.position:default,looking=s.Round?Eye.forward:default,
                hasWater=s.Round && J.WaterInHands,fieldTool=s.Round && FieldToolDrawn,
                farmSeed=s.FarmSeed,health=s.Health,integrity=s.Integrity,gathered=(int[])s.Gathered?.Clone(),night=s.Round && s.Dark,mode=s.Round?Mode:0,
                goods=s.Goods?.Capture(),previewSeen=s.PreviewSeen,age=s.AgeIndex,points=s.Score,total=s.Total,food=s.Food,day=s.Day,land=s.farm.Land,
                harvested=s.farm.Harvested,forge=s.Forge,seed=s.Seeds,water=J.WaterLeft,survived=s.Survived,
                buried=s.buried,cacheSpot=s.cacheSpot,fertilizerSpent=s.fertilizerSpent,
                bolts=(int[])s.bolts.Clone(),walls=(int[])s.wall.Clone(),traps=(int[])s.trap.Clone(),rewards=(int[])s.Rewards.Clone(),
                defeats=s.TotalDefeats,medals=medalBits,best=Best,lesson=Lesson,guideBed=guideBed,techniques=Techniques,reaped=s.Reaped,choosing=Gifts,choices=Choices,options=Options,seconds=s.Remaining,dayYield=DayYield,wood=J.Wood,
                lastRaid=s.LastRaid,storyWon=s.StoryWon,streak=s.Streak,endless=s.EndlessNight,ending=EndScreen,
                collected=new bool[J.sites.Length]
            };
            foreach(var piece in J.Timber)if(piece && piece.Type==Kind.Log)r.wood++;
            if(s.Round)J.RecordGrove(r);
            J.Book.Remember(r);
            for(int i=0;i<J.sites.Length;i++)r.collected[i]=J.sites[i].prop && !J.sites[i].prop.gameObject.activeSelf;
            for(int i=0;i<9;i++)
                r.beds[i]=s.farm.rows[i].Snapshot(Time.timeAsDouble,s.cultivar[i],s.GrowthSeconds(s.cultivar[i]));
            return r;
        }
        public bool SaveNow()
        {
            if(!started || morning==null || sealedRun)return false;
#if UNITY_EDITOR
            // A temporary replay can outlive its scoped save directory by
            // one shutdown callback. Never write it into the player's slot.
            if(FarmArchive.MainFile!=editorArchive)return false;
#endif
            CheckMedals();morning.medals=medalBits;
            morning.lesson=Lesson;morning.guideBed=guideBed;morning.best=Best;morning.options=Options;
            if(State.Round && (State.Breached || State.Finished))return SealRecord();
            var current=State.Dark?(State.Round?duskRecord:morning):CaptureFarm();
            if(current==null)return false;
            if(State.Round){
                current.options=Options;current.medals=medalBits;current.best=Best;
            }
            var next=new FarmSlot{dawn=State.Round?current:morning,current=current};
            if(!FarmArchive.Write(next,data)){
                Notice("저장할 수 없어요. 저장 폴더의 공간과 권한을 확인하세요.",8);return false;
            }
            slot=next;return true;
        }
        void SaveDawn(){duskRecord=null;morning=CaptureFarm();SaveNow();}
        bool SealRecord()
        {
            // Closed records retain no fields, gear, health or snapshot of a playable day.
            var closed=new FarmSlot{retired=true,current=new FarmRecord{medals=medalBits,best=Best,options=Options}};
            slot=null;duskRecord=null;
            sealedRun=FarmArchive.Write(closed,data);
            if(!sealedRun)ArchiveHint="기록 저장 실패    저장 공간과 파일 권한을 확인하세요.";
            return sealedRun;
        }
        void OnApplicationQuit(){if(started)SaveNow();}
        internal bool AdvanceEra()
        {
            if(!State.Advance())return false;
            ResumeForAge();
            if(State.Final)State.LastRaid=true;
            if(data.Five)ResetArsenal(keepSlot:true);
            J.NewEra();SetEra();Teaching();if(State.Round)SaveDawn();else SaveNow();
            return true;
        }
        void EnterFarm()
        {
            AtTitle=ConfirmNew=false;started=true;
            J.Player.Guided=false;Cursor.lockState=CursorLockMode.Locked;Time.timeScale=1;
        }
        public void NewFarm()
        {
            if(!AtTitle)return;
#if UNITY_EDITOR
            if(State.Round && FarmPilot.Active && FarmPilot.Active.ScenarioSeed>=0)State.FarmSeed=FarmPilot.Active.ScenarioSeed;
#endif
            if(State.Round){Lesson=0;guideBed=2;RaidSeed=State.FarmSeed%10007;}
            EnterFarm();if(Lesson<5){Lesson=0;guideBed=2;J.Player.Face(J.beds[2].transform.position-Eye.position);MessageUntil=0;}
            Teaching();SaveDawn();
            if(!string.IsNullOrEmpty(ArchiveHint))Notice(ArchiveHint,6);
        }
        public void ContinueFarm()
        {
            if(!AtTitle || !HasContinue)return;
            var r=slot.current;morning=slot.dawn;
            State.Restore(r);DayYield=r.dayYield;Techniques=r.techniques;Teaching();
            J.RestoreClearing(r);SetEra();
            ShowDefences();
            if(State.Final && !State.StoryWon)State.LastRaid=true;
            EnterFarm();Choices=r.choices;
            if(State.Round){
                RaidSeed=State.FarmSeed%10007;
                var p=r.standing;
                if(r.looking.sqrMagnitude>.95f && p.sqrMagnitude<1600 && p.y>-.8f && p.y<8){
                    J.Player.Body.enabled=false;
                    transform.position=p;J.Player.Face(r.looking);
                    J.Player.Body.enabled=true;
                    foreach(var log in J.Timber)
                        if(log && J.Player.Body.bounds.Intersects(log.Shape.bounds))J.axe.Grip.PreventOverlap(log);
                }
                Mode=r.mode;J.WaterInHands=r.hasWater;FieldToolDrawn=r.fieldTool;
                if(r.night){
                    duskRecord=r;
                    State.BeginNight();PlayMotif();BeginRaid();
                    dusk=1;Lighting(0);
                    Notice(State.Day+"일째    같은 밤의 시작으로 돌아왔어요.",3);
                    return;
                }
            }
            if(r.ending)ShowEnding();else if(r.choosing)OfferGifts();else PauseForAge();
            Notice(!string.IsNullOrEmpty(ArchiveHint)?ArchiveHint:State.Day+"일째  ·  농장에 돌아왔어요.");
        }
        void ShowDefences()
        {
            FitDefences();
            for(int i=0;i<4;i++){
                walls[i].SetActive(State.wall[i]>0);
                stakes[i].SetActive(State.trap[i]>0);
            }
        }
        public void ChooseTitle(int action)
        {
            if(!AtTitle)return;
            if(action==2){ConfirmNew=false;return;}
            if(action==1){ConfirmNew=true;return;}
            if(ConfirmNew)NewFarm();else if(HasContinue)ContinueFarm();else ConfirmNew=true;
        }
        internal bool SessionInput(Keyboard kb)
        {
            FarmInput.DetectDevice(kb);
            if(EndingInput(kb) || Cinema(kb) || RewardInput(kb))return true;
            if(!AtTitle){
                if(State.AtGate && !Paused && FarmInput.Pressed(Key.G)){RequestAge();return true;}
                if(!Paused && !AtBench && MendInput())return false;
                return BenchInput(kb) || HandlePause(kb) || State.AtGate;
            }
            if(kb!=null){
                if(kb.escapeKey.wasPressedThisFrame || FarmInput.Back)ChooseTitle(2);
                else if(kb.nKey.wasPressedThisFrame || FarmInput.New)ChooseTitle(1);
                else if(kb.enterKey.wasPressedThisFrame || FarmInput.OK)ChooseTitle(0);
            }
            return true;
        }
    }
}
