using RaiseFarm.Forest;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Reflection;
FarmArchive.Session="Temp/Measurements-"+System.Guid.NewGuid().ToString("N");
var scenePath="Assets/RaiseFarm/Scenes/HearthWatch.unity";
int errors=0;
void OnLog(string msg,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var interval=OnDemandRendering.renderFrameInterval;
try{

    var dir="Evidence/build/";
    Directory.CreateDirectory(dir);
    long Memory(){
        System.GC.Collect();System.GC.WaitForPendingFinalizers();System.GC.Collect();
        return UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
    }
    bool Valid(Vector3 p)=>!float.IsNaN(p.sqrMagnitude) && !float.IsInfinity(p.sqrMagnitude);
    string result="";
    for(int run=0;run<2;run++){
        string log=dir+"days"+run+".csv";
        File.WriteAllText(log,"day,food,errors,invalid,reloads,allocated_bytes,simSeconds,inputs,harvest,age,survived,frames,nightCount\n");
        FarmArchive.Session="Temp/Soak-"+System.Guid.NewGuid().ToString("N");
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        for(int i=0;i<6;i++)await Awaitable.NextFrameAsync();
        await Resources.UnloadUnusedAssets();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",225);
        Time.captureDeltaTime=1f/80;
        OnDemandRendering.renderFrameInterval=48;
        int invalid=0,reloads=0,presses=0,frames=0,day=0,nights=0;
        bool dark=false;
        double t=Time.timeAsDouble;
        long start=0;
        while(day<=30 && frames++<72000){
            if(!w.AtTitle && !w.Presenting && !w.Gifts && !w.EndScreen)Time.timeScale=8;
            await Awaitable.NextFrameAsync();
            if(w.AtTitle)continue;
            if(!Valid(w.transform.position) || !Valid(w.Eye.forward) || !(s.Remaining>=0 && s.Remaining<=108) ||
                s.Food<0 || s.Health<0 || s.Integrity<0 || s.Total<0 || s.Score<0 || s.farm.Harvested<0 ||
                !(w.Daylight>=0 && w.Daylight<=1 && w.J.Progress>=0))invalid++;
            foreach(var enemy in w.Enemies)if(enemy.gameObject.activeSelf && !Valid(enemy.transform.position))invalid++;
            if(!dark && s.Dark)nights++;
            dark=s.Dark;
            if(s.Day==day)continue;
            day=s.Day;
            if(run==1 && (day-1)%3==0 && day>1){
                int food=s.Food,total=s.Total;
                if(!w.SaveNow())throw new System.Exception("save "+day);
                presses+=bot.Presses;bot.Disconnect();
                Time.timeScale=1;
                await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
                await Awaitable.NextFrameAsync();
                w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();s=w.State;
                if(!w.HasContinue)throw new System.Exception("load "+day);
                w.ContinueFarm();bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",225);
                if(s.Day!=day || s.Food!=food || s.Total!=total)throw new System.Exception("restore "+day);
                reloads++;
            }
            long memory=Memory();if(day==1)start=memory;
            File.AppendAllText(log,System.FormattableString.Invariant($"{day},{s.Food},{errors},{invalid},{reloads},{memory},{Time.timeAsDouble-t:F3},{presses+bot.Presses},{s.farm.Harvested},{s.AgeIndex},{s.Survived},{frames},{nights}\n"));
            if(day>30)result+=$"run {run}, {nights} nights, {reloads} reload, {invalid} invalid, {errors} errors, memory {(memory/(double)start-1)*100:F2}%\n";
        }
        bot.Disconnect();Time.timeScale=1;Time.captureDeltaTime=0;
        OnDemandRendering.renderFrameInterval=1;
    }
    return result;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
