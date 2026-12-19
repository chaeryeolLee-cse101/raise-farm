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
    Vector3[] anchors={new Vector3(.04f,1.79f,-3.99f),new Vector3(-.36f,1.62f,-4.22f),new Vector3(.48f,3.87f,-4.78f)};
    Vector3[] views={new Vector3(0,.09f,-.84f),new Vector3(-2.79f,.96f,-2.97f),new Vector3(-.55f,.22f,-.56f)};
    int[] fovs={60,52,62};
    string csv="previous,next,view,changed,pixels\n";
    var last=new Color32[3][];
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
        for(int v=0;v<3;v++){
            for(int frame=0;frame<5;frame++){
                await Awaitable.NextFrameAsync();
                cam.transform.SetPositionAndRotation(anchors[v],Quaternion.LookRotation(views[v]-anchors[v]));
                cam.fieldOfView=fovs[v];
            }
            await Awaitable.EndOfFrameAsync();
            if(Mathf.Abs(cam.fieldOfView-fovs[v])>.1f)throw new System.Exception("Wrong camera FOV");
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(folder+"/"+age+"-"+v+".png",shot.EncodeToPNG());
            var pix=shot.GetPixels32();
            UnityEngine.Object.Destroy(shot);
            if(age>0){
                var left=last[v];int changed=0;
                for(int i=0;i<pix.Length;i++){
                    int red=pix[i].r-left[i].r,green=pix[i].g-left[i].g,blue=pix[i].b-left[i].b;
                    if(red*red+green*green+blue*blue>=3600)changed++;
                }
                csv+=$"{age-1},{age},{v},{changed},{pix.Length}\n";
            }
            last[v]=pix;
        }
        pilot.Disconnect();
    }
    File.WriteAllText(folder+"/diff.csv",csv);
    return new{csv,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
