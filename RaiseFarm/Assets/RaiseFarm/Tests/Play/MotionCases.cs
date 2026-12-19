#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator TravelMatchesPlantedFeetAtWalkFlankAndRun()
    {
        yield return Open();Inspect("Paces",Watch);
    }
    [UnityTest] public IEnumerator NoBindPoseTurnSnapsOrMissingHitAndFall()
    {
        yield return Open();Inspect("React",Watch);
    }
}
#endif
