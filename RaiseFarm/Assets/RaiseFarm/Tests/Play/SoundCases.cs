#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator EventPlaybackAndChangingScore()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("SoundCheck",Watch);
    }
}
#endif
