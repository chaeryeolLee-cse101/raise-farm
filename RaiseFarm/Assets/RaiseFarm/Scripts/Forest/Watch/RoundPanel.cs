using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public partial class ForestHud
    {
        bool atGranary,wasNight;
        int shownDay;
        Image raidStrip,leaderStrip,leaderHealth;
        Text raidCopy,leaderCopy;
        void RoundLayout()
        {
            var clock=(RectTransform)dayLabel.transform.parent;
            clock.sizeDelta=new(600,74);
            dayLabel.rectTransform.sizeDelta=new(580,56);
            dayLabel.fontSize=32;
            scoreLine.gameObject.SetActive(false);
            bank.fontSize=21;
            // Keep the sky and sunlit beds from washing out the narrow strokes.
            var backing=new Color(.032f,.054f,.049f,.928f);
            feed.transform.parent.GetComponent<Image>().color=backing;
            prompt.color=backing;
            sign.color=new Color(backing.r,backing.g,backing.b,.952f);
            raidStrip=Plate("Arrival",root,new(0,-121),new(606,44),new Color(.114f,.048f,.021f,.92f));
            Anchor(raidStrip,.5f,1);
            raidCopy=Caption(raidStrip.transform,Vector2.zero,new(596,44),Amber,23);
            leaderStrip=Plate("Leader",root,new(0,-183),new(478,59),new Color(.15f,.042f,.017f,.93f));
            Anchor(leaderStrip,.5f,1);
            leaderCopy=Caption(leaderStrip.transform,new(0,5),new(470,43),Milk,22);
            leaderHealth=Board(leaderStrip.transform,"Life",-202,-16,404,6,Cinder);
            leaderHealth.rectTransform.pivot=new(0,.5f);
        }
        void ShowRound(FarmWatch w,int seconds)
        {
            var s=w.State;
            dayLabel.text=s.Day+"일째   ·   "+s.Age.name+" 시대";
            task.text=(s.Dark?"밤":s.AtGate?"새벽":w.Alert?"해질녘":"낮")+"    "+
                (w.Rush?"총돌진":(seconds/60)+"분 "+(seconds%60).ToString("D2")+"초")+"     "+(s.Dark?w.Forecast:"오늘 밤  "+w.Forecast);
            bank.text=w.StockLine+"     체력 "+s.Health+"    저장고 "+s.Integrity;
            bank.color=w.DepotInDanger?Cinder:Milk;
            int near=w.Best-s.Survived;
            if(near>0 && near<=2 && !s.Dark)feed.text="최고 기록까지 "+near+"일    ·    밭 "+s.farm.Land+"칸";
            if(!s.Dark && s.AtGate)feed.text="막아 낸 밤    "+s.Survived+"일";
            if(s.Dark)feed.text=(w.Armed?w.ToolName+" +"+s.Forge:"맨손")+"   ·   "+w.EnRoute+"명 남음    F 식사";
        }
        void RoundAlert(FarmWatch w,bool quiet)
        {
            var s=w.State;
            string note=w.NextAttack;
            if(w.DepotInDanger && note.Length==0)note=s.Dark?"저장고 위험    ·    내구도 "+s.Integrity:"저장고 위험    ·    저장고를 보고 E로 수리";
            if(!s.Dark && s.Tonight.special!=SpecialNight.None && note.Length==0){
                note=w.Forecast+"   ·   "+(s.Tonight.special switch {
                    SpecialNight.Fog=>"안개 속에서 적이 빨라져요",
                    SpecialNight.Rain=>"횃불로 쫓는 거리가 줄어요",
                    SpecialNight.OneGate=>s.Tonight.Directions(0,new[]{"북쪽","동쪽","남쪽","서쪽"})+"에서만 와요",
                    SpecialNight.Hungry=>"밭부터 지키세요",
                    _=>"막으면 오늘 수확의 절반을 더 받아요"
                });
            }
            bool leader=w.Leader && !w.Leader.Dead && w.Leader.gameObject.activeInHierarchy;
            raidStrip.gameObject.SetActive(!quiet && note.Length>0);
            if(raidStrip.gameObject.activeSelf){
                raidCopy.text=FarmInput.Hints(note);
                forecast.gameObject.SetActive(false);
            }
            leaderStrip.gameObject.SetActive(!quiet && s.Dark && leader);
            if(leaderStrip.gameObject.activeSelf){
                leaderCopy.text=w.LeaderName+"     "+w.Leader.hp+" / "+w.Leader.maxHp;
                leaderHealth.rectTransform.sizeDelta=new(404*w.Leader.Fraction,6);
                lesson.gameObject.SetActive(false);
            }
            if(s.AtGate)lesson.gameObject.SetActive(false);
        }
    }
}
