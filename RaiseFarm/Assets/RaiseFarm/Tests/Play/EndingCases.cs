#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator TrueCampaignFromTitleToLastRaid()
    {
        yield return Open(false);
        yield return (IEnumerator)Inspect("Campaign",Watch);
    }
    [UnityTest] public IEnumerator EndlessRecordAndEscalation()
    {
        yield return Open();
        Inspect("SurviveAgain",Watch);
        yield return Open(false);
        Assert.AreEqual(2,Read(Watch,"Best"));
        Call(Watch,"ContinueFarm");
        Inspect("VerifyEndless",Watch);
    }
}
#endif
