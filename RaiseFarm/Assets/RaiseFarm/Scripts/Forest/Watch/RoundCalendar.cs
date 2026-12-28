using System;
using System.Collections.Generic;

namespace RaiseFarm.Forest
{
    public enum SpecialNight { None, Fog, Rain, OneGate, Hungry, RedMoon }

    // Tunable values live in the scene's WatchPlan, alongside the weapon price lists.
    [Serializable] public sealed class SurvivalPlan
    {
        public bool active;
        public int eras,days,limit,warningLife,repairAmount,giftInterval,extraRaiders;
        public int[] visitors,introductions,specialDays,expectedHarvest,bossIndex,hogsByDay;
        public string[] leaders;
        public UnityEngine.Mesh watchSleeve,knifeSleeve,bayHood,reedHood,coalHood,bayVest,reedVest,coalVest;
        public UnityEngine.Mesh[] ankles;
        public float[] vitality,groupTimes;
        public float bossSize,bossLife,warningSeconds,memberGap,stuckSeconds,fogPace,rainTorch,redShare,
            giftShare,repairShare,research,howlPace,howlRange,fireSeconds,rushPace,chargePace,torchOpening;
        public int TotalDays=>eras*days;
    }

    public readonly struct WaveMember
    {
        public readonly Incursion role;
        public readonly int side,group,hp;
        public readonly float at;
        public readonly bool boss,scout;
        public WaveMember(Incursion enemy,int lane,int band,float time,int life,bool chief,bool visitor)
        {
            role=enemy;side=lane;group=band;at=time;hp=life;boss=chief;scout=visitor;
        }
    }
    public sealed class NightPlan
    {
        public readonly int day,age,local,seed;
        public readonly WaveMember[] roster;
        public readonly SpecialNight special;
        public readonly string enemies;
        public readonly int[] lanes;
        public bool Preview=>roster[roster.Length-1].scout;
        public string Header=>special switch {
            SpecialNight.Fog=>"안개", SpecialNight.Rain=>"폭우",SpecialNight.OneGate=>"한쪽 총공격",
            SpecialNight.Hungry=>"굶주린 밤",SpecialNight.RedMoon=>"붉은 달",
            _=>roster[roster.Length-1].boss?"우두머리":Preview?"낯선 발자국":"습격"
        };

        static SpecialNight Disturbance(SurvivalPlan rules,int seed,int age,int local)
        {
            int j=Array.IndexOf(rules.specialDays,local);
            if(j<0)return SpecialNight.None;
            var rng=new Random(seed);
            var choices=new[]{SpecialNight.Fog,SpecialNight.Rain,SpecialNight.OneGate,SpecialNight.Hungry,SpecialNight.RedMoon};
            for(int i=choices.Length-1;i>0;i--){
                int n=rng.Next(i+1);
                (choices[n],choices[i])=(choices[i],choices[n]);
            }
            return choices[(age*rules.specialDays.Length+j)%choices.Length];
        }

