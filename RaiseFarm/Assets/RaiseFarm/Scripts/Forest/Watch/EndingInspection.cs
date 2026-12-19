#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator Campaign(FarmWatch w)
        {
            var pilot=w.gameObject.AddComponent<FarmPilot>();pilot.Connect("Full",423);
            pilot.StopAtVictory=true;
            var s=w.State;
            Check(w.AtTitle && s.Total==0 && s.Day==1 && s.AgeIndex==0 && s.Food==w.data.startFood,"not a new game");
            var trace=new System.Text.StringBuilder("seconds,day,era,points,grain,phase,spawned,kills,remaining,inputs\n");
            int oldAge=-1,oldDay=0,seen=0,oldWave=-1,oldKills=-1;
            double begin=Time.timeAsDouble;
            int interval=UnityEngine.Rendering.OnDemandRendering.renderFrameInterval;
            bool capture=!File.Exists("Evidence/ending.png");
            try{
                Time.captureDeltaTime=1f/80;
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=40;
                for(int frames=0;frames<16000 && !w.EndScreen;frames++){
                    if(!w.AtTitle && !w.Presenting && !w.Gifts && !w.EndScreen)Time.timeScale=8;
                    yield return null;
                    if(w.AtTitle)continue;
                    seen|=1<<s.AgeIndex;
                    if(s.AgeIndex!=oldAge || s.Day!=oldDay || oldWave!=w.SiegePart || oldKills!=s.Kills){
                        oldWave=w.SiegePart;oldKills=s.Kills;oldDay=s.Day;oldAge=s.AgeIndex;
                        trace.AppendLine(FormattableString.Invariant($"{Time.timeAsDouble-begin:F2},{s.Day},{s.AgeIndex},{s.Total},{s.farm.Harvested},{w.SiegePart},{w.Spawned},{s.Kills},{s.Remaining:F2},{pilot.Presses}"));
                    }
                }
                Check(w.EndScreen && seen==127 && s.Final && s.StoryWon && s.farm.Harvested>0 && s.Survived>0,"campaign did not finish, day "+s.Day+" age "+s.AgeIndex+" points "+s.Total+" "+w.J.Action);
                Check(w.SiegePart==3 && w.SiegeKinds>=4 && w.EndStats.Contains((s.Day-1)+"일") &&
                    w.EndStats.Contains(s.farm.Harvested+"알") && w.EndStats.Contains(s.Survived+"회"),"ending proof");
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=1;
                for(int i=0;i<5;i++)yield return null;
                if(capture){
                    yield return new WaitForEndOfFrame();
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes("Evidence/ending.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
                    File.WriteAllText("Evidence/story.csv",trace.ToString());
                }
                Check(w.GetComponent<ForestHud>().EndingVisible,"ending UI");
                Debug.Log("Full input campaign "+w.EndStats+" stage "+w.SiegePart+" inputs "+pilot.Presses);
            }finally{
                Time.captureDeltaTime=0;Time.timeScale=1;pilot.Disconnect();
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=interval;
            }
        }
        public static void SurviveAgain(FarmWatch w)
        {
            Ready(w,6);var s=w.State;
            Check(s.LastRaid && !s.Endless,"unlock");
            void Survive(){
                s.Tick(s.Remaining);w.InputAndTime(.01f,null,false);
                Check(s.Dark,"dusk");
                s.Tick(38);w.InputAndTime(.01f,null,false);
            }
            Survive();Check(w.EndScreen,"end");
            w.ContinueEndless();Check(s.Endless && !w.EndScreen && w.Gifts,"endless choice");
            float scale=0;
            for(int i=1;i<=2;i++){
                w.PickGift(0);
                Check(s.RaidPower>scale,"night is not stronger");scale=s.RaidPower;
                Survive();Check(w.Best==i && s.Streak==i,"record");
            }
        }
        public static void VerifyEndless(FarmWatch w)
        {
            var s=w.State;
            Check(s.Endless && s.Streak==2 && s.EndlessNight==3 && s.RaidPower>1 && !w.EndScreen,"restore endless");
        }
    }
}
#endif
