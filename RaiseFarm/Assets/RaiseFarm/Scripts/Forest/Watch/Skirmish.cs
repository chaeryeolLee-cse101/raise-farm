using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        public float Kick {get;private set;}
        public float Freeze {get;private set;}
        public int Evaded,Parries,Charges,Dodges,Recovered,Stolen,Escaped,Breaks,WeakHits;
        public int RaidSeed;
        public bool Invincible=>dodgeLeft>0;
        public bool AudioFeedback=>speaker && speaker.isPlaying;
        public string DefenceTip=>data.Five?State.Craft.tactic:State.AgeIndex switch {
            0=>"뒤를 노리는 맹수  ·  Ctrl로 피하거나 맞기 직전 오른쪽으로 받아치세요.",
            1=>"약탈자가 달아나기 전에 잡으면 낟알을 돌려받아요.",
            2 or 3 or 4=>"정면 방패  ·  C를 길게 눌러 깨거나 받아친 뒤 공격하세요.",
            _=>"기계의 약점은 몸체 위쪽이에요. 사격 직전 Ctrl로 피하세요."
        };
        public bool Charging=>winding;
        public float Charge=>Clamp01(loaded/.37f);
        public float DodgeReady=>Max(0,dodgeAgain-Time.time);
        float dodgeLeft,dodgeAgain,loaded,raised=-10;
        bool winding,heavy;
        Vector3 shift,shove;
        Vector3 kickApplied;
        int visualAge=-1;
        public int Resolved {get;private set;}
        public double EliminationSeconds {get;private set;}
        public int TimedKills {get;private set;}
        public int WallsPlaced,SnaresPlaced;
        public bool BuildAt(int side,bool trap)
        {
            if(side<0||side>3||State.Dark)return false;
            var list=trap?State.trap:State.wall;
            if(list[side]>0 || !State.Spend(State.BuildCost(trap)))return false;
            list[side]=trap?(State.Has(13)?2:1):WallLife;
            if(data.Five && !trap)State.bolts[side]=0;
            if(!trap && State.Has(14) && list[(side+2)%4]==0)list[(side+2)%4]=WallLife;
            if(trap)SnaresPlaced++;else WallsPlaced++;
            Emit(Chirp.Build);ShowDefences();return true;
        }
        void Place(bool trap)
        {
            if(data.Five && State.AgeIndex==3 && !trap && State.wall[Side]>0){
                Notice(LoadTower(Side)?"망루 화살   "+State.bolts[Side]+" / 4":State.bolts[Side]>=4?"화살이 가득 찼어요.":"낟알 한 알이 필요해요.");return;
            }
            var what=data.Five?State.Craft.sites[trap?1:0]:trap?"덫":"울타리";
            Notice(BuildAt(Side,trap)?SideName+"에 "+what+" 설치":
                (trap?State.trap:State.wall)[Side]>0?SideName+"에 이미 "+what+"이 있어요.":"낟알이 부족해요.");
        }
        void FitDefences()
        {
            int age=State.AgeIndex;
            if(visualAge==age)return;
            var material=depot.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            void Fit(GameObject part,string kind)
            {
                var mesh=data.Five?State.Craft.structures[kind=="Palisade"?0:1]:Resources.Load<Mesh>("Epoch/"+kind+age);
                if(!mesh)return;
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
            foreach(var o in walls)Fit(o,"Palisade");
            foreach(var o in stakes)Fit(o,"Snare");
            visualAge=age;
        }
        public bool Dodge(Vector3 direction)
        {
            if(!State.Dark || Time.time<dodgeAgain || J.Player.Guided)return false;
            shift=direction.normalized;
            dodgeLeft=.32f;dodgeAgain=Time.time+1.65f;CounterReady=State.Has(7);Dodges++;
            Emit(Chirp.Dodge,whoosh);
            return true;
        }
        void Motion(float dt,Keyboard keys,bool active)
        {
            if(active && State.Dark && FarmInput.Pressed(Key.LeftCtrl)){
                var local=new Vector3((FarmInput.Held(Key.D)?1:0)-(FarmInput.Held(Key.A)?1:0),0,
                    (FarmInput.Held(Key.W)?1:0)-(FarmInput.Held(Key.S)?1:0));
                var stick=FarmInput.Walk;local+=new Vector3(stick.x,0,stick.y);
                Dodge(transform.TransformDirection(local==Vector3.zero?Vector3.right:local));
            }
            var displacement=shove*dt;
            shove=Vector3.MoveTowards(shove,Vector3.zero,dt*21);
            if(dodgeLeft>0){
                displacement+=shift*Min(dt,dodgeLeft)*4.75f;
                dodgeLeft=Max(0,dodgeLeft-dt);
            }
            if(displacement.sqrMagnitude>.000001f)J.Player.Body.Move(displacement);
            Freeze=Max(0,Freeze-dt);
            Kick=MoveTowards(Kick,0,dt*5.25f);
        }
        void LateUpdate()
        {
            if(!J || !J.Player || !J.Player.Eye)return;
            NotifyAchievements();
            UpdateContact();
            var eye=Eye;
            if(eye.localPosition==kickApplied && lastKick!=Vector3.zero)eye.localPosition-=lastKick;
            lastKick=Vector3.zero;
            if(Kick>0 && Options.shake && !J.Player.Guided){
                lastKick=new Vector3(Sin(Time.time*87)*.021f,Cos(Time.time*117)*.035f,-.025f)*Kick;
                eye.localPosition+=lastKick;
            }
            kickApplied=eye.localPosition;
        }
        Vector3 lastKick;
        void Feedback(bool received)
        {
            Freeze=received?.071f:.055f;
            Kick=Options.shake?(received?1:.56f):0;
            speaker.PlayOneShot(hit,received?.72f:.65f);
        }
        internal void ReceiveBlow(Raider r,int damage)
        {
            if(Invincible){Evaded++;return;}
            bool front=Vector3.Dot(transform.forward,(r.transform.position-transform.position).normalized)>.32f;
            if(Blocking && front && Time.time-raised<.2f && (!data.Five || HasShield)){
                r.stagger=1.34f;r.open=2;r.wind=0;r.warning.SetActive(false);
                if(State.Has(8))Hurt(r,Max(1,State.Damage/2));
                if(data.Five)WearShield();
                Parries++;Emit(Chirp.Parry);Cross=1;Feedback(false);Notice("받아치기  ·  지금 공격하세요",1.1f);
                return;
            }
            bool covered=Blocking && front;
            if(data.Five && covered && (r.Ranged && !HasShield || r.role?.line==RaidRole.BoltScout))covered=false;
            if(data.Five && covered)WearShield();
            Emit(covered?Chirp.Block:Chirp.Hit);
            State.TakeHit(covered?2:damage,false);
            shove=Vector3.ProjectOnPlane(transform.position-r.transform.position,Vector3.up).normalized*(covered?.89f:3.26f);
            HitFlash=covered?.22f:1;Feedback(true);
        }
        internal void HitHome(int side,int damage,Raider attacker=null)
        {
            if(State.wall[side]>0){
                State.wall[side]=Max(0,State.wall[side]-damage);
                if(attacker && State.Has(17))Hurt(attacker,State.Damage);
            }
            else {State.TakeHit(damage,true);CheckDepot();}
            speaker.PlayOneShot(hit,.37f);
        }
        internal void Snare(Raider r,int side)
        {
            State.trap[side]--;
            Hurt(r,State.Damage*2);r.stagger=1.05f;
        }
        internal void Plunder(Raider r)
        {
            r.carry=Min(6,State.Food);
            if(data.Five)r.loot=new int[data.crops.Length];
            if(!State.Spend(r.carry,r.loot))return;
            Stolen+=r.carry;r.retreat=true;r.wind=0;
            Notice("약탈자가 낟알 "+r.carry+"개를 훔쳤어요. 도망치기 전에 잡으세요.");
        }
        bool Flee(Raider r,float dt)
        {
            if(!r.retreat)return false;
            if(r.stagger>0){r.Animate(dt,false);return true;}
            if(r.route.Count==0){
                r.gameObject.SetActive(false);Escaped++;Resolved++;State.Route();return true;
            }
            var t=r.transform;var v=paths.Point(r.route.Peek());v.y=0;
            var to=v-t.position;
            t.position=Vector3.MoveTowards(t.position,v,dt*r.pace*1.37f);
            if(to.sqrMagnitude<.014f)r.route.Pop();
            else r.Turn(to,dt);
            r.Animate(dt,true);return true;
        }
        bool Flank(Raider r,Vector3 player,float dt,ref Vector3 face)
        {
            if(!r.Beast || r.flank==0 || Flat(player)>5.8f)return false;
            Vector3 goal=transform.position+transform.right*r.flank*1.71f-transform.forward*1.22f;
            goal.y=0;
            var p=r.transform.position;var v=goal-p;
            if(v.sqrMagnitude<.08f || r.flankTime>3.6f || !paths.Passable(p,goal)){
                r.flank=0;r.cell=paths.Closest(p);return false;
            }
            r.flankTime+=dt;
            r.transform.position=Vector3.MoveTowards(p,goal,dt*r.pace*1.22f);
            face=v;return true;
        }
        internal void Impact(Raider r,int amount,bool strong)
        {
            bool shield=r.Shielded && Vector3.Dot(r.transform.forward,(transform.position-r.transform.position).normalized)>.04f;
            if(shield && !strong){
                speaker.PlayOneShot(hit,.27f);
                Notice("정면 방패  ·  C 길게 모아치기 또는 맞기 직전 오른쪽",1.7f);
                return;
            }
            if(shield){r.open=2.35f;Breaks++;}
            if(strong)amount=RoundToInt(amount*2.75f);
            if(r.Machine && Vector3.Distance(Vector3.Project(r.Weak-Eye.position,Eye.forward),r.Weak-Eye.position)<.225f){
                amount=RoundToInt(amount*2.35f);WeakHits++;
            }
            var push=Vector3.ProjectOnPlane(r.transform.position-transform.position,Vector3.up).normalized*(strong?.51f:.19f);
            if(paths.Passable(r.transform.position,r.transform.position+push)){
                r.transform.position+=push;
                if(!r.retreat)r.cell=paths.Closest(r.transform.position);
            }
            Hurt(r,amount);
            if(strong)r.stagger=Max(r.stagger,.81f);
            if(strong && State.Has(9))foreach(var e in pack){
                if(e!=r && e.gameObject.activeSelf && !e.Dead && Vector3.Distance(e.Aim,r.Aim)<2.2f)
                    Hurt(e,Max(1,amount/2));
            }
            Feedback(false);
        }
        void AimCharge(bool use,bool guard,float dt)
        {
            bool want=(!data.Five || CanWind) && FarmPilot.Keys!=null && FarmInput.Held(Key.C) && J.Player.Active && !guard && !use;
            if(guard && !Blocking && strike<0)raised=Time.time;
            if(!want || strike>=0){winding=false;loaded=0;}
            if(want && strike<0 && Time.time>=shotAt){
                winding=true;loaded+=dt;
            }
        }
        void BeginTiming(Raider r)
        {
            if(r!=null && r.engaged<0)r.engaged=Time.time;
        }
        void KillRecord(Raider r)
        {
            if(r.engaged>=0){EliminationSeconds+=Time.time-r.engaged;TimedKills++;}
            if(r.carry>0){
                if(r.loot==null)State.Credit(0,r.carry);
                else for(int i=0;i<r.loot.Length;i++)State.Credit(i,r.loot[i]);
                Recovered+=r.carry;Notice("훔쳐 간 낟알을 되찾았어요.");r.carry=0;r.loot=null;
            }
            Resolved++;
        }
    }
}
