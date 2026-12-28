using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static RaiseFarm.Forms;

namespace RaiseFarm.Forest
{
    [DefaultExecutionOrder(60)]
    public sealed partial class Journey : MonoBehaviour
    {
        public ValleyPlan plan;
        public FieldBed[] beds;
        public Transform secondHand;
        public SkinnedMeshRenderer rightFingers,leftFingers;
        internal ForagerArms liveHands;
        internal float palmCurl;
        public Transform basket,wild,creek,fire,sprout,hand,water,grainPile;
        public Transform[] stalks;
        public HarvestRules Rules {get;}=new();
        public int Index {get;private set;}
        public int Done {get;private set;}
        public Goal Goal=>watch?watch.Step:plan.steps[Index];
        public TaskId Task=>Goal.task;
        public Implement Equipped {get;private set;}
        public int Unlocked {get;private set;}
        public Vector3 Target {get;private set;}
        public float Progress {get;private set;}
        public bool Near {get;private set;}
        public bool Facing {get;private set;}
        public float Last {get;private set;}
        public string Thought {get;private set;}
        public string Action {get;private set;}
        public string ThoughtNow=>Time.time<speechUntil?Thought:"";
        public bool Detailed=>Time.time<axe.HintUntil || Time.time-Last>30;
        public int WaterLeft {get;private set;}
        public bool Chopping=>Task==TaskId.Fell || Task==TaskId.Reveal;
        public bool Ending=>Task==TaskId.Arrival || Task==TaskId.Complete;
        public Walker Player {get;private set;}
        public AxeLesson axe {get;private set;}
        public int Row {get;private set;}
        public float Dawn {get;private set;}
        public string Status=>"내 땅 "+Rules.Land+"칸     모은 낟알 "+(Rules.Handful+Rules.Stored);
        float speechUntil,checkAt,drainAt,drag,work,lockUntil;
        int bundle,job=-1;
        bool first=true;
        Foley sound;
        Gathering gathering;
        public bool Refill=>Task==TaskId.Water && WaterLeft<=0;
        void Start()
        {
            axe=GetComponent<AxeLesson>(); Player=GetComponent<Walker>();
            sound=GetComponent<Foley>();
            gathering=new Gathering(axe.wood);
            handRake=HandRake.Load();
            Player.TrailGait=true;
            BeginDiscovery();
            watch=GetComponent<FarmWatch>();
            if(watch){StartWatch();return;}
            Enter();
        }
        public void Say(string s,float seconds=3.3f){Thought=s;speechUntil=Time.time+seconds;}
        void Enter()
        {
            Last=Time.time;Done=0;work=Progress=0; job=-1;lockUntil=Time.time+.23f;
            if(Task==TaskId.Gather)Say("개울가에 먹을 만한 이삭이 있네.");
            if(Task==TaskId.Store)Say("낟알을 움막 옆에 모아 두자.");
            if(Task==TaskId.Sleep)Say("한 알이 땅에 떨어졌네. 이제 좀 쉬자.");
            if(Task==TaskId.Discover)Say("흘린 낟알에서 싹이 났네. 일부러 심어 볼까?",5);
            if(Task==TaskId.Dig && Rules.Land==3)Say("손으로 흙을 파고 씨앗을 놓아 보자.");
            if(Task==TaskId.Fetch)Say("개울에서 두 손으로 물을 떠 오자.");
            if(Task==TaskId.Ripen)Say("모닥불 곁에서 자면 내일이 돼.");
            if(Task==TaskId.Reap){Rules.Harvested=0;Say("이삭이 여물었다. 이제 거두자.");}
            if(Task==TaskId.Water)Say("물이 새기 전에 밭으로 가자.");
            if(Task==TaskId.Complete)Say("저 넓은 땅을 다 밭으로 만들 수 있을까?",60);
            Equipped=Goal.tool;
            OnMilestone();
            CheckSupplies();
            Locate();
        }
        partial void OnMilestone();
        partial void ExtraTarget(ref Vector3 point,ref string label);
        partial void ExtraAction(bool use,bool press,float dt);
        partial void AnimateExtra(float dt);
        void Advance(int count=1)
        {
            Done+=count;Last=Time.time;Progress=work=0;lockUntil=Time.time+.18f;
            if(Done>=Goal.amount && Index+1<plan.steps.Length){Index++;Enter();}
        }
        void Update()
        {
            if(!Player.enabled)return;
            var k=FarmPilot.Keys;var m=FarmPilot.Pointer;
            if(watch && (watch.SessionInput(k) || watch.PauseWhenAway()))return;
            if(Browse(k,m))return;
            float dt=Time.deltaTime;
            bool active=Player.Active && k!=null && m!=null && !Player.Guided;
            if(watch){WatchFrame(dt,k,m,active);return;}
            if(active && !Ending && !axe.Busy && !Reaching)
            {
                int old=(int)Equipped,choice=old;
                if(k.digit1Key.wasPressedThisFrame)choice=0;
                if(k.digit2Key.wasPressedThisFrame)choice=1;
                if(k.digit3Key.wasPressedThisFrame)choice=2;
                if(k.digit4Key.wasPressedThisFrame)choice=3;
                if(m.scroll.ReadValue().y!=0)choice=(old+(m.scroll.ReadValue().y<0?1:Unlocked))%(Unlocked+1);
                if(choice<=Unlocked && choice!=old){Equipped=(Implement)choice;work=Progress=0;}
            }
            Act(dt,active && m.leftButton.isPressed,active && k.eKey.wasPressedThisFrame,
                active?m.delta.ReadValue().magnitude:0);
        }
        public void Act(float dt,bool use,bool press,float motion)
        {
            if(BookOpen)return;
            NextNotice();
            double now=Time.timeAsDouble+Rules.Offset;
            Dawn=MoveTowards(Dawn,0,dt*.86f);
            if(WaterLeft>0 && Time.time>drainAt)
            {
                WaterLeft--;drainAt=Time.time+plan.leakSeconds;Say("손가락 사이로 물이 샌다.");
            }
            if(Time.time>checkAt)
            {
                checkAt=Time.time+.2f;
                for(int i=0;i<Rules.Land;i++)
                    if(Rules.rows[i].Phase==Phase.Wet)Refresh(i);
                if(Task==TaskId.Ripen && System.Array.TrueForAll(Rules.rows,f=>f.Phase!=Phase.Wet))Advance();
            }
            gathering.Tick(dt,Player,WaterLeft>0);
            Locate();
            if(drawn!=Equipped){drawn=Equipped;equipAge=0;impulse=0;}
            equipAge+=dt;
            working=use && Near && Facing && Equipped==Goal.tool && !Reaching && !axe.Grip.Held;
            AnimateExtra(dt);
            Earthwork(dt);
            if(Reaching){AnimateReach(dt);return;}
            Pose(dt);
            if(axe.Grip.LastUse==Time.frameCount || axe.Grip.Held || Player.Guided || Time.time<lockUntil || Ending || Task==TaskId.Complete)return;
            if(press && Focus!=null){ReachFor(Focus);return;}
            if(press && Task==TaskId.Gather && gathering.Pick(Player.transform.position))
            {
                Rules.Handful++;Done=Rules.Handful;Last=Time.time;sound.Play(Sound.Seeds);
                if(Done>=Goal.amount)Advance(0);
                return;
            }
            if(!Near || !Facing || Equipped!=Goal.tool) {if(!Chopping)Progress=0;return;}
            if(Row<0 && (Task==TaskId.Dig || Task==TaskId.Sow || Task==TaskId.Cover || Task==TaskId.Reap || Task==TaskId.Water && !Refill))return;
            if(job!=Row){job=Row;work=Progress=0;}
            if(Task==TaskId.Gather)
            {
                if(!use){drag=work=Progress=0;return;}
                drag+=motion*.045f;
                if(!Hold(dt,1.08f))return;
                int kept=Rules.Strip(drag,first,out int lost);first=false;
                gathering.Spill(Target,lost);
                stalks[bundle].gameObject.SetActive(false);
                bundle=(bundle+1)%stalks.Length;
                if(bundle==0 && Rules.Handful<Goal.amount)foreach(var s in stalks)s.gameObject.SetActive(true);
                Say("손에 "+kept+"알, 땅에 "+lost+"알.  E로 주울 수 있어요.",1.7f);
                drag=0;sound.Play(Sound.Seeds);Advance(kept);return;
            }
            if(Task==TaskId.Store && press)
            {
                Rules.Deposit();grainPile.gameObject.SetActive(true);
                gathering.Spill(sprout.position+Vector3.up*.06f,1,false);
                sound.Play(Sound.Seeds); Advance();return;
            }
            if((Task==TaskId.Sleep || Task==TaskId.Ripen) && press)
            {
                Rules.Rest(plan.growthSeconds);Dawn=1;
                sprout.gameObject.SetActive(true);
                gathering.Clear();
                for(int i=0;i<Rules.Land;i++)Refresh(i);
                sound.Play(Sound.Pull);Advance();return;
            }
            if(Task==TaskId.Discover && press){sound.Play(Sound.Seeds);Advance();return;}
            if((Task==TaskId.Fetch || Refill) && use && Hold(dt,.73f))
            {
                WaterLeft=3;drainAt=Time.time+plan.leakSeconds;
                sound.Play(Sound.Stream);
                if(Task==TaskId.Fetch)Advance();else {lockUntil=Time.time+.26f;}
                return;
            }
            if(Task==TaskId.Dig && use && Equipped==Implement.Hoe)Rake(dt);
            if(Task==TaskId.Dig && use && Hold(dt,plan.Duration(Equipped)))
            {
                int span=Equipped==Implement.Hoe?3:1;
                int start=span==3?Row/3*3:Row;
                for(int i=start;i<start+span;i++)
                {
                    Rules.rows[i].Dig();
                    if(Equipped==Implement.Hand)FinishScratch();
                    else gathering.Soil(beds[i].transform.position,span==3?25:9);
                    Refresh(i);
                }
                if(Equipped!=Implement.Hand)impulse=.32f;
                if(span==3)axe.HeavyImpact();
                if(Equipped!=Implement.Hand)sound.Play(Sound.Hoe);
                Advance(span);return;
            }
            if(Task==TaskId.Sow && use && Hold(dt,.45f))
            {
                Rules.rows[Row].Sow(Rules.Grade);Rules.Stored--;Refresh(Row);
                sound.Play(Sound.Seeds);Advance();return;
            }
            if(Task==TaskId.Cover && use && Hold(dt,.65f))
            {
                Rules.rows[Row].Cover();Refresh(Row);
                sound.Play(Sound.Hoe);Advance();return;
            }
            if(Task==TaskId.Water && !Refill && use && Hold(dt,.72f))
            {
                WaterLeft--;Rules.rows[Row].Pour(now);Refresh(Row);
                gathering.Pour(Player.Eye.transform,Target);
                sound.Play(Sound.Stream);Advance();return;
            }
            if(Task==TaskId.Reap && use && Hold(dt,.72f))
            {
                Rules.Reap(Row,plan.harvest,out int scattered);Refresh(Row);
                gathering.Spill(Target,scattered,false);sound.Play(Sound.Pull);Advance();return;
            }
            ExtraAction(use,press,dt);
        }
        void Refresh(int i)=>beds[i].Refresh(Rules.rows[i],Rules.rows[i].Growth(Time.timeAsDouble+Rules.Offset,plan.growthSeconds));
        bool Hold(float dt,float duration)
        {
            work+=dt;Progress=Clamp01(work/duration);
            if(work<duration)return false;
            work=Progress=0;return true;
        }
        public void Locate()
        {
            Vector3 point=transform.position;string label="";
            Row=-1;
            if(Task==TaskId.Gather){point=stalks[bundle].position+Vector3.up*.52f;label="왼쪽 길게  이삭 훑기   ·   천천히 움직이면 덜 흩어져요";}
            else if(Task==TaskId.Store){point=basket.position+Vector3.up*.32f;label="E  바구니에 낟알 쏟기";}
            else if(Task==TaskId.Sleep || Task==TaskId.Ripen){point=fire.position;label="E  모닥불 옆에서 다음 날까지 자기";}
            else if(Task==TaskId.Discover){point=sprout.position+Vector3.up*.18f;label="E  싹 살펴보기";}
            else if(Task==TaskId.Fetch || Refill){point=creek.position;label="왼쪽 길게  두 손으로 물 뜨기";}
            else if(Task==TaskId.Dig || Task==TaskId.Sow || Task==TaskId.Cover || Task==TaskId.Water || Task==TaskId.Reap)
            {
                Phase wanted=Task switch{TaskId.Dig=>Phase.Ground,TaskId.Sow=>Phase.Hollow,TaskId.Cover=>Phase.Seeds,TaskId.Water=>Phase.Buried,_=>Phase.Ripe};
                var cam=Player.Eye.transform;float best=-1000;
                for(int i=0;i<Rules.Land;i++)
                {
                    if(Rules.rows[i].Phase!=wanted)continue;
                    if(Task==TaskId.Dig && Rules.Land>3 && Goal.amount==3 && Goal.tool==Implement.Hand && i<3)continue;
                    var p=beds[i].transform.position+Vector3.up*(Task==TaskId.Reap?.64f:.15f);
                    Vector3 d=p-cam.position;
                    float score=Vector3.Dot(d.normalized,cam.forward)*4-.19f*d.magnitude;
                    if(work>0 && i==job && d.magnitude<2.75f)score+=1.8f;
                    if(score<=best)continue;
                    best=score;Row=i;point=p;
                }
                label=Task switch {TaskId.Dig=>"왼쪽 길게  "+plan.tools[(int)Equipped]+(Equipped==Implement.Hand?"으로":"로")+" 땅 파기",TaskId.Sow=>"왼쪽  씨앗 넣기",TaskId.Cover=>"왼쪽  흙 덮기",TaskId.Water=>"왼쪽  물 주기   ·   남은 물 "+WaterLeft+"회",_=>"왼쪽 길게  이삭 거두기"};
            }
            else ExtraTarget(ref point,ref label);
            Target=point;
            Vector3 diff=point-Player.Eye.transform.position;
            Near=diff.magnitude<2.84f;
            Facing=Vector3.Dot(diff.normalized,Player.Eye.transform.forward)>.78f;
            if(axe.Grip.Held)label="E  내려놓기     왼쪽 클릭  던지기";
            else if(Equipped!=Goal.tool)label=((int)Goal.tool+1)+"  "+plan.tools[(int)Goal.tool]+" 꺼내기";
            else if(!Near)label="WASD  표시된 곳으로 이동    "+CeilToInt(diff.magnitude)+"m     H  도움말";
            else if(!Facing)label="금빛 표시를 바라보세요";
            if(Detailed && !Near && Equipped==Goal.tool)
            {
                label=Task switch
                {
                    TaskId.Gather=>"개울가 금빛 이삭까지 WASD로 이동 후 왼쪽 길게",
                    TaskId.Fetch=>"개울에 다가가 물을 보고 왼쪽 길게",
                    TaskId.Select=>"움막 앞 받침대에서 굵은 씨 고르기  ·  E",
                    TaskId.Fell or TaskId.Reveal=>"표시된 나무의 줄기에 다가가 왼쪽 길게",
                    _=>Refill?"개울에서 물을 다시 떠 오세요  ·  왼쪽 길게":"화살표를 따라 금빛 표시로 가세요   ·   WASD  이동     Shift  달리기"
                };
            }
            if(LookingForParts)
                label=RevealDirection?"표시된 재료 근처에서 E로 줍기":
                    (Book.Knows(Wanted)?"주변 둘러보기     Tab  제작 수첩     H  도움말":"주변의 재료를 찾아보세요     H  도움말");
            Focus=LookForSite();
            if(Focus!=null)label=(Task==TaskId.Gather && Near && Facing?"왼쪽 길게  이삭 훑기     ":"")+"E  "+catalog.NameOf(Focus.kind)+" 줍기";
            if(axe.Grip.Held)label="E  내려놓기     왼쪽 클릭  던지기";
            else if(axe.Grip.Target && !Player.Guided)label="E  나무 들기";
            Action=label;
            bool guide=!Ending && RevealDirection && (axe.Hints || Detailed);
            if(Focus!=null){point=Focus.Center;guide=true;}
            Shader.SetGlobalVector("_GuideAt",new Vector4(point.x,point.y,point.z,guide?(Detailed?.27f:.11f)*(1-contactWeight):0));
        }
        // Work can finish or be interrupted between frames. The hand follows through
        // independently of the rules, so the next row needn't wait for the recovery.
        float reach,clench,brush,ready,equipAge,raiseCup,liftWater;
        Implement drawn;
        public float DrawDrop=>1-SmoothStep(0,1,equipAge/.24f);
        void Pose(float dt)
        {
            bool visible=Task!=TaskId.Sharpen && Task!=TaskId.Temper && !axe.Grip.Held && !Ending && Equipped==Implement.Hand;
            if(hand.gameObject.activeSelf!=visible)hand.gameObject.SetActive(visible);
            bool fieldIdle=watch && watch.data.Five && !working;
            bool cupped=visible && !fieldIdle && (Task==TaskId.Fetch || Task==TaskId.Water);
            bool coast=watch && watch.data.Five;
            if(coast)cupped=visible && watch.Mode==0 && !watch.State.Dark && !watch.Irrigated &&
                (Task==TaskId.Fetch || (working?Task==TaskId.Water:WaterInHands));
            raiseCup=cupped?MoveTowards(raiseCup,1,dt*5.8f):0;
            liftWater=cupped?MoveTowards(liftWater,WaterInHands || Task==TaskId.Water?1:0,dt*5.5f):0;
            if(!cupped && water.gameObject.activeSelf)water.gameObject.SetActive(false);
            secondHand.gameObject.SetActive(cupped);
            if(!visible){ready=reach=brush=clench=0;return;}
            bool strip=Task==TaskId.Gather || Task==TaskId.Reap;
            bool dig=Task==TaskId.Dig;
            float p=working && !dig?Progress:0;
            float ease=1-Exp(-dt*19);
            float to=SmoothStep(0,1,p/.40f);
            float close=SmoothStep(0,1,(p-.29f)/.25f);
            float lift=SmoothStep(0,1,(p-.49f)/.38f);
            float draw=SmoothStep(0,1,(p-.78f)/.22f);
            ready=Lerp(ready,!fieldIdle && (Near&&Facing || Focus!=null)?1:0,1-Exp(-dt*6));
            reach=Lerp(reach,to-.44f*lift-.56f*draw,ease);
            clench=Lerp(clench,close-draw,ease);
            brush=Lerp(brush,lift-draw,ease);
            float swing=Sin(PI*p);
            cupBend=swing;
            RestPose(out var pos,out var turn);
            var contact=new Vector3(.047f,-.068f,.453f);
            if(Near && Facing)
            {
                var aim=Player.Eye.transform.InverseTransformPoint(Target);
                if(aim.z>.25f)contact+=Vector3.ClampMagnitude(new Vector3(aim.x,aim.y,0)*(.39f/aim.z),.087f);
            }
            pos=Vector3.Lerp(pos,contact,reach);
            if(strip)pos+=new Vector3(-.064f,.132f,-.074f)*brush;
            else if(Task==TaskId.Cover)pos+=new Vector3(-.11f,.008f,.012f)*brush;
            else pos+=new Vector3(.022f,.028f,.019f)*brush;
            turn=Quaternion.Slerp(turn,Quaternion.Euler(strip?-10:16,-22,strip?33:5),reach);
            turn*=Quaternion.Euler(-22*brush,9*brush,-17*brush);
            float curl=Clamp01(.32f+.032f*Sin(Time.time*1.8f)-.23f*reach+
                (strip?.73f:.43f)*clench+.12f*Player.Running);
            if(contactWeight>0)
            {
                float bend=SmoothStep(0,1,contactWeight);
                turn=Quaternion.Slerp(turn,Quaternion.Inverse(Player.Eye.transform.rotation)*rakeAngle,bend);
                curl=Lerp(curl,rakeCurl,bend);
            }
            if(cupped)
            {
                float height=-.163f+.066f*swing;
                float z=.338f+.105f*swing;
                if(coast){
                    float pour=working && Task==TaskId.Water?SmoothStep(0,1,p):0;
                    float dip=Task==TaskId.Fetch?swing:0;
                    float hold=SmoothStep(0,1,liftWater);
                    float lower=1-SmoothStep(0,1,raiseCup);
                    height=-.187f+.047f*hold-.046f*dip+.061f*pour-.19f*lower;
                    z=.339f+.043f*hold+.144f*dip+.121f*pour-.059f*lower;
                    cupBend=.6f*dip+1.92f*pour;
                }
                pos=new Vector3(.044f,height,z)+Player.Sway*.23f;
                turn=Quaternion.Euler(-5+19*swing,-5,29);
                secondHand.SetLocalPositionAndRotation(new Vector3(-.044f,height,z)+Player.Sway*.23f,Quaternion.Euler(-5+19*swing,5,-29));
                curl=0;
                if(!liveHands && leftFingers){leftFingers.SetBlendShapeWeight(0,0);leftFingers.SetBlendShapeWeight(1,100);}
            }
            palmCurl=curl;
            if(!liveHands && rightFingers)
            {
                rightFingers.SetBlendShapeWeight(0,100*curl);
                rightFingers.SetBlendShapeWeight(1,cupped?100:0);
            }
            hand.SetLocalPositionAndRotation(pos,turn);
            bool filled=cupped && WaterLeft>0 && (!coast || WaterInHands || (working && Task==TaskId.Water));
            water.gameObject.SetActive(filled);
            if(filled)
            {
                float wave=Sin(4*Time.time);
                var eye=Player.Eye.transform;
                var surface=new Vector3(-.044f,.052f-.028f*cupBend+.0015f*wave,.078f);
                water.SetPositionAndRotation(eye.TransformPoint(pos+surface),eye.rotation*Quaternion.Euler(-4+24*cupBend,0,wave*4));
                float amount=1;
                if(coast && working && Task==TaskId.Water){
                    amount=watch.State.Round?Sqrt(1-InverseLerp(.29f,.85f,p)):1-SmoothStep(0,1,InverseLerp(.5f,1,p));
                }
                water.localScale=new Vector3(.84f+.15f*WaterLeft,1.06f,.65f+.109f*WaterLeft)*amount;
            }
        }
        void RestPose(out Vector3 pos,out Quaternion turn)
        {
            float run=Player.Running;
            float pump=Sin(Player.Phase-.67f)*Player.Pace*(Player.Bob?1:0);
            float high=ready*(1-run);
            pos=new Vector3(.215f-.029f*high,-.35f+.098f*high-.18f*DrawDrop,.312f)+Player.Sway;
            pos+=new Vector3(-.033f,.062f,.051f)*pump*(.29f+.86f*run);
            turn=Player.Wrist*Quaternion.Euler(12-13*high-9*pump,-28-12*run,32+15*run);
        }
    }
}
