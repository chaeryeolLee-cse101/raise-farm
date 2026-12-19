#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator PilotOnlyUsesTemporaryFocusSettingsAndRestores()
    {
        yield return Open(false);
        var system=Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem",true);
        var settings=system.GetProperty("settings");
        var original=settings.GetValue(null);
        var flags=((UnityEngine.Object)original).hideFlags;
        var pilot=Pilot(Watch,"Full");
        try{
            var scoped=settings.GetValue(null);
            Assert.AreNotSame(original,scoped);
            Assert.AreEqual("IgnoreFocus",Read(scoped,"backgroundBehavior").ToString());
            Assert.AreEqual("AllDeviceInputAlwaysGoesToGameView",Read(scoped,"editorInputBehaviorInPlayMode").ToString());
            for(int n=0;n<18;n++)yield return null;
            Assert.Greater((int)Read(pilot,"Frames"),0);
            Assert.IsFalse((bool)Read(Watch,"AtTitle"));
        }finally{Call(pilot,"Disconnect");}
        Assert.AreSame(original,settings.GetValue(null));
        Assert.AreEqual(flags,((UnityEngine.Object)original).hideFlags);
    }
}
#endif
