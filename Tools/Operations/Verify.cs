using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Operations;
class Verify
{
    static void Check(bool a,string message){ if(!a) throw new Exception(message); }
    static int Main(string[] args)
    {
        int count=args.Length>0?int.Parse(args[0]):1000, failures=0, retries=0;
        long max=0,peak=0;
        var clock=Stopwatch.StartNew();
        string file=Path.GetTempFileName();
        try { for(int i=0;i<count;i++)
        {
            var c=new Config{seed=Stream64.Mix((ulong)i+1)};
            var r=new Stream64(c.seed,StreamId.LootSeed);
            for(int k=0;k<c.v.Length;k++) c.v[k]=Config.Min[k]+r.Pick(Config.Max[k]-Config.Min[k]+1);
            c.v[0]=i%4; c.v[1]=i%9; c.v[12]=i%13;
            try
            {
                long start=clock.ElapsedMilliseconds;
                var w=Land.Build(c);
                long ms=clock.ElapsedMilliseconds-start;
                max=Math.Max(max,ms);
                Check(ms<5000,"timeout");
                Check(w.Validate()==null && w.guards.Count==c.v[11] && w.Eligible(w.job),"layout");
                retries+=w.attempts;
                File.WriteAllText(file,c.Code);
                Check(Config.TryCode(File.ReadAllText(file),out Config loaded) && loaded.seed==c.seed && loaded.v.SequenceEqual(c.v),"sharing");
                Check(!Config.TryCode(c.Code+"0",out _) && !Config.TryCode(c.Code.Replace("OP-V2","OP-V9"),out _),"version");
                var again=Land.Build(loaded);
                Check(w.Fingerprint()==again.Fingerprint(),"determinism");
                again.spawn=-1; Check(again.Validate()!=null,"invalid spawn");
                again.spawn=w.spawn; again.buildings.Add(again.buildings[0]); Check(again.Validate()!=null,"overlap");
                if(i%25==0) {peak=Math.Max(peak,GC.GetTotalMemory(true));Check(peak<96*1024*1024,"memory");}
            }
            catch(Exception e){failures++; if(failures<=12)Console.WriteLine(i+" "+c.Code+" "+e.Message);}
            if ((i+1)%100==0) Console.WriteLine((i+1)+" trials, "+failures+" failed");
        }
        } finally { File.Delete(file); }
        Console.WriteLine("trials="+count+" failures="+failures+" retries="+retries+" elapsedMs="+clock.ElapsedMilliseconds+" maxBuildMs="+max+" peakSampledLiveBytes="+peak);
        return failures==0?0:1;
    }
}
