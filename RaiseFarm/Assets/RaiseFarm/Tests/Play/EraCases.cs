#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator EvolutionStopsTimeIsSkippableAndListsUnlocks()
    {
        yield return Open();
        yield return (IEnumerator)Inspect("ShowProof",Watch);
    }
    [UnityTest] public IEnumerator EveryEraUsesDistinctLiveAssets()
    {
        yield return Open();
        Inspect("AssetsInScene",Watch);
    }
    [UnityTest] public IEnumerator ThreeMiddayViewsChangeByAtLeastAQuarter()
    {
        yield return Open();Inspect("CompareViews");
    }
}
#endif
