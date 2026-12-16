using UnityEngine;

namespace RaiseFarm.Forest
{
    public enum TaskId
    {
        Gather,Store,Sleep,Discover,Dig,Sow,Cover,Fetch,Water,Ripen,Reap,
        Collect,Craft,Fell,Sharpen,Temper,Select,Reveal,Arrival,Complete,Branch
    }
    public enum Implement { Hand,Axe,Stick,Hoe }

    [System.Serializable]
    public struct Goal
    {
        public TaskId task;
        public Implement tool;
        public int amount;
        public string title;
        public Goal(TaskId id,string text,int count=1,Implement required=Implement.Hand)
        {
            task=id;title=text;amount=count;tool=required;
        }
    }
    [CreateAssetMenu(menuName="Raise Farm/Valley progression")]
    public sealed class ValleyPlan:ScriptableObject
    {
        public string crop="조";
        public float growthSeconds=48;
        public float handSeconds=6.6f, stickSeconds=2.72f, hoeSeconds=2.58f;
        public float leakSeconds=45;
        public int harvest=4;
        public string[] tools={"맨손","돌도끼","뒤지개","돌괭이"};
        public Goal[] steps;
        public float Duration(Implement tool)=>tool switch {
            Implement.Stick=>stickSeconds, Implement.Hoe=>hoeSeconds,_=>handSeconds
        };
    }
}