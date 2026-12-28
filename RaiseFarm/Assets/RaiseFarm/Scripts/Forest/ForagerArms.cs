using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    // The view model uses a separate wrist control on each side. Forward is the
    // line from wrist to knuckles, up is the back of the hand. Units are metres.
    [DefaultExecutionOrder(150)]
    public sealed class ForagerArms : MonoBehaviour
    {
        public SkinnedMeshRenderer skin;
        public Renderer[] placeholders;
        public Journey journey;
        public Transform rightCuff,leftCuff;
        static readonly int GripCenter=Shader.PropertyToID("_Shaft");
        static readonly int GripAxis=Shader.PropertyToID("_Along");
        static readonly int Fingers=Shader.PropertyToID("_Fingers");
        static readonly int BothHands=Shader.PropertyToID("_BothHands");
        static readonly int Soil=Shader.PropertyToID("_Dirt");
        static readonly int Wet=Shader.PropertyToID("_Wet");
        readonly Vector4[] fingers=new Vector4[20];
        MaterialPropertyBlock properties;
        Arm right,left;
        bool[] original;
        Transform eye;
        float grasp;
        bool wasLog;
        void Awake()
        {
            if(!skin || !journey){enabled=false;return;}
            eye=journey.hand.parent;
            transform.localScale=Vector3.one*.878f;
            var bones=new Dictionary<string,Transform>();
            foreach(var child in GetComponentsInChildren<Transform>(true))bones[child.name]=child;
            properties=new MaterialPropertyBlock();
            journey.liveHands=this;
            right=new Arm(bones,1,rightCuff,properties);
            left=new Arm(bones,-1,leftCuff,properties);
            original=new bool[placeholders.Length];
            for(int i=0;i<placeholders.Length;i++)
            {
                original[i]=placeholders[i].enabled;
                placeholders[i].enabled=false;
            }
            skin.updateWhenOffscreen=true;
        }

        void OnDisable()
        {
            if(skin)skin.enabled=false;
            if(journey && journey.liveHands==this)journey.liveHands=null;
            if(rightCuff)rightCuff.gameObject.SetActive(false);
            if(leftCuff)leftCuff.gameObject.SetActive(false);
            if(original==null)return;
            for(int i=0;i<placeholders.Length;i++)
                if(placeholders[i])placeholders[i].enabled=original[i];
        }
        void OnEnable()
        {
            if(original==null)return;
            journey.liveHands=this;
            foreach(var part in placeholders)part.enabled=false;
        }

#if UNITY_EDITOR
        // Compare skin contact at the last rendered pose, including the idle
        // hand below the camera. Sample the eight pads of each four-finger grip.
        internal void TraceHaft(Transform handle,Camera cam,int frame,string tool,string shot,float progress,System.Text.StringBuilder log)
        {
            var samples=new Vector4[20];
            right.Occluders(samples,0);
            left.Occluders(samples,10);
            for(int side=0;side<2;side++){
                float graspAt=0,gap=0,low=99,high=-99,radii=0;
                int close=0,seen=0;
                Vector3 average=Vector3.zero;
                for(int i=0;i<8;i++){
                    Vector4 f=samples[side*10+i];
                    var pos=new Vector3(f.x,f.y,f.z);
                    var local=handle.InverseTransformPoint(pos);
                    float radius=new Vector2(local.x,local.z).magnitude;
                    // The wrapped sections and flared butt are thicker than bare wood.
                    float bound=local.y<-.06f || Abs(local.y-.12f)<.022f || Abs(local.y-.286f)<.034f?.025f:.021f;
                    float delta=radius-f.w-bound;
                    if(local.y>=-.195f && local.y<.65f && Abs(delta)<.012f)close++;
                    var view=cam.WorldToViewportPoint(pos);
                    if(view.z>.04f && view.x>0 && view.x<1 && view.y>0 && view.y<1)seen++;
                    low=Min(low,delta);high=Max(high,delta);gap+=Abs(delta);
                    radii+=radius;graspAt+=local.y;average+=pos;
                }
                var sleeve=side==0?rightCuff:leftCuff;
                var wrist=cam.transform.InverseTransformPoint(sleeve.position);
                var center=cam.transform.InverseTransformPoint(average/8);
                log.AppendLine(System.FormattableString.Invariant($"{tool},{frame},{shot},{progress:F4},{side},{(sleeve.gameObject.activeInHierarchy?1:0)},{graspAt/8:F5},{radii/8:F5},{gap/8:F5},{low:F5},{high:F5},{close},{seen},{wrist.x:F4},{wrist.y:F4},{wrist.z:F4},{center.x:F4},{center.y:F4},{center.z:F4},{sleeve.localScale.z:F3}"));
            }
        }

        // The ten samples are the middle and end of each finger, in world space.
        internal float ContactGap(Transform shaft,float radius,float center=0)
        {
            float nearest=float.PositiveInfinity;
            for(int n=0;n<10;n++){
                var f=fingers[n];
                var offset=shaft.InverseTransformPoint(new Vector3(f.x,f.y,f.z));
                if(Abs(offset.y-center)<.09f)nearest=Min(nearest,new Vector2(offset.x,offset.z).magnitude-f.w-radius);
            }
            return nearest;
        }
#endif
        void LateUpdate()
        {
            var axe=journey.axe.axe;
            var hand=journey.hand;
            bool bare=hand.gameObject.activeInHierarchy;
            bool paired=journey.watch && journey.watch.data.Five && journey.hoe.gameObject.activeInHierarchy &&
                (journey.watch.CurrentStroke is Stroke.Plough or Stroke.Drill);
            bool cup=bare && journey.secondHand.gameObject.activeInHierarchy;
            var watch=journey.watch;
            bool five=watch && watch.data.Five;
            var weapon=watch && (watch.Shooting || five && watch.EmptySpearHand)?watch.weapon:null;
            Transform tool=weapon?weapon:axe.gameObject.activeInHierarchy?axe:
                journey.hoe.gameObject.activeInHierarchy?journey.hoe:
                journey.dibble.gameObject.activeInHierarchy?journey.dibble:null;
            if(five && watch.Hammering){tool=watch.mallet;bare=false;paired=cup=false;}
            bool adze=five && watch.State.Round && tool==journey.hoe && watch.CurrentStroke==Stroke.Chop;
            bool reaping=five && watch.GatheringStems && tool==journey.hoe;
            var cargo=journey.axe.Grip.Held;
            bool log=cargo && cargo.Type==Kind.Log;
            bool twig=cargo && cargo.Type==Kind.Branch;
            bool carrying=log || twig;
            if(five && tool && !weapon && !carrying && (!journey.axe.Busy || watch.State.Round) && tool.TryGetComponent<MeshFilter>(out var held))
            {
                if(watch.State.Round && tool==journey.hoe && (reaping || watch.CurrentStroke is Stroke.Dibble or Stroke.Chop)){
                    var graspPoint=watch.cultivator.localPosition;
                    watch.ClearTool(tool,watch.farmTool.sharedMesh,graspPoint,graspPoint);
                }else watch.ClearTool(tool,held.sharedMesh,tool==axe?AxeLesson.Handle:Vector3.zero);
            }
            grasp=MoveTowards(grasp,carrying?1:0,Time.deltaTime*(carrying?3.6f:4.35f));
            if(carrying)wasLog=log;
            if(!carrying && (tool || cup || journey.Reaching || journey.Ending))grasp=0;
            bool releasing=!carrying && grasp>0;
            skin.enabled=bare || tool!=null || carrying || releasing;
            if(rightCuff)rightCuff.gameObject.SetActive(skin.enabled);
            bool guide=weapon && five && watch.FrontGrip && watch.OpenSupport<1;
            bool point=weapon && five && watch.FrontGrip && watch.GuideHand>0;
            if(leftCuff)leftCuff.gameObject.SetActive(point || guide || paired || adze || reaping || cup || log || (releasing && wasLog));
            if(!skin.enabled)return;
            properties.SetVector(GripCenter,Vector4.zero);
            if(carrying)
            {
                var across=cargo.transform.up;
                if(Vector3.Dot(across,eye.right)<0)across=-across;
                var center=cargo.transform.position;
                float up=SmoothStep(0,1,grasp);
                if(log)
                {
                    right.Bear(eye,center,across,up);
                    left.Bear(eye,center,across,up);
                    properties.SetVector(GripCenter,new Vector4(center.x,center.y,center.z,.211f));
                    properties.SetVector(GripAxis,across);
                }
                else
                {
                    left.Park(eye);
                    var hold=Vector3.Lerp(eye.TransformPoint(.25f,-.42f,.35f),center+across*.163f,up);
                    right.Wrap(eye,hold,-across,.041f,bough:true);
                }
            }
            else if(releasing)
            {
                float drop=SmoothStep(0,1,1-grasp);
                right.LetGo(eye,drop,wasLog);
                if(wasLog)left.LetGo(eye,drop,true);
                else left.Park(eye);
            }
            else if(cup)
            {
                bool seal=five && watch.State.Round;
                right.Scoop(eye,hand,journey.cupBend,seal);
                left.Scoop(eye,journey.secondHand,journey.cupBend,seal);
            }
            else
            {
                if(reaping)left.Wrap(eye,watch.SheafGrip,Vector3.up,.028f,open:watch.OpenPalm);
                else if(guide)left.Wrap(eye,watch.HandSocket+weapon.up*watch.SupportDistance,weapon.up,.021f,
                    shaft:weapon,roll:108,open:watch.LoosenSupport,follow:watch.OpenSupport,spear:true);
                else if(point)left.Sight(eye,watch.GuideHand);
                else left.Park(eye);
                if(bare)
                {
                    right.Free(eye,hand,journey.palmCurl,journey.contactWeight,journey.handRake);
                    if(journey.Reaching)journey.CarrySample(right.Pinch);
                    else if(journey.contactWeight>0)
                    {
                        right.Plant(eye,hand,journey.contactPoint,journey.contactWeight,journey.scoop);
                        journey.CupSoil(eye,right.Hollow);
                    }
                }
                else if(weapon && five && watch.DirectedGrip)
                    right.Wrap(eye,watch.HandSocket,weapon.up,watch.FrontGrip?.021f:.019f,shaft:weapon,roll:watch.PalmRoll,open:watch.FingerRelease,follow:watch.FollowThrough,relax:watch.RelaxHand,spear:watch.FrontGrip);
                else if(weapon)right.Wrap(eye,weapon.position,weapon.up,.019f);
                else if(five && watch.Hammering)right.Wrap(eye,tool.position,tool.up,.0324f,shaft:tool,roll:-11,mallet:true);
                else if(tool==axe)
                    right.Wrap(eye,tool.TransformPoint(AxeLesson.Handle),tool.up,.036f*tool.lossyScale.x);
                else if(tool==journey.hoe){
                    if(reaping){
                        var shaft=watch.cultivator;
                        right.Wrap(eye,shaft.position,shaft.up,.020f,shaft:shaft,roll:-52);
                    }else if(adze){
                        // The rear hand holds the flared butt. Guide the blade
                        // at the binding and bring the hands together on impact.
                        float t=journey.Task==TaskId.Dig?journey.Progress:0;
                        float draw=SmoothStep(0,1,InverseLerp(.262f,.49f,t))*
                                   (1-SmoothStep(0,1,InverseLerp(.72f,.98f,t)));
                        var shaft=watch.cultivator;
                        float lead=Lerp(.274f,.112f,draw);
                        left.Wrap(eye,shaft.position+shaft.up*lead,shaft.up,.022f,shaft:shaft,roll:103);
                        right.Wrap(eye,shaft.position-shaft.up*.096f,shaft.up,.024f,shaft:shaft,roll:-90,spear:true);
                    }else{
                        if(paired)left.Wrap(eye,tool.TransformPoint(-.337f,.046f,.005f),tool.up,.022f);
                        right.Wrap(eye,tool.TransformPoint(.003f,.046f,.005f),tool.up,.022f);
                    }
                }
                else
                    right.Wrap(eye,tool.TransformPoint(0,0,-.013f),tool.forward,.021f,true);
            }
            right.Occluders(fingers,0);
            bool showLeft=guide || point || cup || log || paired || adze;
            if(showLeft)left.Occluders(fingers,10);
            properties.SetFloat(BothHands,showLeft?1:0);
            properties.SetVectorArray(Fingers,fingers);
            properties.SetFloat(Soil,journey.dirt);
            properties.SetFloat(Wet,cup?(journey.WaterLeft>0?1:.38f):log?.015f:0);
            skin.SetPropertyBlock(properties);
        }

        sealed class Arm
        {
            readonly int side;
            readonly Transform clavicle,upper,forearm,control,hand;
            readonly Quaternion bindUpper,bindFore,bindPalm;
            readonly Vector3 armVector,foreVector,clavicleToShoulder;
            readonly Quaternion[] metacarpals=new Quaternion[4];
            readonly Joint[,] joints=new Joint[5,3];
            struct Joint
            {
                public Transform bone;
                public Quaternion initial;
                public Vector3 direction;
            }
            readonly Transform cuff;
            readonly MaterialPropertyBlock lighting;

            public Arm(Dictionary<string,Transform> bones,int side,Transform sleeve,MaterialPropertyBlock shading)
            {
                this.side=side;cuff=sleeve;lighting=shading;
                string suffix=side>0?".R":".L";
                Transform B(string n)=>bones[n+suffix];
                clavicle=B("clavicle");upper=B("upper_arm");forearm=B("forearm");
                control=B("hand").parent;hand=B("hand");
                Vector3 front=(B("f_middle.01").position+B("f_ring.01").position)*.5f-hand.position;
                Vector3 across=(B("f_pinky.01").position-B("f_index.01").position)*side;
                var local=Quaternion.Inverse(Quaternion.LookRotation(front,Vector3.Cross(front,across)));
                bindPalm=local*control.rotation;
                bindUpper=local*upper.rotation;
                bindFore=local*forearm.rotation;
                armVector=local*(forearm.position-upper.position);
                foreVector=local*(hand.position-forearm.position);
                clavicleToShoulder=Quaternion.Inverse(clavicle.rotation)*(upper.position-clavicle.position);
                var names=new[]{"f_index","f_middle","f_ring","f_pinky","thumb"};
                for(int d=0;d<5;d++)
                for(int k=0;k<3;k++)
                {
                    var t=B(names[d]+".0"+(k+1));
                    if(k==0 && d<4)metacarpals[d]=t.parent.localRotation;
                    joints[d,k]=new Joint{bone=t,initial=local*t.rotation,
                        direction=local*(t.GetChild(0).position-t.position)};
                }
            }

            // The rig includes an end marker on each distal phalanx.
            public Vector3 Pinch=>Vector3.Lerp(joints[0,2].bone.GetChild(0).position,
                joints[4,2].bone.GetChild(0).position,.55f);

            // Interior of a cupped palm, between the thumb and the first two fingers.
            public Vector3 Hollow=>Vector3.Lerp(Pinch,
                (joints[0,0].bone.position+joints[1,0].bone.position)*.5f,.335f);

            // Two soft occluders per finger shade adjacent fingers and the palm.
            public void Occluders(Vector4[] output,int offset)
            {
                for(int d=0;d<5;d++)
                {
                    var tip=joints[d,2].bone;
                    var second=joints[d,1].bone;
                    var far=Vector3.Lerp(tip.position,tip.GetChild(0).position,.56f);
                    var near=Vector3.Lerp(second.position,tip.position,.26f);
                    float r=d==4?.011f:d==3?.0076f:.009f;
                    output[offset++]=new Vector4(near.x,near.y,near.z,r*1.16f);
                    output[offset++]=new Vector4(far.x,far.y,far.z,r);
                }
            }

            public void Park(Transform eye)
            {
                var p=eye.TransformPoint(0,-1.9f,-.4f);
                clavicle.position=control.position=p;
            }

            // Solve a two-link elbow. Reaching farther than the arm length carries
            // the shoulder forward. The hand remains fixed on its contact point.
            void Place(Transform eye,Vector3 wrist,Quaternion palm)
            {
                for(int i=0;i<4;i++)joints[i,0].bone.parent.localRotation=metacarpals[i];
                var shoulder=eye.TransformPoint(side*.195f,-.31f,-.131f);
                var to=wrist-shoulder;
                float a=armVector.magnitude,b=foreVector.magnitude;
                float dist=Clamp(to.magnitude,Abs(a-b)+.012f,a+b-.007f);
                var axis=to.normalized;
                shoulder=wrist-axis*dist;
                var outwards=eye.TransformDirection(side*.66f,-1,-.15f);
                var pole=Vector3.ProjectOnPlane(outwards,axis).normalized;
                float along=(dist*dist+a*a-b*b)/(2*dist);
                var elbow=shoulder+axis*along+pole*Sqrt(Max(0,a*a-along*along));
                // Keep the forearm between the wrist and the shoulder, with
                // the back of the elbow carried below the lower field of view.
                var exit=eye.TransformPoint(side*(side<0?.225f:.309f),-.364f,.006f);
                if(side>0){
                    float cross=InverseLerp(.164f,.016f,Abs(eye.InverseTransformPoint(wrist).x));
                    exit=Vector3.Lerp(exit,eye.TransformPoint(.225f,-.364f,.006f),.73f*SmoothStep(0,1,cross));
                }
                var lower=Vector3.Slerp((wrist-exit).normalized,(wrist-elbow).normalized,.14f);
                elbow=wrist-lower*b;
                var upperDir=(elbow-shoulder).normalized;
                shoulder=elbow-upperDir*a;
                clavicle.position=shoulder-clavicle.rotation*clavicleToShoulder;
                upper.rotation=Quaternion.FromToRotation(palm*armVector,elbow-shoulder)*palm*bindUpper;
                forearm.rotation=Quaternion.FromToRotation(palm*foreVector,wrist-elbow)*palm*bindFore;
                control.SetPositionAndRotation(wrist,palm*bindPalm);
                if(cuff)
                {
                    cuff.SetPositionAndRotation(wrist,Quaternion.LookRotation(elbow-wrist,palm*Vector3.up));
                    cuff.localScale=new Vector3(1,1,Max(1,(wrist-exit).magnitude/.34f));
                }
            }

            void Aim(int digit,int k,Quaternion palm,Vector3 delta,float roll=0)
            {
                var j=joints[digit,k];
                // First bend in the finger plane, then converge on the grip.
                // A single unrestricted FromTo can flip near a closed fist.
                float a=Atan2(-j.direction.y,j.direction.z);
                float b=Atan2(-delta.y,delta.z);
                var bend=Quaternion.AngleAxis((b-a)*Rad2Deg,Vector3.right);
                var q=Quaternion.FromToRotation(bend*j.direction,delta)*bend;
                j.bone.rotation=palm*Quaternion.AngleAxis(roll,delta)*q*j.initial;
            }

            void Thumb(Quaternion palm,Vector3 baseDir,Vector3 midDir,Vector3 tipDir,float twist)
            {
                Aim(4,0,palm,baseDir,twist*.44f);
                Aim(4,1,palm,midDir,twist*.81f);
                Aim(4,2,palm,tipDir,twist);
            }

            public void Wrap(Transform eye,Vector3 center,Vector3 axis,float radius,bool spike=false,bool bough=false,Transform shaft=null,float roll=0,float open=0,float follow=0,float relax=0,bool spear=false,bool mallet=false)
            {
                lighting.SetVector(GripCenter,new Vector4(center.x,center.y,center.z,radius));
                lighting.SetVector(GripAxis,axis);
                var to=center-eye.TransformPoint(side*.362f,-.319f,-.182f);
                var forward=Vector3.ProjectOnPlane(to,axis).normalized;
                if(forward.sqrMagnitude<.5f)forward=Vector3.Cross(axis,eye.right);
                // Stabilize roll around the shaft, even when a dibble points at the eye.
                if(spike)forward=Vector3.ProjectOnPlane(-eye.right+eye.up*.54f,axis).normalized;
                if(bough)
                {
                    forward=Vector3.ProjectOnPlane(eye.up-eye.forward*.12f,axis).normalized;
                    if(forward.sqrMagnitude<.5f)forward=-eye.forward;
                }
                // A spear can pass directly along the forearm. Its authored
                // roll remains well-defined even with zero projected length.
                if(shaft)forward=shaft.TransformDirection(Quaternion.Euler(0,roll,0)*Vector3.forward);
                bool support=side<0;
                var palm=Quaternion.LookRotation(forward,Vector3.Cross(support?-axis:axis,forward));
                // Bring the supporting palm up to the wood. The rear hand
                // keeps its deeper socket for the overarm release.
                var grip=support?new Vector3(0,-radius-.0095f,.068f):new Vector3(0,-radius-.0125f,.075f);
                var wrist=center-palm*grip;
                if(open>0){
                    lighting.SetVector(GripCenter,new Vector4(center.x,center.y,center.z,radius*(1-follow)));
                    var release=support?eye.rotation*SightRotation(1):
                        eye.rotation*Quaternion.Euler(-32-9*relax,-16-12*relax,16+13*relax);
                    palm=Quaternion.Slerp(palm,release,follow);
                    var free=support?eye.TransformPoint(GuideWrist):center+eye.TransformDirection(.034f,-.053f,-.077f);
                    wrist=Vector3.Lerp(wrist,free,follow);
                    if(support){
                        // Drop below the haft before moving sideways into the sighting pose.
                        wrist+=eye.TransformDirection(.022f,-.114f,-.018f)*(4*follow*(1-follow));
                        relax=SmoothStep(0,1,InverseLerp(.26f,.91f,follow));
                    }
                }
                Place(eye,wrist,palm);

                if(support && cuff)cuff.position-=cuff.forward*(.021f*(1-follow));
                if(open>0)center=wrist+palm*grip;
                // Each phalanx is a chord around the shaft, with a soft pad at
                // each end. Keep the length of the imported bone exactly intact.
                for(int d=0;d<4;d++)
                for(int k=0;k<3;k++)
                {
                    var j=joints[d,k];
                    var offset=Quaternion.Inverse(palm)*(j.bone.position-center);
                    float start=Max(.003f,Sqrt(offset.y*offset.y+offset.z*offset.z));
                    float pad=(support?.0102f:.0115f)-.00075f*k-.0012f*Max(0,d-2);
                    float finish=radius+pad;
                    float dx=(1.5f-d)*(support?-.0012f:.0021f);
                    float length2=j.direction.sqrMagnitude-dx*dx;
                    float theta=Atan2(offset.z,offset.y)+Acos(Clamp((start*start+finish*finish-length2)/(2*start*finish),-.999f,.999f));
                    Aim(d,k,palm,new Vector3(dx,finish*Cos(theta)-offset.y,finish*Sin(theta)-offset.z));
                }
                if(support){
                    // Oppose the index finger without crossing its distal joint.
                    Thumb(palm,new(.022f,-.022f,.003f),new(.002f,-.034f,.013f),
                        new(-.006f,-.004f,.022f),27);
                }
                else if(mallet){
                    // The larger, cord-bound grip needs more room behind the thumb.
                    // Oppose the index across the near face, outside the wooden core.
                    Thumb(palm,new(-.016f,-.026f,-.006f),new(.008f,-.035f,.003f),
                        new(.011f,-.018f,.014f),-24);
                }
                else if(spear){
                    // Keep the thumb on the outside of the shaft.
                    // The proximal thumb travels tangentially, then folds in.
                    Thumb(palm,new(-side*.019f,-.024f,.009f),new(-side*.004f,-.033f,.014f),
                        new(side*.013f,-.014f,.018f),-21*side);
                }
                else Thumb(palm,new(-.019f,-.024f,.002f),new(.012f,-.024f,.018f),
                    new(.021f,-.005f,.013f),-36);
                if(open>0)Unfurl(palm,open,relax,follow);
            }

            readonly Quaternion[,] curled=new Quaternion[5,3];
            void Unfurl(Quaternion palm,float amount,float relax,float follow)
            {
                for(int d=0;d<5;d++)
                    for(int k=0;k<3;k++)curled[d,k]=joints[d,k].bone.localRotation;
                if(side<0)PointFingers(palm,1,relax);
                else{
                    for(int d=0;d<4;d++)
                        for(int k=0;k<3;k++){
                            float bend=(8+d*4+k*(11+2*d)+relax*(7+12*k+3*d))*Deg2Rad;
                            Aim(d,k,palm,new Vector3((d-1.5f)*(.085f-.034f*relax),-Sin(bend),Cos(bend)));
                        }
                    OpenThumb(palm,SmoothStep(0,1,InverseLerp(.21f,.77f,follow)));
                }
                for(int d=0;d<5;d++)
                    for(int k=0;k<3;k++){
                        var joint=joints[d,k].bone;
                        float u=SmoothStep(0,1,InverseLerp(.044f*(d==4?0:d+1),1,amount));
                        joint.localRotation=Quaternion.Slerp(curled[d,k],joint.localRotation,u);
                    }
            }

            // The other hand sights ahead of the throw. Fold the smaller
            // fingers towards the palm as the arm drops clear of the shaft.
            static readonly Vector3 GuideWrist=new(-.146f,-.295f,.546f);
            static Quaternion SightRotation(float lift)=>Quaternion.Euler(13-20*lift,20+15*lift,77-29*lift);
            public void Sight(Transform eye,float lift)
            {
                var at=Vector3.Lerp(new Vector3(-.261f,-.435f,.317f),GuideWrist,lift);
                var palm=eye.rotation*SightRotation(lift);
                Place(eye,eye.TransformPoint(at),palm);
                PointFingers(palm,lift);
            }

            void PointFingers(Quaternion palm,float lift,float relaxed=1)
            {
                for(int d=0;d<4;d++)
                for(int k=0;k<3;k++){
                    float curl=Lerp(d==0?12+9*k:14+4*d+17*k,d==0?13+9*k:29+6*d+30*k,relaxed);
                    float angle=(curl+14*(1-lift))*Deg2Rad;
                    Aim(d,k,palm,new Vector3((1.5f-d)*.061f,-Sin(angle),Cos(angle)));
                }
                OpenThumb(palm,relaxed);
            }

            void OpenThumb(Quaternion palm,float relaxed)
            {
                // Abduct the thumb away from the shaft before folding it back in.
                Thumb(palm,Vector3.Lerp(new(-side*.86f,-.25f,-.30f),new(-side*.70f,-.42f,.65f),relaxed),
                    Vector3.Lerp(new(-side*.85f,-.31f,-.18f),new(-side*.58f,-.32f,.72f),relaxed),
                    Vector3.Lerp(new(-side*.91f,-.20f,.24f),new(-side*.18f,-.30f,.92f),relaxed),-15*side);
            }

            public void Free(Transform eye,Transform target,float flex,float digging,HandRake stroke)
            {
                var palm=target.rotation;
                Place(eye,target.position,palm);
                for(int d=0;d<4;d++)
                {
                    float curl=Clamp01(flex*(.91f+.048f*d)+.033f*d-.042f*Sin(PI*flex)*(1.5f-d));
                    float f=(d-1.5f)*(.077f+.072f*digging)*(1-curl);
                    for(int k=0;k<3;k++)
                    {
                        float angle=(k==0?Lerp(2,66,curl):k==1?Lerp(12,150,curl):Lerp(17,211,curl))*Deg2Rad;
                        var direction=new Vector3(f,-Sin(angle),Cos(angle));
                        if(digging>0 && stroke!=null)
                            direction=Vector3.Slerp(direction,stroke.Direction(d,k),SmoothStep(0,1,digging));
                        Aim(d,k,palm,direction);
                    }
                }
                float blend=stroke!=null?SmoothStep(0,1,digging):0;
                Vector3 Oppose(int joint,Vector3 open,Vector3 closed)
                {
                    var rest=Vector3.Lerp(open,closed,flex);
                    return blend>0?Vector3.Slerp(rest,stroke.Direction(4,joint),blend):rest;
                }
                Thumb(palm,Oppose(0,new(-.62f,-.63f,.43f),new(-.34f,-.88f,.24f)),
                    Oppose(1,new(-.54f,-.32f,.78f),new(.16f,-.58f,.77f)),
                    Oppose(2,new(-.27f,-.25f,.89f),new(.57f,-.14f,.78f)),Lerp(-35*flex,-10,blend));
            }

            // Keep the pad of the middle finger on the same screen ray as
            // the scrape, without stretching the fingers or the forearm.
            public void Plant(Transform eye,Transform target,Vector3 soil,float weight,float scoop)
            {
                var tip=joints[1,2].bone.GetChild(0).position;
                var line=soil-eye.position;
                var at=eye.position+line.normalized*Min(.655f-.073f*scoop,line.magnitude*.9f);
                Place(eye,target.position+(at-tip)*SmoothStep(0,1,weight),target.rotation);
            }

            public void Bear(Transform eye,Vector3 center,Vector3 across,float amount)
            {
                var near=Vector3.ProjectOnPlane(-eye.forward,across).normalized;
                var up=Vector3.Cross(across,near);
                var palm=Quaternion.LookRotation(up*.9f+near*.54f+across*(side*.245f),near);
                var at=center+across*(side*.292f+.023f)+near*(.18f+.009f*side)-up*(.149f-.015f*side);
                Place(eye,Vector3.Lerp(eye.TransformPoint(side*.31f,-.41f,.354f),at,amount),palm);
                for(int d=0;d<4;d++)
                for(int k=0;k<3;k++)
                {
                    float a=((k==0?17:k==1?25:37)+d*1.33f)*Deg2Rad;
                    Aim(d,k,palm,new((d-1.5f)*.065f*side,-Sin(a),Cos(a)));
                }
                Thumb(palm,new(-.83f*side,-.25f,.52f),new(-.62f*side,-.21f,.9f),new(-.39f*side,-.34f,.96f),-18*side);
            }

            public void LetGo(Transform eye,float amount,bool pair)
            {
                float lift=.044f*Sin(PI*amount);
                var initial=pair?new Vector3(side*.28f,-.44f,.83f):new Vector3(.17f,-.32f,.72f);
                var wrist=Vector3.Lerp(initial,new Vector3(.26f*side,-.44f,.31f),amount);
                var palm=eye.rotation*Quaternion.Euler(-61+52*amount,side*(14-29*amount),5*side);
                Place(eye,eye.TransformPoint(wrist+new Vector3(0,lift,.046f*Sin(PI*amount))),palm);
                for(int d=0;d<4;d++)
                for(int k=0;k<3;k++)
                {
                    float a=(12+9*k+d*2+amount*k*12)*Deg2Rad;
                    Aim(d,k,palm,new((d-1.5f)*.098f*side,-Sin(a),Cos(a)));
                }
                Thumb(palm,new(-.8f*side,-.44f,.52f),new(-.55f*side,-.36f,.86f),new(-.16f*side,-.38f,.93f),-15*side);
            }

            public void Scoop(Transform eye,Transform target,float pour,bool seal)
            {
                var palm=eye.rotation*Quaternion.Euler(2+19*pour,-3*side,-158*side);
                var wrist=target.position+eye.TransformVector(-side*(seal?.00885f:.011f),.027f,.028f);
                Place(eye,wrist,palm);
                for(int d=0;d<4;d++)
                {
                    var knuckle=joints[d,0].bone;
                    var metacarpal=knuckle.parent;
                    var initial=knuckle.position-metacarpal.position;
                    var offset=Quaternion.Inverse(palm)*(knuckle.position-wrist);
                    var together=palm*Vector3.right*(side*(d-1.5f)*.0169f-offset.x);
                    metacarpal.rotation=Quaternion.FromToRotation(initial,initial+together)*metacarpal.rotation;
                }
                for(int d=0;d<4;d++)
                for(int k=0;k<3;k++)
                {
                    float angle=((k==0?13:k==1?33:49)+d*2-10*pour)*Deg2Rad;
                    if(!seal){
                        Aim(d,k,palm,new(((1.5f-d)*.021f+.041f)*side,-Sin(angle),Cos(angle)));
                        continue;
                    }
                    // The palms roll inward. Curling in their own plane made both
                    // little fingers hook through each other. Guide each finger in
                    // the same plane as its neighbour, keeping the wrist's sway.
                    var joint=joints[d,k].bone;
                    float seam=eye.InverseTransformPoint(target.position).x-side*.044f;
                    float lane=seam+side*(.00616f+(3-d)*.0144f);
                    angle+=(d==3?8:d==2?1:-3)*Deg2Rad;
                    float remaining=0;
                    for(int n=k;n<3;n++)remaining+=joints[d,n].direction.magnitude;
                    float across=Clamp((lane-eye.InverseTransformPoint(joint.position).x)/Max(.001f,remaining),-.25f,.25f);
                    var bend=Vector3.ProjectOnPlane(palm*new Vector3(0,-Sin(angle),Cos(angle)),eye.right).normalized;
                    var axis=bend*Sqrt(1-across*across)+eye.right*across;
                    Aim(d,k,palm,Quaternion.Inverse(palm)*axis);
                }
                Thumb(palm,new(-.56f*side,-.54f,.66f),new(-.31f*side,-.52f,.92f),new(.12f*side,-.42f,.92f),-10*side);
            }
        }
    }
}
