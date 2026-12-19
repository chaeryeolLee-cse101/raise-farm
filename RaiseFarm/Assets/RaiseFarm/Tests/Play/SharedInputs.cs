#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    static object Call(object o,string op,params object[] args)=>o.GetType().GetMethod(op).Invoke(o,args);
    static object Pilot(object w,string mode,int seed=225)
    {
        var b=((Component)w).gameObject.AddComponent(Forest("FarmPilot"));
        Call(b,"Connect",mode,seed);return b;
    }
    [UnityTest] public IEnumerator SameInputBotReplaysAndMatchesNormalSpeed()
    {
        int[] units=new int[4],presses=new int[4],score=new int[4];
        var times=new double[4];
        for(int pass=0;pass<4;pass++)
        {
            yield return Open();
            var w=Watch;var state=Read(w,"State");
            var b=Pilot(w,pass==3?"Idle":"Farm");
            Time.timeScale=pass==0?1:6;
            Time.captureDeltaTime=pass==0?0:1f/90;
            var start=Time.realtimeSinceStartupAsDouble;
            var from=(float)Read(state,"Remaining");
            while(from-(float)Read(state,"Remaining")<12){
                Assert.Less(Time.realtimeSinceStartupAsDouble-start,35,"No daylight progress");yield return null;
            }
            times[pass]=Time.realtimeSinceStartupAsDouble-start;
            units[pass]=(int)Read(w,"DayYield");presses[pass]=(int)Read(b,"Presses");score[pass]=(int)Read(state,"Score");
            Debug.Log($"replay {pass} units={units[pass]} presses={presses[pass]} score={score[pass]} elapsed={times[pass]:F3}");
            Time.timeScale=1;Time.captureDeltaTime=0;Call(b,"Disconnect");
        }
        Assert.Greater(units[0],0);Assert.Greater(units[1],0);
        Assert.LessOrEqual(Math.Abs(units[0]-units[1]),5,"At most one starting crop at the boundary");
        Assert.AreEqual((units[1],score[1],presses[1]),(units[2],score[2],presses[2]));
        Assert.AreEqual(0,units[3]);Assert.AreEqual(0,presses[3]);
        Assert.GreaterOrEqual(presses[1],3);
        Assert.Less(times[1],times[0]);
        var path="Evidence/test_results/replay.csv";
        if(!System.IO.File.Exists(path)){
           var csv="mode,seed,simSeconds,wallSeconds,grain,points,inputPresses\n";
           for(int k=0;k<4;k++)csv+=$"{new[]{"normal","fast1","fast2","idle"}[k]},225,12,{times[k]:F3},{units[k]},{score[k]},{presses[k]}\n";
           System.IO.File.WriteAllText(path,csv);
        }
    }
}
#endif
