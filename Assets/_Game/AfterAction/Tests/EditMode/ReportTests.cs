using System;
using System.IO;
using Debrief;
using NUnit.Framework;
using UnityEngine;

public class ReportTests
{
    static Report Empty()=>new Report{id=Guid.NewGuid().ToString(),title="test"};
    [TestCase(0,0,0)][TestCase(3,0,0)][TestCase(3,3,1)]
    public void Accuracy(int shots,int hits,int expected)
    {
        var r=Empty();r.shots=shots;
        for(int i=0;i<hits;i++)r.Hit(new ShotScore(),30,25,false,false,false,false);
        r.Evaluate();
        Assert.AreEqual(expected,r.Accuracy);
        Assert.AreEqual(shots-hits,r.Misses);
    }
    [Test] public void PenetratingRoundCountsOnce()
    {
        var r=Empty();r.shots=1;var f=new ShotScore();
        r.Hit(f,220,50,true,true,false,true);r.Hit(f,280,60,false,false,true,true);
        Assert.AreEqual(1,r.successful);Assert.AreEqual(2,r.hits);Assert.AreEqual(250,r.Average);
        Assert.AreEqual(110,r.damage);Assert.AreEqual(1,r.Accuracy);
    }
    [Test] public void FailedRunCannotWinSpeedMedal()
    {
        var r=Empty();r.seconds=1;r.Evaluate();
        Assert.Zero(r.timing);Assert.Zero(r.medals);
    }
    [Test] public void MedalAndSaveAreIdempotent()
    {
        var a=new Archive();var r=Empty();r.success=true;r.Evaluate();
        Assert.IsTrue(a.Add(r));Assert.IsFalse(a.Add(r));Assert.AreNotEqual(0,r.unlocked);
        var again=Empty();again.success=true;again.Evaluate();a.Add(again);Assert.Zero(again.unlocked);
    }
    [Test] public void CorruptionFallbackAndFutureVersion()
    {
        var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString()));
        string path=Path.Combine(folder.FullName,"log.json");
        try
        {
            Assert.IsEmpty(Journal.Load(path).recent);
            File.WriteAllText(path,"not-json");
            Assert.IsEmpty(Journal.Load(path).recent);
            for(int i=0;i<25;i++)Assert.True(Journal.Save(Empty(),path));
            Assert.AreEqual(20,Journal.Load(path).recent.Count);
            File.WriteAllText(path,"{");
            Assert.AreEqual(20,Journal.Load(path).recent.Count);
            File.WriteAllText(path,"{\"version\":2}");
            Assert.False(Journal.Save(Empty(),path));
        }
        finally {folder.Delete(true);}
    }
    [Test] public void LongSurvivalPreservesBestAndFlightEndpoints()
    {
        var r=Empty();r.survival=r.openCombat=true;
        var reel=new Reel();
        for(int i=0;i<10000;i++)
        {
            var f=reel.Begin(r,"rifle",i,Vector3.zero);
            if(i==0)
            {
                for(int j=1;j<=3000;j++)f.Advance(j*.001f,Vector3.forward*j,false);
                r.Hit(f,3000,100,true,true,true,true);
            }
            reel.End(f);
        }
        Assert.AreEqual(1,reel.Best.number);Assert.AreEqual(10000,r.shots);
        Assert.AreEqual(Reel.Capacity,reel.shots.Count);Assert.LessOrEqual(reel.Best.path.frames.Count,Track.Limit);
        Assert.AreEqual(Vector3.forward*3000,reel.Best.path.Last.position);
    }
}
