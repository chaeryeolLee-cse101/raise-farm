#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace RaiseFarm.Forest
{
    public sealed partial class Journey
    {
        internal Gathering ParticleSample=>gathering;
    }

    public sealed partial class Gathering
    {
        // Read the drops already drawn by the game. A tiny drop when walking
        // with cupped hands is kept separate from the actual pour.
        internal void TraceWater(StringBuilder log,Journey j,int rate,int age,int tick,string shot)
        {
            var bed=j.beds[1].transform.position;
            var cup=j.water.position;
            var camera=j.Player.Eye;
            var start=j.water.TransformPoint(0,0,.049f);
            bool hands=j.secondHand.gameObject.activeInHierarchy;
            var centre=cup-bed;
            var header=FormattableString.Invariant($"{age},{rate},{tick},{shot},{j.Progress:F5},{j.WaterLeft},{j.WaterInHands},{hands},{j.water.gameObject.activeInHierarchy},{j.Rules.rows[1].Phase},{centre.x:F4},{centre.y:F4},{centre.z:F4}");
            int count=0;
            for(int i=0;i<pool.Length;i++){
                var a=pool[i];if(!a.shape.gameObject.activeInHierarchy || a.shape.GetComponent<MeshFilter>().sharedMesh!=water)continue;
                Vector3 p=a.shape.position-bed;
                var view=camera.WorldToViewportPoint(a.shape.position);
                float lip=Vector3.Distance(a.shape.position,start);
                log.AppendLine(header+FormattableString.Invariant($",{i},{Time.time-a.time:F5},{a.shape.localScale.x:F5},{lip:F5},{p.x:F4},{p.y:F4},{p.z:F4},{a.speed.x:F4},{a.speed.y:F4},{a.speed.z:F4},{view.x:F4},{view.y:F4},{view.z:F4}"));
                count++;
            }
            if(count==0)log.AppendLine(header+",-1,0,0,0,0,0,0,0,0,0,0,0,0");
        }

        // Match particles by actual pool slot, not by how many were requested.
        internal void TraceSoil(StringBuilder table,string tool,int tick,string shot,Vector3 bed,float progress)
        {
            int count=0;
            for(int i=0;i<pool.Length;i++){
                var p=pool[i];if(!p.shape.gameObject.activeInHierarchy)continue;
                var mesh=p.shape.GetComponent<MeshFilter>().sharedMesh;
                if(mesh!=earth && mesh!=pebble)continue;
                var delta=p.shape.position-bed;
                table.AppendLine(FormattableString.Invariant($"{tool},{tick},{shot},{progress:F4},{i},{Time.time-p.time:F5},{delta.x:F4},{delta.y:F4},{delta.z:F4},{p.shape.localScale.x:F5},{p.speed.x:F4},{p.speed.y:F4},{p.speed.z:F4},{(mesh==pebble?1:0)}"));
                count++;
            }
            if(count==0)table.AppendLine(FormattableString.Invariant($"{tool},{tick},{shot},{progress:F4},-1,0,0,0,0,0,0,0,0,0"));
        }
    }

    public sealed partial class FarmPilot
    {
        internal void StudyHold(bool hold)=>command=hold?()=>left=true:null;
    }

    public sealed partial class FarmWatch
    {
        // Check the actual audio mixer clock as well as the generated samples.
        public IEnumerator CheckRoundSignals(string folder)
        {
            bool export=!string.IsNullOrEmpty(folder);
            if(export)Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var s=State;
            float old=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/30;
            var stats=new StringBuilder("event,volume,pan,samples,playback,peak,rms,dc,rate\n");
            IEnumerator Check(AudioSource source,string name){
                double end=Time.realtimeSinceStartupAsDouble+2;
                while(Time.realtimeSinceStartupAsDouble<end && (!source || !source.isPlaying || source.timeSamples<=0))
                    yield return null;
                RequireRound(source && source.isPlaying && source.timeSamples>0 && source.clip && source.clip.samples>0 && !source.mute,"silent "+name);
                var clip=source.clip;
                RequireRound(Mathf.Abs(source.volume-Options.fx)<.001f && source.volume>0,"volume "+name);
                float[] buf=new float[clip.samples*clip.channels];
                RequireRound(clip.GetData(buf,0),"no data "+name);
                double peak=0,square=0,dc=0;
                foreach(float v in buf){peak=Math.Max(peak,Math.Abs(v));square+=v*v;dc+=v;}
                double rms=Math.Sqrt(square/buf.Length);
                RequireRound(peak>.015 && peak<=1 && rms>.002 && Math.Abs(dc/buf.Length)<.02,"waveform "+name);
                stats.AppendLine(FormattableString.Invariant($"{name},{source.volume:F3},{source.panStereo:F3},{clip.samples},{source.timeSamples},{peak:F5},{rms:F5},{dc/buf.Length:F6},{clip.frequency}"));
                if(export && clip.channels==1 && clip.frequency==32000){
                    using var f=new BinaryWriter(File.Create(folder+"/"+name+".wav"));
                    void Id(string code)=>f.Write(Encoding.ASCII.GetBytes(code));
                    Id("RIFF");f.Write(36+buf.Length*2);Id("WAVE");Id("fmt ");f.Write(16);
                    f.Write((short)1);f.Write((short)1);f.Write(clip.frequency);f.Write(clip.frequency*2);f.Write((short)2);f.Write((short)16);
                    Id("data");f.Write(buf.Length*2);
                    foreach(var v in buf)f.Write((short)Mathf.RoundToInt(v*32767));
                }
            }
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<3;i++)yield return null;
                var stick=SignalSource(FarmCue.Dibble);var hoe=SignalSource(FarmCue.Hoe);
                RequireRound(!stick.isPlaying && !hoe.isPlaying,"no idle strokes");
                CurrentStroke=Stroke.Dibble;
                FieldPose(.03f,.25f,TaskId.Dig);
                RequireRound(!stick.isPlaying,"early poke");
                FieldPose(.03f,.28f,TaskId.Dig);
                yield return Check(stick,"Dibble");
                var firstPoke=stick.clip;stick.Stop();
                FieldPose(.03f,.51f,TaskId.Dig);
                RequireRound(!stick.isPlaying,"early second poke");
                FieldPose(.03f,.53f,TaskId.Dig);
                yield return Check(stick,"Dibble2");
                var secondPoke=stick.clip;stick.Stop();
                FieldPose(.03f,.76f,TaskId.Dig);
                RequireRound(!stick.isPlaying,"early third poke");
                FieldPose(.03f,.78f,TaskId.Dig);
                yield return Check(stick,"Dibble3");
                RequireRound(firstPoke!=secondPoke && secondPoke!=stick.clip && firstPoke!=stick.clip,"duplicate field samples");
                FieldPose(.03f,0,TaskId.Dig);CurrentStroke=Stroke.Chop;
                FieldPose(.03f,.53f,TaskId.Dig);
                RequireRound(!hoe.isPlaying,"early chop");
                FieldPose(.03f,.57f,TaskId.Dig);
                yield return Check(hoe,"Hoe");
                var r=CaptureFarm();r.age=r.seed=1;r.day=18;r.survived=17;r.lesson=5;
                r.health=data.playerLife;r.integrity=data.baseLife;r.seconds=data.daySeconds;
                s.Restore(r);Best=17;Lesson=5;SetEra();
                PrepareTestWeapon(3);EquipWeapon(3);
                var lane=Directions[s.Tonight.roster[0].side];
                J.Player.Face(Vector3.Cross(lane,Vector3.up));
                s.Tick(data.daySeconds);InputAndTime(.03f,FarmPilot.Keys,false);
                RequireRound(s.Dark && NextAttack.Contains("3초") && Message.Contains("밤이"),"night onset");
                var approach=SignalSource(FarmCue.Approach);
                RequireRound(approach.panStereo>.7f,"incoming right");
                yield return Check(Voice(Chirp.Night),"Night");
                yield return Check(approach,"Approach");
                J.Player.Face(Vector3.Cross(Vector3.up,lane));SignalLane(s.Tonight,0);
                RequireRound(approach.panStereo<-.7f,"incoming left");
                var metal=SignalSource(FarmCue.Bronze);
                RequireRound(!metal.isPlaying,"clang before contact");
                var first=NewFoe(0);
                StrikeFoe(first,HandArm,false,false);
                yield return Check(metal,"Bronze");
                for(int i=1;i<s.Wave;i++)NewFoe(i);
                spawnCursor=Spawned;
                RequireRound(Leader && Message.Contains(LeaderName),"chief title");
                yield return Check(SignalSource(FarmCue.Chief),"Chief");
                var bell=SignalSource(FarmCue.StoreBell);
                s.TakeHit(data.baseLife-30,true);CheckDepot();
                RequireRound(!DepotInDanger && !bell.isPlaying,"bell at 30");
                s.TakeHit(1,true);CheckDepot();
                RequireRound(DepotInDanger && Message.Contains("저장고 위험"),"bell at 29");
                yield return Check(bell,"StoreBell");
                foreach(var raider in pack)if(Live(raider))Hurt(raider,raider.hp);
                RequireRound(s.ClearedNight,"clear before record");
                CloseRound();
                RequireRound(NewRecord && Best==18 && EndScreen,"record");
                yield return Check(Voice(Chirp.Dawn),"Dawn");
                yield return Check(SignalSource(FarmCue.Record),"Record");
            }finally{
                pilot.Disconnect();Time.captureDeltaTime=old;
                if(export)File.WriteAllText(folder+"/signals.csv",stats.ToString());
            }
        }

        static void LeafShape(Mesh mesh,int id,StringBuilder details)
        {
            Vector3[] pts=mesh.vertices;
            // Both versions have four triangles per leaf. Read their actual contours.
            int count=(int)mesh.GetIndexCount(0)/12;
            int stride=pts.Length/count;
            if(count<20 || (stride!=5 && stride!=6) || stride*count!=pts.Length)
                throw new InvalidOperationException("Check foliage topology "+mesh.name);
            double total=0,ratio=0;
            int wide=0,longer=0;
            for(int n=0;n<pts.Length;n+=stride){
                float length=Vector3.Distance(pts[n],pts[n+(stride==5?2:5)]);
                float width=stride==5?Vector3.Distance(pts[n+1],pts[n+3]):
                    Mathf.Max(Vector3.Distance(pts[n+1],pts[n+2]),Vector3.Distance(pts[n+3],pts[n+4]));
                ratio+=width/length;total+=length;
                if(width>length*.5f)wide++;
                if(length>.2f)longer++;
            }
            details.AppendLine(FormattableString.Invariant($"{id},{count},{stride},{total/count:F5},{ratio/count:F4},{wide},{longer}"));
        }

        // Three angles of the original six fellable trees, from the yard and the stream.
        // Radial section of the displayed mesh above the ground, independent
        // of vertex order. The same metric works for both separated roots
        // and a single continuous bark surface.
        static void RootSection(ForestTree tree,int index,StringBuilder log)
        {
            var flare=tree.transform.Find("Root flare");
            var mesh=flare.GetComponent<MeshFilter>().sharedMesh;
            var points=mesh.vertices;
            for(int v=0;v<points.Length;v++)points[v]=flare.TransformPoint(points[v])-tree.transform.position;
            var ids=mesh.triangles;
            foreach(float height in new[]{.04f,.12f,.27f}){
                var radius=new float[360];
                int hits=0;Vector2 first=default;
                void Edge(Vector3 from,Vector3 to){
                    if((from.y<=height)==(to.y<=height))return;
                    var cut=Vector3.LerpUnclamped(from,to,(height-from.y)/(to.y-from.y));
                    Vector2 p=new(cut.x,cut.z);
                    if(hits++==0){first=p;return;}
                    var ab=p-first;
                    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
                    for(int i=0;i<360;i++){
                        float a=i*Mathf.Deg2Rad;
                        Vector2 ray=new(Mathf.Cos(a),Mathf.Sin(a));
                        float det=Cross(ray,ab);
                        if(Mathf.Abs(det)<1e-8f)continue;
                        float u=Cross(first,ray)/det;
                        if(u<-.0001f || u>1.0001f)continue;
                        radius[i]=Mathf.Max(radius[i],Cross(first,ab)/det);
                    }
                }
                for(int i=0;i<ids.Length;i+=3){
                    var a=points[ids[i]];var b=points[ids[i+1]];var c=points[ids[i+2]];
                    hits=0;Edge(a,b);Edge(b,c);Edge(c,a);
                }
                for(int i=0;i<360;i++)
                    log.AppendLine(FormattableString.Invariant($"{index},{height:F2},{i},{radius[i]:F6},{ids.Length/3},{tree.transform.position.y:F5},{tree.Hinge.y:F5},{tree.standing.bounds.size.x:F5}"));
            }
        }

        public IEnumerator InspectGrove(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Empty test slot required");
            Directory.CreateDirectory(folder);
            var bot=gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",516);bot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            float old=Time.captureDeltaTime;int step=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var sections=new StringBuilder("tree,height,angle,radius,triangles,baseY,hinge,width\n");
            var shapes=new StringBuilder("tree,count,stride,length,ratio,wide,longer\n");
            var log=new StringBuilder("tree,wood,foliage,width,height,roots,hinge,standing,trunkVertices,leafVertices,triangles\n");
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<10;i++)yield return null;
                for(int i=0;i<6;i++){
                    var tree=J.grove[i];
                    var wood=tree.bole.Find("Windfall "+i).GetComponent<MeshFilter>().sharedMesh;
                    var crown=tree.crown.Find("Olive sprays "+i).GetComponent<MeshFilter>().sharedMesh;
                    RootSection(tree,i,sections);
                    LeafShape(crown,i,shapes);
                    log.AppendLine(FormattableString.Invariant($"{i},{wood.name},{crown.name},{crown.bounds.size.x:F3},{crown.bounds.size.y:F3},{tree.transform.position.y:F3},{tree.Hinge.y:F3},{tree.standing.enabled},{wood.vertexCount},{crown.vertexCount},{(wood.GetIndexCount(0)+crown.GetIndexCount(0))/3}"));
                }
                foreach(bool night in new[]{false,true}){
                    if(night){s.Tick(data.daySeconds);InputAndTime(.01f,FarmPilot.Keys,false);dusk=1;Lighting(0);}
                    void Watch(Vector3 foot,Vector3 focus){
                        J.Player.Body.enabled=false;transform.position=foot+Vector3.up*.035f;J.Player.Body.enabled=true;
                        J.Player.Face(focus-Eye.position);
                    }
                    string hour=night?"Dusk":"Sun";
                    Watch(new(-.28f,0,-3.08f),new(.01f,2.31f,2.08f));
                    for(int i=0;i<8;i++)yield return null;
                    lens.Queue(this,folder+"/yard"+hour);yield return null;
                    Watch(new(-2.91f,0,-.47f),new(-1.26f,3.17f,1.13f));
                    for(int i=0;i<8;i++)yield return null;
                    lens.Queue(this,folder+"/canopy"+hour);yield return null;
                    Watch(new(3.28f,0,2.16f),new(-.51f,2.07f,.53f));
                    for(int i=0;i<8;i++)yield return null;
                    lens.Queue(this,folder+"/creek"+hour);yield return null;
                    var close=J.grove[1].transform.position;
                    Watch(close+new Vector3(-.21f,0,-1.76f),close+Vector3.up*.32f);
                    for(int i=0;i<10;i++)yield return null;
                    lens.Queue(this,folder+"/roots"+hour);yield return null;
                    Watch(new(-.48f,0,-.97f),new(.12f,.29f,1.73f));
                    for(int i=0;i<10;i++)yield return null;
                    lens.Queue(this,folder+"/stems"+hour);yield return null;
                }
                RequireRound(lens.Error==null,lens.Error);
            }finally{
                bot.Disconnect();OnDemandRendering.renderFrameInterval=step;Time.captureDeltaTime=old;
                File.WriteAllText(folder+"/section.csv",sections.ToString());
                File.WriteAllText(folder+"/shape.csv",shapes.ToString());
                File.WriteAllText(folder+"/grove.csv",log.ToString());
            }
        }

        // Compare the very same stretch of road under ordinary and foggy skies.
        // Keep one visitor still for a few frames so distance is repeatable.
        public IEnumerator InspectMist(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Empty test slot required");
            Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            float previous=Time.captureDeltaTime;int interval=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var log=new StringBuilder("shot,day,seed,mist,night,role,range,x,z,health,speed\n");
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<8;i++)yield return null;
                var setup=CaptureFarm();
                for(int age=0;age<2;age++)
                foreach(bool fog in new[]{false,true}){
                    if(s.Dark)EndRaid();
                    setup.age=setup.seed=age;setup.day=age*9+(fog?7:6);setup.survived=setup.day-1;
                    setup.seconds=data.daySeconds;setup.lesson=5;setup.farmSeed=516;
                    if(fog)while(new NightPlan(data,setup.farmSeed,setup.day).special!=SpecialNight.Fog)setup.farmSeed++;
                    s.Restore(setup);RaidSeed=s.FarmSeed%10007;Lesson=5;MessageUntil=0;SetEra();Modes(0);
                    J.Player.Body.enabled=false;transform.position=new Vector3(-4.25f,.035f,-2.97f);J.Player.Body.enabled=true;
                    int arm=age==0?0:3;
                    PrepareTestWeapon(arm);EquipWeapon(arm);
                    s.Tick(data.daySeconds);InputAndTime(.02f,FarmPilot.Keys,false);dusk=1;Lighting(0);
                    var role=s.Craft.attackers[0];
                    var unit=SpawnVisitor(0,new WaveMember(role,3,0,0,role.life,false,false));
                    unit.stagger=5;spawnCursor=Spawned;
                    foreach(int range in new[]{4,7,8,9,10,12}){
                        Vector3 a=transform.position+Vector3.left*range;a.y=0;
                        unit.transform.position=a;unit.transform.rotation=Quaternion.LookRotation(Vector3.right);
                        unit.cell=paths.FreeCell(a);unit.stepOrigin=a;unit.flank=0;
                        J.Player.Face(unit.Aim-Eye.position);
                        for(int i=0;i<5;i++)yield return null;
                        string shot="front"+(fog?"Mist":"Clear")+role.line+range;
                        var sky=Shader.GetGlobalVector(Clock);
                        Vector3 pos=unit.transform.position;
                        float gap=Flat(pos-transform.position);
                        RequireRound(s.Dark && sky.x>.999f && (fog?sky.z>.999f:sky.z<.001f) && Mathf.Abs(range-gap)<.01f,$"check weather and range {shot} at {gap:F3} in {sky}");
                        log.AppendLine(FormattableString.Invariant($"{shot},{s.Day},{s.FarmSeed},{sky.z:F3},{sky.x:F3},{role.line},{gap:F3},{pos.x:F3},{pos.z:F3},{unit.hp},{unit.pace:F4}"));
                        lens.Queue(this,folder+"/"+shot);yield return null;
                        RequireRound(lens.Error==null,lens.Error);
                    }
                }
            }finally{
                pilot.Disconnect();Time.captureDeltaTime=previous;OnDemandRendering.renderFrameInterval=interval;
                File.WriteAllText(folder+"/ranges.csv",log.ToString());
            }
        }

        // A short inspection of each existing rig in the same stretch of road.
        // Stop its approach for one pose, like a stagger, to see both front and side.
        public IEnumerator InspectClothes(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Use an empty test slot");
            Directory.CreateDirectory(folder);
            var bot=gameObject.AddComponent<FarmPilot>();bot.Connect("Idle",516);bot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            float before=Time.captureDeltaTime;int step=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var log=new StringBuilder("role,body,head,arm,guard,guardDepth,handSocket,weapon,power,hp,triangles,materials\n");
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<5;i++)yield return null;
                var setup=CaptureFarm();
                foreach(int id in new int[]{4,5,7,0,3,1,2}){
                    if(s.Dark)EndRaid();
                    int age=id/4;
                    setup.age=setup.seed=age;setup.day=age*9+9;setup.survived=setup.day-1;
                    setup.seconds=data.daySeconds;setup.lesson=5;setup.farmSeed=516;
                    s.Restore(setup);Lesson=5;MessageUntil=0;SetEra();EquipWeapon(0);
                    J.Player.Body.enabled=false;transform.position=new Vector3(-5.4f,.035f,-2.97f);J.Player.Body.enabled=true;
                    s.Tick(data.daySeconds);InputAndTime(.01f,FarmPilot.Keys,false);dusk=1;Lighting(0);
                    var role=s.Craft.attackers[id%4];
                    var unit=SpawnVisitor(0,new WaveMember(role,3,0,0,role.life,false,false));
                    unit.stagger=1;spawnCursor=Spawned;
                    unit.transform.position=new Vector3(-7.85f,0,-2.97f);
                    unit.transform.rotation=Quaternion.LookRotation(Vector3.right);
                    unit.cell=paths.FreeCell(unit.transform.position);unit.stepOrigin=unit.transform.position;
                    J.Player.Face(unit.Aim-Eye.position);
                    for(int i=0;i<12;i++)yield return null;
                    Mesh MeshOf(Transform t)=>t?t.GetComponent<MeshFilter>()?.sharedMesh:null;
                    var arm=unit.body.Find("Strike");var guard=unit.body.Find("Guard");
                    var held=arm && arm.childCount>0?arm.GetChild(arm.childCount-1):null;
                    float span=guard?MeshOf(guard).bounds.size.z:0,offset=held?Vector3.Distance(held.localPosition,new Vector3(.036f,-.561f,.031f)):0;
                    int tris=0;var mats=new System.Collections.Generic.HashSet<Material>();
                    foreach(var m in unit.GetComponentsInChildren<MeshFilter>()){
                        if(!m.sharedMesh)continue;
                        tris+=(int)m.sharedMesh.GetIndexCount(0)/3;
                        if(m.TryGetComponent(out MeshRenderer draw))mats.Add(draw.sharedMaterial);
                    }
                    var type=role.line.ToString();
                    log.AppendLine(FormattableString.Invariant($"{type},{MeshOf(unit.body).name},{MeshOf(unit.head).name},{MeshOf(arm)?.name},{MeshOf(guard)?.name},{span:F4},{offset:F4},{MeshOf(held)?.name},{role.damage},{unit.hp},{tris},{mats.Count}"));
                    lens.Queue(this,folder+"/front"+type);yield return null;
                    unit.transform.rotation=Quaternion.Euler(0,18,0);
                    for(int i=0;i<4;i++)yield return null;
                    lens.Queue(this,folder+"/side"+type);yield return null;
                }
                RequireRound(lens.Error==null,lens.Error);
            }finally{
                bot.Disconnect();OnDemandRendering.renderFrameInterval=step;Time.captureDeltaTime=before;
                File.WriteAllText(folder+"/rig.csv",log.ToString());
            }
        }

        // Use both the established sole marker and the lowest vertex of the
        // real foot. A stationary marker can still hide a buried toe on a turn.
        const string FootColumns="frame,id,role,foot,walk,stance,x,z,y,low,rootX,rootZ,rootYaw,phase,hip,scale,chestYaw,headYaw\n";
        static void RecordFeet(Raider r,int n,int tick,StringBuilder output)
        {
            if(!r || r.Dead || r.Flying || !r.gameObject.activeInHierarchy)return;
            var pos=r.transform.position;
            for(int i=0;i<r.forelegs.Length;i++){
                var knee=r.forelegs[i];
                var mesh=knee.GetComponent<MeshFilter>().sharedMesh;
                var matrix=knee.localToWorldMatrix;
                var point=matrix.MultiplyPoint3x4(new Vector3(0,mesh.bounds.min.y,.024f));
                float low=float.PositiveInfinity;
                foreach(var v in mesh.vertices)low=Mathf.Min(low,matrix.MultiplyPoint3x4(v).y);
                output.AppendLine(FormattableString.Invariant($"{tick},{n},{r.role.line},{i},{r.WalkWeight:F4},{(r.Stance(i)?1:0)},{point.x:F6},{point.z:F6},{point.y-pos.y:F6},{low-pos.y:F6},{pos.x:F6},{pos.z:F6},{r.transform.eulerAngles.y:F3},{r.stride:F6},{r.legs[i].position.y-pos.y:F4},{r.transform.lossyScale.y:F4},{r.body.eulerAngles.y:F3},{r.head.eulerAngles.y:F3}"));
            }
        }

        public IEnumerator InspectSpacing(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Use an empty test slot");
            Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            float before=Time.captureDeltaTime;int step=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            try{
                var crowd=BeginCrowd();MoveObserver();
                var track=new StringBuilder(FootColumns);
                for(int i=0;i<crowd.Length;i++)ResetLane(crowd[i],i,1);
                for(int i=0;i<75;i++){
                    for(int j=0;j<crowd.Length;j++)RecordFeet(crowd[j],j,i,track);
                    if(i==10 || i==28 || i==62){
                        RequireRound(LiveVisitors==12,"crowd incomplete");
                        lens.Queue(this,folder+"/mass"+i);
                        lens.Queue(this,folder+"/small"+i,1280);
                    }
                    yield return null;
                }
                File.WriteAllText(folder+"/crowd-gait.csv",track.ToString());
                J.Player.Face(Vector3.left);
                for(int i=0;i<6;i++)yield return null;
                lens.Queue(this,folder+"/rear");
                yield return null;
                RequireRound(lens.Error==null,lens.Error);
            }finally{
                pilot.Disconnect();OnDemandRendering.renderFrameInterval=step;Time.captureDeltaTime=before;
            }
        }

        // Read the front and rear surfaces along the real pike axis, using the visible meshes.
        // The release game never traverses triangles or changes hit detection for this check.
        // World-space tool contact after the player and both hand controls have settled.
        void SoilTrace(int row,string stamp,StringBuilder log,string dir)
        {
            var t=farmTool.transform;
            var mesh=farmTool.sharedMesh;
            var bed=J.beds[row].transform;
            if(!farmTool.gameObject.activeInHierarchy || !mesh || !mesh.isReadable)return;
            Vector3 tip=Vector3.up*100f,edge=tip;
            float reach=mesh.bounds.max.z;
            foreach(var p in mesh.vertices){
                var q=t.TransformPoint(p);
                if(q.y<tip.y)tip=q;
                bool working=CurrentStroke==Stroke.Dibble?p.y>mesh.bounds.max.y-.006f:p.z>reach-.006f;
                if(working && q.y<edge.y)edge=q;
            }
            var cam=J.Player.Eye;
            Vector3 view=cam.WorldToViewportPoint(edge);
            var grip=J.hoe.TransformPoint(.003f,.046f,.005f);
            var spot=bed.position;
            var rim=edge-spot;
            var d=Vector3.ProjectOnPlane(rim,Vector3.up);
            float depth=spot.y+.035f;
            bool onSoil=false;
            void Surface(MeshFilter pad){
                if(!pad || !pad.sharedMesh || !pad.sharedMesh.isReadable)return;
                var local=pad.transform;
                var shape=pad.sharedMesh;
                var a=shape.vertices;
                var ix=shape.triangles;
                for(int k=0;k<ix.Length;k+=3){
                    var p=local.TransformPoint(a[ix[k]]);
                    var s=local.TransformPoint(a[ix[k+1]])-p;
                    var u=local.TransformPoint(a[ix[k+2]])-p;
                    float det=s.x*u.z-u.x*s.z;
                    if(Mathf.Abs(det)<.0000001f)continue;
                    var rel=edge-p;
                    float x=(rel.x*u.z-rel.z*u.x)/det;
                    float z=(rel.z*s.x-rel.x*s.z)/det;
                    if(x<0 || z<0 || x+z>1)continue;
                    float y=p.y+x*s.y+z*u.y;
                    if(!onSoil || y>depth)depth=y;
                    onSoil=true;
                }
            }
            Surface(bed.parent.GetComponent<MeshFilter>());
            if(plotFrames!=null)Surface(plotFrames[row]);
            if(stamp.Length!=0){
                var note=new StringBuilder();
                note.AppendLine($"{t.name} {mesh.name} {mesh.bounds} scale {t.lossyScale:F3} tip {edge:F4} lowest {tip:F4} grip {grip:F4} bed {spot:F4} eye {cam.transform.position:F4}");
                foreach(var m in bed.parent.GetComponentsInChildren<MeshFilter>()){
                    if(m.TryGetComponent(out Renderer r) && r.enabled)
                        note.AppendLine($"{m.name} {m.sharedMesh?.name} {r.bounds} readable={m.sharedMesh?.isReadable}");
                }
                File.WriteAllText(Path.Combine(dir,stamp+"-soil.txt"),note.ToString());
            }
            log.AppendLine(FormattableString.Invariant($"{CurrentStroke},{stamp},{lastStroke:F4},{edge.y:F4},{tip.y:F4},{depth:F4},{onSoil},{edge.y-depth:F4},{rim.x:F4},{rim.z:F4},{d.magnitude:F4},{view.x:F4},{view.y:F4},{Vector3.Distance(grip,cam.transform.position):F4}"));
        }

        static Vector3 OnTriangle(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            var ab=b-a;var ac=c-a;
            float d1=Vector3.Dot(ab,p-a),d2=Vector3.Dot(ac,p-a);
            if(d1<=0 && d2<=0)return a;
            float d3=Vector3.Dot(ab,p-b),d4=Vector3.Dot(ac,p-b);
            if(d3>=0 && d4<=d3)return b;
            float vc=d1*d4-d3*d2;
            if(vc<=0 && d1>=0 && d3<=0 && d1>d3)return a+ab*(d1/(d1-d3));
            float d5=Vector3.Dot(ab,p-c),d6=Vector3.Dot(ac,p-c);
            if(d6>=0 && d5<=d6)return c;
            float vb=d5*d2-d1*d6;
            if(vb<=0 && d2>=0 && d6<=0 && d2>d6)return a+ac*(d2/(d2-d6));
            float va=d3*d6-d5*d4;
            float u=d4-d3,v=d5-d6;
            if(va<=0 && u>=0 && v>=0 && u+v>0)return b+(c-b)*(u/(u+v));
            float den=va+vb+vc;
            return den>0 ? a+(ab*vb+ac*vc)/den:a;
        }
        // Closest point on the real skin to three points along the stone edge.
        // These are diagnostic, not hit tests. Record local coordinates to distinguish
        // reaching the snout from swinging through the flank.
        void TraceEdge(Raider enemy,int frame,string title,StringBuilder rows)
        {
            if(!enemy || !enemy.Beast || !Armed || HandArm.kind!=ActionKind.Axe || (strike<.22f && title!="axeReady") || strike>.8f)return;
            var filter=enemy.body.GetComponentsInChildren<MeshFilter>();
            // The blade spans y=.2207 .. .3718. Sample the centre line beyond
            // both ends before impact to bound the gap between the probes.
            int samples=strike>=.4f && strike<WeaponMotion.Contact?17:3;
            for(int index=0;index<samples;index++){
                float h=samples==3?.238f+index*.06f:.218f+index*.01f;
                var edge=weapon.TransformPoint(0,h,.168f);
                float near=100;
                Vector3 closest=default;
                string where="";
                foreach(var piece in filter){
                    if(!piece || !piece.sharedMesh || !piece.GetComponent<MeshRenderer>().enabled)continue;
                    var mesh=piece.sharedMesh;
                    var point=piece.transform.InverseTransformPoint(edge);
                    float scale=piece.transform.lossyScale.y;
                    if(mesh.bounds.SqrDistance(point)*scale*scale>near)continue;
                    var v=mesh.vertices;var t=mesh.triangles;
                    for(int j=0;j<t.Length;j+=3){
                        var q=OnTriangle(point,v[t[j]],v[t[j+1]],v[t[j+2]]);
                        float d=(q-point).sqrMagnitude*scale*scale;
                        if(d>=near)continue;
                        near=d;closest=piece.transform.TransformPoint(q);where=mesh.name;
                    }
                }
                var tip=enemy.transform.InverseTransformPoint(edge);var hit=enemy.transform.InverseTransformPoint(closest);
                var offset=Eye.InverseTransformVector(closest-edge);
                var p=J.Player.Eye.WorldToViewportPoint(edge);
                rows.AppendLine(FormattableString.Invariant($"{frame},{title},{strike:F4},{enemy.hp},{h:F3},{where},{Mathf.Sqrt(near):F5},{tip.x:F4},{tip.y:F4},{tip.z:F4},{hit.x:F4},{hit.y:F4},{hit.z:F4},{offset.x:F4},{offset.y:F4},{offset.z:F4},{p.x:F4},{p.y:F4},{Vector3.Distance(weapon.position,Eye.position):F4}"));
            }
        }

        void TracePike(Raider enemy,int frame,string title,StringBuilder log)
        {
            if(!enemy || !Armed || HandArm.kind!=ActionKind.BronzePike)return;
            Vector3 origin=weapon.position;
            Vector3 end=weapon.TransformPoint(Vector3.up*HandArm.shape.bounds.max.y);
            float length=Vector3.Distance(end,origin);
            if(length<.15f)throw new InvalidOperationException("unexpected pike length");
            Vector3 unit=(end-origin)/length;
            float first=10,last=-1,torso=10;
            string part="clear";
            foreach(var piece in enemy.body.GetComponentsInChildren<MeshFilter>()){
                if(!piece || !piece.sharedMesh || !piece.GetComponent<MeshRenderer>().enabled)continue;
                var mesh=piece.sharedMesh;
                if(!mesh.isReadable)throw new InvalidOperationException("inspect "+mesh.name);
                if(mesh==enemy.role.arm)continue;
                var inv=piece.transform.worldToLocalMatrix;
                Vector3 p=inv.MultiplyPoint3x4(origin),d=inv.MultiplyVector(unit);
                var points=mesh.vertices;var ix=mesh.triangles;
                for(int i=0;i<ix.Length;i+=3){
                    var a=points[ix[i]];var x=points[ix[i+1]]-a;var y=points[ix[i+2]]-a;
                    var h=Vector3.Cross(d,y);
                    float det=Vector3.Dot(x,h);
                    if(Mathf.Abs(det)<.00000001f)continue;
                    var dif=p-a;
                    float u=Vector3.Dot(dif,h)/det;
                    if(u<0 || u>1)continue;
                    var q=Vector3.Cross(dif,x);
                    float v=Vector3.Dot(d,q)/det;
                    if(v<0 || v+u>1)continue;
                    float t=Vector3.Dot(y,q)/det;
                    if(t<0)continue;
                    if(first>t){first=t;part=mesh.name;}
                    last=Mathf.Max(last,t);
                    if(piece.transform==enemy.body || mesh.name.EndsWith("Vest"))torso=Mathf.Min(torso,t);
                }
            }
            var screen=J.Player.Eye.WorldToViewportPoint(end);
            var aim=J.Player.Eye.WorldToViewportPoint(enemy.Aim);
            float axis=Vector3.Cross(unit,enemy.Aim-origin).magnitude;
            log.AppendLine(FormattableString.Invariant($"{frame},{title},{strike:F4},{enemy.hp},{part},{length:F4},{first:F4},{last:F4},{length-first:F4},{length-torso:F4},{axis:F4},{screen.x:F4},{screen.y:F4},{aim.x:F4},{aim.y:F4},{HandSocket.x:F4},{HandSocket.y:F4},{HandSocket.z:F4},{choke:F4},{choke+SupportDistance:F4},{withdrawal:F4}"));
        }

        // Keep projectile release, impact, gravity and the first frame allowing
        // recovery on one timeline. Sample both ends of the actual geometry.
        public IEnumerator InspectCast(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Empty test slot required");
            Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            float previous=Time.captureDeltaTime;int interval=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var log=new StringBuilder("tick,shot,hp,held,flying,speed,tipX,tipY,tipZ,tailX,tailY,tailZ,angle,headMin,tailMin,lowest,length,elapsed,travel,dropTime,duration,recovered\n");
            void Observer(Vector3 at,Vector3 point){
                J.Player.Body.enabled=false;transform.position=at+Vector3.up*.035f;J.Player.Body.enabled=true;
                J.Player.Face(point-Eye.position);
            }
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<10;i++)yield return null;
                Observer(new(-5.4f,0,-2.97f),new(-10.9f,.54f,-2.97f));
                PrepareTestWeapon(1);EquipWeapon(1);
                s.Tick(data.daySeconds);InputAndTime(.02f,FarmPilot.Keys,false);dusk=1;Lighting(0);
                for(int i=0;i<12;i++)yield return null;
                var role=s.Craft.attackers[0];
                var target=SpawnVisitor(0,new WaveMember(role,3,0,0,role.life,false,false));
                var spot=new Vector3(-10.91f,0,-2.97f);
                target.transform.position=spot;target.transform.rotation=Quaternion.LookRotation(Vector3.right);
                target.cell=paths.FreeCell(spot);target.route.Clear();target.route.Push(target.cell);
                target.stepOrigin=spot;target.flank=0;spawnCursor=Spawned;
                J.Player.Face(target.Aim-Eye.position);yield return null;
                var mesh=HandArm.shape;var points=mesh.vertices;
                float max=mesh.bounds.max.y,min=mesh.bounds.min.y;
                int first=Reclaimed,hp=target.hp,hit=-1,release=-1,land=-1;
                Vector3 last=Vector3.zero;
                RequireRound(HandArm.kind==ActionKind.StoneSpear && !thrown,"no cast at rest");
                pilot.StudyHold(true);
                for(int i=0;i<90;i++){
                    if(i==1)pilot.StudyHold(false);
                    if(!thrown && release<0)J.Player.Face(target.Aim-Eye.position);
                    if(release<0 && thrown)release=i;
                    if(hit<0 && target.hp<hp)hit=i;
                    if(thrown && land<0 && !InFlight)land=i;
                    string shot=i==0?"castReady":i==release?"castLetGo":i==hit?"castHit":i==land?"castRest":
                        hit>=0 && i==hit+5?"castFall":release>=0 && i==release+3?"castFly":"";
                    if(land>=0 && i==land+26){
                        var mid=thrown.TransformPoint(new Vector3(0,(min+max)*.5f,0));
                        Observer(new Vector3(mid.x,0,mid.z-1.44f),mid);
                    }
                    if(land>=0 && i==land+30)shot="castSide";
                    if(shot.Length>0)lens.Queue(this,folder+"/"+shot);
                    var tool=thrown?thrown:weapon;
                    var tip=tool.TransformPoint(new Vector3(0,max,0));var butt=tool.TransformPoint(new Vector3(0,min,0));
                    float head=10,tail=10,lowest=10;
                    foreach(var v in points){
                        float height=tool.TransformPoint(v).y;lowest=Mathf.Min(height,lowest);
                        if(v.y>=max-.29f)head=Mathf.Min(height,head);
                        if(v.y<=min+.19f)tail=Mathf.Min(height,tail);
                    }
                    float pitch=Mathf.Asin(Mathf.Clamp(tool.up.y,-1,1))*Mathf.Rad2Deg;
                    log.AppendLine(FormattableString.Invariant($"{i},{shot},{target.hp},{(weapon.gameObject.activeSelf?1:0)},{(InFlight?1:0)},{(i==0?0:Vector3.Distance(tip,last)*30):F4},{tip.x:F5},{tip.y:F5},{tip.z:F5},{butt.x:F5},{butt.y:F5},{butt.z:F5},{pitch:F4},{head:F5},{tail:F5},{lowest:F5},{Vector3.Distance(tip,butt):F5},{elapsed:F5},{travel:F5},{dropTime:F5},{dropDuration:F5},{Reclaimed-first}"));
                    last=tip;
                    if(land>=0 && i==land+31)pilot.TestKey=Key.E;
                    yield return null;
                    pilot.TestKey=Key.None;
                    if(Reclaimed>first){log.AppendLine($"{i+1},castRecovered,{target.hp},1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,{Reclaimed-first}");lens.Queue(this,folder+"/castRecovered");yield return null;break;}
                }
                RequireRound(release>=0 && hit>release && land>hit && Reclaimed==first+1 && !SpearLanded && !thrown,
                    $"cast release {release}, hit {hit}, rest {land}, pickup {Reclaimed-first}");
                RequireRound(lens.Error==null,lens.Error);
            }finally{
                pilot.TestKey=Key.None;pilot.StudyHold(false);pilot.Disconnect();
                OnDemandRendering.renderFrameInterval=interval;Time.captureDeltaTime=previous;
                File.WriteAllText(folder+"/cast.csv",log.ToString());
            }
        }

        // Controlled scenes for repeated art reviews. This is separate from the input-only survival runs.
        const string PourColumns="age,hz,tick,shot,progress,left,held,hands,visible,soil,cx,cy,cz,id,time,size,lip,x,y,z,dx,dy,dz,u,v,depth\n";
        // One interrupted pour and a full pour under real frame-by-frame
        // input at each rate. The main study also visits the actual creek.
        public IEnumerator InspectWater(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Empty test slot required");
            Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            float previous=Time.captureDeltaTime;int interval=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var log=new StringBuilder(PourColumns);
            try{
                NewFarm();Lesson=5;
                for(int i=0;i<10;i++)yield return null;
                var setup=CaptureFarm();
                for(int age=0;age<2;age++)foreach(int rate in new[]{30,60,120}){
                    Time.captureDeltaTime=1f/rate;
                    setup.age=setup.seed=age;setup.day=age*9+1;setup.survived=setup.day-1;
                    setup.seconds=data.daySeconds;setup.lesson=5;setup.farmSeed=516;
                    setup.water=data.waterCapacity;setup.beds[1].phase=Phase.Buried;setup.beds[1].kind=age;
                    s.Restore(setup);Lesson=5;MessageUntil=0;SetEra();Modes(0);
                    J.RestoreClearing(setup);J.WaterInHands=true;
                    Vector3 plot=J.beds[1].transform.position;
                    J.Player.Body.enabled=false;transform.position=plot+new Vector3(-.11f,.035f,-1.56f);J.Player.Body.enabled=true;
                    J.Player.Face(plot+Vector3.up*.13f-Eye.position);
                    for(int i=0;i<rate/3;i++)yield return null;
                    RequireRound(J.WaterInHands && J.Task==TaskId.Water && J.Row==1,"reach the second bed");
                    pilot.StudyHold(true);
                    for(int i=0;i<rate && J.Progress<.57f;i++)yield return null;
                    RequireRound(J.Progress>=.57f && J.WaterInHands,"interrupt midway");
                    pilot.StudyHold(false);
                    for(int i=0;i<rate;i++)yield return null;
                    RequireRound(J.WaterInHands && J.water.gameObject.activeInHierarchy && J.Progress==0 &&
                        J.WaterLeft==data.waterCapacity && s.farm.rows[1].Phase==Phase.Buried,"cancel consumed the pour");
                    int tick=0;
                    void Record(string shot){
                        int t=tick++;
                        lens.AfterPose=()=>J.ParticleSample.TraceWater(log,J,rate,age,t,shot);
                        if(shot!="")lens.Queue(this,folder+"/"+shot);
                    }
                    pilot.StudyHold(true);
                    bool photo=false;
                    for(int i=0;i<rate*2 && J.WaterInHands;i++){
                        bool now=!photo && age==1 && rate==60 && J.Progress>=.71f;
                        Record(now?"beanPour":"");photo|=now;yield return null;
                    }
                    pilot.StudyHold(false);
                    RequireRound(!J.WaterInHands && J.WaterLeft==data.waterCapacity-1 && s.farm.rows[1].Phase==Phase.Wet,"finish one bed");
                    for(int i=0;i<rate;i++){Record("");yield return null;}
                    RequireRound(!J.secondHand.gameObject.activeSelf && !J.water.gameObject.activeSelf &&
                        J.WaterLeft==data.waterCapacity-1 && s.farm.rows[1].Phase==Phase.Wet,"release both hands");
                    RequireRound(lens.Error==null,lens.Error);
                }
            }finally{
                pilot.StudyHold(false);pilot.Disconnect();Time.captureDeltaTime=previous;OnDemandRendering.renderFrameInterval=interval;
                File.WriteAllText(folder+"/water-rates.csv",log.ToString());
            }
        }

        public IEnumerator InspectStudy(string folder)
        {
            if(!AtTitle || HasContinue || string.IsNullOrEmpty(FarmArchive.Session))throw new InvalidOperationException("Use an empty test slot");
            Directory.CreateDirectory(folder);
            var pilot=gameObject.AddComponent<FarmPilot>();pilot.Connect("Idle",516);pilot.ScenarioSeed=516;
            var lens=gameObject.AddComponent<RoundCamera>();
            var s=State;
            var before=Time.captureDeltaTime;int step=OnDemandRendering.renderFrameInterval;
            Time.captureDeltaTime=1f/30;OnDemandRendering.renderFrameInterval=1;
            var log=new StringBuilder("frame,day,scene,row,task,progress,hp,dist,x,y,z,enemyX,enemyY,enemyZ,grip,stroke,hit,recoil,animation\n");
            var pouring=new StringBuilder(PourColumns);
            var soilLog=new StringBuilder("tool,shot,progress,edge,bottom,soil,onPlot,gap,x,z,radius,viewX,viewY,reach\n");
            var tracing=new StringBuilder("frame,shot,phase,hp,nearest,length,enter,exit,inside,torso,axis,tipX,tipY,aimX,aimY,socketX,socketY,socketZ,backHand,frontHand,retract\n");
            int origin=Time.frameCount;
            var axes=new StringBuilder("frame,scene,phase,hp,edge,part,gap,x,y,z,sx,sy,sz,dx,dy,dz,vx,vy,reach\n");
            var gripLog=new StringBuilder("tool,tick,shot,progress,side,cuff,grip,radius,meanGap,min,max,close,seen,wx,wy,wz,x,y,z,sleeve\n");
            var scatter=new StringBuilder("tool,tick,shot,progress,id,age,x,y,z,size,dx,dy,dz,clod\n");
            var strides=new StringBuilder(FootColumns);
            Raider target=null;
            void Observe(string title="",int width=1920){
                float gap=J.liveHands && Armed?J.liveHands.ContactGap(weapon,.021f,HandArm.kind==ActionKind.BronzePike?choke:0):0;
                Vector3 p=Armed?weapon.localPosition:J.hoe.localPosition;
                Vector3 foe=target?target.transform.position:Vector3.zero;
                int hp=target?target.hp:0;float dist=target?Flat(foe-transform.position):0;
                log.AppendLine(FormattableString.Invariant($"{Time.frameCount-origin},{s.Day},{title},{J.Row},{J.Task},{J.Progress:F4},{hp},{dist:F4},{p.x:F4},{p.y:F4},{p.z:F4},{foe.x:F4},{foe.y:F4},{foe.z:F4},{gap:F4},{CurrentStroke},{strike:F4},{Kick:F3},{(target?target.wind:0):F3}"));
                TracePike(target,Time.frameCount-origin,title,tracing);
                TraceEdge(target,Time.frameCount-origin,title,axes);
                if(title.Length!=0){
                    lens.Queue(this,folder+"/"+title,width);
                    File.WriteAllText(folder+"/study.csv",log.ToString());
                }
            }
            void Face(Vector3 pos,Vector3 focus){
                J.Player.Body.enabled=false;
                transform.position=new Vector3(pos.x,.035f,pos.z);
                J.Player.Body.enabled=true;
                J.Player.Face(focus-Eye.position);
            }
            void Plot(int row){
                var spot=J.beds[row].transform.position;
                Face(spot+new Vector3(-.11f,0,-1.56f),spot+Vector3.up*.13f);
            }
            void Night(int id){
                PrepareTestWeapon(id);EquipWeapon(id);
                s.Tick(data.daySeconds);InputAndTime(.02f,FarmPilot.Keys,false);
                dusk=1;Lighting(0);
            }
            void AtRange(int index,float range){
                var role=s.Craft.attackers[index];
                target=SpawnVisitor(0,new WaveMember(role,3,0,0,role.life,false,false));
                Vector3 a=transform.position+Vector3.left*range;a.y=0;
                target.transform.position=a;target.transform.rotation=Quaternion.LookRotation(Vector3.right);
                target.cell=paths.FreeCell(a);target.route.Clear();target.route.Push(target.cell);
                target.stepOrigin=a;target.flank=0;spawnCursor=Spawned;
                J.Player.Face(target.Aim-Eye.position);
            }
            void ResetRange(float range){
                Vector3 a=transform.position+Vector3.left*range;a.y=0;
                target.transform.position=a;target.transform.rotation=Quaternion.LookRotation(Vector3.right);
                target.cell=paths.FreeCell(a);target.wind=target.delay=target.stagger=0;
                target.route.Clear();target.route.Push(target.cell);
                target.stepOrigin=a;target.flank=0;J.Player.Face(target.Aim-Eye.position);
            }
            try{
                NewFarm();Lesson=5;MessageUntil=0;
                for(int i=0;i<10;i++)yield return null;
                var setup=CaptureFarm();setup.water=0;J.RestoreClearing(setup);
                Face(new Vector3(-1.25f,0,-1.89f),new Vector3(9,1.52f,-1.65f));
                pilot.TestKey=Key.Digit1;yield return null;pilot.TestKey=Key.None;
                for(int i=0;i<32;i++)yield return null;
                Observe("shore");yield return null;
                Face(new Vector3(-2.3f,0,-1.1f),new Vector3(.2f,1.24f,6));
                for(int i=0;i<10;i++)yield return null;
                Observe("orchard");yield return null;
                float z=-4.1f;Vector3 stream=new(Journey.BrookX(z),-.06f,z);
                Face(stream-Vector3.right*1.15f,stream);
                for(int i=0;i<18;i++)yield return null;
                Observe("bank");yield return null;
                pilot.StudyHold(true);
                bool dipping=false;
                for(int i=0;i<80 && !J.WaterInHands;i++){
                    bool take=!dipping && J.Progress>=.35f;
                    Observe(take?"scoop":"");dipping|=take;yield return null;
                }
                pilot.StudyHold(false);RequireRound(J.WaterInHands,"cupped at brook");
                for(int i=0;i<16;i++)yield return null;
                J.Player.Face(Vector3.left-Vector3.up*.18f);
                for(int i=0;i<12;i++)yield return null;
                Observe("carry");yield return null;
                Plot(1);
                for(int i=0;i<10;i++)yield return null;
                pilot.StudyHold(true);
                bool pour=false;
                int pourFrame=0;
                void RecordPour(string shot){
                    int tick=pourFrame++;
                    lens.AfterPose=()=>J.ParticleSample.TraceWater(pouring,J,30,0,tick,shot);
                }
                for(int i=0;i<55 && J.WaterInHands;i++){
                    string photo=i is 5 or 9 or 15 or 18 or 20?"cup"+i:"";
                    if(!pour && J.Progress>=.53f){Observe("pour");pour=true;photo="pour";}
                    else if(photo!="")lens.Queue(this,folder+"/"+photo);
                    RecordPour(photo);yield return null;
                }
                pilot.StudyHold(false);RequireRound(!J.WaterInHands && pour,"free after watering "+J.Task+" "+J.Row);
                for(int i=0;i<12;i++){
                    string photo=i is 0 or 3 or 7?"fall"+i:"";
                    if(photo!="")lens.Queue(this,folder+"/"+photo);
                    RecordPour(photo);yield return null;
                }
                Observe("free");RecordPour("free");yield return null;
                for(int age=0;age<2;age++){
                    if(age==1){
                        target=null;EndRaid();
                        var r=CaptureFarm();r.day=10;r.survived=9;r.age=r.seed=1;r.lesson=5;
                        r.health=data.playerLife;r.integrity=data.baseLife;r.seconds=data.daySeconds;
                        r.goods.bins[0]=20;r.goods.bins[1]=90;r.food=110;
                        r.farmSeed=516;
                        s.Restore(r);Lesson=5;MessageUntil=0;SetEra();Modes(0);dusk=0;Lighting(0);
                        s.farm.rows[2].Clear();RefreshCrop(2);
                        RequireRound(!s.Dark && s.AgeIndex==1 && !s.AtGate,"bronze morning");
                    }
                    Plot(2);
                    pilot.TestKey=Key.Digit1;yield return null;pilot.TestKey=Key.None;
                    for(int i=0;i<37;i++)yield return null;
                    string tool=age==0?"stick":"hoe";
                    Observe(tool+"Ready");yield return null;
                    int tick=0;float[] marks=age==0?new[]{.17f,.29f,.42f,.54f,.79f}:new[]{.12f,.32f,.45f,.57f,.79f};
                    int impacts=0,trailing=-1,workTicks=0;
                    float[] hits=age==0?new[]{.27f,.52f,.77f}:new[]{.55f};
                    pilot.StudyHold(true);
                    for(int i=0;i<86 && s.farm.rows[2].Phase==Phase.Ground;i++){
                        string mark=tick<marks.Length && J.Progress>=marks[tick]?tool+(++tick):"";
                        Observe(mark);
                        if(impacts<hits.Length && lastStroke>=hits[impacts]){
                            trailing=i+3;
                            mark=tool+"Soil"+(++impacts);
                            lens.Queue(this,folder+"/"+mark);
                        }
                        if(i==trailing){mark=tool+"Spray"+impacts;lens.Queue(this,folder+"/"+mark);}
                        int stepAt=workTicks++;
                        lens.AfterPose=()=>{
                            SoilTrace(2,mark,soilLog,folder);
                            J.liveHands.TraceHaft(cultivator,J.Player.Eye,stepAt,tool,mark,lastStroke,gripLog);
                            J.ParticleSample.TraceSoil(scatter,tool,stepAt,mark,J.beds[2].transform.position,lastStroke);
                        };
                        yield return null;
                    }
                    pilot.StudyHold(false);
                    RequireRound(tick==marks.Length && s.farm.rows[2].Phase!=Phase.Ground,"tillage "+tool+" "+J.Row+" "+J.Task+" "+tick);
                    for(int i=0;i<12;i++){
                        int stepAt=workTicks++;string tag=i==2?tool+"Done":"";
                        if(tag.Length!=0)lens.Queue(this,folder+"/"+tag);
                        lens.AfterPose=()=>J.ParticleSample.TraceSoil(scatter,tool,stepAt,tag,J.beds[2].transform.position,lastStroke);
                        yield return null;
                    }
                    Face(new Vector3(-5.4f,0,-2.97f),new Vector3(-11,.91f,-2.97f));
                    Night(age==0?0:3);
                    for(int i=0;i<11;i++)yield return null;
                    string foe=age==0?"wolf":"raider";
                    Observe(foe+"Lane",1280);yield return null;
                    AtRange(0,5.9f);
                    for(int i=0;i<26;i++){
                        RecordFeet(target,age,i,strides);
                        if(i==1 || i==4 || i==8 || i==13 || i==16 || i==24)Observe(foe+i);
                        else Observe();
                        yield return null;
                    }
                    ResetRange(1.34f);
                    for(int i=0;i<4;i++)yield return null;
                    J.Player.Face(target.Aim-Eye.position);
                    string arm=age==0?"axe":"pike";
                    Observe(arm+"Ready");yield return null;
                    int health=target.hp;
                    pilot.StudyHold(true);yield return null;
                    pilot.StudyHold(false);
                    int hit=-1;
                    for(int i=0;i<28;i++){
                        if(hit<0 && health>target.hp)hit=i;
                        string shot=i==3 && hit<0?"Lift":hit<0?"":i==hit?"Hit":i==hit+3?"Check":i==hit+9?"Pull":"";
                        Observe(shot==""?"":arm+shot);
                        yield return null;
                    }
                    RequireRound(hit>=0,"melee "+foe+" range="+Flat(target.transform.position-transform.position)+" action="+HandArm.kind+" mark="+Sighted);
                }
                Observe("end");yield return null;
                RequireRound(lens.Error==null,lens.Error);
            }finally{
                pilot.TestKey=Key.None;pilot.StudyHold(false);pilot.Disconnect();
                OnDemandRendering.renderFrameInterval=step;Time.captureDeltaTime=before;
                File.WriteAllText(folder+"/study.csv",log.ToString());
                File.WriteAllText(folder+"/blade.csv",tracing.ToString());
                File.WriteAllText(folder+"/edge.csv",axes.ToString());
                File.WriteAllText(folder+"/clay.csv",scatter.ToString());
                File.WriteAllText(folder+"/haft.csv",gripLog.ToString());
                File.WriteAllText(folder+"/gait.csv",strides.ToString());
                File.WriteAllText(folder+"/soil.csv",soilLog.ToString());
                File.WriteAllText(folder+"/pour.csv",pouring.ToString());
            }
        }
    }
}
#endif
