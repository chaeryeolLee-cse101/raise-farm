#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator DodgeParryShovePauseAndFeedback()
    {
        yield return Open();yield return (IEnumerator)Inspect("Reactions",Watch);
    }
    [UnityTest] public IEnumerator MatchedRaidsAndEnemyResponses()
    {
        yield return Open();Inspect("RaidProof",Watch);
    }
    [UnityTest] public IEnumerator FarmPaysForPalisadeAndSnare()
    {
        yield return Open();Inspect("Traps",Watch);
    }
}
#endif
