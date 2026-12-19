using RaiseFarm.Forest;
using UnityEngine;
using System.IO;
using UnityEngine.InputSystem;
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
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",119);
    w.NewFarm();
    async Awaitable Shot(string name){
        for(int i=0;i<13;i++)await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        foreach(var text in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)){
            if(!text.isActiveAndEnabled || text.canvasRenderer.GetInheritedAlpha()<.1f || text.text.Length==0)continue;
            if(text.preferredHeight>text.rectTransform.rect.height+2)
                throw new System.Exception("Overflow "+name+" "+text.text);
        }
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes("Evidence/ui/"+name+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
    }
    bot.Disconnect();bot.Connect("Full",225);
    Time.captureDeltaTime=.0125f;OnDemandRendering.renderFrameInterval=40;
    for(int i=0;i<4000 && (s.Day==1 || w.Gifts);i++){
        if(!w.Presenting && !w.Gifts)Time.timeScale=8;
        await Awaitable.NextFrameAsync();
    }
    Time.captureDeltaTime=0;Time.timeScale=1;OnDemandRendering.renderFrameInterval=1;
    w.MenuKey(Key.K);await Shot("ledger");
    return errors;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
