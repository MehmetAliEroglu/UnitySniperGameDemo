using System;
using System.Collections.Generic;

namespace Operations
{
    public struct Plot
    {
        public int cell, kind, town;
        public Plot(int c, int k, int t) { cell = c; kind = k; town = t; }
    }

    public sealed partial class Land
    {
        public readonly Config cfg;
        public readonly int n, stride, length;
        public readonly float step;
        public readonly int[] height; // centimetres, shared by neighbours
        public readonly byte[] road, cover;
        public readonly bool[] water, lot;
        public readonly List<Plot> towns = new List<Plot>(), buildings = new List<Plot>(), guards = new List<Plot>();
        public readonly List<Side> sides = new List<Side>();
        public int spawn, exit, goal, cache, document, weather, crossing, repairs, attempts;
        public Job job;
        public string warning;
        public int X(int i) => i % stride;
        public int Z(int i) => i / stride;
        public int Cell(int x, int z) => z * stride + x;
        public int Sea(int z) => z * 6;
        public int Slope(int i) => Math.Max(Math.Abs(height[i+1] - height[i-1]), Math.Abs(height[i+stride] - height[i-stride]));
        public bool Inside(int i) => i > stride && i < length-stride && X(i) > 0 && X(i) < n;
        public bool Dry(int i) => Inside(i) && !water[i] && !lot[i];
        public bool Clear(int i) => Dry(i) && Slope(i) < step * 80;
        public Stream64 Stream(StreamId id, int cell = 0) => new Stream64(cfg.seed,id,cell);
        readonly int[] delta;
        public readonly int[] spine;

        Land(Config settings)
        {
            cfg = settings.Copy();
            n = new[]{64,96,160,256}[cfg.v[0]];
            stride = n + 1;
            length = stride * stride;
            step = (float)cfg.Size/n;
            height = new int[length]; road = new byte[length]; cover = new byte[length];
            water = new bool[length]; lot = new bool[length];
            spine = new int[stride];
            delta = new[]{1, stride, -1, -stride};
        }

        public static Land Build(Config c, Action<int> progress = null)
        {
            if (c == null || !c.Valid()) throw new ArgumentException("Geçersiz operasyon ayarları");
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var w = new Land(c) { attempts = attempt };
                w.Relief();
                if(c.version>=2) w.Erode();
                progress?.Invoke(30);
                if (!w.Settle() || !w.Roads()) continue;
                progress?.Invoke(65);
                if(c.version>=2) w.RestoreSlopes();
                if (!w.Assign()) continue;
                progress?.Invoke(85);
                if (w.Validate() != null) continue;
                if(c.version>=2) w.Reserve();
                if (attempt > 0) w.warning = "Arazi düzeltildi · geçiş " + (attempt + 1);
                progress?.Invoke(100);
                return w;
            }
            // An invalid world is never launched. The caller can explicitly accept the rescue preset.
            throw new InvalidOperationException("3 denemede geçerli arazi çıkmadı. Güvenli ayarlara dönün.");
        }

