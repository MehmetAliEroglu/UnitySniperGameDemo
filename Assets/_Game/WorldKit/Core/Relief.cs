using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

namespace Kit
{
    /// Flat ground under a building. Rectangular, in metres, turned by yaw degrees.
    public struct Pad { public float x, z, yaw, w, d, y; public bool fixedHeight, cellar; }

    /// The height field: plain + landforms + hand sculpting, then cut by rivers, roads, trenches and pads.
    public sealed class Relief
    {
        public readonly int n, wide;           // cells per side, points per side
        public readonly float size, cell;
        public readonly float[] natural;       // before anything was built
        public readonly float[] H;             // final
        public readonly float[] road, cover, moist, field;
        public readonly bool[] busy;           // no grass or trees here
        public readonly List<Landform> forms = new List<Landform>();
        public readonly List<Pad> pads = new List<Pad>();
        public Sculpt sculpt;
        public int seed = 7;
        public float swell = 3, swellSize = 130, green = .5f;

        public Relief(float metres, int cells)
        {
            n = cells; wide = n+1; size = metres; cell = size/n; split = Math.Clamp((int)MathF.Ceiling(cell/.55f), 2, 8);
            int count = wide*wide;
            natural = new float[count]; H = new float[count]; road = new float[count]; cover = new float[count]; moist = new float[count]; field = new float[count];
            busy = new bool[count];
        }
        public float X(int i) => (i%wide)*cell-size*.5f;
        public float Z(int i) => (i/wide)*cell-size*.5f;
        public bool Contains(float x, float z) => MathF.Abs(x) <= size*.5f && MathF.Abs(z) <= size*.5f;

