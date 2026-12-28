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
        yield return Open();
        Inspect("ExitFarm",Watch);
        // The paused scene reloads asynchronously. Editor frame rates vary widely.
        double deadline=Time.realtimeSinceStartupAsDouble+10;
        object title;
        do
        {
            yield return null;
            title=Watch;
            if(title!=null && (bool)Read(title,"AtTitle"))break;
        }while(Time.realtimeSinceStartupAsDouble<deadline);
        Assert.NotNull(title,"Farm scene did not reload");
        Assert.IsTrue((bool)Read(title,"AtTitle"),"The save did not return to the title screen");
        Call(title,"ContinueFarm");
        Assert.IsFalse((bool)Read(title,"AtTitle"));
        Assert.Greater((int)Read(Read(title,"State"),"Total"),0);
    }
}
#endif
