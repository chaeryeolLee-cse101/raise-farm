#if UNITY_EDITOR
using System.Collections;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public partial class LiveFarm
{
    static IEnumerator WeaponCase(string method,params object[] args)
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Call(Watch,method,args);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator WalkingAndDuskRespectManualEquipment()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/RaiseFarm/Scenes/FiveSeasons.unity",new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        yield return (IEnumerator)Call(Watch,"CheckManualEquipment");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest] public IEnumerator MeleeGripTravelAndRecovery()=>WeaponCase("CheckGripPaths");
    [UnityTest] public IEnumerator ReplayCannotReplaceAnotherSave()=>WeaponCase("CheckReplayArchive");
    [UnityTest] public IEnumerator WeaponContactsAt30Hz()=>WeaponCase("CheckWeaponContact",30);
    [UnityTest] public IEnumerator WeaponContactsAt60Hz()=>WeaponCase("CheckWeaponContact",60);
    [UnityTest] public IEnumerator WeaponContactsAt120Hz()=>WeaponCase("CheckWeaponContact",120);
}
#endif
