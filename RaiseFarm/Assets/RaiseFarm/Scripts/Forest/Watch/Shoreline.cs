using UnityEngine;

namespace RaiseFarm.Forest
{
    // Limit travel by the depth of the actual beach. The same test covers a
    // sprint, a dodge and a shove, without putting a wall above a rock ledge.
    internal sealed class Shoreline
    {
        readonly MeshCollider ground;
        readonly MeshCollider[] outcrops;
        readonly Bounds sea,land;
        readonly Transform player;
        public Shoreline(Transform basin,Transform walker)
        {
            player=walker;
            sea=basin.Find("Eastern sea").GetComponent<Renderer>().bounds;
            ground=basin.Find("Crossroads").GetComponent<MeshCollider>();
            land=ground.bounds;
            outcrops=basin.GetComponentsInChildren<MeshCollider>();
        }

        bool Supports(Vector3 p,out RaycastHit sand)
        {
            sand=default;
            var ray=new Ray(new Vector3(p.x,land.max.y+1,p.z),Vector3.down);
            if(!ground.Raycast(ray,out sand,land.size.y+2))return false;
            // Leave a narrow ankle-deep margin for the small animated swell.
            float lowWater=sea.center.y-.096f;
            if(sand.point.y>=lowWater)return true;
            foreach(var rock in outcrops){
                if(rock==ground || !rock.enabled)continue;
                ray.origin=new Vector3(p.x,rock.bounds.max.y+.1f,p.z);
                if(rock.Raycast(ray,out var top,rock.bounds.size.y+.2f) && top.point.y>=lowWater)return true;
            }
            return false;
        }

        // Apply displacement and drag at both ends. A thrown log can pitch,
        // touch down at one end and then turn broadside in the shore break.
        public void FloatTimber(Produce piece)
        {
            var body=piece.Body;
            if(!body.useGravity || body.IsSleeping() || piece.Shape is not CapsuleCollider shaft)return;
            var center=body.position;
            if(center.x<sea.min.x || center.y>sea.center.y+shaft.height*.5f)return;
            float radius=shaft.radius;
            var axis=body.rotation*Vector3.up*(shaft.height*.5f-radius);
            Buoy(center-axis);
            Buoy(center+axis);

            void Buoy(Vector3 point)
            {
                float wet=Mathf.Clamp01((sea.center.y+radius-point.y)/(radius*2));
                if(wet<=0)return;
                var v=body.GetPointVelocity(point);
                var flow=Vector3.left+Vector3.forward*Mathf.Clamp((sea.center.z-point.z)*.086f,-1,1);
                // Follow the slope of the beach once the bottom comes up.
                var ray=new Ray(point+Vector3.up*2,Vector3.down);
                if(ground.Raycast(ray,out var bed,4)){
                    var uphill=Vector3.ProjectOnPlane(-bed.normal,Vector3.up);
                    if(uphill.sqrMagnitude>.0064f)flow=uphill;
                }
                float drag=Mathf.Min(1,wet*3);
                var horizontal=Vector3.ProjectOnPlane(v,Vector3.up);
                var lift=-Physics.gravity*(wet/.46f)-Vector3.up*(v.y*drag*5.7f);
                var wash=(flow.normalized*1.28f-horizontal)*(drag*3.9f);
                body.AddForceAtPosition((lift+wash)*(.5f*body.mass),point,ForceMode.Force);
            }
        }

        public Vector3 Limit(Vector3 move)
        {
            if(move.x==0 && move.z==0)return move;
            var here=player.position;
            var next=here+move;
            if(next.x<sea.min.x && next.z<land.max.z-.3f && next.z>land.min.z+.3f)return move;
            if(Supports(next,out var slope))return move;
            // An older save can have feet beyond the new threshold. Always
            // allow a step towards shallower water, including on a diagonal.
            if(!Supports(here,out var old) && slope.collider){
                if(!old.collider || slope.point.y>old.point.y)return move;
                // The flat seabed also needs an exit towards the western shore.
                if(move.x<0 && slope.point.y>=old.point.y-.0001f)return move;
            }
            var outward=Vector3.ProjectOnPlane(slope.normal,Vector3.up).normalized;
            var slide=move-outward*Mathf.Max(0,Vector3.Dot(move,outward));
            if(Supports(here+slide,out _))return slide;
            var vertical=Vector3.up*move.y;
            if(move.z!=0 && Supports(here+Vector3.forward*move.z,out _))return vertical+Vector3.forward*move.z;
            if(move.x!=0 && Supports(here+Vector3.right*move.x,out _))return vertical+Vector3.right*move.x;
            return vertical;
        }
    }
}
