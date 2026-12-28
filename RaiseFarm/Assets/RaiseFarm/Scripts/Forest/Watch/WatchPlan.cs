using UnityEngine;

namespace RaiseFarm.Forest
{
    public enum RaidKind { Pack, Mist, Rest, Siege }
    public enum WeaponKind { Spear, Blade, Crossbow, Bow, Rifle, Automatic, Coil }
    public enum RaiderKind { Wolf, Boar, Scout, Soldier, Knight, Gunner, Drone, Walker }

    [System.Serializable]
    public sealed class Age
    {
        public string name, implement, weapon, threat;
        public int target, reachBeds, power, life, raid;
        public float digSeconds, interval, reach, speed;
        public WeaponKind style;
        public RaiderKind raider, lieutenant;
        public Mesh toolMesh, weaponMesh, homeUpgrade;
    }

    [System.Serializable]
    public sealed class Cultivar
    {
        public string name;
        public int points, goods;
        public float seconds;
        public Mesh plant;
    }

    [CreateAssetMenu(menuName="Raise Farm/Hearth watch")]
    public sealed class WatchPlan : ScriptableObject
    {
        public Age[] ages;
        public SurvivalPlan rounds;
        public Invention[] inventions;
        public float improvement,swiftInterval,heavyDamage,heavyPush;
        public int traitAt;
        public bool Five=>inventions!=null && inventions.Length>0;
        public Cultivar[] crops;
        public RaidKind[] calendar;
        public string[] forecasts;
        public int startFood=5,baseLife=100,playerLife=100;
        public int[] temperCost={5,10,16};
        public int fenceCost=4, trapCost=3,mealCost=2;
        public float daySeconds=108,nightSeconds=38,duskSeconds=16;
        public float sow=.52f,cover=.44f,pour=.7f,pluck=.81f,fill=.68f;
        public int waterCapacity=3, irrigationAge=3, machineAge=4, automationAge=6;
        public GameObject[] invaders;
        public Material embers, tracer;
    }
}
