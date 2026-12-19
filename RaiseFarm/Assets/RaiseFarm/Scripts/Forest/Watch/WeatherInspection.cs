#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator BreezeCrop(FarmWatch w)
        {
            var s=w.State;
            int normal=s.NextYield(0),points=s.PointsFor(0),stock=s.Food;
            Check(s.Day==1 && normal==w.data.crops[0].goods,"clear crop");
            s.farm.Day=2;
            yield return null;yield return null;
            Check(ScreenCopy().Contains("산들바람") && w.SkyActive,"breeze cue");
            Check(w.WorkBeds(0,TaskId.Reap)==1 && w.DayYield==normal+1 &&
                s.Food==stock+normal+1 && s.Score==points,"wind harvest");
            s.farm.Day=4;
            Check(s.NextYield(0)==normal,"clear again");
        }
        public static IEnumerator RainBed(FarmWatch w,bool setup)
        {
            var s=w.State;
            if(setup){
                s.farm.Day=3;
                w.WorkBeds(2,TaskId.Dig);w.WorkBeds(2,TaskId.Sow);
                Check(s.farm.rows[2].Phase==Phase.Seeds && s.farm.rows[1].Phase==Phase.Buried,"before drizzle");
                w.InputAndTime(2.1f,null,false);
            }
            yield return null;yield return null;
            Check(s.Day==3 && ScreenCopy().Contains("이슬비") && w.SkyActive,"rain cue");
            Check(s.farm.rows[1].Phase==Phase.Wet && s.farm.rows[2].Phase==Phase.Seeds &&
                s.farm.Harvested==0,"cover still required");
            if(setup)Check(w.SaveNow(),"save wet field");
            else{
                s.Tick(108);w.InputAndTime(.01f,null,false);
                yield return null;yield return null;
                Check(s.Dark && !w.SkyActive && !ScreenCopy().Contains("이슬비"),"nightfall");
            }
        }
    }
}
#endif
