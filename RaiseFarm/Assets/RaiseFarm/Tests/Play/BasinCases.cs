#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator ThrownSpearFallsClearOfTheBeachRocks()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        var w=(Component)Watch;
        var pilot=Pilot(w,"Idle");
        try{
            Time.captureDeltaTime=1f/60;
            Call(w,"NewFarm");
            Call(w,"PrepareTestWeapon",1);
            Call(w,"SelectArm",1);
            var side=((Transform[])Read(w,"raidEntrances"))[1].parent;
            var body=w.GetComponent<CharacterController>();
            body.enabled=false;
            w.transform.position=side.TransformPoint(4,0,7.7f);
            body.enabled=true;
            var gaze=w.GetComponentInChildren<Camera>().transform;
            Call(Read(Read(w,"J"),"Player"),"Face",side.TransformPoint(4,1.23f,12.8f)-gaze.position);
            Physics.SyncTransforms();
            for(int i=0;i<17;i++)yield return null;
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            w.GetType().GetMethod("Wield",flags).Invoke(w,new object[]{1f/60,true,false});
            for(int i=0;i<126;i++)yield return null;
            Assert.IsTrue((bool)Read(w,"SpearLanded"));
            Assert.IsTrue((bool)w.GetType().GetField("ricochet",flags).GetValue(w));
            var cast=GameObject.Find("Thrown spear").GetComponent<MeshFilter>();
            var ext=cast.sharedMesh.bounds;
            Vector3 At(float y)=>cast.transform.TransformPoint(Vector3.up*y);
            var head=At(ext.max.y);var butt=At(ext.min.y);
            Assert.That(head.y,Is.InRange(.015f,.065f));
            Assert.That(butt.y,Is.InRange(.01f,.058f));
            Assert.IsFalse(Physics.Linecast(butt,head),"shaft intersects the beach");
        }finally{
            Time.captureDeltaTime=0;
            Call(pilot,"Disconnect");
        }
    }

    [UnityTest] public IEnumerator FourHiddenApproachesReachTheGranaryBeforeAndAfterClearing()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        var watch=(Component)Watch;
        Assert.AreEqual(CameraClearFlags.Skybox,watch.GetComponentInChildren<Camera>().clearFlags);
        Assert.IsNotNull(RenderSettings.skybox);
        var depot=(Transform)Read(watch,"depot");
        var doors=(Transform[])Read(watch,"raidEntrances");
        Assert.AreEqual(4,doors.Length);
        var sea=GameObject.Find("Eastern sea").GetComponent<MeshRenderer>();
        var surf=(AudioSource)Read(watch,"shoreBreak");
        Assert.IsTrue(surf.loop && surf.clip && surf.spatialBlend==1);
        Assert.IsTrue(sea.enabled && sea.sharedMaterial.shader.isSupported);
        Assert.Greater(sea.bounds.max.x-depot.position.x,90f);
        var shoreEye=depot.position+new Vector3(12.8f,1.6f,0);
        Assert.Greater(Vector3.Distance(doors[1].position,depot.position),21);
        var bed=GameObject.Find("Crossroads").GetComponent<MeshCollider>();
        var stones=GameObject.Find("Wet shingle").GetComponent<MeshFilter>();
        var vertices=stones.sharedMesh.vertices;
        const int stride=126;
        Assert.AreEqual(520*stride,vertices.Length);
        for(int start=0;start<vertices.Length;start+=stride){
            var bounds=new Bounds(vertices[start],Vector3.zero);
            for(int n=1;n<stride;n++)bounds.Encapsulate(vertices[start+n]);
            var p=stones.transform.TransformPoint(bounds.center);
            Assert.IsTrue(bed.Raycast(new Ray(p+Vector3.up*3,Vector3.down),out var hit,6));
            Assert.Less(p.y-bounds.extents.y,hit.point.y,"floating pebble "+start/stride);
            Assert.Greater(p.y+bounds.extents.y,hit.point.y,"buried pebble "+start/stride);
        }
        Assert.IsTrue(Physics.Raycast(shoreEye,Vector3.right,out var edge,6f));
        Assert.That(edge.distance,Is.GreaterThan(3f));
        StringAssert.StartsWith("Surf ",edge.collider.name);
        // Walk through the pennants on both sides of the beach path.
        foreach(var heading in new[]{-.12f,.12f})
            Assert.IsFalse(Physics.Raycast(shoreEye,new Vector3(1,0,heading),3f));
        var trees=(Array)Read(Read(watch,"J"),"grove");
        for(int i=0;i<6;i++){
            var crown=(Transform)Read(trees.GetValue(i),"crown");
            Assert.IsTrue(crown.gameObject.activeInHierarchy);
            Assert.IsTrue(crown.Find("Olive sprays "+i).GetComponent<MeshRenderer>().enabled);
        }
        var map=Activator.CreateInstance(Forest("WatchPath"));
        Assert.IsNull(GameObject.Find("Forest edge"));
        Assert.NotNull(watch.transform.Find("Pass wind").GetComponent<AudioSource>().clip);
        for(int land=3;land<=9;land++){
            if(land>3)((Component)trees.GetValue(land-4)).gameObject.SetActive(false);
            Physics.SyncTransforms();
            Call(map,"Map",depot,watch.GetComponent<CharacterController>(),doors);
            Vector3 Point(int cell)=>(Vector3)Call(map,"Point",cell);
            for(int side=0;side<4;side++){
                for(int seed=0;seed<9;seed++){
                    var cell=(int)Call(map,"Spawn",seed,side);
                    var p=Point(cell);
                    Assert.Less(Vector3.Distance(p,doors[side].position),.91f,"pass "+side+" spawn");
                    var chest=depot.position+Vector3.up*1.6f;
                    Assert.IsTrue(Physics.Linecast(chest,p+Vector3.up*1.35f),"visible arrival "+side);
                    bool crossed=false;
                    for(int hop=0;hop<64 && Vector3.Distance(p,depot.position)>1;hop++){
                        cell=(int)Call(map,"Next",cell);
                        Assert.GreaterOrEqual(cell,0);
                        var next=Point(cell);
                        Assert.IsTrue((bool)Call(map,"Passable",p,next),"blocked "+side+" "+p+" to "+next);
                        p=next;
                        var local=doors[side].parent.InverseTransformPoint(p);
                        if(Mathf.Abs(local.z-9.6f)<.25f && Mathf.Abs(local.x)<1.95f)crossed=true;
                    }
                    Assert.IsTrue(crossed,"bypassed flags "+side);
                    Assert.LessOrEqual(Vector3.Distance(p,depot.position),1);
                }
            }
        }
        LogAssert.NoUnexpectedReceived();
    }
}
#endif
