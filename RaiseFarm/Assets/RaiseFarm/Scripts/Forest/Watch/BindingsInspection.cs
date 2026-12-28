#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator ChangeButton(FarmWatch w,bool change)
        {
            var bot=FarmPilot.Active;
            IEnumerator Tap(UnityEngine.InputSystem.Key k){
                bot.TestKey=k;yield return null;yield return null;
                bot.TestKey=default;yield return null;yield return null;
            }
            yield return null;
            IEnumerator Bind(){
                yield return Tap(UnityEngine.InputSystem.Key.Escape);yield return Tap(UnityEngine.InputSystem.Key.DownArrow);yield return Tap(UnityEngine.InputSystem.Key.DownArrow);
                yield return Tap(UnityEngine.InputSystem.Key.Enter);yield return Tap(UnityEngine.InputSystem.Key.Enter);
                Check(w.Page==FarmWatch.Sheet.Bind && ScreenCopy().Contains("앞으로"),"binding menu "+ScreenCopy());
            }
            IEnumerator Leave(){
                for(int i=0;i<3 && w.Paused;i++)yield return Tap(UnityEngine.InputSystem.Key.Escape);
                Check(!w.Paused && !w.J.Player.Guided,"still in menu");
            }
            if(change){
                yield return Bind();
                yield return Tap(UnityEngine.InputSystem.Key.Enter);yield return Tap(UnityEngine.InputSystem.Key.S);
                Check(w.Listening && ScreenCopy().Contains("이미 사용"),"duplicate must be explained");
                yield return Tap(UnityEngine.InputSystem.Key.Escape);
                Check(!w.Listening && FarmInput.Assigned(UnityEngine.InputSystem.Key.W)==UnityEngine.InputSystem.Key.W,"cancel");
                yield return Tap(UnityEngine.InputSystem.Key.Enter);yield return Tap(UnityEngine.InputSystem.Key.I);
                yield return Tap(UnityEngine.InputSystem.Key.LeftArrow);
                for(int n=0;n<3;n++)yield return Tap(UnityEngine.InputSystem.Key.DownArrow);
                yield return Tap(UnityEngine.InputSystem.Key.Enter);yield return Tap(UnityEngine.InputSystem.Key.U);
                Check(!w.Listening && Time.timeScale==0,"assignment must keep pause");
                yield return Leave();
            }
            Check(FarmInput.Assigned(UnityEngine.InputSystem.Key.W)==UnityEngine.InputSystem.Key.I && FarmInput.Assigned(UnityEngine.InputSystem.Key.H)==UnityEngine.InputSystem.Key.U,"assignment missing");
            yield return Tap(UnityEngine.InputSystem.Key.H);Check(!w.Help,"retired key still works");
            yield return Tap(UnityEngine.InputSystem.Key.U);
            for(int i=0;i<16;i++)yield return null;
            Check(w.Help && ScreenCopy().Contains("U  닫기"),"new button and help hint");
            yield return Tap(UnityEngine.InputSystem.Key.U);
            // Give the old and new bindings the same fixed step at any editor speed.
            Time.captureDeltaTime=1f/60;
            Vector3 start=w.transform.position;
            bot.TestKey=UnityEngine.InputSystem.Key.W;for(int i=0;i<9;i++)yield return null;
            var forward=w.transform.forward;
            Check(Mathf.Abs(Vector3.Dot(forward,w.transform.position-start))<.025f,"old forward");
            bot.TestKey=UnityEngine.InputSystem.Key.I;
            for(int i=0;i<26 && Vector3.Dot(forward,w.transform.position-start)<.11f;i++)yield return null;
            bot.TestKey=default;
            Check(Vector3.Dot(forward,w.transform.position-start)>.1f,"new forward");
            if(!change){
                yield return Bind();yield return Tap(UnityEngine.InputSystem.Key.Backspace);
                Check(FarmInput.Assigned(UnityEngine.InputSystem.Key.W)==UnityEngine.InputSystem.Key.W && FarmInput.Assigned(UnityEngine.InputSystem.Key.H)==UnityEngine.InputSystem.Key.H,"reset");
                yield return Leave();
            }
        }
    }
}
#endif
