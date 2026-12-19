using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
var root="Evidence/Five/";string log=root+"campaign.csv";
var original=FarmArchive.Session;var render=OnDemandRendering.renderFrameInterval;
int errors=0;
void Log(string message,string trace,LogType k){
    if(k==LogType.Error || k==LogType.Assert || k==LogType.Exception){errors++;File.AppendAllText(root+"campaign-errors.txt",message+"\n"+trace);}
}
Application.logMessageReceived+=Log;
try{
    FarmArchive.Session="Temp/PlayFive-"+Guid.NewGuid().ToString("N");
    await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    if(!w.AtTitle || w.HasContinue)throw new Exception("dirty session");
    var pilot=w.gameObject.AddComponent<FarmPilot>();pilot.Connect("Full",423);pilot.StopAtVictory=true;
    Time.captureDeltaTime=1f/80;
    File.WriteAllText(log,"frame,event,day,era,dark,seconds,score,harvest,ageKills,hp,home,scouts,wave,inputs,errors\n");
    void Record(string label){
        var s=w.State;
        File.AppendAllText(log,FormattableString.Invariant($"{Time.frameCount},{label},{s.Day},{s.AgeIndex},{s.Dark},{s.Remaining:F1},{s.Score},{s.farm.Harvested},{s.Kills},{s.Health},{s.Integrity},{w.Confronted},{w.Spawned},{pilot.Presses},{errors}\n"));
    }
    int next=1,mask=0;bool dark=false;
    for(int i=0;i<23500 && !w.EndScreen;i++){
        Time.timeScale=w.Gifts||w.Presenting||w.AtTitle?0:5;
        OnDemandRendering.renderFrameInterval=w.Presenting||w.Gifts?1:30;
        await Awaitable.NextFrameAsync();
        var s=w.State;
        if(w.Presenting && w.Summary && next==s.AgeIndex){
            if(!w.Unlocks.Contains(s.Craft.kit[2].label))throw new Exception("missing tool "+next);
            await Awaitable.EndOfFrameAsync();
            var pic=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(root+next+"-summary.png",pic.EncodeToPNG());UnityEngine.Object.Destroy(pic);
            Record("advance");next++;
        }
        if(s.Dark!=dark){dark=s.Dark;Record(dark?"night":"morning");}
        if(!s.Dark && w.J.Progress>.08f && w.J.Task==TaskId.Reap)mask|=1<<s.AgeIndex;
        if(i%320==0)Record("tick");
        if(s.Day>11 || errors!=0)break;
    }
    OnDemandRendering.renderFrameInterval=1;
    await Awaitable.NextFrameAsync();await Awaitable.EndOfFrameAsync();
    var shot=ScreenCapture.CaptureScreenshotAsTexture();
    File.WriteAllBytes(root+"campaign.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
    Record(w.EndScreen?"end":"stopped");
    if(mask!=31 || !w.EndScreen || !w.State.StoryWon || w.Confronted!=4 || next!=5 || w.SiegePart!=3 || errors>0)
        throw new Exception("Check campaign: day="+w.State.Day+" age="+w.State.AgeIndex+" summaries="+(next-1)+" visitors="+w.Confronted+" harvestMask="+mask+" errors="+errors);
    return new{day=w.State.Day,w.State.StoryWon,w.Confronted,w.SiegePart,summaries=next-1,mask,errors,pilot.Presses};
}finally{
    Application.logMessageReceived-=Log;FarmArchive.Session=original;
    OnDemandRendering.renderFrameInterval=render;Time.captureDeltaTime=0;Time.timeScale=1;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}