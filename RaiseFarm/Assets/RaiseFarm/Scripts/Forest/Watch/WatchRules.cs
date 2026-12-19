using System;

namespace RaiseFarm.Forest
{
    // Calendar and harvest accounts have no dependency on input or frame rate.
    public sealed class WatchRules
    {
        public readonly WatchPlan plan;
        public readonly HarvestRules farm;
        public int AgeIndex {get;private set;}
        public int Score {get;private set;}
        public int Total {get;private set;}
        public int Forge {get;private set;}
        public int Day=>farm.Day;
        public bool Dark {get;private set;}
        public float Remaining {get;private set;}
        public int Health {get;private set;}
        public int Integrity {get;private set;}
        public int Kills {get;private set;}
        public int Survived {get;private set;}
        public int Loss {get;private set;}
        public int Seeds {get;private set;}
        public Age Age=>plan.ages[AgeIndex];
        public bool Final=>AgeIndex==plan.ages.Length-1;
        public bool CanAdvance=>!Final && Score>=Age.target;
        public bool Due=>Remaining<=0;
        public RaidKind Event=>plan.calendar[(Day-1)%plan.calendar.Length];
        public int Wave=>Event==RaidKind.Rest?0:Age.raid+(Event==RaidKind.Siege?3:0);
        public int Damage=>Age.power+(int)Math.Round(Age.power*Forge*.25);
        public int Cost=>Forge<plan.temperCost.Length?plan.temperCost[Forge]:0;
        public int Food=>farm.Stored;
        public int[] cultivar=new int[9];
        public int[] wall=new int[4],trap=new int[4];

        public WatchRules(WatchPlan data, HarvestRules field)
        {
            plan=data;farm=field;farm.Stored=data.startFood;
            Remaining=data.daySeconds;Health=data.playerLife;Integrity=data.baseLife;
        }
        public void Tick(float dt){Remaining=Math.Max(0,Remaining-dt);}
        public void CallDusk(){if(!Dark)Remaining=Math.Min(Remaining,6);}
        public void BeginNight()
        {
            if(Dark)return;
            Dark=true;Kills=0;
            Remaining=Event==RaidKind.Rest?Math.Min(12,plan.nightSeconds):plan.nightSeconds;
        }
        public void Defeat(){if(Dark)Kills++;}
        public void TakeHit(int amount,bool baseHit)
        {
            if(!Dark)return;
            if(baseHit)Integrity=Math.Max(0,Integrity-amount);
            else Health=Math.Max(0,Health-amount);
        }
        public bool Breached=>Integrity==0 || Health==0;
        public void Dawn()
        {
            if(!Dark)return;
            Loss=Breached?Math.Min(12,Food/4):0;
            if(!Breached && Event!=RaidKind.Rest)Survived++;
            farm.Stored-=Loss;
            Health=plan.playerLife;Integrity=plan.baseLife;
            farm.Day++;Remaining=plan.daySeconds;Dark=false;
        }
        public bool Advance()
        {
            if(Dark || !CanAdvance)return false;
            Score-=Age.target;AgeIndex++;Seeds=AgeIndex;return true;
        }
        public void ChangeSeed(){Seeds=(Seeds+1)%(AgeIndex+1);}
        public bool Spend(int units)
        {
            if(units<=0 || Food<units)return false;
            farm.Stored-=units;return true;
        }
        public bool Improve()
        {
            if(Dark || !Spend(Cost))return false;
            Forge++;return true;
        }
        public bool Heal()
        {
            if(Health>=plan.playerLife || !Spend(plan.mealCost))return false;
            Health=Math.Min(plan.playerLife,Health+42);return true;
        }
        public bool Build(int side,bool spikes)
        {
            if(Dark || side<0 || side>=4)return false;
            if(spikes)
            {
                if(trap[side]>0 || !Spend(plan.trapCost))return false;
                trap[side]=2;return true;
            }
            if(wall[side]>=WallMax || !Spend(plan.fenceCost))return false;
            wall[side]=WallMax;return true;
        }
        public int WallMax=>48+AgeIndex*9;
        public bool Harvest(int row)
        {
            if(Dark || row<0 || row>=farm.Land || farm.rows[row].Phase!=Phase.Ripe)return false;
            var crop=plan.crops[cultivar[row]];
            farm.rows[row].Clear();farm.Stored+=crop.goods;farm.Harvested+=crop.goods;
            Score+=crop.points;Total+=crop.points;return true;
        }
    }
}
