using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public int SelectedArm {get;private set;}
        public Gear HandArm=>State.Craft.kit[SelectedArm];
        int shieldCracks;
        bool shieldBroken;
        public bool HasShield=>!shieldBroken && (State.AgeIndex>1 || HandArm.kind==ActionKind.Shield);
        public bool CanWind=>!HandArm.Projectile;
        public bool OnTower {get;private set;}
        public string ToolName=>HandArm.label;
        public bool SpearLanded {get;private set;}
        public int Quiver {get;private set;}
        public int Confronted,Repelled,BlockedShots,Reclaimed,Volleys;
        public bool Primed {get;private set;}
        public float Loading {get;private set;}
        public int ChargesLeft {get;private set;}
        readonly float[] readyAt=new float[3];
        readonly List<Transform> loose=new();
        readonly List<Vector3> launch=new(),landing=new();
        readonly List<float> flight=new();

        bool thrusting;
        string SiteHelp=>State.AgeIndex switch{
            0=>"불로 밀어내고 구덩이로 몰아요. 돌창은 E로 회수해요.",
            1=>"방패로 받아치고 달아나는 도둑을 잡으세요. 화살은 E로 회수해요.",
            2=>"돌담과 문을 지키고 망루 곁에서 E로 올라요.",
            3=>"Z로 망루를 짓고 같은 방향에서 다시 Z로 화살을 채워요.",
            _=>"5 낮에 묻기 · 밤에 기폭   Z 대포 3발   R 장전"
        };
        void ResetArsenal(){
            LeaveTower();
            shieldCracks=0;shieldBroken=false;SelectedArm=0;Primed=true;Loading=0;ChargesLeft=3;System.Array.Clear(readyAt,0,3);shotAt=0;SpearLanded=false;Quiver=8;
            foreach(var item in loose)if(item)Destroy(item.gameObject);
            loose.Clear();launch.Clear();landing.Clear();flight.Clear();
            loaded=0;winding=false;strike=-1;Blocking=false;
        }
        public void SelectArm(int slot)
        {
            if(slot<0 || slot>2 || J.axe.Grip.Held || J.axe.Busy || J.Player.Guided)return;
            if(slot==2 && shieldBroken && State.AgeIndex==1){Notice("방패는 다음 날 고칠 수 있어요.");return;}
            Modes(2);
            if(!Armed)return;
            if(slot!=SelectedArm){
                strike=-1;winding=false;loaded=0;Blocking=false;SelectedArm=slot;
                shotAt=Max(Time.time+.12f,readyAt[slot]);
            }
            blade.sharedMesh=HandArm.shape;
        }
        void SeasonInput(bool active,float dt)
        {
            FieldClock(dt);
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
                if(t.name=="Thrown spear")SpearLanded=false;else Quiver++;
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
        void Cast(Gear g,Raider target,bool spear)
        {
            Vector3 point=target?target.transform.position:Eye.position+Eye.forward*Min(6,g.range);
            if(!target && Physics.Raycast(Eye.position,Eye.forward,out var hitInfo,6))point=hitInfo.point-Eye.forward*.38f;
            point.y=spear?.34f:.19f;
            var t=Detail(null,spear?g.shape:Resources.Load<Mesh>("Five/Arrow"),spear?"Thrown spear":"Loose arrow",weapon.position);
            t.rotation=Quaternion.Euler(22,Eye.eulerAngles.y,12);
            launch.Add(t.position);landing.Add(point);flight.Add(Time.time);loose.Add(t);
            if(spear)SpearLanded=true;else Quiver--;
        }
        void StartReload(){
            if(HandArm.kind==ActionKind.Matchlock && !Primed && Loading<=0){Loading=.01f;Emit(Chirp.Build);}
        }
        void Wield(float dt,bool use,bool guard)
        {
            var g=HandArm;var kind=g.kind;
            bool isSpear=kind==ActionKind.StoneSpear;
            bool arrow=kind is ActionKind.Bow or ActionKind.Broadhead;
            bool gun=kind==ActionKind.Matchlock;
            bool ranged=g.Projectile;
            blade.sharedMesh=g.shape;
            bool empty=isSpear && SpearLanded || arrow && Quiver==0;
            weapon.gameObject.SetActive(!J.axe.Grip.Held && !(isSpear && SpearLanded));
            Mark=Closest(g.range*(OnTower && ranged?1.6f:1),ranged);
            BeginTiming(Mark);AimCharge(use,guard,dt);
            bool shield=kind==ActionKind.Shield;
            Blocking=guard && !use && strike<0 && !shieldBroken;
            if(shield && !shieldBroken && guard && strike<0)Blocking=true;
            Cross=MoveTowards(Cross,0,dt*5);
            if(gun && FarmInput.Pressed(Key.R))StartReload();
            if(!empty && (!gun || Primed) && (use || Charge>=1) && strike<0 && Time.time>=shotAt){
                heavy=Charge>=1 || CounterReady;CounterReady=false;
                if(heavy)Charges++;
                loaded=0;winding=false;thrusting=isSpear && Sighted && Vector3.Distance(Eye.position,Mark.Aim)<2.7f;
                shotAt=readyAt[SelectedArm]=Time.time+g.period;strike=0;delivered=false;
                if(!gun)Emit(Chirp.Attack,ranged?volley:whoosh);
            }
            float t=Max(0,strike);
            if(strike>=0){
                strike+=dt/Min(.84f,g.period);
                if(!delivered && strike>=(gun?.045f:ranged?.27f:.44f)){
                    delivered=true;
                    if(isSpear && !thrusting || arrow)Cast(g,Mark,isSpear);
                    if(kind==ActionKind.Keg)Detonate();
                    else if(kind==ActionKind.Torch){
                        foreach(var e in pack)if(Live(e) && e.Beast && Flat(e.transform.position-transform.position)<4.25f)Repel(e);
                    }else if(!gun || Ignite()){
                        if(Sighted)StrikeFoe(Mark,g,heavy,thrusting);
                        if(ranged && !thrusting){
                            var end=Sighted?Mark.Aim:Eye.position+Eye.forward*g.range;
                            if(!Sighted && Physics.Raycast(Eye.position,Eye.forward,out var block,g.range))end=block.point;
                            trail.SetPosition(0,Eye.TransformPoint(.12f,-.1f,.61f));trail.SetPosition(1,end);
                            trail.enabled=true;traceLife=.106f;muzzle.gameObject.SetActive(gun);
                        }
                    }
                }
                if(strike>=1)strike=-1;
            }
            traceLife-=dt;if(traceLife<=0){trail.enabled=false;muzzle.gameObject.SetActive(false);}
            float swing=Sin(PI*Clamp01(t));
            var p=new Vector3(.211f,-.193f,.438f)+J.Player.Sway*.72f;
            var angle=new Vector3(16,-18,-15);
            if(kind is ActionKind.Lance or ActionKind.BronzePike || isSpear){
                angle=new(72+9*swing,-14,0);p+=new Vector3(-.12f,.081f,.221f)*swing;
            }else if(kind==ActionKind.Torch || !ranged){
                p+=new Vector3(-.29f,.107f,.1f)*swing;angle+=new Vector3(56,-24,56)*swing;
            }else if(arrow){
                angle=new(-4,-8,26);p+=new Vector3(-.065f,.085f,.106f)*swing;
            }else{
                float kick=strike<0?0:Pow(1-Clamp01(t),4);
                float reload=gun?Clamp01(Loading/3.25f):Clamp01((shotAt-Time.time)/g.period);
                angle=new(-2-14*kick+33*Sin(PI*reload),-11,7-39*Sin(PI*reload));
                p+=new Vector3(-.048f,.031f,-.105f*kick);
            }
            if(Blocking){p=new(.117f,-.14f,.39f);angle=new(4,-18,shield?3:55);}
            if(winding)angle.x-=43*Charge;
            weapon.SetLocalPositionAndRotation(p,J.Player.Wrist*Quaternion.Euler(angle));
            string action=kind switch{
                ActionKind.StoneSpear=>SpearLanded?"돌창 근처 E 회수":"가까이 찌르기  ·  멀리 던지기",
                ActionKind.Torch=>"왼쪽으로 불 휘두르기",
                ActionKind.Bow or ActionKind.Broadhead=>"화살 "+Quiver+"  ·  E 회수",
                ActionKind.Shield=>"직전 오른쪽 받아치기  ·  왼쪽 밀기",
                ActionKind.Keg=>State.Dark?"왼쪽 기폭  ·  밭 주의":"왼쪽 묻기   거름 "+State.Compost+" / 1",
                ActionKind.Matchlock=>Primed?"왼쪽 발사":Loading<=0?"R 장전   ·   3 칼":Loading<1?"화약 넣기":Loading<2.36f?"탄환 다지기":"심지 붙이기",
                ActionKind.Bolt or ActionKind.Repeater=>Time.time<shotAt?"시위 당기는 중":"왼쪽 발사",
                _=>State.AgeIndex>=2?"왼쪽 공격  ·  C 모아치기":"왼쪽 공격  ·  오른쪽 방어"
            };
            Info=Blocking?"방어 중":winding?"모아치기 "+RoundToInt(Charge*100)+"%":ToolName+"   "+action+"    3 · 4 · 5 교체";
        }
        static bool Live(Raider r)=>r && r.gameObject.activeSelf && !r.Dead;
        void Repel(Raider r)
        {
            if(r.retreat)return;
            r.wind=0;r.retreat=true;r.stagger=.08f;Repelled++;Emit(Chirp.Block);
        }
        void StrikeFoe(Raider r,Gear g,bool charged,bool jab)
        {
            bool flank=r.Shielded && Vector3.Dot(r.transform.forward,(transform.position-r.transform.position).normalized)<.32f;
            int damage=DuelRules.Wound(g,r.role,charged,jab,r.open>0 || flank,State.Forge,State.Has(6));
            if(damage<=0){Notice("갑옷에 막혔어요. "+State.Craft.tactic,1.65f);return;}
            // A glancing hit on hide or plate cannot repeatedly cancel the attack wind-up.
            if(damage<=2 && r.hp>damage){
                r.hp-=damage;Cross=.42f;Emit(Chirp.Block);
                Notice("깊이 박히지 않아요. "+State.Craft.tactic,1.5f);
                return;
            }
            if(r.Shielded && charged){r.open=3;Breaks++;}
            Hurt(r,damage);
            if(charged || g.kind==ActionKind.Shield)r.stagger=1.44f;
            if(charged && State.Has(9))foreach(var other in pack)
                if(other!=r && Live(other) && Vector3.Distance(other.Aim,r.Aim)<2.4f)Hurt(other,damage/2);
            Feedback(false);
        }
    }
}
