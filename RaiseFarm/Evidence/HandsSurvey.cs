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
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",423);
    bot.HoldEra=true;
    var s=w.State;var j=w.J;
    var folder="Evidence/eras/";
    string file=folder+"hands.csv";
    File.WriteAllText(file,"era,stage,crop,implement,task,day,bed,progress,mesh,triangles,renderer,frame,inputs,errors\n");
    var dig=new bool[7];var gather=new bool[7];int captures=0;
    Time.captureDeltaTime=1f/80;
    OnDemandRendering.renderFrameInterval=1;
    for(int i=0;i<18500 && captures<14;i++){
        if(!w.AtTitle && !w.Gifts && !w.Presenting && !w.EndScreen)Time.timeScale=6;
        await Awaitable.NextFrameAsync();
        if(w.AtTitle || w.Presenting || w.Gifts || w.EndScreen || s.Dark)continue;
        int age=s.AgeIndex;
        bot.HoldEra=!(dig[age] && gather[age]);
        if(j.Row<0 || j.Progress<.26f || j.Progress>.75f || w.Mode!=0)continue;
        bool working=j.Task==TaskId.Dig && !dig[age] && s.Seeds==age;
        bool ripe=j.Task==TaskId.Reap && !gather[age] && s.cultivar[j.Row]==age;
        if(!working && !ripe)continue;
        await Awaitable.EndOfFrameAsync();
        if(j.Row<0 || age!=s.AgeIndex || j.Task!=(working?TaskId.Dig:TaskId.Reap) || j.Progress<=0 || w.Presenting || w.Gifts || w.AtTitle || s.Dark)continue;
        var obj=working?w.farmTool:w.plants[j.Row];
        var m=obj.sharedMesh;var rend=obj.GetComponent<Renderer>();
        if(working && age>0 && (!rend.enabled || !rend.gameObject.activeInHierarchy || m!=s.Age.toolMesh))throw new System.Exception($"implement {age}");
        if(ripe && (!rend.enabled || !rend.gameObject.activeInHierarchy || m!=w.data.crops[age].plant))throw new System.Exception($"crop {age}");
        long triangles=0;for(int part=0;part<m.subMeshCount;part++)triangles+=m.GetIndexCount(part)/3;
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(folder+(working?"dig-":"crop-")+age+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
        File.AppendAllText(file,System.FormattableString.Invariant($"{age},{s.Age.name},{w.data.crops[age].name},{s.Age.implement},{j.Task},{s.Day},{j.Row},{j.Progress:F3},{m.name},{triangles},{rend.enabled && rend.gameObject.activeInHierarchy},{Time.frameCount},{bot.Presses},{errors}\n"));
        if(working)dig[age]=true;else gather[age]=true;
        captures++;
    }
    if(captures!=14 || errors!=0)throw new System.Exception($"shots {captures}, errors {errors}");
    return new{captures,errors,bot.Presses};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
