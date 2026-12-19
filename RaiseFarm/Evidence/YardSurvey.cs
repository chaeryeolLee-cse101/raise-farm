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

    var folder="Evidence/eras";
    Directory.CreateDirectory(folder);
    Time.captureDeltaTime=.04f;
    for(int age=0;age<7;age++){
        Time.timeScale=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var s=w.State;
    w.NewFarm();
    FieldInspection.PrepareField(w,0);
    var pilot=w.gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",873);
    var j=w.J;
    var cam=j.Player.Eye;
    foreach(var ui in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))ui.enabled=false;
    foreach(var g in cam.GetComponentsInChildren<Renderer>(true))g.enabled=false;

        FieldInspection.PrepareField(w,age);
        for(int b=0;b<9;b++){
            var crop=w.data.crops[age];
            var soil=j.Rules.rows[b];s.cultivar[b]=age;
            if(b%3!=0){soil.Dig();soil.Sow(1);soil.Cover();soil.Pour(Time.timeAsDouble-(b%3==1?crop.seconds:crop.seconds*.44));}
        }
        for(int l=0;l<28;l++)await Awaitable.NextFrameAsync();
        Time.timeScale=0;
        s.Tick(s.Remaining-54);j.Player.Guided=true;
        var eye=new Vector3(3.63f,3.41f,-4.65f);
        for(int frame=0;frame<6;frame++){
            await Awaitable.NextFrameAsync();
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(-1.43f,.62f,1.469f)-eye));
            cam.fieldOfView=64;
        }
        await Awaitable.EndOfFrameAsync();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(folder+"/yard-"+age+".png",shot.EncodeToPNG());
        UnityEngine.Object.Destroy(shot);pilot.Disconnect();
    }
    return errors;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
