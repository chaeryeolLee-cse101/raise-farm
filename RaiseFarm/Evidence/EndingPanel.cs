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
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Full",423);bot.StopAtVictory=true;
    Time.captureDeltaTime=1f/80;OnDemandRendering.renderFrameInterval=48;
    var story=new System.Text.StringBuilder("seconds,day,era,points,grain,phase,spawned,kills,remaining,inputs\n");
    var s=w.State;int lastAge=-1,lastDay=-1,lastKills=-1,lastPhase=-1;double start=Time.timeAsDouble;
    for(int i=0;i<16000 && !w.EndScreen;i++){
        if(!w.AtTitle && !w.Gifts && !w.Presenting)Time.timeScale=8;
        await Awaitable.NextFrameAsync();
        if(!w.AtTitle && (s.AgeIndex!=lastAge || s.Day!=lastDay || w.SiegePart!=lastPhase || s.Kills!=lastKills)){
            lastAge=s.AgeIndex;lastDay=s.Day;lastKills=s.Kills;lastPhase=w.SiegePart;
            story.AppendLine(System.FormattableString.Invariant($"{Time.timeAsDouble-start:F2},{s.Day},{s.AgeIndex},{s.Total},{s.farm.Harvested},{w.SiegePart},{w.Spawned},{s.Kills},{s.Remaining:F2},{bot.Presses}"));
        }
    }
    if(!w.EndScreen || w.SiegePart!=3 || !s.StoryWon || errors!=0)throw new System.Exception("Ending did not pass");
    File.WriteAllText("Evidence/final-story.csv",story.ToString());
    OnDemandRendering.renderFrameInterval=1;
    for(int i=0;i<5;i++)await Awaitable.NextFrameAsync();
    await Awaitable.EndOfFrameAsync();
    var shot=ScreenCapture.CaptureScreenshotAsTexture();
    File.WriteAllBytes("Evidence/ui/ending.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);
    return new{w.EndScreen,w.EndStats,bot.Presses,errors};
}finally{
    Application.logMessageReceived-=OnLog;
    Time.captureDeltaTime=0;Time.timeScale=1;
    OnDemandRendering.renderFrameInterval=interval;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
}
