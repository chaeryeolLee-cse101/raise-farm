using System;
using UnityEngine;

namespace RaiseFarm.Forest
{
    public enum RaidRole { Wolf, Hog, Bear, Stranger, Thief, Archer, Hungry, Chief, Guard, Pike, Rider, BoltScout, Cavalry, Crossman, Ram, FireLance, Volley, Bomber, Rush, Howler, Firebrand }
    public enum ActionKind { Axe, StoneSpear, Torch, BronzePike, Bow, Shield, Sword, Broadhead, Lance, Sabre, Bolt, Repeater, LongBlade, Matchlock, Keg }
    public enum Stroke { Dibble, Flint, Chop, Sweep, Plough, Sluice, Drill, Shear, Harrow, Bundle, Scythe }
    [Serializable] public sealed class Gear
    {
        public string label,counter;
        public int cropCost,olderCost,guardHits;
        public float effectiveRadius;
        public bool Utility=>kind is ActionKind.Torch or ActionKind.Shield or ActionKind.Keg;
        public ActionKind kind;
        public Mesh shape;
        public float range,period;
        public int power;
        public bool Projectile=>kind is ActionKind.StoneSpear or ActionKind.Bow or ActionKind.Broadhead or ActionKind.Bolt or ActionKind.Repeater or ActionKind.Matchlock;
    }
    [Serializable] public sealed class Incursion
    {
        public string title;
        public RaidRole line;
        public RaiderKind body;
        public int era,life,damage;
        public float speed,reach,wind,cool;
        public Mesh arm;
        public bool shoots,shield;
        public string Badge(bool strike,bool leaving)=>leaving?"도주":strike?"위험":title.Length>5?title.Substring(0,5):title;
    }
    [Serializable] public sealed class Invention
    {
        public string lesson,tactic;
        public string[] sites;
        public Mesh[] structures;
        public Gear[] kit;
        public int[] temperPrices;
        public Incursion[] attackers;
        public Incursion herald;
        public int[] wave,finalAssault;
        public int till,sow,gather;
        public bool last,irrigation,paddy;
        public Stroke work,harvest;
        public Mesh sickle,seeder;
        public string digLabel,reapLabel;
        public float reapSeconds;
        public int Width(TaskId job)=>job switch{
            TaskId.Dig=>till,TaskId.Sow=>sow,TaskId.Reap=>gather,_=>1};
        public string Summary(string seed,Age age)=>seed+"   ·   "+age.implement+"     /     "+kit[0].label+" · "+kit[1].label+" · "+kit[2].label+
            "\n"+sites[0]+" · "+sites[1]+"     /     "+age.threat+"\n"+tactic;
        public int Count(int day,bool siege,bool scout)=> (siege?finalAssault.Length:wave.Length)+(scout?1:0);
        public Incursion Enemy(int index,int day,bool siege,bool scout)
        {
            if(scout && index==Count(day,siege,true)-1)return herald;
            if(siege)return attackers[finalAssault[index]];
            int i=wave[index%wave.Length];
            // A bear is an exceptional visitor, not a mandatory first-night boss.
            if(i==2 && attackers[i].line==RaidRole.Bear && day%3!=0)i=0;
            return attackers[i];
        }
    }

    public sealed partial class FarmWatch
    {
        public string BuildHint=>State.AgeIndex==3 && State.wall[Side]>0?SideName+"   Z 망루 화살 "+State.bolts[Side]+" / 4  (1알)    X 해자 "+State.BuildCost(true)+"알":SideName+"   Z "+State.Craft.sites[0]+" "+State.BuildCost(false)+"알    X "+State.Craft.sites[1]+" "+State.BuildCost(true)+"알";
        public string FiveHelp=>"<color=#FFD394><b>"+State.Age.name+" 시대     ·     H 닫기</b></color>\n"+
            (State.Round?"1 밭일   Q 씨앗   2 벌목 도끼   줄기를 겨누고 왼쪽\n":"1 밭    왼쪽 길게 작업     Q 씨앗     2 개간\n")+Tip+"\n"+
            (State.Round?"9일마다 우두머리    ·    아침 G로 발전    ·    저장고 E 수리\n":State.Final?"수수 수확 → 대포와 둔덕 준비 → 밤에 저장고 지키기\n":"수확 점수 채우기 → 밤의 예고 → 아침 G 발전\n")+
            SlotNames+"   ·   같은 키로 이전 무기\n"+
            "왼쪽 공격   오른쪽 방어   Ctrl 피하기   F 식사\n"+DefenceTip+"\n"+
            BuildHint+"\n"+SiteHelp+"\n"+
            "제작대 E 제작·강화    N 해질녘    E 줍기    J 도전    K 통계\n"+
            "오늘 밤   "+(State.Round?State.Tonight.enemies:State.Age.threat);
    }
}
