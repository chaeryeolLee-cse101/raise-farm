using UnityEngine;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public int Techniques {get;private set;}
        public float TechniqueUntil {get;private set;}
        public bool Taught(int age)=>(Techniques&(1<<age))!=0;
        public string Tip=>data.Five?State.Craft.lesson:State.AgeIndex switch {
            0=>"맨손  ·  땅을 파고 심은 뒤 흙을 덮어요. 물은 개울에서 뜨세요.",
            1=>"청동 괭이  ·  씨를 심을 때 흙도 함께 덮어요.",
            2=>"철제 쟁기  ·  한 줄을 갈고 한 번에 세 칸씩 심어요.",
            3=>"물길  ·  한 줄에서 한 번만 물을 주면 세 칸으로 흘러요.",
            4=>"증기 경운기  ·  밭 전체를 갈아요. 심은 줄에 바로 물이 흘러요.",
            5=>"트랙터  ·  익은 한 줄을 한 번에 거둬요.",
            _=>"자동 경작기  ·  Q로 작물을 고르고 전 구역에 심어요. 익으면 눌러서 수확하세요."
        };
        internal bool Teaching()
        {
            if(Taught(State.AgeIndex))return false;
            Techniques|=1<<State.AgeIndex;
            TechniqueUntil=Time.time+8;
            return true;
        }
        int Span(TaskId action)
        {
            int age=State.AgeIndex;
            if(data.Five)return State.Craft.Width(action);
            switch(action){
                case TaskId.Dig:return State.Age.reachBeds;
                case TaskId.Sow:return Automatic?9:age>=2?3:1;
                case TaskId.Water:return Irrigated?3:1;
                case TaskId.Reap:return Automatic?9:age>=5?3:1;
                default:return 1;
            }
        }
        // Newly cleared plots occupy save slots in the order the player chose.
        // Work and animate the same physical row even when those slots are apart.
        bool InStroke(int row,int other,int span)
        {
            if(span==1)return row==other;
            if(State.Round)return J.PlotId(row)/span==J.PlotId(other)/span;
            return row/span==other/span;
        }
        // Only matching beds are touched. Ripe plants survive a nearby pass
        // of the plough and a later seed choice never converts planted crops.
        internal int WorkBeds(int row,TaskId action)
        {
            var s=State;int span=Span(action);
            int changed=0;
            for(int i=0;i<s.farm.Land;i++){
                if(!InStroke(row,i,span))continue;
                var f=s.farm.rows[i];
                switch(action){
                    case TaskId.Dig when f.Phase==Phase.Ground:
                        f.Dig();break;
                    case TaskId.Sow when f.Phase==Phase.Hollow:
                        s.cultivar[i]=s.Seeds;f.Sow(1);
                        if(s.AgeIndex>=1)f.Cover();
                        if(data.Five?s.Craft.irrigation:s.AgeIndex>=data.machineAge)f.Pour(Time.timeAsDouble);
                        break;
                    case TaskId.Cover when f.Phase==Phase.Seeds:
                        f.Cover();break;
                    case TaskId.Water when f.Phase==Phase.Buried:
                        f.Pour(Time.timeAsDouble);break;
                    case TaskId.Reap when f.Phase==Phase.Ripe:
                        Pick(i);break;
                    default:continue;
                }
                RefreshCrop(i);changed++;
            }
            if(changed>0 && action==TaskId.Reap && State.Has(4)){
                for(int i=0;i<s.farm.Land;i++){
                    if(s.farm.rows[i].Phase!=Phase.Ripe || Vector3.Distance(J.beds[row].transform.position,J.beds[i].transform.position)>2.25f)continue;
                    Pick(i);changed++;break;
                }
            }
            if(changed>0){TrackWork(row,action);FieldSound(action);}
            return changed;
        }
    }
}
