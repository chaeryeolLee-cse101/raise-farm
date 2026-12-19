#if UNITY_EDITOR
using NUnit.Framework;
using System.Collections;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
public partial class LiveFarm
{
    static IEnumerator VerifyAge(int index)
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.NotNull(Watch);
        Call(Watch,"CheckInvention",index);
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator FiveStoneFirePitAndSpear()=>VerifyAge(0);
    [UnityTest] public IEnumerator FiveBronzeBellGrainAndShield()=>VerifyAge(1);
    [UnityTest] public IEnumerator FiveIronPloughAndGuardBreak()=>VerifyAge(2);
    [UnityTest] public IEnumerator FiveBoltsSluiceMoatAndRam()=>VerifyAge(3);
    [UnityTest] public IEnumerator FivePowderDrillReloadAndBlast()=>VerifyAge(4);
}
#endif
