using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    [DefaultExecutionOrder(45)]
    public sealed partial class AxeLesson : MonoBehaviour
    {
        public StoneTool tool;
        public ForestTree tree;
        public Transform axe;
        public GameObject log,branch;
        public Light fire;
        public Material wood,effect,sapwood;
        public Clearing State { get; private set; }=new();
        public Walker Player {get;private set;}
        public Grip Grip {get;private set;}
        public float Away => Vector3.Distance(transform.position,tree.transform.position);
        public bool Aimed {get;private set;}
        public bool TooLarge {get;private set;}
        public bool InReach => FreeCut?Aimed:Away<=tool.reach;
        public bool Busy => swing>=0 || (State.Fell && !State.Open);
        public float Elapsed => Time.time-lastProgress;
        public float HintUntil {get;private set;}
        public float Angle {get;private set;}
        public float Opening {get;private set;}
        public Vector3 Direction {get;private set;}
        public Vector3 PlotPoint => journey?plot:tree.transform.position + 1.26f*Vector3.Cross(Direction,Vector3.up);
        Vector3 plot;
        public void Prepare(ForestTree elm,Vector3 bed)
        {
            tree=elm;plot=bed;
            State=new Clearing();
            Angle=tilt=elapsedFall=load=shake=Opening=0;
            swing=-1;hit=Aimed=TooLarge=false;
            lastProgress=Time.time;
        }
        public float SwingPhase => swing;
        public bool Hints {get;private set;}=true;
        public float LandTime {get;private set;}
        float pulse;
        float swing=-1, tilt, load, lastProgress, impact, elapsedFall, shake, locked;
        bool hit;
        Vector3 safeSide, releasePoint;
        Journey journey;
        Transform grasp;
        ForestEffects fx;
        UniversalRenderPipelineAsset quality;
        RenderPipelineAsset previous;
        static readonly int Patch=Shader.PropertyToID("_NewLoam");
        static readonly int Gap=Shader.PropertyToID("_ForestGap");

        void Start()
        {
            grasp=axe.Find("Right hand");
            journey=GetComponent<Journey>();Player=GetComponent<Walker>();Grip=GetComponent<Grip>();
            Player.Look(new(0,4));
            previous=QualitySettings.renderPipeline;
            quality=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            quality.renderScale=1;quality.shadowDistance=19;quality.mainLightShadowmapResolution=2048;
            QualitySettings.renderPipeline=quality;
            var camera=Player.Eye;
            camera.backgroundColor=Forms.Ink(0x6c8883);
            fx=new ForestEffects(wood,effect,gameObject);
            lastProgress=Time.time;
        }
        void OnDestroy()
        {
            fx?.Dispose();
            if(quality && QualitySettings.renderPipeline==quality) QualitySettings.renderPipeline=previous;
            if(quality) Destroy(quality);
            Shader.SetGlobalVector(Patch,Vector4.zero);
            Shader.SetGlobalVector(Gap,Vector4.zero);
        }
        internal void Knap(Vector3 point)=>fx.Hit(point,Vector3.up*.3f,0,journey.watch);
        void Update()
        {
            if(journey && journey.BookOpen)return;
            var eye=Player.Eye.transform;
            bool atBench=journey && journey.watch && journey.watch.AtBench;
            bool playing=!atBench && Player.Active && FarmPilot.Pointer!=null && FarmPilot.Keys!=null;
            if(playing && FarmInput.Pressed(Key.H)) HintUntil=Time.time+6;
            if(playing && FarmPilot.Keys.f1Key.wasPressedThisFrame) Hints=!Hints;
            float dt=Time.deltaTime;
            if(FreeCut){
                // WatchFrame handles the axe after mode changes and menu checks.
                fx.Tick(dt,fire,tree,0);
                return;
            }
            if(!State.Fell && (!journey || journey.Chopping && !journey.Reaching && journey.Equipped==Implement.Axe))
            {
                Aim(eye);
                if(playing && FarmInput.Use && !Busy) TrySwing();
            }
            if(swing>=0) Swing(dt);
            if(State.Fell && !State.Open) Fall(dt);
            if(!atBench && State.Open && Player.Guided && (!journey || !journey.Ending) && Time.time-LandTime>1.19f) Player.Guided=false;
            if(State.Fell)
            {
                float age=State.Open?Time.time-LandTime:0;
                Opening=SmoothStep(0,.46f,InverseLerp(20,84,Angle))+.54f*SmoothStep(0,1,age/.64f);
            }
            Vector3 at=tree.transform.position;
            pulse=State.Open?Sin(Clamp01((Time.time-LandTime)/1.28f)*PI):0;
            Shader.SetGlobalVector(Patch,new(PlotPoint.x,PlotPoint.y,PlotPoint.z,State.Open?1:0));
            Shader.SetGlobalVector(Gap,new(at.x,at.y,at.z,Opening*(1+.45f*pulse)));
            fx.Tick(dt,fire,tree,Opening);
            if(journey && journey.Equipped!=Implement.Axe && !State.Fell && tree.arrow.gameObject.activeSelf)tree.arrow.gameObject.SetActive(false);
            if(playing && !FarmInput.Use) load=0;
        }
        public void HeavyImpact()
        {
            fx.Play(3,.43f);
        }
        void Aim(Transform eye)
        {
            var to=tree.Hinge-eye.position;
            Vector3 toward=Vector3.ProjectOnPlane(to,Vector3.up).normalized;
            Aimed=Vector3.Dot(toward,Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized)>.85f &&
                  eye.forward.y<.52f && eye.forward.y>-.97f;
            TooLarge=false;
            if(Physics.Raycast(eye.position,eye.forward,out var hitInfo,3.15f))
            {
                var other=hitInfo.collider.GetComponentInParent<ForestTree>();
                TooLarge=other && other.diameter>tool.maxDiameter;
                if(TooLarge || other && other!=tree && !other.bole)Aimed=false;
            }
            if(!Busy && State.Cuts==0)
            {
                Direction=-toward;
                if(toward.sqrMagnitude>.5f) tree.notch.rotation=Quaternion.LookRotation(Direction);
            }
            bool show=Aimed && InReach;
            tree.arrow.gameObject.SetActive(show && eye.forward.y<-.66f);
            if(show && State.Cuts==0) tree.opening.position=PlotPoint;
        }
        public bool TrySwing()
        {
            if(FreeCut)return DrawBack();
            if(journey && (!journey.Chopping || journey.Equipped!=Implement.Axe))return false;
            if(State.Fell || Busy || !Aimed || !InReach || Grip.Held || tree.diameter>tool.maxDiameter) return false;
            swing=0;hit=false;
            locked=Player.Eye.fieldOfView;
            load=Min(1,load+.25f);
            fx.Play(0,.54f);
            return true;
        }
        void Swing(float dt)
        {
            if(!hit)
            {
                Vector3 target=tree.Hinge+Direction*.305f-Player.Eye.transform.position;
                Player.Face(Vector3.Slerp(Player.Eye.transform.forward,target.normalized,1-Exp(-Time.deltaTime*7.6f)));
            }
            swing+=dt/tool.swingTime;
            if(!hit && swing>=.51f)
            {
                hit=true;
                if(Away>tool.reach+.23f || !Aimed) {swing=-1;return;}
                int before=State.Cuts;
                State.Strike(tool.cuts);
                tree.cutFaces[RoundToInt(before*5f/tool.cuts)].SetActive(false);
                tree.cutFaces[RoundToInt(State.Cuts*5f/tool.cuts)].SetActive(true);
                lastProgress=Time.time;
                shake=.024f+load*.014f;
                impact=Time.time;
                fx.Hit(tree.Hinge+Direction*.328f,Direction,State.Cuts,journey?journey.watch:null);
                if(State.Fell)
                {
                    tree.arrow.gameObject.SetActive(false);
                    tree.standing.enabled=false;
                    Aimed=false;
                    Player.Guided=true;
                    safeSide=Vector3.Cross(Direction,Vector3.up);
                    releasePoint=transform.position;
                    tilt=3.7f;
                    fx.Play(2,.87f);
                }
            }
            if(swing>=1) swing=-1;
        }
        void Fall(float dt)
        {
            elapsedFall+=dt;
            // Accelerate about the cut like a rod about one end.
            tilt+=dt*(8.75f+149*Sin(Angle*Deg2Rad));
            Angle=Min(90,Angle+tilt*dt);
            float flex=Sin(17*elapsedFall)*.83f*Exp(-elapsedFall*3.1f);
            tree.bole.rotation=Quaternion.AngleAxis(-Angle-flex,safeSide);
            float a=SmoothStep(0,1,(Angle-53)/37);
            tree.crown.localScale=Vector3.one*(1-a)*(journey?.7f:1);
            tree.bole.position=tree.Hinge+(Vector3.up-tree.bole.up)*.214f
                +Direction*(.71f*a)-Vector3.up*(.619f*a);
            if(Angle>29 && tree.notch.gameObject.activeSelf) tree.notch.gameObject.SetActive(false);
            var goal=tree.transform.position+Direction*3.52f+safeSide*2.06f;
            var destination=Vector3.Lerp(releasePoint,goal,SmoothStep(0,1,elapsedFall/1.05f));
            var move=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(destination-transform.position,Vector3.up),dt*5.1f);
            Player.Body.Move(move-Vector3.up*dt*4);
            var track=tree.Hinge+tree.bole.up*Lerp(1.45f,1.89f,Angle/90);
            Player.Face(Vector3.Slerp(Player.Eye.transform.forward,(track-Player.Eye.transform.position).normalized,1-Exp(-dt*5)));
            if(Angle>=90) FinishFall();
        }
        void FinishFall()
        {
            State.Landed();
            LandTime=impact=lastProgress=Time.time;
            shake=.098f;
            tree.bole.gameObject.SetActive(false);
            tree.fertileGround.transform.position=PlotPoint;
            tree.fertileGround.SetActive(!journey);
            Vector3 origin=tree.transform.position;
            for(int i=0;i<3;i++)
            {
                Vector3 p=origin+Direction*(1.27f+1.23f*i);
                SpawnPiece(log,p,Direction,false);
            }
            for(int i=0;i<3;i++)
            {
                float s=i==1?.89f:-.85f;
                Vector3 p=origin+Direction*(1.32f+i*1.23f)+safeSide*s;
                SpawnPiece(branch,p,Direction+safeSide*Sin(1+i*2)*.63f,true);
            }
            fx.Land(origin,Direction);
        }
        void SpawnPiece(GameObject template,Vector3 p,Vector3 along,bool small)
        {
            if(Physics.Raycast(p+Vector3.up*2,Vector3.down,out var surface,4)) p.y=surface.point.y;
            p.y+=small?.061f:.229f;
            var o=Instantiate(template,p,Quaternion.FromToRotation(Vector3.up,along.normalized));
            var ends=o.transform.Find(small?"Broken twig":"Split ends");
            if(sapwood && ends)ends.GetComponent<MeshRenderer>().sharedMaterial=sapwood;
            var piece=Produce.FromWood(o,small);
            if(journey)journey.Timber.Add(piece);
            if(Player.Body.bounds.Intersects(piece.Shape.bounds)) Grip.PreventOverlap(piece);
        }
        void LateUpdate()
        {
            if(journey && journey.BookOpen)return;
            var eye=Player.Eye.transform;
            if(journey && journey.watch && journey.watch.AtBench)return;
            if(FreeCut){FreePose();return;}
            float elapsed=Time.time-impact;
            if(State.Open && elapsed<.65f)
            {
                float impulse=Exp(-elapsed*8f)*Sin(elapsed*32f);
                eye.localRotation*=Quaternion.Euler(1.08f*impulse,0,.62f*impulse);
            }
            if(Player.Guided && State.Open && (!journey || !journey.Ending))
                Player.Face(Vector3.Slerp(eye.forward,(tree.Hinge-eye.position).normalized,1-Exp(-Time.deltaTime*4)));
            if(elapsed<.43f && shake>0 && (!journey || !journey.watch || journey.watch.Options.shake))
                eye.localPosition=Vector3.up*(1.56f+shake*Exp(-elapsed*10)*Sin(elapsed*54));
            if(Busy || (Player.Guided && State.Fell))
                Player.Eye.fieldOfView=Lerp(locked,State.Fell?73:62,State.Fell?Clamp01(elapsedFall*1.8f):Clamp01(1-Abs(swing-.5f)*3));
            if(journey && (journey.Reaching || journey.Equipped!=Implement.Axe || journey.Ending))
            {
                if(axe.gameObject.activeSelf)axe.gameObject.SetActive(false);
                return;
            }
            float t=Max(0,swing);
            float up=SmoothStep(0,1,t/.32f)-SmoothStep(0,1,(t-.32f)/.19f);
            float contact=SmoothStep(0,1,(t-.32f)/.19f)-SmoothStep(0,1,(t-.61f)/.39f);
            contact*=1-.067f*Exp(-Max(0,t-.51f)*18)*Sin(Max(0,t-.51f)*60);
            float lower=State.Open && journey && !journey.Chopping?0:State.Open?1-SmoothStep(0,1,(Time.time-LandTime-.68f)/.55f):Clamp01(elapsedFall*2);
            float recover=Sin(PI*Clamp01((t-.57f)/.43f));
            float draw=journey?journey.DrawDrop:0;
            Vector3 rest=new Vector3(.213f,-.233f-.033f*Player.Running-.34f*draw,.371f)+Player.Sway*.83f;
            Vector3 pose=rest+new Vector3(.042f,.063f,-.038f)*up+new Vector3(.018f,-.074f,-.041f)*recover+new Vector3(-.045f,.089f,.014f)*contact-Vector3.up*.32f*lower;
            var turn=Quaternion.Slerp(Player.Wrist*Quaternion.Euler(7,-29,-15),Quaternion.Euler(-9,4,-31),up);
            turn=Quaternion.Slerp(turn,Quaternion.Euler(10,-53,-11),contact);
            if(contact>0)
            {
                var aim=eye.InverseTransformPoint(tree.Hinge+Direction*.31f);
                var align=aim*(.57f/Max(.4f,aim.z))-turn*new Vector3(-.033f,.449f,.292f)*axe.localScale.x;
                pose=Vector3.Lerp(pose,align,contact);
            }
            if(hit && !State.Fell && t>.51f)
            {
                float after=t-.51f;
                float kick=Sin(after*43)*Exp(-after*12);
                turn*=Quaternion.Euler(3.5f*kick,-2.1f*kick,2.3f*kick);
                pose+=new Vector3(.004f,.004f,-.015f)*kick;
            }
            turn*=Quaternion.Euler(12*recover,5*recover,11*recover);
            axe.SetLocalPositionAndRotation(pose,turn);
            if(axe.gameObject.activeSelf==(bool)Grip.Held) axe.gameObject.SetActive(!Grip.Held);
            if(journey && grasp && !Grip.Held)journey.FollowWrist(grasp);
        }

    }
}