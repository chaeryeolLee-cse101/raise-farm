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

    Directory.CreateDirectory("Evidence/defence");
    async Awaitable Photo(string caption){
        await Awaitable.EndOfFrameAsync();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes("Evidence/defence/"+caption+".png",shot.EncodeToPNG());
        UnityEngine.Object.Destroy(shot);
    }
    for(int group=0;group<4;group++){
        Time.timeScale=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        var s=w.State;
        FieldInspection.PrepareField(w,new[]{0,1,3,6}[group]);
        s.farm.Stored=25;
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",901);
        int side=FarmWatch.Bearing(w.transform.position-w.depot.position);
        w.BuildAt(side,false);w.BuildAt(side,true);
        w.J.Player.Face(w.depot.position+Vector3.up*.71f-w.Eye.position);
        Time.captureDeltaTime=1f/60;Time.timeScale=5;
        for(int f=0;f<12;f++)await Awaitable.NextFrameAsync();
        await Photo("fence-"+group);
        s.CallDusk();
        while(!s.Dark || w.Spawned<1)await Awaitable.NextFrameAsync();
        var foe=w.Enemies[0];
        while(Vector3.Distance(foe.Aim,w.Eye.position)>3.4f && s.Dark && s.Remaining>26 && !foe.Dead){
            w.J.Player.Face(foe.Aim-w.Eye.position);
            await Awaitable.NextFrameAsync();
        }
        await Photo("enemy-"+group);
        bot.Disconnect();Time.captureDeltaTime=0;
    }
    return errors;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
