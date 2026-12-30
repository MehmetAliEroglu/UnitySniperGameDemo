using System;
using System.Linq;
using Operations;
using Roaming;
class DriveChecks
{
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Main(string[] args)
    {
        foreach(var s in Spec.All)
        {
            Require(Math.Abs(s.Rev(s.max,6)-6100)<.1,"ratio");
            for(int j=1;j<6;j++)Require(s.Ratio(j)>s.Ratio(j+1),"order");
            Console.WriteLine(s.key+" at design speed "+s.Rev(s.max,6)+" rpm");
        }
        int total=0,errors=0,low=0,empty=0;
        int size=int.Parse(args[0]);
        for(int j=0;j<size;j++)
        {
            var c=new Config();
            if(j!=0){c.seed=Stream64.Mix((ulong)j);c.v[0]=j%4;c.v[1]=j%9;c.v[11]=4+j%61;c.v[12]=j%13;}
            var w=Land.Build(c);var before=w.Fingerprint();var list=Parking.Plan(w);
            if(j==0)Console.WriteLine("Reference "+string.Join(", ",list.Select(p=>Spec.All[p.model].key+"@"+p.cell)));
            Require(before==w.Fingerprint()&&list.SequenceEqual(Parking.Plan(w)),"unstable");
            if(list.Count==0||list[0].model!=0)errors++;
            if(list.Count<5)low++;
            if(list.Count>0 && w.towns[0].cell!=list[0].cell && Math.Abs(w.X(w.spawn)-w.X(list[0].cell))+Math.Abs(w.Z(w.spawn)-w.Z(list[0].cell))>2)empty++;
            foreach(var p in list)
            {
                total++;
                Require(w.Clear(p.cell)&&w.road[p.cell]==2&&!w.guards.Any(g=>g.cell==p.cell),"invalid");
                foreach(var b in list)if(b.cell!=p.cell)Require(Math.Pow(b.x-p.x,2)+Math.Pow(b.z-p.z,2)>29,"overlap");
            }
        }
        Console.WriteLine("PASS layouts="+size+" parked="+total+" without Ranger="+errors+" fewer than five="+low+" start area empty="+empty);
        Require(errors==0,"no car");
    }
}
