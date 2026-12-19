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

    var trace=new System.Text.StringBuilder();
    for(int trial=0;trial<2;trial++){
        int seed=trial==0?902:914;
        Time.timeScale=1;Time.captureDeltaTime=0;
        OnDemandRendering.renderFrameInterval=1;
        await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        var s=w.State;
        FieldInspection.Duel(w,1,seed);
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",seed);
        OnDemandRendering.renderFrameInterval=64;
        Time.captureDeltaTime=1f/80;Time.timeScale=8;
        while(s.Dark){
            await Awaitable.NextFrameAsync();
            if(bot.Frames%5!=0)continue;
            var eye=w.Eye;
            var info="";
            foreach(var enemy in w.Enemies){
                if(!enemy || !enemy.gameObject.activeSelf || enemy.Dead)continue;
                var offset=enemy.Aim-eye.position;
                bool wall=Physics.Raycast(eye.position,offset.normalized,out RaycastHit hit,Mathf.Max(.01f,offset.magnitude-.16f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                info+=$" {enemy.GetInstanceID()} {enemy.kind}: {enemy.transform.position:F1} d{offset.magnitude:F1} a{Vector3.Angle(eye.forward,offset):F1} block={(wall?hit.collider.name:"-")} hp={enemy.Fraction:F2}";
            }
            trace.AppendLine($"{seed} {s.Remaining:F1} pos={w.transform.position:F1} marked={(w.Mark?w.Mark.GetInstanceID():0)} hits={s.Kills} charge={w.Charges}/{w.Charge:F2} parries={w.Parries} {info}");
        }
        bot.Disconnect();
    }
    File.WriteAllText("Evidence/test_results/raid-trace.txt",trace.ToString());
    return new {length=trace.Length,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
