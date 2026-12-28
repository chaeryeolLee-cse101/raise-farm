using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static bool beginAgain;
        bool returning,atBoundary,warnedDepot;
        float gateScale;
        public bool NewRecord {get;private set;}
        public string Collapse=>State.Integrity<=0?"저장고가 무너졌어요":State.Health<=0?"체력이 다했어요":"";
        public string MainWeapon=>State.Goods.MostUsed>=0?State.Goods.Tool(State.Goods.MostUsed).label:"사용한 무기 없음";
        public bool DepotInDanger=>State.Round && State.Integrity<data.rounds.warningLife;
        public string TonightLabel=>State.Tonight.Header+"    "+State.Wave+"명";
        public bool AtStore {
            get {
                if(!State.Round || State.Dark || State.AtGate || !J.Player.Active || J.Player.Guided || J.BookOpen || J.Reaching ||
                   J.axe.Busy || J.axe.Grip.Held || J.axe.Grip.Target || J.axe.Grip.LastUse==Time.frameCount)return false;
                var to=depot.position+Vector3.up*.8f-Eye.position;
                if(to.sqrMagnitude>6.25f || Vector3.Dot(to.normalized,Eye.forward)<.91f || FacingBench)return false;
                if(Physics.Raycast(Eye.position,to.normalized,out var hit,to.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(depot))return false;
                return !PickupFirst;
            }
        }
        internal bool MendInput()
        {
            if(!State.Round || !FarmInput.Pressed(Key.E) || !AtStore)return false;
            if(State.Missing==0)Notice("저장고가 튼튼해요.",1.3f);
            else if(State.Mend()){
                Emit(Chirp.Build);Notice("저장고 수리    "+State.Integrity+" / "+data.baseLife,1.65f);
                if(!DepotInDanger)warnedDepot=false;
                SaveNow();
            }else Notice("수리에 작물 "+State.MendingCost+"알이 필요해요.");
            return true;
        }
        internal void CheckDepot()
        {
            if(!DepotInDanger || warnedDepot)return;
            warnedDepot=true;
            PlaySignal(FarmCue.StoreBell);
            Notice("저장고 위험    내구도 "+State.Integrity+"    저장고로 돌아오세요!",4);
        }
        void PauseForAge()
        {
            if(atBoundary || !State.AtGate || State.Finished || Gifts)return;
            atBoundary=true;gateScale=Time.timeScale;Time.timeScale=0;J.Player.Guided=true;
        }
        void ResumeForAge()
        {
            if(!atBoundary)return;
            atBoundary=false;Time.timeScale=gateScale;J.Player.Guided=false;
        }
        void CloseRound()
        {
            var s=State;
            int defeated=s.Kills,earned=DayYield;
            LastHome=s.Integrity;LastHealth=s.Health;
            bool lost=s.Breached;
            if(!lost){
                s.Dawn();DayYield=0;
                NewRecord=s.Survived>Best;
                Best=Max(Best,s.Survived);
                if(s.Finished)s.StoryWon=true;
            }
            if(lost || s.Finished){
                CheckMedals();
                SaveNow();
                EndRaid();ShowEnding();
                if(lost)Emit(Chirp.Defeat);else CelebrateDawn();
                return;
            }
            EndRaid();PlayMotif();CelebrateDawn();Repair();
            string bonus=s.Bonus>0?"    붉은 달 +"+s.Bonus+"알":"";
            Notice("방어 성공    "+defeated+"명 처치    수확 "+earned+"알"+bonus+(NewRecord?"    새 최고 기록":""),5);
            if(s.Survived%data.rounds.giftInterval==0)OfferGifts();
            PauseForAge();
            SaveDawn();
        }
        void StartOver()
        {
            if(returning)return;
            if(!sealedRun && !SaveNow())return;
            returning=true;beginAgain=true;
            var scene=gameObject.scene;
#if UNITY_EDITOR
            RestartLoad=UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.name);
#endif
        }
    }

    public partial class ForestHud
    {
        Text recordCaption,runTitle,runDetail,runData,runKey;
        void RoundEnding(FarmWatch w)
        {
            if(!finish){
                finish=Board(root,"Round report",0,0,4900,2800,new Color(.018f,.027f,.03f,.72f));
                var panel=Board(finish.transform,"Survival",0,0,1104,578,Bark).transform;
                Board(panel,"Line",0,288,1104,3,Ochre);
                recordCaption=Line(panel,"Reason",0,208,1000,30,Ochre,TextAnchor.MiddleCenter);
                runTitle=Line(panel,"Days",0,111,1034,68,Linen,TextAnchor.MiddleCenter);
                runData=Line(panel,"Best",0,22,1000,28,Moss,TextAnchor.MiddleCenter);
                Board(panel,"Divider",0,-40,880,2,Ink(0x855938));
                runDetail=Line(panel,"Stats",0,-104,1038,25,Linen,TextAnchor.MiddleCenter);
                runKey=Line(panel,"New farm",0,-208,1054,25,Ochre,TextAnchor.MiddleCenter);
            }
            var s=w.State;
            recordCaption.text=s.Finished?"다음 시대는 준비 중":w.Collapse;
            recordCaption.color=s.Finished?Moss:Cinder;
            runTitle.text=s.Survived+"일 생존";
            runData.text=(s.Finished && w.NewRecord?"새 최고 기록   ":"최고 기록   ")+w.Best+"일       ·       "+s.Age.name+" 시대";
            runDetail.text="총 수확 "+s.farm.Harvested+"알     ·     처치 "+s.TotalDefeats+"명     ·     주로 쓴 무기   "+w.MainWeapon;
            runKey.text=string.IsNullOrEmpty(w.ArchiveHint) || !w.ArchiveHint.StartsWith("기록 저장 실패")?
                (FarmInput.UsingPad?"A":"Enter")+"    새 농장 시작":w.ArchiveHint;
            finish.gameObject.SetActive(true);finish.transform.SetAsLastSibling();
        }
    }
}
