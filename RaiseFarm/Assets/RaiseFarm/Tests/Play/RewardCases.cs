#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public partial class LiveFarm
{
    [UnityTest] public IEnumerator Reward00ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,0);
    }
    [UnityTest] public IEnumerator Reward01ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,1);
    }
    [UnityTest] public IEnumerator Reward02ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,2);
    }
    [UnityTest] public IEnumerator Reward03ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,3);
    }
    [UnityTest] public IEnumerator Reward04ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,4);
    }
    [UnityTest] public IEnumerator Reward05ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,5);
    }
    [UnityTest] public IEnumerator Reward06ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,6);
    }
    [UnityTest] public IEnumerator Reward07ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,7);
    }
    [UnityTest] public IEnumerator Reward08ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,8);
    }
    [UnityTest] public IEnumerator Reward09ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,9);
    }
    [UnityTest] public IEnumerator Reward10ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,10);
    }
    [UnityTest] public IEnumerator Reward11ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,11);
    }
    [UnityTest] public IEnumerator Reward12ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,12);
    }
    [UnityTest] public IEnumerator Reward13ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,13);
    }
    [UnityTest] public IEnumerator Reward14ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,14);
    }
    [UnityTest] public IEnumerator Reward15ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,15);
    }
    [UnityTest] public IEnumerator Reward16ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,16);
    }
    [UnityTest] public IEnumerator Reward17ChangesAnAction()
    {
        yield return Open(); Inspect("ProveChoice",Watch,17);
    }
    [UnityTest] public IEnumerator ThreeOptionsSaveAndRepeat()
    {
        yield return Open();
        Inspect("Offer",Watch);
        yield return Open(false);
        Call(Watch,"ContinueFarm");
        Inspect("RepeatAndGrant",Watch);
        yield return Open(false);
        Call(Watch,"ContinueFarm");
        Assert.AreEqual(1,((int[])Read(Read(Watch,"State"),"Rewards"))[12]);
    }
    [UnityTest] public IEnumerator NoBranchDominatesBoth()
    {
        yield return Open();Inspect("BranchTable");
    }
}
#endif
