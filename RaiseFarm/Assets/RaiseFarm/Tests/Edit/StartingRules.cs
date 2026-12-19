using NUnit.Framework;
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
public class StartingRules
{
    [Test] public void WatchChecksOnSceneData()
    {
        var t=Type.GetType("RaiseFarm.Forest.WatchChecks, Assembly-CSharp-Editor",true);
        var result=(string)t.GetMethod("Run").Invoke(null,null);
        StringAssert.Contains("farm defence checks passed",result);
    }
    [Test] public void NoMissingInvaderPrefabs()
    {
        var data=AssetDatabase.LoadMainAssetAtPath("Assets/RaiseFarm/Data/HearthWatch.asset");
        var raiders=new SerializedObject(data).FindProperty("invaders");
        Assert.That(raiders.arraySize,Is.GreaterThanOrEqualTo(8));
        for(int i=0;i<raiders.arraySize;i++)
          Assert.That(raiders.GetArrayElementAtIndex(i).objectReferenceValue,Is.Not.Null);
    }
}
