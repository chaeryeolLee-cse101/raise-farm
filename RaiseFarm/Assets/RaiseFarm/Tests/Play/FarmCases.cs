#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator SeasonalFarmActionsAndHints()
    {
        for(int i=0;i<7;i++){
            yield return Open();Inspect("FarmTechnique",Watch,i);
        }
    }
    [UnityTest] public IEnumerator EveryEraNeedsPlayerInput()
    {
        for(int i=0;i<7;i++){
            yield return Open();Inspect("ReadyIdle",Watch,i);
            var b=Pilot(Watch,"Idle");Time.captureDeltaTime=1f/50;Time.timeScale=8;
            for(int n=0;n<75;n++)yield return null;
            Assert.AreEqual(0,Read(b,"Presses"));Assert.AreEqual(0,Read(Watch,"DayYield"));
            Call(b,"Disconnect");Time.captureDeltaTime=0;Time.timeScale=1;
        }
    }
    [UnityTest] public IEnumerator AppendCultivarAtRuntime()
    {
        yield return Open();Inspect("AdditionalCrop",Watch);
    }
    [UnityTest] public IEnumerator HarvestPerDayAndPerInputRise()
    {
        yield return Open();Inspect("CompareYield");
    }
}
#endif
