#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        static IEnumerator TapPad(params GamepadButton[] buttons)
        {
            var bot=FarmPilot.Active;
            bot.PadState=new GamepadState(buttons);yield return null;yield return null;
            bot.PadState=default;yield return null;yield return null;
        }
        public static IEnumerator PadFarm(FarmWatch w)
        {
            var bot=FarmPilot.Active;bot.ConnectPad();
            yield return TapPad(GamepadButton.North);
            Check(w.AtTitle && w.ConfirmNew && ScreenCopy().Contains("A   시작하기"),"pad confirm "+ScreenCopy());
            yield return TapPad(GamepadButton.South);
            Check(!w.AtTitle && ScreenCopy().Contains("RT"),"start with trigger hint");
            yield return TapPad(GamepadButton.Start);
            yield return TapPad(GamepadButton.DpadDown);yield return TapPad(GamepadButton.DpadDown);
            yield return TapPad(GamepadButton.South);
            Check(w.Page==FarmWatch.Sheet.Keys && Time.timeScale==0 && ScreenCopy().Contains("게임패드"),"pad guide");
            yield return TapPad(GamepadButton.East);yield return TapPad(GamepadButton.Start);
            Check(!w.Paused,"resume");
            yield return TapPad(GamepadButton.DpadUp);Check(w.Axing,"axe");
            yield return TapPad(GamepadButton.DpadRight);Check(w.Armed,"weapon");
            yield return TapPad(GamepadButton.DpadLeft);Check(w.Mode==0,"farm");
            Time.captureDeltaTime=.05f;
            Vector3 begin=w.transform.position;
            for(int i=0;i<200 && w.Lesson==0;i++){
                var v=w.J.beds[2].transform.position+Vector3.up*.13f-w.Eye.position;
                var wanted=Quaternion.LookRotation(v).eulerAngles;var now=w.Eye.eulerAngles;
                var aim=new Vector2(Mathf.DeltaAngle(now.y,wanted.y),Mathf.DeltaAngle(wanted.x,now.x));
                bot.PadState=new GamepadState{
                    rightStick=Vector2.ClampMagnitude(aim*.23f,1),
                    leftStick=v.magnitude>2.52f?Vector2.up:Vector2.zero,
                    rightTrigger=1
                };
                yield return null;
            }
            Check(w.Lesson>0 && w.State.farm.rows[2].Phase!=Phase.Ground,"no digging with trigger "+w.J.Action+" row "+w.J.Row+" progress "+w.J.Progress);
            var after=w.Eye.forward;
            bot.PadState=new GamepadState{rightStick=Vector2.right,leftStick=Vector2.left};
            for(int n=0;n<27;n++)yield return null;
            Check(Vector3.Distance(w.transform.position,begin)>.05f && Vector3.Angle(after,w.Eye.forward)>3,"sticks");
            bot.PadState=default;
            yield return TapPad(GamepadButton.Select);Check(w.J.BookOpen,"journal");
            yield return TapPad(GamepadButton.East);Check(!w.J.BookOpen,"back");
            bot.DisconnectPad();bot.TestKey=UnityEngine.InputSystem.Key.K;
            yield return null;yield return null;
            Check(w.Page==FarmWatch.Sheet.Ledger && !FarmInput.UsingPad,"return to keys");
        }
        public static IEnumerator PadFight(FarmWatch w)
        {
            var bot=FarmPilot.Active;bot.ConnectPad();
            // The charge is measured in game seconds. Keep the 160-frame limit reproducible in batch mode.
            Time.captureDeltaTime=1f/60;
            var s=w.State;s.farm.Stored=32;
            yield return TapPad(GamepadButton.LeftShoulder,GamepadButton.DpadLeft);
            yield return TapPad(GamepadButton.LeftShoulder,GamepadButton.DpadRight);
            Check(w.WallsPlaced>0 && w.SnaresPlaced>0 && w.Mode==0,"defence chord");
            yield return TapPad(GamepadButton.LeftShoulder,GamepadButton.DpadDown);
            Check(s.Forge>0,"forge");
            s.Tick(108);yield return null;yield return null;
            Check(s.Dark && w.Armed,"dark");
            bot.PadState=new GamepadState{leftTrigger=1};yield return null;yield return null;
            Check(w.Blocking,"guard");
            yield return TapPad(GamepadButton.East);Check(w.Dodges>0 && !w.Paused,"dodge");
            bot.PadState=new GamepadState(GamepadButton.West);
            for(int i=0;i<160 && w.Charges==0;i++)yield return null;
            Check(w.Charges>0,"charge");
            bot.PadState=default;
            s.Tick(38);yield return null;yield return null;
            Check(w.Gifts && ScreenCopy().Contains("방향 패드"),"gift help "+ScreenCopy());
            yield return TapPad(GamepadButton.DpadUp);
            Check(s.Has(6) && w.Choices==1 && !w.Gifts,"middle choice");
        }
    }
}
#endif
