using System;
using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    /// Where feet and wheels rest: the drawn surface of roads, bridges, railways and trench floors, not the soil below them.
    public sealed class Deck
    {
        const float Cell = 4;
        struct Face { public Vector3 a, b, c; }
        readonly Dictionary<(int, int), List<Face>> map = new Dictionary<(int, int), List<Face>>();
        public Deck(Network net)
        {
            foreach (var l in net.lines)
            {
                if (l.style.family == Family.Follower || l.style.family == Family.River) continue;
                var s = l.solid;
                for (int i = 0; i+2 < s.t.Count; i += 3)
                {
                    Vector3 a = s.v[s.t[i]], b = s.v[s.t[i+1]], c = s.v[s.t[i+2]], n = Vector3.Cross(b-a, c-a);
                    if (n.Y <= 0 || n.Y*n.Y < .5f*n.LengthSquared()) continue;
                    int x0 = Key(MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Key(MathF.Max(a.X, MathF.Max(b.X, c.X))), z0 = Key(MathF.Min(a.Z, MathF.Min(b.Z, c.Z))), z1 = Key(MathF.Max(a.Z, MathF.Max(b.Z, c.Z)));
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                    {
                        if (!map.TryGetValue((x, z), out var list)) map[(x, z)] = list = new List<Face>();
                        list.Add(new Face { a = a, b = b, c = c });
                    }
                }
            }
        }
        static int Key(float v) => (int)MathF.Floor(v/Cell);
        /// Highest surface at this place that is not above `limit`.
        public bool Top(float x, float z, float limit, out float y, out Vector3 normal)
        {
            y = float.MinValue; normal = Vector3.UnitY;
            if (!map.TryGetValue((Key(x), Key(z)), out var list)) return false;
            foreach (var f in list)
            {
                float d = (f.b.Z-f.c.Z)*(f.a.X-f.c.X)+(f.c.X-f.b.X)*(f.a.Z-f.c.Z); if (MathF.Abs(d) < 1e-9f) continue;
                float u = ((f.b.Z-f.c.Z)*(x-f.c.X)+(f.c.X-f.b.X)*(z-f.c.Z))/d, v = ((f.c.Z-f.a.Z)*(x-f.c.X)+(f.a.X-f.c.X)*(z-f.c.Z))/d;
                if (u < -1e-4f || v < -1e-4f || u+v > 1.0001f) continue;
                float h = u*f.a.Y+v*f.b.Y+(1-u-v)*f.c.Y; if (h > limit || h <= y) continue;
                y = h; normal = Vector3.Normalize(Vector3.Cross(f.b-f.a, f.c-f.a));
            }
            return y > float.MinValue;
        }
        public static float Stand(Relief land, Deck deck, float x, float z, float limit, out Vector3 normal)
        {
            float y = land.Height(x, z); normal = land.Normal(x, z);
            if (deck != null && deck.Top(x, z, limit, out float d, out var n) && d > y-.02f) { y = d; normal = n; }
            return y;
        }
    }
}
