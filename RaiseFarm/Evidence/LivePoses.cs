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
    var pilot=w.gameObject.AddComponent<FarmPilot>();pilot.Connect("Full",423);pilot.StopAtVictory=true;
    var seen=new int[8];var turns=new float[8];var broken=new int[8];var falls=new int[8];var speeds=new double[8];var lifted=new double[8];var count=new int[8];
    var contacts=new System.Collections.Generic.Dictionary<Raider,(int frame,Vector3 root,Quaternion turn,Vector3[] foot,bool[] ground)>();
    Time.captureDeltaTime=.0125f;OnDemandRendering.renderFrameInterval=35;
    int tick=0;
    for(;tick<8500 && !w.EndScreen;tick++){
        if(!w.AtTitle && !w.Presenting && !w.Gifts)Time.timeScale=4;
        await Awaitable.NextFrameAsync();
        if(!w.State.Dark)continue;
        foreach(var r in w.Enemies){
            if(!r.gameObject.activeSelf)continue;
            int kind=(int)r.kind;
            seen[kind]++;
            if(r.Dead){falls[kind]++;continue;}
            if(!r.Beast && !r.Flying){
                if(Mathf.Abs(Vector3.Dot(r.body.Find("Guard").up,r.body.right))>.9f && Mathf.Abs(Vector3.Dot(r.body.Find("Strike").up,r.body.right))>.9f)broken[kind]++;
            }
            bool paired=contacts.TryGetValue(r,out var prev) && prev.frame==tick-1;
            float turn=paired?Quaternion.Angle(prev.turn,r.transform.rotation):0;
            if(paired)turns[kind]=Mathf.Max(turns[kind],turn/.05f);
            var sole=new Vector3[r.legs.Length];
            var stance=new bool[sole.Length];
            for(int i=0;i<sole.Length;i++){
                sole[i]=r.transform.InverseTransformPoint(r.forelegs[i].TransformPoint(new Vector3(0,r.forelegs[i].GetComponent<MeshFilter>().sharedMesh.bounds.min.y,.024f)));
                stance[i]=r.Stance(i);
                if(!paired || !stance[i] || !prev.ground[i])continue;
                var delta=(prev.root-r.transform.position).magnitude;
                if(delta<=.00001f)continue;
                count[kind]++;speeds[kind]+=delta;lifted[kind]+=prev.foot[i].z-sole[i].z;
            }
            contacts[r]=(tick,r.transform.position,r.transform.rotation,sole,stance);
        }
    }
    string csv="enemy,visible_ticks,bind_poses,death_ticks,turn_deg_sec,contact_intervals,root_m,backward_sole_m,diff_percent\n";
    for(int i=0;i<8;i++)csv+=System.FormattableString.Invariant($"{(RaiderKind)i},{seen[i]},{broken[i]},{falls[i]},{turns[i]:F2},{count[i]},{speeds[i]:F4},{lifted[i]:F4},{(speeds[i]>0?System.Math.Abs(1-lifted[i]/speeds[i])*100:0):F3}\n");
    File.WriteAllText("Evidence/looks/raid.csv",csv);
    return new{w.EndScreen,csv,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
