#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator LessonsFollowWorkOnlyThenRetire()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("FirstNight",Watch);yield return Open();Assert.AreEqual(5,Read(Watch,"Lesson"));
    }
    [UnityTest] public IEnumerator SkipFirstDaySurvivesRestart()
    {
        yield return Open();Call(Watch,"SkipGuide");yield return Open();Assert.AreEqual(5,Read(Watch,"Lesson"));
    }
    [UnityTest] public IEnumerator EscapeStopsClockAndShowsControls()
    {
        yield return Open();Pilot(Watch,"Idle");yield return (IEnumerator)Inspect("PauseVisit",Watch);
    }
    [UnityTest] public IEnumerator OptionsAffectSceneAndPersist()
    {
        yield return Open();Inspect("Tune",Watch);yield return Open(false);Call(Watch,"ContinueFarm");Inspect("Tuning",Watch);
    }
    [UnityTest] public IEnumerator LeaveToTitleSaves()
    {
        yield return Open();Inspect("ExitFarm",Watch);for(int t=0;t<150;t++){yield return null;if(Watch!=null && (bool)Read(Watch,"AtTitle"))break;}Assert.IsTrue((bool)Read(Watch,"AtTitle"));Call(Watch,"ContinueFarm");Assert.Greater((int)Read(Read(Watch,"State"),"Total"),0);
    }
}
#endif
