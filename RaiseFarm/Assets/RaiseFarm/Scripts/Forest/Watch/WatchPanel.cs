using UnityEngine;
using UnityEngine.UI;
using static RaiseFarm.Forms;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public partial class ForestHud
    {
        Text dayLabel,feed,how,bank,techText;
        Image lesson,forecast;
        Text skyText;
        Image scoreLine,timeLine,shade,watchHelp;
        readonly Image[] enemyMarks=new Image[12];
        readonly Text[] enemyText=new Text[12];
        float refreshWatch;
        bool atStation;
        static readonly Color Moss=Ink(0xb8e3a4),Cinder=Ink(0xffa278);
        void CreateWatch()
        {
            var panel=new Color(.032f,.054f,.049f,.82f);
            shade=Element<Image>("Impact",root,Vector2.zero,new(4500,3100));
            shade.transform.SetAsFirstSibling();
            var sun=Plate("Watch",root,new(0,-58),new(425,58),panel);
            Anchor(sun,.5f,1);
            dayLabel=Caption(sun.transform,new(0,4),new(425,42),Milk,22);
            timeLine=Plate("Time left",sun.transform,new(-175,-19),new(350,3),Amber);
            timeLine.rectTransform.pivot=new(0,.5f);
            forecast=Plate("Weather",root,new(0,-115),new(463,42),panel);
            Anchor(forecast,.5f,1);
            skyText=Caption(forecast.transform,Vector2.zero,new(456,40),Milk,20);
            var stock=Plate("Larder",root,new(-274,-57),new(478,58),panel);
            Anchor(stock,1,1);
            bank=Caption(stock.transform,Vector2.zero,new(476,52),Milk,22);
            var point=Plate("Guard",root,new(265,-120),new(452,44),Fern);
            Anchor(point,0,1);feed=Caption(point.transform,Vector2.zero,new(450,42),Milk,20);
            scoreLine=progress;
            direction.rectTransform.sizeDelta=new(1160,50);
            task.transform.parent.GetComponent<Image>().color=panel;
            land.transform.parent.gameObject.SetActive(false);recipe.transform.parent.gameObject.SetActive(false);
            comparison.transform.parent.gameObject.SetActive(false);
            badge.rectTransform.anchoredPosition=new(-200,-120);
            badge.rectTransform.sizeDelta=new(338,43);
            watchHelp=Plate("Field manual",root,new(0,0),new(870,650),new Color(.023f,.045f,.046f,.968f));
            how=Caption(watchHelp.transform,Vector2.zero,new(805,610),Milk,25);
            how.alignment=TextAnchor.MiddleLeft;
            how.lineSpacing=1.27f;
            for(int i=0;i<enemyMarks.Length;i++){
                var mark=Plate("Raid bearing",root,Vector2.zero,new(126,31),new Color(.09f,.032f,.014f,.74f));
                enemyMarks[i]=mark;enemyText[i]=Caption(mark.transform,Vector2.zero,new(126,31),Cinder,17);
                mark.gameObject.SetActive(false);
            }
            watchHelp.gameObject.SetActive(false);
            lesson=Plate("First use",root,new(0,-170),new(878,46),panel);
            Anchor(lesson,.5f,1);
            coach=Plate("First night",root,new(0,-230),new(990,48),panel);Anchor(coach,.5f,1);
            coachCopy=Caption(coach.transform,Vector2.zero,new(964,46),Amber,22);
            techText=Caption(lesson.transform,Vector2.zero,new(850,44),Moss,21);
        }
        Image front;
        Text frontTitle,frontDetail,frontKeys,frontHint;
        void Title(FarmWatch w)
        {
            if(!front){
                front=Element<Image>("Farm session",root,Vector2.zero,new(5000,5000));
                front.color=new Color(.015f,.042f,.034f,.54f);
                var paper=Plate("Evening ledger",front.transform,new(0,0),new(822,496),new Color(.055f,.086f,.064f,.96f));
                frontTitle=Caption(paper.transform,new(0,135),new(790,90),Milk,52);
                frontDetail=Caption(paper.transform,new(0,43),new(758,65),Moss,25);
                frontKeys=Caption(paper.transform,new(0,-56),new(776,85),Amber,28);
                frontHint=Caption(paper.transform,new(0,-147),new(770,64),Milk,20);
            }
            front.gameObject.SetActive(true);front.transform.SetAsLastSibling();
            frontTitle.text=w.ConfirmNew?"새 농장을 시작할까요?":w.data.Five?"레이즈 팜   ·   라운드 생존":"레이즈 팜";
            frontDetail.text=w.ConfirmNew?(w.HasContinue?"지금까지의 농장 기록을 새 기록으로 바꿉니다.":"첫날 아침부터 시작합니다."):
               w.State.Round?"돌과 나무에서 청동까지    ·    최고 기록  "+w.Best+"일":"낮에는 농사를, 밤에는 농장 방어를    ·    끝없는 밤 최고 "+w.Best+"일";
            frontKeys.text=w.ConfirmNew?"Enter   시작하기          Esc   돌아가기":
                (w.HasContinue?"Enter   이어하기            ":"")+"N   새로 시작";
            if(FarmInput.UsingPad)frontKeys.text=w.ConfirmNew?"A   시작하기          B   돌아가기":
                (w.HasContinue?"A   이어하기            ":"")+"Y   새로 시작";
            frontHint.text=string.IsNullOrEmpty(w.ArchiveHint)?(w.State.Round?"아침과 해질녘에 저장해요. 체력이나 저장고가 0이면 농장이 끝나요.":"매일 아침과 시대가 바뀔 때 자동으로 저장됩니다."):w.ArchiveHint;
        }
        void WatchOverlay(FarmWatch w)
        {
            if(w.AtTitle){
                if(!front)for(int i=0;i<root.childCount;i++)root.GetChild(i).gameObject.SetActive(false);
                Title(w);return;
            }
            if(front && front.gameObject.activeSelf){
                front.gameObject.SetActive(false);
                task.transform.parent.gameObject.SetActive(true);
            }
            QuietHud(w.Paused || w.EndScreen || w.Presenting || w.Gifts || w.AtBench);
            if(DrawBench(w))return;
            if(DrawEnding(w) || DrawEra(w))return;
            DrawGifts(w);if(w.Gifts || PauseScreen(w))return;
            if(!dayLabel){CreateWatch();if(w.State.Round)RoundLayout();}
            ShowJournal();
            var s=w.State;
            if(path.BookOpen)era.text=s.Age.name+" 시대";
            var d=w.data;
            var j=path;
            bool bookOpen=j.BookOpen;
            bool help=w.Help && !bookOpen;
            bool quiet=bookOpen || help;
            forecast.gameObject.SetActive(!quiet && s.Weather!=FieldWeather.Clear);
            if(forecast.gameObject.activeSelf)skyText.text=w.SkyLabel;
            Toast(w,quiet);
            watchHelp.gameObject.SetActive(help);
            bool learning=w.Lesson<5 && !s.Dark;
            coach.gameObject.SetActive(!quiet && (learning || w.Warning));
            if(coach.gameObject.activeSelf)coachCopy.text=w.Warning?"밤까지 "+CeilToInt(s.Remaining)+"초     "+w.Forecast+"    저장고로 돌아오세요.":FarmInput.Hints(w.LessonText);
            bool learn=Time.time<w.TechniqueUntil;
            bool tactics=s.Dark && !w.Calm && s.Remaining>d.nightSeconds-7;
            bool build=!s.Dark && (w.Alert || Vector3.Distance(path.transform.position,w.depot.position)<2.25f ||
                (s.Day==1 && s.Remaining<97 && s.Remaining>89));
            lesson.gameObject.SetActive(!quiet && (tactics || !s.Dark && (learn || build)));
            if(lesson.gameObject.activeSelf){
                techText.text=tactics?w.DefenceTip:learn?w.Tip:
                    w.data.Five?w.BuildHint:w.SideName+"    Z 울타리 "+s.BuildCost(false)+"알    X 덫 "+s.BuildCost(true)+"알    저장고를 중심으로 설치";
                techText.text=FarmInput.Hints(techText.text);
            }
            if(help)
            {
                how.text="<color=#FFD394><b>내 농장   /   "+s.Age.name+" 시대</b></color>     H  닫기\n"+
                (d.Five?"1   농사 도구 들기·넣기   ·   밭에서 왼쪽 길게   ·   Q 씨앗 변경\n":"1   농사    밭을 보고 왼쪽 길게  ·  Q  씨앗 변경\n")+
                "흙 파기 → 심기 → 덮기 → 물 주기 → 수확\n"+
                "물은 개울에서 왼쪽 길게  ·  2  표시한 나무 베기\n"+
                "E  재료 줍기   Tab  수첩과 일시 정지   C  도구 제작\n"+
                "G  다음 시대   R  무기 강화   F  식사 "+d.mealCost+"알\n"+
                "수확으로 점수를 모으세요. 낟알을 써도 점수는 남아요.\n"+
                "저장고 기준 내 방향  Z 울타리 "+s.BuildCost(false)+"알   X 덫 "+s.BuildCost(true)+"알\n"+
                "N 해질녘  3 무기  왼쪽 공격  오른쪽 방어  맞기 직전 받기\n"+
                "C 길게 방패 깨기   Ctrl 피하기   기계는 위쪽 약점\n"+
                "밤에는 저장고와 내 몸을 지키세요. 새벽에 회복합니다.\n"+
                "<color=#BDDCA8>"+w.Forecast+"    "+s.Age.threat+"    "+s.Wave+"기    도움말을 보는 동안에도 시간이 흘러요.</color>";
                if(w.data.Five)how.text=w.FiveHelp;
                how.fontSize=FarmInput.UsingPad?23:25;
                how.text=FarmInput.UsingPad?"<color=#FFD394><b>게임패드     ·     RS 닫기</b></color>\n\n"+FarmInput.PadHelp+"\n\n흙 파기 → 심기 → 덮기 → 물 주기 → 수확":FarmInput.Hints(how.text);
            }
            night.enabled=false;
            shade.color=new Color(.72f,.11f,.04f,w.HitFlash*.24f);
            bool focus=j.contactWeight>.08f;
            dot.gameObject.SetActive(!quiet && !focus);
            border.gameObject.SetActive(!quiet && !focus);
            dot.color=w.Armed?(w.Sighted?Cinder:Milk):j.Facing&&j.Near?Amber:Milk;
            dot.rectTransform.sizeDelta=Vector2.one*(7+w.Cross*14);
            scoreLine.rectTransform.sizeDelta=new Vector2(380*(s.Final?1:Clamp01((float)s.Score/s.Age.target)),4);
            var fraction=s.Remaining/(s.Dark?(w.Calm?Min(12,d.nightSeconds):d.nightSeconds):d.daySeconds);
            timeLine.rectTransform.sizeDelta=new Vector2(350*Clamp01(fraction),3);
            timeLine.color=w.Alert||s.Dark?Cinder:w.InkColor;
            scoreLine.color=w.InkColor;
            task.color=Color.Lerp(w.InkColor,Color.white,w.Flash);
            bool station=w.FacingBench;
            if(Time.unscaledTime>=refreshWatch || station!=atStation || s.Round && (w.AtStore!=atGranary || s.Dark!=wasNight || s.Day!=shownDay || s.AtGate))
            {
                atStation=station;atGranary=w.AtStore;wasNight=s.Dark;shownDay=s.Day;
                refreshWatch=Time.unscaledTime+.09f;
                task.text=s.Age.name+" 시대     "+(s.Final?"누적 "+s.Total+"점":"발전 "+s.Score+(s.CanAdvance?"    G  발전":s.AwaitingScout?"   밤의 예고":"    "+Max(0,s.Age.target-s.Score)+"점 남음"));
                int sec=CeilToInt(s.Remaining);
                dayLabel.text=s.Day+"일째   "+(s.Dark?"밤  "+(s.LastRaid?"대습격 "+Max(1,w.SiegePart)+"/3":w.Forecast):w.Alert?"해질녘":"낮")+"   "+(sec/60)+"분 "+(sec%60).ToString("D2")+"초";
                bank.text=(d.Five?w.StockLine:"낟알 "+s.Food)+"    체력 "+s.Health+"    저장고 "+s.Integrity;
                feed.text=s.Dark?(d.Five?w.ToolName:s.Age.weapon)+" +"+s.Forge+"   ·   "+(w.Calm?"휴식":w.EnRoute+"기 남음   F  회복"):
                    "밭 "+j.Rules.Land+"칸   ·   "+d.crops[s.Seeds].name+"   ·   물 "+(w.Irrigated?"자동":j.WaterLeft+"회")+"   ·   H 도움말  J 도전";
                if(s.Round)ShowRound(w,sec);
                task.text=FarmInput.Hints(task.text);
                feed.fontSize=FarmInput.UsingPad?18:20;
                feed.text=FarmInput.Hints(feed.text);
                string info=w.Away?"일시 정지    화면 클릭   계속하기":j.Action;
                if(!w.Away && atGranary)info=s.Missing>0?"E    저장고 수리   +"+Min(s.Missing,d.rounds.repairAmount)+"    ·    작물 "+s.MendingCost+"알":"저장고   내구도 "+s.Integrity+" / "+d.baseLife;
                if(!w.Away && station)info="E   제작대     무기 만들기 · 강화";
                if(!w.Away && !w.Armed && !w.Axing && j.Progress>0)info+="    "+RoundToInt(j.Progress*100)+"%";
                if(s.AtGate)info="G    청동 시대로 발전";
                info=FarmInput.Hints(info);
                if(hint.text!=info){hint.text=info;prompt.rectTransform.sizeDelta=new(hint.preferredWidth+54,53);}
                string detail=Time.time<w.MessageUntil?w.Message:j.ThoughtNow;
                if(d.Five && s.Dark && detail.Length==0)detail=s.Final?w.SideName+"    Z  대포  "+w.ChargesLeft+"발    ·    3 장도    4 총    5 화약통":w.DefenceTip;
                if(detail.Length==0 && !s.Dark && w.Armed)detail=(d.Five?w.ToolName:s.Age.weapon)+"  +"+s.Forge+"    공격력 "+s.Damage+"    1  농사    2  개간";
                if(detail.Length==0 && game.Hints)
                    detail=s.Dark?(w.Calm?"하늘이 밝아질 때까지 쉬어 가자.":s.Age.threat+"    붉은 표식이 공격할 때 정면을 막으세요."):
                        w.Alert?w.Forecast+"    "+s.Age.threat+(d.Five?"   ·   3 · 4 · 5  무기 선택":"   ·   해가 지면 무기를 듭니다"):
                        "오늘 밤  "+w.Forecast+"     "+s.Age.threat+"    "+(d.Five?"제작대에서 강화":s.Cost>0?"R  강화 "+s.Cost+"알":"강화 완료")+"    N  해질녘";
                if(s.AtGate)detail="아홉 번째 밤을 버텼어요.    새 농기구와 콩 씨앗을 받으세요.";
                direction.text=FarmInput.Hints(detail);
                sign.rectTransform.sizeDelta=new(direction.preferredWidth+58,49);
                // Leave the lower centre clear for the spear and the return cut.
                float margin=((RectTransform)root).rect.width*.5f-40;
                float Inset(Image plate)=>d.Five && w.Armed?Min(0,plate.rectTransform.sizeDelta.x*.5f-margin):0;
                sign.rectTransform.anchoredPosition=new(Inset(sign),142);
                prompt.rectTransform.anchoredPosition=new(Inset(prompt),79);
            }
            if(s.Round)RoundAlert(w,quiet);
            sign.gameObject.SetActive(!quiet && !focus && direction.text.Length>0);
            prompt.gameObject.SetActive(!quiet && !focus && hint.text.Length>0);
            badge.gameObject.SetActive(!quiet && !s.Dark && game.Hints);
            var cam=game.Player.Eye;
            int bed=learning && !w.Armed && !w.Axing && !w.Warning?w.GuideBed:-1;
            bool guide=!quiet && !focus && game.Hints && (bed>=0 || w.Axing || (!w.Armed && (j.Row<0 || j.Refill)) || s.Dark);
            if(station || atGranary || s.AtGate || s.Round && w.Axing && !s.Dark)guide=false;
            goal.gameObject.SetActive(guide);
            if(guide)
            {
                var target=s.Dark?w.depot.position+Vector3.up*1.13f:bed>=0 && !(w.Lesson==2 && j.WaterLeft==0)?j.beds[bed].transform.position+Vector3.up*.18f:j.Target;
                var v=cam.WorldToViewportPoint(target);
                bool side=v.z<=0 || v.x<.05f || v.x>.95f;
                bool left=Vector3.Dot(cam.transform.right,target-cam.transform.position)<0;
                heading.text=side?(left?"◀":"▶"):s.Dark?"집":"◆";
                goal.rectTransform.anchorMin=goal.rectTransform.anchorMax=new Vector2(side?(left?.045f:.955f):v.x,side?.5f:Clamp(v.y,.19f,.72f));
            }
            int n=0,atLeft=0,atRight=0;
            if(!quiet && s.Dark && s.Round)n=ArrangeBearings(cam,w);
            else if(!quiet && s.Dark)foreach(var e in w.Enemies)
            {
                if(!e.gameObject.activeSelf || e.Dead || n==enemyMarks.Length)continue;
                var p=cam.WorldToViewportPoint(e.Aim+Vector3.up*(e.Beast?.53f:.93f));
                bool off=p.z<.04f || p.x<.04f || p.x>.96f;
                bool left=Vector3.Dot(cam.transform.right,e.Aim-cam.transform.position)<0;
                var ui=enemyMarks[n];ui.gameObject.SetActive(true);
                ui.rectTransform.anchorMin=ui.rectTransform.anchorMax=new Vector2(off?(left?.044f:.956f):p.x,off?.31f+.043f*(left?atLeft++:atRight++):Clamp(p.y,.18f,.79f));
                enemyText[n].text=(off?(left?"◀ ":"▶ "):"")+(e.role!=null?e.role.Badge(e.wind>0,e.retreat):e.wind>0?"위험":e.retreat?"도주":e.Shielded?"방패":RoundToInt(100*e.Fraction)+"%");
                enemyText[n].color=e.wind>0?Color.white:Cinder;
                ui.color=e.wind>0 || e.fire>0?new Color(.71f,.16f,.044f,.95f):new Color(.092f,.04f,.026f,.79f);
                n++;
            }
            for(;n<enemyMarks.Length;n++)enemyMarks[n].gameObject.SetActive(false);
        }
        // Keep every warning, including off-screen attackers. Reserve projected faces before
        // placing any text, so a later visitor can't have its eyes covered by an earlier tag.
        readonly Rect[] faces=new Rect[12],plates=new Rect[12];
        readonly Raider[] onField=new Raider[12];
        readonly string[] localTag=new string[12];
        readonly int[] bearingSide=new int[12];
        readonly float[] bearingWidth=new float[12];
        Vector2 bearingSize;
        float bearingAspect;
        void OnEnable()=>Canvas.preWillRenderCanvases+=RefreshBearings;
        void OnDisable()=>Canvas.preWillRenderCanvases-=RefreshBearings;
        // The display and CanvasScaler can resize after the camera's LateUpdate.
        // Reproject only on a change. Normal frames re-use the current layout.
        void RefreshBearings()
        {
            if(!root || !enemyMarks[0] || !enemyMarks[0].gameObject.activeInHierarchy || !path)return;
            var w=path.watch;
            if(!w || w.State==null || !w.State.Round || !w.State.Dark)return;
            var cam=game.Player.Eye;
            if(cam && (bearingSize!=((RectTransform)root).rect.size || !Approximately(cam.aspect,bearingAspect)))
                ArrangeBearings(cam,w);
        }
        int ArrangeBearings(Camera cam,FarmWatch w)
        {
            int count=0;
            var size=((RectTransform)root).rect.size;
            bearingSize=size;bearingAspect=cam.aspect;
            float sx=Max(1,size.x),sy=Max(1,size.y);
            var eye=cam.transform;
            foreach(var e in w.Enemies){
                if(!e || !e.gameObject.activeInHierarchy || e.Dead)continue;
                if(count==onField.Length)break;
                int n=count++;
                onField[n]=e;
                var mesh=e.head.GetComponent<MeshRenderer>();
                var head=mesh?mesh.bounds:new Bounds(e.head.position,Vector3.one*.34f);
                var c=cam.WorldToViewportPoint(head.center);
                var ext=head.extents;
                var hi=cam.WorldToViewportPoint(head.center+eye.right*Max(ext.x,ext.z)+eye.up*ext.y);
                float dx=Abs(hi.x-c.x)*sx+6,dy=Abs(hi.y-c.y)*sy+6;
                faces[n]=c.z<=.04f?new Rect(-200,-200,0,0):new Rect(c.x*sx-dx,c.y*sy-dy,dx*2,dy*2);
            }

            int atLeft=0,atRight=0;
            for(int n=0;n<count;n++){
                var e=onField[n];
                var p=cam.WorldToViewportPoint(e.Aim);
                bool off=p.z<.04f || p.x<.04f || p.x>.96f;
                bool left=Vector3.Dot(eye.right,e.Aim-eye.position)<0;
                var tag=enemyMarks[n];var copy=enemyText[n];tag.gameObject.SetActive(true);
                string warning=e.retreat?"도주":e.fire>0?"밭 공격":e.wind>0?"위험":e.leader?w.LeaderName:e.role.line==RaidRole.Howler?"울음 늑대":e.role.title;
                int side=off?(left?-1:1):0;
                if(localTag[n]!=warning || bearingSide[n]!=side){
                    localTag[n]=warning;bearingSide[n]=side;
                    copy.fontSize=warning.Length>5?16:18;
                    copy.text=off?(left?"◀ ":"▶ ")+warning:warning;
                    bearingWidth[n]=Max(62,Ceil(copy.preferredWidth)+24);
                    tag.rectTransform.sizeDelta=copy.rectTransform.sizeDelta=new Vector2(bearingWidth[n],32);
                }
                copy.color=e.wind>0?Color.white:Cinder;
                tag.color=e.wind>0 || e.fire>0?new Color(.68f,.122f,.044f,.96f):new Color(.076f,.039f,.026f,.87f);
                float width=bearingWidth[n];
                var face=faces[n];
                float x=off?(left?27+width*.5f:sx-27-width*.5f):face.center.x;
                float y=off?.30f*sy+41*(left?atLeft++:atRight++):face.yMax+20.5f;
                var r=FindLabel(n,count,x,y,width,sx,sy);
                plates[n]=r;
                tag.rectTransform.anchorMin=tag.rectTransform.anchorMax=new Vector2(r.center.x/sx,r.center.y/sy);
            }
            return count;
        }
        Rect FindLabel(int n,int count,float x,float y,float width,float sx,float sy)
        {
            // Try the nearest spot above the head first, then the flanks for a close enemy.
            const float height=32,step=46;
            float left=width*.5f+16,right=sx-left,bottom=.19f*sy,top=sy-244;
            y=Clamp(y,bottom,top);
            x=Clamp(x,left,right);
            Rect box=default;
            bool Free(float atX,float atY){
                if(atY<bottom || atY>top)return false;
                box=new Rect(Clamp(atX,left,right)-width*.5f,atY-height*.5f,width,height);
                Rect space=new Rect(box.x-6,box.y-9,width+12,height+18);
                for(int j=0;j<count;j++){
                    // The face bounds already include six pixels of padding.
                    // A centred plate gets a second gap of at least four pixels.
                    // Applying the extra nine-pixel margin here displaced every name.
                    if(j==n && box.yMin>=faces[n].yMax+4)continue;
                    if(space.Overlaps(faces[j]))return false;
                }
                for(int j=0;j<n;j++)if(space.Overlaps(plates[j]))return false;
                if(box.Overlaps(new Rect(sx*.5f-14,sy*.5f-14,28,28)))return false;
                return true;
            }
            if(Free(x,y))return box;
            // Search a small grid around the projected head. Minimise displacement
            // in screen space, with a modest preference for labels above the head.
            Rect best=default;
            float bestScore=float.PositiveInfinity;
            for(int row=-4;row<=5;row++){
                float v=step*row,vertical=v*v*(row<0?1.25f:1);
                if(vertical>=bestScore || y+v>top || y+v<bottom)continue;
                for(int col=-6;col<=6;col++){
                    float u=41*col;
                    float cost=vertical+u*u;
                    if(cost>=bestScore || !Free(x+u,y+v))continue;
                    bestScore=cost;best=box;
                }
            }
            if(!float.IsPositiveInfinity(bestScore))return best;
            for(float h=top;h>=bottom;h-=step)
                for(float d=0;d<=sx;d+=width+10)
                    if(Free(x-d,h) || Free(x+d,h))return box;
            return box;
        }
    }
}
