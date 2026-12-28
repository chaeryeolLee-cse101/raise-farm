using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly RaycastHit[] sceneryHits=new RaycastHit[24];
        internal bool CastScenery(Vector3 from,Vector3 to,float radius,out RaycastHit closest,bool till=false,ForestTree ignoreTree=null)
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
                if(ignoreTree && c.transform.IsChildOf(ignoreTree.transform))continue;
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

        // Keep the unimpeded field motion separate from the displayed pose.
        // The next animation sample must not ease from the previous frame's wall correction.
        Pose fieldSample;
        bool fieldFold;
        void RestoreFieldSample()
        {
            if(!fieldFold)return;
            J.hoe.SetLocalPositionAndRotation(fieldSample.position,fieldSample.rotation);
            fieldFold=false;
        }

        Transform folding;
        Mesh foldedShape;
        float fold,foldVelocity;
        int foldFrame=-1;

        void MakeSpace(Transform tool,Mesh mesh,Vector3 grip,Vector3 offset,bool till)
        {
            if(tool==J.hoe){
                fieldSample=new Pose(tool.localPosition,tool.localRotation);
                fieldFold=true;
            }
            var eye=Eye;
            var origin=eye.position;
            var pivot=tool.TransformPoint(grip);
            var free=tool.rotation;
            var size=tool.lossyScale;
            var hand=Vector3.Scale(grip,size);
            var bounds=mesh.bounds;
            Vector3 center=Vector3.Scale(bounds.center+offset,size)-hand;
            Vector3 e=Vector3.Scale(bounds.extents,size);
            bool staff=e.y>.47f;
            bool shield=e.x>.26f;
            bool spear=tool==weapon && FrontGrip;
            bool bow=tool==weapon && HandArm.kind==ActionKind.Bow;
            bool logging=tool==J.axe.axe;
            bool engaged=tool==J.hoe && (till || GatheringStems);
            ForestTree target=logging && J.axe.Aimed && J.axe.Busy?J.axe.tree:
                tool==weapon && woodContact?movingBark:null;

            // Probe the free pose, including its leading end. No individual wall
            // tangent controls the wrist, even where two box faces alternate.
            float pressure=0;
            var body=!staff && !shield && eye.forward.y<0?eye.rotation:transform.rotation;
            var socket=spear?new Vector3(.158f,-.489f,.184f):
                       bow?new Vector3(.138f,-.291f,.155f):
                       staff?new Vector3(.203f,-.226f,.188f):
                       shield?new Vector3(.031f,-.511f,.162f):new Vector3(.189f,-.138f-center.y-e.y,.192f);
            var rest=origin+body*socket;
            void LookAhead(Vector3 local,float radius)
            {
                var end=pivot+free*local;
                var ray=end-origin;
                float length=ray.magnitude;
                if(length<.01f)return;
                float lead=engaged?0:.43f;
                if(!CastScenery(origin,end+ray*(lead/length),radius,out var hit,till))return;
                if(engaged && hit.normal.y>.8f && hit.point.y<.14f)return;
                float distance=length+lead-hit.distance;
                pressure=Max(pressure,Clamp01(distance/(.205f+.76f*length)));
            }
            Vector3 top=center+Vector3.up*e.y;
            Vector3 bottom=center-Vector3.up*e.y;
            Vector3 head=center+new Vector3(0,e.y*.72f,e.z);
            float padding=engaged?.046f:.265f;
            LookAhead(top,padding);
            LookAhead(center,padding);
            LookAhead(bottom,padding);
            if(e.z>.08f){
                LookAhead(head,padding);
                LookAhead(head-Vector3.forward*(2*e.z),padding);
            }
            if(spear){
                // Check where the hands will be before the shaft sweeps past a jamb.
                var side=Quaternion.Inverse(free)*eye.right*.32f;
                LookAhead(side,padding);
                LookAhead(-side,padding);
            }
            if(shield){
                LookAhead(center+Vector3.right*e.x,padding);
                LookAhead(center-Vector3.right*e.x,padding);
            }
            pressure=SmoothStep(0,1,pressure);
            if(tool!=folding || mesh!=foldedShape || Time.frameCount-foldFrame>1){
                folding=tool;foldedShape=mesh;fold=pressure;foldVelocity=0;
            }
            foldFrame=Time.frameCount;
            fold=SmoothDamp(fold,pressure,ref foldVelocity,pressure>fold?.052f:.118f,7.4f,Time.deltaTime);
            if(fold<.0005f && pressure==0){fold=0;return;}

            // Long shafts rise beside the shoulder. Turn the blade across the
            // body and let the elbow lower instead of sliding the hand past the eye.
            var folded=body*Quaternion.Euler(0,shield?0:staff && e.z<.08f?-22:-90,0);
            if(shield){
                // A sphere touching a jamb gives a rounded normal that can
                // change abruptly. Probe the two actual rims against the face.
                var front=rest+body*(center+Vector3.forward*e.z);
                var rim=body*Vector3.right*e.x;
                var brace=Vector3.zero;
                void CheckRim(Vector3 end){
                    var ray=end-origin;
                    if(!CastScenery(origin,end+ray.normalized*.092f,0,out var hit))return;
                    float overlap=.017f-Vector3.Dot(end-hit.point,hit.normal);
                    if(overlap>brace.magnitude)brace=hit.normal*Min(overlap,.21f);
                }
                CheckRim(front+rim);
                CheckRim(front-rim);
                rest+=brace;
            }
            var at=pivot;
            var orientation=free;
            void Set(float f)
            {
                at=Vector3.Lerp(pivot,rest,f);
                orientation=Quaternion.Slerp(free,folded,f);
            }
            bool Blocked(Vector3 local,float r)
            {
                if(!CastScenery(origin,at+orientation*local,r,out var hit,till,target))return false;
                return !engaged || hit.normal.y<.8f || hit.point.y>=.14f;
            }
            bool Touches()
            {
                float r=Clamp(e.x+.009f,.034f,.084f);
                if(Blocked(top,r) || Blocked(center,r) || Blocked(bottom,r))return true;
                if(e.z>.08f && (Blocked(head,r) || Blocked(head-Vector3.forward*(2*e.z),r)))return true;
                return shield && (Blocked(center+Vector3.right*e.x,.058f) || Blocked(center-Vector3.right*e.x,.058f));
            }
            // Keep probing the trunk through the swing. Ease out of the
            // tucked pose only for the strike, then return on the same arc.
            float display=fold;
            if(target){
                float t=logging?J.axe.SwingPhase:woodSwing;
                float open=logging?Ease(t,.23f,.506f)*(1-Ease(t,.57f,.79f)):
                    Ease(t,.182f,WeaponMotion.Contact)*(1-Ease(t,.54f,.724f));
                float room=logging?J.axe.BarkDistance:trunkDepth;
                var edge=Vector3.Scale(logging?AxeLesson.Edge:HatchetEdge,size)-hand;
                float lift=Sin(PI*Clamp01(t/(logging?.50f:.44f)));
                rest+=eye.up*(.113f*lift);
                display*=1-open;
                Set(display);
                // The head may touch the surface. The handle and fingers
                // must remain on the near side on the way in and back out.
                float beyond=Vector3.Dot(at-origin+orientation*edge,eye.forward)-room;
                if(beyond>0)at-=eye.forward*Min(beyond,Max(0,Vector3.Dot(at-origin,eye.forward)-.103f));
            }else Set(display);
            // Only fast approaches can outrun the anticipation. Find the first
            // clear pose on the same arc, never apply a second, unrelated push.
            if(display<.999f && Touches()){
                float lo=display,hi=1;
                for(int k=0;k<6;k++){
                    float mid=(lo+hi)*.5f;Set(mid);
                    if(Touches())lo=mid;
                    else hi=mid;
                }
                fold=hi;foldVelocity=Max(0,foldVelocity);
                Set(fold);
            }
            tool.SetPositionAndRotation(at-orientation*hand,orientation);
        }

        // Preserve tool size. Pivot the shaft about the real grip, then let the arms follow it.
        internal void ClearTool(Transform tool,Mesh mesh,Vector3 grip,Vector3 offset=default)
        {
            if(raidEntrances?.Length!=4 || !mesh)return;
            var b=mesh.bounds;
            b.center+=offset;
            bool till=tool==J.hoe && State.Round && J.Task==TaskId.Dig && J.Progress>0;
            if(State.Round && (tool==J.hoe || tool==J.axe.axe || tool==weapon)){
                MakeSpace(tool,mesh,grip,offset,till);
                return;
            }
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
                    groundTip=SeatShaft(at,axis,length);
                    restAxis=axis;found=true;break;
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
