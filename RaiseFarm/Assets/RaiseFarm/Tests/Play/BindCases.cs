#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator RebindThroughPausePersistsAndOnlyNewKeyWorks()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("ChangeButton",Watch,true);
        yield return Open(false);Call(Watch,"ContinueFarm");Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("ChangeButton",Watch,false);
    }
}
#endif
