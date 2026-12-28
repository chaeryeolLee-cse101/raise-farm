using UnityEngine;
using static UnityEngine.Mathf;

namespace RaiseFarm.Forest
{
    public sealed partial class FarmWatch
    {
        static readonly int RaidDye=Shader.PropertyToID("_RaidDye");
        int warnedBand;
        float approachUntil;
        string approaches;
        public int MaxVisitors {get;private set;}
        public int Fires {get;private set;}
        public int Rescues {get;private set;}
        public int LiveVisitors=>Spawned-Resolved;
        public bool Rush=>State.Round && State.Dark && State.Due;
        public string NextAttack=>!State.Dark?"":Rush?"남은 적이 모두 저장고로 돌진해요!":
            elapsedNight<approachUntil?approaches+"    "+CeilToInt(approachUntil-elapsedNight)+"초":"";
        public float TorchReach=>State.Goods.SpecialRadius(State.Goods.Selected)*
            (State.Round && State.Dark && State.Tonight.special==SpecialNight.Rain?data.rounds.rainTorch:1);
        public string LeaderName=>data.rounds.leaders[State.AgeIndex];
        public Raider Leader {get;private set;}
        // One dynamic strip for all enemies. The path is at y=0. These short
        // patches depth-test against scenery and do not darken the upper body.
        Mesh contactMesh;
        MeshRenderer contactDraw;
        Material contactMat;
        readonly System.Collections.Generic.List<Vector3> contactPoints=new(240),contactUV=new(240);
        readonly System.Collections.Generic.List<int> contactIndices=new(360);

        void ContactPatch(Vector3 p,Vector3 forward,float width,float length,float opacity)
        {
            p.y=.004f;
            Vector3 across=new Vector3(forward.z,0,-forward.x)*width;
            Vector3 along=forward*length;
            int i=contactPoints.Count;
            contactPoints.Add(p-across-along);contactPoints.Add(p-across+along);
            contactPoints.Add(p+across+along);contactPoints.Add(p+across-along);
            contactUV.Add(new(-1,-1,opacity));contactUV.Add(new(-1,1,opacity));
            contactUV.Add(new(1,1,opacity));contactUV.Add(new(1,-1,opacity));
            contactIndices.Add(i);contactIndices.Add(i+1);contactIndices.Add(i+2);
            contactIndices.Add(i);contactIndices.Add(i+2);contactIndices.Add(i+3);
        }

        void UpdateContact()
        {
            if(State==null || !State.Round || !State.Dark || pack.Count==0){
                if(contactDraw)contactDraw.enabled=false;
                return;
            }
            if(!contactMesh){
                var go=new GameObject("Foot contact",typeof(MeshFilter),typeof(MeshRenderer));
                contactMesh=new Mesh{name="Ground contact"};contactMesh.MarkDynamic();
                go.GetComponent<MeshFilter>().sharedMesh=contactMesh;
                contactDraw=go.GetComponent<MeshRenderer>();
                contactDraw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                contactDraw.receiveShadows=false;
                contactMat=new Material(Resources.Load<Shader>("Five/FootContact"));
                contactDraw.sharedMaterial=contactMat;
            }
            contactPoints.Clear();contactUV.Clear();contactIndices.Clear();
            foreach(var r in pack){
                if(!r || !r.gameObject.activeInHierarchy || r.Flying || r.down>=.77f)continue;
                Vector3 pos=r.transform.position;
                float near=1-Ease((Eye.position-pos).sqrMagnitude,121,256);
                if(near<=0)continue;
                bool beast=r.Beast;
                float s=r.transform.lossyScale.y;
                float amount=near*(1-Ease(r.down,.24f,.77f));
                ContactPatch(pos,r.transform.forward,(beast?.47f:.57f)*s,(beast?.94f:.61f)*s,(beast?.295f:.355f)*amount);
                if(r.Dead)continue;
                foreach(var t in r.forelegs){
                    Vector3 foot=t.TransformPoint(0,beast?-.293f:-.437f,.036f);
                    float lift=Ease(foot.y-pos.y,.008f,.145f*s);
                    float spread=(1+.37f*lift)*s;
                    var axis=Vector3.ProjectOnPlane(t.forward,Vector3.up).normalized;
                    ContactPatch(foot,axis,(beast?.155f:.211f)*spread,(beast?.215f:.285f)*spread,.64f*amount*(1-.8f*lift));
                }
            }
            contactDraw.enabled=contactPoints.Count>0;
            if(!contactDraw.enabled)return;
            contactMesh.Clear();
            contactMesh.SetVertices(contactPoints);contactMesh.SetUVs(0,contactUV);
            contactMesh.SetTriangles(contactIndices,0);
        }

