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
        int count=args.Length>0?int.Parse(args[0]):1000, failures=0, retries=0, falls=0, dry=0, done=0;
        // Optional second and third argument run one of several independent parts: Verify 1000 0 4
        int part=args.Length>1?int.Parse(args[1]):0, parts=args.Length>2?int.Parse(args[2]):1;
        long max=0,peak=0;
        var clock=Stopwatch.StartNew();
        string file=Path.GetTempFileName();
        try { for(int i=part;i<count;i+=parts)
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
                foreach(var b in w.buildings)Check(w.Interior(b).SequenceEqual(again.Interior(b)),"interior");
                var stream=w.Falls(out float lane,out var ledge);
                Check(stream.SequenceEqual(again.Falls(out _,out var second))&&ledge.SequenceEqual(second),"waterfall");
                foreach(var part_ in stream)if(part_.fall)
                {
                    falls++;
                    float foot=Math.Max(w.Surface(part_.x1,lane),w.Sea((int)Math.Round(lane/w.step+w.n/2f))*.01f);
                    Check(part_.y0>part_.y1&&part_.y1-foot<.4f,"waterfall ends in the air");
                }
                if(stream.Count==0&&c.v[7]>0)dry++;
                again.spawn=-1; Check(again.Validate()!=null,"invalid spawn");
                again.spawn=w.spawn; again.buildings.Add(again.buildings[0]); Check(again.Validate()!=null,"overlap");
                if(++done%25==0) {peak=Math.Max(peak,GC.GetTotalMemory(true));Check(peak<96*1024*1024,"memory");}
            }
            catch(Exception e){failures++; if(failures<=12)Console.WriteLine(i+" "+c.Code+" "+e.Message);}
            if (done%100==0) Console.WriteLine(done+" trials, "+failures+" failed");
        }
        } finally { File.Delete(file); }
        Console.WriteLine("trials="+done+" failures="+failures+" retries="+retries+" falls="+falls+" mapsWithoutFalls="+dry+" elapsedMs="+clock.ElapsedMilliseconds+" maxBuildMs="+max+" peakSampledLiveBytes="+peak);
        return failures==0?0:1;
    }
}
