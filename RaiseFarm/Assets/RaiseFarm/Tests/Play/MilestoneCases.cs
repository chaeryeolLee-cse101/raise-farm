#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator TwentyAchievementsHaveDistinctRulesNotifyAndPersist()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("AllMilestones",Watch);
        yield return Open(false);Call(Watch,"ContinueFarm");Assert.AreEqual(20,Read(Watch,"MedalCount"));
        yield return Open();Assert.AreEqual(20,Read(Watch,"MedalCount"));Assert.AreEqual("",Read(Watch,"NewMedal"));
    }
}
#endif
