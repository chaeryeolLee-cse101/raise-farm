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

    var dir="Evidence/balance/";
    Directory.CreateDirectory(dir);
    string summary="";
    foreach(string mode in new[]{"Full","Idle","Guard","Farm"}){
        var log=dir+mode+".csv";
        File.WriteAllText(log,"day,era,result,night_seconds,health,home,harvest,farm_inputs,attack_or_block,errors,seconds,points,presses\n");
        FarmArchive.Session="Temp/Balance-"+System.Guid.NewGuid().ToString("N");
        Time.captureDeltaTime=1f/80;Time.timeScale=1;
        OnDemandRendering.renderFrameInterval=96;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect(mode,225);bot.ConfirmMenus=true;
        bool night=false,rest=false,ended=false,atTitle=true;
        int previous=-1,era=-1,wins=0,battles=0,defended=0;
        double begin=0,dusk=0;
        if(mode=="Full")File.WriteAllText(dir+"ages.csv","era,seconds,day,points,grain,inputs\n");
        for(int i=0;i<62000 && s.Day<=30;i++){
            if(!w.AtTitle && !w.Presenting && !w.Gifts && !w.EndScreen)Time.timeScale=8;
            await Awaitable.NextFrameAsync();
            if(w.AtTitle)continue;
            if(atTitle){begin=Time.timeAsDouble;atTitle=false;}
            double t=Time.timeAsDouble-begin;
            if(mode=="Full" && !ended && (s.AgeIndex!=previous || w.EndScreen)){
                ended=w.EndScreen;previous=s.AgeIndex;
                string key=ended?"ending":previous.ToString();
                File.AppendAllText(dir+"ages.csv",System.FormattableString.Invariant($"{key},{t:F2},{s.Day},{s.Total},{s.farm.Harvested},{bot.Presses}\n"));
            }
            if(s.Dark && !night){
                night=true;dusk=t;rest=w.Calm;era=s.AgeIndex;defended=s.Survived;
            }
            if(!s.Dark && night){
                night=false;
                string verdict=rest?"rest":s.Survived>defended?"win":"loss";
                if(!rest){battles++;if(s.Survived>defended)wins++;}
                File.AppendAllText(log,System.FormattableString.Invariant($"{s.Day-1},{era},{verdict},{t-dusk:F3},{w.LastHealth},{w.LastHome},{s.farm.Harvested},{bot.FarmPresses},{bot.Attacks+bot.Blocks},{errors},{t:F2},{s.Total},{bot.Presses}\n"));
            }
        }
        summary+=$"{mode} {s.Day-1} nights, {wins}/{battles}, {bot.Presses} inputs, grain {s.farm.Harvested}, {errors} errors\n";
        bot.Disconnect();
    }
    return summary;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
