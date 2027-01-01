using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

namespace Kit
{
    /// Paints a whole world as a north-up navigation map, in the colours of the operation maps.
    /// Runs on any thread and returns RGBA32 mip levels, first row south.
    public sealed class Chart
    {
        static Vector3 Ink(int hex) => new Vector3(hex>>16&255, hex>>8&255, hex&255);
        static readonly Vector3 Main = Ink(0xF4C766), Street = Ink(0xE4EAEC), Track = Ink(0xA3AFAB), Casing = Ink(0x141C1F), House = Ink(0x9FAEB9), Water = Ink(0x1F6392), Shore = Ink(0x64AEDA),
            Wood = Ink(0x1F4C38), Rock = Ink(0x50575B), Field = Ink(0x62603A), Rail = Ink(0x7C7F8C), Ditch = Ink(0x8A6B4A);
        static readonly Vector3[] Land = { Ink(0x3A4A40), Ink(0x4A443A), Ink(0x4A555B), Ink(0x57503F), Ink(0x57463C) };        // KitWorld.Climate
        readonly Relief r; readonly int size; readonly float mpp;
        readonly byte[] pixels, mark;

        Chart(Relief relief, int px) { r = relief; size = px; mpp = r.size/px; pixels = new byte[px*px*4]; mark = new byte[px*px]; }

