using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // Replay only publishes device events. It never calls an action, sets the
    // player's transform or edits the clock, inventory or combat outcome.
    public sealed partial class FarmPilot:MonoBehaviour
    {
        public enum Role { Idle, Farm, Guard, Full }
        public Role Policy {get;private set;}
        public int Presses {get;private set;}
        public int Steps {get;private set;}
        public int FarmPresses {get;private set;}
        public int Attacks {get;private set;}
        public int Blocks {get;private set;}
        public int Frames {get;private set;}
        public Key TestKey;
        public bool HoldBlock,ConfirmMenus;
        public bool HoldEra,NoForge,StopAtVictory;
        public int GiftBranch=-1;
        public static FarmPilot Active {get;private set;}
        public static Keyboard Keys=>Active?Active.keyboard:Keyboard.current;
        public static Mouse Pointer=>Active?Active.mouse:Mouse.current;
#if UNITY_EDITOR
        public int ScenarioSeed=-1;
        InputSettings priorSettings,sessionSettings;
#endif
        Keyboard keyboard;
        Mouse mouse;
        FarmWatch w;
        WatchRules s;
        Journey j;
        int goal=-1;
        bool fetching,left,right;
        float obscured;
        KeyboardState keys;
        MouseState pointer;
        System.Random random;
        int preference;
        Phase step;
        bool lastUse,lastBlock;

        public void Connect(string role,int seed)
        {
            if(Active)throw new System.InvalidOperationException("A pilot is already connected");
            Policy=(Role)System.Enum.Parse(typeof(Role),role);
            w=GetComponent<FarmWatch>();s=w.State;j=w.J;
            random=new System.Random(seed);preference=random.Next(2);
#if UNITY_EDITOR
            // The editor may yield focus during a long run. Route synthetic
            // events to the playing scene while a pilot is connected.
            priorSettings=InputSystem.settings;
            sessionSettings=Instantiate(priorSettings);
            sessionSettings.hideFlags=HideFlags.HideAndDontSave;
            sessionSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            sessionSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // InputManager deletes the default temporary instance when it
            // relinquishes ownership. Keep the exact object for Disconnect.
            var flags=priorSettings.hideFlags;
            try{
                if(flags==HideFlags.HideAndDontSave)priorSettings.hideFlags=HideFlags.DontSave;
                InputSystem.settings=sessionSettings;
            }finally{
                if(priorSettings)priorSettings.hideFlags=flags;
            }
#endif
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            Active=this;
            InputSystem.onBeforeUpdate+=Queue;
        }
        public void Disconnect()
        {
            InputSystem.onBeforeUpdate-=Queue;
            DisconnectPad();
            if(Active==this)Active=null;
            if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);
            if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);
            keyboard=null;mouse=null;
#if UNITY_EDITOR
            if(sessionSettings && InputSystem.settings==sessionSettings && priorSettings)InputSystem.settings=priorSettings;
            // Restoring settings disposes the session copy in InputManager.
            if(sessionSettings && InputSystem.settings!=sessionSettings)Destroy(sessionSettings);
            sessionSettings=priorSettings=null;
