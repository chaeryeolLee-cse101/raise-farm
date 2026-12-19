#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator ReadLedger(FarmWatch w,bool earn)
        {
            var s=w.State;
            if(earn){
                Check(w.WorkBeds(0,TaskId.Reap)==1,"collect");
                for(int day=0;day<2;day++){
                    s.Tick(108);w.InputAndTime(.01f,null,false);
                    for(int n=0;n<=day;n++)w.Impact(w.Spawn(),300,true);
                    s.Tick(38);w.InputAndTime(.01f,null,false);
                    yield return null;yield return null;
                    Check(ScreenCopy().Contains("아침이 밝았습니다"),"expected gift");
                    Check(w.PickGift(day),"survived");
                }
                Check(w.SaveNow(),"save totals");
            }
            Check(s.TotalDefeats==3 && s.Survived==2 && s.farm.Harvested==5,"totals");
            w.MenuKey(UnityEngine.InputSystem.Key.K);yield return null;yield return null;
            string text=ScreenCopy();
            Check(!text.Contains("아침이 밝았습니다") && Time.timeScale==0 && text.Contains("총 수확") && text.Contains("5알") && text.Contains("막아낸 밤") && text.Contains("2회") &&
                text.Contains("쓰러뜨린 적") && text.Contains("3기"),"ledger screen "+text);
            w.MenuKey(UnityEngine.InputSystem.Key.K);
            Check(!w.Paused,"ledger close");
        }
    }
}
#endif
