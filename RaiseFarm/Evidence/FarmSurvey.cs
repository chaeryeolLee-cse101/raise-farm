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

    string csv="era,harvest,inputs,beds,seconds,workPresses,movement,steps,elapsed,errors\n";
    for(int i=0;i<7;i++){
        Time.timeScale=1;Time.captureDeltaTime=0;
        OnDemandRendering.renderFrameInterval=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
        FieldInspection.PrepareField(w,i);
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",225);
        bot.HoldEra=true;bot.NoForge=true;
        OnDemandRendering.renderFrameInterval=32;
        Time.captureDeltaTime=1f/90;Time.timeScale=6;
        double begin=Time.realtimeSinceStartupAsDouble;
        while(!s.Dark){
            if(Time.realtimeSinceStartupAsDouble-begin>90)throw new System.TimeoutException(w.J.Action);
            await Awaitable.NextFrameAsync();
        }
        double elapsed=Time.realtimeSinceStartupAsDouble-begin;
        csv+=System.FormattableString.Invariant($"{s.AgeIndex},{w.DayYield},{bot.Presses+bot.Steps},{s.farm.Land},{w.data.daySeconds},{bot.FarmPresses},{bot.Steps},{bot.Frames},{elapsed:F3},{errors}\n");
        File.WriteAllText("Evidence/farming.csv",csv);bot.Disconnect();
    }
    FieldInspection.CompareYield();
    return new{csv,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