        /// Same diagonal as the terrain mesh, so objects stand exactly on what is drawn.
        public float Sample(float[] map, float x, float z)
        {
            float u = Math.Clamp((x+size*.5f)/cell, 0, n-.0001f), v = Math.Clamp((z+size*.5f)/cell, 0, n-.0001f);
            int i = (int)u, j = (int)v, k = i+j*wide; u -= i; v -= j;
            return u+v < 1 ? map[k]+(map[k+1]-map[k])*u+(map[k+wide]-map[k])*v
                : map[k+wide+1]+(map[k+wide]-map[k+wide+1])*(1-u)+(map[k+1]-map[k+wide+1])*(1-v);
        }
        public float Height(float x, float z)
        {
            if (pits.Count == 0) return Sample(H, x, z);
            float u = Math.Clamp((x+size*.5f)/cell, 0, n-.0001f), v = Math.Clamp((z+size*.5f)/cell, 0, n-.0001f); int i = (int)u, j = (int)v;
            if (!pits.TryGetValue(i+j*wide, out var pit)) return Sample(H, x, z);
            u = (u-i)*split; v = (v-j)*split; int a = Math.Min((int)u, split-1), b = Math.Min((int)v, split-1), k = i+j*wide; u -= a; v -= b;
            return u+v < 1 ? Fine(pit, k, a, b)*(1-u-v)+Fine(pit, k, a+1, b)*u+Fine(pit, k, a, b+1)*v
                : Fine(pit, k, a+1, b+1)*(u+v-1)+Fine(pit, k, a, b+1)*(1-u)+Fine(pit, k, a+1, b)*(1-v);
        }
        // ---- narrow pits: cells along a trench are split into smaller ones, each corner with the height it may not exceed
        internal readonly Dictionary<int, float[]> pits = new Dictionary<int, float[]>();
        public readonly int split;
        internal float Crumb => cell/split;
        float Fine(float[] pit, int k, int a, int b)
        {
            float u = a/(float)split, v = b/(float)split;
            float y = u+v < 1 ? H[k]+(H[k+1]-H[k])*u+(H[k+wide]-H[k])*v : H[k+wide+1]+(H[k+wide]-H[k+wide+1])*(1-u)+(H[k+1]-H[k+wide+1])*(1-v);
            return MathF.Min(y, pit[a+b*(split+1)]);
        }
        internal void Dig(int k, Func<Vector2, float> limit)
        {
            if (k < 0 || k%wide == n || k/wide >= n) return;
            pits.TryGetValue(k, out var pit); bool any = pit != null; var mine = pit;
            for (int b = 0; b <= split; b++) for (int a = 0; a <= split; a++)
            {
                float y = limit(new Vector2(X(k)+a*Crumb, Z(k)+b*Crumb)); if (y == float.MaxValue) continue;
                if (mine == null) { mine = new float[(split+1)*(split+1)]; for (int q = 0; q < mine.Length; q++) mine[q] = float.MaxValue; }
                mine[a+b*(split+1)] = MathF.Min(mine[a+b*(split+1)], y);
            }
            if (!any && mine != null) pits[k] = mine;
        }
        /// Triangles of a block of cells, clockwise from above. Colour: road, cover, moisture, field.
        public void Surface(int i0, int j0, int i1, int j1, List<Vector3> v, List<Vector3> normal, List<Vector4> colour, List<int> t)
        {
            int w = i1-i0+1, first = v.Count; var holes = new List<Pad>();
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                int k = i+j*wide; v.Add(new Vector3(X(k), H[k], Z(k))); normal.Add(Normal(k)); colour.Add(new Vector4(road[k], cover[k], moist[k], field[k]));
            }
            for (int j = j0; j < j1; j++) for (int i = i0; i < i1; i++)
            {
                int k = i+j*wide, q = first+i-i0+(j-j0)*w;
                holes.Clear();
                foreach (var p in pads) if (p.cellar && MathF.Abs(p.x-X(k)-cell*.5f) < 4.9f+cell && MathF.Abs(p.z-Z(k)-cell*.5f) < 4.9f+cell) holes.Add(p);
                int from = t.Count;
                if (!pits.TryGetValue(k, out var pit)) { t.Add(q); t.Add(q+w); t.Add(q+1); t.Add(q+1); t.Add(q+w); t.Add(q+w+1); if (holes.Count > 0) Punch(holes, from, v, normal, colour, t); continue; }
                int at = v.Count, m = split+1;
                for (int b = 0; b <= split; b++) for (int a = 0; a <= split; a++)
                {
                    float x = a/(float)split, z = b/(float)split; T Blend<T>(Func<int, T> f, Func<T, T, float, T> mix) => mix(mix(f(q), f(q+1), x), mix(f(q+w), f(q+w+1), x), z);
                    v.Add(new Vector3(X(k)+a*Crumb, Fine(pit, k, a, b), Z(k)+b*Crumb)); normal.Add(Vector3.Normalize(Blend(f => normal[f], Vector3.Lerp))); colour.Add(Blend(f => colour[f], Vector4.Lerp));
                }
                for (int b = 0; b < split; b++) for (int a = 0; a < split; a++) { int c = at+a+b*m; t.Add(c); t.Add(c+m); t.Add(c+1); t.Add(c+1); t.Add(c+m); t.Add(c+m+1); }
                if (holes.Count > 0) Punch(holes, from, v, normal, colour, t);
            }
        }
        // Opening of a cellar: the size of the room below, a little smaller than the walls of the house.
        const float HoleX = 3.6f, HoleZ = 3.2f;
        static void Punch(List<Pad> holes, int from, List<Vector3> v, List<Vector3> normal, List<Vector4> colour, List<int> t)
        {
            var rest = new List<List<int>>();
            for (int k = from; k < t.Count; k += 3) rest.Add(new List<int>{t[k], t[k+1], t[k+2]});
            t.RemoveRange(from, t.Count-from);
            foreach (var p in holes)
            {
                float a = p.yaw*MathF.PI/180, c = MathF.Cos(a), s = MathF.Sin(a); var next = new List<List<int>>();
                // Distance outside one wall of the opening; positive stays.
                float Out(int i, int wall)
                {
                    float dx = v[i].X-p.x, dz = v[i].Z-p.z, x = dx*c-dz*s, z = dx*s+dz*c;
                    return wall == 0 ? x-HoleX : wall == 1 ? -x-HoleX : wall == 2 ? z-HoleZ : -z-HoleZ;
                }
                foreach (var poly in rest)
                {
                    var inside = poly; bool whole = false; var bits = new List<List<int>>();
                    for (int wall = 0; wall < 4 && !whole; wall++)
                    {
                        var keep = new List<int>(); var cut = new List<int>();
                        for (int i = 0; i < inside.Count; i++)
                        {
                            int m = inside[i], n = inside[(i+1)%inside.Count]; float dm = Out(m, wall), dn = Out(n, wall);
                            if (dm >= 0) keep.Add(m); if (dm <= 0) cut.Add(m);
                            if (dm*dn >= 0) continue;
                            float f = dm/(dm-dn); keep.Add(v.Count); cut.Add(v.Count);
                            v.Add(Vector3.Lerp(v[m], v[n], f)); normal.Add(Vector3.Normalize(Vector3.Lerp(normal[m], normal[n], f))); colour.Add(Vector4.Lerp(colour[m], colour[n], f));
                        }
                        if (keep.Count >= 3) bits.Add(keep);
                        whole = cut.Count < 3; inside = cut;
                    }
                    next.AddRange(bits);
                }
                rest = next;
            }
            foreach (var poly in rest) for (int i = 1; i+1 < poly.Count; i++)
                if (Vector3.Cross(v[poly[i]]-v[poly[0]], v[poly[i+1]]-v[poly[0]]).LengthSquared() > 1e-10f) { t.Add(poly[0]); t.Add(poly[i]); t.Add(poly[i+1]); }
        }
        /// Changes whenever trenches or cellar openings inside a block of cells do; heights are not part of it.
        public int Marks(int i0, int j0, int i1, int j1)
        {
            int h = 7;
            unchecked
            {
                if (pits.Count > 0) for (int j = j0; j < j1; j++) for (int i = i0; i < i1; i++)
                    if (pits.TryGetValue(i+j*wide, out var pit)) { h = h*31+i+j*wide; foreach (float y in pit) h = h*31+(y == float.MaxValue ? 1 : (int)(y*64)); }
                foreach (var p in pads) if (p.cellar && p.x+6 > X(i0) && p.x-6 < X(i1) && p.z+6 > Z(j0*wide) && p.z-6 < Z(j1*wide)) h = h*31+(int)(p.x*50)*7+(int)(p.z*50)*13+(int)(p.yaw*10);
            }
            return h;
        }
        public float Natural(float x, float z) => Sample(natural, x, z);
        public Vector3 Normal(float x, float z)
        {
            float e = cell*.5f;
            return Vector3.Normalize(new Vector3(Height(x-e, z)-Height(x+e, z), 2*e, Height(x, z-e)-Height(x, z+e)));
        }
        public Vector3 Normal(int i)
        {
            int x = i%wide, z = i/wide;
            float a = H[x > 0 ? i-1 : i], b = H[x < n ? i+1 : i], c = H[z > 0 ? i-wide : i], d = H[z < n ? i+wide : i];
            return Vector3.Normalize(new Vector3((a-b)/((x > 0 && x < n ? 2 : 1)*cell), 1, (c-d)/((z > 0 && z < n ? 2 : 1)*cell)));
        }

