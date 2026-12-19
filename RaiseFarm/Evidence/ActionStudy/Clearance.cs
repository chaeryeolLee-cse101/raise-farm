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
var old=FarmArchive.Session;
try{
    FarmArchive.Session="Temp/Hand-"+Guid.NewGuid().ToString("N");
    await EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
    await Awaitable.NextFrameAsync();
    var w=UnityEngine.Object.FindFirstObjectByType<FarmWatch>();
    var bot=w.gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",501);
    w.NewFarm();w.SelectArm(1);Time.timeScale=1;
    var j=w.J;j.Player.Face((j.beds[1].transform.position-w.Eye.position).normalized+Vector3.up*.36f);
    var rig=UnityEngine.Object.FindFirstObjectByType<ForagerArms>();
    var bones=rig.GetComponentsInChildren<Transform>(true);
    Transform Bone(string key)=>bones.First(b=>b.name==key);
    for(int i=0;i<14;i++)await Awaitable.NextFrameAsync();
    bool down=false;
    void Push(){
        if(down && InputState.currentUpdateType==InputUpdateType.Dynamic)
            InputSystem.QueueStateEvent(FarmPilot.Pointer,new MouseState().WithButton(MouseButton.Left,true));
    }
    InputSystem.onBeforeUpdate+=Push;
    try{
        Time.captureDeltaTime=1f/120;
        string table="Evidence/ActionStudy/"+File.ReadAllText("Temp/sweep-run.txt").Trim()+"Clearance.csv";
        string[] digits={"thumb","f_index","f_middle","f_ring","f_pinky"};
        File.WriteAllText(table,"tick,side,loose,thumb,index,middle,ring,pinky\n");
        float min=float.PositiveInfinity;
        for(int tick=0;tick<75;tick++){
            down=tick>=1 && tick<=5;
            await Awaitable.NextFrameAsync();await Awaitable.EndOfFrameAsync();
            var flying=GameObject.Find("Thrown spear");
            var shaft=flying?flying.transform:w.weapon;
            var bounds=w.HandArm.shape.bounds;
            foreach(string side in new[]{"L","R"}){
                if(side=="L" && tick>30)continue;
                string row=tick+","+side+","+(bool)flying;
                foreach(string digit in digits){
                    float radius=float.PositiveInfinity;
                    for(int k=1;k<=4;k++){
                        var joint=Bone(digit+".0"+Math.Min(3,k)+"."+side);
                        var position=shaft.InverseTransformPoint(k==4?joint.GetChild(0).position:joint.position);
                        position.y-=Mathf.Clamp(position.y,bounds.min.y,bounds.max.y);
                        radius=Mathf.Min(radius,position.magnitude*1000);
                    }
                    min=Mathf.Min(min,radius);
                    row+=","+radius.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                }
                File.AppendAllText(table,row+"\n");
            }
        }
        if(!w.SpearLanded || min<25)throw new Exception("check grip, minimum mm "+min);
        return new{minimumMM=min,cast=w.SpearLanded};
    }finally{
        InputSystem.onBeforeUpdate-=Push;Time.captureDeltaTime=0;
    }
}finally{
    if(FarmPilot.Active)FarmPilot.Active.Disconnect();
    FarmArchive.Session=old;
}
