using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        readonly WatchPath paths=new();
        readonly List<Raider> pack=new();
        public IReadOnlyList<Raider> Enemies=>pack;
        public int Spawned {get;private set;}
        public int Routes=>paths.Count;
        public bool Blocking {get;private set;}
        public Raider Mark {get;private set;}
        public bool Sighted=>Mark!=null && !Mark.Dead;
        public bool Cleared=>Spawned==State.Wave && State.Kills==Spawned;
        public float Cross {get;private set;}
        float spawnAt,shotAt,strike=-1,damageAt;
        bool delivered;
        AudioSource speaker;
        AudioClip whoosh,hit,danger,volley;
        LineRenderer trail;
        Transform muzzle;
        float traceLife;
        public int EnRoute=>State.Wave-State.Kills;
        void InitDefence()
        {
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            whoosh=Noise("Spear",.31f,102,.53f,-.24f);
            hit=Noise("Impact",.19f,176,.41f,-.67f);
            danger=Noise("Distant horn",1.6f,101,.026f,.07f);
            volley=Noise("Crack",.29f,82,.7f,-.64f);
            var ray=new GameObject("Short lived projectile trail");
            trail=ray.AddComponent<LineRenderer>();
            trail.positionCount=2;trail.startWidth=.013f;trail.endWidth=.004f;
            trail.sharedMaterial=data.tracer;trail.enabled=false;
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
            if(whoosh)Destroy(whoosh);if(hit)Destroy(hit);if(danger)Destroy(danger);if(volley)Destroy(volley);
        }
        void BeginRaid()
        {
            Spawned=0;spawnAt=1.2f;damageAt=0;
            if(Calm)return;
            paths.Map(depot,J.Player.Body);
            speaker.PlayOneShot(danger,.93f);
        }
        void EndRaid()
        {
            foreach(var r in pack)if(r)r.gameObject.SetActive(false);
            Mark=null;Blocking=false;strike=-1;trail.enabled=false;muzzle.gameObject.SetActive(false);weapon.gameObject.SetActive(false);
        }
        void Spawn()
        {
            int n=Spawned++;
            bool heavy=n==State.Wave-1 || n%4==2;
            var age=State.Age;
            var kind=heavy?age.lieutenant:age.raider;
            Raider mob=null;
            foreach(var r in pack)if(r.kind==kind && !r.gameObject.activeSelf){mob=r;break;}
            if(!mob)
            {
                mob=Instantiate(data.invaders[(int)kind]).GetComponent<Raider>();
                pack.Add(mob);
            }
            int cell=paths.Spawn(n+State.Day*5,(State.Day+n*3)%4);
            mob.Wake(RoundToInt(age.life*(heavy?1.29f:1)),
                age.speed*(heavy?.86f:1)*(State.Event==RaidKind.Mist?1.1f:1),
                cell,paths.Point(cell));
            mob.transform.rotation=Quaternion.LookRotation((depot.position-mob.transform.position).normalized.sqrMagnitude>.1f?
                (depot.position-mob.transform.position).normalized:Vector3.forward);
        }
        static float Flat(Vector3 v)=>Sqrt(v.x*v.x+v.z*v.z);
        bool ClearRay(Vector3 origin,Vector3 dest)
        {
            var delta=dest-origin;
            return !Physics.Raycast(origin,delta.normalized,Max(.01f,delta.magnitude-.16f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        void Raid(float dt)
        {
            if(Calm)return;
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
                Vector3 pos=r.transform.position;
                var home=depot.position-pos;
                var player=transform.position-pos;
                float d=Flat(home),dist=Flat(player);
                int side=Bearing(-home);
                bool barricade=State.wall[side]>0;
                bool shot=r.Flying || r.kind==RaiderKind.Gunner;
                if(d<2.06f && State.trap[side]>0 && r.stagger<=0){
                    State.trap[side]--;
                    Hurt(r,State.Damage*2);r.stagger=1.05f;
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
                            int power=9+State.AgeIndex*2;
                            if(r.aimingAtPlayer)
                            {
                                if(dist<(shot?6.2f:1.97f) && Time.time>=damageAt && ClearRay(r.Aim,Eye.position))
                                {
                                    bool parry=Blocking && Vector3.Dot(transform.forward,-player.normalized)>.35f;
                                    State.TakeHit(parry?2:power+3,false);HitFlash=parry?.25f:1;damageAt=Time.time+.48f;
                                    speaker.PlayOneShot(hit,.66f);
                                }
                            }
                            else if(barricade)State.wall[side]=Max(0,State.wall[side]-power);
                            else {State.TakeHit(power,true);speaker.PlayOneShot(hit,.36f);}
                            r.delay=shot?2.63f:1.65f;
                        }
                    }
                    else if(attackPlayer || attackStore)
                    {
                        face=attackPlayer?player:home;
                        if(r.delay<=0){r.aimingAtPlayer=attackPlayer;r.wind=.62f;}
                    }
                    else
                    {
                        if(Flat(paths.Point(r.cell)-pos)<.08f)r.cell=paths.Next(r.cell);
                        var to=paths.Point(r.cell);
                        face=to-pos;
                        var travel=Vector3.MoveTowards(pos,to,dt*r.pace);
                        travel.y=0;r.transform.position=travel;moving=true;
                    }
                }
                face.y=0;
                if(face.sqrMagnitude>.0001f)r.transform.rotation=Quaternion.Slerp(r.transform.rotation,
                    Quaternion.LookRotation(face),1-Exp(-dt*12));
                r.Animate(dt,moving);
            }
        }
        void Hurt(Raider enemy,int amount)
        {
            if(enemy.Dead)return;
            enemy.hp=Max(0,enemy.hp-amount);
            enemy.hit=1;enemy.wind=0;enemy.delay=.27f;enemy.stagger=.19f;
            enemy.warning.SetActive(false);
            speaker.PlayOneShot(hit,.75f);Cross=1;
            if(enemy.Dead)State.Defeat();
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
            var age=State.Age;
            bool ranged=age.style>=WeaponKind.Crossbow;
            bool gun=age.style>=WeaponKind.Rifle;
            bool spear=age.style==WeaponKind.Spear;
            weapon.gameObject.SetActive(!J.axe.Grip.Held);
            Mark=Closest(age.reach,ranged);
            Blocking=guard && !use && strike<0;
            Cross=MoveTowards(Cross,0,dt*5);
            if(use && Time.time>=shotAt && strike<0)
            {
                shotAt=Time.time+age.interval;
                strike=0;delivered=false;
                speaker.PlayOneShot(gun?volley:whoosh,.66f);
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
                    if(Sighted)Hurt(Mark,State.Damage);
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
            weapon.SetLocalPositionAndRotation(p,J.Player.Wrist*turn);
            Info=Blocking?"정면 방어 중":"왼쪽 길게  "+age.weapon+" 공격     오른쪽  방어";
        }
    }
}
