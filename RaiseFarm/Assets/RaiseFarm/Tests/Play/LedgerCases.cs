#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator LedgerKeepsThreeTotalsAcrossDaysAndReload()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("ReadLedger",Watch,true);
        yield return Open(false);Call(Watch,"ContinueFarm");Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("ReadLedger",Watch,false);
        yield return Open();Assert.AreEqual(0,Read(Read(Watch,"State"),"TotalDefeats"));
    }
}
#endif
