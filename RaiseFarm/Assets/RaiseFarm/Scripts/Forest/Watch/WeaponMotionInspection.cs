#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static void RequireMotion(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException(detail);
        }

        // Exercise the real input loop. The camera crosses three different
        // prompts without a click, then the same targets receive a click.
        public System.Collections.IEnumerator CheckManualEquipment()
        {
            var bot=gameObject.AddComponent<FarmPilot>();
            bot.Connect("Idle",501);
            bool held=false;
            void Input(){
                if(held && InputState.currentUpdateType==InputUpdateType.Dynamic)
                    InputSystem.QueueStateEvent(FarmPilot.Pointer,new MouseState().WithButton(MouseButton.Left,true));
            }
            InputSystem.onBeforeUpdate+=Input;
            try{
                NewFarm();Time.captureDeltaTime=1f/36;
                var r=CaptureFarm();r.water=1;r.lesson=5;
                r.beds[0].phase=Phase.Ground;r.beds[1].phase=Phase.Buried;r.beds[2].phase=Phase.Ripe;
                State.Restore(r);J.RestoreClearing(r);SetEra();
                bot.TestKey=Key.Digit1;yield return null;yield return null;
                bot.TestKey=Key.W;yield return null;yield return null;
                RequireMotion(FieldToolDrawn && J.hoe.gameObject.activeInHierarchy &&
                    farmTool.sharedMesh==State.Age.toolMesh,"selected field tool lost while walking");
                bot.TestKey=Key.Digit1;yield return null;yield return null;
                bot.TestKey=Key.None;yield return null;
                RequireMotion(!FieldToolDrawn && !J.hoe.gameObject.activeInHierarchy,"field tool did not stow");
                foreach(int i in new[]{0,2,-1,1}){
                    Vector3 p=i<0?J.creek.position:J.beds[i].transform.position;
                    J.Player.Body.enabled=false;transform.position=new Vector3(p.x,0,p.z-1.53f);J.Player.Body.enabled=true;
                    Physics.SyncTransforms();
                    J.Player.Face(p+Vector3.up*.17f-Eye.position);
                    bot.TestKey=Key.W;
                    for(int f=0;f<8;f++){
                        yield return null;
                        RequireMotion(!Armed && J.secondHand.gameObject.activeInHierarchy==(i<0 || i==1) &&
                            J.water.gameObject.activeInHierarchy==(i==1) && !J.hoe.gameObject.activeInHierarchy,"approach or carry "+i);
                    }
                    bot.TestKey=Key.None;
                    var expected=i switch{0=>TaskId.Dig,2=>TaskId.Reap,-1=>TaskId.Fetch,_=>TaskId.Water};
                    RequireMotion(J.Task==expected,"prompt "+expected+" got "+J.Task);
                    held=true;
                    yield return null;yield return null;
                    bool cup=i==1 || i<0;
                    RequireMotion(J.secondHand.gameObject.activeInHierarchy==cup &&
                        J.hoe.gameObject.activeInHierarchy!=cup,"explicit work "+i);
                    if(i<0){
                        held=false;yield return null;yield return null;
                        RequireMotion(!J.WaterInHands && !J.water.gameObject.activeInHierarchy,"cancelled scoop filled hands");
                        held=true;
                        for(int n=0;n<120 && !J.WaterInHands;n++)yield return null;
                        held=false;yield return null;yield return null;
                        RequireMotion(J.WaterInHands && J.water.gameObject.activeInHierarchy,"water did not lift");
                        J.Player.Body.enabled=false;transform.position=new Vector3(0,0,-5);J.Player.Body.enabled=true;
                        J.Player.Face(Vector3.forward);
                        for(int n=0;n<9;n++)yield return null;
                        RequireMotion(J.water.gameObject.activeInHierarchy && J.secondHand.gameObject.activeInHierarchy,
                            "hands lost water away from brook");
                        continue;
                    }
                    if(i==1){
                        for(int n=0;n<120 && J.WaterInHands;n++)yield return null;
                        RequireMotion(!J.WaterInHands && J.WaterLeft==data.waterCapacity-1,"pour did not consume one use");
                    }
                    held=false;yield return null;yield return null;
                    RequireMotion(!J.secondHand.gameObject.activeSelf && !J.hoe.gameObject.activeSelf && !J.water.gameObject.activeSelf,"released "+i);
                }
                PrepareTestWeapon(1);
                State.CallDusk();State.Tick(7);
                yield return null;yield return null;
                RequireMotion(State.Dark && !Armed && !Shooting,"automatic draw at dusk");
                bot.TestKey=Key.Digit4;yield return null;yield return null;
                RequireMotion(Shooting && SelectedArm==1,"explicit draw at night");
                bot.TestKey=Key.W;yield return null;yield return null;
                RequireMotion(Shooting && SelectedArm==1,"walking unequipped weapon");
                var bones=J.liveHands.GetComponentsInChildren<Transform>(true);
                foreach(var suffix in new[]{".L",".R"}){
                    Transform B(string joint)=>Array.Find(bones,b=>b.name==joint+suffix);
                    var hub=B("hand");
                    if(suffix==".L"){
                        var index=B("f_index.03").GetChild(0);
                        var thumb=B("thumb.03").GetChild(0);
                        float separation=Vector3.Distance(index.position,thumb.position);
                        RequireMotion(separation>.011f && separation<.026f,"open or crossed support grip "+separation);
                    }
                    RequireMotion(Vector3.Distance(hub.position,HandSocket+weapon.up*(suffix==".L"?SupportDistance:0))<.105f,"wrist beyond grip");
                    foreach(string joint in new[]{"thumb.02","thumb.03","f_index.03","f_pinky.03"}){
                        float gap=Vector3.Cross(B(joint).position-weapon.position,weapon.up).magnitude;
                        RequireMotion(gap>.025f && gap<.047f,joint+suffix+" off shaft "+gap);
                    }
                }
                State.Tick(99);yield return null;yield return null;
                RequireMotion(State.Dark && Rush && !Cleared,"timeout cannot win");
                while(Spawned<State.Wave)NewFoe(Spawned);
                foreach(var enemy in pack)if(Live(enemy))Hurt(enemy,enemy.hp);
                yield return null;yield return null;
                RequireMotion(!State.Dark && Armed && SelectedArm==1,"dawn changed slot");
            }finally{
                InputSystem.onBeforeUpdate-=Input;bot.Disconnect();Time.captureDeltaTime=0;
            }
        }

        public void CheckGripPaths()
        {
            int count=0;
            foreach(var era in data.inventions)foreach(var gear in era.kit){
                var kind=gear.kind;
                if(!WeaponMotion.Driven(kind))continue;
                count++;
                var first=WeaponMotion.Sample(kind,0,true);
                var prev=first;
                float speed=0,when=0;
                for(int i=1;i<=120;i++){
                    float t=i/120f;
                    var pose=WeaponMotion.Sample(kind,t,true);
                    float step=Vector3.Distance(pose.position,prev.position);
                    RequireMotion(step<.031f && Quaternion.Angle(pose.rotation,prev.rotation)<7,kind+" discontinuity "+t);
                    if(step>speed){speed=step;when=t;}
                    prev=pose;
                }
                RequireMotion(Vector3.Distance(first.position,prev.position)<.0001f &&
                    Quaternion.Angle(first.rotation,prev.rotation)<.1f,kind+" recovery");
                if(kind==ActionKind.StoneSpear){
                    var rest=WeaponMotion.Sample(kind,0,false);
                    RequireMotion(Vector3.Distance(first.position,rest.position)<.0001f &&
                        Quaternion.Angle(first.rotation,rest.rotation)<.1f,"spear changed pose on target acquisition");
                    var tip=HandTip(rest);
                    var loaded=HandTip(WeaponMotion.Sample(kind,.286f,false));
                    RequireMotion(tip.y<-.09f && loaded.x>.27f && loaded.y>0,"cast obstructs reticle");
                    Vector3 HandTip(Pose pose)=>pose.position+pose.rotation*Vector3.up*(gear.shape.bounds.max.y+SpearGrip);
                }
                if(kind is ActionKind.Sword or ActionKind.Sabre or ActionKind.LongBlade){
                    // A smooth normalized path can still snap with a short weapon
                    // period. Compare wrist rotations in actual attack time.
                    foreach(bool reverse in new[]{false,true}){
                        Quaternion Wrist(float phase)=>WeaponMotion.Sample(kind,phase,false,reverse).rotation*
                            Quaternion.Euler(0,WeaponMotion.CutRoll(phase),0);
                        var wrist=Wrist(0);
                        int ticks=Mathf.CeilToInt(36*gear.period);
                        for(int tick=1;tick<=ticks;tick++){
                            var next=Wrist(Mathf.Min(1,tick/(36*gear.period)));
                            RequireMotion(Quaternion.Angle(wrist,next)<22,kind+" wrist jump "+tick);
                            wrist=next;
                        }
                    }
                }
                if(WeaponMotion.CanLink(kind)){
                    var left=WeaponMotion.Sample(kind,0,false,true);
                    var outwards=WeaponMotion.Sample(kind,.62f,false,true);
                    var last=WeaponMotion.Sample(kind,1,false,true);
                    RequireMotion(left.position.x<0 && outwards.position.x>0 &&
                        Vector3.Distance(last.position,first.position)<.001f &&
                        Quaternion.Angle(first.rotation,last.rotation)<.1f,kind+" backhand");
                }
                RequireMotion(when>.25f && when<.62f,kind+" peak speed "+when);
            }
            RequireMotion(count==9,"arsenal coverage");
        }

        public void CheckReplayArchive()
        {
            NewFarm();
            RequireMotion(SaveNow(),"isolated save");
            var scope=FarmArchive.Session;
            try{
                FarmArchive.Session="Temp/Unexpected-"+Guid.NewGuid().ToString("N");
                RequireMotion(!SaveNow() && FarmArchive.Read(data,out _)==null,"save callback escaped its session");
            }finally{FarmArchive.Session=scope;}
        }

        public void CheckWeaponContact(int hz)
        {
            NewFarm();PrepareTestWeapon(1);State.BeginNight();Mode=2;BeginRaid();
            var target=NewFoe(0);
            J.Player.Body.enabled=false;
            try{
                transform.position=new Vector3(-1.8f,0,-1.61f);
                float dt=1f/hz;
                foreach(int trial in new[]{0,1,2,3}){
                    bool axe=trial==0,cast=trial==2,evade=trial==3;
                    ResetArsenal();StrikeReset();SelectArm(axe?0:1);shotAt=0;
                    target.Wake(500,0,0,transform.position+Vector3.right*(cast?3.87f:1.36f));
                    Eye.rotation=Quaternion.LookRotation(target.Aim-Eye.position);
                    Physics.SyncTransforms();
                    bool released=false;
                    int hits=0;
                    for(int i=0;i<hz*2;i++){
                        if(evade && i==2){
                            // Turning towards an enemy outside jab range mid-thrust
                            // must not silently turn the jab into a ranged hit.
                            target.transform.position+=Vector3.right*3;
                            Eye.rotation=Quaternion.LookRotation(target.Aim-Eye.position);
                        }
                        int before=target.hp;
                        FlySpear(dt,false);
                        Wield(dt,i==0,false);
                        if(cast && SpearLanded && !released){
                            released=true;
                            RequireMotion(thrown && !Shooting && EmptySpearHand && InFlight,"ownership at release");
                            RequireMotion(Vector3.Distance(thrown.position,weapon.position)<.0001f &&
                                Quaternion.Angle(thrown.rotation,weapon.rotation)<.1f,"discontinuous release");
                        }
                        if(target.hp!=before){
                            hits++;
                            RequireMotion(cast?released && elapsed>=travel:connected,"early damage");
                        }
                    }
                    RequireMotion(hits==(evade?0:1) && released==cast && SpearLanded==cast,"trial "+trial+" at "+hz+" Hz / hits "+hits);
                    if(cast){
                        RequireMotion(!InFlight && Vector3.Distance(thrown.position+thrown.up*tipLength,groundTip)<.001f &&
                            groundTip.y<target.Aim.y-.15f,"spear suspended at target");
                        // This throw runs along the flat lane. Checking the tip
                        // alone failed to detect a butt hanging half a metre up.
                        float nose=10,butt=10,low=10;
                        var shape=projectile.shape;
                        float bottom=shape.bounds.min.y,top=shape.bounds.max.y;
                        foreach(var point in shape.vertices){
                            float h=thrown.TransformPoint(point).y;
                            low=Mathf.Min(h,low);
                            if(point.y<bottom+.19f)butt=Mathf.Min(butt,h);
                            if(point.y>top-.29f)nose=Mathf.Min(nose,h);
                        }
                        RequireMotion(nose<=.015f && butt<=.015f && low>=-.002f &&
                            Mathf.Abs(thrown.up.y)<=Mathf.Sin(2*Mathf.Deg2Rad),
                            $"spear rest at {hz} Hz: nose {nose}, butt {butt}, lowest {low}, pitch sine {thrown.up.y}");
                        Wield(dt,false,true);
                        RequireMotion(!Blocking,"empty hand guard");
                    }
                }
            }finally{ResetArsenal();J.Player.Body.enabled=true;}
        }
    }
}
#endif
