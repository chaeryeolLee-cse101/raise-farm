using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public int SelectedArm=>State.Goods?.Slot??0;
        public Gear HandArm=>State.Goods.Held;
        string SlotText(int slot){
            var box=State.Goods;
            int id=box.Next(slot,false);
            return (slot+3)+" "+(id<0?"미제작":box.Tool(id).label);
        }
        public string SlotNames=>SlotText(0)+"    "+SlotText(1)+"    "+SlotText(2);
        public string StockLine{
            get{
                string line="";
                for(int crop=0;crop<=State.AgeIndex;crop++)
                    line+=(crop==0?"":"  ")+data.crops[crop].name+" "+State.Goods.Amount(crop);
                return line;
            }
        }
        int shieldCracks;
        bool shieldBroken;
        public bool HasShield=>!shieldBroken && HandArm.kind==ActionKind.Shield;
        public int BlocksLeft=>HasShield?Mathf.Max(0,State.Goods.GuardCount(State.Goods.Selected)-shieldCracks):0;
        void WearShield(){
            if(!HasShield)return;
            if(++shieldCracks>=State.Goods.GuardCount(State.Goods.Selected)){
                shieldBroken=true;Blocking=false;
                Notice("방패가 갈라졌어요. 다음 날 다시 쓸 수 있어요.");
            }
        }
        public bool CanWind=>HandArm.kind is ActionKind.Sword or ActionKind.Lance or ActionKind.Sabre or ActionKind.LongBlade;
        public bool OnTower {get;private set;}
        public string ToolName=>HandArm.label;
        public bool SpearLanded {get;private set;}
        public int Quiver {get;private set;}
        public int Confronted,Repelled,BlockedShots,Reclaimed,Volleys;
        public bool Primed {get;private set;}
        public float Loading {get;private set;}
        public int ChargesLeft {get;private set;}
        float[] readyAt;
        readonly List<Transform> loose=new();
        readonly List<Vector3> launch=new(),landing=new();
        readonly List<float> flight=new();

        bool thrusting,swished,connected;
        float guardWeight,loadedAtStart,linkWeight;
        bool linked,reverseCut;
        void ReleaseChain(){linked=reverseCut=false;linkWeight=0;}
        string SiteHelp=>State.AgeIndex switch{
            0=>"불로 밀어내고 구덩이로 몰아요. 돌창은 E로 회수해요.",
            1=>"방패로 받아치고 달아나는 도둑을 잡으세요. 화살은 E로 회수해요.",
            2=>"돌담과 문을 지키고 망루 곁에서 E로 올라요.",
            3=>"Z로 망루를 짓고 같은 방향에서 다시 Z로 화살을 채워요.",
            _=>"5 낮에 묻기 · 밤에 기폭   Z 대포 3발   R 장전"
        };
        void ResetArsenal(bool keepSlot=false){
            LeaveTower();ClearCast();ReleaseChain();guardWeight=choke=withdrawal=0;
            shieldCracks=0;shieldBroken=false;
            if(!keepSlot)State.Goods.Select(0);
            readyAt??=new float[State.Goods.Count];
            Primed=true;Loading=0;ChargesLeft=3;System.Array.Clear(readyAt,0,readyAt.Length);shotAt=0;SpearLanded=false;Quiver=8;
            foreach(var item in loose)if(item)Destroy(item.gameObject);
            loose.Clear();launch.Clear();landing.Clear();flight.Clear();
            loaded=0;winding=false;strike=-1;Blocking=false;
        }
        public void SelectArm(int slot)
        {
            if(slot<0 || slot>=Workshop.Slots || J.axe.Grip.Held || J.axe.Busy || J.Player.Guided || !data.Five)return;
            int id=State.Goods.Next(slot,Armed && slot==SelectedArm);
            if(id<0){Notice("아직 만들지 않았어요");return;}
            if(shieldBroken && State.Goods.Tool(id).kind==ActionKind.Shield){
                if(Armed && slot==SelectedArm){Notice("방패는 내일 고쳐져요.");return;}
                id=State.Goods.Next(slot,false);
                while(id>=0 && State.Goods.Tool(id).kind==ActionKind.Shield)id-=Workshop.Slots;
                if(!State.Goods.Owns(id)){Notice("방패는 내일 고쳐져요.");return;}
            }
            EquipWeapon(id);
        }
        void EquipWeapon(int id)
        {
            if(!State.Goods.Owns(id))return;
            Modes(2);
            if(!Armed)return;
            if(id!=State.Goods.Selected){
                strike=-1;winding=false;loaded=0;Blocking=false;ReleaseChain();State.Goods.Select(id);
                shotAt=Max(Time.time+.12f,readyAt[id]);
            }
            blade.sharedMesh=HandArm.shape;
        }
        void SeasonInput(bool active,float dt)
        {
            FieldClock(dt);FlySpear(dt,active);
            if(OnTower && transform.position.y<1.1f)LeaveTower();
            if(active && !J.Player.Guided){
                if(FarmInput.Pressed(Key.Digit3))SelectArm(0);
                if(FarmInput.Pressed(Key.Digit4))SelectArm(1);
                if(FarmInput.Pressed(Key.Digit5))SelectArm(2);
            }
            for(int i=loose.Count-1;i>=0;i--){
                var t=loose[i];
                float k=Clamp01((Time.time-flight[i])/.29f);
                t.position=Vector3.Lerp(launch[i],landing[i],k)+Vector3.up*(.86f*Sin(k*PI));
                if(k<1 || !active || Vector3.Distance(t.position,transform.position)>2.25f || !FarmInput.Pressed(Key.E))continue;
                Quiver++;
                Destroy(t.gameObject);loose.RemoveAt(i);launch.RemoveAt(i);landing.RemoveAt(i);flight.RemoveAt(i);
                Reclaimed++;Notice("투사체를 회수했어요.",1.2f);
            }
            SiteInput(active,dt);
            if(Loading>0 && Armed && HandArm.kind==ActionKind.Matchlock){
                Loading+=dt;
                if(Loading>=3.25f){Primed=true;Loading=0;Emit(Chirp.Build);}
            }
        }
        Transform Detail(Transform parent,Mesh mesh,string title,Vector3 local)
        {
            var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);go.transform.localPosition=local;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=blade.GetComponent<MeshRenderer>().sharedMaterial;
            return go.transform;
        }
        void CastArrow(Gear g,Raider target)
        {
            Vector3 point=target?target.transform.position:Eye.position+Eye.forward*Min(6,g.range);
            if(!target && Physics.Raycast(Eye.position,Eye.forward,out var hitInfo,6))point=hitInfo.point-Eye.forward*.38f;
            point.y=.19f;
            var t=Detail(null,Resources.Load<Mesh>("Five/Arrow"),"Loose arrow",weapon.position);
            t.rotation=Quaternion.Euler(22,Eye.eulerAngles.y,12);
            launch.Add(t.position);landing.Add(point);flight.Add(Time.time);loose.Add(t);
            Quiver--;
        }
        void StartReload(){
            if(HandArm.kind==ActionKind.Matchlock && !Primed && Loading<=0){Loading=.01f;Emit(Chirp.Build);}
        }
        void Wield(float dt,bool use,bool guard)
        {
            var g=HandArm;var kind=g.kind;
            var goods=State.Goods;int id=goods.Selected;float period=goods.Interval(id);
            bool isSpear=kind==ActionKind.StoneSpear;
            bool arrow=kind is ActionKind.Bow or ActionKind.Broadhead;
            bool gun=kind==ActionKind.Matchlock;
            bool ranged=g.Projectile;
            blade.sharedMesh=g.shape;
            bool empty=isSpear && SpearLanded || arrow && Quiver==0 || kind==ActionKind.Shield && shieldBroken;
            weapon.gameObject.SetActive(!J.axe.Grip.Held && !(isSpear && SpearLanded));
            float reach=isSpear && strike>=0 && thrusting?JabReach:g.range*(OnTower && ranged?1.6f:1);
            Mark=Closest(reach,ranged);
            ForestTree trunk=null;
            float depth=0;
            if(State.Round && kind==ActionKind.Axe){
                trunk=J.axe.SightTrunk(reach,out var wood);
                if(trunk)depth=wood.distance;
                if(trunk && Mark){
                    if(Vector3.Distance(Eye.position,Mark.Aim)<wood.distance)trunk=null;
                    else Mark=null;
                }
            }
            BeginTiming(Mark);AimCharge(use,guard,dt);
            bool shield=kind==ActionKind.Shield;
            Blocking=guard && !use && strike<0 && !(shield && shieldBroken) && !(isSpear && SpearLanded);
            if(shield && !shieldBroken && guard && strike<0)Blocking=true;
            Cross=MoveTowards(Cross,0,dt*5);
            if(gun && FarmInput.Pressed(Key.R))StartReload();
            if(!empty && (!gun || Primed) && (use || Charge>=1) && strike<0 && Time.time>=shotAt){
                reverseCut=linked && WeaponMotion.CanLink(kind);
                linked=false;
                if(reverseCut)linkWeight=0;
                heavy=Charge>=1 || CounterReady;CounterReady=false;
                if(heavy)Charges++;
                loadedAtStart=Charge;swished=connected=false;loaded=0;winding=false;thrusting=isSpear && Sighted && Vector3.Distance(Eye.position,Mark.Aim)<JabReach;
                goods.Used();shotAt=readyAt[id]=Time.time+period;strike=0;delivered=false;
                if(!gun && !WeaponMotion.Driven(kind))Emit(Chirp.Attack,ranged?volley:whoosh);
            }
            bool moving=strike>=0;
            bool throwing=isSpear && !thrusting;
            bool driven=WeaponMotion.Driven(kind);
            // Let the empty arm finish its deceleration during the spear cooldown.
            float duration=throwing?period:Min(.84f,period);
            float t=moving?Clamp01(strike+dt/duration):0;
            float impact=throwing?WeaponMotion.Release:driven?WeaponMotion.Contact:gun?.045f:ranged?.27f:.44f;
            if(moving && driven && !swished && t>=impact-.145f){
                Emit(Chirp.Attack,whoosh);swished=true;
            }
            guardWeight=MoveTowards(guardWeight,Blocking?1:0,dt*9.5f);
            // On a continuous attack carry the hand into the next cut.
            // A released button leaves a short, interruptible return to rest.
            if(moving && !reverseCut && WeaponMotion.CanLink(kind) && use && t>=.58f && strike<.58f)
                linked=true;
            if(!use || !moving && Time.time>shotAt+.1f)linked=false;
            linkWeight=linked?(moving?Ease(t,.6f,.876f):1):MoveTowards(linkWeight,0,dt*5);
            if(!moving || !delivered){
                woodContact=trunk && moving;
                movingBark=woodContact?trunk:null;
                trunkDepth=depth;
            }
            PoseWeapon(kind,t,moving,dt);

            if(moving){
                if(!delivered && t>=impact){
                    delivered=true;
                    if(arrow)CastArrow(g,Mark);
                    if(woodContact){
                        connected=true;
                        Emit(Chirp.Block);
                        Notice("전투 도끼는 나무를 벨 수 없어요.    2  벌목 도끼",1.85f);
                    }else if(throwing)ThrowSpear(g,Mark);
                    else if(kind==ActionKind.Keg)Detonate();
                    else if(kind==ActionKind.Torch){
                        foreach(var e in pack)SweepFire(e);
                    }else if(!gun || Ignite()){
                        if(Sighted){
                            connected=driven;
                            StrikeFoe(Mark,g,heavy,thrusting);
                        }
                        if(ranged && !isSpear){
                            var end=Sighted?Mark.Aim:Eye.position+Eye.forward*g.range;
                            if(!Sighted && Physics.Raycast(Eye.position,Eye.forward,out var block,g.range))end=block.point;
                            trail.SetPosition(0,Eye.TransformPoint(.12f,-.1f,.61f));trail.SetPosition(1,end);
                            trail.enabled=true;traceLife=.106f;muzzle.gameObject.SetActive(gun);
                        }
                    }
                }
                strike=t>=1?-1:t;
            }
            traceLife-=dt;if(traceLife<=0){trail.enabled=false;muzzle.gameObject.SetActive(false);}
            string action=kind switch{
                ActionKind.StoneSpear=>SpearLanded?(InFlight?"창이 날아가는 중":"돌창 근처 E 회수"):"가까이 찌르기  ·  멀리 던지기",
                ActionKind.Torch=>"왼쪽으로 불 휘두르기",
                ActionKind.Bow or ActionKind.Broadhead=>"화살 "+Quiver+"  ·  E 회수",
                ActionKind.Shield=>shieldBroken?"방패 파손  ·  다른 무기로 바꾸세요":"받아치기  ·  막기 "+BlocksLeft+"회  ·  왼쪽 밀기",
                ActionKind.Keg=>State.Dark?"왼쪽 기폭  ·  밭 주의":"왼쪽 묻기   거름 "+State.Compost+" / 1",
                ActionKind.Matchlock=>Primed?"왼쪽 발사":Loading<=0?"R 장전   ·   3 칼":Loading<1?"화약 넣기":Loading<2.36f?"탄환 다지기":"심지 붙이기",
                ActionKind.Bolt or ActionKind.Repeater=>Time.time<shotAt?"시위 당기는 중":"왼쪽 발사",
                _=>CanWind?"왼쪽 공격  ·  C 모아치기":"왼쪽 공격  ·  오른쪽 방어"
            };
            Info=Blocking?"방어 중":winding?"모아치기 "+RoundToInt(Charge*100)+"%":ToolName+"   "+action+"    3 · 4 · 5 교체";
        }
        bool woodContact;
        ForestTree movingBark;
        float trunkDepth,woodSwing;
        static readonly Vector3 HatchetEdge=new(0,.298f,.168f);
        Vector3 axeTravel;
        Quaternion axeRoll=Quaternion.identity;
        void CheckEdge(float t)
        {
            // Approaching quadrupeds expose the ridge of the muzzle. Bring the
            // wrist forward and turn the haft towards it, without changing the hit.
            var basis=weapon.parent;
            var bladePoint=HatchetEdge;
            if(!delivered){
                axeTravel=Vector3.zero;axeRoll=Quaternion.identity;
                if(t<=.24f || !Sighted || !Mark.Beast || Mark.role?.line==RaidRole.Bear)return;
                Vector3 target=Mark.head.TransformPoint(0,.018f,.219f);
                Vector3 facing=Eye.position-Mark.transform.position;facing.y=0;
                float front=Ease(Vector3.Dot(Mark.transform.forward,facing.normalized),.48f,.86f);
                float reach=Vector3.Distance(Eye.position,target);
                float distance=front*(1-Ease(reach,1.15f,1.43f))*Ease(reach,.57f,.79f);
                if(distance<=0)return;
                // Accelerate into the actual contact step at any refresh rate.
                float step=Max(.0001f,t-strike);
                float arrival=t+Ceil(Max(0,WeaponMotion.Contact-t)/step)*step;
                float drive=Pow(InverseLerp(.24f,arrival,t),2.25f);
                var to=basis.InverseTransformPoint(target)-weapon.localPosition;
                var rotation=weapon.localRotation;
                var turn=Quaternion.FromToRotation(rotation*bladePoint,to)*rotation;
                var fitted=Quaternion.RotateTowards(rotation,turn,22);
                var hand=Vector3.ClampMagnitude(basis.InverseTransformPoint(target)-fitted*bladePoint,.806f);
                axeTravel=Vector3.ClampMagnitude(hand-weapon.localPosition,.255f)*(drive*distance);
                axeRoll=Quaternion.Slerp(Quaternion.identity,fitted*Quaternion.Inverse(rotation),drive*distance);
            }else if(!connected)return;
            float hold=1-Ease(t,.48f,.735f);
            weapon.localPosition=Vector3.ClampMagnitude(weapon.localPosition+axeTravel*hold,.807f);
            weapon.localRotation=Quaternion.Slerp(Quaternion.identity,axeRoll,hold)*weapon.localRotation;
        }

        float choke,withdrawal;
        void FitPike(float t,float dt)
        {
            float required=0;
            bool impact=t>=WeaponMotion.Contact && t<.62f;
            if(Live(Mark) && Mark.kind==RaiderKind.Scout){
                float end=HandArm.shape.bounds.max.y;
                float clearance=Lerp(.048f,-.038f,Ease(t,.33f,WeaponMotion.Contact));
                float stop=Mark.CoatSurface(weapon.position,weapon.up,end+Max(clearance,0));
                required=Clamp(end+clearance-stop,0,.65f);
                // Prepare for an arm about to cross the shaft. Release this lead-in
                // before impact, so reaching a target still depends on the surface.
                float approach=Clamp(1.66f-Flat(Mark.transform.position-transform.position),0,.35f);
                float aim=Vector3.Cross(weapon.up,Mark.Aim-weapon.position).magnitude;
                required=Max(required,approach*(1-Ease(aim,.3f,.58f))*(1-Ease(t,.35f,WeaponMotion.Contact)));
            }
            // Carry the check through hit stop even if this blow defeated the target.
            if(!impact || !connected)withdrawal=MoveTowards(withdrawal,0,dt*(t>0?2.04f:2.3f));
            withdrawal=Max(withdrawal,required);
            if(withdrawal<=0)return;
            weapon.position-=weapon.up*withdrawal;
            choke=Min(.355f,withdrawal*.76f);
            SupportDistance=Min(SupportDistance,.589f-choke);
        }
        void PoseWeapon(ActionKind kind,float t,bool moving,float dt=0)
        {
            bool spent=kind==ActionKind.StoneSpear && SpearLanded;
            float phase=spent && !moving?1:t;
            var p=new Vector3(.211f,-.193f,.438f);
            var angle=new Vector3(16,-18,-15);
            var turn=Quaternion.Euler(angle);
            float swing=Sin(PI*t);
            LoosenSupport=OpenSupport=GuideHand=FingerRelease=FollowThrough=RelaxHand=0;PalmRoll=0;
            if(WeaponMotion.Driven(kind)){
                var sample=WeaponMotion.Sample(kind,phase,thrusting && moving,reverseCut && moving);
                p=sample.position;turn=sample.rotation;
                if(moving && connected){
                    // Contact checks the wrist. Keep some follow-through, then
                    // blend back into the recovery without replaying the cut.
                    var stop=WeaponMotion.Sample(kind,WeaponMotion.Contact+.036f,thrusting,reverseCut);
                    float resistance=kind is ActionKind.Shield or ActionKind.StoneSpear or ActionKind.Lance or ActionKind.BronzePike?.73f:.26f;
                    if(woodContact && kind==ActionKind.Axe)resistance=.96f;
                    float brake=resistance*Ease(t,.454f,.555f)*(1-Ease(t,.59f,.81f));
                    p=Vector3.Lerp(p,stop.position,brake);
                    turn=Quaternion.Slerp(turn,stop.rotation,brake);
                    if(State.Round && kind==ActionKind.BronzePike){
                        float check=Ease(t,WeaponMotion.Contact,.53f)*(1-Ease(t,.55f,.75f));
                        p+=turn*new Vector3(.006f,-.052f,.012f)*check;
                        turn*=Quaternion.Euler(-2.7f*check,0,1.8f*check);
                    }
                }
                if(linkWeight>0){
                    var next=WeaponMotion.Sample(kind,0,false,true);
                    p=Vector3.Lerp(p,next.position,linkWeight);
                    turn=Quaternion.Slerp(turn,next.rotation,linkWeight);
                }
                if(kind is ActionKind.StoneSpear or ActionKind.Lance or ActionKind.BronzePike){
                    bool cast=kind==ActionKind.StoneSpear && (!thrusting || spent);
                    PalmRoll=cast?-68-81*Ease(phase,.07f,.342f):-68+12*Sin(PI*phase);
                    SupportDistance=cast?.35f:.35f-.097f*Ease(phase,.27f,.53f)*(1-Ease(phase,.56f,.9f));
                    if(cast){
                        // Unhook the fingertips before pulling the front hand away.
                        LoosenSupport=Ease(phase,0,.109f);
                        OpenSupport=Ease(phase,.051f,.253f);
                        GuideHand=1-Ease(phase,.253f,.408f);
                        FingerRelease=Ease(phase,.361f,.513f);
                        FollowThrough=Ease(phase,.429f,.687f);
                        RelaxHand=Ease(phase,.59f,.933f);
                    }
                }else PalmRoll=kind==ActionKind.Shield?-8:WeaponMotion.CutRoll(phase);
                float load=winding?Charge:moving?loadedAtStart*(1-Ease(t,0,.285f)):0;
                if(load>0){
                    p+=new Vector3(.039f,.047f,-.069f)*load;
                    turn*=Quaternion.Euler(-24*load,0,-11*load);
                }
            }else if(kind is ActionKind.Bow or ActionKind.Broadhead){
                turn=Quaternion.Euler(-4,-8,26);p+=new Vector3(-.065f,.085f,.106f)*swing;
            }else if(kind==ActionKind.Keg){
                p+=new Vector3(-.124f,-.123f,.177f)*swing;
                turn=Quaternion.Euler(16+31*swing,-18,-15);
            }else{
                float kick=moving?Pow(1-t,4):0;
                float reload=kind==ActionKind.Matchlock?Clamp01(Loading/3.25f):Clamp01((shotAt-Time.time)/HandArm.period);
                turn=Quaternion.Euler(-2-14*kick+33*Sin(PI*reload),-11,7-39*Sin(PI*reload));
                p+=new Vector3(-.048f,.031f,-.105f*kick);
            }
            if(guardWeight>0 && !spent){
                var blend=SmoothStep(0,1,guardWeight);
                p=Vector3.Lerp(p,new(.117f,-.14f,.39f),blend);
                turn=Quaternion.Slerp(turn,Quaternion.Euler(4,-18,kind==ActionKind.Shield?3:55),blend);
            }
            turn=J.Player.Wrist*turn;
            if(kind==ActionKind.StoneSpear)p+=turn*Vector3.up*SpearGrip;
            weapon.SetLocalPositionAndRotation(p+J.Player.Sway*.72f,turn);
            choke=0;
            if(State.Round && moving && kind==ActionKind.Axe){
                if(woodContact){
                    float stop=Ease(t,.244f,WeaponMotion.Contact)*(1-Ease(t,.55f,.777f));
                    float give=Sin(PI*Ease(t,WeaponMotion.Contact,.59f));
                    woodSwing=t;
                    var edge=HatchetEdge;
                    float close=1-Ease(trunkDepth,.30f,.70f);
                    var contact=Vector3.forward*(Min(trunkDepth,1.06f)-.046f*give);
                    var bite=Quaternion.Euler(41-20*close,-32-35*close,6);
                    weapon.localRotation=Quaternion.Slerp(weapon.localRotation,bite,stop);
                    weapon.localPosition=Vector3.Lerp(weapon.localPosition,contact-bite*edge,stop);
                }else CheckEdge(t);
            }
            if(State.Round && kind==ActionKind.BronzePike && dt>0)FitPike(t,dt);
            else withdrawal=0;
            if(!spent)ClearTool(weapon,HandArm.shape,Vector3.up*(kind==ActionKind.StoneSpear?-SpearGrip:choke));
            if(spent && moving)GuideRelease();
        }
        static bool Live(Raider r)=>r && r.gameObject.activeSelf && !r.Dead;
        void SweepFire(Raider e)
        {
            if(!Live(e) || e.retreat || !e.Beast || Flat(e.transform.position-transform.position)>=TorchReach ||
                State.Round && !ClearRay(Eye.position,e.Aim))return;
            if(State.Round && e.role.line==RaidRole.Bear){
                e.open=Max(e.open,data.rounds.torchOpening);e.hit=.45f;
            }else Repel(e);
        }
        void Repel(Raider r)
        {
            if(r.retreat)return;
            r.wind=0;r.retreat=true;r.stagger=.08f;Repelled++;Emit(Chirp.Block);
        }
        void StrikeFoe(Raider r,Gear g,bool charged,bool jab)
        {
            bool flank=r.Shielded && Vector3.Dot(r.transform.forward,(transform.position-r.transform.position).normalized)<.32f;
            int used=State.Goods.Find(g.kind);
            if(!State.Goods.Owns(used))return;
            int damage=DuelRules.Wound(g,r.role,charged,jab,r.open>0 || flank,State.Goods.Power(used),State.Has(6));
            if(damage<=0){Notice("갑옷에 막혔어요. "+State.Craft.tactic,1.65f);return;}
            // A glancing hit on hide or plate cannot repeatedly cancel the attack wind-up.
            if(damage<=2 && r.hp>damage){
                r.hp-=damage;Cross=.42f;Emit(Chirp.Block);
                Notice("깊이 박히지 않아요. "+State.Craft.tactic,1.5f);
                return;
            }
            if(r.Shielded && charged){r.open=3;Breaks++;}
            Hurt(r,damage);
            if(State.Round)r.fire=0;
            if(!r.Dead && State.Goods.Trait(used)==WeaponTrait.Weight){
                var away=Vector3.ProjectOnPlane(r.transform.position-transform.position,Vector3.up).normalized;
                var to=r.transform.position+away*data.heavyPush;
                if(!Physics.SphereCast(r.transform.position+Vector3.up*.47f,.25f,away,out _,data.heavyPush) &&
                   paths.Passable(r.transform.position,to))r.transform.position=to;
            }
            if(charged || g.kind==ActionKind.Shield)r.stagger=1.44f;
            if(charged && State.Has(9))foreach(var other in pack)
                if(other!=r && Live(other) && Vector3.Distance(other.Aim,r.Aim)<2.4f)Hurt(other,damage/2);
            Feedback(false);
            if(State.Round && g.kind==ActionKind.BronzePike){
                PlaySignal(FarmCue.Bronze);
                if(Options.shake)Kick=.72f;
            }
        }
    }
}
