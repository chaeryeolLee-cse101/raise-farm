using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed class Clearing
    {
        public int Cuts { get; private set; }
        public int Land { get; private set; } = 3;
        public bool Fell { get; private set; }
        public bool Open { get; private set; }

        public void Strike(int needed)
        {
            if(!Fell) Fell=++Cuts>=needed;
        }
        public void Landed()
        {
            if(!Fell || Open) return;
            Open=true;
            Land++;
        }
    }
}