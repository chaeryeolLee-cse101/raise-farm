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
    async Awaitable Tap(Key key){
        bot.TestKey=key;await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
        bot.TestKey=Key.None;await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
    }
    await Tap(Key.Escape); await Tap(Key.DownArrow);await Tap(Key.DownArrow); await Tap(Key.Enter);
    await Tap(Key.Enter);await Tap(Key.Enter);await Tap(Key.S);await Shot("key-duplicate");
    await Tap(Key.I);await Shot("key-assigned");await Tap(Key.Escape);await Shot("key-guide");
    return errors;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
