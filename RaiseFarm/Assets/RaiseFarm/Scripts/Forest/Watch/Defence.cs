using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly WatchPath paths=new();
        [Tooltip("Optional concealed entrances, clockwise from north. Empty keeps the woodland approach.")]
        public Transform[] raidEntrances;
        readonly List<Raider> pack=new();
        public IReadOnlyList<Raider> Enemies=>pack;
        public int Spawned {get;private set;}
        public int Routes=>paths.Count;
        public bool Blocking {get;private set;}
        public Raider Mark {get;private set;}
        public bool Sighted=>Mark!=null && !Mark.Dead;
        public bool Cleared=>Spawned==State.Wave && Resolved==Spawned;
        public float Cross {get;private set;}
        float spawnAt,shotAt,strike=-1,damageAt;
        bool delivered;
        AudioSource speaker;
        AudioClip whoosh,hit,danger,volley;
        LineRenderer trail,incoming;
        float incomingUntil;
        Transform muzzle;
        float traceLife;
        public int EnRoute=>(State.Round?Max(State.Wave,Spawned):State.Wave)-(data.Five?Resolved:State.Kills);
        void InitDefence()
        {
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            LoadCombatSounds();
            var ray=new GameObject("Short lived projectile trail");
            trail=ray.AddComponent<LineRenderer>();
            trail.positionCount=2;trail.startWidth=.013f;trail.endWidth=.004f;
            trail.sharedMaterial=data.tracer;trail.enabled=false;
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            incoming=new GameObject("Incoming shot").AddComponent<LineRenderer>();
            incoming.positionCount=2;incoming.startWidth=.024f;incoming.endWidth=.008f;
            incoming.sharedMaterial=data.tracer;incoming.enabled=false;
            incoming.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            muzzle=weapon.Find("Muzzle");
        }
        static AudioClip Noise(string title,float length,float tone,float hiss,float bend)
        {
            const int rate=24000;
            var rng=new System.Random(79);
            var samples=new float[(int)(rate*length)];float phase=0,n=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)samples.Length;
                phase+=2*PI*tone*(1+t*bend)/rate;
                n=Lerp(n,(float)rng.NextDouble()*2-1,.31f);
                float envelope=Min(1,i/(hiss<.1f?2400f:110f))*Pow(1-t,hiss<.1f?1:3);
                samples[i]=envelope*(n*hiss+.24f*Sin(phase)+.1f*Sin(phase*2.012f)+.079f*Sin(3*phase));
            }
            var clip=AudioClip.Create(title,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void DisposeDefence()
        {
            if(contactDraw)Destroy(contactDraw.gameObject);
            if(contactMat)Destroy(contactMat);
            if(contactMesh)Destroy(contactMesh);
            if(incoming)Destroy(incoming.gameObject);if(trail)Destroy(trail.gameObject);
            if(whoosh)Destroy(whoosh);if(hit)Destroy(hit);if(danger)Destroy(danger);if(volley)Destroy(volley);
        }
        void BeginRaid()
        {
            SiegePart=SiegeKinds=siegeMask=0;
            Spawned=Resolved=TimedKills=0;EliminationSeconds=0;spawnAt=1.2f;damageAt=0;
            if(data.Five)StartInvasion();
            if(Calm)return;
            paths.Map(depot,J.Player.Body,raidEntrances);
            Emit(Chirp.Night,danger);
        }
        void EndRaid()
        {
            if(data.Five){
                AfterInvasion();
                foreach(var old in pack)if(old)Destroy(old.gameObject);
                pack.Clear();
            }
            foreach(var r in pack)if(r)r.gameObject.SetActive(false);
            incoming.enabled=false;dodgeLeft=dodgeAgain=0;CounterReady=false;
            winding=heavy=false;loaded=0;shove=Vector3.zero;
            Mark=null;Blocking=false;strike=-1;trail.enabled=false;muzzle.gameObject.SetActive(false);weapon.gameObject.SetActive(false);
        }
        internal Raider Spawn()
        {
            int n=Spawned++;
            bool heavy=n==State.Wave-1 || n%4==2;
            var age=State.Age;
            var kind=State.LastRaid?LastWave(n):heavy?age.lieutenant:age.raider;
            Raider mob=null;
            foreach(var r in pack)if(r.kind==kind && !r.gameObject.activeSelf){mob=r;break;}
            if(!mob)
            {
                mob=Instantiate(data.invaders[(int)kind]).GetComponent<Raider>();
                pack.Add(mob);
            }
            int cell=paths.Spawn(n+State.Day*5+RaidSeed,(State.Day+n*3+RaidSeed)%4);
            mob.Wake(RoundToInt(State.RaidPower*age.life*(heavy?1.29f:1)),
                age.speed*(heavy?.86f:1)*(State.Event==RaidKind.Mist?1.1f:1),
                cell,paths.Point(cell));
            mob.transform.rotation=Quaternion.LookRotation((depot.position-mob.transform.position).normalized.sqrMagnitude>.1f?
                (depot.position-mob.transform.position).normalized:Vector3.forward);
            return mob;
        }
        static float Flat(Vector3 v)=>Sqrt(v.x*v.x+v.z*v.z);
        bool ClearRay(Vector3 origin,Vector3 dest)
        {
            var delta=dest-origin;
            return !Physics.Raycast(origin,delta.normalized,Max(.01f,delta.magnitude-.16f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        void Raid(float dt)
        {
            if(data.Five){Invasion(dt);return;}
            if(Calm)return;
            if(incoming.enabled && Time.time>incomingUntil)incoming.enabled=false;
            spawnAt-=dt;
            if(Spawned<State.Wave && spawnAt<=0)
            {
                Spawn();
                spawnAt=Min(6.1f,(data.nightSeconds-10)/Max(1,State.Wave-1));
            }
            foreach(var r in pack)
            {
                if(!r.gameObject.activeSelf)continue;
                if(r.Dead){r.Animate(dt,false);continue;}
                if(Flee(r,dt))continue;
                Vector3 pos=r.transform.position;
                var home=depot.position-pos;
                var player=transform.position-pos;
                float d=Flat(home),dist=Flat(player);
                int side=Bearing(-home);
                bool barricade=State.wall[side]>0;
                bool shot=r.Ranged;
                if(d<2.06f && State.trap[side]>0 && r.stagger<=0){
                    Snare(r,side);
                    if(r.Dead)continue;
                }
                bool attackPlayer=dist<(shot?4.9f:1.52f) && ClearRay(r.Aim,Eye.position);
                bool attackStore=d<(barricade?1.88f:1.16f) || (shot && d<4.8f && ClearRay(r.Aim,depot.position+Vector3.up));
                bool moving=false;
                Vector3 face=home;
                if(r.stagger<=0)
                {
                    if(r.wind>0)
                    {
                        r.wind-=dt;face=r.aimingAtPlayer?player:home;
                        if(r.wind<=0)
                        {
                            int power=RoundToInt((9+State.AgeIndex*2)*State.RaidPower);
                            if(shot){
                                incoming.SetPosition(0,r.Aim);
                                incoming.SetPosition(1,r.aimingAtPlayer?Eye.position-Vector3.up*.31f:depot.position+Vector3.up*.87f);
                                incoming.enabled=true;incomingUntil=Time.time+.137f;
                                speaker.PlayOneShot(volley,.38f);
                            }
                            if(r.aimingAtPlayer)
                            {
                                if(dist<(shot?6.2f:1.97f) && Time.time>=damageAt && ClearRay(r.Aim,Eye.position))
                                {
                                    ReceiveBlow(r,power+3);damageAt=Time.time+.48f;
                                }
                            }
                            else if(r.kind==RaiderKind.Scout && !barricade && State.Food>0)Plunder(r);
                            else HitHome(side,power,r);
                            r.delay=shot?2.63f:1.65f;
                        }
                    }
                    else if(!attackPlayer && !attackStore && Flank(r,player,dt,ref face))moving=true;
                    else if(attackPlayer || attackStore)
                    {
                        face=attackPlayer?player:home;
                        if(r.delay<=0){r.aimingAtPlayer=attackPlayer;r.wind=.62f;}
                    }
                    else
                    {
                        if(Flat(paths.Point(r.cell)-pos)<.08f){
                            if(r.kind==RaiderKind.Scout && r.route.Peek()!=r.cell)r.route.Push(r.cell);
                            r.cell=paths.Next(r.cell);
                        }
                        var to=paths.Point(r.cell);
                        face=to-pos;
                        var travel=Vector3.MoveTowards(pos,to,dt*r.pace);
                        travel.y=0;r.transform.position=travel;moving=true;
                    }
                }
                face.y=0;
                r.Turn(face,dt);
                r.Animate(dt,moving);
            }
        }
        void Hurt(Raider enemy,int amount)
        {
            if(enemy.Dead)return;
            enemy.hp=Max(0,enemy.hp-amount);
            enemy.hit=1;
            // A moving charge or a heavy wind-up keeps its momentum. Explicit parries,
            // shields, traps and knockback still work independently of this brief flinch.
            bool steady=State.Round && !enemy.Dead && enemy.role!=null &&
                (enemy.leader || enemy.role.line==RaidRole.Bear || enemy.role.line==RaidRole.Hog && !enemy.rushed);
            if(!steady){
                enemy.wind=0;enemy.delay=.27f;enemy.stagger=.19f;
                enemy.warning.SetActive(false);
            }
            speaker.PlayOneShot(hit,.75f);Cross=1;
            if(enemy.Dead){State.Defeat();Emit(Chirp.Defeat);KillRecord(enemy);}
        }
        Raider Closest(float reach,bool ranged)
        {
            Raider best=null;
            float bestScore=999;
            foreach(var r in pack)
            {
                if(!r.gameObject.activeSelf || r.Dead)continue;
                var v=r.Aim-Eye.position;float z=Vector3.Dot(v,Eye.forward);
                if(z<.12f || v.magnitude>reach)continue;
                float off=(v-Eye.forward*z).magnitude;
                float tolerance=ranged?.47f+.033f*z:.74f+.24f*z;
                if(off>tolerance || !ClearRay(Eye.position,r.Aim))continue;
                float score=off+.068f*z;
                if(score<bestScore){bestScore=score;best=r;}
            }
            return best;
        }
        public void CombatPose(float dt,bool use,bool guard)
        {
            if(data.Five){Wield(dt,use,guard);return;}
            var age=State.Age;
            bool ranged=age.style>=WeaponKind.Crossbow;
            bool gun=age.style>=WeaponKind.Rifle;
            bool spear=age.style==WeaponKind.Spear;
            weapon.gameObject.SetActive(!J.axe.Grip.Held);
            Mark=Closest(age.reach,ranged);
            BeginTiming(Mark);
            AimCharge(use,guard,dt);
            Blocking=guard && !use && strike<0;
            Cross=MoveTowards(Cross,0,dt*5);
            if((use || Charge>=1) && Time.time>=shotAt && strike<0)
            {
                heavy=Charge>=1 || CounterReady;CounterReady=false;
                if(heavy)Charges++;
                loaded=0;winding=false;
                shotAt=Time.time+age.interval+(heavy?.17f:0);
                strike=0;delivered=false;
                Emit(Chirp.Attack,gun?volley:whoosh);
            }
            float t=Max(0,strike);
            float pull=SmoothStep(0,1,t/.3f)*(1-SmoothStep(0,1,(t-.3f)/.19f));
            float thrust=SmoothStep(0,1,(t-.27f)/.21f)*(1-SmoothStep(0,1,(t-.56f)/.44f));
            if(strike>=0)
            {
                strike+=dt/age.interval;
                if(!delivered && strike>=(gun?.04f:.48f))
                {
                    delivered=true;
                    if(Sighted)Impact(Mark,State.Damage,heavy);
                    if(ranged)
                    {
                        var end=Eye.position+Eye.forward*age.reach;
                        if(Mark)end=Mark.Aim;
                        else if(Physics.Raycast(Eye.position,Eye.forward,out var wall,age.reach))end=wall.point;
                        trail.SetPosition(0,Eye.TransformPoint(.12f,-.11f,.71f));trail.SetPosition(1,end);
                        trail.enabled=true;traceLife=.079f;
                        muzzle.gameObject.SetActive(gun);
                    }
                }
                if(strike>=1)strike=-1;
            }
            traceLife-=dt;
            if(traceLife<=0){trail.enabled=false;muzzle.gameObject.SetActive(false);}
            float recoil=gun?Pow(1-Clamp01(t),3)*(strike>=0?1:0):0;
            var p=new Vector3(.224f,-.211f,.426f)+J.Player.Sway*.79f;
            var turn=Quaternion.Euler(4,-17,-13);
            if(spear)
            {
                p+=new Vector3(-.124f*thrust,.092f*thrust,.22f*thrust-.09f*pull);
                turn=Quaternion.Euler(64+11*thrust,-15+7*thrust,-9);
            }
            else if(ranged)
            {
                p+=new Vector3(-.037f,-.035f,.078f-.045f*recoil-.041f*pull);
                turn=Quaternion.Euler(-3-9*recoil,-9+3*thrust,2);
            }
            else
            {
                p+=new Vector3(.077f*pull-.17f*thrust,.13f*pull+.04f*thrust,.122f*thrust);
                turn=Quaternion.Euler(-31*pull+55*thrust,-16-30*thrust,-28*pull+36*thrust);
            }
            if(Blocking)
            {
                p=ranged?new Vector3(.088f,-.16f,.42f):new Vector3(.255f,-.16f,.37f);
                turn=ranged?Quaternion.Euler(-1,-7,0):Quaternion.Euler(12,-16,59);
            }
            if(winding){p+=new Vector3(.04f,.065f,-.145f)*Charge;turn*=Quaternion.Euler(-25*Charge,0,13*Charge);}
            weapon.SetLocalPositionAndRotation(p,J.Player.Wrist*turn);
            Info=Blocking?"정면 방어 중":winding?"모아치기   "+RoundToInt(Charge*100)+"%":
                Sighted && Mark.Machine?"약점  ·  몸체 위쪽 조준     Ctrl  피하기":"왼쪽  공격    오른쪽  방어    C 길게  모아치기    "+(DodgeReady>0?"회피 "+DodgeReady.ToString("0.0")+"초":"Ctrl  피하기");
        }
    }
}
