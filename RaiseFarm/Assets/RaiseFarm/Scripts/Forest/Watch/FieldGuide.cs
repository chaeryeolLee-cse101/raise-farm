using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public AudioSource shoreBreak;
        public int Lesson {get;private set;}
        public bool Warning=>!State.Dark && State.Remaining<=10;
        int guideBed=2;
        public int GuideBed {
            get {
                var farm=State.farm;
                bool Needed(int i){
                    var p=farm.rows[i].Phase;
                    return Lesson switch{
                        0=>p==Phase.Ground,1=>p==Phase.Hollow,2=>p==Phase.Seeds || p==Phase.Buried,
                        3=>p==Phase.Ripe || p==Phase.Wet,_=>false};
                }
                if(Needed(guideBed))return guideBed;
                for(int i=0;i<farm.Land;i++)if(Needed(i))return i;
                return -1;
            }
        }
        public string LessonText {
            get {
                if(Lesson>=5 || State.Dark)return "";
                int b=GuideBed;
                return "첫날   "+(Lesson+1)+" / 5     "+(Lesson switch {
                    0=>"땅 파기    ◆ 빈 땅에 다가가 왼쪽을 길게 누르세요.",
                    1=>"씨앗    판 곳에서 왼쪽을 길게 눌러 씨를 심으세요.",
                    2=>b>=0 && State.farm.rows[b].Phase==Phase.Seeds?"물 주기 전    심은 씨 위에 흙을 덮으세요. 왼쪽 길게":
                        J.WaterLeft==0?"물 주기    개울에서 왼쪽을 길게 눌러 물을 뜨세요.":"물 주기    흙을 덮은 곳에 왼쪽을 길게 누르세요.",
                    3=>"수확    이삭이 여물면 왼쪽을 길게 눌러 거두세요.",
                    _=>State.Round?"첫 밤    저장고 뒤 제작대에서 E    ·    3 돌도끼    4 돌창":"첫 밤    저장고를 지키세요. 왼쪽은 공격, 오른쪽은 방어예요."
                })+"       T  건너뛰기";
            }
        }
        void TrackWork(int row,TaskId action)
        {
            if(Lesson>=4)return;
            if((Lesson==0 && action==TaskId.Dig)||(Lesson==1 && action==TaskId.Sow)||
               (Lesson==2 && action==TaskId.Water)||(Lesson==3 && action==TaskId.Reap)){
                Lesson++;guideBed=row;
                if(Lesson==2 && State.AgeIndex>=data.machineAge)Lesson++;
            }
        }
        public void SkipGuide(){if(Lesson>=5)return; Lesson=5;SaveNow();}
        public enum Sheet { Closed, Pause, Options, Keys, Medals, Ledger, Bind }
        public Sheet Page {get;private set;}
        public int Line {get;private set;}
        public bool Paused=>Page!=Sheet.Closed;
        float beforePause,beforeVolume;
        bool guidedBefore;
        internal void ApplyOptions(bool display=false)
        {
            var o=Options;
            AudioListener.volume=Clamp01(o.master);
            if(shoreBreak)shoreBreak.volume=o.fx;
            foreach(var a in GetComponentsInChildren<AudioSource>(true))
                a.volume=a==Theme?.42f*o.music:o.fx;
            J.Player.Sensitivity=Clamp(o.sensitivity,.2f,3);
            J.Player.Bob=o.bob;
#if !UNITY_EDITOR
            if(display)Screen.SetResolution(o.width,o.height,o.fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
#endif
        }
        void SetPage(Sheet next)
        {
            if(Page==Sheet.Closed){
                ResumeTime();beforePause=Time.timeScale;guidedBefore=J.Player.Guided;
                J.Player.Guided=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
            }
            if(Page==Sheet.Options || Page==Sheet.Bind)SaveNow();
            Page=next;Line=0;
            if(!Paused){
                J.Player.Guided=guidedBefore;Time.timeScale=beforePause;
                Cursor.lockState=CursorLockMode.Locked;
            }
        }
        public void MoveMenu(int by)
        {
            int count=Page==Sheet.Options?8:4;
            Line=(Line+count+by)%count;
        }
        public void SelectMenu()
        {
            if(Page==Sheet.Keys){bindNote="";SetPage(Sheet.Bind);return;}
            if(Page==Sheet.Options){SetPage(Sheet.Pause);return;}
            switch(Line){
                case 0:SetPage(Sheet.Closed);break;
                case 1:SetPage(Sheet.Options);break;
                case 2:SetPage(Sheet.Keys);break;
                case 3:
                    if(!SaveNow()){SetPage(Sheet.Closed);break;}
                    started=false;
#if UNITY_EDITOR
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(gameObject.scene.path,
                        new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.path);
#endif
                    break;
            }
        }
        public void Adjust(int by)
        {
            if(Page!=Sheet.Options)return;
            var o=Options;
            float delta=by*.1f;
            switch(Line){
                case 0:o.master=Clamp01(o.master+delta);break;
                case 1:o.music=Clamp01(o.music+delta);break;
                case 2:o.fx=Clamp01(o.fx+delta);break;
                case 3:o.sensitivity=Clamp(o.sensitivity+delta,.2f,3);break;
                case 4:o.width=Clamp(o.width+by*320,1280,1920);o.height=o.width*9/16;break;
                case 5:o.fullscreen=!o.fullscreen;break;
                case 6:o.shake=!o.shake;break;
                case 7:o.bob=!o.bob;break;
            }
            ApplyOptions(Line==4 || Line==5);
        }
        public void MenuKey(Key key)
        {
            if(Page==Sheet.Bind){BindKey(key);return;}
            if(key==Key.K){
                SetPage(Page==Sheet.Ledger?Sheet.Closed:Sheet.Ledger);return;
            }
            if(key==Key.J){
                SetPage(Page==Sheet.Medals?Sheet.Closed:Sheet.Medals);return;
            }
            if(key==Key.Escape){
                SetPage(Page==Sheet.Pause?Sheet.Closed:Sheet.Pause);return;
            }
            if(!Paused || Page==Sheet.Medals || Page==Sheet.Ledger)return;
            switch(key){
                case Key.UpArrow:MoveMenu(-1);break;
                case Key.DownArrow:MoveMenu(1);break;
                case Key.LeftArrow:Adjust(-1);break;
                case Key.RightArrow:Adjust(1);break;
                case Key.Enter:SelectMenu();break;
            }
        }
        static readonly Key[] menuKeys={Key.Escape,Key.K,Key.J,Key.UpArrow,Key.DownArrow,Key.LeftArrow,Key.RightArrow,Key.Enter};
        bool HandlePause(Keyboard kb)
        {
            if(J.BookOpen || kb==null)return Paused;
            if(Paused && (FarmInput.Back || FarmInput.Menu)){MenuKey(Key.Escape);return true;}
            if(Page==Sheet.Keys && FarmInput.OK)return true;
            if(Page==Sheet.Bind){
                foreach(var button in kb.allKeys)if(button.wasPressedThisFrame){BindKey(button.keyCode);break;}
                return true;
            }
            if(!Paused && FarmInput.Pressed(Key.T))SkipGuide();
            if(!Paused && !FarmInput.Pressed(Key.K) && !FarmInput.Pressed(Key.J) && !FarmInput.Pressed(Key.Escape))return false;
            foreach(var key in menuKeys)if(FarmInput.Pressed(key)){MenuKey(key);break;}
            return true;
        }
        internal string MenuCopy {
            get {
                var o=Options;
                string On(bool b)=>b?"켜짐":"꺼짐";
                string Row(int i,string t)=>Line==i?"<color=#FFCD79>▶    "+t+"</color>\n":"       "+t+"\n";
                string Volume(float v)=>RoundToInt(v*100)+"%";
                if(Page==Sheet.Ledger)return
                    "<color=#BFDEA8>"+State.Day+"일째    ·    "+State.Age.name+" 시대</color>\n\n"+
                    "총 수확        <b>"+State.farm.Harvested+"알</b>\n"+
                    "막아낸 밤        <b>"+State.Survived+"회</b>\n"+
                    "쓰러뜨린 적        <b>"+State.TotalDefeats+"기</b>\n\n"+
                    "<color=#FFCE79>"+(State.Round?"최고 기록  "+Best+"일":"누적 발전    "+State.Total+"점")+"         밭    "+State.farm.Land+"칸</color>";
                if(Page==Sheet.Keys && data.Five)return
                    "W A S D    이동     Shift 달리기    Space 점프\n"+
                    "1   밭일      Q 씨앗     2 나무     E 줍기\n"+
                    "3   근접     4 원거리     5 시대 장비\n"+
                    "왼쪽 사용      오른쪽 방어      Ctrl 피하기\n"+
                    "Z · X 시설     F 식사     E 제작대 · 수리\n"+
                    "G 발전     N 해질녘     C 제작 · 모아치기\n"+
                    "Tab 수첩    J 도전    K 통계    H 도움말\n"+
                    "T 안내 생략    Esc 멈춤    B 걸음 흔들림";
                if(Page==Sheet.Keys)return
                    "W A S D    이동       Shift    달리기       Space    점프\n"+
                    "1    농사       왼쪽 길게    밭일과 물 뜨기       Q    씨앗\n"+
                    "2    개간       왼쪽    나무 베기       E    줍기와 놓기\n"+
                    "3    무기       왼쪽    공격       오른쪽    막기와 받아치기\n"+
                    "Ctrl    피하기       C 길게    모아치기       F    식사\n"+
                    "Z    울타리       X    덫       R    강화       G    발전\n"+
                    "Tab    수첩       C    제작       N    해질녘       H    도움말\n"+
                    "T    안내 건너뛰기       Esc    멈춤       B    걸음 흔들림";
                if(Page==Sheet.Options)return
                    Row(0,"전체 음량     "+Volume(o.master))+Row(1,"음악     "+Volume(o.music))+
                    Row(2,"효과음     "+Volume(o.fx))+Row(3,"마우스 민감도     "+o.sensitivity.ToString("F1"))+
                    Row(4,"해상도     "+o.width+" × "+o.height)+Row(5,"전체 화면     "+On(o.fullscreen))+
                    Row(6,"화면 흔들림     "+On(o.shake))+Row(7,"걸음 흔들림     "+On(o.bob));
                return Row(0,"계속")+Row(1,"설정")+Row(2,"조작 키")+Row(3,"저장하고 나가기");
            }
        }
    }

    public partial class ForestHud
    {
        Image pausePage,coach;
        Text pageTitle,menuCopy,pageKeys,coachCopy;
        bool quietHud;
        void QuietHud(bool quiet)
        {
            if(quietHud==quiet)return;
            quietHud=quiet;
            foreach(Transform child in root){
                if((workMenu && child==workMenu.transform)||(workSteps && child==workSteps.transform)||
                   (medalPage && child==medalPage.transform)||(pausePage && child==pausePage.transform)||(finish && child==finish.transform)||
                   (film && child==film.transform)||(awards && child==awards.transform))continue;
                if(!child.TryGetComponent<CanvasGroup>(out var group))group=child.gameObject.AddComponent<CanvasGroup>();
                group.alpha=quiet?0:1;
            }
        }
        bool PauseScreen(FarmWatch w)
        {
            if(MedalPage(w))return true;
            if(!w.Paused){
                if(pausePage && pausePage.gameObject.activeSelf)pausePage.gameObject.SetActive(false);
                return false;
            }
            if(!pausePage){
                pausePage=Element<Image>("Pause",root,Vector2.zero,new(4600,3100));
                pausePage.color=new Color(.008f,.02f,.016f,.58f);
                var menu=Plate("Pause menu",pausePage.transform,Vector2.zero,new(892,718),new Color(.035f,.071f,.058f,.97f));
                pageTitle=Caption(menu.transform,new(0,273),new(842,68),Amber,40);
                menuCopy=Caption(menu.transform,new(0,-8),new(776,483),Milk,27);
                menuCopy.lineSpacing=1.4f;
                pageKeys=Caption(menu.transform,new(0,-289),new(841,70),Moss,21);
            }
            pausePage.gameObject.SetActive(true);pausePage.transform.SetAsLastSibling();
            bool keys=w.Page==FarmWatch.Sheet.Keys,options=w.Page==FarmWatch.Sheet.Options;
            DrawButtons(w);
            if(w.Page==FarmWatch.Sheet.Bind){
                pageTitle.text="키 바꾸기";pageKeys.text=w.BindTip;return true;
            }
            bool ledger=w.Page==FarmWatch.Sheet.Ledger;
            pageTitle.text=ledger?"내 농장 통계":keys?"조작 키":options?"설정":"일시 정지";
            menuCopy.alignment=keys?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            bool pad=FarmInput.UsingPad;
            menuCopy.fontSize=pad && keys?23:27;
            if(pad && keys){
                pageTitle.text="게임패드";
                menuCopy.text=FarmInput.PadHelp;pageKeys.text="B    돌아가기";return true;
            }
            menuCopy.text=keys?FarmInput.Hints(w.MenuCopy):w.MenuCopy;
            pageKeys.text=ledger?"이 농장을 시작한 날부터 셉니다.      K  닫기      Esc  일시 정지":keys?"Enter   키 바꾸기                  Esc   돌아가기":options?"↑ ↓   항목       ← →   변경       Esc   저장하고 돌아가기":
                "↑ ↓   이동      Enter   선택      J   도전 과제     K   통계     Esc   계속"+(w.State.Dark?(w.State.Round?"\n전투 중 나가면 같은 밤의 시작부터 이어집니다.":"\n전투 중 나가면 오늘 아침부터 이어집니다."):"");
            pageKeys.text=FarmInput.Hints(pageKeys.text);
            if(pad)pageKeys.text=ledger?"LB + Y   닫기      B   일시 정지":
                options?"↑ ↓   항목       ← →   변경       B   저장하고 돌아가기":
                "↑ ↓   이동      A   선택      LB + X   도전 과제      LB + Y   통계      B   계속"+
                (w.State.Dark?(w.State.Round?"\n전투 중 나가면 같은 밤의 시작부터 이어집니다.":"\n전투 중 나가면 오늘 아침부터 이어집니다."):"");
            return true;
        }
    }
}
