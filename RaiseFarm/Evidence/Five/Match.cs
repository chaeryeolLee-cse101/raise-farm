using System;
using System.IO;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
int age=int.Parse(File.ReadAllText("Temp/InventionStage.txt"));
int errors=0;
void OnLog(string m,string trace,LogType k){if(k==LogType.Error || k==LogType.Exception || k==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var original=FarmArchive.Session;
FarmArchive.Session="Temp/Duels-"+Guid.NewGuid().ToString("N");
try{
    await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var routine=w.CompareArms(age);
    try{while(routine.MoveNext())await Awaitable.NextFrameAsync();}finally{(routine as IDisposable)?.Dispose();}
    if(errors>0)throw new Exception("encounter errors "+errors);
    return new{age,errors,count=File.ReadAllLines("Evidence/Five/duel"+age+".csv").Length-1};
}finally{
    Application.logMessageReceived-=OnLog;
    FarmArchive.Session=original;
}
