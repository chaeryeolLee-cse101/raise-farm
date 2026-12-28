#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator DistinctGrainExactPaymentLevelsAndChoices()
    {
        yield return OpenCoast();
        Call(Watch,"CheckWorkshop");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator CraftedWeaponsSurviveAdvancementAndReload()
    {
        yield return OpenCoast();
        var original=Call(Watch,"HoldWorkshopGoods",false);
        yield return OpenCoast(false);
        Assert.AreEqual(original,Call(Watch,"HoldWorkshopGoods",true));
        LogAssert.NoUnexpectedReceived();
    }
}
#endif