        /// What the painter needs, copied on the calling thread: the world may be solved again while it paints.
        public sealed class Order
        {
            internal Relief relief; internal readonly List<(Shape shape, List<Vector3> path, LineStyle style, float half)> lines = new List<(Shape, List<Vector3>, LineStyle, float)>();
            internal readonly List<Pad> pads = new List<Pad>(); internal Vector3[] woods; internal int climate;
        }
        /// woods: x, z and crown radius.
        public static Order Take(Relief relief, Network net, IEnumerable<Vector3> woods, int climate)
        {
            var o = new Order { relief = relief, woods = new List<Vector3>(woods).ToArray(), climate = Math.Clamp(climate, 0, Land.Length-1) }; o.pads.AddRange(relief.pads);
            foreach (var l in net.lines)
            {
                if (l.curve == null || l.style.family == Family.Follower) continue;
                var path = new List<Vector3>(); for (int i = 0; i < l.curve.Count; i++) path.Add(new Vector3(l.curve.P[i].X, l.half, l.curve.P[i].Y));
                o.lines.Add((l.water, path, l.style, l.half));
            }
            return o;
        }
        public static byte[][] Paint(Order o, int px)
        {
            var c = new Chart(o.relief, px); c.Ground(o.climate);
            c.Begin(); foreach (var w in o.woods) c.Stroke(c.U(w.X), c.U(w.Y), c.U(w.X), c.U(w.Y), MathF.Max(.8f, w.Z/c.mpp)); c.Tint(Wood, .8f);
            // Water first, so that a bridge lies over its river.
            c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.River) c.Fill(l.shape, 1.8f); c.Tint(Shore, .85f);
            c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.River) c.Fill(l.shape, .6f); c.Tint(Water, 1);
            c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.Trench) c.Way(l.path, 1.4f, 1.4f); c.Tint(Ditch, 1);
            c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.Rail) c.Way(l.path, 1.3f, 1.2f); c.Tint(Rail, 1);
            int Class(LineStyle s) => s.rank >= 50 ? 2 : s.rank >= 40 ? 1 : 0;
            float rim = MathF.Max(1, 1.1f/c.mpp);
            c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.Road) c.Way(l.path, l.half, 1, rim); c.Tint(Casing, 1);
            for (int k = 0; k < 3; k++) { c.Begin(); foreach (var l in o.lines) if (l.style.family == Family.Road && Class(l.style) == k) c.Way(l.path, l.half, k == 2 ? 1.7f : k == 1 ? 1.3f : .9f); c.Tint(k == 2 ? Main : k == 1 ? Street : Track, 1); }
            foreach (bool edge in new[]{true, false}) { c.Begin(); foreach (var p in o.pads) c.Block(p, edge ? 1.1f : 0); c.Tint(edge ? Casing : House, 1); }
            return c.Levels();
        }

        static byte Byte(float v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v+.5f);
        void Ground(int climate)
        {
            var land = Land[climate]; float interval = mpp > 1.2f ? 20 : 10;
            Parallel.For(0, size, y =>
            {
                float z = (y+.5f)*mpp-r.size*.5f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x+.5f)*mpp-r.size*.5f, h = r.Sample(r.H, px, z), e = r.cell, dx = (r.Sample(r.H, px+e, z)-r.Sample(r.H, px-e, z))/(2*e), dz = (r.Sample(r.H, px, z+e)-r.Sample(r.H, px, z-e))/(2*e);
                    float steep = MathF.Sqrt(dx*dx+dz*dz);
                    var c = Vector3.Lerp(land, Field, .75f*Math.Clamp(r.Sample(r.field, px, z), 0, 1)); c = Vector3.Lerp(c, Rock, .72f*Maths.Ease(.52f, .66f, steep));
                    float light = 1+Math.Clamp((dx-dz)*.45f, -.24f, .17f), gap = steep*mpp/interval, high = h/interval;
                    if (gap < .22f && gap > 1e-5f) light += .17f*Math.Clamp(1.1f-MathF.Abs(high-MathF.Round(high))/gap, 0, 1)*(1-gap/.22f);
                    c *= light; int p = (x+y*size)*4; pixels[p] = Byte(c.X); pixels[p+1] = Byte(c.Y); pixels[p+2] = Byte(c.Z); pixels[p+3] = 255;
                }
            });
        }
        // ---- shapes are collected as coverage and tinted once, so joints and crossings leave no seams
        int left, right, low, top;
        void Begin() { Array.Clear(mark, 0, mark.Length); left = low = size; right = top = -1; }
        float U(float metres) => (metres+r.size*.5f)/mpp-.5f;
        bool Area(float ax, float ay, float bx, float by, out int a, out int b, out int c, out int d)
        {
            a = Math.Max(0, (int)MathF.Floor(ax)); b = Math.Min(size-1, (int)MathF.Ceiling(bx)); c = Math.Max(0, (int)MathF.Floor(ay)); d = Math.Min(size-1, (int)MathF.Ceiling(by));
            if (a > b || c > d) return false;
            left = Math.Min(left, a); right = Math.Max(right, b); low = Math.Min(low, c); top = Math.Max(top, d); return true;
        }
        void Cover(int x, int y, float v) { int i = x+y*size; byte b = (byte)(v >= 1 ? 255 : v*255); if (b > mark[i]) mark[i] = b; }
        void Tint(Vector3 c, float strength)
        {
            for (int y = low; y <= top; y++) for (int x = left; x <= right; x++)
            {
                int i = x+y*size; if (mark[i] == 0) continue; float t = mark[i]/255f*strength; int p = i*4;
                pixels[p] = Byte(pixels[p]+(c.X-pixels[p])*t); pixels[p+1] = Byte(pixels[p+1]+(c.Y-pixels[p+1])*t); pixels[p+2] = Byte(pixels[p+2]+(c.Z-pixels[p+2])*t);
            }
        }
        void Stroke(float ax, float ay, float bx, float by, float radius)
        {
            if (!Area(MathF.Min(ax, bx)-radius-1, MathF.Min(ay, by)-radius-1, MathF.Max(ax, bx)+radius+1, MathF.Max(ay, by)+radius+1, out int a, out int b, out int c, out int d)) return;
            float dx = bx-ax, dy = by-ay, q = dx*dx+dy*dy;
            for (int y = c; y <= d; y++) for (int x = a; x <= b; x++)
            {
                float t = q < 1e-6f ? 0 : Math.Clamp(((x-ax)*dx+(y-ay)*dy)/q, 0, 1), ex = x-ax-dx*t, ey = y-ay-dy*t, cover = radius+.5f-MathF.Sqrt(ex*ex+ey*ey);
                if (cover > 0) Cover(x, y, cover);
            }
        }
        void Way(List<Vector3> path, float half, float least, float more = 0)
        {
            float w = MathF.Max(least, half/mpp)+more; int step = Math.Max(1, (int)(2*mpp));
            for (int i = 0; i < path.Count-1; i += step) { var a = path[i]; var b = path[Math.Min(path.Count-1, i+step)]; Stroke(U(a.X), U(a.Z), U(b.X), U(b.Z), w); }
        }
        void Fill(Shape s, float grow)
        {
            for (int i = 0; i+2 < s.t.Count; i += 3)
            {
                Vector3 a = s.v[s.t[i]], b = s.v[s.t[i+1]], c = s.v[s.t[i+2]]; float ax = U(a.X), ay = U(a.Z), bx = U(b.X), by = U(b.Z), cx = U(c.X), cy = U(c.Z), area = (bx-ax)*(cy-ay)-(by-ay)*(cx-ax);
                if (MathF.Abs(area) < 1e-4f || !Area(MathF.Min(ax, MathF.Min(bx, cx))-grow-1, MathF.Min(ay, MathF.Min(by, cy))-grow-1, MathF.Max(ax, MathF.Max(bx, cx))+grow+1, MathF.Max(ay, MathF.Max(by, cy))+grow+1, out int x0, out int x1, out int y0, out int y1)) continue;
                float sign = MathF.Sign(area);
                float Side(float px, float py, float qx, float qy, int x, int y) => sign*((qx-px)*(y-py)-(qy-py)*(x-px))/MathF.Max(1e-4f, MathF.Sqrt((qx-px)*(qx-px)+(qy-py)*(qy-py)));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float d = MathF.Min(Side(ax, ay, bx, by, x, y), MathF.Min(Side(bx, by, cx, cy, x, y), Side(cx, cy, ax, ay, x, y)))+grow+.5f;
                    if (d > 0) Cover(x, y, d);
                }
            }
        }
        void Block(Pad p, float grow)
        {
            float t = p.yaw*MathF.PI/180, c = MathF.Cos(t), s = MathF.Sin(t), w = MathF.Max(1.3f, p.w*.5f/mpp)+grow, d = MathF.Max(1.3f, p.d*.5f/mpp)+grow, x = U(p.x), y = U(p.z), reach = MathF.Sqrt(w*w+d*d);
            if (!Area(x-reach, y-reach, x+reach, y+reach, out int a, out int b, out int e, out int f)) return;
            for (int j = e; j <= f; j++) for (int i = a; i <= b; i++)
            {
                float dx = i-x, dy = j-y, k = MathF.Min(w-MathF.Abs(dx*c-dy*s), d-MathF.Abs(dx*s+dy*c))+.5f; if (k > 0) Cover(i, j, k);
            }
        }
        byte[][] Levels()
        {
            int count = 1; for (int v = size; v > 1; v >>= 1) count++;
            var levels = new byte[count][]; levels[0] = pixels;
            for (int l = 1; l < count; l++)
            {
                int s = size>>l, row = s*8; var a = levels[l-1]; var b = levels[l] = new byte[s*s*4];
                for (int y = 0, q = 0; y < s; y++) for (int x = 0; x < s; x++) for (int c = 0; c < 4; c++, q++) { int p = y*2*row+x*8+c; b[q] = (byte)(a[p]+a[p+4]+a[p+row]+a[p+row+4]+2>>2); }
            }
            return levels;
        }
    }
}
