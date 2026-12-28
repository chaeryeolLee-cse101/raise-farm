using System;

namespace RaiseFarm.Forest
{
    // Calendar and harvest accounts have no dependency on input or frame rate.
    public sealed partial class WatchRules
    {
        public readonly WatchPlan plan;
        public readonly HarvestRules farm;
        public int AgeIndex {get;private set;}
        public int Score {get;private set;}
        public int Total {get;private set;}
        public Workshop Goods {get;private set;}
        int sharedForge;
        public int Forge {get=>Goods!=null?Goods.Grade(Goods.Selected):sharedForge;private set=>sharedForge=value;}
        public int Day=>farm.Day;
        public bool Dark {get;private set;}
        double secondsLeft;
        public float Remaining {get=>(float)secondsLeft;private set=>secondsLeft=value;}
        public int Health {get;private set;}
        public int Integrity {get;private set;}
        public int Kills {get;private set;}
        public int TotalDefeats {get;private set;}
        public int Survived {get;private set;}
        public int Loss {get;private set;}
        public int Seeds {get;private set;}
        public Age Age=>plan.ages[AgeIndex];
        public Invention Craft=>plan.Five?plan.inventions[AgeIndex]:null;
        public bool Final=>plan.Five?Craft.last:AgeIndex==plan.ages.Length-1;
        public bool PreviewSeen {get;internal set;}
        public bool AwaitingScout=>Round?Tonight.Preview && !PreviewSeen:plan.Five && !Final && !PreviewSeen && Score>=Age.target;
        public bool CanAdvance=>Round?AtGate && !Finished:!Final && Score>=Age.target && (!plan.Five || PreviewSeen && AgeIndex+1<plan.ages.Length);
        public bool ForecastRaid=>Round?Tonight.Preview:plan.Five && !Final && Score>=Age.target && (Dark?scoutTonight:!PreviewSeen);
        bool scoutTonight;
        public bool Due=>Remaining<=0;
        public RaidKind Event=>Round?(Tonight.special==SpecialNight.Fog?RaidKind.Mist:RaidKind.Pack):plan.Five && !LastRaid && ForecastRaid && Scheduled==RaidKind.Rest?RaidKind.Pack:LastRaid?RaidKind.Siege:Endless && Scheduled==RaidKind.Rest?RaidKind.Pack:Scheduled;
        public int Wave=>Round?Tonight.roster.Length:plan.Five?Craft.Count(Day,LastRaid,ForecastRaid):LastRaid?12:Event==RaidKind.Rest?0:Age.raid+(Event==RaidKind.Siege?3:0)+Math.Min(9,EndlessNight/2);
        public int Damage=>plan.Five?Goods.Power(Goods.Selected)+(Has(6)?7:0):Age.power+(Has(6)?7:0)+(int)Math.Round(Age.power*Forge*.25);
        public int Cost=>!plan.Five && Forge<plan.temperCost.Length?plan.temperCost[Forge]:0;
        public int Food=>Goods?.Total??farm.Stored;
        public void Credit(int crop,int units){if(Goods!=null)Goods.Add(crop,units);else farm.Stored+=units;}
        public int[] cultivar=new int[9];
        public int fertilizerSpent;
        public bool buried;
        public UnityEngine.Vector3 cacheSpot;
        public int Compost=>Math.Max(0,farm.Harvested/10-fertilizerSpent);
        public int[] bolts=new int[4];
        public int[] wall=new int[4],trap=new int[4];

        public WatchRules(WatchPlan data, HarvestRules field)
        {
            plan=data;farm=field;
            if(plan.Five){
                Goods=new Workshop(plan);Gathered=new int[plan.crops.Length];
                FarmSeed=Guid.NewGuid().GetHashCode()&int.MaxValue;
            }else farm.Stored=data.startFood;
            Remaining=data.daySeconds;Health=data.playerLife;Integrity=data.baseLife;
        }
        public void Tick(float dt){if(!AtGate)secondsLeft=Math.Max(0,secondsLeft-dt);}
        public void CallDusk(){if(!Dark && !AtGate)Remaining=Math.Min(Remaining,6);}
        public void BeginNight()
        {
            if(Dark || AtGate || Breached)return;
            scoutTonight=AwaitingScout;Dark=true;Kills=Routed=0;
            Remaining=Event==RaidKind.Rest?Math.Min(12,plan.nightSeconds):plan.nightSeconds;
        }
        public int Routed {get;private set;}
        public void Route(){if(Dark)Routed++;}
        public bool ClearedNight=>Dark && Kills+Routed>=Wave;
        public void Defeat(){if(Dark){Kills++;TotalDefeats++;}}
        public void TakeHit(int amount,bool baseHit)
        {
            if(!Dark)return;
            if(baseHit)Integrity=Math.Max(0,Integrity-amount);
            else {
                Health=Math.Max(0,Health-(Has(11)?Math.Max(1,amount-3):amount));
                if(Health>0 && Health<=24 && Has(10))Heal();
            }
        }
        public bool Breached=>Integrity==0 || Health==0;
        public void Dawn()
        {
            if(!Dark)return;
            if(Round){
                if(Breached || !ClearedNight)return;
                Bonus=EarnMoon();Array.Clear(Gathered,0,Gathered.Length);
                Survived++;Health=plan.playerLife;
                if(!Finished)farm.Day++;
                Remaining=plan.daySeconds;Dark=false;
                return;
            }
            Loss=Breached?Math.Min(12,Food/4):0;
            if(!Breached && Event!=RaidKind.Rest)Survived++;
            if(Loss>0)Spend(Loss);
            Health=plan.playerLife;Integrity=plan.baseLife;
            farm.Day++;Remaining=plan.daySeconds;Dark=false;
        }
        public bool Advance()
        {
            if(Dark || !CanAdvance)return false;
            if(plan.Five)Array.Clear(bolts,0,4);
            if(!Round)Score-=Age.target;
            AgeIndex++;Seeds=AgeIndex;PreviewSeen=false;return true;
        }
        public void ChangeSeed(){Seeds=(Seeds+1)%(Final?plan.crops.Length:AgeIndex+1);}
        public bool Spend(int units,int[] receipt=null)
        {
            if(Goods!=null)return Goods.SpendOldest(units,receipt);
            if(units<=0 || Food<units)return false;
            farm.Stored-=units;return true;
        }
        public bool Improve()
        {
            if(plan.Five || Dark || !Spend(Cost))return false;
            Forge++;return true;
        }
        public bool Heal()
        {
            if(Health>=plan.playerLife || !Spend(plan.mealCost))return false;
            Health=Math.Min(plan.playerLife,Health+42);return true;
        }
        public bool Harvest(int row)
        {
            if(Dark || AtGate || row<0 || row>=farm.Land || farm.rows[row].Phase!=Phase.Ripe)return false;
            int goods=NextYield(row),points=PointsFor(row);
            farm.rows[row].Clear();if(Has(1))farm.rows[row].Dig();
            Credit(cultivar[row],goods);farm.Harvested+=goods;
            Reaped++;
            if(Round){Gathered[cultivar[row]]+=goods;Score=Total=farm.Harvested;}
            else {Score+=points;Total+=points;}
            return true;
        }
    }
}
