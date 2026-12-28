using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        // Hold the rear third of the shaft so the butt clears the camera
        // as the hand comes over the shoulder.
        const float SpearGrip=.236f, JabReach=2.7f;
        Transform thrown;
        Raider intended;
        Gear projectile;
        Vector3 origin,contact,initialVelocity;
        Quaternion releaseRotation;
        float tipLength,elapsed,travel;
        bool chargedCast;
        float dropTime,dropDuration;
        Vector3 impactTip,groundTip,impactAxis;
        RaycastHit surface;
        bool InFlight=>elapsed<travel || dropTime<dropDuration;
        internal Vector3 HandSocket=>HandArm.kind==ActionKind.StoneSpear?weapon.TransformPoint(0,-SpearGrip,0):
            HandArm.kind==ActionKind.BronzePike?weapon.TransformPoint(0,choke,0):weapon.position;
        internal float RelaxHand {get;private set;}
        internal bool FrontGrip=>HandArm.kind is ActionKind.StoneSpear or ActionKind.BronzePike or ActionKind.Lance;
        internal float LoosenSupport {get;private set;}
        internal float OpenSupport {get;private set;}
        internal float SupportDistance {get;private set;}
        internal float GuideHand {get;private set;}
        internal float FollowThrough {get;private set;}
        internal float FingerRelease {get;private set;}
        internal float PalmRoll {get;private set;}
        internal bool EmptySpearHand=>Armed && HandArm.kind==ActionKind.StoneSpear && SpearLanded;
        internal bool DirectedGrip=>WeaponMotion.Driven(HandArm.kind);

        void ClearCast()
        {
            if(thrown)Destroy(thrown.gameObject);
            thrown=null;intended=null;projectile=null;FingerRelease=0;elapsed=travel=dropTime=dropDuration=0;
        }

        void ThrowSpear(Gear gear,Raider target)
        {
            // A single transfer of ownership at the hand socket. Even on a
            // long frame the first free transform matches the last held pose.
            thrown=Detail(null,gear.shape,"Thrown spear",weapon.position);
            thrown.rotation=releaseRotation=weapon.rotation;
            tipLength=gear.shape.bounds.max.y;
            origin=thrown.position+thrown.up*tipLength;
            projectile=gear;chargedCast=heavy;intended=target;
            ricochet=false;surface=default;
            float reach=Min(6f,gear.range);
            if(target)contact=target.Aim;
            else if(CastScenery(Eye.position,Eye.position+Eye.forward*reach,0,out surface))contact=surface.point;
            else{
                contact=Eye.position+Eye.forward*reach;
                contact.y=Max(contact.y,0);
                if(CastScenery(contact+Vector3.up*.24f,contact-Vector3.up*40,0,out surface))contact=surface.point;
                else contact.y=0;
            }
            // An obstruction closer than the extended arm is already in
            // contact. Don't shoot the projectile backwards at the camera.
            dropTime=dropDuration=elapsed=0;
            if(Vector3.Dot(contact-origin,Eye.forward)<=0){
                origin=contact;
                thrown.position=origin-thrown.up*tipLength;
            }
            float distance=Vector3.Distance(origin,contact);
            travel=Clamp(distance/15f,.105f,.62f);
            initialVelocity=(contact-origin)/travel-Physics.gravity*(travel*.5f);
            SpearLanded=true;weapon.gameObject.SetActive(false);
        }

        // As the spear leaves the palm its butt still travels between the
        // fingers. Guide the hidden hand socket along the live shaft for
        // those first centimetres, then ease back onto the authored path.
        void GuideRelease()
        {
            if(!thrown || elapsed>=.09f || elapsed>=travel)return;
            var socket=HandSocket;
            var axis=thrown.up;
            float behind=projectile.shape.bounds.min.y-Vector3.Dot(socket-thrown.position,axis);
            float weight=(1-Ease(behind,.055f,.59f))*(1-Ease(elapsed,.042f,.09f));
            if(weight<=0)return;
            var offset=Vector3.ProjectOnPlane(thrown.position-socket,axis);
            var align=Quaternion.FromToRotation(weapon.up,axis);
            // Camera turns and very close obstacles must not drag the arm.
            weapon.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.RotateTowards(Quaternion.identity,align,10),weight)*weapon.rotation;
            weapon.position=socket+Vector3.ClampMagnitude(offset,.066f)*weight+weapon.up*SpearGrip;
        }

        void SetSpearTip(Vector3 tip,Vector3 axis)
        {
            var turn=Quaternion.FromToRotation(releaseRotation*Vector3.up,axis);
            thrown.SetPositionAndRotation(tip-axis*tipLength,turn*releaseRotation);
        }

        void DropSpear(Vector3 tip,Vector3 axis)
        {
            // A mobile target cannot support a fixed spear in mid-air.
            impactAxis=axis;
            impactTip=tip;
            groundTip=Physics.Raycast(tip,Vector3.down,out var ground,10,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ?ground.point:new Vector3(tip.x,0,tip.z);
            dropDuration=Sqrt(2*Max(0,tip.y-groundTip.y)/Abs(Physics.gravity.y));
            restAxis=new Vector3(axis.x,-.39f,axis.z).normalized;
            if(State.Round && ground.collider && ground.normal.y>.86f)RestShaft(axis);
        }

        void RestShaft(Vector3 incoming)
        {
            // A moving foe lets go of the spear. Find a nearby line of support
            // for both the flint binding and the narrower wooden butt.
            var along=Vector3.ProjectOnPlane(incoming,Vector3.up);
            if(along.sqrMagnitude<.01f)along=Vector3.ProjectOnPlane(Eye.forward,Vector3.up);
            if(along.sqrMagnitude<.01f)return;
            along.Normalize();
            float length=tipLength-projectile.shape.bounds.min.y;
            var nose=groundTip+Vector3.up*.043f;
            for(int i=0;i<7;i++){
                float turn=((i+1)/2)*(i%2==1?1:-1)*27;
                var end=groundTip-(Quaternion.Euler(0,turn,0)*along)*length;
                if(!CastScenery(end+Vector3.up*.39f,end-Vector3.up*.39f,0,out var support) ||
                    support.normal.y<.86f)continue;
                var axis=(nose-support.point-Vector3.up*.027f).normalized;
                var foot=nose-axis*length;
                if(CastScenery(nose,foot,.021f,out _))continue;
                var mid=(nose+foot)*.5f;
                if(!CastScenery(mid+Vector3.up*.12f,mid-Vector3.up*.16f,0,out var under) ||
                    under.point.y>mid.y-.019f)continue;
                groundTip=SeatShaft(nose,axis,length);
                restAxis=axis;
                break;
            }
        }

        Mesh shaftMesh;
        Vector3[] shaftPoints;
        readonly Vector3[] supports=new Vector3[8];
        Vector3 SeatShaft(Vector3 nose,Vector3 axis,float length)
        {
            // The ground beneath the broad part of the flint can be higher
            // than the ground under the tip. Test the lowest point of each
            // section against its own patch of terrain, once per landing.
            var mesh=projectile.shape;
            if(!mesh.isReadable)return nose;
            if(shaftMesh!=mesh){
                shaftMesh=mesh;
                shaftPoints=mesh.vertices;
            }
            var turn=Quaternion.FromToRotation(releaseRotation*Vector3.up,axis)*releaseRotation;
            var center=nose-axis*tipLength;
            for(int i=0;i<supports.Length;i++)supports[i]=Vector3.positiveInfinity;
            foreach(var point in shaftPoints){
                int i=Clamp((int)((tipLength-point.y)*supports.Length/length),0,supports.Length-1);
                var at=center+turn*point;
                if(at.y<supports[i].y)supports[i]=at;
            }
            var scan=Vector3.up*.065f;
            float lift=0;
            foreach(var point in supports){
                if(float.IsInfinity(point.y))continue;
                if(CastScenery(point+scan,point-scan,0,out var floor) && floor.normal.y>.86f)
                    lift=Max(lift,floor.point.y-point.y);
            }
            return nose+Vector3.up*lift;
        }

        void FlySpear(float dt,bool active)
        {
            if(!thrown)return;
            if(elapsed<travel){
                elapsed=Min(travel,elapsed+dt);
                float u=elapsed/travel;
                Vector3 tip=origin+elapsed*(initialVelocity+Physics.gravity*(elapsed*.5f));
                // Keep the original aim assist only for a target already
                // acquired at release. The hit lands when the tip arrives.
                Vector3 drift=Live(intended)?Vector3.ClampMagnitude(intended.Aim-contact,1.1f):Vector3.zero;
                tip+=drift*(u*u);
                var velocity=initialVelocity+Physics.gravity*elapsed+drift*(2*u/travel);
                var shaft=releaseRotation*Vector3.up;
                var aim=velocity.sqrMagnitude<.01f?shaft:Vector3.RotateTowards(shaft,velocity.normalized,1.19f,0);
                var axis=Vector3.Slerp(shaft,aim,SmoothStep(0,1,Clamp01(u*2.4f)));
                if(u>.65f && axis.y>-.22f && !intended)
                    axis=Vector3.Slerp(axis,new Vector3(axis.x,-.27f,axis.z).normalized,SmoothStep(0,1,(u-.65f)/.35f));
                if(raidEntrances?.Length==4){
                    var previous=thrown.position+thrown.up*tipLength;
                    if(CastScenery(previous,tip,.016f,out var obstruction)){
                        if(obstruction.collider.name!="Crossroads"){
                            Deflect(obstruction,axis);return;
                        }
                        tip=obstruction.point;elapsed=travel;intended=null;surface=obstruction;
                    }
                    if(elapsed>=travel && surface.collider && surface.collider.name!="Crossroads"){
                        Deflect(surface,axis);return;
                    }
                }
                SetSpearTip(tip,axis);
                if(elapsed>=travel){
                    if(Live(intended) && Vector3.Distance(tip,intended.Aim)<.75f && ClearRay(origin,tip))
                        StrikeFoe(intended,projectile,chargedCast,false);
                    else Emit(Chirp.Hit);
                    if(intended)DropSpear(tip,axis);
                }
            }else if(dropTime<dropDuration){
                dropTime=Min(dropDuration,dropTime+dt);
                float u=dropTime/dropDuration;
                var tail=Vector3.Slerp(impactAxis,restAxis,SmoothStep(0,1,u));
                var p=Vector3.Lerp(impactTip,groundTip,u*u);
                if(ricochet){
                    p.x=Lerp(impactTip.x,groundTip.x,u);
                    p.z=Lerp(impactTip.z,groundTip.z,u);
                }
                SetSpearTip(p,tail);
            }
            if(InFlight || !active || !FarmInput.Pressed(Key.E))return;
            var point=thrown.position+thrown.up*tipLength;
            if(Min(Flat(point-transform.position),Flat(thrown.position-transform.position))>2.25f)return;
            ClearCast();SpearLanded=false;Reclaimed++;
            if(HandArm.kind==ActionKind.StoneSpear){strike=-1;shotAt=Max(shotAt,Time.time+.14f);}
            Notice("돌창을 회수했어요.",1.2f);
        }
    }
}
