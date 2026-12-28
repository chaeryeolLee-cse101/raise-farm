#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator BranchBeforeBenchAndBronzeChoiceAtDusk()
    {
        yield return OpenCoast(false);
        var bot=((Component)Watch).gameObject.AddComponent(Forest("FarmPilot"));
        yield return (IEnumerator)Call(bot,"BronzeWorkshop",new object[]{null});
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator FirstDayFromHarvestToSpearKillUsingOnlyDevices()
    {
        yield return OpenCoast(false);
        var bot=((Component)Watch).gameObject.AddComponent(Forest("FarmPilot"));
        yield return (IEnumerator)Call(bot,"BenchDay",new object[]{null});
        LogAssert.NoUnexpectedReceived();
    }
}
#endif