        /// First half: everything that nature did.
        public void Raise()
        {
            pits.Clear();
            var order = new List<Landform>(forms);
            // Plains level what is below them, so they come after the mountains; craters are the last to be made.
            int Turn(Form f) => f == Form.Plain ? 1 : f == Form.Basin || f == Form.Valley ? 2 : f == Form.Crater ? 3 : 0;
            order.Sort((a, b) => Turn(a.kind) != Turn(b.kind) ? Turn(a.kind).CompareTo(Turn(b.kind)) : a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z));
            Parallel.For(0, wide, j =>
            {
                for (int i = 0; i < wide; i++)
                {
                    int k = i+j*wide; float x = X(k), z = Z(k);
                    float y = swell <= 0 ? 0 : swell*1.5f*Maths.Fractal(x/swellSize, z/swellSize, seed, 4);
                    foreach (var f in order) y = f.Apply(y, x, z);
                    if (sculpt != null) y += sculpt.Height(x/size+.5f, z/size+.5f);
                    natural[k] = H[k] = y; busy[k] = false; road[k] = 0; field[k] = 0;
                }
            });
            Parallel.For(0, wide, j =>
            {
                for (int i = 0; i < wide; i++)
                {
                    int k = i+j*wide; float x = X(k), z = Z(k);
                    float steep = 1-Normal(k).Y, wood = Maths.Fractal(x*.011f, z*.011f, seed+90, 3);
                    cover[k] = Math.Clamp(green*.62f+wood*.55f-steep*.5f, 0, 1);
                    // Water collects where the ground is hollow.
                    float mean = (Around(k, 3, 0)+Around(k, -3, 0)+Around(k, 0, 3)+Around(k, 0, -3))*.25f;
                    moist[k] = Math.Clamp(.30f+(mean-natural[k])*.22f-steep, 0, .62f);
                    if (sculpt == null) continue;
                    float u = x/size+.5f, v = z/size+.5f;
                    road[k] = sculpt.Paint(1, u, v); moist[k] = MathF.Max(moist[k], sculpt.Paint(3, u, v));
                    field[k] = sculpt.Paint(4, u, v); cover[k] = Math.Clamp(cover[k]+(sculpt.Paint(2, u, v)-.5f*sculpt.Paint(5, u, v))*1.6f, 0, 1);
                    if (road[k] > .3f) busy[k] = true;
                }
            });
        }
        float Around(int k, int dx, int dz)
        {
            int x = Math.Clamp(k%wide+dx, 0, n), z = Math.Clamp(k/wide+dz, 0, n);
            return natural[x+z*wide];
        }
        internal float[] weight, goal;
        internal void Stamp(int k, float target, float w)
        {
            if (w <= 0) return;
            float a = weight[k] > .999f ? 1e6f : weight[k]/(1-weight[k]), b = w > .999f ? 1e6f : w/(1-w);
            goal[k] = a >= 1e6f && b >= 1e6f ? MathF.Min(goal[k], target) : (goal[k]*a+target*b)/(a+b);
            weight[k] = MathF.Max(weight[k], w);
        }
        internal void Begin() { weight = new float[H.Length]; goal = new float[H.Length]; }
        internal void Commit()
        {
            for (int k = 0; k < H.Length; k++) if (weight[k] > 0) H[k] = Maths.Mix(H[k], goal[k], weight[k]);
        }
        /// Buildings: a level place with a short bank around it. Roads that were cut before keep their bed.
        public void Level()
        {
            foreach (var p in pads)
            {
                float t = p.yaw*MathF.PI/180, c = MathF.Cos(t), s = MathF.Sin(t);
                float flat = cell*1.45f, soft = MathF.Max(5, cell*2), reach = MathF.Sqrt(p.w*p.w+p.d*p.d)*.5f+flat+soft;
                float y = p.fixedHeight ? p.y : Height(p.x, p.z);
                Near(p.x, p.z, reach, k =>
                {
                    float dx = X(k)-p.x, dz = Z(k)-p.z, u = MathF.Abs(dx*c-dz*s)-p.w*.5f, v = MathF.Abs(dx*s+dz*c)-p.d*.5f;
                    float d = MathF.Sqrt(MathF.Max(0, u)*MathF.Max(0, u)+MathF.Max(0, v)*MathF.Max(0, v));
                    if (d < .8f) busy[k] = true;
                    float w = (1-Maths.Ease(flat, flat+soft, d))*(1-(weight != null ? weight[k] : 0));
                    H[k] = Maths.Mix(H[k], y-.02f, w);
                });
            }
        }
        public void Near(float x, float z, float reach, Action<int> visit)
        {
            int i0 = Math.Max(0, (int)MathF.Ceiling((x-reach+size*.5f)/cell)), i1 = Math.Min(n, (int)MathF.Floor((x+reach+size*.5f)/cell));
            int j0 = Math.Max(0, (int)MathF.Ceiling((z-reach+size*.5f)/cell)), j1 = Math.Min(n, (int)MathF.Floor((z+reach+size*.5f)/cell));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) visit(i+j*wide);
        }
    }

    /// Brush strokes, stored apart from the landforms so that moving a mountain never destroys them.
    /// Channel 0 is height in centimetres, 1 track, 2 wood floor, 3 mud, 4 field, 5 bare ground.
    public sealed class Sculpt
    {
        public const int Side = 257, Channels = 6;
        public readonly short[] height = new short[Side*Side];
        public readonly byte[][] paint = new byte[Channels][];
        public Sculpt() { for (int k = 1; k < Channels; k++) paint[k] = new byte[Side*Side]; }
        static void Spot(ref float u, ref float v, out int k)
        {
            u = Math.Clamp(u, 0, 1)*(Side-1); v = Math.Clamp(v, 0, 1)*(Side-1);
            int i = Math.Min((int)u, Side-2), j = Math.Min((int)v, Side-2); u -= i; v -= j; k = i+j*Side;
        }
        public float Height(float u, float v)
        {
            Spot(ref u, ref v, out int k);
            return Maths.Mix(Maths.Mix(height[k], height[k+1], u), Maths.Mix(height[k+Side], height[k+Side+1], u), v)*.01f;
        }
        public float Paint(int channel, float u, float v)
        {
            Spot(ref u, ref v, out int k); var p = paint[channel];
            return Maths.Mix(Maths.Mix(p[k], p[k+1], u), Maths.Mix(p[k+Side], p[k+Side+1], u), v)/255f;
        }
        public enum Tool { Raise, Lower, Flatten, Smooth, Track, Wood, Mud, Field, Bare, Erase }
        /// One dab. Positions are metres from the centre; `level` is the wanted height change for Flatten (centimetres per point).
        public void Dab(Tool tool, float x, float z, float radius, float strength, float size, Func<float, float, float> flatten = null)
        {
            float step = size/(Side-1);
            int i0 = Math.Max(0, (int)((x-radius+size*.5f)/step)), i1 = Math.Min(Side-1, (int)((x+radius+size*.5f)/step)+1);
            int j0 = Math.Max(0, (int)((z-radius+size*.5f)/step)), j1 = Math.Min(Side-1, (int)((z+radius+size*.5f)/step)+1);
            var old = tool == Tool.Smooth ? (short[])height.Clone() : null;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float px = i*step-size*.5f, pz = j*step-size*.5f, d = MathF.Sqrt((px-x)*(px-x)+(pz-z)*(pz-z));
                float w = Maths.Smooth(1-d/radius)*strength; if (w <= 0) continue;
                int k = i+j*Side;
                switch (tool)
                {
                    case Tool.Raise: height[k] = Short(height[k]+w*100); break;
                    case Tool.Lower: height[k] = Short(height[k]-w*100); break;
                    case Tool.Flatten: if (flatten != null) height[k] = Short(height[k]+flatten(px, pz)*100*Math.Min(1, w)); break;
                    case Tool.Smooth:
                        int a = Math.Max(0, i-1), b = Math.Min(Side-1, i+1), c = Math.Max(0, j-1), e = Math.Min(Side-1, j+1);
                        height[k] = Short(Maths.Mix(old[k], (old[a+j*Side]+old[b+j*Side]+old[i+c*Side]+old[i+e*Side])*.25f, Math.Min(1, w))); break;
                    case Tool.Erase:
                        height[k] = Short(height[k]*(1-Math.Min(1, w)));
                        for (int q = 1; q < Channels; q++) paint[q][k] = (byte)(paint[q][k]*(1-Math.Min(1, w))); break;
                    default:
                        int ch = 1+(int)tool-(int)Tool.Track; float top = ch == 1 ? 130 : 255;     // a track stays below the tarmac range
                        paint[ch][k] = (byte)Math.Clamp(paint[ch][k]+w*255, paint[ch][k], MathF.Max(paint[ch][k], top)); break;
                }
            }
        }
        static short Short(float v) => (short)Math.Clamp(MathF.Round(v), -32000, 32000);
        public bool Empty { get { foreach (var h in height) if (h != 0) return false; for (int k = 1; k < Channels; k++) foreach (var b in paint[k]) if (b != 0) return false; return true; } }
        public string Save()
        {
            if (Empty) return "";
            var raw = new byte[Side*Side*(1+Channels)];
            for (int k = 0; k < height.Length; k++) { raw[k] = (byte)(height[k]&255); raw[k+height.Length] = (byte)((height[k]>>8)&255); }
            for (int c = 1; c < Channels; c++) Buffer.BlockCopy(paint[c], 0, raw, height.Length*(c+1), height.Length);
            using (var m = new System.IO.MemoryStream())
            {
                using (var z = new System.IO.Compression.DeflateStream(m, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
                return Convert.ToBase64String(m.ToArray());
            }
        }
        public static Sculpt Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var raw = new byte[Side*Side*(1+Channels)];
            try
            {
                using (var z = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(Convert.FromBase64String(text)), System.IO.Compression.CompressionMode.Decompress))
                {
                    int got = 0, r; while (got < raw.Length && (r = z.Read(raw, got, raw.Length-got)) > 0) got += r;
                    if (got != raw.Length) return null;
                }
            }
            catch (FormatException) { return null; }
            catch (System.IO.InvalidDataException) { return null; }
            var s = new Sculpt(); int n = s.height.Length;
            for (int k = 0; k < n; k++) s.height[k] = (short)(raw[k]|raw[k+n]<<8);
            for (int c = 1; c < Channels; c++) Buffer.BlockCopy(raw, n*(c+1), s.paint[c], 0, n);
            return s;
        }
    }
}
