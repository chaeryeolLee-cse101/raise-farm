using System;

namespace RaiseFarm.Forest
{
    public enum Phase { Ground, Hollow, Seeds, Buried, Wet, Ripe }
    public sealed partial class Field
    {
        public Phase Phase {get;private set;}
        public int Grade {get;private set;}
        double irrigated;
        public void Dig(){if(Phase==Phase.Ground)Phase=Phase.Hollow;}
        public void Sow(int grade){if(Phase==Phase.Hollow){Grade=grade;Phase=Phase.Seeds;}}
        public void Cover(){if(Phase==Phase.Seeds)Phase=Phase.Buried;}
        public void Pour(double now){if(Phase==Phase.Buried){irrigated=now;Phase=Phase.Wet;}}
        public double Growth(double now,double seconds)
        {
            if(Phase==Phase.Ripe)return 1;
            if(Phase!=Phase.Wet)return 0;
            double t=Math.Clamp((now-irrigated)/seconds,0,1);
            if(t>=1)Phase=Phase.Ripe;
            return t;
        }
        public void Clear(){Phase=Phase.Ground;}
    }

    public sealed class HarvestRules
    {
        public readonly Field[] rows=new Field[9];
        public int Handful,Stored,Day=1,Land=3,Grade,Selected,FirstDay,Harvested;
        public double Offset;
        public HarvestRules(){ for(int i=0;i<rows.Length;i++)rows[i]=new Field(); }
        public int Strip(float drag,bool first,out int dropped)
        {
            dropped=first?2:Math.Clamp((int)(drag*.16f),1,4);
            int kept=6-dropped;
            Handful+=kept;return kept;
        }
        public bool Choose()
        {
            if(Selected==0 || Grade>=3)return false;
            Selected=0;Grade++;return true;
        }
        public void Deposit(){Stored+=Handful-1;FirstDay=Stored;Handful=0;}
        public void Rest(double growth){Day++;Offset+=growth+1;}
        public void Reap(int i,int baseline,out int dropped)
        {
            var bed=rows[i];dropped=3-bed.Grade;
            int kept=baseline+bed.Grade*2;
            Harvested+=kept;Stored+=kept;
            Selected+=bed.Grade+1;
            bed.Clear();
        }
    }
}