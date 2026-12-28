using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace RaiseFarm.Forest
{
    public static class DuelRules
    {
        public static int Wound(Gear g,Incursion foe,bool charged,bool jab,bool open,int power,bool barb)
        {
            int p=power+(barb?7:0);
            if(g.kind==ActionKind.Torch || g.kind==ActionKind.Keg)return 0;
            if(foe.line==RaidRole.Bear && !open)return 1;
            if(foe.shield && !open && !charged && g.kind is not (ActionKind.Bolt or ActionKind.Matchlock))return 0;
            if(jab)p=p*2/3;
            if(g.kind==ActionKind.Axe && foe.line==RaidRole.Wolf)p*=2;
            if(g.kind==ActionKind.StoneSpear && foe.line==RaidRole.Hog && !jab)p*=2;
            if(foe.line==RaidRole.Archer && g.kind==ActionKind.Bow)p*=2;
            if(foe.line==RaidRole.Thief && g.kind==ActionKind.BronzePike)p*=2;
            if(foe.line==RaidRole.Pike && g.kind==ActionKind.Broadhead)p*=2;
            if(foe.line==RaidRole.Rider){
                if(g.kind==ActionKind.Lance)p*=3;
                else if(g.kind is ActionKind.BronzePike or ActionKind.Axe)return 2;
            }
            if(foe.line==RaidRole.Cavalry && g.kind is not (ActionKind.Bolt or ActionKind.Matchlock))return g.kind==ActionKind.Repeater?7:2;
            if(foe.line==RaidRole.Ram && g.kind==ActionKind.Repeater)p*=3;
            if(foe.line==RaidRole.Rush && g.kind==ActionKind.LongBlade)p*=3;
            return charged?Mathf.RoundToInt(p*2.6f):p;
        }
    }
    public sealed partial class FarmWatch
    {
        public int HerdScared,PitFalls,FieldHits,GateHits,Alerts;
        int spawnCursor;
        float elapsedNight;
        void StartInvasion(){
            warnedBand=-1;approachUntil=0;Leader=null;
            spawnCursor=0;elapsedNight=0;ResetArsenal(keepSlot:true);ResetSites();
            if(State.ForecastRaid)Notice("낯선 무기를 든 자가 밤에 찾아옵니다.");
        }
        void AfterInvasion(){ResetArsenal(keepSlot:true);LeaveTower();}
        Raider NewFoe(int n)
        {
            if(State.Round)return SpawnVisitor(n,State.Tonight.roster[n]);
            var role=State.Craft.Enemy(n,State.Day,State.LastRaid,State.ForecastRaid);
            int sector=(State.Day+n*3+RaidSeed)%4;
            if(role.line==RaidRole.Volley || role.line==RaidRole.Guard)sector=State.Day%4;
            return SpawnVisitor(n,new WaveMember(role,sector,0,0,RoundToInt(State.RaidPower*role.life),false,role.era>State.AgeIndex));
        }
        Raider SpawnVisitor(int n,WaveMember arrival)
        {
            var role=arrival.role;
            var r=Instantiate(data.invaders[(int)role.body]).GetComponent<Raider>();
            pack.Add(r);r.role=role;
            bool herald=arrival.scout;
            int sector=arrival.side;
            int cell=paths.Spawn(n+State.Day*5+RaidSeed,sector);
            r.Wake(arrival.hp,role.speed*(State.Event==RaidKind.Mist?(State.Round?data.rounds.fogPace:1.08f):1),cell,paths.Point(cell));
            // Form pairs in the same lane if the second position has room.
            if(n>0 && (role.line==RaidRole.Volley || role.line==RaidRole.Guard)){
                var leader=pack[pack.Count-2];
                if(Live(leader) && leader.role.line==role.line){
                    var candidate=leader.transform.position+leader.transform.right*1.26f;
                    int lane=paths.Closest(candidate);
                    if(Flat(candidate-paths.Point(lane))<.44f){
                        r.transform.position=paths.Point(lane);r.cell=lane;r.route.Clear();r.route.Push(lane);
                    }
                }
            }
            r.transform.rotation=Quaternion.LookRotation((depot.position-r.transform.position).normalized);
            if(role.line==RaidRole.Bear){
                r.body.GetComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Five/BearHide");
                r.head.GetComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Five/BearMuzzle");
                foreach(var t in r.head.GetComponentsInChildren<MeshRenderer>())if(t.transform!=r.head)t.enabled=false;
                r.transform.localScale=Vector3.one*1.18f;
            }
            if(!r.Beast && role.arm){
                var arm=r.body.Find("Strike");
                if(arm){
                    arm.GetComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Five/WrappedArm");
                    var prop=Detail(arm,role.arm,role.title,new(.036f,-.561f,.031f));
                    prop.localRotation=Quaternion.Euler(role.shoots?34:82,0,0);
                }
            }
            PrepareFoe(r);
            if(State.Round)MarkVisitor(r,arrival);
            r.flank=role.line==RaidRole.Wolf?(n%2==0?-1:1):0;
            r.bed=(n+RaidSeed)%J.Rules.Land;
            if(herald){
                State.PreviewSeen=true;Confronted++;
                Notice("다음 시대의 예고   ·   "+role.title+(State.Round?"    내일은 우두머리가 옵니다.":"    아침에 G로 발전하세요."),5);
            }else if(State.AgeIndex==1 && State.trap[sector]>0){
                Emit(Chirp.Warning);Alerts++;Notice(sides[sector]+" 경보 종   ·   "+role.title);
            }
            if(State.LastRaid){
                SiegePart=1+n/3;
                if(n%3==0)Notice("마지막 대습격   "+SiegePart+" / 3    "+role.title);
            }
            Spawned++;return r;
        }
        void Invasion(float dt)
        {
            if(Calm)return;
            elapsedNight+=dt;
            if(incoming.enabled && Time.time>incomingUntil)incoming.enabled=false;
            var a=State.Craft;
            if(State.Round)RoundArrival();
            else if(Spawned<State.Wave){
                bool scout=State.ForecastRaid && Spawned==State.Wave-1;
                float at=scout?21:State.LastRaid?1+9*(Spawned/3)+.86f*(Spawned%3):1+Spawned*Min(3.2f,16f/a.wave.Length);
                if(elapsedNight>=at)NewFoe(spawnCursor++);
            }
            foreach(var r in pack){
                if(!r.gameObject.activeSelf)continue;
                if(r.Dead){r.Animate(dt,false);continue;}
                if(State.Round)DirectVisitor(r,dt);
                if(Flee(r,dt)){Ride(r,dt,true);continue;}
                var pos=r.transform.position;var v=transform.position-pos;var home=depot.position-pos;
                float d=Flat(home),dist=Flat(v);
                int side=Bearing(-home);
                var role=r.role;
                bool walking=false;
                var face=home;
                // Follow the bend before starting a rush or the visitor's short preview.
                bool entering=raidEntrances?.Length==4 && d>10 && r.onField<=0;
                if(!entering)r.onField+=dt;
                if(r.stagger>0){r.Animate(dt,false);Ride(r,dt,false);continue;}
                if(Intercept(r,side,d,dt))continue;
                if(entering)walking=true;
                else if(State.Round && VisitField(r,ref face,dt))continue;
                else if(r.rushing){
                    if(r.wind>0){r.wind-=dt;if(r.wind<=0)ResolveSwing(r,side,dist);}
                    else if(d<(State.wall[side]>0?1.92f:1.22f)){if(r.delay<=0)Telegraph(r,false);}
                    else walking=true;
                }
                else if(role.line==RaidRole.Stranger){
                    if(d<3.8f || r.onField>4){r.retreat=true;continue;}
                }else if(r.wind>0){
                    face=r.aimingAtPlayer?v:home;r.wind-=dt;
                    if(r.wind<=0)ResolveSwing(r,side,dist);
                }else if(Behaviour(r,ref face,dt,d,dist)){
                    walking=r.stagger<=0;
                }else if(ApproachPlayer(r,dist) && ClearRay(r.Aim,Eye.position)){
                    face=v;if(r.delay<=0)Telegraph(r,true);
                }else if(d<(r.Ranged?role.reach:State.wall[side]>0?1.92f:1.22f)){
                    if(r.delay<=0)Telegraph(r,false);
                }else if(Flank(r,v,dt,ref face))walking=true;
                else walking=true;
                if((walking && face==home || role.line==RaidRole.Stranger && !r.retreat && !r.rushing) && r.wind<=0){
                    if(Flat(paths.Point(r.cell)-pos)<.085f){
                        if(r.route.Count==0 || r.route.Peek()!=r.cell)r.route.Push(r.cell);
                        r.cell=paths.Next(r.cell);
                    }
                    var goal=paths.Point(r.cell);face=goal-pos;
                    float pace=entering?Max(3.65f,r.pace):r.pace;
                    var step=Vector3.MoveTowards(pos,goal,dt*pace);step.y=0;
                    r.transform.position=step;walking=true;
                }
                r.Turn(face,dt);r.Animate(dt,walking);Ride(r,dt,walking);
            }
            UpdateEmplacements(dt);
        }
        bool ApproachPlayer(Raider r,float distance)=>distance<r.role.reach && r.role.line is not (RaidRole.Bear or RaidRole.Ram or RaidRole.Bomber) && (r.role.line!=RaidRole.Thief || distance<1);
        void Telegraph(Raider r,bool player){
            r.aimingAtPlayer=player;r.wind=r.role.wind;
            if(r.role.line==RaidRole.Volley){
                r.wind+=2.6f-Repeat(elapsedNight,2.6f);
                if(State.Dark){Notice("총병대 일제 사격 준비   ·   흙 둔덕 뒤로!",1.7f);Emit(Chirp.Warning);}
            }
            if(r.Ranged && player && r.role.line!=RaidRole.Volley)Notice(r.role.title+" 조준   ·   "+(State.AgeIndex>=3?"엄폐하거나 Ctrl로 피하세요":"방패로 막으세요"),1.2f);
        }
        void ResolveSwing(Raider r,int side,float dist)
        {
            var role=r.role;
            int power=RoundToInt(role.damage*State.RaidPower);
            r.delay=role.cool;
            if(r.Ranged){
                incoming.SetPosition(0,r.Aim);
                incoming.SetPosition(1,r.aimingAtPlayer?Eye.position-Vector3.up*.31f:depot.position+Vector3.up*.87f);
                incoming.enabled=true;incomingUntil=Time.time+.137f;Emit(Chirp.Attack,volley);
            }
            if(role.line is RaidRole.FireLance or RaidRole.Volley)Smoke(r.Aim,1);
            if(role.line==RaidRole.FireLance){
                foreach(var e in pack)if(Live(e) && e.mount && Flat(e.transform.position-r.transform.position)<9)Repel(e);
                Emit(Chirp.Hit,volley);
            }
            if(r.aimingAtPlayer){
                if(r.Ranged && Sheltered(r)){BlockedShots++;return;}
                if(dist<role.reach+.52f && ClearRay(r.Aim,Eye.position) && Time.time>=damageAt){
                    ReceiveBlow(r,power);damageAt=Time.time+.37f;
                }
            }else if(!r.rushing && role.line==RaidRole.Thief && State.wall[side]<=0 && State.Food>0)Plunder(r);
            else if(role.line==RaidRole.Volley && State.trap[side]>0){BlockedShots++;Emit(Chirp.Block);}
            else if(role.line==RaidRole.Bomber){
                Smoke(walls[side].transform.position+Vector3.up*.77f,2);
                HitHome(side,State.wall[side]>0?2*power:power/2,r);GateHits++;
            }
            else if(role.line==RaidRole.Ram && State.wall[side]>0){State.wall[side]=0;GateHits++;Emit(Chirp.Hit);}
            else{
                HitHome(side,power,r);
                if(State.Round && role.line==RaidRole.Bear)r.open=Max(r.open,role.cool);
                if(role.line==RaidRole.Rider){r.retreat=true;Notice("기마 약탈자가 달아납니다.");}
            }
        }
        bool Behaviour(Raider r,ref Vector3 face,float dt,float d,float dist)
        {
            var line=r.role.line;
            if(line is RaidRole.Hog or RaidRole.Hungry && !r.rushed){
                if(State.Round && line==RaidRole.Hog && r.runLeft<=0 && State.farm.rows[r.bed].Phase<Phase.Seeds){
                    int bed=ChooseField(r,false);
                    if(bed<0){
                        // Empty ground offers nothing to trample. Follow the normal lane
                        // into the store, checking pits and the fire ring before contact.
                        if(!r.bashed && dist<.8f){ReceiveBlow(r,r.role.damage);r.bashed=true;}
                        if(d>=1.44f){r.pace=data.rounds.chargePace;return true;}
                        HitHome(Bearing(r.transform.position-depot.position),r.role.damage,r);
                        r.rushed=true;r.delay=r.role.cool;
                        r.stagger=.67f;
                        return true;
                    }
                    r.bed=bed;
                }
                Vector3 delta=J.beds[r.bed].transform.position-r.transform.position;delta.y=0;
                if(r.runLeft<=0 && delta.magnitude>5 && !paths.Passable(r.transform.position,r.transform.position+delta.normalized*.42f))return false;
                if(r.runLeft<=0){r.rush=delta.normalized;r.runLeft=delta.magnitude+1.2f;}
                float speed=State.Round?data.rounds.chargePace:3.8f;
                face=r.rush;var next=r.transform.position+r.rush*(dt*speed);
                if(!paths.Passable(r.transform.position,next)){
                    r.cell=paths.Closest(r.transform.position);r.runLeft=0;
                    if(r.onField>5)r.rushed=true;
                    return false;
                }
                if(dist<.8f && !r.bashed){ReceiveBlow(r,r.role.damage);r.bashed=true;}
                if(delta.magnitude<.61f && !r.trampled){
                    DamagePlot(r.bed);r.trampled=true;
                }
                r.transform.position=next;r.runLeft-=dt*speed;
                if(r.runLeft<=0){r.cell=paths.Closest(next);r.rushed=true;r.stagger=.67f;}
                return true;
            }
            return ExtraBehaviour(r,ref face,dt,d,dist);
        }
        void DamagePlot(int n)
        {
            var f=State.farm.rows[n];
            if(f.Phase==Phase.Ground)return;
            f.Clear();RefreshCrop(n);FieldHits++;Emit(Chirp.Hit);
            Notice("밭 "+(n+1)+"칸의 작물이 상했어요.",1.2f);
        }
    }
}
