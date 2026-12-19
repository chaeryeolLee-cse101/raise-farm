using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // One flood from the granary at dusk. The paths change when trees come down.
    internal sealed class WatchPath
    {
        const int width=49,mid=24, origin=mid*width+mid;
        const float step=.48f;
        readonly int[] toward=new int[width*width];
        readonly int[] queue=new int[width*width];
        readonly Collider[] scratch=new Collider[12];
        readonly List<int>[] edges={new(),new(),new(),new()};
        readonly List<int> all=new();
        readonly int[] offsets={-1,1,width,-width};
        Vector3 center;
        public int Count=>all.Count;
        public Vector3 Point(int cell)=>center+new Vector3(cell%width-mid,0,cell/width-mid)*step;
        public int Next(int cell)=>toward[cell];
        public void Map(Transform depot,Collider body)
        {
            center=depot.position;center.y=0;
            System.Array.Fill(toward,-1);
            all.Clear();foreach(var sector in edges)sector.Clear();
            int count=1;queue[0]=origin;toward[origin]=origin;
            for(int k=0;k<count;k++)
            {
                int here=queue[k];
                foreach(var off in offsets)
                {
                    int cell=here+off;
                    if(cell<0 || cell>=toward.Length || Abs(here%width-cell%width)>1 || toward[cell]!=-1)continue;
                    Vector3 p=Point(cell);
                    float d=(p-center).magnitude;
                    if(d>10.9f)continue;
                    int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.48f,p+Vector3.up*1.34f,.27f,
                        scratch,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    bool blocked=false;
                    for(int i=0;i<n;i++)if(scratch[i].transform!=depot && scratch[i]!=body && !(scratch[i] is MeshCollider && scratch[i].bounds.size.x>28)){
                        blocked=true;break;
                    }
                    if(blocked){toward[cell]=-2;continue;}
                    toward[cell]=here;queue[count++]=cell;
                    if(d<7.65f)continue;
                    all.Add(cell);edges[FarmWatch.Bearing(p-center)].Add(cell);
                }
            }
            if(all.Count==0 && count>1)all.Add(queue[count-1]);
        }
        public int Spawn(int seed,int direction)
        {
            var sector=edges[direction];
            if(sector.Count==0)sector=all;
            return sector.Count==0?origin:sector[(seed*23+11)%sector.Count];
        }
    }
}
