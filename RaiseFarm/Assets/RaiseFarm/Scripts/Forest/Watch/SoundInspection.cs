#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator SoundCheck(FarmWatch w)
        {
            var s=w.State;
            var file="Evidence/test_results/events.csv";
            File.WriteAllText(file,"event,clip,available_samples,playing_sample,volume,peak\n");
            var observed=new System.Collections.Generic.HashSet<Chirp>();
            IEnumerator Hear(Chirp key,bool music=false){
                double until=Time.realtimeSinceStartupAsDouble+2;
                AudioSource a=null;
                while(Time.realtimeSinceStartupAsDouble<until){
                    a=music?w.Theme:w.Voice(key);
                    if(a && a.isPlaying && a.timeSamples>0)break;
                    yield return null;
                }
                Check(a && a.isPlaying && a.clip && a.clip.samples>0 && a.timeSamples>0 && a.volume>0 && !a.mute,"did not play "+(music?"music":key.ToString())+" dsp "+AudioSettings.dspTime);
                var signal=new float[a.clip.samples];
                Check(a.clip.GetData(signal,0),"no PCM");
                float peak=0;
                foreach(float v in signal)peak=Mathf.Max(peak,Mathf.Abs(v));
                Check(peak>.001f,"empty sound "+key);
                File.AppendAllText(file,FormattableString.Invariant($"{(music?"Theme":key.ToString())},{a.clip.name},{a.clip.samples},{a.timeSamples},{a.volume:F3},{peak:F4}\n"));
                if(!music)observed.Add(key);
            }
            yield return Hear(Chirp.Dig,true);
            Check(w.WorkBeds(2,TaskId.Dig)>0,"dig");yield return Hear(Chirp.Dig);
            Check(w.WorkBeds(2,TaskId.Sow)>0,"sow");yield return Hear(Chirp.Seed);
            Check(w.WorkBeds(2,TaskId.Cover)>0,"cover");yield return Hear(Chirp.Cover);
            Check(w.WorkBeds(2,TaskId.Water)>0,"water");yield return Hear(Chirp.Water);
            Check(w.WorkBeds(0,TaskId.Reap)>0,"harvest");yield return Hear(Chirp.Harvest);
            var axe=w.J.axe;w.Modes(1);
            w.J.Player.Body.enabled=false;
            w.transform.position=axe.tree.transform.position-Vector3.forward*1.51f+Vector3.up*.036f;
            w.J.Player.Body.enabled=true;
            w.J.Player.Face(axe.tree.Hinge-w.Eye.position);
            yield return null;yield return null;
            Check(axe.TrySwing(),"swing "+axe.Aimed+" / "+axe.Away);
            yield return Hear(Chirp.Chop);
            Check(axe.State.Cuts>0,"no axe contact");
            for(int i=0;axe.Busy && i<650;i++)yield return null;
            Check(!axe.Busy,"swing did not finish");
            w.Modes(0);
            Check(w.BuildAt(1,false),"wall");yield return Hear(Chirp.Build);
            Ready(w,1);yield return Hear(Chirp.Era);
            var day=w.Theme.clip;
            s.Tick(s.Remaining-10);w.InputAndTime(.01f,null,false);
            yield return Hear(Chirp.Warning);
            s.Tick(11);w.InputAndTime(.01f,null,false);
            yield return Hear(Chirp.Night);yield return Hear(Chirp.Night,true);
            Check(w.Theme.clip!=day && w.Theme.clip.name.Contains("night"),"night score");
            var e=w.Spawn();e.transform.position=w.transform.position+w.transform.forward*1.36f;
            w.CombatPose(.02f,false,true);w.ReceiveBlow(e,12);
            Check(w.Parries==1,"timing");yield return Hear(Chirp.Parry);
            FarmPilot.Active.HoldBlock=true;
            yield return new WaitForSeconds(.31f);
            Check(w.Blocking,"held guard");FarmPilot.Active.HoldBlock=false;
            w.ReceiveBlow(e,12);yield return Hear(Chirp.Block);
            w.CombatPose(.02f,false,false);w.ReceiveBlow(e,12);yield return Hear(Chirp.Hit);
            w.CombatPose(.01f,true,false);yield return Hear(Chirp.Attack);
            w.Impact(e,500,true);yield return Hear(Chirp.Defeat);
            Check(w.Dodge(Vector3.left),"dodge");yield return Hear(Chirp.Dodge);
            s.Tick(39);w.InputAndTime(.02f,null,false);
            yield return Hear(Chirp.Dawn);yield return Hear(Chirp.Dawn,true);
            Check(w.Theme.clip.name.Contains("noon") && w.PickGift(0),"gift");yield return Hear(Chirp.Reward);
            Check(observed.Count==Enum.GetValues(typeof(Chirp)).Length && observed.Count>=15,"missing references "+observed.Count);
        }
    }
}
#endif
