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

    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",423);bot.StopAtVictory=true;
    Time.captureDeltaTime=1f/80;OnDemandRendering.renderFrameInterval=48;
    for(int i=0;i<16000 && !w.EndScreen;i++){
        if(!w.AtTitle && !w.Gifts && !w.Presenting)Time.timeScale=8;
        await Awaitable.NextFrameAsync();
    }
    OnDemandRendering.renderFrameInterval=1;
    for(int i=0;i<5;i++)await Awaitable.NextFrameAsync();
    await Awaitable.EndOfFrameAsync();
    var shot=ScreenCapture.CaptureScreenshotAsTexture();
    File.WriteAllBytes("Evidence/ui/ending.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
    return new{w.EndScreen,w.EndStats,bot.Presses,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
