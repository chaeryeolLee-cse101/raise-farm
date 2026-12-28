using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly RaycastHit[] sceneryHits=new RaycastHit[24];
        bool CastScenery(Vector3 from,Vector3 to,float radius,out RaycastHit closest,bool till=false)
        {
            closest=default;
            var ray=to-from;
            float length=ray.magnitude;
            if(length<.0001f)return false;
            ray/=length;
            int count=radius>0
                ?Physics.SphereCastNonAlloc(from,radius,ray,sceneryHits,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                :Physics.RaycastNonAlloc(from,ray,sceneryHits,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var perimeter=raidEntrances?.Length==4?raidEntrances[0].parent.parent:null;
            float first=float.PositiveInfinity;
            for(int k=0;k<count;k++){
                var hit=sceneryHits[k];var c=hit.collider;
                if(hit.distance>=first || c==J.Player.Body)continue;
                // Boxes close gaps between rocks and fence off deep water for walking only.
                if(perimeter && c is BoxCollider && c.transform.IsChildOf(perimeter))continue;
                if(c.transform.IsChildOf(transform))continue;
                // The flat top of the chosen bed is where the edge must land.
                // Keep checking for walls and raised scenery along the whole cast.
                if(till && hit.normal.y>.91f && J.Row>=0){
                    Vector3 gap=hit.point-J.beds[J.Row].transform.position;
                    if(Abs(gap.y)<.09f && Abs(gap.x)<.67f && Abs(gap.z)<.65f)continue;
                }
                closest=hit;first=hit.distance;
            }
            return first<float.PositiveInfinity;
        }

        // Preserve tool size. Pivot the shaft about the real grip, then let the arms follow it.
        internal void ClearTool(Transform tool,Mesh mesh,Vector3 grip,Vector3 offset=default)
        {
            if(raidEntrances?.Length!=4 || !mesh)return;
            var b=mesh.bounds;
            b.center+=offset;
            bool till=tool==J.hoe && State.Round && J.Task==TaskId.Dig && J.Progress>0;
            var e=b.extents;
            var along=e.z>e.y?Vector3.forward:Vector3.up;
            float half=Max(e.y,e.z);
            float radius=Clamp(Max(e.x,Min(e.y,e.z)),.044f,.14f);
            Vector3 eye=Eye.position;
            for(int pass=0;pass<3;pass++){
                Vector3 c=tool.TransformPoint(b.center);
                Vector3 axis=tool.TransformDirection(along);
                var delta=axis*half;
                if(!CastScenery(eye,c+delta,radius,out var hit,till) &&
                   !CastScenery(eye,c,radius,out hit,till) &&
                   !CastScenery(eye,c-delta,radius,out hit,till))break;
                Vector3 normal=hit.normal;
                if(half>.48f && Vector3.Dot(normal,axis)<-.15f){
                    var pivot=tool.TransformPoint(grip);
                    Vector3 tangent=Vector3.ProjectOnPlane(axis,normal);
                    if(tangent.sqrMagnitude<.04f)tangent=Vector3.ProjectOnPlane(-Eye.up+Eye.right*.35f,normal);
                    float room=Max(.01f,Vector3.Dot(pivot-hit.point,normal)-radius-.04f);
                    float span=Max(.1f,half+Vector3.Dot(c-pivot,axis));
                    float projection=Clamp01(room/span);
                    var goal=tangent.normalized*Sqrt(1-projection*projection)-normal*projection;
                    if(goal.sqrMagnitude>.01f){
                        tool.rotation=Quaternion.FromToRotation(axis,goal)*tool.rotation;
                        tool.position+=pivot-tool.TransformPoint(grip);
                    }
                }
                var n=tool.InverseTransformDirection(normal);
                float extent=Abs(n.x)*e.x+Abs(n.y)*e.y+Abs(n.z)*e.z;
                float depth=Vector3.Dot(tool.TransformPoint(b.center)-hit.point,normal);
                tool.position+=normal*Max(0,extent+.026f-depth);
            }
        }

        // Lay a deflected spear on the near side, checking clearance along its entire length.
        Vector3 restAxis;
        bool ricochet;
        void Deflect(RaycastHit hit,Vector3 incoming)
        {
            elapsed=travel;intended=null;ricochet=true;
            var outwards=Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            var back=Vector3.ProjectOnPlane(Eye.position-hit.point,Vector3.up).normalized;
            if(outwards.sqrMagnitude<.1f || Vector3.Dot(back,outwards)<0)outwards=back;
            if(outwards.sqrMagnitude<.1f)outwards=-transform.forward;
            impactAxis=Vector3.Dot(incoming,hit.normal)<-.15f?incoming:-outwards;
            impactTip=hit.point+hit.normal*.055f;
            restAxis=-outwards;
            groundTip=impactTip;
            float length=tipLength-projectile.shape.bounds.min.y;
            var bed=raidEntrances[0].parent.parent.Find("Crossroads").GetComponent<MeshCollider>();
            bool found=false;
            for(int i=0;i<24 && !found;i++){
                float away=.19f+i*.21f;
                var side=Vector3.Slerp(outwards,back,Clamp01(away)).normalized;
                var p=impactTip+side*away;
                if(!bed.Raycast(new Ray(p+Vector3.up*2,Vector3.down),out var floor,32))continue;
                var at=floor.point+Vector3.up*.039f;
                if(CastScenery(at+Vector3.up*8,at,.035f,out _) || CastScenery(Eye.position,at,.018f,out _))continue;
                for(int k=0;k<7;k++){
                    float angle=((k+1)/2)*(k%2==1?1:-1)*28;
                    var axis=Quaternion.Euler(0,angle,0)*(-side);
                    if(!bed.Raycast(new Ray(at-axis*length+Vector3.up,Vector3.down),out var end,3))continue;
                    // Allow for the wider stone head and the narrower wooden butt.
                    axis=(at-end.point-Vector3.up*.025f).normalized;
                    if(CastScenery(at,at-axis*length,.021f,out _))continue;
                    if(CastScenery(at-axis*length+Vector3.up,at-axis*length,.019f,out _))continue;
                    groundTip=at;restAxis=axis;found=true;break;
                }
            }
            if(!found){
                var p=transform.position+transform.right*.54f;
                if(bed.Raycast(new Ray(p+Vector3.up*2,Vector3.down),out var floor,6))
                    groundTip=floor.point+Vector3.up*.05f;
                restAxis=Vector3.down;
            }
            SetSpearTip(impactTip,impactAxis);
            dropTime=0;
            dropDuration=Clamp(Sqrt(2*Max(0,impactTip.y-groundTip.y)/Abs(Physics.gravity.y)),.15f,.91f);
            Emit(Chirp.Hit);
        }
    }
}
