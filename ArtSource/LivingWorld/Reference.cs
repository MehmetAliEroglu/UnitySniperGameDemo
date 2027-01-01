using System;
using System.IO;
using System.Linq;
using Operations;
using System.Globalization;
class Reference
{
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var w=Land.Build(new Config());
        Console.WriteLine(w.cfg.Code+"  "+w.Fingerprint().ToString("X16")+"  "+w.Validate());
        using(var f=new StreamWriter(args[0]))
        {
            f.WriteLine("{\"n\":"+w.n+",\"size\":"+w.cfg.Size+",\"height\":["+string.Join(",",w.height)+"],\"road\":["+string.Join(",",w.road)+"],\"water\":["+string.Join(",",w.water.Select(b=>b?1:0))+"],\"cover\":["+string.Join(",",w.cover)+"],\"items\":[");
            int total=0;
            Action<Piece> emit=p=>{if(total++!=0)f.WriteLine(",");f.Write("[\""+p.key+"\","+p.x+","+p.z+","+p.y+","+p.yaw+","+p.size+"]");};
            foreach(var b in w.buildings)
            {
                float x=w.X(b.cell)*w.step-500,z=w.Z(b.cell)*w.step-500,y=w.height[b.cell]*.01f;
                emit(new Piece(w.House(b),x,y,z));
                foreach(var r in w.Interior(b))emit(new Piece(r.room,x,y+.14f+3.1f*r.storey,z));
                foreach(var p in w.Yard(b))emit(p);
            }
            for(int i=0;i<w.length;i++)
            {
                if(w.water[i]&&w.road[i]==3&&w.Z(i)==w.spine[w.X(i)])emit(new Piece("Bridge",w.X(i)*w.step-500,w.height[i]*.01f,w.Z(i)*w.step-500));
                foreach(var p in w.Growth(i,false))emit(p);
                foreach(var p in w.Growth(i,true))emit(p);
            }
            var falls=w.Falls(out float lane,out var rocks);
            foreach(var p in rocks)emit(p);
            f.WriteLine("],\"lane\":"+lane+",\"falls\":["+string.Join(",",falls.Select(a=>"["+a.x0+","+a.y0+","+a.x1+","+a.y1+","+(a.fall?1:0)+"]"))+"]}");
            foreach(var a in falls.Where(a=>a.fall))Console.WriteLine($"fall x={a.x0:0.0} y={a.y0:0.0} drop={a.y0-a.y1:0.0} z={lane:0}");
            Console.WriteLine(total+" placements");
        }
    }
}
