using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
using UnityEngine.Rendering;
int age=int.Parse(File.ReadAllText("Temp/InventionStage.txt"));
string home="Evidence/Five/",path="Assets/RaiseFarm/Scenes/FiveSeasons.unity";
string trace=home+"play"+age+".csv";
void Check(bool ok,string s){if(!ok)throw new Exception(s);}
int errors=0;
void OnLog(string msg,string trace,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var session=FarmArchive.Session;
var previous=OnDemandRendering.renderFrameInterval;
FarmArchive.Session="Temp/TestFive-"+Guid.NewGuid().ToString("N");
try{
    await EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var plan=w.data;
    var record=w.CaptureFarm();
    record.age=record.seed=age;record.day=age+1;record.lesson=5;record.land=9;record.food=35;record.lastRaid=age==4;
    foreach(var b in record.beds){b.kind=age;b.phase=Phase.Ground;}
    Check(FarmArchive.Write(new FarmSlot{current=record,dawn=record},plan),"archive");
    await EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    Check(w.HasContinue,"restore");w.ContinueFarm();
    var s=w.State;var j=w.J;var a=s.Craft;
    Check(s.AgeIndex==age && a!=null && w.Unlocks.Contains(s.Age.implement) && w.Unlocks.Contains(a.tactic),"unlocks");
    Check(a.kit.Length==3 && a.kit.All(k=>k.shape!=null) && a.kit.Select(k=>k.kind).Distinct().Count()==3,"weapons");
    Check(a.attackers.Length==3 && a.attackers.All(x=>x.era<=age) && a.attackers.Select(x=>x.line).Distinct().Count()==3,"roster");
    for(int d=1;d<=35;d++){
        for(int i=0;i<a.Count(d,false,false);i++)Check(a.Enemy(i,d,false,false).era<=age,"future");
        if(s.Final)for(int i=0;i<a.Count(d,true,false);i++)Check(a.Enemy(i,d,true,false).era<=age,"siege future");
    }
    if(!s.Final)Check(a.herald.era==age+1 && a.Enemy(a.wave.Length,s.Day,false,true).era==age+1,"preview");
    Check(w.BuildAt(0,false) && w.BuildAt(2,true),"structures");
    if(age==3)Check(w.LoadTower(0) && w.LoadTower(0) && s.bolts[0]==2,"supply");
    Check(w.walls[0].activeInHierarchy && w.stakes[2].activeInHierarchy && w.walls[0].GetComponent<MeshFilter>().sharedMesh==a.structures[0],"placement");
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",731);bot.HoldEra=true;bot.StopAtVictory=true;
    bot.NoForge=true;
    File.WriteAllText(trace,"frame,day,age,task,progress,food,grain,score,night,spawned,hp,store,inputs,event\n");
    void Log(string why){File.AppendAllText(trace,FormattableString.Invariant($"{Time.frameCount},{s.Day},{s.AgeIndex},{j.Task},{j.Progress:F3},{s.Food},{s.farm.Harvested},{s.Score},{s.Dark},{w.Spawned},{s.Health},{s.Integrity},{bot.Presses},{why}\n"));}
    var shots=new System.Collections.Generic.HashSet<string>();
    async Awaitable Snap(string key){
        if(!shots.Add(key))return;
        await Awaitable.EndOfFrameAsync();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(home+age+"-"+key+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);Log(key);
    }
    Time.captureDeltaTime=1f/80;
    bool night=false;int spawned=0;var day=s.Day;int grain=0;int pre=0;
    for(int i=0;i<3600 && s.Day==day;i++){
        Time.timeScale=w.Gifts || w.EndScreen?0:5;
        await Awaitable.NextFrameAsync();
        if(grain!=s.farm.Harvested){grain=s.farm.Harvested;Log("harvest");}
        if(!s.Dark && j.Row>=0 && j.Progress>.14f && j.Progress<.91f){
            string phase=j.Progress>.63f?"out":j.Progress>.39f?"hit":"lift";
            if(j.Task==TaskId.Dig || j.Task==TaskId.Reap || age==4 && j.Task==TaskId.Sow)await Snap(j.Task+"-"+phase);
        }
        if(!s.Dark && i%10==0 && grain>0 && s.Remaining<82 && (s.Final || s.AwaitingScout))s.CallDusk();
        if(s.Dark){
            night=true;
            if(w.Spawned!=spawned){spawned=w.Spawned;Log("wave-"+spawned);}
            if(s.PreviewSeen && pre==0){pre=1;await Snap("visitor");}
            if(s.Remaining<32 && w.Enemies.Any(e=>e.gameObject.activeInHierarchy && !e.Dead))await Snap("night");
        }
    }
    Log("dawn");
    Check(night && s.Day==day+1 && grain>0 && errors==0,"no day/harvest "+errors);
    Check(shots.Any(q=>q.StartsWith("Dig")) && shots.Any(q=>q.StartsWith("Reap")),"tool shots");
    Check(s.Final?w.SiegePart==3:pre==1 && s.Score>=s.Age.target && s.CanAdvance==(s.AgeIndex+1<w.data.ages.Length),"last wave "+spawned+" health "+w.LastHealth+" store "+w.LastHome);
    File.WriteAllText(home+"outcome"+age+".json",JsonUtility.ToJson(w.CaptureFarm()));
    return new{age,day,grain,w.LastHealth,w.LastHome,w.Strokes,w.Repelled,w.PitFalls,w.TowerShots,w.Diverted,w.FieldHits,pre,shots=shots.Count,errors};
}finally{
    Application.logMessageReceived-=OnLog;Time.captureDeltaTime=0;Time.timeScale=1;OnDemandRendering.renderFrameInterval=previous;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
    FarmArchive.Session=session;
}