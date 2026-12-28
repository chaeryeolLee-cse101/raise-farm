using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        internal static readonly string[] MedalNames={
            "첫 이삭","익숙해진 손","가득 찬 곳간","숲에 난 틈","아홉 고랑",
            "구리빛 아침","불과 쇠","물길을 따라","증기와 바퀴","넓어진 들판","빛으로 키운 곡식",
            "날을 벼리다","첫 울타리","발목을 잡다","첫 저지","한 박자 먼저",
            "무사한 새벽","나의 방식","일곱 시대의 농장","길어진 밤"
        };
        internal static readonly string[] MedalNotes={
            "첫 수확 하기","열 번 수확하기","한 농장에서 총 1,000알 거두기","네 번째 밭 열기","아홉 칸 모두 열기",
            "청동기 진입","철기 진입","중세 진입","산업 시대 진입","현대 진입","미래 진입",
            "무기 처음 강화하기","울타리 세우기","덫 설치하기","습격자 한 기 쓰러뜨리기","받아치기 성공하기",
            "첫 습격 막기","밤을 넘기고 보상 고르기","마지막 대습격 막기","끝없는 밤 2회 연속 막기"
        };
        internal string MedalTitle(int i)=>State.Round && i==18?"두 시대의 수호자":!data.Five?MedalNames[i]:i switch{
            7=>"물레방아와 쇠뇌",8=>"첫 총성",9=>"먼저 알아챈 위협",10=>"다섯 번의 새벽",
            12=>"첫 방어 시설",13=>"두 번째 방책",18=>"다섯 시대의 농장",_=>MedalNames[i]};
        internal string MedalNote(int i)=>State.Round && i==18?"18번째 밤까지 방어":State.Round && i==19?"두 번째 밤까지 방어":
            State.Round && i>=6 && i<=8?"다음 시대 준비 중":!data.Five?MedalNotes[i]:i switch{
            5=>"청동 시대 진입",6=>"쇠 시대 진입",7=>"쇠뇌 시대 진입",8=>"화약과 총 시대 진입",
            9=>"다음 시대의 적 만나기",10=>"습격 다섯 번 막기",12=>"Z로 시설 짓기",13=>"X로 시설 짓기",_=>MedalNotes[i]};
        readonly Queue<int> newAwards=new();
        int medalBits;
        float toastUntil;
        public string NewMedal {get;private set;}="";
        public bool HasMedal(int index)=>(medalBits & (1<<index))!=0;
        public int MedalCount {
            get {
                int n=0;for(int i=0;i<20;i++)if(HasMedal(i))n++;
                return n;
            }
        }
        void Grant(int index,bool earned)
        {
            if(!earned || HasMedal(index))return;
            medalBits|=1<<index;
            newAwards.Enqueue(index);
        }
        void CheckMedals()
        {
            if(!started || AtTitle)return;
            var s=State;
            Grant(0,s.Reaped>=1);Grant(1,s.Reaped>=10);Grant(2,s.farm.Harvested>=1000);
            Grant(3,s.farm.Land>=4);Grant(4,s.farm.Land==9);
            for(int i=1;i<(data.Five?5:7);i++)Grant(4+i,s.AgeIndex>=i);
            if(data.Five){Grant(9,s.PreviewSeen || s.AgeIndex>0);Grant(10,s.Survived>=5);}
            Grant(11,s.Goods?.Improved??(s.Forge>0));Grant(12,WallsPlaced>0);Grant(13,SnaresPlaced>0);
            Grant(14,s.Kills>0);Grant(15,Parries>0);
            Grant(16,s.Survived>0);Grant(17,Choices>0);Grant(18,s.StoryWon);Grant(19,Best>=2);
        }
        void NotifyAchievements()
        {
            CheckMedals();
            if(Paused || AtTitle || Gifts || EndScreen || Presenting || J.BookOpen)return;
            if(Time.unscaledTime<toastUntil)return;
            NewMedal=newAwards.Count==0?"":MedalTitle(newAwards.Dequeue());
            if(NewMedal.Length>0)toastUntil=Time.unscaledTime+2.55f;
        }
    }
    public partial class ForestHud
    {
        Image medalPage,medalToast;
        Text medalTitle,toastText,medalKeys;
        readonly Text[] medals=new Text[20];
        int lastCount=-1;

        void Toast(FarmWatch w,bool quiet)
        {
            if(!medalToast){
                medalToast=Plate("Achievement",root,new(-258,-281),new(424,97),new Color(.028f,.074f,.061f,.97f));
                Anchor(medalToast,1,1);
                toastText=Caption(medalToast.transform,Vector2.zero,new(400,88),Milk,24);
            }
            medalToast.gameObject.SetActive(!quiet && w.NewMedal.Length>0);
            if(medalToast.gameObject.activeSelf)
                toastText.text="<color=#FFCC72>도전 과제 달성</color>\n"+w.NewMedal;
        }
        bool MedalPage(FarmWatch w)
        {
            if(w.Page!=FarmWatch.Sheet.Medals){
                if(medalPage && medalPage.gameObject.activeSelf)medalPage.gameObject.SetActive(false);
                return false;
            }
            if(pausePage)pausePage.gameObject.SetActive(false);
            if(!medalPage){
                medalPage=Element<Image>("Medals",root,Vector2.zero,new(4500,3100));
                medalPage.color=new Color(.015f,.035f,.027f,.65f);
                var board=Plate("Farm book",medalPage.transform,Vector2.zero,new(1492,887),new Color(.034f,.066f,.052f,.976f));
                medalTitle=Caption(board.transform,new(0,367),new(1320,70),Amber,39);
                for(int i=0;i<20;i++){
                    var strip=Plate("Goal "+i,board.transform,new(i<10?-351:351,285-64*(i%10)),new(683,57),
                        i%2==0?new Color(.16f,.223f,.169f,.52f):new Color(.056f,.092f,.077f,.7f));
                    medals[i]=Caption(strip.transform,new(3,0),new(643,55),Milk,22);
                    medals[i].alignment=TextAnchor.MiddleLeft;
                }
                medalKeys=Caption(board.transform,new(0,-376),new(1330,52),Moss,22);
            }
            medalKeys.text=FarmInput.Hints("농장을 새로 시작해도 달성 기록은 유지됩니다.       J  닫기       Esc  일시 정지");
            medalPage.gameObject.SetActive(true);medalPage.transform.SetAsLastSibling();
            int n=w.MedalCount;
            if(n!=lastCount){
                medalTitle.text="도전 과제       "+n+" / 20";
                for(int i=0;i<20;i++){
                    bool yes=w.HasMedal(i);
                    medals[i].text=(yes?"<color=#FFC76C>달성</color>":(i+1).ToString("D2"))+"     <b>"+w.MedalTitle(i)+"</b>      "+w.MedalNote(i);
                    medals[i].color=yes?Moss:Milk;
                }
                lastCount=n;
            }
            return true;
        }
    }
}
