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
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",152);
    async Awaitable Shoot(string path){
        for(int i=0;i<6;i++)await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes("Evidence/"+path+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
    }
    await Shoot("archive/title");
    w.ChooseTitle(1);await Shoot("archive/new");w.ChooseTitle(0);
    while(!s.CanAdvance){
        var f=s.farm.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(0);f.Growth(20,7);
        w.Pick(0);
    }
    w.RequestAge();
    int guard=0;while(w.Slide<.48f && guard++<900)await Awaitable.NextFrameAsync();
    await Shoot("eras/reveal");
    while(!w.Summary && guard++<1200)await Awaitable.NextFrameAsync();
    await Shoot("eras/unlocks");w.NextSlide();
    FieldInspection.Offer(w);
    await Shoot("gift");
    return new{errors,guard};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
