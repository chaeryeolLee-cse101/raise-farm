using System;
using UnityEditor;

namespace RaiseFarm.Forest
{
    // Isolated from the running farm. Uses the same balancing asset as the scene.
    public static class WatchChecks
    {
        [MenuItem("Raise Farm/Check farm defence")]
        static void CheckMenu()=>UnityEngine.Debug.Log(Run());

        public static string Run()
        {
            int checks=0;
            void Check(bool ok,string detail)
            {
                if(!ok)throw new InvalidOperationException(detail);
                checks++;
            }
            var plan=AssetDatabase.LoadAssetAtPath<WatchPlan>("Assets/RaiseFarm/Data/HearthWatch.asset");
            Check(plan && plan.ages.Length==7 && plan.crops.Length==7,"Age table");
            foreach(var actor in plan.invaders)Check(actor && actor.GetComponent<Raider>(),"Missing raider");
            var farm=new HarvestRules();
            var s=new WatchRules(plan,farm);
            void Ripen(int slot)
            {
                var f=farm.rows[slot];
                s.cultivar[slot]=s.Seeds;
                f.Dig();f.Sow(1);f.Cover();f.Pour(5);
                var seconds=plan.crops[s.Seeds].seconds;
                f.Growth(5+seconds-.01,seconds);
                Check(!s.Harvest(slot),"Unripe harvest");
                f.Growth(5+seconds,seconds);
            }
            Check(!s.Advance() && !s.Harvest(-1) && !s.Harvest(farm.Land),"Initial guards");
            Ripen(1);
            for(int age=0;age<plan.ages.Length;age++)
            {
                var crop=plan.crops[age];
                Check(s.AgeIndex==age && s.Seeds==age && s.Age.weaponMesh && s.Age.toolMesh &&
                    s.Age.homeUpgrade && crop.plant && crop.points>0 && crop.seconds>0,"Age data");
                do
                {
                    int food=s.Food,score=s.Score;
                    Ripen(0);
                    Check(s.Harvest(0) && !s.Harvest(0) && s.Food==food+crop.goods &&
                        s.Score==score+crop.points,"Exactly one payment per harvest");
                }while(!s.Final && !s.CanAdvance);
                if(s.Final)break;
                int spill=s.Score-s.Age.target;
                Check(s.Advance() && s.Score==spill,"Score carry");
            }
            int total=s.Total;
            Check(!s.Advance() && s.Harvest(1) && s.Total==total+plan.crops[0].points,"Original cultivar");
            s.ChangeSeed();Check(s.Seeds==0,"Seed rotation");
            int saved=s.Score;
            for(int i=0;i<plan.temperCost.Length;i++)
            {
                int food=s.Food,damage=s.Damage;
                Check(s.Improve() && s.Damage>damage && s.Food==food-plan.temperCost[i],"Upgrade cost");
            }
            Check(!s.Improve() && !s.Heal() && s.Score==saved,"Cap and point conservation");
            Check(s.Build(0,false) && !s.Build(0,false) && s.Build(0,true) && !s.Build(0,true),"Defence limits");
            s.wall[0]--;Check(s.Build(0,false) && s.wall[0]==s.WallMax,"Repair");
            s.CallDusk();s.Tick(6);Check(s.Due,"Early dusk");
            Ripen(0);s.BeginNight();
            Check(!s.Harvest(0) && !s.Build(1,false) && !s.Advance(),"After sunset");
            s.TakeHit(50,false);
            Check(s.Heal() && s.Health==plan.playerLife-8,"Meal");
            int reserve=s.Food;
            s.TakeHit(plan.baseLife,true);
            Check(s.Breached,"Granary breached");
            s.Dawn();
            Check(!s.Breached && s.Food==reserve-Math.Min(12,reserve/4) && s.Score==saved &&
                s.Final && s.Harvest(0),"Recovery");
            s.Spend(s.Food-9);
            s.BeginNight();s.TakeHit(plan.playerLife,false);s.Dawn();
            Check(s.Loss==2 && s.Food==7 && s.Day==3 && !s.Breached,"Player defeat");
            s.BeginNight();Check(s.Event==RaidKind.Rest && s.Wave==0,"Rest");s.Dawn();
            Check(s.Event==RaidKind.Siege && s.Wave==s.Age.raid+3,"Siege");
            for(int i=0;i<5;i++){s.BeginNight();s.Tick(plan.nightSeconds);s.Dawn();}
            Check(s.Day==9 && s.Event==plan.calendar[0] && s.Survived==4 && s.Final,"Calendar wrap");
            return checks+" farm defence checks passed";
        }
    }
}
