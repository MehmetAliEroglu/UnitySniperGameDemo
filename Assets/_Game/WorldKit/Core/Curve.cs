using System;
using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    /// Smooth path through control points (centripetal Catmull-Rom), resampled at an even spacing.
    /// Only x and z are smoothed here; heights are worked out later by Network.
    public sealed class Curve
    {
        public readonly Vector2[] P;      // even samples
        public readonly Vector2[] T;      // unit directions
        public readonly float[] S;        // metres from the start
        public readonly float[] Knot;     // distance at which every control point lies
        public readonly float Length;
        public readonly bool Closed;
        public int Count => P.Length;

        public Curve(IList<Vector2> control, bool closed, float step)
        {
            var c = new List<Vector2>();
            foreach (var p in control) if (c.Count == 0 || Vector2.Distance(c[c.Count-1], p) > .05f) c.Add(p);
            int source = control.Count;
            if (closed && c.Count > 2 && Vector2.Distance(c[0], c[c.Count-1]) < .05f) c.RemoveAt(c.Count-1);
            Closed = closed && c.Count > 2;
            if (c.Count < 2)
            {
                var only = c.Count > 0 ? c[0] : Vector2.Zero;
                P = new[]{only}; T = new[]{Vector2.UnitY}; S = new float[1]; Knot = new float[Math.Max(1, source)];
                return;
            }
            var fine = new List<Vector2>(); var at = new List<float>(); var knots = new List<float>();
            float run = 0;
            int spans = Closed ? c.Count : c.Count-1;
            for (int i = 0; i < spans; i++)
            {
                Vector2 b = c[i], d = c[(i+1)%c.Count];
                Vector2 a = i > 0 ? c[i-1] : Closed ? c[c.Count-1] : b*2-d;
                Vector2 e = i+2 < c.Count ? c[i+2] : Closed ? c[(i+2)%c.Count] : d*2-b;
                knots.Add(run);
                int n = Math.Max(4, (int)(Vector2.Distance(b, d)/.25f));
                for (int k = 0; k < n; k++)
                {
                    var q = Spline(a, b, d, e, k/(float)n);
                    if (fine.Count > 0) run += Vector2.Distance(fine[fine.Count-1], q);
                    fine.Add(q); at.Add(run);
                    if (k == 0) knots[knots.Count-1] = run;
                }
            }
            var last = Closed ? c[0] : c[c.Count-1];
            run += Vector2.Distance(fine[fine.Count-1], last); fine.Add(last); at.Add(run); knots.Add(run);
            Length = run;
            int m = Math.Max(1, (int)Math.Round(run/Math.Max(.1f, step)));
            P = new Vector2[m+1]; S = new float[m+1]; T = new Vector2[m+1];
            for (int k = 0, j = 0; k <= m; k++)
            {
                float s = run*k/m;
                while (j < fine.Count-2 && at[j+1] < s) j++;
                float gap = at[j+1]-at[j];
                P[k] = Vector2.Lerp(fine[j], fine[j+1], gap > 1e-6f ? Math.Min(1, (s-at[j])/gap) : 0); S[k] = s;
            }
            for (int k = 0; k <= m; k++)
            {
                Vector2 a = k > 0 ? P[k-1] : Closed ? P[m-1] : P[0], b = k < m ? P[k+1] : Closed ? P[1] : P[m];
                var d = b-a; T[k] = d.LengthSquared() > 1e-10f ? Vector2.Normalize(d) : Vector2.UnitY;
            }
            // Repeated points collapse, so hand every original point the nearest kept one.
            Knot = new float[source];
            for (int i = 0, k = -1; i < source; i++)
            {
                if (k < 0 || k+1 < c.Count && Vector2.DistanceSquared(control[i], c[k+1]) < 1e-9f) k++;
                Knot[i] = knots[Math.Min(Math.Max(k, 0), knots.Count-1)];
            }
        }
        static Vector2 Spline(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float u)
        {
            float t0 = 0, t1 = t0+Gap(a, b), t2 = t1+Gap(b, c), t3 = t2+Gap(c, d), t = t1+(t2-t1)*u;
            Vector2 A1 = (a*(t1-t)+b*(t-t0))/(t1-t0), A2 = (b*(t2-t)+c*(t-t1))/(t2-t1), A3 = (c*(t3-t)+d*(t-t2))/(t3-t2);
            Vector2 B1 = (A1*(t2-t)+A2*(t-t0))/(t2-t0), B2 = (A2*(t3-t)+A3*(t-t1))/(t3-t1);
            return (B1*(t2-t)+B2*(t-t1))/(t2-t1);
        }
        static float Gap(Vector2 a, Vector2 b) => MathF.Max(.02f, MathF.Sqrt(Vector2.Distance(a, b)));

        public int Index(float s) => Math.Clamp((int)(s/Math.Max(1e-6f, Length)*(P.Length-1)), 0, Math.Max(0, P.Length-2));
        public Vector2 At(float s, out Vector2 dir)
        {
            if (P.Length < 2) { dir = T[0]; return P[0]; }
            s = Math.Clamp(s, 0, Length); int k = Index(s); float u = Math.Clamp((s-S[k])/(S[k+1]-S[k]), 0, 1);
            dir = Vector2.Normalize(Vector2.Lerp(T[k], T[k+1], u)+new Vector2(1e-7f, 0));
            return Vector2.Lerp(P[k], P[k+1], u);
        }
        public float Mix(float[] values, float s)
        {
            if (P.Length < 2) return values[0];
            s = Math.Clamp(s, 0, Length); int k = Index(s);
            return values[k]+(values[k+1]-values[k])*Math.Clamp((s-S[k])/(S[k+1]-S[k]), 0, 1);
        }
        /// Distance along the path of the closest point; side is positive on the right hand.
        public float Nearest(Vector2 q, out float distance, out float side)
        {
            float best = float.MaxValue, at = 0; side = 0;
            for (int k = 0; k+1 < P.Length || k == 0; k++)
            {
                if (P.Length < 2) { best = Vector2.DistanceSquared(q, P[0]); break; }
                var d = P[k+1]-P[k]; float l = d.LengthSquared(), u = l > 1e-9f ? Math.Clamp(Vector2.Dot(q-P[k], d)/l, 0, 1) : 0;
                float e = Vector2.DistanceSquared(q, P[k]+d*u);
                if (e < best) { best = e; at = S[k]+(S[k+1]-S[k])*u; side = (q.X-P[k].X)*d.Y-(q.Y-P[k].Y)*d.X; }
            }
            distance = MathF.Sqrt(best); side = side >= 0 ? distance : -distance;
            return at;
        }
    }

    public static class Maths
    {
        public static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t*t*(3-2*t); }
        public static float Ease(float a, float b, float x) => Smooth((x-a)/(b-a));
        public static float Mix(float a, float b, float t) => a+(b-a)*t;
        public static Vector2 Right(Vector2 dir) => new Vector2(dir.Y, -dir.X);      // x east, y north
        public static uint Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x*374761393u+(uint)z*668265263u+(uint)seed*2246822519u;
                h = (h^(h>>13))*1274126177u; h ^= h>>16; h *= 2654435761u; return h^(h>>15);
            }
        }
        public static float Unit(int x, int z, int seed) => (Hash(x, z, seed)&0xffffff)/16777216f;
        static float Slope(int x, int z, int seed, float u, float v)
        {
            float a = Unit(x, z, seed)*MathF.PI*2;
            return MathF.Cos(a)*u+MathF.Sin(a)*v;
        }
        /// Gradient noise, about -0.7..0.7
        public static float Noise(float x, float z, int seed)
        {
            int a = (int)MathF.Floor(x), b = (int)MathF.Floor(z); float u = x-a, v = z-b;
            float f = u*u*u*(u*(u*6-15)+10), g = v*v*v*(v*(v*6-15)+10);
            return Mix(Mix(Slope(a, b, seed, u, v), Slope(a+1, b, seed, u-1, v), f),
                Mix(Slope(a, b+1, seed, u, v-1), Slope(a+1, b+1, seed, u-1, v-1), f), g);
        }
        public static float Fractal(float x, float z, int seed, int octaves)
        {
            float sum = 0, gain = 1;
            for (int k = 0; k < octaves; k++) { sum += gain*Noise(x, z, seed+k*17); x = x*1.96f+5.3f; z = z*1.96f-2.7f; gain *= .5f; }
            return sum;
        }
        /// Sharp crests: 0..1, octaves follow the crests below them.
        public static float Ridged(float x, float z, int seed, int octaves)
        {
            float sum = 0, gain = .5f, follow = 1, total = 0;
            for (int k = 0; k < octaves; k++)
            {
                float r = 1-MathF.Min(1, MathF.Abs(Noise(x, z, seed+k*31))*2.1f); r *= r;
                sum += r*gain*follow; total += gain; follow = Math.Clamp(r*1.5f, 0, 1);
                x = x*2.03f+1.7f; z = z*2.03f+9.2f; gain *= .5f;
            }
            return sum/total;
        }
    }
}
