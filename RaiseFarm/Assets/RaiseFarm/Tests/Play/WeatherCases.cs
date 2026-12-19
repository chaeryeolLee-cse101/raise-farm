#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator TailwindAddsGrainWithoutFreePoints()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("BreezeCrop",Watch);
    }
    [UnityTest] public IEnumerator DrizzleOnlyWatersCoveredBedsAndRestores()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("RainBed",Watch,true);
        yield return Open(false);Call(Watch,"ContinueFarm");Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("RainBed",Watch,false);
    }
}
#endif