        public NightPlan(WatchPlan plan,int farmSeed,int day)
        {
            var r=plan.rounds;
            if(day<1 || day>r.TotalDays)throw new ArgumentOutOfRangeException(nameof(day));
            this.day=day;seed=farmSeed;
            age=(day-1)/r.days;local=(day-1)%r.days+1;
            var book=plan.inventions[age];
            var rng=new Random(unchecked(farmSeed*397+day*1931));
            special=Disturbance(r,farmSeed,age,local);
            int count=r.visitors[local-1]+(special==SpecialNight.RedMoon?r.extraRaiders:0);
            bool final=local==r.days,preview=local==r.days-1;
            // Each band shares its approach. A pincer has three simultaneous lanes in the central band.
            int bands=Math.Min(r.groupTimes.Length,count);
            lanes=new int[bands];
            lanes[0]=rng.Next(4);
            int turn=rng.Next(2)==0?1:3;
            for(int k=1;k<bands;k++)lanes[k]=special==SpecialNight.OneGate?lanes[0]:(lanes[0]+turn*k)%4;

            var available=new List<Incursion>();
            for(int i=0;i<r.introductions.Length;i++)
                if(local>=r.introductions[i])available.Add(book.attackers[i]);
            int learned=Array.IndexOf(r.introductions,local);
            var candidates=new List<Incursion>(available);
            if(age>0 && local>=2)candidates.AddRange(plan.inventions[age-1].attackers);
            var required=new List<Incursion>();
            if(learned>=0)required.Add(book.attackers[learned]);
            if(local>=2 && age>0)
                required.Add(plan.inventions[age-1].attackers[rng.Next(plan.inventions[age-1].attackers.Length)]);
            if(local==2 || local==4 || learned==3)required.Add(book.attackers[0]);
            // Give the newly introduced hog a second run from another direction.
            // At least one wolf accompanies it on the first special night.
            if(age==0 && r.hogsByDay!=null && local<=r.hogsByDay.Length && r.hogsByDay[local-1]>0){
                int wanted=r.hogsByDay[local-1];
                var hog=book.attackers[1];
                if(!required.Contains(book.attackers[0]))required.Add(book.attackers[0]);
                while(required.FindAll(m=>m==hog).Count<wanted)required.Add(hog);
            }
            if(preview)required=new List<Incursion>(candidates);
            if(final)required.AddRange(available);
            // The strongest animal is uncommon. The chief is always the last arrival.
            var used=new List<string>();
            int bears=0;
            roster=new WaveMember[count];
            for(int i=0;i<count;i++){
                int group=i*bands/count;
                int rank=i-(group*count+bands-1)/bands;
                int lane=lanes[group];
                if(local==6 && group==1 && rank>0)lane=lanes[rank%2==1?0:bands-1];
                bool boss=final && i==count-1,scout=preview && i==count-1;
                Incursion foe=boss?book.attackers[r.bossIndex[age]]:scout?book.herald:
                    i<required.Count?required[i]:candidates[rng.Next(candidates.Count)];
                if(foe.line==RaidRole.Bear && !boss && !scout && bears++>0)foe=book.attackers[0];
                int hp=UnityEngine.Mathf.RoundToInt(foe.life*r.vitality[local-1]*(boss?r.bossLife:1));
                float arrival=r.groupTimes[group]+rank*r.memberGap;
                if(local==6 && group==1)arrival=r.groupTimes[group];
                roster[i]=new WaveMember(foe,lane,group,arrival,hp,boss,scout);
                if(!used.Contains(foe.title))used.Add(foe.title);
            }
            enemies=string.Join(" · ",used);
        }

        public string Directions(int group,string[] sides)
        {
            int mask=0;string result="";
            foreach(var m in roster){
                if(m.group!=group || (mask&(1<<m.side))!=0)continue;
                result+=(mask==0?"":"·")+sides[m.side];mask|=1<<m.side;
            }
            return result;
        }
    }

    public sealed partial class WatchRules
    {
        public bool Round=>plan.Five && plan.rounds!=null && plan.rounds.active && AgeIndex<plan.rounds.eras;
        public int FarmSeed {get;internal set;}
        NightPlan night;
        public NightPlan Tonight {
            get {
                if(!Round)return null;
                int day=Math.Min(Day,plan.rounds.TotalDays);
                if(night==null || night.day!=day || night.seed!=FarmSeed)night=new NightPlan(plan,FarmSeed,day);
                return night;
            }
        }
        public bool AtGate=>Round && !Dark && Survived>=(AgeIndex+1)*plan.rounds.days;
        public bool Finished=>Round && Survived>=plan.rounds.TotalDays;
        public int Missing=>plan.baseLife-Integrity;
        public int EstimatedHarvest=>plan.rounds.expectedHarvest[AgeIndex];
        public int MendingCost=>Round?Math.Max(1,UnityEngine.Mathf.RoundToInt(EstimatedHarvest*plan.rounds.repairShare)):0;
        public bool Mend()
        {
            if(!Round || Dark || Missing<=0 || Breached || Finished || !Spend(MendingCost))return false;
            Integrity=Math.Min(plan.baseLife,Integrity+plan.rounds.repairAmount);return true;
        }
        public float GrowthSeconds(int seed)=>plan.crops[seed].seconds*(Round && Has(5)?1-plan.rounds.research:1);
        public int[] Gathered {get;private set;}
        public int Bonus {get;private set;}
        public int EarnMoon()
        {
            if(!Round || !Dark || Breached || Tonight.special!=SpecialNight.RedMoon)return 0;
            int extra=0;
            for(int crop=0;crop<Gathered.Length;crop++){
                int add=(int)Math.Floor(Gathered[crop]*plan.rounds.redShare);Credit(crop,add);extra+=add;
            }
            return extra;
        }
        internal void BeginRoundRecord(FarmRecord r)
        {
            FarmSeed=r.farmSeed;
            Gathered=r.gathered?.Length==plan.crops.Length?(int[])r.gathered.Clone():new int[plan.crops.Length];
            if(Round){
                Health=r.health;Integrity=r.integrity;Dark=false;
            }
        }
    }
}
