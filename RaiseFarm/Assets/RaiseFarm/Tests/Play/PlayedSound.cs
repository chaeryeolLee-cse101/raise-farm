#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator PlayedAllEighteenCuesAndBothThemesInOneCampaign()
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
        Assert.Greater(counts["score.daySamples"],0);
        Assert.Greater(counts["score.nightSamples"],0);
        Assert.AreEqual(18,counts["audio.cuesWithPlayback"]);
        foreach(string tag in new[]{"dig","seed","cover","water","harvest","chop","build","era","warning","night",
            "attack","block","parry","hit","defeat","dodge","dawn","reward"})
            Assert.Greater(counts["audio.samples."+tag],0,tag);
        Assert.IsTrue(Array.Exists(session,line=>line.EndsWith(",block")));
        Assert.IsTrue(Array.Exists(session,line=>line.EndsWith(",parry")));
        yield return null;
    }
}
#endif
