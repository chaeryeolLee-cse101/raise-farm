using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // One flood from the granary at dusk. The paths change when trees come down.
    internal sealed class WatchPath
    {
        const int width=105,mid=width/2, origin=mid*width+mid;
        const float step=.48f;
        readonly int[] toward=new int[width*width];
        readonly int[] queue=new int[width*width];
        readonly Collider[] scratch=new Collider[12];
        readonly List<int>[] edges={new(),new(),new(),new()};
        readonly List<int> all=new();
        readonly int[] offsets={-1,1,width,-width};
        Vector3 center;
        int reachable;
        Collider player;
        Transform house;
        readonly RaycastHit[] sweep=new RaycastHit[12];
        public int Count=>all.Count;
        public Vector3 Point(int cell)=>center+new Vector3(cell%width-mid,0,cell/width-mid)*step;
        public int Next(int cell)=>toward[cell];
        public void Map(Transform depot,Collider body,Transform[] entrances=null)
        {
            player=body;house=depot;
            center=depot.position;center.y=0;
            bool gates=entrances?.Length==4;
            float radius=10.9f;
            if(gates)foreach(var gate in entrances)
                if(gate)radius=Max(radius,Vector3.Distance(center,gate.position)+1.35f);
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
                    if(d>radius)continue;
                    int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*.48f,p+Vector3.up*1.34f,.27f,
                        scratch,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    bool blocked=false;
                    for(int i=0;i<n;i++)if(scratch[i].transform!=depot && scratch[i]!=body && !(scratch[i] is MeshCollider && scratch[i].bounds.size.x>28)){
                        blocked=true;break;
                    }
                    if(blocked){toward[cell]=-2;continue;}
                    toward[cell]=here;queue[count++]=cell;
                    if(d<7.65f)continue;
                    int side=FarmWatch.Bearing(p-center);
                    if(gates && (!entrances[side] || (p-entrances[side].position).sqrMagnitude>.81f))continue;
                    all.Add(cell);edges[side].Add(cell);
                }
            }
            reachable=count;
            if(all.Count==0 && count>1)all.Add(queue[count-1]);
        }
        public bool Passable(Vector3 from,Vector3 to)
        {
            Vector3 move=to-from;move.y=0;
            if(move.sqrMagnitude<.00001f)return true;
            int n=Physics.CapsuleCastNonAlloc(from+Vector3.up*.48f,from+Vector3.up*1.34f,.245f,
                move.normalized,sweep,move.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var c=sweep[i].collider;
                if(c && c!=player && c.transform!=house && !(c is MeshCollider && c.bounds.size.x>28))return false;
            }
            return true;
        }
        public int Closest(Vector3 at)
        {
            int result=origin;float d=float.MaxValue;
            for(int i=0;i<reachable;i++){
                float sq=(at-Point(queue[i])).sqrMagnitude;
                if(sq<d && sq<4 && Passable(at,Point(queue[i]))){result=queue[i];d=sq;}
            }
            return result;
        }
        public int Spawn(int seed,int direction)
        {
            var sector=edges[direction];
            if(sector.Count==0)sector=all;
            return sector.Count==0?origin:sector[(seed*23+11)%sector.Count];
        }
    }
}
