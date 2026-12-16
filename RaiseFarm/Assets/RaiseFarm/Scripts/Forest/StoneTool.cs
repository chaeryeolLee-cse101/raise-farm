using UnityEngine;

namespace RaiseFarm.Forest
{
    [CreateAssetMenu(menuName="Raise Farm/Stone tool")]
    public sealed class StoneTool : ScriptableObject
    {
        public string displayName="돌도끼";
        [Min(1)] public int cuts=5;
        [Min(.2f)] public float swingTime=.82f;
        [Min(1)] public float reach=2.18f;
        public float maxDiameter=.78f;
    }
}