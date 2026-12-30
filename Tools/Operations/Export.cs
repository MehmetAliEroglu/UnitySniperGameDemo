using Operations;
using System;
using System.IO;
using System.Linq;
class Export
{
    static string Plots(System.Collections.Generic.List<Plot> plots)=>string.Join(",",plots.Select(p=>"["+p.cell+","+p.kind+","+p.town+"]"));
    static void Main(string[] args)
    {
        int[] biomes={1,2,3,4,5,6,0,7,8};
        int[] jobs={5,2,10,9,6,3,4,7,11};
        for(int k=0;k<biomes.Length;k++)
        {
            var c=new Config{seed=482951UL+((ulong)k*941749)};
            c.v[0]=new[]{1,2,1,0,2,3,1,0,1}[k];
            c.v[1]=biomes[k]; c.v[12]=jobs[k]; c.v[7]=new[]{5,6,2,4,7,10,5,4,4}[k];
            c.v[11]=8+k*2;
            var w=Land.Build(c);
            string file=Path.Combine(args[0],"op"+k+".json");
            File.WriteAllText(file,"{\"seed\":\""+c.seed+"\",\"code\":\""+c.Code+"\",\"hash\":\""+w.Fingerprint().ToString("X16")+
            "\",\"n\":"+w.n+",\"size\":"+c.Size+",\"biome\":"+c.Biome+",\"h\":["+string.Join(",",w.height)+"],\"cover\":["+string.Join(",",w.cover)+
            "],\"road\":["+string.Join(",",w.road)+"],\"water\":["+string.Join(",",w.water.Select(b=>b?1:0))+"],\"guards\":["+Plots(w.guards)+
            "],\"towns\":["+Plots(w.towns)+"],\"buildings\":["+Plots(w.buildings)+"],\"job\":\""+w.job+"\",\"goal\":"+w.goal+",\"spawn\":"+w.spawn+",\"exit\":"+w.exit+"}");
        }
    }
}
