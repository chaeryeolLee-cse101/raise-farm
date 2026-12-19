#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    static object Inspect(string test,params object[] inputs)=>Forest("FieldInspection").GetMethod(test).Invoke(null,inputs);
    [UnityTest] public IEnumerator FullSceneArchiveEra0()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,0);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra1()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,1);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra2()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,2);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra3()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,3);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra4()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,4);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra5()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,5);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator FullSceneArchiveEra6()
    {
        yield return Open();
        var snapshot=Inspect("PrepareArchive",Watch,6);
        var previous=(Component)Watch;
        yield return Open(false);
        Assert.IsTrue(previous==null,"The original scene survived a reload");
        Inspect("CompareArchive",Watch,snapshot);
    }
    [UnityTest] public IEnumerator CorruptionFallsBackAndWarns()
    {
        yield return Open();
        Inspect("Corrupt",Watch);
        yield return Open(false);
        Assert.AreEqual(false,Read(Watch,"HasContinue"));
        StringAssert.Contains("손상",(string)Read(Watch,"ArchiveHint"));
        Call(Watch,"NewFarm");
        Assert.AreEqual(1,Read(Read(Watch,"State"),"Day"));
    }
    [UnityTest] public IEnumerator ReadLegacyAndInterruptedWrite()
    {
        yield return Open();
        Inspect("Legacy",Watch);
    }
    [UnityTest] public IEnumerator DawnAdvanceQuitAndNightRollback()
    {
        yield return Open();
        Inspect("ArchiveTimes",Watch);
        yield return Open(false);
        Call(Watch,"ContinueFarm");
        Assert.AreEqual(2,Read(Read(Watch,"State"),"Day"));
        Assert.AreEqual(108f,Read(Read(Watch,"State"),"Remaining"));
    }
    [UnityTest] public IEnumerator NewGameRequiresConfirmation()
    {
        yield return Open(false);
        var w=Watch;Assert.AreEqual(true,Read(w,"AtTitle"));
        Call(w,"ChooseTitle",1);Assert.AreEqual(true,Read(w,"ConfirmNew"));
        Call(w,"ChooseTitle",2);Assert.AreEqual(false,Read(w,"ConfirmNew"));
        Assert.AreEqual(true,Read(w,"AtTitle"));
        Call(w,"ChooseTitle",1);Call(w,"ChooseTitle",0);
        Assert.AreEqual(false,Read(w,"AtTitle"));
    }
}
#endif
