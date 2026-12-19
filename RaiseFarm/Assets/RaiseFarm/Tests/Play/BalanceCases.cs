#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator ThirtyNightsByPolicyAndNoEraConsumesOverThirtyFivePercent()
    {
        yield return Open();Inspect("SeasonTable");
    }
}
#endif
