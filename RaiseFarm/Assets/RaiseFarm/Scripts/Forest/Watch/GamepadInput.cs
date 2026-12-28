using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmPilot
    {
        public Gamepad Controller {get;private set;}
        public GamepadState PadState;
        public void ConnectPad()
        {
            if(Controller==null)Controller=InputSystem.AddDevice<Gamepad>();
        }
        public void DisconnectPad()
        {
            if(Controller!=null && Controller.added)InputSystem.RemoveDevice(Controller);
            Controller=null;PadState=default;
        }
    }

    public static partial class FarmInput
    {
        static Gamepad Pad=>!owner?null:FarmPilot.Active?FarmPilot.Active.Controller:Gamepad.current;
        static bool padLast;
        public static bool UsingPad=>padLast && Pad!=null;
        public static void DetectDevice(Keyboard kb)
        {
            var p=Pad;
            if(p==null){padLast=false;return;}
            if(kb?.anyKey.wasPressedThisFrame==true || FarmPilot.Pointer?.leftButton.wasPressedThisFrame==true
                || FarmPilot.Pointer?.delta.ReadValue().sqrMagnitude>2)padLast=false;
            if(p.leftStick.ReadValue().sqrMagnitude>.045f || p.rightStick.ReadValue().sqrMagnitude>.045f)padLast=true;
            foreach(var control in p.allControls)
                if(control is ButtonControl button && button.wasPressedThisFrame){padLast=true;return;}
        }

        public static Vector2 Walk=>Pad?.leftStick.ReadValue()??Vector2.zero;
        public static Vector2 Look=>Vector2.Scale(Pad?.rightStick.ReadValue()??Vector2.zero,
            new Vector2(164,113))*Mathf.Min(.05f,Time.unscaledDeltaTime);
        public static bool Use=>FarmPilot.Pointer?.leftButton.isPressed==true || Pad?.rightTrigger.isPressed==true;
        public static bool Throw=>FarmPilot.Pointer?.leftButton.wasPressedThisFrame==true || Pad?.rightTrigger.wasPressedThisFrame==true;
        public static bool Guard=>FarmPilot.Pointer?.rightButton.isPressed==true || Pad?.leftTrigger.isPressed==true;
        public static bool OK=>Pad?.buttonSouth.wasPressedThisFrame==true;
        public static bool Back=>Pad?.buttonEast.wasPressedThisFrame==true;
        public static bool New=>Pad?.buttonNorth.wasPressedThisFrame==true;
        public static bool Menu=>Pad?.startButton.wasPressedThisFrame==true;
        public static bool Left=>Pad?.dpad.left.wasPressedThisFrame==true;
        public static bool Up=>Pad?.dpad.up.wasPressedThisFrame==true;
        public static bool Right=>Pad?.dpad.right.wasPressedThisFrame==true;
        public static bool Down=>Pad?.dpad.down.wasPressedThisFrame==true;

        static ButtonControl PadButton(Key action)
        {
            var p=Pad;
            if(p==null)return null;
            bool mod=p.leftShoulder.isPressed;
            if(action==Key.Escape)return p.startButton;
            if(owner.Paused){
                switch(action){
                    case Key.UpArrow:return p.dpad.up;
                    case Key.DownArrow:return p.dpad.down;
                    case Key.LeftArrow:return p.dpad.left;
                    case Key.RightArrow:return p.dpad.right;
                    case Key.Enter:return p.buttonSouth;
                    case Key.J when mod:return p.buttonWest;
                    case Key.K when mod:return p.buttonNorth;
                    default:return null;
                }
            }
            if(owner && owner.data.Five && owner.Armed && !mod){
                if(action==Key.Digit4)return p.dpad.down;
                if(action==Key.Digit5)return p.dpad.up;
                if(action==Key.Q || action==Key.Digit2)return null;
            }
            if(mod)return action switch{
                Key.Z=>p.dpad.left,Key.X=>p.dpad.right,Key.G=>p.dpad.up,Key.R=>p.dpad.down,
                Key.N=>p.rightShoulder,Key.J=>p.buttonWest,Key.K=>p.buttonNorth,Key.T=>p.buttonSouth,Key.B=>p.buttonEast,
                _=>null};
            return action switch {
                Key.Space=>p.buttonSouth,Key.LeftCtrl=>p.buttonEast,Key.E=>p.buttonNorth,Key.C=>p.buttonWest,
                Key.F=>p.rightShoulder,Key.LeftShift=>p.leftStickButton,Key.H=>p.rightStickButton,
                Key.Digit1=>p.dpad.left,Key.Digit2=>p.dpad.up,Key.Digit3=>p.dpad.right,Key.Q=>p.dpad.down,
                Key.Tab=>p.selectButton,_=>null};
        }
        public static string PadHelp=>
            "왼 스틱   이동·눌러 달리기      오른 스틱   시점·눌러 도움말\n"+
            "RT  농사·벌목·공격      LT  막기·받아치기      RB  식사\n"+
            "A  점프      B  피하기      X  제작·길게 모아치기      Y  줍기\n"+
            "방향 패드    ← 농사    ↑ 개간    → 무기    ↓ 씨앗\n"+
            (owner && owner.data.Five?"LB + ←·→ 시설    LB + ↑ 발전    Y 제작대   무기 중 ↓·↑ 교체\n":"LB 누른 채    ← 울타리    → 덫    ↑ 시대 발전    ↓ 강화\n")+
            "LB + RB  해질녘      LB + A  안내 생략      LB + B  걸음 흔들림\n"+
            "LB + X  도전 과제      LB + Y  통계      선택  수첩      시작  멈춤";
        static string PadName(Key key)=>key switch{
            Key.Z=>"LB+←",Key.X=>"LB+→",Key.G=>"LB+↑",Key.R=>"LB+↓",Key.N=>"LB+RB",
            Key.J=>"LB+X",Key.K=>"LB+Y",Key.T=>"LB+A",Key.B=>"LB+B",Key.E=>"Y",Key.C=>"X",
            Key.F=>"RB",Key.H=>"RS",Key.Tab=>"선택",Key.LeftCtrl=>"B",Key.LeftShift=>"LS",
            Key.Digit1=>"←",Key.Digit2=>"↑",Key.Digit3=>"→",Key.Q=>"↓",Key.Space=>"A",_=>Name(key)};
    }
}