        void RoundArrival()
        {
            var plan=State.Tonight;
            if(Spawned>=plan.roster.Length)return;
            var m=plan.roster[Spawned];
            if(warnedBand!=m.group && elapsedNight>=m.at-data.rounds.warningSeconds){
                warnedBand=m.group;approachUntil=m.at;
                approaches=(m.group+1)+"번째 무리    "+plan.Directions(m.group,sides);
                SignalLane(plan,m.group);
            }
            while(Spawned<State.Wave && LiveVisitors<data.rounds.limit && plan.roster[Spawned].at<=elapsedNight){
                NewFoe(spawnCursor++);
                MaxVisitors=Max(MaxVisitors,LiveVisitors);
            }
        }
        // Keep the Scout's body, weapon socket and motion. These three roles have no
        // shield in combat, so they wear a fitted sleeve on the off hand.
        void FitWear(Raider r)
        {
            if(r.kind!=RaiderKind.Scout)return;
            var role=r.role.line;
            if(role is not (RaidRole.Thief or RaidRole.Archer or RaidRole.Firebrand))return;
            var kit=data.rounds;
            if(!kit.knifeSleeve || !kit.watchSleeve)return;
            r.body.Find("Strike").GetComponent<MeshFilter>().sharedMesh=kit.knifeSleeve;
            r.body.Find("Guard").GetComponent<MeshFilter>().sharedMesh=kit.watchSleeve;
            var hood=role==RaidRole.Archer?kit.reedHood:role==RaidRole.Firebrand?kit.coalHood:kit.bayHood;
            var layer=role==RaidRole.Archer?kit.reedVest:role==RaidRole.Firebrand?kit.coalVest:kit.bayVest;
            r.head.GetComponent<MeshFilter>().sharedMesh=hood;
            Detail(r.body,layer,layer.name,Vector3.zero);
        }
        void MarkVisitor(Raider e,WaveMember arrival)
        {
            e.leader=arrival.boss;e.stepOrigin=e.transform.position;e.basePace=e.pace;
            var role=e.role.line;
            FitWear(e);
            e.ArticulateFeet(data.rounds.ankles);
            if(e.leader){
                e.transform.localScale*=data.rounds.bossSize;
                Leader=e;
                PlaySignal(FarmCue.Chief);Notice("우두머리 등장    "+LeaderName,3.7f);
            }
            if(role==RaidRole.Howler){
                Emit(Chirp.Warning);
                Notice("울부짖는 늑대가 무리를 재촉해요. 먼저 노리세요.",3.2f);
            }
            if(role==RaidRole.Firebrand)Notice("방화꾼이 익은 밭을 노려요!",3.4f);
            var tint=new MaterialPropertyBlock();
            var dye=e.leader?new Vector4(1.55f,1.04f,.6f,.86f):
                role==RaidRole.Howler?new Vector4(2.57f,2.56f,2.27f,.9f):
                role==RaidRole.Firebrand?new Vector4(1.96f,.46f,.22f,.82f):new Vector4(1,1,1,.02f);
            tint.SetVector(RaidDye,dye);
            foreach(var part in e.GetComponentsInChildren<MeshRenderer>())part.SetPropertyBlock(tint);
        }
        bool WolfNearby(Raider r){
            if(r.role.line!=RaidRole.Wolf)return false;
            float range=data.rounds.howlRange;
            foreach(var other in pack)
                if(Live(other) && !other.retreat && other.role.line==RaidRole.Howler &&
                    (other.transform.position-r.transform.position).sqrMagnitude<=range*range)return true;
            return false;
        }
        void DirectVisitor(Raider r,float dt)
        {
            if(Rush && !r.rushing && !r.retreat){
                r.rushing=true;r.wind=r.fire=0;r.flank=0;r.rushed=true;r.plot=r.plotCell=-1;
                r.cell=paths.FreeCell(r.transform.position);
            }
            r.called=WolfNearby(r);
            r.pace=r.basePace*(r.called?data.rounds.howlPace:1);
            if(r.rushing)r.pace=Max(r.pace,data.rounds.rushPace);
            if(r.retreat || r.wind>0 || r.fire>0 || r.stagger>0 || r.delay>0 ||
                (r.transform.position-r.stepOrigin).sqrMagnitude>.04f){
                r.still=0;r.stepOrigin=r.transform.position;
            }else if((r.still+=dt)>=data.rounds.stuckSeconds){
                r.cell=paths.FreeCell(r.transform.position);r.plotCell=-1;
                r.transform.position=r.stepOrigin=paths.Point(r.cell);
                r.still=0;r.flank=0;r.rushed=true;r.route.Push(r.cell);Rescues++;
            }
        }
        int ChooseField(Raider r,bool fire)
        {
            float best=float.PositiveInfinity;int n=-1;
            for(int i=0;i<State.farm.Land;i++){
                var phase=State.farm.rows[i].Phase;
                if(fire?phase!=Phase.Ripe:phase<Phase.Seeds)continue;
                float d=(J.beds[i].transform.position-r.transform.position).sqrMagnitude;
                if(d<best){best=d;n=i;}
            }
            return n;
        }
        bool VisitField(Raider r,ref Vector3 face,float dt)
        {
            bool fire=r.role.line==RaidRole.Firebrand;
            if(r.rushing || r.trampled || r.role.line==RaidRole.Stranger ||
                !fire && State.Tonight.special!=SpecialNight.Hungry)return false;
            if(r.plot<0 || State.farm.rows[r.plot].Phase<Phase.Seeds){
                r.plot=ChooseField(r,fire);r.fire=0;r.plotCell=-1;
                if(r.plot<0)return false;
            }
            var p=r.transform.position;var crop=J.beds[r.plot].transform.position;crop.y=0;
            face=crop-p;
            if(face.sqrMagnitude<1.04f){
                if(r.fire==0 && fire)Notice("불이 붙기 전에 방화꾼을 막으세요!",1.3f);
                r.fire+=dt;
                if(r.fire>=(fire?data.rounds.fireSeconds:r.role.wind)){
                    if(fire){Fires++;Emit(Chirp.Chop);}
                    DamagePlot(r.plot);
                    if(fire)Notice("방화꾼이 "+(r.plot+1)+"번 밭을 태웠어요.",2.6f);
                    r.fire=0;r.trampled=r.rushed=true;r.cell=paths.FreeCell(p);
                }
                r.Turn(face,dt);r.Animate(dt,false);return true;
            }
            if(r.plotCell<0)r.plotCell=paths.FreeCell(p);
            if((paths.Point(r.plotCell)-p).sqrMagnitude<.0064f){
                int next=paths.TowardPlot(r.plotCell,crop);
                if(next<0 || next==r.plotCell){r.cell=r.plotCell;r.plotCell=-1;r.trampled=true;return false;}
                r.route.Push(r.plotCell);r.plotCell=next;
            }
            var goal=paths.Point(r.plotCell);
            face=goal-p;
            r.transform.position=Vector3.MoveTowards(p,goal,dt*r.pace);
            r.Turn(face,dt);r.Animate(dt,true);
            return true;
        }
    }
}
