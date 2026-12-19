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

    var file="Evidence/rewards.csv";
    File.WriteAllText(file,"branch,day,yield,won,choices,errors,food,health,age,rewardId,seconds\n");
    for(int branch=0;branch<3;branch++){
        Time.timeScale=1;Time.captureDeltaTime=0;OnDemandRendering.renderFrameInterval=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        w.NewFarm();
        var s=w.State;
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",256);
        bot.GiftBranch=branch;
        Time.captureDeltaTime=1f/80;Time.timeScale=8;
        OnDemandRendering.renderFrameInterval=48;
        for(int day=1;day<=6;day++){
            int initial=s.farm.Harvested;var start=Time.timeAsDouble;
            while(s.Day==day){
                if(bot.Frames>12000 || Time.timeAsDouble-start>147)throw new System.TimeoutException("waiting dawn");
                await Awaitable.NextFrameAsync();
            }
            if(w.Gifts && branch==0 && day==1){
                OnDemandRendering.renderFrameInterval=1;
                await Awaitable.EndOfFrameAsync();
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("Evidence/gift.png",shot.EncodeToPNG());
                UnityEngine.Object.Destroy(shot);OnDemandRendering.renderFrameInterval=48;
            }
            while(w.EndScreen || w.Gifts)await Awaitable.NextFrameAsync();
            int id=w.GiftId(branch);
            var record=System.FormattableString.Invariant($"{branch},{day},{s.farm.Harvested-initial},{(w.LastHealth>0 && w.LastHome>0?1:0)},{w.Choices},{errors},{s.Food},{w.LastHealth},{s.AgeIndex},{(s.Rewards[id]>0?id:-1)},{Time.timeAsDouble-start:F2}\n");
            File.AppendAllText(file,record);
        }
        bot.Disconnect();
    }
    return new{errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
