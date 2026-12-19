#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator FoughtWithTimedAndHeldGuardInOneCampaign()
    {
        var session=System.IO.File.ReadAllLines("Evidence/test_results/session.csv");
        var counts=new System.Collections.Generic.Dictionary<string,int>();
        foreach(var ln in System.IO.File.ReadAllLines("Evidence/test_results/usage.csv")){
            var cells=ln.Split(',');
            if(int.TryParse(cells[1], out var value))counts.Add(cells[0],value);
        }
        Assert.AreEqual(0,counts["session.errors"]);
        Assert.IsTrue(session[1].EndsWith(",empty-title") && session[session.Length-1].EndsWith(",stop"));
        Assert.IsTrue(counts["ending.shown"]>=1 && counts["save.fullReload"]>=1 && counts["endless.nights"]>0);
        foreach(string key in new[]{"combat.parries","guard.covered","combat.charges","combat.dodges","combat.shieldsBroken",
            "combat.weakHits","defence.palisades","defence.snares","combat.kills","audio.samples.block","audio.samples.parry"})
            Assert.Greater(counts[key],0,key);
        Assert.AreEqual(8,counts["motion.enemyKinds"]);
        int guards=Array.FindAll(session,line=>line.EndsWith(",block")).Length;
        int parries=Array.FindAll(session,line=>line.EndsWith(",parry")).Length;
        Assert.Greater(guards,0);
        Assert.Greater(parries,0);
        Assert.GreaterOrEqual(counts["combat.parries"],parries);
        yield return null;
    }
}
#endif
