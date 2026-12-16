namespace RaiseFarm
{
    public enum Tool { Hoe, Seed, Water }
    public enum Soil { Bare, Furrow, Seeded, Growing }

    // The clock begins on watering. A missed tick never delays the harvest.
    public sealed class Plot
    {
        public Soil State {get;private set;}
        public double Watered {get;private set;}
        public float Growth(double now,float seconds)
        {
            if(State!=Soil.Growing) return 0;
            return (float)System.Math.Clamp((now-Watered)/seconds,0,3);
        }
        public bool Accepts(Tool tool) => (State,tool) switch
        {
            (Soil.Bare, Tool.Hoe) => true,
            (Soil.Furrow, Tool.Seed) => true,
            (Soil.Seeded, Tool.Water) => true,
            _ => false
        };
        public bool Apply(Tool tool,double now)
        {
            if(!Accepts(tool)) return false;
            State++;
            if(State==Soil.Growing) Watered=now;
            return true;
        }
        public bool Pull(double now,float seconds)
        {
            if(Growth(now,seconds)<3) return false;
            State=Soil.Bare;
            return true;
        }
    }
}