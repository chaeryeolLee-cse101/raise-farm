#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        static string ScreenCopy()
        {
            var text=new System.Text.StringBuilder();
            foreach(var t in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None))
                if(t.isActiveAndEnabled && t.canvasRenderer.GetInheritedAlpha()>.1f)text.AppendLine(t.text);
            return text.ToString();
        }
        public static IEnumerator FirstNight(FarmWatch w)
        {
            var s=w.State;
            yield return new WaitForSecondsRealtime(.2f);
            string str=ScreenCopy();
            Check(str.Contains("낮") && str.Contains("낟알 "+s.Food) && str.Contains("체력 "+s.Health) &&
                str.Contains("발전 0") && str.Contains(s.Age.target+"점 남음") && str.Contains("땅 파기") && str.Contains("건너뛰기"),"first HUD "+str);
            void Step(TaskId a,int n){
                Check(w.WorkBeds(2,a)>0 && w.Lesson==n && w.LessonText.Length>4,"lesson "+a);
            }
            Check(w.WorkBeds(2,TaskId.Sow)==0 && w.Lesson==0,"unearned");
            Step(TaskId.Dig,1);Step(TaskId.Sow,2);Step(TaskId.Cover,2);Step(TaskId.Water,3);
            s.farm.rows[2].Growth(Time.timeAsDouble+10,w.data.crops[0].seconds);
            Step(TaskId.Reap,4);
            s.Tick(s.Remaining-10.1f);w.InputAndTime(.04f,null,false);
            Check(!w.Warning,"too early");w.InputAndTime(.08f,null,false);
            Check(w.Warning,"no 10s warning");
            yield return new WaitForSecondsRealtime(.16f);
            Check(ScreenCopy().Contains("밤까지"),"warning invisible");
            s.Tick(11);w.InputAndTime(.01f,null,false);
            yield return new WaitForSecondsRealtime(.16f);
            Check(w.Lesson==5 && s.Dark && ScreenCopy().Contains("밤") && w.SaveNow(),"first night");
        }
        public static IEnumerator PauseVisit(FarmWatch w)
        {
            w.MenuKey(UnityEngine.InputSystem.Key.Escape);
            var time=w.State.Remaining;
            yield return new WaitForSecondsRealtime(.28f);
            var hud=ScreenCopy();
            Check(Time.timeScale==0 && w.State.Remaining==time && hud.Contains("계속") && hud.Contains("설정") && hud.Contains("저장하고 나가기"),"pause "+hud);
            w.MoveMenu(2);w.SelectMenu();yield return null;yield return null;
            hud=ScreenCopy();Check(hud.Contains("조작 키") && hud.Contains("피하기") && hud.Contains("이동"),"controls "+hud);
            w.MenuKey(UnityEngine.InputSystem.Key.Escape);
            w.MenuKey(UnityEngine.InputSystem.Key.Escape);
            yield return null;yield return null;
            Check(Time.timeScale>0 && w.State.Remaining<time,"continue");
        }
        public static void Tune(FarmWatch w)
        {
            w.MenuKey(UnityEngine.InputSystem.Key.Escape);w.MoveMenu(1);w.SelectMenu();
            for(int i=0;i<8;i++){w.Adjust(-1);w.MoveMenu(1);}
            Tuning(w);w.MenuKey(UnityEngine.InputSystem.Key.Escape);w.MenuKey(UnityEngine.InputSystem.Key.Escape);
        }
        public static void Tuning(FarmWatch w)
        {
            var o=w.Options;
            Check(Mathf.Abs(AudioListener.volume-.9f)<.001f && Mathf.Abs(w.Theme.volume-.34f*.42f)<.001f && Mathf.Abs(w.J.Player.Sensitivity-.9f)<.001f,"mixer/aim");
            int sources=0;
            foreach(var a in w.GetComponentsInChildren<AudioSource>())if(a!=w.Theme){Check(Math.Abs(a.volume-.76f)<.001f,"fx");sources++;}
            Check(sources>0 && o.width==1600 && o.height==900 && !o.fullscreen && !o.shake && !w.J.Player.Bob,"output");
        }
        public static void ExitFarm(FarmWatch w)
        {
            Check(w.WorkBeds(0,TaskId.Reap)==1,"crop");
            w.MenuKey(UnityEngine.InputSystem.Key.Escape);w.MoveMenu(3);w.SelectMenu();
        }
    }
}
#endif
