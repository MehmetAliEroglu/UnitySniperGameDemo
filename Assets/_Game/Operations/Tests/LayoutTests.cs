using NUnit.Framework;
using Operations;
public class LayoutTests
{
    [TestCase("Kuzgun")][TestCase("18446744073709551615")][TestCase("-22")]
    public void Share(string text)
    {
        var cfg=new Config{seed=Config.ParseSeed(text)};
        Assert.True(Config.TryCode(cfg.Code,out var copy));
        CollectionAssert.AreEqual(cfg.v,copy.v);Assert.AreEqual(cfg.seed,copy.seed);
        Assert.False(Config.TryCode(cfg.Code+"1",out _));
    }
    [Test] public void IndependentStreams()
    {
        var a=new Config();var b=a.Copy();b.v[4]=0;b.v[8]=2;
        var x=Land.Build(a);var y=Land.Build(b);
        CollectionAssert.AreEqual(x.height,y.height);CollectionAssert.AreEqual(x.road,y.road);
        Assert.AreEqual(x.goal,y.goal);
    }
    [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]
    public void SpawnRoadAndMission(int size)
    {
        var c=new Config();c.v[0]=size;c.v[12]=(int)Job.Convoy;
        var layout=Land.Build(c);
        Assert.Null(layout.Validate());
        Assert.AreEqual(layout.Fingerprint(),Land.Build(c).Fingerprint());
        layout.water[layout.spawn]=true;
        Assert.NotNull(layout.Validate());
    }
}
