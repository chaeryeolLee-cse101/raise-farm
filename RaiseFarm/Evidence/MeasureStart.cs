using RaiseFarm.Forest;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Reflection;
var path="Evidence/baseline";
Directory.CreateDirectory(path);
var scenePath="Assets/RaiseFarm/Scenes/HearthWatch.unity";
int errors=0;
void OnLog(string msg,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
try{
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();var s=w.State;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",225);
    Time.timeScale=6;Time.captureDeltaTime=1f/90;
    var csv="day,grain,result,wallFPS,errors,frames,realSeconds,age,kills,inputs,attacks,blocks,scoreTotal,food\n";
    for(int day=1;day<=3;day++){
        var start=Time.realtimeSinceStartupAsDouble;
        var first=Time.frameCount;int goods=0;int n=bot.Presses;int kills=0;int a=bot.Attacks,b=bot.Blocks;
        bool rest=w.Calm;int old=s.Survived;
        while(s.Day==day){
            goods=System.Math.Max(goods,w.DayYield);
            if(s.Dark)kills=s.Kills;
            if(Time.realtimeSinceStartupAsDouble-start>200)throw new System.TimeoutException();
            await Awaitable.NextFrameAsync();
        }
        var elapsed=Time.realtimeSinceStartupAsDouble-start;int frames=Time.frameCount-first;
        string result=rest?"rest":s.Survived>old?"win":"lost";
        csv+=System.FormattableString.Invariant($"{day},{goods},{result},{frames/elapsed:F2},{errors},{frames},{elapsed:F3},{s.Age.name},{s.Kills},{bot.Presses-n},{bot.Attacks-a},{bot.Blocks-b},{s.Total},{s.Food}\n");
        File.WriteAllText(path+"/days.csv",csv);
    }
    bot.Disconnect();
    Time.captureDeltaTime=0;Time.timeScale=1;
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();s=w.State;
    var j=w.J;
    Time.timeScale=0;
    var setter=typeof(FarmWatch).GetMethod("SetEra",BindingFlags.NonPublic|BindingFlags.Instance);
    var cam=j.Player.Eye;
    for(int i=0;i<7;i++){
        if(i>0){
            while(!s.CanAdvance){
                var f=j.Rules.rows[0];f.Clear();f.Dig();f.Sow(1);f.Cover();f.Pour(1);
                f.Growth(20,w.data.crops[s.cultivar[0]].seconds);
                if(!s.Harvest(0))throw new System.Exception("age fixture failed");
            }
            s.Advance();setter.Invoke(w,null);
        }
        var eye=new Vector3(-.4f,1.67f,-5.2f);
        for(int k=0;k<4;k++){
            await Awaitable.NextFrameAsync();
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(-1.27f,.7f,-1.65f)-eye));
        }
        await Awaitable.EndOfFrameAsync();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(path+"/era-"+i+".png",shot.EncodeToPNG());
        UnityEngine.Object.Destroy(shot);
    }
    return new{csv,errors,Screen.width,Screen.height};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
