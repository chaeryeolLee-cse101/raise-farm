using System.IO;
using NUnit.Framework;
using UnityEngine;

public class BaselineProof
{
    [Test] public void MeasuredDaysAndSevenViews()
    {
        var rows=File.ReadAllLines("Evidence/baseline/days.csv");
        Assert.AreEqual(4,rows.Length);
        for(int day=1;day<=3;day++)
        {
            var values=rows[day].Split(',');
            Assert.AreEqual(day,int.Parse(values[0]));
            Assert.GreaterOrEqual(int.Parse(values[1]),0);
            CollectionAssert.Contains(new[]{"win","lost","rest"},values[2]);
            Assert.Greater(double.Parse(values[3],System.Globalization.CultureInfo.InvariantCulture),0);
            Assert.AreEqual("0",values[4]);
            Assert.Greater(int.Parse(values[5]),0);
        }
        for(int i=0;i<7;i++){
            byte[] png=File.ReadAllBytes($"Evidence/baseline/era-{i}.png");
            Assert.Greater(png.Length,10000);Assert.AreEqual(137,png[0]);Assert.AreEqual(80,png[1]);
        }
    }
}
