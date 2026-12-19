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
var phase=File.ReadAllText("Temp/motion-run.txt").Trim();
bool later=phase=="Arsenal",combat=phase=="Contact";
var dest="Temp/Hands"+phase;
Directory.CreateDirectory(dest);
var csv="Evidence/WeaponMotion/"+phase+".csv";
File.WriteAllText(csv,"action,index,button,visible,hand,positionX,positionY,positionZ,shaftX,shaftY,shaftZ,wristX,wristY,wristZ,wristDegrees,loose,flightX,flightY,flightZ,shaftDot"+(combat?",enemyHealth":"")+"\n");
int errors=0;
void OnLog(string msg,string trace,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors++;}
Application.logMessageReceived+=OnLog;
var session=FarmArchive.Session;
bool use=false;
void Push(){
    if(InputState.currentUpdateType==InputUpdateType.Dynamic && use)InputSystem.QueueStateEvent(FarmPilot.Pointer,new MouseState().WithButton(MouseButton.Left,true));
}
int total=0;
try{
    for(int age=later?1:0;age<(later?5:combat?3:1);age++){
        FarmArchive.Session="Temp/TestGear-"+Guid.NewGuid().ToString("N");
        await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
        await Awaitable.NextFrameAsync();
        var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
        if(later){
            var record=w.CaptureFarm();
            record.age=record.seed=age;record.day=age+1;record.lesson=5;record.land=9;record.food=35;record.lastRaid=age==4;
            foreach(var b in record.beds){b.kind=age;b.phase=Phase.Ground;}
            if(!FarmArchive.Write(new FarmSlot{current=record,dawn=record},w.data))throw new Exception("archive");
            await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
            await Awaitable.NextFrameAsync();
            w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
            if(!w.HasContinue)throw new Exception("restore");
            w.ContinueFarm();
        }
        var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",501);
        InputSystem.onBeforeUpdate+=Push;
        if(!later)w.NewFarm();
        Time.captureDeltaTime=1f/36;Time.timeScale=1;
        var j=w.J;
        j.Player.Face((j.beds[1].transform.position-w.Eye.position).normalized+Vector3.up*.36f);
        var rig=UnityEngine.Object.FindFirstObjectByType<ForagerArms>();
        var wrist=rig.GetComponentsInChildren<Transform>(true).First(t=>t.name=="hand.R");
        Raider opponent=null;
        if(combat){
            // Let the raid start and use the first spawned enemy. Hold its
            // position through the wind-up for a reproducible contact.
            w.State.CallDusk();Time.captureDeltaTime=.08f;
            for(int frame=0;frame<150 && w.Enemies.Count==0;frame++)await Awaitable.NextFrameAsync();
            if(w.Enemies.Count==0)throw new Exception("missing raid");
            Time.captureDeltaTime=1f/36;opponent=w.Enemies[0];
            j.Player.Body.enabled=false;
            w.transform.position=new Vector3(-1.8f,0,-1.61f);
            j.Player.Body.enabled=true;
            opponent.transform.SetPositionAndRotation(w.transform.position+Vector3.right*(age==2?4.32f:1.48f),Quaternion.LookRotation(Vector3.left));
            typeof(Raider).GetField("stagger",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(opponent,1.8f);
            Physics.SyncTransforms();j.Player.Face(opponent.Aim-w.Eye.position);w.MessageUntil=0;
        }
        foreach(int slot in combat?new[]{age==0?0:1}:!later?new[]{0,2,1}:age<3?new[]{0,2}:new[]{0}){
            w.SelectArm(slot);
            for(int f=0;f<14;f++)await Awaitable.NextFrameAsync();
            if(w.SelectedArm!=slot || !w.Shooting)throw new Exception("not equipped "+slot);
            if(combat && w.Mark!=opponent)throw new Exception("no target "+age);
            var prev=wrist.rotation;float distance=0;var last=w.weapon.localPosition;
            for(int i=0;i<43;i++){
                use=i==3 || i==4;
                await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();
                distance+=Vector3.Distance(last,w.weapon.localPosition);last=w.weapon.localPosition;
                var name=combat && age==1?"Jab":w.HandArm.kind.ToString();
                var img=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(dest+"/"+name+"-"+i.ToString("D2")+".jpg",img.EncodeToJPG(87));UnityEngine.Object.Destroy(img);
                Vector3 p=w.weapon.localPosition,d=w.Eye.InverseTransformDirection(w.weapon.up),hand=w.Eye.InverseTransformPoint(wrist.position);
                var flying=GameObject.Find("Thrown spear");var v=flying?w.Eye.InverseTransformPoint(flying.transform.position):Vector3.zero;
                float angle=Quaternion.Angle(prev,wrist.rotation);prev=wrist.rotation;
                float dot=flying?Vector3.Dot(flying.transform.up,w.weapon.up):0;
                File.AppendAllText(csv,FormattableString.Invariant($"{name},{i},{use},{w.Shooting},{rig.skin.enabled},{p.x:F4},{p.y:F4},{p.z:F4},{d.x:F4},{d.y:F4},{d.z:F4},{hand.x:F4},{hand.y:F4},{hand.z:F4},{angle:F2},{(bool)flying},{v.x:F4},{v.y:F4},{v.z:F4},{dot:F4}")+(combat?FormattableString.Invariant($",{opponent.Fraction:F4}"):"")+"\n");
                total++;
            }
            if(distance<.25f)throw new Exception("idle "+w.HandArm.label);
        }
        if(combat){
            if(opponent.Fraction>=1 || w.SpearLanded!=(age==2))throw new Exception("contact "+age);
            if(age==2){
                j.Player.Body.enabled=false;w.transform.position+=Vector3.right*3;
                j.Player.Body.enabled=true;bot.TestKey=Key.E;
                for(int i=0;i<3;i++)await Awaitable.NextFrameAsync();
                bot.TestKey=Key.None;
                if(w.SpearLanded || w.Reclaimed!=1)throw new Exception("pickup");
            }
        }
        if(!combat && !later && !w.SpearLanded)throw new Exception("no throw");
        InputSystem.onBeforeUpdate-=Push;
        bot.Disconnect();
    }
    if(errors>0)throw new Exception("errors "+errors);
    return new{total,errors};
}finally{
    InputSystem.onBeforeUpdate-=Push;Application.logMessageReceived-=OnLog;
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
    Time.captureDeltaTime=0;Time.timeScale=1;FarmArchive.Session=session;
}