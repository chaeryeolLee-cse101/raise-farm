using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
using UnityEngine.Rendering;
int frame=0;
string home="Evidence/Five/",path="Assets/RaiseFarm/Scenes/FiveSeasons.unity";
var dest=Path.GetFullPath("Temp/FiveMovie");
Directory.CreateDirectory(dest);
File.WriteAllText(home+"takes.csv","frame,age,task,progress,grain\n");
void Check(bool ok,string s){if(!ok)throw new Exception(s);}
int errors=0;
void OnLog(string msg,string trace,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var session=FarmArchive.Session;
var previous=OnDemandRendering.renderFrameInterval;
FarmArchive.Session="Temp/TestFive-"+Guid.NewGuid().ToString("N");
try{
    for(int age=0;age<5;age++){
    FarmArchive.Session="Temp/Clips-"+Guid.NewGuid().ToString("N");
    await EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var plan=w.data;
    var record=w.CaptureFarm();
    record.age=record.seed=age;record.day=age+1;record.lesson=5;record.land=9;record.food=35;record.lastRaid=age==4;
    foreach(var b in record.beds){b.kind=age;b.phase=Phase.Ground;}
    Check(FarmArchive.Write(new FarmSlot{current=record,dawn=record},plan),"archive");
    await EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    Check(w.HasContinue,"restore");w.ContinueFarm();
    var s=w.State;var j=w.J;var a=s.Craft;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",731);bot.HoldEra=true;bot.NoForge=true;
    Time.captureDeltaTime=1f/24;Time.timeScale=1;
    var seen=new System.Collections.Generic.HashSet<TaskId>();
    TaskId? recording=null;
    int length=0,after=0;
    for(int i=0;i<1100;i++){
        await Awaitable.NextFrameAsync();
        bool action=j.Row>=0 && j.Progress>.002f;
        if(action && !seen.Contains(j.Task) && (j.Task==TaskId.Dig || j.Task==TaskId.Sow || j.Task==TaskId.Reap)){
            recording=j.Task;seen.Add(j.Task);
        }
        if(!recording.HasValue && after<=0)continue;
        await Awaitable.EndOfFrameAsync();
        var pic=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dest,frame.ToString("D5")+".jpg"),pic.EncodeToJPG(87));UnityEngine.Object.Destroy(pic);
        File.AppendAllText(home+"takes.csv",FormattableString.Invariant($"{frame},{age},{j.Task},{j.Progress:F4},{s.farm.Harvested}\n"));frame++;length++;
        if(recording.HasValue && (!action || j.Task!=recording.Value)){recording=null;after=5;}
        if(!recording.HasValue && --after<=0 && seen.Contains(TaskId.Reap))break;
    }
    bot.Disconnect();Check(s.farm.Harvested>0 && seen.Count==3 && length>50,"clip "+age+" took "+length+" frames and "+seen.Count+" actions");
    }
    return new{frame,errors};
}finally{
    Application.logMessageReceived-=OnLog;Time.captureDeltaTime=0;Time.timeScale=1;OnDemandRendering.renderFrameInterval=previous;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
    FarmArchive.Session=session;
}