using System;
using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    /// What a tyre stands on.
    public enum Sole { Soil, Paved, Dirt, Gravel, Wood, Water }

    /// Where feet and wheels rest: the drawn surface of roads, bridges, railways and trench floors, not the soil below them.
    public sealed class Deck
    {
        const float Cell = 4;
        struct Face { public Vector3 a, b, c; public Sole sole; }
        readonly Dictionary<(int, int), List<Face>> map = new Dictionary<(int, int), List<Face>>(), pool = new Dictionary<(int, int), List<Face>>();
        static readonly Sole[] soles = Soles();
        static Sole[] Soles()
        {
            var s = new Sole[64]; for (int i = 0; i < 64; i++) s[i] = Sole.Dirt;
            foreach (var k in new[]{"Asphalt", "Cobble", "Concrete", "StoneBlock", "Paint"}) s[LineStyle.Skins[k].slice] = Sole.Paved;
            s[LineStyle.Skins["Gravel"].slice] = Sole.Gravel; s[LineStyle.Skins["WoodPlank"].slice] = s[LineStyle.Skins["WoodBeam"].slice] = Sole.Wood; return s;
        }
        public Deck(Network net)
        {
            foreach (var l in net.lines)
            {
                if (l.style.family == Family.Follower) continue;
                if (l.style.family == Family.River) File(l.water, pool); else File(l.solid, map);
            }
        }
        static void File(Shape s, Dictionary<(int, int), List<Face>> to)
        {
            for (int i = 0; i+2 < s.t.Count; i += 3)
            {
                Vector3 a = s.v[s.t[i]], b = s.v[s.t[i+1]], c = s.v[s.t[i+2]], n = Vector3.Cross(b-a, c-a);
                if (n.Y <= 0 || n.Y*n.Y < .5f*n.LengthSquared()) continue;
                int x0 = Key(MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Key(MathF.Max(a.X, MathF.Max(b.X, c.X))), z0 = Key(MathF.Min(a.Z, MathF.Min(b.Z, c.Z))), z1 = Key(MathF.Max(a.Z, MathF.Max(b.Z, c.Z)));
                var sole = soles[Math.Clamp((int)(s.code[s.t[i]].X*64), 0, 63)];
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                {
                    if (!to.TryGetValue((x, z), out var list)) to[(x, z)] = list = new List<Face>();
                    list.Add(new Face { a = a, b = b, c = c, sole = sole });
                }
            }
        }
        static int Key(float v) => (int)MathF.Floor(v/Cell);
        /// Highest surface at this place that is not above `limit`.
        public bool Top(float x, float z, float limit, out float y, out Vector3 normal) => Find(map, x, z, limit, out y, out normal, out _);
        static bool Find(Dictionary<(int, int), List<Face>> where, float x, float z, float limit, out float y, out Vector3 normal, out Sole sole)
        {
            y = float.MinValue; normal = Vector3.UnitY; sole = Sole.Soil;
            if (!where.TryGetValue((Key(x), Key(z)), out var list)) return false;
            foreach (var f in list)
            {
                float d = (f.b.Z-f.c.Z)*(f.a.X-f.c.X)+(f.c.X-f.b.X)*(f.a.Z-f.c.Z); if (MathF.Abs(d) < 1e-9f) continue;
                float u = ((f.b.Z-f.c.Z)*(x-f.c.X)+(f.c.X-f.b.X)*(z-f.c.Z))/d, v = ((f.c.Z-f.a.Z)*(x-f.c.X)+(f.a.X-f.c.X)*(z-f.c.Z))/d;
                if (u < -1e-4f || v < -1e-4f || u+v > 1.0001f) continue;
                float h = u*f.a.Y+v*f.b.Y+(1-u-v)*f.c.Y; if (h > limit || h <= y) continue;
                y = h; sole = f.sole; normal = Vector3.Normalize(Vector3.Cross(f.b-f.a, f.c-f.a));
            }
            return y > float.MinValue;
        }
        /// Height of the water surface at this place.
        public bool Water(float x, float z, out float y) => Find(pool, x, z, float.MaxValue, out y, out _, out _);
        /// What a wheel whose contact point is at height y rolls on.
        public static Sole Under(Relief land, Deck deck, float x, float y, float z)
        {
            if (deck == null) return Sole.Soil;
            if (Find(deck.map, x, z, y+.3f, out float top, out _, out var sole) && top > land.Height(x, z)-.04f && top > y-.5f) return sole;
            return deck.Water(x, z, out float pool) && y < pool-.03f ? Sole.Water : Sole.Soil;
        }
        public static float Stand(Relief land, Deck deck, float x, float z, float limit, out Vector3 normal)
        {
            float y = land.Height(x, z); normal = land.Normal(x, z);
            if (deck != null && deck.Top(x, z, limit, out float d, out var n) && d > y-.02f) { y = d; normal = n; }
            return y;
        }
    }
}
