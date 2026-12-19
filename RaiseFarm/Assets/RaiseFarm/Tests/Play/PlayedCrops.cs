#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator EachAgeCropPlantedAndReapedInOneCampaign()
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
        int position=1;
        for(int i=0;i<7;i++){
            Assert.Greater(counts["cultivar.age"+i],0);
            Assert.GreaterOrEqual(counts["reap.age"+i],counts["cultivar.age"+i]);
            int entry=Array.FindIndex(session,position,line=>line.EndsWith(",age-"+i));
            Assert.GreaterOrEqual(entry,position);
            position=Array.FindIndex(session,entry,line=>line.EndsWith(",crop-"+i));
            Assert.Greater(position,entry);
            Assert.AreEqual(i.ToString(),session[position].Split(',')[2]);
            Assert.Greater(int.Parse(session[position].Split(',')[6]),int.Parse(session[entry].Split(',')[6]));
        }
        Assert.Greater(counts["sky.rainWatered"],0);
        Assert.Greater(counts["trees.felled"],0);
        yield return null;
    }
}
#endif
