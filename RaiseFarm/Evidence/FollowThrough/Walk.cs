using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RaiseFarm.Forest;
var run=File.ReadAllText("Temp/sweep-run.txt").Trim();
var csv="Evidence/FollowThrough/"+run+"Walk.csv";
string dest="Temp/Hands"+run;
Directory.CreateDirectory(dest);
string scene="Assets/RaiseFarm/Scenes/FiveSeasons.unity";
var scope=FarmArchive.Session;
FarmArchive.Session="Temp/Walk-"+Guid.NewGuid().ToString("N");
File.WriteAllText(csv,"frame,key,mode,slot,task,row,tool,water,cup,hoe,weapon,x,z,night\n");
try{
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var r=w.CaptureFarm();
    r.lesson=5;r.water=1;
    r.beds[0].phase=Phase.Ground;r.beds[1].phase=Phase.Buried;r.beds[2].phase=Phase.Ripe;
    if(!FarmArchive.Write(new FarmSlot{current=r,dawn=r},w.data))throw new Exception("fixture");
    await EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();w.ContinueFarm();
    var j=w.J;
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",501);
    Time.timeScale=1;Time.captureDeltaTime=1f/36;
    int frame=0,bad=0;
    foreach(int bed in new[]{0,1,2,1,-1,0}){
        Vector3 p=bed<0?j.creek.position:j.beds[bed].transform.position;
        j.Player.Body.enabled=false;
        w.transform.position=new Vector3(p.x,0,p.z-1.53f);
        j.Player.Body.enabled=true;
        Physics.SyncTransforms();
        for(int i=0;i<12;i++){
            bot.TestKey=Key.W;
            j.Player.Face(p+Vector3.up*.17f-w.Eye.position);
            await Awaitable.NextFrameAsync();await Awaitable.EndOfFrameAsync();
            var t=w.transform.position;
            bool cup=j.secondHand.gameObject.activeInHierarchy,hoe=j.hoe.gameObject.activeInHierarchy;
            if(cup || hoe || j.water.gameObject.activeInHierarchy || w.Armed)bad++;
            File.AppendAllText(csv,FormattableString.Invariant($"{frame},W,{w.Mode},{w.SelectedArm},{j.Task},{j.Row},{j.Equipped},{j.water.gameObject.activeInHierarchy},{cup},{hoe},{w.Shooting},{t.x:F3},{t.z:F3},{w.State.Dark}\n"));
            if(i==8){
                var img=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(dest+"/Walk-"+(frame/12).ToString("D2")+".jpg",img.EncodeToJPG(87));UnityEngine.Object.Destroy(img);
            }
            frame++;
        }
    }
    bot.TestKey=Key.None;
    Time.captureDeltaTime=.1f;w.State.CallDusk();
    for(int i=0;i<90 && !w.State.Dark;i++)await Awaitable.NextFrameAsync();
    await Awaitable.NextFrameAsync();
    File.AppendAllText(csv,$"{frame},None,{w.Mode},{w.SelectedArm},{j.Task},{j.Row},{j.Equipped},{j.water.gameObject.activeInHierarchy},{j.secondHand.gameObject.activeInHierarchy},{j.hoe.gameObject.activeInHierarchy},{w.Shooting},,,{w.State.Dark}\n");
    return new{frame,bad,w.State.Dark,w.Mode,w.SelectedArm,w.Shooting};
}finally{
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
    Time.captureDeltaTime=0;Time.timeScale=1;FarmArchive.Session=scope;
}