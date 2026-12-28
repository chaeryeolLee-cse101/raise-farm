using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        internal bool Collecting=>axe.Grip.Held || axe.Grip.Target || axe.Grip.LastUse==Time.frameCount ||
            Reaching || axe.Busy || LookForSite()!=null;
        internal void PrepareBench()
        {
            WaterInHands=working=false;
            work=Progress=0;needNewPress=true;Equipped=drawn=Implement.Hand;
            hand.gameObject.SetActive(false);secondHand.gameObject.SetActive(false);water.gameObject.SetActive(false);
            hoe.gameObject.SetActive(false);dibble.gameObject.SetActive(false);
            axe.axe.gameObject.SetActive(false);
        }
    }

    public sealed partial class FarmWatch
    {
        public Transform bench,mallet;
        public enum BenchMode { Off, Menu, Making, Inspect }
        public BenchMode Bench {get;private set;}
        public int Pattern {get;private set;}
        public int Blows {get;private set;}
        public WeaponTrait Approach {get;private set;}
        public WorkOrder Offer=>State.Goods.Quote(Pattern,Approach);
        public bool AtBench=>Bench!=BenchMode.Off;
        public bool Hammering=>Bench==BenchMode.Making;
        public string WorkshopNote {get;private set;}
        public string BenchRaid {get;private set;}
        public Vector3 BenchTop=>bench.TransformPoint(0,.983f,-.061f);
        const float Cycle=.573f,Contact=.34f;
        WorkOrder pending;
        float beatAge,benchScale,noticeUntil;
        int requested;
        bool landed;
        Vector3 restHandle;
        Quaternion restTurn;
        public float BlowPhase=>beatAge<0?0:Clamp01(beatAge/Cycle);
        public bool FacingBench {
            get {
                if(!data.Five || !bench || State.AtGate || State.Dark || State.Due || J.BookOpen || Paused || J.Player.Guided ||
                    J.axe.Busy || J.Reaching || J.axe.Grip.Held || J.axe.Grip.Target || J.axe.Grip.LastUse==Time.frameCount)return false;
                var delta=BenchTop-Eye.position;
                if(delta.sqrMagnitude>3.72f || Vector3.Dot(Eye.forward,delta.normalized)<.871f)return false;
                if(Physics.Raycast(Eye.position,delta.normalized,out var h,delta.magnitude-.09f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !h.transform.IsChildOf(bench))return false;
                return !PickupFirst;
            }
        }
        bool PickupFirst {
            get {
                if(J.Collecting || Physics.Raycast(Eye.position,Eye.forward,out var hit,3) && hit.collider.GetComponent<Produce>())return true;
                if(SpearLanded && thrown && !InFlight && Min(Flat(thrown.position+thrown.up*tipLength-transform.position),
                    Flat(thrown.position-transform.position))<=2.25f)return true;
                for(int i=0;i<loose.Count;i++)if(loose[i] && Time.time-flight[i]>=.29f &&
                    Vector3.Distance(transform.position,loose[i].position)<=2.25f)return true;
                return false;
            }
        }
        string TonightAtBench()
        {
            if(State.Round)return State.Tonight.enemies;
            var roles=new System.Collections.Generic.List<string>();
            for(int n=0;n<State.Wave;n++){
                var enemy=State.Craft.Enemy(n,State.Day,State.LastRaid,State.ForecastRaid);
                if(!roles.Contains(enemy.title))roles.Add(enemy.title);
            }
            return string.Join("  ·  ",roles);
        }
        void OpenWorkshop()
        {
            benchScale=Time.timeScale;
            restHandle=mallet.position;restTurn=mallet.rotation;
            Pattern=State.AgeIndex*Workshop.Slots;
            for(int i=Pattern;i<(State.AgeIndex+1)*Workshop.Slots;i++)
                if(!State.Goods.Owns(i)){Pattern=i;break;}
            BenchRaid=TonightAtBench();
            Approach=WeaponTrait.Plain;
            Bench=BenchMode.Menu;WorkshopNote="";Blows=requested=0;
            Help=false;
            J.Player.Guided=true;Time.timeScale=0;
        }
        void LeaveWorkshop(bool cancelled)
        {
            mallet.SetPositionAndRotation(restHandle,restTurn);
            J.Player.Guided=false;Time.timeScale=benchScale;
            Cursor.lockState=CursorLockMode.Locked;
            Bench=BenchMode.Off;shotAt=Max(shotAt,Time.time+.2f);
            if(cancelled)Notice("제작 취소    ·    작물은 그대로예요.",1.8f);
        }
        void StartWork()
        {
            var box=State.Goods;
            pending=Offer;
            if(!box.CanFinish(pending,State.AgeIndex)){
                WorkshopNote=box.Grade(Pattern)>=box.MaxGrade(Pattern)?"끝까지 강화했어요.":
                    !box.Affordable(pending)?"표시된 작물을 더 모으세요.":"좌우로 무기 성격을 먼저 고르세요.";
                noticeUntil=Time.unscaledTime+2.15f;return;
            }
            Time.timeScale=benchScale;
            Bench=BenchMode.Making;beatAge=-1;landed=false;
            J.PrepareBench();
            FieldToolDrawn=false;
            ReleaseChain();trail.enabled=false;strike=-1;Blocking=winding=false;Mark=null;
            Mode=0;weapon.gameObject.SetActive(false);cultivator.gameObject.SetActive(false);
            Step=new Goal(TaskId.Craft,"제작대");
            SwingHammer(0);
        }
        void HitBench()
        {
            landed=true;Blows++;
            J.axe.Knap(BenchTop);
            if(Blows!=3)return;
            if(!State.Goods.Finish(pending,State.AgeIndex)){LeaveWorkshop(true);return;}
            Emit(Chirp.Build);
        }
        void ShowProduct()
        {
            mallet.SetPositionAndRotation(restHandle,restTurn);
            J.Player.Guided=false;
            EquipWeapon(pending.weapon);
            J.Player.Guided=true;
            beatAge=0;Bench=BenchMode.Inspect;
            weapon.gameObject.SetActive(true);
            Notice(HandArm.label+"   +"+State.Forge+"     "+(pending.Making?"제작 완료":"강화 완료"),2.4f);
            J.Chime();SaveNow();
        }
        void SwingHammer(float t)
        {
            var focus=BenchTop;
            J.Player.Face(Vector3.Slerp(Eye.forward,(focus-Eye.position).normalized,1-Exp(-Time.deltaTime*13)));
            var rest=Eye.TransformPoint(.217f,-.244f,.398f);
            var wind=Eye.TransformPoint(.272f,.008f,.342f);
            // Rotate around the striking face. The head touches the shaft at the instant the sound fires.
            var towards=Vector3.ProjectOnPlane(focus-Eye.position,Vector3.up).normalized;
            var axis=(towards-Eye.right*.37f-Vector3.up*.08f).normalized;
            var strikeRot=Quaternion.LookRotation(Vector3.down,axis);
            var strikePos=focus+Vector3.up*.012f-strikeRot*new Vector3(0,.305f,.132f);
            var ready=Eye.rotation*Quaternion.Euler(19,-12,14);
            var high=Eye.rotation*Quaternion.Euler(-26,12,-9);
            float up=SmoothStep(0,1,t/.155f);
            float down=Pow(Clamp01((t-.155f)/(Contact-.155f)),1.75f);
            // Rest the stone on the workpiece for the first part of the rebound.
            // Keep the impact and complete cycle exactly where the input expects them.
            const float restUntil=Contact+.059f;
            float recover=SmoothStep(0,1,(t-restUntil)/(Cycle-restUntil));
            var grip=Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(rest,wind,up),strikePos,down),rest,recover);
            var turn=Quaternion.Slerp(Quaternion.Slerp(Quaternion.Slerp(ready,high,up),strikeRot,down),ready,recover);
            mallet.SetPositionAndRotation(grip,turn);
        }
        bool BenchInput(Keyboard kb)
        {
            if(!data.Five || Paused || J.BookOpen || !bench || !mallet)return false;
            if(!AtBench){
                if(!J.Player.Active || !FarmInput.Pressed(Key.E) || !FacingBench || strike>=0 || InFlight)return false;
                OpenWorkshop();return true;
            }
            if(Blows<3 && (FarmInput.Back || kb?.escapeKey.wasPressedThisFrame==true)){
                LeaveWorkshop(true);return true;
            }
            if(Bench==BenchMode.Menu){
                if(Time.unscaledTime>=noticeUntil)WorkshopNote="";
                int count=(State.AgeIndex+1)*Workshop.Slots;
                bool next=FarmInput.Down || kb?.downArrowKey.wasPressedThisFrame==true;
                bool prev=FarmInput.Up || kb?.upArrowKey.wasPressedThisFrame==true;
                if(next || prev){
                    Pattern=(Pattern+(next?1:count-1))%count;Approach=WeaponTrait.Plain;WorkshopNote="";
                    Emit(Chirp.Seed);
                }
                if(State.Goods.NeedsTrait(Pattern)){
                    if(FarmInput.Left || kb?.leftArrowKey.wasPressedThisFrame==true)Approach=WeaponTrait.Swift;
                    if(FarmInput.Right || kb?.rightArrowKey.wasPressedThisFrame==true)Approach=WeaponTrait.Weight;
                    if(Approach!=WeaponTrait.Plain)WorkshopNote="";
                }
                if(FarmInput.OK || kb?.enterKey.wasPressedThisFrame==true)StartWork();
                return true;
            }
            if(PauseWhenAway())return true;
            float dt=Time.deltaTime;
            State.Tick(dt);Growth();
            if(Bench==BenchMode.Inspect){
                beatAge+=dt;
                PoseWeapon(HandArm.kind,0,false);
                float show=Sin(PI*Clamp01(beatAge/.62f));
                weapon.localPosition+=Vector3.up*(show*.082f-.24f*(1-SmoothStep(0,1,beatAge/.235f)));
                weapon.localRotation*=Quaternion.Euler(-11*show,-7*show,16*show);
                if(beatAge>.62f)LeaveWorkshop(false);
                return true;
            }
            if(FarmInput.Throw && requested<3)requested++;
            if(beatAge<0 && requested>Blows){beatAge=0;landed=false;}
            if(beatAge<0){SwingHammer(0);return true;}
            beatAge+=dt;
            if(!landed && beatAge>=Contact){SwingHammer(Contact);HitBench();return true;}
            SwingHammer(beatAge);
            if(beatAge>=Cycle){
                if(Blows==3)ShowProduct();
                else beatAge=-1;
            }
            return true;
        }
    }
}
