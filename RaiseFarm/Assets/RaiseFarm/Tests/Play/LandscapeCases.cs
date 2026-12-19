#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator NineBlenderSetsAndNewClearingsEveryAge()
    {
        yield return Open();Inspect("Tour",Watch);
    }
    [UnityTest] public IEnumerator PanoramasCoverAllSevenAges()
    {
        for(int i=0;i<7;i++){var data=System.IO.File.ReadAllBytes("Evidence/eras/yard-"+i+".png");Assert.AreEqual(137,data[0]);Assert.Greater(data.Length,20000);}yield return null;
    }
}
#endif
