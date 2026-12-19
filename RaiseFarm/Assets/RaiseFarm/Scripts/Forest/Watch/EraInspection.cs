#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static IEnumerator ShowProof(FarmWatch w)
        {
            var b=w.gameObject.AddComponent<FarmPilot>();b.Connect("Idle",552);
            var s=w.State;
            while(!s.CanAdvance){
                var f=s.farm.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);f.Growth(20,7);
                w.Pick(0);
            }
            float seconds=s.Remaining;int spawned=w.Spawned;
            Check(w.RequestAge() && w.Presenting && Time.timeScale==0,"age transition");
            Time.captureDeltaTime=.05f;
            double from=Time.unscaledTimeAsDouble;
            while(!w.Summary && Time.unscaledTimeAsDouble-from<6)yield return null;
            double elapsed=Time.unscaledTimeAsDouble-from;
            Check(w.Summary && elapsed>=3 && elapsed<=6 && s.Remaining==seconds && w.Spawned==spawned && w.J.Player.Eye.fieldOfView>30,"duration "+elapsed);
            Check(w.Unlocks.Contains(s.Age.implement) && w.Unlocks.Contains(s.Age.weapon) &&
                w.Unlocks.Contains(w.data.crops[s.AgeIndex].name) && w.Unlocks.Contains(s.Age.threat),"unlocks");
            w.NextSlide();Check(!w.Presenting && Time.timeScale==1,"resume");
            while(!s.CanAdvance){
                var f=s.farm.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);f.Growth(20,7);
                w.Pick(0);
            }
            w.RequestAge();w.NextSlide();Check(w.Summary,"skip");
            w.NextSlide();b.Disconnect();
        }
        public static void AssetsInScene(FarmWatch w)
        {
            var assets=new System.Collections.Generic.HashSet<UnityEngine.Object>();
            var tints=new System.Collections.Generic.HashSet<Color>();
            for(int i=0;i<7;i++){
                Ready(w,i);
                var depot=w.depotSkin;
                var bed=w.plotFrames[0];
                var tool=w.farmTool;
                Check(depot.GetComponent<MeshRenderer>().isVisible || (depot.gameObject.activeInHierarchy && depot.GetComponent<MeshRenderer>().enabled),"store hidden");
                Check(bed.gameObject.activeInHierarchy && bed.GetComponent<MeshRenderer>().enabled,"bed hidden");
                Check(depot.sharedMesh && depot.sharedMesh.name=="Granary"+i && assets.Add(depot.sharedMesh),"granary "+i);
                Check(bed.sharedMesh && bed.sharedMesh.name=="Furrow"+i && assets.Add(bed.sharedMesh),"plot "+i);
                Check(tool.sharedMesh && tool.sharedMesh==w.State.Age.toolMesh && assets.Add(tool.sharedMesh),"tool "+i);
                Check(depot.GetComponent<Renderer>().sharedMaterial && bed.GetComponent<Renderer>().sharedMaterial,"material");
                Check(w.Theme && w.Theme.clip && w.Theme.isPlaying && assets.Add(w.Theme.clip),"theme "+i);
                Check(tints.Add(w.InkColor) && Shader.GetGlobalVector("_EpochSun").w>0,"lighting");
            }
        }
        public static void CompareViews()
        {
            var data=File.ReadAllLines("Evidence/eras/diff.csv");
            Check(data.Length==19,"18 comparisons");
            for(int i=0;i<18;i++){
                var v=data[i+1].Split(',');
                int changed=int.Parse(v[3]),total=int.Parse(v[4]);
                Check(int.Parse(v[0])==i/3 && int.Parse(v[1])==i/3+1 && int.Parse(v[2])==i%3,"missing pair");
                Check(total>=1280*720 && 4*changed>=total,"pixel difference "+i+" "+changed+"/"+total);
                for(int era=i/3;era<=i/3+1;era++)Check(new FileInfo("Evidence/eras/"+era+"-"+i%3+".png").Length>30000,"screenshot");
            }
        }
    }
}
#endif
