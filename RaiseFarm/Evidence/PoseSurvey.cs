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

    var folder="Evidence/looks";
    Directory.CreateDirectory(folder);
    Time.captureDeltaTime=.02f;
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    w.NewFarm();var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",122);
    foreach(var ui in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))ui.enabled=false;
    var cam=w.J.Player.Eye;
    foreach(var g in cam.GetComponentsInChildren<Renderer>(true))g.enabled=false;
    w.State.Tick(54);
    for(int i=0;i<10;i++)await Awaitable.NextFrameAsync();
    Time.timeScale=0;w.J.Player.Guided=true;
    var flag=BindingFlags.Instance|BindingFlags.NonPublic;
    var animate=typeof(Raider).GetMethod("Animate",flag);
    var awake=typeof(Raider).GetMethod("Wake",flag);
    for(int pair=0;pair<4;pair++){
        var mobs=new Raider[2];var rot=Quaternion.Euler(0,-126,0);
        for(int i=0;i<2;i++){
            var r=mobs[i]=UnityEngine.Object.Instantiate(w.data.invaders[pair*2+i]).GetComponent<Raider>();
            Vector3 spot=new Vector3(-.93f+i*1.57f,0,-2.96f);
            r.transform.rotation=rot;
            awake.Invoke(r,new object[]{100,1.42f,0,spot-rot*Vector3.forward*.71f});
            for(int frame=1;frame<=30;frame++){
                r.transform.position=spot-rot*Vector3.forward*(.71f*(1-frame/30f));
                animate.Invoke(r,new object[]{1f/60,true});
            }
        }
        for(int frame=0;frame<5;frame++){
            await Awaitable.NextFrameAsync();
            var eye=new Vector3(-.22f,1.05f,-5.73f);
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(-.21f,pair==0?.55f:.95f,-2.96f)-eye));
            cam.fieldOfView=47;
        }
        await Awaitable.EndOfFrameAsync();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(folder+"/after-"+pair+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
        foreach(var m in mobs)UnityEngine.Object.Destroy(m.gameObject);
    }
    return errors;
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