        static double Fade(double x) => x*x*x*(x*(6*x-15)+10);
        static double Blend(double a, double b, double t) => a + (b-a)*t;
        static double Grad(ulong seed, int x, int z, double u, double v)
        {
            int h = (int)(Stream64.Mix(seed ^ unchecked((ulong)x*73856093UL ^ (ulong)z*19349663UL)) & 7);
            if ((h&1) != 0) u = -u;
            if ((h&2) != 0) v = -v;
            return h < 4 ? .7071*(u+v) : (h&1)==0 ? v : u;
        }
        static double Noise(ulong seed, double x, double z)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(z);
            double u = x-a, v = z-b, f = Fade(u);
            return Blend(Blend(Grad(seed,a,b,u,v),Grad(seed,a+1,b,u-1,v),f),
                Blend(Grad(seed,a,b+1,u,v-1),Grad(seed,a+1,b+1,u-1,v-1),f),Fade(v));
        }
        void Relief()
        {
            var rng = Stream(StreamId.TerrainSeed);
            ulong s = rng.Next(), warp = rng.Next(), ridges = rng.Next(), humidity = Stream(StreamId.BiomeSeed).Next();
            var sky = Stream(StreamId.WeatherSeed);
            int[] likely = {2,5,3,4,4,2,2,1,5};
            weather = cfg.v[8] == 0 ? (sky.Pick(10)<7 ? likely[cfg.Biome] : 1) : cfg.v[8];
            if(cfg.version>=2 && cfg.v[8]==0)weather=sky.Pick(10)<7?new[]{5,6,3,4,4,7,6,5,7}[cfg.Biome]:1;
            crossing = n/2 + Stream(StreamId.RoadSeed).Pick(n/6) - n/12;
            ulong roadKey = Stream(StreamId.RoadSeed,1).Next();
            spine[0]=crossing;
            for(int x=1;x<=n;x++)
            {
                double fade=Fade(Math.Max(0,Math.Min(1,(Math.Abs(x-n*.5)-n*.125)/(n*.16))));
                int desired=crossing+(int)Math.Round(n*.17*Noise(roadKey,x*4.2/n,3.43)*fade);
                spine[x]=Math.Min(spine[x-1]+1, Math.Max(spine[x-1]-1,desired));
            }
            double amplitude = step * (cfg.v[2]+2) * 20 / (1 + attempts);
            int lake = n/5 + rng.Pick(n/6);
            for (int z=0; z<=n; z++)
            {
                double centre = n * (.5 + .18 * Noise(warp,2.3,z*4.6/n) + .03*Noise(s,1.7,z*8.5/n));
                double width = cfg.v[7] == 0 ? -1 : .6 + cfg.v[7]*.16 + cfg.v[7]*.48*Math.Max(0,1-Math.Abs(z-lake)*9.0/n);
                for (int x=0; x<=n; x++)
                {
                    int i = Cell(x,z);
                    double u = x/24.0, v = z/24.0;
                    u += .55*Noise(warp,u,v); v += .5*Noise(warp,v+8,u);
                    double f = Noise(s,u,v)+.46*Noise(s,2*u,2*v)+.21*Noise(s,4*u,4*v)+.09*Noise(s,8*u,8*v);
                    double ridge = 1-Math.Abs(Noise(ridges,u*.76,v*.76)*1.6);
                    double edge = Math.Max(0,1-Math.Min(Math.Min(x,n-x),Math.Min(z,n-z))*6.0/n);
                    double hill = Math.Max(.1, .64 + f*1.38 + ridge*ridge*(cfg.v[3]+1)*.12*(.35+edge) + edge*edge*2);
                    double d = Math.Abs(x-centre)-width;
                    if (cfg.Biome == 6 && width>0) d = Math.Min(d, x-width*(1.3+Noise(s,4,v)));
                    water[i] = width>0 && d <= 0;
                    double shore = width<0 ? 1 : Fade(Math.Max(0,Math.Min(1,d/8)));
                    height[i] = Sea(z)+(water[i] ? -110 : 100 + (int)(amplitude*hill*shore));
                    cover[i] = (byte)Math.Max(0,Math.Min(255,125+Noise(humidity,u*2,v*2)*160+f*36));
                }
            }
        }

        public ulong Fingerprint()
        {
            ulong h = Stream64.Hash(cfg.Code);
            for (int i=0;i<length;i++)
                h = Stream64.Mix(h ^ (uint)height[i] ^ ((ulong)road[i]<<32) ^ ((ulong)cover[i]<<40) ^ (water[i]?1UL<<48:0));
            foreach (var list in new[]{towns, buildings, guards})
                foreach (var p in list) h = Stream64.Mix(h ^ (uint)p.cell ^ ((ulong)p.kind<<32) ^ ((ulong)p.town<<48));
            foreach (int x in new[]{spawn, exit, goal, cache, document, weather, crossing, (int)job}) h = Stream64.Mix(h ^ (uint)x);
            foreach (var side in sides) h = Stream64.Mix(h ^ (uint)side);
            return h;
        }
    }
}
