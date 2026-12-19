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

    string file="Evidence/combat.csv";
    string title="group,seed,bot,hp,seconds,kills,errors,night,targets,conquered,contactSum,charges,parries,dodges,weakHits,shieldBreaks,home,won\n";
    File.WriteAllText(file,title);
    for(int group=0;group<4;group++)for(int trial=0;trial<20;trial++)for(int side=0;side<2;side++){
        int seed=901+trial;
        Time.timeScale=1;Time.captureDeltaTime=0;
        OnDemandRendering.renderFrameInterval=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        var s=w.State;
        FieldInspection.Duel(w,group,seed);
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect(side==0?"Guard":"Full",seed);
        OnDemandRendering.renderFrameInterval=64;
        Time.captureDeltaTime=1f/80;Time.timeScale=8;
        int wave=s.Wave;var start=Time.timeAsDouble;
        while(s.Dark){
            if(Time.timeAsDouble-start>39 || bot.Frames>460)throw new System.Exception("night overrun");
            await Awaitable.NextFrameAsync();
        }
        int unresolved=wave-w.TimedKills;
        var mean=(w.EliminationSeconds+unresolved*38.0)/wave;
        var record=System.FormattableString.Invariant($"{group},{seed},{bot.Policy},{w.LastHealth},{mean:F4},{s.Kills},{errors},{Time.timeAsDouble-start:F3},{wave},{w.TimedKills},{w.EliminationSeconds:F4},{w.Charges},{w.Parries},{w.Dodges},{w.WeakHits},{w.Breaks},{w.LastHome},{s.Survived}\n");
        File.AppendAllText(file,record);
        bot.Disconnect();
        if(errors>0)throw new System.Exception("unexpected log");
    }
    return new{errors,games=File.ReadAllLines(file).Length-1};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
