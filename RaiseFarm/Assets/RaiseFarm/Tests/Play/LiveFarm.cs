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
    const string Path="Assets/RaiseFarm/Scenes/HearthWatch.unity";
    static Type Forest(string type)=>Type.GetType("RaiseFarm.Forest."+type+", Assembly-CSharp",true);
    static object Read(object o,string name)=>o.GetType().GetProperty(name)?.GetValue(o)??o.GetType().GetField(name).GetValue(o);
    static object Watch=>UnityEngine.Object.FindFirstObjectByType(Forest("FarmWatch"));
    [SetUp] public void IsolateSaveFiles()
    {
        Forest("FarmArchive").GetField("Session").SetValue(null,"Temp/LiveFarm-"+Guid.NewGuid().ToString("N"));
    }
    static IEnumerator Open(bool fresh=true)
    {
        Time.timeScale=1;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.NotNull(Watch);
        if(fresh)Call(Watch,"NewFarm");
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;Time.captureDeltaTime=0;
        if(Watch is Component w && w && w.GetComponent(Forest("FarmPilot")) is Component b)Call(b,"Disconnect");
        yield return null;
    }
    [UnityTest] public IEnumerator RealFarmLoadsWatchAndSharesField()
    {
        yield return Open();
        var w=Watch;
        var state=Read(w,"State");
        Assert.AreSame(Read(Read(w,"J"),"Rules"),Read(state,"farm"));
        Assert.AreEqual(108f,Read(Read(w,"data"),"daySeconds"));
        Assert.AreEqual(38f,Read(Read(w,"data"),"nightSeconds"));
        Assert.AreEqual(7,((Array)Read(Read(w,"data"),"ages")).Length);
        Assert.IsTrue(((Transform)Read(w,"depot")).gameObject.activeInHierarchy);
        LogAssert.NoUnexpectedReceived();
    }
}
#endif
