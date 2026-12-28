using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed class Raider:MonoBehaviour
    {
        public Transform body,head;
        public Transform[] legs,forelegs;
        public GameObject warning;
        public RaiderKind kind;
        internal int hp,maxHp,cell;
        internal float pace,hit,wind,delay,stagger,stride,down;
        internal bool aimingAtPlayer;
        internal int flank,carry;
        internal int[] loot;
        internal float flankTime,open,engaged;
        internal bool retreat;
        internal readonly System.Collections.Generic.Stack<int> route=new();
        public bool Machine=>Flying || kind==RaiderKind.Walker;
        [System.NonSerialized] public Incursion role;
        internal float onField,runLeft;
        internal bool rushed,trampled,bashed;
        internal Vector3 rush;
        internal int bed;
        internal Transform mount,wheel;
        internal Transform[] hooves;
        internal float stridePhase;
        public bool leader,called;
        internal bool rushing;
        internal int plot=-1,plotCell=-1;
        internal float fire,still,basePace;
        internal Vector3 stepOrigin;
        public bool Ranged=>role!=null?role.shoots:Machine || kind==RaiderKind.Gunner;
        public bool Shielded=>role!=null?role.shield && open<=0:(kind==RaiderKind.Knight || kind==RaiderKind.Soldier) && open<=0;
        public Vector3 Weak=>Aim+Vector3.up*(Flying?.275f:.34f);
        public bool Dead=>hp<=0;
        public float Fraction=>hp/(float)maxHp;
        public bool Beast=>kind==RaiderKind.Wolf || kind==RaiderKind.Boar;
        public bool Flying=>kind==RaiderKind.Drone;
        public Vector3 Aim=>transform.position+Vector3.up*(mount?1.72f:Flying?1.61f:Beast?.54f:1.07f);
        internal void Wake(int health,float speed,int route,Vector3 pos)
        {
            hp=maxHp=health;cell=route;pace=speed;wind=stagger=hit=down=0;delay=.42f;
            transform.position=pos;transform.localScale=Vector3.one;
            carry=0;loot=null;retreat=false;flank=Beast?(route%2==0?-1:1):0;flankTime=open=0;engaged=-1;
            this.route.Clear();this.route.Push(cell);
            if(!strikeArm && !Beast && !Flying){strikeArm=body.Find("Strike");guardArm=body.Find("Guard");}
            if(!Flying){
                sole=new Vector3(0,forelegs[0].GetComponent<MeshFilter>().sharedMesh.bounds.min.y,.024f);
                upperLength=(feet==null?forelegs[0]:feet[0].calf).localPosition.magnitude;
            }
            attackMix=WalkWeight=0;stride=.125f;lastPosition=pos;
            warning.SetActive(false);
            Animate(0,false);
            gameObject.SetActive(true);
        }

        // The visible clothing moves with the arm joints, separately from the root.
        // These small volumes only stop the displayed blade. They never select hits.
        internal float CoatSurface(Vector3 origin,Vector3 axis,float length)
        {
            float first=length;
            void Sleeve(Transform joint,float side){
                var inv=joint.worldToLocalMatrix;
                Vector3 p=inv.MultiplyPoint3x4(origin),ray=inv.MultiplyVector(axis);
                float scale=1/ray.magnitude;
                ray*=scale;
                void Check(Vector3 center,float radius){
                    var v=center-p;
                    float d=Vector3.Dot(ray,v);
                    float inset=radius*radius-v.sqrMagnitude+d*d;
                    if(inset<0 || d<0)return;
                    first=Min(first,(d-Sqrt(inset))*scale);
                }
                if(side==0){
                    Check(new(0,1.31f,0),.196f);
                    Check(new(0,1.15f,0),.193f);
                    Check(new(0,.97f,0),.188f);
                    Check(new(0,.81f,0),.178f);
                    return;
                }
                // Shoulder lames, sleeve, leather cuff and glove in the local arm frame.
                Check(new(side*.014f,-.04f,-.005f),.11f);
                Check(new(side*.03f,-.119f,-.014f),.115f);
                Check(new(side*.04f,-.195f,-.027f),.09f);
                Check(new(side*.049f,-.258f,-.037f),.076f);
                var elbow=new Vector3(side*.049f,-.304f,-.029f);
                var palm=new Vector3(side*.036f,-.561f,.031f);
                Check(elbow,.078f);
                Check(Vector3.Lerp(elbow,palm,.17f),.086f);
                Check(Vector3.Lerp(elbow,palm,.37f),.079f);
                Check(Vector3.Lerp(elbow,palm,.56f),.071f);
                Check(Vector3.Lerp(elbow,palm,.75f),.062f);
                Check(palm,.067f);
            }
            Sleeve(body,0);
            if(strikeArm)Sleeve(strikeArm,1);
            if(guardArm)Sleeve(guardArm,-1);
            return first;
        }

        const float BlendTime=.16f;
        Transform strikeArm,guardArm;
        Vector3 lastPosition,sole;
        float upperLength,attackMix;
        Quaternion fallFrom;
        Vector3 fallOrigin;
        public float WalkWeight {get;private set;}
        float Cycle=>Beast?.71f:1.01f;
        float PhaseAt(int i)=>Repeat(stride+((i==0 || i==3)?0:.5f),1);
        public bool Stance(int i)=>PhaseAt(i)<.5f && WalkWeight>.99f;
        internal void Turn(Vector3 to,float dt)
        {
            to.y=0;
            if(to.sqrMagnitude>.0001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),305*dt);
        }
        void Fall(float dt)
        {
            if(down==0){fallFrom=body.localRotation;fallOrigin=body.localPosition;warning.SetActive(false);}
            down+=dt;
            float t=Clamp01(down/(Flying?.48f:.43f));
            float sink=SmoothStep(0,1,t);
            float bump=Sin(PI*Clamp01((t-.77f)/.23f));
            float height=Flying?Lerp(fallOrigin.y,.19f,t*t):Lerp(fallOrigin.y,Beast?.22f:.29f,sink);
            body.localPosition=new Vector3(.08f*sink,height+bump*.043f,fallOrigin.z-.12f*sink);
            body.localRotation=Quaternion.Slerp(fallFrom,Quaternion.Euler(Flying?-46:6,0,cell%2==0?86:-86),sink);
            if(!Flying){
                for(int i=0;i<legs.Length;i++){
                    legs[i].localRotation=Quaternion.RotateTowards(legs[i].localRotation,Quaternion.Euler(-26-i*3,0,0),dt*142);
                    var shin=feet==null?forelegs[i]:feet[i].calf;
                    shin.localRotation=Quaternion.RotateTowards(shin.localRotation,Quaternion.Euler(51,0,0),dt*190);
                }
            }
            if(down>.78f)transform.localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.78f,1.14f,down)));
            if(down>=1.14f)gameObject.SetActive(false);
        }
        struct Footstep
        {
            public Transform calf;
            public Vector3 mark,offset;
            public bool planted,tracked;
            public Quaternion bearing;
        }
        Footstep[] feet;
        Vector3 ankle,stepDirection;
        float neckYaw;
        internal void ArticulateFeet(Mesh[] parts)
        {
            int ix=(int)kind*2;
            if(parts==null || ix+1>=parts.Length || !parts[ix] || !parts[ix+1])return;
            ankle=Beast?new Vector3(0,-.242f,.015f):new Vector3(0,-.350f,.015f);
            feet=new Footstep[forelegs.Length];
            for(int i=0;i<feet.Length;i++){
                var shoe=forelegs[i];
                var calf=new GameObject("Shin",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                calf.SetParent(legs[i],false);
                calf.SetLocalPositionAndRotation(shoe.localPosition,shoe.localRotation);
                calf.GetComponent<MeshFilter>().sharedMesh=parts[ix];
                calf.GetComponent<MeshRenderer>().sharedMaterial=shoe.GetComponent<MeshRenderer>().sharedMaterial;
                shoe.GetComponent<MeshFilter>().sharedMesh=parts[ix+1];
                shoe.SetParent(calf,false);
                shoe.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                feet[i].calf=calf;
                Plant(i,0,transform.forward);
            }
        }
        // In a turn, hold the flat foot at its first point of contact. Only slide
        // when the leg would have to stretch. Ease the residual out during swing.
        void Step(int i,float mix,float phase,float z,float lift,Vector3 direction)
        {
            ref var step=ref feet[i];
            var hip=legs[i];var calf=step.calf;var shoe=forelegs[i];
            float scale=transform.lossyScale.y;
            var rest=hip.localPosition;
            float u=Clamp01((phase-.5f)*2);
            var strideAxis=Vector3.Lerp(transform.forward,direction,.35f).normalized;
            var normal=transform.TransformPoint(new Vector3(rest.x,lift*mix,rest.z+sole.z))+strideAxis*(z*mix*scale);
            var contact=normal;
            var turn=transform.rotation;
            if(Stance(i)){
                if(!step.planted){step.mark=normal;step.bearing=turn;}
                step.planted=step.tracked=true;
                contact=step.mark;
                turn=Quaternion.RotateTowards(turn,step.bearing,55);
            }else{
                float fade=(1-SmoothStep(0,1,u*1.12f))*mix;
                step.planted=false;
                if(fade==0){step.tracked=false;step.offset=Vector3.zero;}
                contact+=step.offset*fade;
                if(step.tracked)turn=Quaternion.Slerp(turn,step.bearing,fade);
                turn*=Quaternion.Euler((Beast?11:18)*Sin(2*PI*u)*mix,0,0);
            }
            var offset=turn*((ankle-sole)*scale);
            Vector3 axis=contact+offset-hip.position;
            float thigh=upperLength*scale,shin=ankle.magnitude*scale;
            float reach=thigh+shin-.0001f;
            if(axis.sqrMagnitude>reach*reach){
                float limit=Sqrt(Max(0,reach*reach-axis.y*axis.y));
                axis=Vector3.ClampMagnitude(new Vector3(axis.x,0,axis.z),limit)+Vector3.up*Max(-reach,axis.y);
            }
            if(step.planted){
                step.mark=hip.position+axis-offset;
                step.offset=step.mark-normal;
                step.bearing=turn;
            }
            float len=Max(.001f,axis.magnitude);
            float along=(thigh*thigh+len*len-shin*shin)/(2*len);
            float bend=Sqrt(Max(0,thigh*thigh-along*along));
            Vector3 knee=axis*(along/len)+Vector3.ProjectOnPlane(transform.forward,axis).normalized*(bend*(Beast && i<2?-1:1));
            hip.rotation=Quaternion.FromToRotation(Vector3.down,knee)*transform.rotation;
            calf.rotation=Quaternion.FromToRotation(transform.rotation*ankle,axis-knee)*transform.rotation;
            shoe.SetPositionAndRotation(calf.TransformPoint(ankle)-turn*(ankle*scale),turn);
        }

        // The stance travels backwards at the measured root speed. The swing
        // returns on a lifted arc. Solve the knee from the two rig lengths.
        void Plant(int i,float mix,Vector3 direction)
        {
            float phase=PhaseAt(i);
            float u=Clamp01((phase-.5f)*2);
            float z=phase<.5f?(.25f-phase)*Cycle:SmoothStep(-.25f,.25f,u)*Cycle;
            float lift=(Beast?.093f:.129f)*Sin(u*PI);
            if(feet!=null){Step(i,mix,phase,z,lift,direction);return;}
            var hip=legs[i];
            var knee=forelegs[i];
            var rest=hip.localPosition;
            Vector3 target=transform.TransformPoint(new Vector3(rest.x,lift*mix,rest.z+sole.z+z*mix));
            var axis=target-hip.position;
            float reach=Min(axis.magnitude,upperLength+sole.magnitude-.0001f);
            float along=(upperLength*upperLength+reach*reach-sole.sqrMagnitude)/(2*Max(.001f,reach));
            float bend=Sqrt(Max(0,upperLength*upperLength-along*along));
            var forward=Vector3.ProjectOnPlane(transform.forward,axis).normalized;
            Vector3 shin=axis.normalized*along+forward*bend*(Beast && i<2?-1:1);
            hip.rotation=Quaternion.FromToRotation(Vector3.down,shin)*transform.rotation;
            knee.rotation=Quaternion.FromToRotation(transform.rotation*sole,target-knee.position)*transform.rotation;
        }
        internal void Animate(float dt,bool moving)
        {
            if(Dead){Fall(dt);return;}
            delay-=dt;stagger-=dt;open-=dt;
            var delta=Vector3.ProjectOnPlane(transform.position-lastPosition,Vector3.up);
            lastPosition=transform.position;
            bool walking=moving && delta.sqrMagnitude>.0000001f;
            if(walking)stride=Repeat(stride+delta.magnitude/Cycle,1);
            WalkWeight=MoveTowards(WalkWeight,walking?1:0,dt/BlendTime);
            float mix=SmoothStep(0,1,WalkWeight);
            float swing=Cos(stride*2*PI)*mix;
            float sway=Sin(Time.time*3+cell*.1f);
            float recoil=Sin(PI*hit);hit=MoveTowards(hit,0,dt*4);
            attackMix=MoveTowards(attackMix,wind>0?1:0,dt/BlendTime);
            float strike=SmoothStep(0,1,attackMix)*SmoothStep(0,1,1-wind/.62f);
            float rise=Flying?1.58f+.07f*sway:
                (Beast?-.044f:-.051f)+(.027f-.022f*Abs(swing))*mix+.003f*sway;
            body.localPosition=new Vector3(0,rise-.025f*recoil,.055f*strike-.083f*recoil);
            body.localRotation=Quaternion.Euler(-14*recoil+9*strike+(Flying?6*mix:0),3*swing,5*recoil);
            float howl=role?.line==RaidRole.Howler && wind<=0?Pow(Max(0,Sin(Time.time*2.6f)),4)*29:0;
            float yaw=4*sway;
            if(feet!=null){
                // A runner picks up the bend with the head, then lets the
                // shoulders catch up. Never chase a spawn or a long warp.
                if(walking && delta.sqrMagnitude<Cycle*Cycle*.49f){
                    float offset=Atan2(Vector3.Dot(delta,body.right),Vector3.Dot(delta,body.forward))*Rad2Deg;
                    float look=SmoothStep(0,1,InverseLerp(1,12,Abs(offset)));
                    float limit=Beast?33:37;
                    yaw=Lerp(yaw*.45f,Clamp(offset,-limit,limit),look);
                }
                neckYaw=dt>0?MoveTowards(neckYaw,yaw,358*dt):yaw;
                yaw=neckYaw;
            }
            head.localRotation=Quaternion.Euler(3*swing-17*strike+7*recoil-howl,yaw,0);
            if(feet!=null){
                // On spawn or a long reposition there is no previous footprint.
                if(!walking || delta.sqrMagnitude>Cycle*Cycle*.49f){
                    stepDirection=transform.forward;
                    for(int i=0;i<feet.Length;i++){
                        feet[i].planted=feet[i].tracked=false;
                        feet[i].offset=Vector3.zero;
                    }
                }else stepDirection=Vector3.RotateTowards(stepDirection,delta.normalized,9*dt,1);
            }
            for(int i=0;i<legs.Length;i++)Plant(i,mix,stepDirection);
            if(!Beast && !Flying){
                strikeArm.localRotation=Quaternion.Euler(-37-76*strike-19*swing+18*recoil,0,-10);
                guardArm.localRotation=Quaternion.Euler(-31+15*swing-29*recoil,0,16);
            }
            warning.SetActive(wind>0 || fire>0);
        }
    }
}
