using System;
using System.Reflection;
using System.IO;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
var session=FarmArchive.Session;
int errors=0,passed=0;
string result="Evidence/Five/sites.txt";
File.WriteAllText(result,"Five playable invention chapters\n");
void Note(string line){File.AppendAllText(result,line+"\n");}
void Log(string m,string trace,LogType k){if(k==LogType.Error || k==LogType.Assert || k==LogType.Exception){errors++;Note(m+" "+trace);}}
Application.logMessageReceived+=Log;
try{
    for(int i=0;i<5;i++){
        FarmArchive.Session="Temp/CheckFive-"+Guid.NewGuid().ToString("N");
        await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        try{w.CheckInvention(i);Note("Pass "+i);passed++;}
        catch(Exception e){Note(e.ToString());}
    }
    if(errors!=0 || passed!=5)throw new Exception(File.ReadAllText(result));
    return new{passed,errors};
}finally{
    Application.logMessageReceived-=Log;FarmArchive.Session=session;
}