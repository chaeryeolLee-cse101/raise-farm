#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    // The PlayTests assembly is deliberately independent of Assembly-CSharp.
    // Feed the replay's ordinary mouse and key states to the real Input System.
    sealed class Hands
    {
        public readonly object w,j,axe,state,pilot,walker;
        public readonly Transform eye,body;
        public bool down {set=>pilot.GetType().GetMethod("StudyHold",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pilot,new object[]{value});}
        public Hands()
        {
            w=Watch;j=Read(w,"J");axe=Read(j,"axe");state=Read(w,"State");
            eye=(Transform)Read(w,"Eye");body=((Component)w).transform;
            walker=Read(j,"Player");
            pilot=Pilot(w,"Idle");
            Time.captureDeltaTime=1f/36;
        }
        public void Stand(Vector3 p,Vector3 target)
        {
            var controller=body.GetComponent<CharacterController>();
            controller.enabled=false;body.position=p;controller.enabled=true;
            Physics.SyncTransforms();
            Aim(target);
        }
        public void Aim(Vector3 point)=>Call(walker,"Face",point-eye.position);
        public void Key(string key)
        {
            var slot=pilot.GetType().GetField("TestKey");
            slot.SetValue(pilot,Enum.Parse(slot.FieldType,key));
        }
        public IEnumerator Tap(string key)
        {
            Key(key);yield return null;Key("None");yield return null;
        }
        public IEnumerator Blow(bool miss=false)
        {
            down=true;yield return null;
            down=false;yield return null;
            Assert.IsTrue((bool)Read(axe,"Busy"),"one short press must swing even at empty space");
            if(miss)Aim(eye.position+Vector3.up+body.forward);
            Vector3 dir=eye.forward;
            for(int i=0;i<39 && (bool)Read(axe,"Busy");i++){
                yield return null;
                Assert.IsFalse((bool)Read(walker,"Guided"),"player was steered");
                Assert.Less(Vector3.Angle(dir,eye.forward),.25f,"view was pulled back to timber");
            }
            Assert.IsFalse((bool)Read(axe,"Busy"));
        }
        public int Cuts=>(int)Read(Read(axe,"State"),"Cuts");
        public int Land=>(int)Read(Read(j,"Rules"),"Land");
        public Array Trees=>(Array)Read(j,"grove");
        public IList Timber=>(IList)Read(j,"Timber");
        public Transform Elm(int n)=>((Component)Trees.GetValue(n)).transform;
        public Transform Bed(int n)=>((Component)((Array)Read(j,"beds")).GetValue(n)).transform;
    }

    [UnityTest] public IEnumerator FieldContactCloseBlowsPullFreeWithoutClipping()
    {
        yield return OpenCoast();
        var f=new Hands();
        Time.captureDeltaTime=1f/60;
        for(int i=0;i<6;i++){
            var tree=f.Elm(i);
            // Keep the eye corridor open without enlarging the character blockers.
            var stem=(Transform)Read(f.Trees.GetValue(i),"bole");
            var crown=(Transform)Read(f.Trees.GetValue(i),"crown");
            foreach(var part in new[]{stem.Find("Windfall "+i),crown.Find("Olive sprays "+i)}){
                var mesh=part.GetComponent<MeshFilter>().sharedMesh;
                var toTree=tree.worldToLocalMatrix*part.localToWorldMatrix;
                foreach(var v in mesh.vertices){
                    var p=toTree.MultiplyPoint3x4(v);
                    if(p.y<1.27f || p.y>2.73f)continue;
                    if(p.x*p.x+p.z*p.z>.54f*.54f)Assert.Fail("branch across walkway "+i+" "+p);
                }
            }
        }
        var elm=f.Elm(5);
        var wood=((Transform)Read(f.Trees.GetValue(5),"bole")).Find("Windfall 5").GetComponent<MeshCollider>();
        var start=elm.position+new Vector3(.67f,.025f,-.14f);
        var lens=((Component)f.w).gameObject.AddComponent(Forest("RoundCamera"));
        var after=lens.GetType().GetField("AfterPose",BindingFlags.Instance|BindingFlags.NonPublic);
        var cuff=(Transform)Read(UnityEngine.Object.FindFirstObjectByType(Forest("ForagerArms")),"rightCuff");
        foreach(int mode in new[]{2,3}){
            f.Stand(start,elm.position+Vector3.up*1.445f);
            yield return f.Tap("Digit"+mode);
            for(int i=0;i<40;i++)yield return null;
            var item=(Transform)(mode==2?Read(f.axe,"axe"):Read(f.w,"weapon"));
            var vertices=item.GetComponent<MeshFilter>().sharedMesh.vertices;
            var tip=mode==2?new Vector3(-.033f,.449f,.292f):new Vector3(0,.298f,.168f);
            int ticks=0,inside=0;
            float step=0,gap=float.PositiveInfinity;
            Vector3 previous=default;
            Action check=()=>{
                var wrist=f.eye.InverseTransformPoint(cuff.position);
                if(ticks++>0)step=Mathf.Max(step,Vector3.Distance(previous,wrist));
                previous=wrist;
                if(wood.Raycast(new Ray(f.eye.position,f.eye.forward),out var at,1))
                    gap=Mathf.Min(gap,Vector3.Distance(at.point,item.TransformPoint(tip)));
                for(int k=0;k<vertices.Length;k+=Mathf.Max(1,vertices.Length/200)){
                    var d=item.TransformPoint(vertices[k])-f.eye.position;
                    if(wood.Raycast(new Ray(f.eye.position,d),out _,d.magnitude-.018f)){inside++;break;}
                }
            };
            for(int k=0;k<70;k++){
                f.down=k==2;
                after.SetValue(lens,check);
                yield return null;
            }
            Assert.AreEqual(70,ticks);
            Assert.Less(step,.067f,"wrist snapped back, mode "+mode);
            Assert.Less(gap,.019f,"missed the visible bark, mode "+mode);
            Assert.Zero(inside,"axe went into trunk, mode "+mode);
            Assert.AreEqual(1,f.Cuts,"combat axe notched the tree");
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactHandsClearTheHouseWithoutJumping()
    {
        yield return OpenCoast();
        yield return WalkPastShelter(new Hands(),false);
    }

    [UnityTest] public IEnumerator FieldContactShaftsAndShieldClearTheDoorFrame()
    {
        yield return OpenCoast();
        var f=new Hands();
        SetAgeForHarvest(f,1);
        yield return WalkPastShelter(f,true);
    }

    static IEnumerator WalkPastShelter(Hands f,bool otherWeapons)
    {
        Time.captureDeltaTime=1f/60;
        var hut=GameObject.Find("Reed shelter").GetComponent<BoxCollider>();
        var box=new Bounds(hut.center,hut.size);
        var frame=hut.transform;
        var lens=((Component)f.w).gameObject.AddComponent(Forest("RoundCamera"));
        var after=lens.GetType().GetField("AfterPose",BindingFlags.Instance|BindingFlags.NonPublic);
        var cuff=(Transform)Read(UnityEngine.Object.FindFirstObjectByType(Forest("ForagerArms")),"rightCuff");
        // Start with the three default keys. The second test walks the
        // same path with the other two stone and three bronze weapons.
        for(int n=1;n<=(otherWeapons?5:3);n++){
            var item=(Transform)(otherWeapons || n==3?Read(f.w,"weapon"):
                n==1?Read(f.w,"cultivator"):Read(f.axe,"axe"));
            var start=frame.TransformPoint(.1f,0,-hut.size.z*.5f-2.6f);
            f.Stand(start,start+frame.forward+Vector3.up*1.54f);
            if(otherWeapons){
                Call(f.w,"PrepareTestWeapon",n);
                f.w.GetType().GetMethod("EquipWeapon",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(f.w,new object[]{n});
                Assert.AreEqual(n,Read(Read(f.state,"Goods"),"Selected"));
            }else yield return f.Tap("Digit"+n);
            for(int i=0;i<35;i++)yield return null;
            Assert.IsTrue(item.gameObject.activeInHierarchy);
            var mesh=item.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;
            Vector3 prev=default,first=default;
            Quaternion turn=default;
            int contacts=0,ticks=0;
            float step=0,angle=0;
            // The camera reads the last completed LateUpdate, after both arm
            // solvers. Check the displayed mesh, not just a probe at the hilt.
            Action check=()=>{
                var hand=f.eye.InverseTransformPoint(cuff.position);
                var q=Quaternion.Inverse(f.eye.rotation)*item.rotation;
                var toWall=frame.worldToLocalMatrix*item.localToWorldMatrix;
                foreach(var v in vertices){
                    if(box.Contains(toWall.MultiplyPoint3x4(v))){contacts++;break;}
                }
                if(ticks++==0)first=hand;
                else{
                    step=Mathf.Max(step,Vector3.Distance(hand,prev));
                    angle=Mathf.Max(angle,Quaternion.Angle(q,turn));
                }
                prev=hand;turn=q;
            };
            const int frames=544;
            for(int i=0;i<frames;i++){
                float room=i<78?Mathf.Lerp(2.62f,.345f,i/77f):i<276?.345f:Mathf.Lerp(.345f,2.6f,(i-276)/56f);
                float x=i<84?.1f:i<165?Mathf.Lerp(.1f,-3.18f,(i-84)/80f):i<247?Mathf.Lerp(-3.18f,.1f,(i-165)/81f):.1f;
                float yaw=i<248?0:i<277?Mathf.Sin((i-248)*Mathf.PI/28)*54:0;
                // Come in again faster and turn the other way. This brings
                // the curve of the bow and the opposite shield rim to the wall.
                if(i>=368){
                    int t=i-368;
                    room=t<36?Mathf.Lerp(2.6f,.345f,t/35f):t<96?.345f:Mathf.Lerp(.345f,2.6f,(t-96)/56f);
                    if(t>=36 && t<96)yaw=-Mathf.Sin((t-36)*Mathf.PI/59)*65;
                }
                var foot=frame.TransformPoint(x,0,-hut.size.z*.5f-room);
                f.Stand(foot,foot+Quaternion.AngleAxis(yaw,Vector3.up)*frame.forward+Vector3.up*1.48f);
                after.SetValue(lens,check);
                yield return null;
            }
            Assert.AreEqual(frames,ticks);
            Assert.AreEqual(0,contacts,mesh.name+" passed through the house");
            Assert.Less(step,.056f,mesh.name+" wrist displacement");
            Assert.Less(angle,10f,mesh.name+" per-frame twist");
            Assert.Less(Vector3.Distance(first,prev),.019f,mesh.name+" did not recover");
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactDibbleStopsPushesAndLiftsAtThreeSpots()
    {
        foreach(int rate in new[]{30,60,120}){
            yield return OpenCoast();
            var f=new Hands();
            Time.captureDeltaTime=1f/rate;
            Vector3 pos=f.Bed(2).position;
            f.Stand(pos-Vector3.forward*1.43f,pos+Vector3.up*.13f);
            yield return null;
            var shaft=(Transform)Read(f.w,"cultivator");
            var last=f.w.GetType().GetField("lastStroke",BindingFlags.NonPublic|BindingFlags.Instance);
            float[] hits={.27f,.52f,.77f};
            var first=new Vector3[3];
            var dwell=new int[3];
            var pushed=new float[3];
            var lifted=new float[3];
            int n=0;
            f.down=true;
            while(n<rate*2 && Read(f.j,"Task").ToString()=="Dig"){
                yield return null;
                float t=(float)last.GetValue(f.w);
                Vector3 tip=shaft.TransformPoint(-.019f,1.26f,.064f)-pos;
                for(int i=0;i<3;i++){
                    float d=t-hits[i];
                    if(d<0 || d>.196f)continue;
                    if(d<=.049f){
                        if(dwell[i]++==0)first[i]=tip;
                        Assert.Less(Mathf.Abs(tip.y),.019f,"tip above soil");
                        Assert.Less(Vector3.Distance(first[i],tip),.008f,"slid during stop");
                    }
                    if(d>.049f && d<.129f){
                        if(tip.y<.05f)pushed[i]=Mathf.Max(pushed[i],tip.z-first[i].z);
                    }else if(d>.129f)lifted[i]=Mathf.Max(lifted[i],tip.y);
                }
                n++;
            }
            f.down=false;
            Assert.Less(n/(float)rate,1.2f,"stick too slow");
            Assert.AreEqual("Sow",Read(f.j,"Task").ToString());
            for(int i=0;i<3;i++){
                string note=rate+" Hz, stroke "+i;
                Assert.GreaterOrEqual(dwell[i],Mathf.Max(1,Mathf.FloorToInt(.05f*rate)),note);
                Assert.Greater(pushed[i],.093f,note+" no push");
                Assert.Greater(lifted[i],.167f,note+" no extraction");
                if(i>0)Assert.Greater(first[i].x-first[i-1].x,.105f,note+" repeated hole");
            }
            Call(f.pilot,"Disconnect");
        }
        LogAssert.NoUnexpectedReceived();
    }

    static void SetAgeForHarvest(Hands f,int age){
        var data=Call(f.w,"CaptureFarm");
        void Set(object obj,string name,object value)=>obj.GetType().GetField(name).SetValue(obj,value);
        Set(data,"age",age);Set(data,"seed",age);
        Set(data,"day",age==0?1:10);Set(data,"survived",age*9);
        var beds=(Array)Read(data,"beds");
        for(int i=0;i<3;i++){
            var r=beds.GetValue(i);
            Set(r,"kind",age);
            Set(r,"phase",Enum.Parse(Read(r,"phase").GetType(),i==2?"Ground":"Ripe"));
        }
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        f.state.GetType().GetMethod("Restore",flags).Invoke(f.state,new[]{data});
        f.w.GetType().GetMethod("SetEra",flags).Invoke(f.w,null);
    }
    [UnityTest] public IEnumerator FieldContactBladeCatchesStemsBeforeHarvest()
    {
        for(int age=0;age<2;age++){
            yield return OpenCoast();
            var f=new Hands();
            SetAgeForHarvest(f,age);
            var center=f.Bed(0).position;
            f.Stand(center+new Vector3(.1f,0,-1.36f),center+Vector3.up*.475f);
            for(int i=0;i<44;i++)yield return null;
            var farmTool=(MeshFilter)Read(f.w,"farmTool");
            var crop=(MeshFilter)((Array)Read(f.w,"plants")).GetValue(0);
            var r=crop.GetComponent<Renderer>();
            var block=new MaterialPropertyBlock();
            Assert.AreEqual(crop.sharedMesh.vertexCount,crop.sharedMesh.uv3.Length,"missing stalk weights");
            var state=Read(f.state,"farm");
            var rows=(Array)Read(state,"rows");
            string PhaseOf(int index)=>Read(rows.GetValue(index),"Phase").ToString();
            Assert.AreEqual("Reap",Read(f.j,"Task").ToString());
            yield return f.Tap("Digit1");
            for(int idle=0;idle<10;idle++)yield return null;
            Assert.AreSame(Read(Read(f.state,"Age"),"toolMesh"),farmTool.sharedMesh,"idle implement changed");
            var held=f.w.GetType().GetProperty("GatheringStems",BindingFlags.NonPublic|BindingFlags.Instance);
            Assert.IsFalse((bool)held.GetValue(f.w),"left hand reached out without a press");
            int before=(int)Read(f.w,"DayYield");
            for(int pass=0;pass<2;pass++){
                f.down=true;
                float shortest=float.PositiveInfinity;
                bool released=false;
                for(int tick=0;tick<43;tick++){
                    yield return null;
                    r.GetPropertyBlock(block);
                    var bundle=block.GetVector("_Sheaf");
                    if(bundle.w>.95f){
                        var stalk=(Vector3)bundle-Vector3.up*.144f;
                        foreach(var v in farmTool.sharedMesh.vertices){
                            if(v.y<.21f)continue;
                            shortest=Mathf.Min(shortest,Vector3.Distance(farmTool.transform.TransformPoint(v),stalk));
                        }
                        if(block.GetVector("_SheafMotion").w>.85f)released=true;
                    }
                    if(pass==0 && (float)Read(f.j,"Progress")>.66f)break;
                }
                Assert.Less(shortest,.047f,"cutting edge missed the held stems in age "+age);
                f.down=false;yield return null;yield return null;
                r.GetPropertyBlock(block);
                Assert.AreEqual(0,block.GetVector("_Sheaf").w);
                if(pass==0){
                    Assert.AreEqual(before,Read(f.w,"DayYield"),"cancelled cut gave grain");
                    Assert.AreEqual("Ripe",PhaseOf(0));
                }else{
                    Assert.IsTrue(released);
                    Assert.Greater((int)Read(f.w,"DayYield"),before);
                    Assert.AreEqual("Ground",PhaseOf(0));
                    Assert.AreEqual(age==0?"Ripe":"Ground",PhaseOf(1));
                    Assert.AreEqual("Ground",PhaseOf(2));
                }
            }
            Call(f.pilot,"Disconnect");
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactSickleFollowsThePlantedRowAfterReload()
    {
        yield return OpenCoast();
        var f=new Hands();
        var original=(Array)f.Trees.Clone();
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        // Open the right and middle columns, alternating between the two rows.
        // In save order the two ripe plots in the far row are slots 3 and 6.
        foreach(int n in new[]{5,2,0,4})
            f.j.GetType().GetMethod("ClearPlot",flags).Invoke(f.j,new[]{original.GetValue(n)});
        Assert.AreEqual(7,f.Land);
        SetAgeForHarvest(f,1);
        var record=Call(f.w,"CaptureFarm");
        var beds=(Array)Read(record,"beds");
        for(int i=3;i<7;i++){
            var b=beds.GetValue(i);
            b.GetType().GetField("kind").SetValue(b,1);
            b.GetType().GetField("phase").SetValue(b,Enum.Parse(Read(b,"phase").GetType(),"Ripe"));
        }
        f.state.GetType().GetMethod("Restore",flags).Invoke(f.state,new[]{record});
        Assert.IsTrue((bool)Call(f.w,"SaveNow"));
        Call(f.pilot,"Disconnect");
        yield return OpenCoast(false);
        Call(Watch,"ContinueFarm");
        f=new Hands();
        var target=f.Bed(3).position;
        Assert.AreEqual(7,f.Land);
        Assert.Less(Mathf.Abs(f.Bed(6).position.z-target.z),.01f);
        Assert.Greater(Mathf.Abs(f.Bed(4).position.z-target.z),2);
        f.Stand(target+new Vector3(1.30f,0,-.24f),target+Vector3.up*.475f);
        for(int i=0;i<40;i++)yield return null;
        Assert.AreEqual(3,Read(f.j,"Row"));
        Assert.AreEqual("Reap",Read(f.j,"Task").ToString());
        var rows=(Array)Read(Read(f.state,"farm"),"rows");
        var plants=(Array)Read(f.w,"plants");
        var block=new MaterialPropertyBlock();
        var bend=new float[7];
        int before=(int)Read(f.w,"DayYield");
        f.down=true;
        for(int t=0;t<49 && (int)Read(f.w,"DayYield")==before;t++){
            yield return null;
            for(int i=3;i<7;i++){
                ((Component)plants.GetValue(i)).GetComponent<Renderer>().GetPropertyBlock(block);
                bend[i]=Mathf.Max(bend[i],block.GetVector("_Sheaf").w);
            }
        }
        f.down=false;
        Assert.Greater((int)Read(f.w,"DayYield"),before);
        for(int i=3;i<7;i++){
            bool same=Mathf.Abs(f.Bed(i).position.z-target.z)<.01f;
            Assert.AreEqual(same?"Ground":"Ripe",Read(rows.GetValue(i),"Phase").ToString(),"harvest "+i);
            if(same)Assert.Greater(bend[i],.8f,"unmoved stems "+i);
            else Assert.AreEqual(0,bend[i],"bent a plant in the next row "+i);
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactSurfCarriesThrownWoodBackToShore()
    {
        yield return OpenCoast();
        var f=new Hands();
        Time.captureDeltaTime=1f/60;
        var first=f.Elm(0).position;
        f.Stand(first-Vector3.forward*1.3f,first+Vector3.up*.86f);
        yield return f.Tap("Digit2");
        f.down=true;
        for(int n=0;n<275 && f.Timber.Count==0;n++)yield return null;
        f.down=false;
        Assert.AreEqual(3,f.Timber.Count);
        var grip=Read(f.axe,"Grip");
        var log=f.Timber[2];
        var body=(Rigidbody)Read(log,"Body");
        var beach=new Vector3(21.75f,-.18f,-18.56f);
        var dir=Vector3.right+Vector3.up*.61f;
        f.Stand(beach,beach+dir+Vector3.up*1.56f);
        for(int n=0;n<45;n++)yield return null;
        // Set up a carried object after moving the player to the shoreline.
        // From release onwards only the normal controls and PhysX move it.
        Call(grip,"Take",log);
        body.position=f.eye.position+dir*.87f;
        for(int i=0;i<40;i++)yield return null;
        Assert.AreSame(log,Read(grip,"Held"));
        f.down=true;yield return null;f.down=false;yield return null;
        Assert.IsNull(grip.GetType().GetProperty("Held").GetValue(grip));
        var sea=GameObject.Find("Eastern sea").GetComponent<Renderer>();
        var bed=GameObject.Find("Crossroads").GetComponent<MeshCollider>();
        float far=0;
        for(int i=0;i<880;i++){
            yield return null;
            far=Mathf.Max(far,body.position.x);
            Assert.Greater(body.position.y,sea.bounds.center.y-.72f,"fell under the water");
            if(i==200){
                Assert.Less(Mathf.Abs(body.position.y-sea.bounds.center.y),.07f);
                Assert.AreEqual(3,((Array)Read(Call(f.w,"CaptureFarm"),"logs")).Length);
                Assert.IsTrue((bool)Call(f.w,"SaveNow"));
            }
        }
        Assert.Greater(far,bed.bounds.max.x,"object never crossed the seabed edge");
        Assert.Less(body.position.x,far-3);
        Assert.IsTrue(bed.Raycast(new Ray(body.position+Vector3.up*2,Vector3.down),out var bottom,4));
        Assert.Greater(bottom.point.y,sea.bounds.center.y-.29f);
        Assert.AreEqual(3,((Array)Read(Call(f.w,"CaptureFarm"),"logs")).Length);
        Assert.IsTrue((bool)Call(f.w,"SaveNow"));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactCoastIsBoundedByWaterNotHeadlands()
    {
        yield return OpenCoast();
        var f=new Hands();
        Time.captureDeltaTime=1f/48;
        var east=((Transform[])Read(f.w,"raidEntrances"))[1].parent;
        var ridge=east.Find("Pass 1").GetComponent<MeshCollider>();
        var ground=east.parent.Find("Crossroads").GetComponent<MeshCollider>();
        float tide=east.parent.Find("Eastern sea").GetComponent<Renderer>().bounds.center.y;
        Vector3 Below(MeshCollider mesh,Vector3 point){
            Assert.IsTrue(mesh.Raycast(new Ray(point+Vector3.up*9,Vector3.down),out var h,15),"missing beach");
            return h.point;
        }
        void OnShore(){
            var sand=Below(ground,f.body.position);
            Assert.GreaterOrEqual(sand.y,tide-.11f,"walked out to sea");
            Assert.Less(sand.y,tide+.07f,"blocked on dry ground");
            Assert.Greater(f.body.position.y,tide-.12f,"fell through the beach");
        }
        IEnumerator Walk(Vector3 from,Vector3 dir,int jump,float distance){
            f.Stand(from,from+Vector3.up*1.33f+dir);
            for(int k=0;k<21;k++)yield return null;
            var start=f.body.position;
            Assert.Less(Vector3.ProjectOnPlane(start-from,Vector3.up).magnitude,.05f,"carried velocity into route");
            float highest=start.y;
            for(int i=0;i<100;i++){
                f.Key(i==jump?"Space":"W");
                yield return null;
                highest=Mathf.Max(highest,f.body.position.y);
            }
            f.Key("None");
            for(int i=0;i<14;i++)yield return null;
            if(jump>=0)Assert.Greater(highest,start.y+.92f,"jump stopped on ledge");
            Assert.Greater(Vector3.Dot(f.body.position-start,dir),distance,"invisible barrier");
            OnShore();
        }
        // The northern spur goes beyond the sand. The last foothold must
        // be the top of a real rock, with the water below it.
        var from=new Vector3(13.1f,1.05f,11.95f);
        f.Stand(from,from+Vector3.right+Vector3.up*1.32f);
        for(int k=0;k<25;k++)yield return null;
        f.Key("W");
        for(int k=0;k<112;k++)yield return null;
        f.Key("None");
        Assert.Greater(f.body.position.x,from.x+5.45f);
        Assert.Greater(f.body.position.y,.2f);
        Assert.Less(Below(ground,f.body.position).y,tide-.2f);
        // Let the real controller brake before resetting to the next start.
        for(int i=0;i<14;i++)yield return null;
        // At the inside bend the capsule used to meet a box while its
        // centre was still on dry sand. The sea now limits this run too.
        yield return Walk(new Vector3(12.41f,.02f,2.4f),Vector3.right,-1,1.65f);
        var ledge=Below(ridge,east.TransformPoint(6.88f,0,12.63f));
        yield return Walk(ledge+Vector3.up*.025f,-east.right,4,6);
        yield return Walk(new Vector3(18.84f,.02f,-16.65f),Vector3.back,-1,4.8f);
        yield return Walk(new Vector3(18.3f,.02f,-19.9f),Vector3.right,21,3);
        Call(f.state,"CallDusk");Call(f.state,"Tick",7f);
        yield return null;
        Assert.IsTrue((bool)Call(f.w,"Dodge",Vector3.right));
        for(int i=0;i<25;i++)yield return null;
        OnShore();
        var start=f.body.position;
        f.Key("S");
        for(int i=0;i<27;i++)yield return null;
        f.Key("None");
        Assert.Less(f.body.position.x,start.x-.85f,"could not leave the water");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactLastTreeAndLogsStayUsable()
    {
        yield return OpenCoast();
        var f=new Hands();
        var trees=new Transform[6];
        var beds=new Transform[6];
        var originalTrees=new Vector3[6];
        var originalBeds=new Vector3[6];
        for(int i=0;i<6;i++){
            trees[i]=f.Elm(i);
            beds[i]=f.Bed(3+i);
            originalTrees[i]=trees[i].position;
            originalBeds[i]=beds[i].position;
        }
        yield return f.Tap("Digit2");
        var order=new[]{2,5,3,0,4,1};
        for(int i=0;i<order.Length;i++){
            var tree=trees[order[i]];
            var point=tree.position+Vector3.up*.86f;
            f.Stand(tree.position-Vector3.forward*1.17f,point);
            if(i==0){
                // A swing may also start wide and come onto the trunk in time.
                f.Aim(f.eye.position+Vector3.right);
                f.down=true;yield return null;
                f.down=false;yield return null;
                Assert.IsTrue((bool)Read(f.axe,"Busy"));
                f.Aim(point);
                for(int k=0;k<36 && (bool)Read(f.axe,"Busy");k++)yield return null;
                Assert.AreEqual(1,f.Cuts);
            }
            for(int k=i==0?1:0;k<5;k++)yield return f.Blow();
            Assert.IsFalse(tree.gameObject.activeInHierarchy);
            Assert.AreSame(beds[order[i]],f.Bed(i+3));
            Assert.AreEqual(i+4,f.Land);
            Assert.AreEqual(3*(i+1),f.Timber.Count);
        }
        yield return f.Tap("Digit3");
        yield return f.Tap("Digit2");
        yield return f.Blow();
        Assert.AreEqual(9,f.Land);
        Assert.AreEqual(18,f.Timber.Count);
        Assert.AreEqual(0,((Array)Read(Call(f.w,"CaptureFarm"),"cuts")).Length);
        Assert.IsTrue((bool)Call(f.w,"SaveNow"));
        Call(f.pilot,"Disconnect");
        yield return OpenCoast(false);
        Call(Watch,"ContinueFarm");
        f=new Hands();
        for(int k=0;k<120;k++)yield return null;
        Assert.AreEqual(18,Read(Call(f.w,"CaptureFarm"),"wood"));
        Assert.AreEqual(18,f.Timber.Count);
        for(int i=0;i<order.Length;i++){
            // The bed starts 98.6 cm in front of the stump. Compare each
            // object with its own authored location when testing a reload.
            Assert.Less(Vector3.Distance(originalTrees[order[i]],f.Elm(i).position),.0001f);
            Assert.Less(Vector3.Distance(originalBeds[order[i]],f.Bed(i+3).position),.0001f);
            Assert.IsFalse(f.Elm(i).gameObject.activeInHierarchy);
            for(int k=0;k<3;k++){
                var log=((Component)f.Timber[i*3+k]).transform;
                Assert.Less(Vector3.Distance(f.Elm(i).position,log.position),.86f,"pile shifted");
            }
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FieldContactAxeTracksEachFaceAndCanMiss()
    {
        yield return OpenCoast();
        var f=new Hands();
        var tree=f.Elm(4);var other=f.Elm(0);
        var plot=f.Bed(7);
        Vector3 root=tree.position,target=root+Vector3.up*.53f;
        f.Stand(root+Vector3.forward*1.16f,target);
        yield return f.Tap("Digit2");
        Assert.IsTrue((bool)Read(f.w,"Axing"));
        yield return f.Blow(true);
        Assert.AreEqual(0,f.Cuts);
        yield return f.Blow();
        Assert.AreEqual(0,f.Cuts);
        f.Aim(target);
        yield return f.Blow();
        Assert.AreEqual(1,f.Cuts);
        f.Stand(root-Vector3.forward*1.16f,target);
        yield return f.Blow();
        Assert.AreEqual(2,f.Cuts);
        var rec=Call(f.w,"CaptureFarm");
        var cuts=(Array)Read(rec,"cuts");
        Assert.AreEqual(2,cuts.Length);
        Assert.Greater(Vector3.Distance((Vector3)Read(cuts.GetValue(0),"point"),(Vector3)Read(cuts.GetValue(1),"point")),.6f);
        yield return f.Tap("Digit3");
        f.down=true;yield return null;yield return null;f.down=false;
        for(int i=0;i<33;i++)yield return null;
        Assert.IsTrue(((string)Read(f.w,"Message")).Contains("벌목 도끼"),"combat axe did not rebound");
        Assert.AreEqual(2,((Array)Read(Call(f.w,"CaptureFarm"),"cuts")).Length);
        yield return f.Tap("Digit2");
        f.Stand(other.position-Vector3.forward*1.22f,other.position+Vector3.up*.82f);
        yield return f.Blow();
        Assert.AreEqual(1,f.Cuts);
        target=root+Vector3.up*1.07f;
        f.Stand(root-Vector3.right*.82f,target);
        yield return f.Blow();Assert.AreEqual(3,f.Cuts);
        f.Stand(root+Vector3.right*.82f,target);
        yield return f.Blow();Assert.AreEqual(4,f.Cuts);
        f.Stand(root-Vector3.forward*1.23f,target);
        yield return null;
        var stood=f.body.position;
        yield return f.Blow();
        for(int i=0;i<120;i++)yield return null;
        Assert.Less(Vector3.Distance(f.body.position,stood),.05f);
        Assert.AreEqual(4,f.Land);
        Assert.IsFalse(tree.gameObject.activeInHierarchy);
        Assert.IsTrue(plot.gameObject.activeInHierarchy && other.gameObject.activeInHierarchy);
        Assert.AreSame(plot,f.Bed(3));
        Assert.AreEqual(3,f.Timber.Count,"logs disappeared or branches scattered");
        foreach(Component p in f.Timber){
            Assert.AreEqual("Log",Read(p,"Type").ToString());
            Assert.Less(Vector3.Distance(root,p.transform.position),.84f,"pile rolled away");
        }
        Assert.IsTrue((bool)Call(f.w,"SaveNow"));
        Call(f.pilot,"Disconnect");
        yield return OpenCoast(false);
        Call(Watch,"ContinueFarm");
        f=new Hands();
        Assert.Less(Vector3.Distance(root,f.Elm(0).position),.01f);
        Assert.IsFalse(f.Elm(0).gameObject.activeInHierarchy);
        Assert.AreEqual(3,f.Timber.Count);
        Assert.AreEqual(3,Read(Call(f.w,"CaptureFarm"),"wood"));
        Assert.AreEqual(1,((Array)Read(Call(f.w,"CaptureFarm"),"cuts")).Length);
        var top=((Component)f.Timber[2]).transform;
        f.Stand(root-Vector3.forward*1.22f,top.position);
        yield return f.Tap("E");
        for(int i=0;i<15;i++)yield return null;
        Assert.AreSame(f.Timber[2],Read(Read(f.axe,"Grip"),"Held"));
        Assert.Greater(top.position.y,.74f);
        // A carried log is above the ground and has gravity disabled. After
        // loading it must settle under gravity instead of sleeping in midair.
        float lifted=top.position.y;
        Assert.IsTrue((bool)Call(f.w,"SaveNow"));
        Call(f.pilot,"Disconnect");
        yield return OpenCoast(false);
        Call(Watch,"ContinueFarm");
        f=new Hands();
        Assert.AreEqual(3,f.Timber.Count);
        top=((Component)f.Timber[2]).transform;
        for(int i=0;i<109;i++)yield return null;
        Assert.Less(top.position.y,lifted-.25f);
        Assert.Greater(top.position.y,0);
        Assert.AreEqual(3,Read(Call(f.w,"CaptureFarm"),"wood"));
        LogAssert.NoUnexpectedReceived();
    }
}
#endif
