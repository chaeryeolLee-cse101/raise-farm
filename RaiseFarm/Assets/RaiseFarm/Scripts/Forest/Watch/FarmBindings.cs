using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RaiseFarm.Forest
{
    // Gameplay uses logical buttons. Confirmation, navigation and capture read
    // physical keys directly, so a binding cannot lock the user out of settings.
    public static partial class FarmInput
    {
        public static readonly Key[] Actions={
            Key.W,Key.S,Key.A,Key.D,Key.LeftShift,Key.Space,Key.LeftCtrl,Key.B,Key.E,
            Key.Digit1,Key.Digit2,Key.Digit3,Key.Q,Key.C,Key.F,Key.Z,Key.X,Key.R,
            Key.G,Key.N,Key.Tab,Key.H,Key.T,Key.J,Key.K};
        internal static readonly string[] Names={
            "앞으로","뒤로","왼쪽","오른쪽","달리기","점프","피하기","걸음 흔들림","줍기와 놓기",
            "농사","개간","무기","씨앗 변경","제작·모아치기","식사","울타리","덫","무기 강화",
            "시대 발전","해질녘","수첩","도움말","안내 생략","도전 과제","통계"};
        static FarmWatch owner;
        static readonly Regex Labels=new(@"(?<![A-Za-z0-9#])(?:[A-Z]|Ctrl|Shift|Space|Tab|[123](?= +(농사|개간|무기|표시한)))(?![A-Za-z0-9])");
        public static string Name(Key k)=>k switch {
            Key.LeftShift=>"Shift",Key.LeftCtrl=>"Ctrl",Key.RightShift=>"우Shift",Key.RightCtrl=>"우Ctrl",
            _=>k.ToString().Replace("Digit","")};
        static bool CanUse(Key k)=>(k>=Key.A && k<=Key.Z)||(k>=Key.Digit1 && k<=Key.Digit0)||
            k is Key.Space or Key.LeftShift or Key.LeftCtrl or Key.RightCtrl or Key.RightShift or Key.Tab;
        public static Key Assigned(Key action)
        {
            if(!owner)return action;
            int index=Array.IndexOf(Actions,action);
            return index<0?action:(Key)owner.Options.buttons[index];
        }
        static string ReplaceLabel(Match token)
        {
            for(int i=0;i<Actions.Length;i++)if(Name(Actions[i])==token.Value)
                return UsingPad?PadName(Actions[i]):Name(Assigned(Actions[i]));
            return token.Value;
        }
        public static string Hints(string original)
        {
            if(!owner || (!customized && !UsingPad) || string.IsNullOrEmpty(original))return original;
            string text=Labels.Replace(original,ReplaceLabel);
            return UsingPad?text.Replace("왼쪽","RT").Replace("오른쪽","LT").Replace("Esc","B"):text;
        }
        public static bool Held(Key key)=>FarmPilot.Keys?[Assigned(key)].isPressed==true || PadButton(key)?.isPressed==true;
        public static bool Pressed(Key key)=>FarmPilot.Keys?[Assigned(key)].wasPressedThisFrame==true || PadButton(key)?.wasPressedThisFrame==true;

        static bool customized;
        internal static void Attach(FarmWatch w)
        {
            owner=w;
            var keys=w.Options.buttons;
            if(keys?.Length!=Actions.Length){Reset();return;}
            customized=false;
            for(int i=0;i<keys.Length;i++){
                if(owner.data.Five && (Key)keys[i] is Key.Digit4 or Key.Digit5){Reset();return;}
                if(!CanUse((Key)keys[i]) || Array.IndexOf(keys,keys[i])!=i){Reset();return;}
                customized|=(int)Actions[i]!=keys[i];
            }
        }
        internal static void Detach(FarmWatch w){if(owner==w)owner=null;}
        internal static void Reset()
        {
            owner.Options.buttons=Array.ConvertAll(Actions,key=>(int)key);
            customized=false;
        }
        internal static string Assign(int index,Key physical)
        {
            if(owner.data.Five && physical is Key.Digit4 or Key.Digit5)return "4와 5는 원거리 무기와 시대 장비에 써요.";
            if(!CanUse(physical))return "문자, 숫자, Shift, Ctrl, Tab 또는 Space를 누르세요.";
            var map=owner.Options.buttons;
            int other=Array.IndexOf(map,(int)physical);
            if(other>=0 && other!=index)return Name(physical)+"   ·   "+Names[other]+"에서 이미 사용 중입니다.";
            map[index]=(int)physical;
            Attach(owner);
            return "";
        }
    }

    public sealed partial class FarmWatch
    {
        public bool Listening {get;private set;}
        string bindNote="";
        public string BindTip=>bindNote.Length>0?bindNote:
            Listening?"새 키를 누르세요.    ·    Esc   취소":
            "방향키  이동     Enter  키 바꾸기     Backspace  기본값     Esc  저장하고 돌아가기";
        internal void BindKey(Key raw)
        {
            bindNote="";
            if(Listening){
                if(raw==Key.Escape){Listening=false;return;}
                bindNote=FarmInput.Assign(Line,raw);
                Listening=bindNote.Length>0;
                return;
            }
            if(raw==Key.Escape){SetPage(Sheet.Keys);return;}
            if(raw==Key.Backspace){FarmInput.Reset();bindNote="기본 키로 돌아갔습니다.";return;}
            if(raw==Key.Enter){Listening=true;return;}
            int count=FarmInput.Actions.Length;
            int column=Line/9,offset=Line%9;
            if(raw==Key.LeftArrow || raw==Key.RightArrow)
                Line=Mathf.Min(count-1,9*((column+(raw==Key.LeftArrow?2:1))%3)+offset);
            else if(raw==Key.UpArrow || raw==Key.DownArrow)
                Line=(Line+count+(raw==Key.UpArrow?count-1:1))%count;
        }
    }

    public partial class ForestHud
    {
        Text[] bindNames;
        void DrawButtons(FarmWatch w)
        {
            bool show=w.Page==FarmWatch.Sheet.Bind;
            menuCopy.gameObject.SetActive(!show);
            if(bindNames==null){
                if(!show)return;
                bindNames=new Text[FarmInput.Actions.Length];
                for(int i=0;i<bindNames.Length;i++){
                    var label=Caption(pageTitle.transform.parent,new((i/9-1)*277,197-50*(i%9)),new(270,45),Milk,21);
                    label.alignment=TextAnchor.MiddleLeft;
                    bindNames[i]=label;
                }
            }
            for(int i=0;i<bindNames.Length;i++){
                var label=bindNames[i];label.gameObject.SetActive(show);
                if(!show)continue;
                bool focus=w.Line==i;
                label.color=focus?Amber:Milk;
                label.text=(focus?"▶ ":"    ")+(w.data.Five && i==17?"화승총 장전":w.data.Five && i==8?"줍기·제작대·수리":w.data.Five && i is 15 or 16?w.State.Craft.sites[i-15]:FarmInput.Names[i])+"    "+(focus && w.Listening?"…":
                    FarmInput.Name(FarmInput.Assigned(FarmInput.Actions[i])));
            }
        }
    }
}
