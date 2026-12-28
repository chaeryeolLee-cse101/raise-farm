#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator RoundSignalsPlayAtNightContactsWarningVictoryAndNewRecord()
    {
        yield return OpenCoast(false);
        yield return (IEnumerator)Call(Watch,"CheckRoundSignals",new object[]{null});
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator RoundHowlsFireRainRushAndLeader()
    {
        yield return OpenCoast();Call(Watch,"CheckVisitors");
    }
    [UnityTest] public IEnumerator RoundCalendarCoversOneHundredFarmsAndEighteenDays()
    {
        yield return OpenCoast();Call(Watch,"CheckRoundCalendar");
    }
    [UnityTest] public IEnumerator RoundStorageSurvivesSixWriteInterruptions()
    {
        yield return OpenCoast();Call(Watch,"CheckRoundStorage");
    }
    [UnityTest] public IEnumerator RoundSuddenStopKeepsDuskAndIdenticalEnemies()
    {
        yield return OpenCoast();
        var initial=Call(Watch,"RoundDusk",false);
        yield return OpenCoast(false);
        Assert.AreEqual(initial,Call(Watch,"RoundDusk",true));
    }
    [UnityTest] public IEnumerator RoundNightQuitAndBothDefeatsInvalidateEvenTheBackup()
    {
        yield return OpenCoast();Call(Watch,"NightQuitAndLoss",0);
        yield return OpenCoast(false);Call(Watch,"NightQuitAndLoss",1);
        yield return OpenCoast(false);Call(Watch,"NightQuitAndLoss",2);
        yield return OpenCoast(false);Assert.IsFalse((bool)Read(Watch,"HasContinue"));
    }
    [UnityTest] public IEnumerator RoundGiftsEveryThirdMorningThenTerminalGate()
    {
        yield return OpenCoast();Call(Watch,"CheckThreeDawns");
    }
    [UnityTest] public IEnumerator RoundBronzePikeBeatsBothMaxedAxesInAllFiftyMatchups()
    {
        yield return OpenCoast();Call(Watch,"CheckRoundDuel");
    }
    [UnityTest] public IEnumerator RoundBronzeFirstDayWithoutStoredMillet()
    {
        yield return OpenCoast(false);
        var bot=((UnityEngine.Component)Watch).gameObject.AddComponent(Forest("FarmPilot"));
        yield return (IEnumerator)Call(bot,"EmptyBronze",new object[]{null});
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator RoundBoarsRushEmptyFieldsOnceAndPitStopsLeaders()
    {
        yield return OpenCoast();
        Call(Watch,"CheckAnimalApproach");
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator RoundTorchNeedsLineOfSightAndExposesBearsBriefly()
    {
        yield return OpenCoast();Call(Watch,"CheckTorchAndCover");
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator RoundEnterFromLossStartsFreshWithProfileOnly()
    {
        yield return OpenCoast();
        var earlier=(UnityEngine.Component)Watch;
        var bot=earlier.gameObject.AddComponent(Forest("FarmPilot"));
        Call(bot,"Connect","Idle",516);
        Call(Watch,"InspectLoss");
        var key=bot.GetType().GetField("TestKey");
        key.SetValue(bot,System.Enum.Parse(key.FieldType,"Enter"));
        // Enter must be accepted by the next update. Waiting for disk I/O is
        // independent of the editor's frame rate while the results screen is paused.
        yield return null;
        var load=(UnityEngine.AsyncOperation)Read(earlier,"RestartLoad");
        Assert.NotNull(load,"Enter was not accepted on the next frame");
        yield return load;
        Assert.IsTrue(load.isDone);
        yield return null;yield return null;
        Assert.IsTrue(!earlier);
        Assert.NotNull(Watch);
        Call(Watch,"InspectFresh");
        LogAssert.NoUnexpectedReceived();
    }
    [UnityTest] public IEnumerator RoundResearchRedMoonAndExhaustedGifts()
    {
        yield return OpenCoast();Call(Watch,"CheckResearchAndRedMoon");
    }
}
#endif
