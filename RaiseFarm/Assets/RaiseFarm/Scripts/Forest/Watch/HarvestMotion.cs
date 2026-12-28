using UnityEngine;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    // The authored tool socket is 46 mm above the hoe origin on the hand rig.
    public sealed partial class FarmWatch
    {
        public Transform millRotor,waterGate,ox,horse,seedWheel;
        public Transform[] oxLegs,horseLegs;
        public Transform[] paddies;
        public Stroke CurrentStroke {get;private set;}
        public int Strokes {get;private set;}
        float strokeClock,drawClock;
        Transform reins;
        Vector3 pullFrom,pullTo;
        int drawing=-1;
        void EquipFarm()
        {
            J.hoe.GetComponent<MeshRenderer>().enabled=false;
            cultivator.localPosition=new Vector3(.003f,.046f,.005f);
            cultivator.localRotation=Quaternion.identity;
            PrepareCharges();
            if(millRotor)millRotor.parent.gameObject.SetActive(Irrigated);
            if(reins)reins.gameObject.SetActive(false);if(ox)ox.gameObject.SetActive(false);
            if(horse)horse.gameObject.SetActive(false);
            if(Irrigated){
                for(int i=0;i<State.farm.Land;i++){
                    var row=State.farm.rows[i];
                    if(row.Phase==Phase.Buried){row.Pour(Time.timeAsDouble);RefreshCrop(i);}
                }
            }
        }
        internal void ReadyFieldTool()
        {
            CurrentStroke=State.Craft.work;
            farmTool.sharedMesh=State.Age.toolMesh;
        }
        internal void StowFieldTool()=>FieldToolDrawn=false;
        internal void FieldAction(TaskId task,ref Implement tool,ref float seconds,ref string label)
        {
            var a=State.Craft;
            bool harvest=task==TaskId.Reap;
            bool drill=task==TaskId.Sow && a.last;
            if(!harvest && !drill && task!=TaskId.Dig)return;
            tool=Implement.Hoe;
            CurrentStroke=harvest?a.harvest:drill?Stroke.Drill:a.work;
            farmTool.sharedMesh=harvest?a.sickle:drill?a.seeder:State.Age.toolMesh;
            if(task==TaskId.Dig){
                seconds=State.Age.digSeconds;
                label="왼쪽 길게   "+(a.last?a.digLabel:State.Age.implement+"   ·   "+a.digLabel);
            }else if(harvest){
                seconds=a.reapSeconds;
                label="왼쪽 길게   "+a.reapLabel+"   ·   "+NameOf(J.Row)+"  +"+State.PointsFor(J.Row)+(State.Round?"알":"점");
            }else{
                seconds=1.31f;
                label="왼쪽 길게   말 파종기   ·   "+data.crops[State.Seeds].name+" 여러 줄 심기";
            }
        }

        static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public static Pose SampleStroke(Stroke kind,float t)
        {
            float lift=Ease(t,0,.32f),drive=Ease(t,.29f,.62f),pull=Ease(t,.59f,.94f);
            float recoil=Sin(PI*pull);
            float work=Sin(t*PI);
            float sweep=Ease(t,.18f,.81f);
            Vector3 p=new(.213f,-.18f,.457f),angle;
            switch(kind){
                case Stroke.Dibble:
                    // Three small, separated holes, with a relaxed return between them.
                    float hold=Ease(t,0,.14f)*(1-Ease(t,.83f,1));
                    float strokes=Clamp01((t-.10f)/.75f)*3;
                    float phase=Repeat(strokes,1);
                    float poke=Ease(phase,.14f,.68f)*(1-Ease(phase,.69f,.99f));
                    float slide=Ease(t,.22f,.82f);
                    p+=new Vector3((-.143f+.05f*slide)*hold,.092f*hold-.112f*poke,.102f*hold+.115f*poke);
                    angle=new(23+20*hold+17*poke,-13+6*hold,6-11*hold+4*poke);break;
                case Stroke.Flint:
                    p+=new Vector3(.051f*lift-.39f*sweep,.042f*lift-.087f*drive+.07f*pull,.156f*work);
                    angle=new(36+31*work,-22+61*sweep,15+62*work);break;
                case Stroke.Chop:
                    // The bronze hoe lifts once, bites, then levers the soil back.
                    float bite=Ease(t,.34f,.55f),lever=Ease(t,.6f,.88f),rest=Ease(t,.85f,1);
                    float give=Sin(PI*Ease(t,.55f,.64f));
                    p+=new Vector3(-.041f*lift-.132f*bite+.11f*lever+.063f*rest,
                        .127f*lift-.183f*bite+.017f*give+.056f*lever,
                        -.047f*lift+.273f*bite-.19f*lever-.036f*rest);
                    angle=new(17-21*lift+52*bite-3*give-25*lever-6*rest,-17,-11-18*work);break;
                case Stroke.Sweep:
                    p+=new Vector3(.102f*lift-.5f*sweep,.063f*work-.053f*sweep,.121f*work);
                    angle=new(12+35*work,-52+88*sweep,17+36*sweep);break;
                case Stroke.Plough:
                    p+=new Vector3(-.078f*work,.017f*Sin(4*PI*t),.144f*work);
                    angle=new(13+3*Sin(6*PI*t),-9+10*t,-14+4*Sin(6*PI*t));break;
                case Stroke.Sluice:
                    p+=new Vector3(-.26f*lift+.17f*pull,-.06f*lift+.21f*drive-.16f*pull,.177f*lift-.158f*pull);
                    angle=new(68-56*drive,-16+21*pull,-18+39*drive);break;
                case Stroke.Bundle:
                    p+=new Vector3(-.13f*lift-.151f*drive+.11f*pull,.133f*pull-.07f*lift,.244f*lift-.255f*drive);
                    angle=new(31+25*lift-28*pull,-44+52*drive,21+52*lift-16*pull);break;
                case Stroke.Scythe:
                    p+=new Vector3(.125f*lift-.535f*sweep+.132f*pull,.121f*lift-.124f*drive+.09f*pull,.113f*work);
                    angle=new(8+52*work,-67+128*sweep,51-24*lift+38*drive);break;
                case Stroke.Harrow:
                    float drag=Ease(t,.34f,.81f);
                    p+=new Vector3(-.122f*lift+.102f*drag,.113f*lift-.126f*drive+.064f*pull,.251f*lift-.282f*drag);
                    angle=new(37+35*drive-48*pull,-8-9*lift+14*drag,9*Cos(t*PI));break;
                case Stroke.Drill:
                    p+=new Vector3(-.102f*lift+.06f*Sin(2*PI*t),.037f*Sin(4*PI*t),.155f*drive-.17f*pull);
                    angle=new(7+5*Cos(6*PI*t),-5,24-46*sweep);break;
                default:
                    p+=new Vector3(-.32f*drive,.123f*pull,.162f*lift-.24f*pull);
                    angle=new(32+25*drive,-27+51*drive,4+43*work);break;
            }
            return new Pose(p,Quaternion.Euler(angle));
        }
        float lastStroke;
        internal void FieldPose(float dt,float progress,TaskId task)
        {
            cultivator.gameObject.SetActive(true);
            J.dibble.gameObject.SetActive(false);
            J.hoe.gameObject.SetActive(true);
            if(State.Round && task==TaskId.Dig && progress>lastStroke){
                bool Reached(float contact)=>lastStroke<contact && progress>=contact;
                if(CurrentStroke==Stroke.Dibble && (Reached(.27f)||Reached(.52f)||Reached(.77f)))PlaySignal(FarmCue.Dibble);
                if(CurrentStroke==Stroke.Chop && Reached(.55f))PlaySignal(FarmCue.Hoe);
            }
            lastStroke=progress;
            var pose=SampleStroke(CurrentStroke,progress);
            float ease=1-Exp(-dt*23);
            var target=pose.position+J.Player.Sway*.56f-Vector3.up*.19f*J.DrawDrop;
            J.hoe.SetLocalPositionAndRotation(Vector3.Lerp(J.hoe.localPosition,target,ease),
                Quaternion.Slerp(J.hoe.localRotation,J.Player.Wrist*pose.rotation,ease));
            if(progress>0 && (CurrentStroke==Stroke.Plough || CurrentStroke==Stroke.Drill)){
                BeginTeam(CurrentStroke==Stroke.Drill,progress);
            }
            if(waterGate && CurrentStroke==Stroke.Sluice)waterGate.localPosition=new(0,.31f+.24f*Sin(PI*progress),0);
        }
        internal void FinishStroke(TaskId action)
        {
            if(action==TaskId.Dig || action==TaskId.Reap || action==TaskId.Sow && State.Final)Strokes++;
            if(drawing>=0)drawClock=.34f;
            if(Irrigated && action==TaskId.Sow){
                gatheringWater=J.Row;
                strokeClock=Time.time+.3f;
            }
        }
        int gatheringWater=-1;
        void BeginTeam(bool drill,float t)
        {
            var team=drill?horse:ox;if(!team)return;
            int lane=J.Row/3;
            if(drawing!=lane || team.gameObject.activeSelf==false){
                drawing=lane;if(ox)ox.gameObject.SetActive(!drill);if(horse)horse.gameObject.SetActive(drill);
                Vector3 center=J.beds[J.Row].transform.position;
                center.x=0;center.y=0;center.z+=.155f;
                float sign=transform.position.x>0?-1:1;
                if(!reins)reins=Detail(null,Resources.Load<Mesh>("Five/TraceRope"),"Yoke trace",Vector3.zero);
                reins.gameObject.SetActive(true);
                pullFrom=center-Vector3.right*sign*1.03f;
                pullTo=center+Vector3.right*sign*2.07f;
                team.rotation=Quaternion.LookRotation(Vector3.right*sign);
            }
            drawClock=.18f;
            team.localScale=Vector3.one*.839f;
            team.position=Vector3.Lerp(pullFrom,pullTo,Ease(t,0,1));
            var legs=drill?horseLegs:oxLegs;
            for(int i=0;i<legs.Length;i++)legs[i].localRotation=Quaternion.Euler(24*Sin(t*PI*5+(i==1||i==2?PI:0)),0,0);
            var from=J.hoe.TransformPoint(-.16f,-.052f,.67f);
            var to=team.TransformPoint(0,.79f,-.54f);
            var dir=to-from;
            reins.position=from;
            reins.rotation=Quaternion.FromToRotation(Vector3.up,dir.normalized);
            reins.localScale=new Vector3(1,dir.magnitude,1);
            if(drill)seedWheel.localRotation=Quaternion.Euler(t*780,0,0);
        }
        void FieldClock(float dt)
        {
            if(millRotor && Irrigated)millRotor.Rotate(0,0,-42*dt,Space.Self);
            if(drawing>=0 && (drawClock-=dt)<=0){if(reins)reins.gameObject.SetActive(false);if(ox)ox.gameObject.SetActive(false);if(horse)horse.gameObject.SetActive(false);drawing=-1;}
            if(gatheringWater>=0 && Time.time>=strokeClock){
                Emit(Chirp.Water);gatheringWater=-1;
            }
        }
    }
}
