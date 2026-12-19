#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator PadStartsNavigatesFarmsAndLooks()
    {
        yield return Open(false);Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("PadFarm",Watch);
    }
    [UnityTest] public IEnumerator PadBuildsFightsAndChooses()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("PadFight",Watch);
    }
}
#endif
