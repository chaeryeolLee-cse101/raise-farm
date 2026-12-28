using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        internal FarmWatch watch;
        int readyTask=-1, felled=-1;
        float replantAt;
        bool needNewPress;
        internal bool WaterInHands;
        internal float cupBend;
        public static float BrookX(float z)=>4.08f+Sin(z*.68f)*.58f+Sin(z*.35f)*.53f;
        internal void FieldDust(Vector3 surface,Vector3 pull,Vector3 across,float width,int hit)=>
            gathering.Disturb(surface,pull,across,width,hit);
        internal void Chaff(Vector3 cut,Vector3 across,Vector3 along)=>gathering.Chaff(cut,across,along);
        internal void Chime()=>Ring();
        internal void NewEra()
        {
            if(Book.Era==0)Settle();
            watch.Emit(Chirp.Era);
        }
        internal void StartWatch()
        {
            WaterLeft=watch.data.waterCapacity;
            watch.Begin(this);
            axe.Prepare(grove[0],beds[3].transform.position);
            watch.StartSession();
        }
        void WatchFrame(float dt,Keyboard key,Mouse mouse,bool active)
        {
            var w=watch;
            var state=w.State;
            var data=w.data;
            NextNotice();
            bool idleDrip=WaterInHands && water.gameObject.activeInHierarchy &&
                !(state.Round && working && Task==TaskId.Water);
            gathering.Tick(dt,Player,data.Five?idleDrip:WaterLeft>0);
            if(!state.Round && axe.State.Open && !Player.Guided && Rules.Land<9 && Time.time-axe.LandTime>1.21f && felled!=Rules.Land)
            {
                int slot=Rules.Land++;
                felled=slot;
                grove[slot-3].gameObject.SetActive(false);
                beds[slot].transform.parent.gameObject.SetActive(true);
                Shader.SetGlobalFloat(Sky,(Rules.Land-3)/6f);
                w.Notice("나무를 벤 자리에 햇빛이 든다.    밭 "+Rules.Land+"칸    목재 +3");
                if(Rules.Land<9)axe.Prepare(grove[Rules.Land-3],beds[Rules.Land].transform.position);
                else w.Modes(0);
            }
            if(!state.Round && Timber.Count>0 && !axe.Grip.Held && !axe.Busy && Time.time-axe.LandTime>3)StackWood();
            w.InputAndTime(dt,key,active);
            if(w.Irrigated || WaterLeft==0)WaterInHands=false;
            if(w.Presenting || w.Gifts || w.EndScreen || state.AtGate)return;
            if(!w.Armed)w.weapon.gameObject.SetActive(false);
            active=active && !Player.Guided && !axe.Grip.Held && !Reaching && axe.Grip.LastUse!=Time.frameCount;
            bool use=active && FarmInput.Use;
            if(!use)needNewPress=false;
            if(needNewPress)use=false;
            bool press=active && FarmInput.Pressed(Key.E);
            if(Reaching)
            {
                w.ReleaseStems();
                working=false;Earthwork(dt);AnimateReach(dt);return;
            }
            Focus=!w.Armed && !w.Axing && !state.Dark?LookForSite():null;
            var eye=Player.Eye.transform;
            Row=-1;Near=Facing=false;
            var task=TaskId.Dig;
            var implement=Implement.Hand;
            string text="";
            float seconds=1;
            Target=beds[0].transform.position+Vector3.up*.14f;
            bool collectWater=false;
            if(state.Round && w.Axing)axe.Chop(dt,use);
            if(w.Armed)
            {
                task=TaskId.Craft;
                if(w.Freeze<=0)w.CombatPose(dt,use,active && FarmInput.Guard);
                text=w.Info;
                Near=Facing=w.Sighted;
            }
            else if(data.Five && state.Dark)
            {
                // Night restricts work without equipping a combat weapon.
                task=TaskId.Craft;
                if(w.Axing)implement=Implement.Axe;
                text=FarmInput.UsingPad?"방향키 →  무기 들기":"무기 선택    "+w.SlotNames;
            }
            else if(w.Axing)
            {
                task=TaskId.Fell;implement=Implement.Axe;
                Target=axe.tree.Hinge;Near=axe.InReach;Facing=axe.Aimed;
                if(state.Round){
                    text=Facing?"왼쪽   나무 베기    "+axe.State.Cuts+" / "+axe.tool.cuts:
                        Rules.Land>=9?"왼쪽   도끼 휘두르기    ·    밭 9칸 개간 완료":"왼쪽   도끼 휘두르기    ·    가까운 줄기를 겨누세요";
                }else text=axe.State.Fell?"나무가 쓰러진다":Near && Facing?"왼쪽 길게   나무 베기    "+axe.State.Cuts+" / "+axe.tool.cuts:"표시된 나무에 접근해서 줄기를 보세요";
            }
            else
            {
                Vector3 dip=creek.position+Vector3.up*.07f;
                var dir=dip-eye.position;
                collectWater=!w.Irrigated && WaterLeft<data.waterCapacity && dir.magnitude<3.2f &&
                    (Vector3.Dot(eye.forward,dir.normalized)>.82f || transform.position.x>2.72f);
                if(data.Five && !w.Irrigated){
                    // Follow the freshwater channel. Looking at a nearby bed still selects the bed.
                    float z=Clamp(transform.position.z,-16.25f,16.25f);
                    var bank=new Vector3(BrookX(z),-.055f,z);
                    bool atBank=(bank-transform.position).sqrMagnitude<1.87f*1.87f;
                    if(atBank)dip=bank;
                    collectWater=!WaterInHands && (atBank || collectWater);
                }
                int suggested=0;float best=-99;
                for(int i=0;i<Rules.Land;i++)
                {
                    var phase=Rules.rows[i].Phase;
                    var point=beds[i].transform.position+Vector3.up*(phase==Phase.Ripe?.48f:.13f);
                    Vector3 d=point-eye.position;
                    float dot=Vector3.Dot(d.normalized,eye.forward);
                    float score=dot-.043f*d.magnitude+(job==i && work>0?.058f:0);
                    if(score<=best)continue;
                    best=score;suggested=i;Target=point;
                    Facing=dot>.885f;Near=d.magnitude<w.FarmReach;
                }
                if(Facing && Near)Row=suggested;
                int iBed=Row<0?suggested:Row;
                var f=Rules.rows[iBed];
                if(collectWater && (Row<0 || WaterLeft==0 || press))
                {
                    Row=-1;Target=dip;Near=Facing=true;
                    task=TaskId.Fetch;seconds=data.fill;
                    text="왼쪽 길게   개울에서 물 뜨기";
                    Focus=null;
                }
                else if(Row<0)text=WaterInHands?"물을 들고 있어요    흙을 덮은 밭에서 왼쪽 길게":
                    data.Five?"1  농사 도구 "+(w.FieldToolDrawn?"넣기":"들기")+(state.Round?"    2  벌목 도끼    3  무기":"    2  개간    3  무기"):
                    "밭을 가까이서 보세요    2  개간    3  무기";
                else switch(f.Phase)
                {
                    case Phase.Ground:
                        implement=state.AgeIndex==0?Implement.Hand:Implement.Hoe;
                        if(implement==Implement.Hand && Book.Made(RecipeKey.Dibble))implement=Implement.Stick;
                        if(implement==Implement.Hand && Book.Made(RecipeKey.Hoe))implement=Implement.Hoe;
                        seconds=implement==Implement.Hand?plan.handSeconds:state.AgeIndex>0?state.Age.digSeconds:plan.Duration(implement);
                        text="왼쪽 길게   "+(state.AgeIndex>0?state.Age.implement:plan.tools[(int)implement])+"  ·  땅 파기";break;
                    case Phase.Hollow:
                        task=TaskId.Sow;seconds=data.sow;
                        text="왼쪽 길게   "+data.crops[state.Seeds].name+" 심기    Q  작물 변경";break;
                    case Phase.Seeds:
                        task=TaskId.Cover;seconds=data.cover;text="왼쪽 길게   흙 덮기";break;
                    case Phase.Buried:
                        task=TaskId.Water;seconds=data.pour;
                        if(w.Irrigated) WaterLeft=data.waterCapacity;
                        if(WaterLeft==0){Target=dip;use=false;text="물 부족    개울에서 왼쪽 길게";}
                        else text=w.Irrigated?"왼쪽 길게   물길 열기":"왼쪽 길게   물 주기    "+WaterLeft+"회 남음";
                        break;
                    case Phase.Wet:
                        task=TaskId.Ripen;use=false;
                        var c=data.crops[state.cultivar[Row]];
                        float span=state.GrowthSeconds(state.cultivar[Row]);
                        float left=Ceil((float)((1-f.Growth(Time.timeAsDouble,span))*span));
                        text=c.name+" 자라는 중    "+left+"초";break;
                    case Phase.Ripe:
                        task=TaskId.Reap;seconds=data.pluck;
                        text="왼쪽 길게   "+w.NameOf(Row)+" 수확    +"+(state.Round?state.NextYield(Row)+"알":state.PointsFor(Row)+"점");break;
                }
                if(Focus!=null)
                {
                    text+=(Row>=0?"     ":"   ")+"E  "+catalog.NameOf(Focus.kind)+" 줍기";
                    if(press){ReachFor(Focus);use=false;}
                }
                if(active && FarmInput.Pressed(Key.C))
                {
                    bool made=Book.TryCraft(RecipeKey.Hoe)||Book.TryCraft(RecipeKey.Dibble)||Book.TryCraft(RecipeKey.Axe);
                    if(made)Chime();
                    w.Notice(made?"수첩의 재료로 도구를 완성했다.":"Tab  수첩에서 필요한 재료를 확인하세요.");
                }
            }
            if(data.Five && !w.Armed && !w.Axing && Row>=0 && !axe.Grip.Held)
                w.FieldAction(task,ref implement,ref seconds,ref text);
            w.Step=new Goal(task,"농장",1,implement);
            if(job!=Row || readyTask!=(int)task){job=Row;readyTask=(int)task;work=Progress=0;}
            if(axe.Grip.Held)text="E  내려놓기    왼쪽  던지기";
            else if(state.Round && axe.Grip.Target && axe.Grip.Target.Type==Kind.Log)text="E  통나무 들기";
            Action=text;
            bool farm=w.Mode==0 && (Row>=0 || task==TaskId.Fetch);
            working=use && farm && Time.time>=replantAt;
            if(!working || task!=TaskId.Reap)w.ReleaseStems();
            if(!working && task!=TaskId.Dig)work=Progress=0;
            // An explicit tool selection survives changing prompts. Water takes both hands.
            if(data.Five && w.Mode==0 && !working){
                implement=Implement.Hand;
                if(w.FieldToolDrawn && !state.Dark && !WaterInHands && task!=TaskId.Fetch && !axe.Grip.Held){
                    implement=Implement.Hoe;
                    w.ReadyFieldTool();
                }
            }
            if(Equipped!=implement){Equipped=drawn=implement;equipAge=0;impulse=0;}
            equipAge+=dt;
            Shader.SetGlobalVector("_GuideAt",new Vector4(Target.x,Target.y,Target.z,
                w.Armed || Reaching || working || state.Round && w.Axing?0:w.Axing?.23f:Row>=0?.075f:.15f));
            w.cultivator.gameObject.SetActive(implement==Implement.Hoe && (data.Five || state.AgeIndex>0));
            if(data.Five && implement==Implement.Hoe)w.FieldPose(dt,working?Progress:0,task);
            else ToolPose(dt);
            Earthwork(dt);
            Pose(dt);
            if(w.Armed){hand.gameObject.SetActive(false);water.gameObject.SetActive(false);}
            if(!working)return;
            float start=Progress;
            bool done=Hold(dt,seconds);
            bool tipping=state.Round && !w.Irrigated && task==TaskId.Water;
            if(tipping)gathering.Tip(water,Target,start,done?1:Progress,dt);
            if(!done)return;
            replantAt=Time.time+.13f;
            if(task==TaskId.Fetch){
                WaterLeft=data.waterCapacity;
                if(data.Five){WaterInHands=true;needNewPress=true;w.StowFieldTool();}
                sound.Play(Sound.Stream);return;
            }
            var bed=beds[Row];
            if(w.WorkBeds(Row,task)==0)return;
            if(data.Five){w.FinishStroke(task);needNewPress=task==TaskId.Reap;}
            if(w.Automatic)needNewPress=true;
            switch(task)
            {
                case TaskId.Dig:
                    if(implement!=Implement.Hand && !(state.Round && w.CurrentStroke is Stroke.Dibble or Stroke.Chop))
                        gathering.Soil(bed.transform.position,7);
                    FinishScratch();
                    if(implement!=Implement.Hand){impulse=.28f;}
                    break;
                case TaskId.Cover:
                    gathering.Soil(bed.transform.position,6);break;
                case TaskId.Water:
                    WaterInHands=false;
                    if(data.Five){w.StowFieldTool();needNewPress=true;}
                    if(!w.Irrigated)WaterLeft--;
                    if(!tipping)gathering.Pour(eye,Target,data.Five && !w.Irrigated?water.position:null);
                    break;
                case TaskId.Reap:
                    if(state.Round)w.ReleaseStems();
                    else gathering.Spill(Target,2,false);
                    replantAt=Time.time+.46f;break;
            }

        }
    }
}
