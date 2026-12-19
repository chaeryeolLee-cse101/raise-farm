using RaiseFarm.Forest;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Reflection;
FarmArchive.Session="Temp/ThreeDays-"+System.Guid.NewGuid().ToString("N");
var path="Evidence/baseline";
Directory.CreateDirectory(path);
var scenePath="Assets/RaiseFarm/Scenes/HearthWatch.unity";
int errors=0;
void OnLog(string msg,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
try{
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",225);
    while(w.AtTitle)await Awaitable.NextFrameAsync();
    if(Screen.width!=1920 || Screen.height!=1080 || UnityEngine.Rendering.OnDemandRendering.renderFrameInterval!=1)
        throw new System.InvalidOperationException($"unexpected resolution {Screen.width}x{Screen.height}");
    Time.timeScale=6;Time.captureDeltaTime=1f/90;
    var csv="day,grain,result,wallFPS,errors,frames,realSeconds,age,kills,inputs,attacks,blocks,scoreTotal,food\n";
    for(int day=1;day<=3;day++){
        var start=Time.realtimeSinceStartupAsDouble;
        var first=Time.frameCount;int goods=0;int n=bot.Presses;int kills=0;int a=bot.Attacks,b=bot.Blocks;
        bool rest=false,seenNight=false;int old=s.Survived;
        while(s.Day==day){
            if(!w.Presenting && !w.EndScreen && !w.Gifts)Time.timeScale=6;
            goods=System.Math.Max(goods,w.DayYield);
            if(s.Dark){
                // The ending choice on the third morning can replace a rest with an endless raid.
                seenNight=true;
                rest=w.Calm;
                kills=s.Kills;
            }
            if(Time.realtimeSinceStartupAsDouble-start>200)throw new System.TimeoutException();
            await Awaitable.NextFrameAsync();
        }
        var elapsed=Time.realtimeSinceStartupAsDouble-start;int frames=Time.frameCount-first;
        if(!seenNight)throw new System.Exception("Missing night "+day);
        string result=rest?"rest":s.Survived>old?"win":"lost";
        csv+=System.FormattableString.Invariant($"{day},{goods},{result},{frames/elapsed:F2},{errors},{frames},{elapsed:F3},{s.Age.name},{s.Kills},{bot.Presses-n},{bot.Attacks-a},{bot.Blocks-b},{s.Total},{s.Food}\n");
        File.WriteAllText(path+"/after.csv",csv);
    }
    return new{csv,errors,Screen.width,Screen.height};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
