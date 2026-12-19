#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator AllMilestones(FarmWatch w)
        {
            Check(w.MedalCount==0 && FarmWatch.MedalNames.Length==20,"unearned medals");
            Check(new System.Collections.Generic.HashSet<string>(FarmWatch.MedalNames).Count==20,"duplicate medal titles");
            Check(w.WorkBeds(0,TaskId.Reap)>0,"harvest");
            yield return null;yield return null;
            Check(w.MedalCount==1 && w.HasMedal(0) && ScreenCopy().Contains("도전 과제 달성") && ScreenCopy().Contains(FarmWatch.MedalNames[0]),"first toast");
            w.MenuKey(UnityEngine.InputSystem.Key.J);yield return null;yield return null;
            var copy=ScreenCopy();
            foreach(var name in FarmWatch.MedalNames)Check(copy.Contains(name),"no row "+name);
            Check(copy.Contains("1 / 20") && Time.timeScale==0,"progress");
            w.MenuKey(UnityEngine.InputSystem.Key.J);
            PrepareField(w,6);var s=w.State;
            for(int i=0;i<40;i++){
                var f=s.farm.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);
                s.cultivar[0]=6;f.Growth(30,6);w.WorkBeds(0,TaskId.Reap);
            }
            Check(s.Improve() && w.BuildAt(0,false) && w.BuildAt(2,true),"build");
            yield return null;yield return null;
            Check(w.MedalCount==14,"progress before defence "+w.MedalCount);
            s.Tick(s.Remaining);w.InputAndTime(.01f,null,false);
            var enemy=w.Spawn();enemy.transform.position=w.transform.position+w.transform.forward*1.34f;
            w.CombatPose(.02f,false,true);w.ReceiveBlow(enemy,15);w.Impact(enemy,5000,true);
            yield return null;yield return null;
            Check(w.HasMedal(14) && w.HasMedal(15) && w.MedalCount==16,"parry and kill");
            s.Tick(38);w.InputAndTime(.01f,null,false);
            Check(w.EndScreen,"victory");
            w.ContinueEndless();
            for(int cycle=0;cycle<2;cycle++){
                w.PickGift(0);s.Tick(108);w.InputAndTime(.01f,null,false);
                s.Tick(38);w.InputAndTime(.01f,null,false);
            }
            w.PickGift(0);yield return null;
            Check(w.MedalCount==20 && w.SaveNow(),"medals "+w.MedalCount);
        }
    }
}
#endif