#endif
        }
        void OnDestroy()=>Disconnect();
        partial void Playback();
        void Queue()
        {
            if(InputState.currentUpdateType!=InputUpdateType.Dynamic || !w || !w.J)return;
            keys=default;pointer=default;left=right=false;
            Frames++;
            if(Policy!=Role.Idle || ConfirmMenus && (w.AtTitle || w.Gifts))Decide();
            Playback();
            if(TestKey!=Key.None)keys.Press(TestKey);
            if(HoldBlock)right=true;
            if(left && !lastUse){Presses++;if(s.Dark)Attacks++;else FarmPresses++;}
            if(right && !lastBlock){Presses++;Blocks++;}
            lastUse=left;lastBlock=right;
            if(Controller!=null)InputSystem.QueueStateEvent(Controller,PadState);
            InputSystem.QueueStateEvent(keyboard,keys);
            InputSystem.QueueStateEvent(mouse,pointer.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right));
        }
        void Press(Key key){if(!keyboard[key].isPressed){keys.Press(key);Presses++;}}
        void Decide()
        {
            if(w.AtTitle){Press(w.ConfirmNew?Key.Enter:Key.N);return;}
            if(w.EndScreen){if(!StopAtVictory)Press(Key.Enter);return;}
            if(w.Presenting){Press(w.Summary?Key.Enter:Key.Space);return;}
            if(w.Gifts){
                int branch=GiftBranch<0?(s.Day-2)%3:GiftBranch;
                Press(branch==0?Key.Digit1:branch==1?Key.Digit2:Key.Digit3);return;
            }
            if(j.Player.Guided || j.Reaching)return;
            if(s.Dark){
                goal=-1;fetching=false;
                if(Policy!=Role.Farm)Fight();
                return;
            }
            if(Policy==Role.Guard)return;
            if(Policy==Role.Full){
                if(s.CanAdvance && !HoldEra)Press(Key.G);
                if(!w.data.Five && !NoForge && s.Cost>0 && s.Food>=s.Cost)Press(Key.R);
            }
            if(w.Mode!=0){Press(Key.Digit1);return;}
            Farm();
        }
        float Aim(Vector3 point,float near)
        {
            var v=point-w.Eye.position;
            if(v.sqrMagnitude<.0001f)return 180;
            var angles=Quaternion.LookRotation(v).eulerAngles;
            var now=w.Eye.eulerAngles;
            float yaw=DeltaAngle(now.y,angles.y),pitch=DeltaAngle(angles.x,now.x);
            pointer.delta=Vector2.ClampMagnitude(new Vector2(yaw,pitch),35)/(.093f*j.Player.Sensitivity);
            v.y=0;
            if(v.magnitude>near && Abs(yaw)<30){
                if(!keyboard.wKey.isPressed)Steps++;
                keys.Press(Key.W);
                if(v.magnitude>near+2.4f){
                    if(!keyboard.leftShiftKey.isPressed)Steps++;
                    keys.Press(Key.LeftShift);
                }
            }
            return Max(Abs(yaw),Abs(pitch));
        }
        void Farm()
        {
            var land=j.Rules;var beds=land.rows;
            bool water=!w.Irrigated && j.WaterLeft==0;
            if(goal>=0 && (goal>=land.Land || beds[goal].Phase!=step)){
                goal=-1;if(lastUse)return;
            }
            if(fetching && !water){fetching=false;goal=-1;return;}
            if(goal<0 && !fetching)
            {
                float best=-999;
                for(int i=0;i<land.Land;i++)
                {
                    var phase=beds[i].Phase;
                    if(phase==Phase.Wet)continue;
                    float score=phase==Phase.Ripe?80:phase==Phase.Buried?55:phase==Phase.Seeds?45:phase==Phase.Hollow?35:10;
                    score-=Vector3.Distance(transform.position,j.beds[i].transform.position);
                    if(score<=best)continue;
                    best=score;goal=i;step=phase;
                }
                if(goal<0)return;
                fetching=water && step==Phase.Buried;
            }
            if(fetching)
            {
                var location=j.creek.position+Vector3.up*.07f;
                float off=Aim(location,1.94f);
                left=off<6 && Vector3.Distance(location,w.Eye.position)<3.05f;
                return;
            }
            var target=j.beds[goal].transform.position+Vector3.up*(step==Phase.Ripe?.48f:.13f);
            float delta=Aim(target,1.74f);
            left=delta<6 && Vector3.Distance(target,w.Eye.position)<2.83f;
        }
        int IntendedArm(Raider e)
        {
            switch(s.AgeIndex){
                case 0:return e.Beast?2:0;
                case 1:return w.Quiver>0?1:0;
                case 2:return e.role.line==RaidRole.Rider || e.Shielded?2:w.Quiver>0?1:0;
                case 3:return e.role.line==RaidRole.Ram?2:1;
                default:return !w.Primed && Vector3.Distance(e.Aim,w.Eye.position)<2.46f?0:1;
            }
        }
        void Fight()
        {
            if(Policy==Role.Full && s.Health<=64 && s.Food>=w.data.mealCost)Press(Key.F);
            Raider best=null;float nearest=float.MaxValue;
            foreach(var e in w.Enemies){
                if(!e || !e.gameObject.activeSelf || e.Dead)continue;
                float score=Vector3.Distance(e.Aim,w.Eye.position)+.45f*Vector3.Distance(e.Aim,w.depot.position);
                if(score>=nearest)continue;
                nearest=score;best=e;
            }
            if(!best){
                var wait=w.depot.position+new Vector3(1.23f,1.1f,preference==1?.5f:-.5f);
                if(Vector3.Distance(wait,w.Eye.position)>1.38f)Aim(wait,.87f);
                return;
            }
            if(w.data.Five && !w.Armed){
                Press(Key.Digit3);
                return;
            }
            bool full=Policy==Role.Full;
            if(full && w.data.Five){
                int slot=IntendedArm(best);
                if(s.Goods.Next(slot,false)<0 || slot==1 && w.SpearLanded && s.Goods.Tool(s.Goods.Next(slot,false)).kind==ActionKind.StoneSpear)slot=0;
                if(w.SelectedArm!=slot){
                    Press(slot==2?Key.Digit5:slot==1?Key.Digit4:Key.Digit3);
                    return;
                }
                var tool=w.HandArm;
                float off=Aim(best.Aim,tool.Projectile?4.1f:tool.range*.53f);
                float d=Vector3.Distance(best.Aim,w.Eye.position);
                if(best.aimingAtPlayer && best.wind>0 && best.wind<=.18f){
                    if(best.Ranged && w.DodgeReady<=0)Press(Key.LeftCtrl);
                    else right=true;
                    return;
                }
                if(tool.kind==ActionKind.Matchlock && !w.Primed){if(w.Loading<=0)Press(Key.R);return;}
                if(off<13 && d<tool.range){
                    if(best.Shielded && w.CanWind)keys.Press(Key.C);
                    else left=true;
                }
                return;
            }
            float angle=Aim(full && best.Machine?best.Weak:best.Aim,s.Age.reach>5?5.4f:1.28f);
            float distance=Vector3.Distance(w.Eye.position,best.Aim);
            // Step clear of a trunk (or back out of a target's chest) if
            // holding a straight line has failed to acquire a clear target.
            obscured=angle<15 && w.Mark!=best && distance<s.Age.reach?obscured+Time.deltaTime:0;
            if(obscured>.25f || distance<1.4f){
                keys.Set(Key.W,false);
                keys.Press(distance<1.4f?Key.S:(preference==1?Key.A:Key.D));
                if(obscured>1.2f){preference=1-preference;obscured=0;}
            }
            if(full){
                if(best.aimingAtPlayer && best.wind>0 && best.wind<=.18f){
                    if(best.Ranged && w.DodgeReady<=0)Press(Key.LeftCtrl);
                    else right=true;
                    return;
                }
                if(distance<s.Age.reach+1.92f){
                    if(best.Fraction*s.Age.life*1.29f<s.Damage && !best.Shielded)left=angle<10;
                    else {
                        if(!keyboard.cKey.isPressed)Presses++;
                        keys.Press(Key.C);
                    }
                }
                return;
            }
            right=best.aimingAtPlayer && best.wind>0 && best.wind<.34f;
            left=!right && angle<11 && Vector3.Distance(w.Eye.position,best.Aim)<s.Age.reach;
        }
    }
}
