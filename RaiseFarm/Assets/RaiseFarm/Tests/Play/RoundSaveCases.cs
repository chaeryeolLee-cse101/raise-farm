#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    static IEnumerator OpenCoast(bool start=true)
    {
        Time.timeScale=1;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.NotNull(Watch);
        Assert.IsTrue((bool)Read(Read(Watch,"data"),"Five"));
        if(start)Call(Watch,"NewFarm");
    }

    [UnityTest] public IEnumerator CoastalSlotUsesPlayerFolderAndReloadsFromDisk()
    {
        var a=Forest("FarmArchive");
        var session=a.GetField("Session");
        var previous=session.GetValue(null);
        try{
            session.SetValue(null,null);
            var actual=(string)a.GetProperty("MainFile").GetValue(null);
            Assert.AreEqual(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.persistentDataPath,"Saves","farm.json")),
                System.IO.Path.GetFullPath(actual));
        }finally{session.SetValue(null,previous);}
        yield return OpenCoast();
        var w=Watch;
        var state=Read(w,"State");
        Call(state,"Tick",13.25f);
        var remaining=(float)Read(state,"Remaining");
        Assert.IsTrue((bool)Call(w,"SaveNow"));
        var path=(string)a.GetMethod("SlotPath").Invoke(null,new[]{Read(w,"data")});
        Assert.IsTrue(File.Exists(path));
        Assert.AreEqual(System.IO.Path.GetFullPath((string)previous),System.IO.Path.GetDirectoryName(path));
        yield return OpenCoast(false);
        Assert.IsTrue((bool)Read(Watch,"HasContinue"));
        Call(Watch,"ContinueFarm");
        Assert.AreEqual(remaining,(float)Read(Read(Watch,"State"),"Remaining"),.01f);
        Assert.IsFalse((bool)Read(Watch,"AtTitle"));
    }
}
#endif
