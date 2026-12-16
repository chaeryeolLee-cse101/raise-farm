using UnityEngine;

namespace RaiseFarm
{
    [CreateAssetMenu(menuName="Raise Farm/Crop")]
    public sealed class Crop : ScriptableObject
    {
        public Kind harvest=Kind.Turnip;
        [Min(.1f)] public float secondsPerStage=10;
    }
}