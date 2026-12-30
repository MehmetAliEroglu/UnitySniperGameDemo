using NUnit.Framework;
using Operations;
using System.Linq;

public class EcologyTests
{
    [Test] public void LegacyTerrain()
    {
        Assert.IsTrue(Config.TryCode("OP-V1-482951-AQEFBAYFBQUAAQEIBQIA-3DC71198",out var c));
        Assert.AreEqual(0x214EB9A6820C87C1UL,Land.Build(c).Fingerprint());
    }
    [Test] public void ReorderedStreamingAndWeatherDoNotMoveTrees()
    {
        var c=new Config();
        var a=Land.Build(c);
        c.v[8]=9;
        var b=Land.Build(c);
        for(int i=a.length-1;i>=0;i--)
        {
            CollectionAssert.AreEqual(a.Growth(i,false).ToArray(),b.Growth(i,false).ToArray());
            if(a.lot[i]||a.water[i]||a.road[i]!=0)Assert.IsEmpty(a.Growth(i,true));
        }
        foreach(var p in a.buildings)
        {
            Assert.AreEqual(a.Room(p),b.Room(p));
            CollectionAssert.AreEqual(a.Yard(p).ToArray(),b.Yard(p).ToArray());
        }
    }
}
