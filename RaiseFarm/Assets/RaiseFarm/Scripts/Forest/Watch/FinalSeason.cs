using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace RaiseFarm.Forest
{
    public sealed partial class WatchRules
    {
        public bool LastRaid {get;internal set;}
        public bool StoryWon {get;internal set;}
        public int EndlessNight {get;internal set;}
        public int Streak {get;internal set;}
        public bool Endless=>EndlessNight>0;
        public float RaidPower=>1+.13f*EndlessNight;
        RaidKind Scheduled=>plan.calendar[(Day-1)%plan.calendar.Length];
    }

    public sealed partial class FarmWatch
    {
        public bool EndScreen {get;private set;}
        public int SiegePart {get;private set;}
        public int SiegeKinds {get;private set;}
        float exitScale;
        int siegeMask;
        static readonly RaiderKind[] mixed={
            RaiderKind.Wolf,RaiderKind.Boar,RaiderKind.Scout,RaiderKind.Soldier,
            RaiderKind.Knight,RaiderKind.Scout,RaiderKind.Gunner,RaiderKind.Knight,
            RaiderKind.Drone,RaiderKind.Walker,RaiderKind.Wolf,RaiderKind.Walker};
        public string EndStats=>"걸린 시간   "+(State.Day-1)+"일      ·      총 수확   "+State.farm.Harvested+
            "알      ·      지켜낸 밤   "+State.Survived+"회";
        RaiderKind LastWave(int n)
        {
            int phase=n/4+1;
            if(SiegePart!=phase){
                SiegePart=phase;
                Notice("마지막 대습격   "+phase+" / 3     "+(phase==1?"숲에서 온 추격자":phase==2?"방패와 화약":"보행 기계와 드론"),2.7f);
            }
            var kind=mixed[n%mixed.Length];
            int mask=1<<(int)kind;
            if((siegeMask&mask)==0){siegeMask|=mask;SiegeKinds++;}
            return kind;
        }
        void CloseNight(bool lost)
        {
            if(State.Endless){
                State.Streak=lost?0:State.Streak+1;
                Best=Mathf.Max(State.Streak,Best);
                State.EndlessNight++;
            }
            if(!lost && State.LastRaid){
                State.StoryWon=true;State.LastRaid=false;ShowEnding();
            }
            else if(!lost)OfferGifts();
            SaveDawn();
        }
        void ShowEnding()
        {
            EndScreen=true;exitScale=Time.timeScale;Time.timeScale=0;J.Player.Guided=true;
        }
        public void ContinueEndless()
        {
            if(!EndScreen || State.Round)return;
            EndScreen=false;State.EndlessNight=1;Time.timeScale=exitScale;
            OfferGifts();SaveDawn();
        }
        bool EndingInput(Keyboard keys)
        {
            if(!EndScreen)return false;
            if(FarmInput.OK || keys!=null && keys.enterKey.wasPressedThisFrame){
                if(State.Round)StartOver();else ContinueEndless();
            }
            return true;
        }
    }

    public partial class ForestHud
    {
        Image finish;
        Text finalNumbers,finalContinue;
        public bool EndingVisible=>finish && finish.gameObject.activeInHierarchy && (runTitle?runTitle.text.Length>0:finalNumbers.text.Length>0);
        bool DrawEnding(FarmWatch w)
        {
            if(!w.EndScreen){if(finish)finish.gameObject.SetActive(false);return false;}
            if(w.State.Round){RoundEnding(w);return true;}
            if(!finish){
                finish=Element<Image>("The seventh harvest",root,Vector2.zero,new(5000,5000));
                finish.color=new Color(.016f,.024f,.044f,.55f);
                var plaque=Plate("Homestead",finish.transform,Vector2.zero,new(1176,482),new Color(.038f,.075f,.078f,.96f));
                Caption(plaque.transform,new(0,144),new(1020,48),Amber,23).text="마지막 대습격   ·   방어 성공";
                Caption(plaque.transform,new(0,69),new(1000,92),Milk,52).text=w.data.Five?"다섯 시대를 일군 농장":"일곱 시대를 건너온 농장";
                Plate("First light",plaque.transform,new(0,8),new(813,3),Moss);
                finalNumbers=Caption(plaque.transform,new(0,-50),new(1120,67),Milk,27);
                finalContinue=Caption(plaque.transform,new(0,-131),new(1070,48),Moss,25);
                Caption(plaque.transform,new(0,-180),new(1090,42),Milk,19).text="이제 매일 밤 적이 강해집니다. 연속으로 지켜낸 밤은 최고 기록으로 남아요.";
            }
            finalContinue.text=(FarmInput.UsingPad?"A":"Enter")+"   끝없는 밤으로 계속하기";
            finalNumbers.text=w.EndStats;
            finish.gameObject.SetActive(true);finish.transform.SetAsLastSibling();return true;
        }
    }
}
