using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Operations;

class VerifyLiving
{
    static void Require(bool ok,string desc){if(!ok)throw new Exception(desc);}
    static ulong Check(Land w,out int count)
    {
        count=0;ulong h=0;
        for(int i=0;i<w.length;i++)
        foreach(bool floor in new[]{false,true})
        foreach(var p in w.Growth(i,floor))
        {
            Require(!w.water[i]&&!w.lot[i]&&w.road[i]==0,"protected cell");
            Require(Math.Abs(p.x)<=w.cfg.Size*.5&&Math.Abs(p.z)<=w.cfg.Size*.5,"bounds");
            Require(p.size>0&&Math.Abs(p.y-w.Surface(p.x,p.z))<2,"surface");
            h=Stream64.Mix(h^Stream64.Hash(p.key)^(uint)(p.x*1000)^((ulong)(uint)(p.z*1000)<<32));
            h=Stream64.Mix(h^(uint)(p.y*1000)^((ulong)p.yaw<<32)^(uint)(p.size*1000));
            count++;
        }
        foreach(var p in w.buildings)
        {
            h=Stream64.Mix(h^Stream64.Hash(w.Room(p)+w.House(p)));
            // Every enterable building except roofless ruins is furnished, storeys are unique and repeat exactly.
            var rooms=w.Interior(p);
            Require((rooms.Count>0)==(w.Room(p)!=""&&w.House(p)!="Ruin"),"interior of "+w.House(p));
            Require(rooms.Select(r=>r.storey).Distinct().Count()==rooms.Count&&rooms.SequenceEqual(w.Interior(p)),"storeys");
            foreach(var r in rooms)h=Stream64.Mix(h^Stream64.Hash(r.room)^(uint)(r.storey+9));
            foreach(var a in w.Yard(p))h=Stream64.Mix(h^Stream64.Hash(a.key)^(uint)(a.x*100));
        }
        return h;
    }
    static void Main()
    {
        Require(Config.TryCode("OP-V1-482951-AQEFBAYFBQUAAQEIBQIA-3DC71198",out var old),"V1");
        Require(Land.Build(old).Fingerprint()==0x214EB9A6820C87C1UL,"legacy fingerprint");
        Console.WriteLine("V1 214EB9A6820C87C1 OK");
        long total=0;
        for(int k=0;k<13;k++)
        {
            var c=new Config();
            if(k>0){c.v[0]=k%4;c.v[1]=k%9;c.seed=Stream64.Mix((ulong)k);}
            var w=Land.Build(c);
            Require(Config.TryCode(c.Code,out var copy),"V2");
            var a=Check(w,out int count);
            var falls=w.Falls(out float lane,out var ledge);
            for(int j=0;j<falls.Count;j++)
            {
                Require(falls[j].y1<=falls[j].y0+.001f&&Math.Sign(falls[j].x1-falls[j].x0)==Math.Sign(falls[0].x1-falls[0].x0),"water runs uphill");
                Require(j==0||falls[j].x0==falls[j-1].x1&&falls[j].y0==falls[j-1].y1,"broken stream");
                if(falls[j].fall)Require(falls[j].y1-Math.Max(w.Surface(falls[j].x1,lane),w.Sea(w.Z(w.Cell(0,(int)Math.Round(lane/w.step+w.n/2f))))*.01f)<.4f,"fall ends in the air");
            }
            copy.v[8]=(copy.v[8]+1)%11;
            var other=Land.Build(copy);
            var b=Check(other,out int again);
            Require(a==b&&count==again&&w.height.SequenceEqual(other.height)&&w.road.SequenceEqual(other.road)&&w.goal==other.goal,"weather independence");
            Console.WriteLine(c.Code+" layout="+w.Fingerprint().ToString("X16")+" scatter="+a.ToString("X16")+" items="+count+" falls="+falls.Count(f=>f.fall));
            total+=count;
        }
        Console.WriteLine("PASS 13 pairs / "+total+" samples per pass");
    }
}
