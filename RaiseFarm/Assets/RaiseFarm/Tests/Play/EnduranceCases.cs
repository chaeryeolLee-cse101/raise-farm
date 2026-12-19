#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator EveryReferenceAndShaderSurvivesAllAges()
    {
        yield return Open();Inspect("AuditScene",Watch);
    }
    [UnityTest] public IEnumerator ThirtyDaysBothWithAndWithoutTenReloads()
    {
        yield return Open();Inspect("MeasureEndurance");
    }
    [UnityTest] public IEnumerator WindowsReleaseRunsTwoMinutesAtFullHD()
    {
        yield return Open();Inspect("MeasureBuild");
    }
}
#endif
