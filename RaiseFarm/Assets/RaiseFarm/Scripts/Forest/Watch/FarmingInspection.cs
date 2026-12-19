#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void PrepareField(FarmWatch w,int age)
        {
            w.NewFarm();Ready(w,age);
            w.State.farm.Land=9;
            w.J.RestoreClearing(w.CaptureFarm());
            foreach(var f in w.State.farm.rows)f.Clear();
            for(int i=0;i<9;i++)w.RefreshCrop(i);
        }
        public static void ReadyIdle(FarmWatch w,int age)
        {
            Ready(w,age);var slot=w.State.farm.rows[0];
            slot.Clear();slot.Dig();slot.Sow(1);slot.Cover();slot.Pour(Time.timeAsDouble-12);
            w.RefreshCrop(0);
            Check(slot.Phase==Phase.Ripe,"ripe comparison");
        }
        public static void FarmTechnique(FarmWatch w,int age)
        {
            Ready(w,age);
            Check(w.Taught(0) && w.Taught(age) && w.TechniqueUntil>Time.time && w.Tip.Length>5,"no first hint");
            Check(!w.Teaching(),"repeat hint");
            w.State.farm.Land=9;
            foreach(var f in w.State.farm.rows)f.Clear();
            int span=w.WorkBeds(0,TaskId.Dig);
            Check(span==(age>=4?9:age>=2?3:1),"furrow width");
            int seeds=w.WorkBeds(0,TaskId.Sow);
            Check(seeds==(age==6?9:age>=2?3:1),"plant width");
            var phase=w.State.farm.rows[0].Phase;
            Check(phase==(age==0?Phase.Seeds:age>=4?Phase.Wet:Phase.Buried),"seed cover");
            if(age==0)Check(w.WorkBeds(0,TaskId.Cover)==1,"hand cover");
            if(age<4)Check(w.WorkBeds(0,TaskId.Water)==(age>=3?3:1),"sluice");
            foreach(var f in w.State.farm.rows){f.Dig();f.Sow(1);f.Cover();f.Pour(0);f.Growth(Time.timeAsDouble+15,8);}
            int taken=w.WorkBeds(0,TaskId.Reap);
            Check(taken==(age==6?9:age>=5?3:1),"combine");
            Check(w.DayYield>0,"yield");
        }
        public static void AdditionalCrop(FarmWatch w)
        {
            Ready(w,6);
            var s=w.State;var old=w.data.crops;
            var extended=new Cultivar[old.Length+1];old.CopyTo(extended,0);
            extended[old.Length]=new Cultivar{name="밤호박",plant=old[3].plant,points=18,goods=17,seconds=7};
            try{
                w.data.crops=extended;
                s.ChangeSeed();Check(s.Seeds==old.Length,"seed choice");
                foreach(var f in s.farm.rows)f.Clear();
                w.WorkBeds(0,TaskId.Dig);w.WorkBeds(0,TaskId.Sow);
                Check(s.farm.rows[0].Phase==Phase.Wet && w.NameOf(0)=="밤호박","plant");
                Check(w.plants[0].sharedMesh==old[3].plant,"visible data");
                s.farm.rows[0].Growth(Time.timeAsDouble+7.1,7);
                int food=s.Food,score=s.Score;
                Check(w.WorkBeds(0,TaskId.Reap)==1 && s.Food==food+17 && s.Score==score+18,"data harvest");
            }finally{
                w.data.crops=old;
                for(int i=0;i<9;i++)s.cultivar[i]=0;
                s.ChangeSeed();
            }
        }
        public static void CompareYield()
        {
            var rows=File.ReadAllLines("Evidence/farming.csv");
            Check(rows.Length==8,"missing era");
            int previous=0;double perInput=0;
            for(int i=1;i<=7;i++){
                var row=rows[i].Split(',');
                int units=int.Parse(row[1]), inputs=int.Parse(row[2]);
                Check(int.Parse(row[0])==i-1 && row[3]=="9" && row[4]=="108" && inputs>0,"fixture "+i);
                Check(units*5>=previous*6 && units/(double)inputs>perInput,"yield at era "+i);
                previous=units;perInput=units/(double)inputs;
            }
        }
    }
}
#endif
