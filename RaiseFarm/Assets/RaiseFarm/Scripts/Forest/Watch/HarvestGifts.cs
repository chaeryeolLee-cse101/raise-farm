using UnityEngine;
using UnityEngine.InputSystem;

namespace RaiseFarm.Forest
{
    public sealed partial class WatchRules
    {
        public int Reaped;
        public bool Has(int index)=>Rewards[index]>0;
        public int NextYield(int row)
        {
            int goods=plan.crops[cultivar[row]].goods+(Has(0)?2:0)+(Weather==FieldWeather.Breeze?1:0);
            return Has(2) && Reaped%3==2?goods*2:goods;
        }
        public int PointsFor(int row)=>Round?NextYield(row):plan.crops[cultivar[row]].points+(Has(5)?5:0);
        public int BuildCost(bool trap)=>System.Math.Max(1,(trap?plan.trapCost:plan.fenceCost)-(Has(16)?2:0)-(plan.Five && trap && Has(13)?1:0));
    }
    public sealed partial class FarmWatch
    {
        static readonly string[] Titles={"풍성한 이삭","남은 고랑","세 번째 꾸러미","긴 손잡이","수확 품앗이","씨앗 연구","쇠촉","회피 반격","되돌려치기","가로베기","비상식","가죽 조끼","통나무 기둥","겹덫","맞은편 울타리","새벽 수리","자투리 활용","가시 울타리"};
        static readonly string[] Effects={
            "거둘 때마다 낟알 두 개 추가","수확 뒤 고랑이 남아 바로 파종","세 번째 수확마다 낟알 두 배",
            "밭에 손이 닿는 거리 증가","옆의 익은 작물까지 한 번에","수확마다 발전 점수 5점 추가",
            "모든 무기 공격력 7 증가","회피 뒤 첫 공격이 모아치기","받아치기로 적에게 피해",
            "모아치기로 근처 적도 타격","위급할 때 자동으로 식사","몸에 받는 피해 3 감소",
            "울타리 내구도 36 증가","덫 하나로 두 번 붙잡기","반대편에도 울타리 설치",
            "아침마다 울타리 내구도 회복","설치에 드는 낟알 두 개 절약","울타리를 친 적에게 반격"};
        public bool Gifts {get;private set;}
        public int Choices {get;private set;}
        public float FarmReach=>State.Has(3)?4.16f:2.86f;
        public bool CounterReady {get;private set;}
        float giftScale;
        string GiftTitle(int id)=>!data.Five?Titles[id]:id switch{
            6=>"무기 손질",12=>"튼튼한 기초",13=>"여분의 자재",14=>"맞은편 방어",17=>"가시 방어벽",_=>Titles[id]};
        string GiftEffect(int id)=>!data.Five?Effects[id]:id switch{
            5=>"모든 작물의 성장 시간 10% 단축",
            12=>"주 방어 시설 내구도 36 증가",13=>"구덩이 사용 횟수 2회 · X 비용 1알 절약",
            14=>"반대편에도 주 방어 시설 설치",15=>"아침마다 방어 시설 내구도 회복",
            17=>"주 방어 시설을 친 적에게 반격",_=>Effects[id]};
        readonly int[] offered={-1,-1,-1};
        public int GiftId(int branch)=>State.Round?offered[branch]:branch*6+(State.Day-2)%6;
        bool PrepareGifts(){
            System.Array.Fill(offered,-1);
            for(int branch=0;branch<3;branch++){
                int start=(State.Survived/data.rounds.giftInterval+State.FarmSeed%6+branch)%6;
                for(int i=0;i<18;i++){
                    int group=(branch+i/6)%3;
                    int id=group*6+(start+i)%6;
                    if(State.Has(id) || System.Array.IndexOf(offered,id)>=0)continue;
                    offered[branch]=id;break;
                }
            }
            if(offered[0]>=0)return true;
            int extra=Mathf.RoundToInt(State.EstimatedHarvest*data.rounds.giftShare);
            State.Credit(State.AgeIndex,extra);
            Notice("모든 기술을 익혔어요.  "+data.crops[State.AgeIndex].name+"  +"+extra+"알",4);
            return false;
        }
        public string GiftLabel(int branch)
        {
            int id=GiftId(branch);
            if(id<0)return "남은 기술 없음";
            return GiftTitle(id)+"\n"+(State.Has(id)?"이미 보유  ·  낟알 4개 받기":GiftEffect(id));
        }
        internal void OfferGifts()
        {
            if(Gifts || State.Round && !PrepareGifts())return;
            Gifts=true;giftScale=Time.timeScale;
            Time.timeScale=0;J.Player.Guided=true;
        }
        public bool PickGift(int branch)
        {
            if(!Gifts || branch<0 || branch>=3)return false;
            int id=GiftId(branch);
            if(id<0 || State.Round && State.Has(id))return false;
            bool owned=State.Has(id);
            if(owned)State.Credit(State.AgeIndex,4);
            else State.Rewards[id]=1;
            Choices++;
            J.Player.Guided=false;Gifts=false;Time.timeScale=giftScale;
            Emit(Chirp.Reward);Notice(owned?"이미 익힌 기술  ·  낟알 4개":GiftTitle(id)+"  ·  "+GiftEffect(id));
            PauseForAge();SaveDawn();
            return true;
        }
        bool RewardInput(Keyboard kb)
        {
            if(!Gifts)return false;
            if(kb!=null){
                if(FarmInput.Left || kb.digit1Key.wasPressedThisFrame)PickGift(0);
                else if(FarmInput.Up || kb.digit2Key.wasPressedThisFrame)PickGift(1);
                else if(FarmInput.Right || kb.digit3Key.wasPressedThisFrame)PickGift(2);
            }
            return true;
        }
        internal void Repair()
        {
            if(!State.Has(15))return;
            for(int i=0;i<4;i++)if(State.wall[i]>0)
                State.wall[i]=Mathf.Min(WallLife,State.wall[i]+24);
        }
        int WallLife=>(data.Five && State.AgeIndex==2?119:48+4*State.AgeIndex)+(State.Has(12)?36:0);
    }
    public partial class ForestHud
    {
        UnityEngine.UI.Image awards;
        UnityEngine.UI.Text[] giftCards,giftNames;
        UnityEngine.UI.Text giftGuide;
        void DrawGifts(FarmWatch w)
        {
            if(!w.Gifts){if(awards)awards.gameObject.SetActive(false);return;}
            if(!awards){
                awards=Element<UnityEngine.UI.Image>("Pick one",root,Vector2.zero,new(5000,5000));
                awards.color=new Color(.01f,.026f,.018f,.76f);
                Caption(awards.transform,new(0,223),new(1060,71),Milk,38).text="아침이 밝았습니다";
                Caption(awards.transform,new(0,156),new(1060,45),Moss,23).text="오늘부터 농장에 남을 기술 하나를 고르세요";
                giftCards=new UnityEngine.UI.Text[3];giftNames=new UnityEngine.UI.Text[3];
                for(int i=0;i<3;i++){
                    var panel=Plate("Technique",awards.transform,new((i-1)*480,-22),new(450,235),new Color(.101f,.137f,.097f,.98f));
                    giftNames[i]=Caption(panel.transform,new(0,63),new(412,45),Amber,25);giftNames[i].text=new[]{"1   농사","2   전투","3   시설"}[i];
                    giftCards[i]=Caption(panel.transform,new(0,-27),new(424,119),Milk,23);
                    giftCards[i].lineSpacing=1.5f;
                }
                giftGuide=Caption(awards.transform,new(0,-219),new(1190,42),Milk,21);
            }
            giftGuide.text=FarmInput.UsingPad?"방향 패드     ← 농사      ↑ 전투      → 시설     ·     보유한 기술은 4알로 바뀝니다":
                "숫자 키로 선택    ·    이미 익힌 기술은 낟알 4개로 바뀝니다";
            if(w.State.Round){
                for(int i=0;i<3;i++){
                    int id=w.GiftId(i);giftNames[i].text=id<0?"":(i+1)+"   "+new[]{"농사","전투","시설"}[id/6];
                }
                giftGuide.text=(FarmInput.UsingPad?"방향 패드    ←   ↑   →":"1    2    3")+"    선택       ·       다음 밤    "+w.TonightLabel;
            }
            awards.gameObject.SetActive(true);awards.transform.SetAsLastSibling();
            for(int i=0;i<3;i++)giftCards[i].text=w.GiftLabel(i);
        }
    }
}
