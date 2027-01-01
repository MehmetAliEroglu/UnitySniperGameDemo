using System;
using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    /// One line as the user drew it.
    public sealed class LineSpec
    {
        public LineKind kind;
        public readonly List<Vector3> points = new List<Vector3>();     // y: metres above (or below) the ground
        public readonly List<bool> bridge = new List<bool>();           // the stretch after this point hangs in the air
        public bool closed;
        public float width = 1;
    }
    public struct Placed { public string key; public Vector3 p; public float yaw, pitch, stretch; }

    /// A solved line: path, heights, where junctions cut it, and everything needed to draw it.
    public sealed class Line
    {
        public LineSpec spec; public LineStyle style; public Curve curve;
        public float half;
        public float[] y, dig;                 // height and trench depth at every sample
        public bool[] air;                     // bridge deck
        public readonly List<Vector2> spans = new List<Vector2>();      // stretches that are drawn, between junctions
        public readonly List<(float s0, float s1, int dir, Joint node)> cuts = new List<(float, float, int, Joint)>();
        public Shape solid = new Shape(), loose = new Shape(), water = new Shape();
        public readonly List<Placed> modules = new List<Placed>();
        internal int index;
        public float Y(float s) => curve.Mix(y, s);
        public float Dig(float s) => curve.Mix(dig, s);
        public bool Air(float s) => air[curve.Index(Math.Clamp(s, 0, curve.Length))];
    }
    public struct Arm { public Line line; public float s, trim; public int dir; public float angle; public Vector2 out_; }
    public sealed class Joint
    {
        public Vector3 p; public Line lead; public float leadS;
        public readonly List<Arm> arms = new List<Arm>();
        public readonly List<(Line line, float s)> members = new List<(Line, float)>();
        internal readonly HashSet<Line> sunk = new HashSet<Line>();
        internal List<Vector3> rim;            // finished outline, for the ground below
    }

    public sealed class Network
    {
        public readonly Relief ground;
        public readonly List<Line> lines = new List<Line>();
        public readonly List<Joint> joints = new List<Joint>();
        const float Step = 1, Drop = .11f;

        public Network(Relief relief, IEnumerable<LineSpec> specs)
        {
            ground = relief;
            foreach (var s in specs)
            {
                var style = LineStyle.Of(s.kind, ground.Crumb);
                var flat = new List<Vector2>(); foreach (var p in s.points) flat.Add(new Vector2(p.X, p.Z));
                var l = new Line { spec = s, style = style, index = lines.Count, curve = new Curve(flat, s.closed, Step) };
                l.half = s.kind == LineKind.River ? style.half*Math.Clamp(s.width, .4f, 12) : style.half;
                int n = l.curve.Count; l.y = new float[n]; l.dig = new float[n]; l.air = new bool[n];
                lines.Add(l);
            }
        }
        public void Solve()
        {
            ground.Begin();
            foreach (var l in lines) if (l.style.family == Family.River) River(l);
            foreach (var f in new[]{Family.Rail, Family.Road, Family.Trench}) { Join(f); }
            foreach (var l in lines) if (Built(l)) Profile(l);
            Agree();
            foreach (var j in joints) Trim(j);
            foreach (var l in lines) if (Built(l)) { Cut(l); Bed(l); }
            foreach (var j in joints) Corner(j);
            ground.Commit(); ground.Level();
            for (int k = 0; k < 8; k++) Clear();
            foreach (var l in lines)
                if (Built(l)) Draw(l);
                else if (l.style.family == Family.River) Water(l);
                else Follow(l);
        }
        static bool Built(Line l) => l.curve.Count > 1 && (l.style.family == Family.Road || l.style.family == Family.Rail || l.style.family == Family.Trench);

        // ------------------------------------------------------------------ heights
        float Offset(Line l, float s)
        {
            var k = l.curve.Knot; var p = l.spec.points;
            for (int i = 0; i+1 < k.Length; i++) if (s <= k[i+1]) return Maths.Mix(p[i].Y, p[i+1].Y, k[i+1] > k[i] ? Maths.Smooth((s-k[i])/(k[i+1]-k[i])) : 0);
            return p[p.Count-1].Y;
        }
        static void Blur(float[] y, bool[] pinned, int reach, int rounds)
        {
            int n = y.Length; var sum = new double[n+1];
            for (int r = 0; r < rounds; r++)
            {
                for (int i = 0; i < n; i++) sum[i+1] = sum[i]+y[i];
                for (int i = 0; i < n; i++)
                {
                    int w = Math.Min(reach, Math.Min(i, n-1-i));        // symmetric window: a straight slope stays what it is
                    if (pinned == null || !pinned[i]) y[i] = (float)((sum[i+w+1]-sum[i-w])/(2*w+1));
                }
            }
        }
        void River(Line l)
        {
            if (l.curve.Count < 2) return;
            int n = l.curve.Count;
            for (int i = 0; i < n; i++)
            {
                float low = float.MaxValue; var r = Maths.Right(l.curve.T[i]);
                for (int k = -2; k <= 2; k++) { var q = l.curve.P[i]+r*(l.half*.5f*k); low = MathF.Min(low, ground.Natural(q.X, q.Y)); }
                l.y[i] = low+Offset(l, l.curve.S[i]);
            }
            Blur(l.y, null, 10, 2);
            // Water never climbs: take the lower end as the mouth and keep every step level or falling.
            bool down = l.y[n-1] <= l.y[0];
            if (down) for (int i = 1; i < n; i++) l.y[i] = MathF.Min(l.y[i], l.y[i-1]);
            else for (int i = n-2; i >= 0; i--) l.y[i] = MathF.Min(l.y[i], l.y[i+1]);
            Blur(l.y, null, 6, 2);
            for (int i = 0; i < n; i++) l.y[i] -= .55f;
            float reach = l.half+ground.cell*1.5f+16, depth = l.style.depth*MathF.Min(1.8f, MathF.Sqrt(l.half/5)*1.1f);
            Along(l, reach, (k, s, d) =>
            {
                float water = l.Y(s), bed = water-depth*(1-Maths.Ease(.25f, 1, d/l.half)), edge = l.half;
                float bank = water+.45f+(d-edge-1.5f)*.16f, t = d < edge ? bed : Maths.Mix(water, bank, Maths.Ease(edge, edge+1.5f+ground.cell*.5f, d));
                float natural = ground.natural[k], soft = Math.Clamp(MathF.Abs(natural-water)*1.3f, 4, 16);
                ground.Stamp(k, t, 1-Maths.Ease(edge+1.5f, edge+1.5f+soft, d));
                ground.moist[k] = MathF.Max(ground.moist[k], 1.05f-Maths.Ease(edge-1, edge+6, d)*.7f);
                if (d < edge+.6f) ground.busy[k] = true;
            });
        }
        /// Visits every grid point within reach of a line once, with the distance and the place along it.
        void Along(Line l, float reach, Action<int, float, float> visit)
        {
            var best = new Dictionary<int, (float d, float s)>(); var c = l.curve;
            int stride = Math.Max(1, (int)(ground.cell/Step*.5f));
            for (int i = 0; i < c.Count; i = i == c.Count-1 ? c.Count : Math.Min(c.Count-1, i+stride))
            {
                int j = Math.Min(c.Count-1, i+stride), a = i == c.Count-1 ? Math.Max(0, i-stride) : i; if (i == c.Count-1) j = i;
                Vector2 p = c.P[a], v = c.P[j]-p; float ll = v.LengthSquared();
                ground.Near(c.P[i].X, c.P[i].Y, reach, k =>
                {
                    var q = new Vector2(ground.X(k), ground.Z(k)); float u = ll > 1e-9f ? Math.Clamp(Vector2.Dot(q-p, v)/ll, 0, 1) : 0;
                    float d = Vector2.Distance(q, p+v*u); if (d > reach) return;
                    if (!best.TryGetValue(k, out var o) || d < o.d) best[k] = (d, c.S[a]+(c.S[j]-c.S[a])*u);
                });
            }
            foreach (var b in best) visit(b.Key, b.Value.s, b.Value.d);
        }
        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float u, out float v)
        {
            Vector2 r = b-a, s = d-c; float k = r.X*s.Y-r.Y*s.X; u = v = 0; if (MathF.Abs(k) < 1e-7f) return false;
            var q = c-a; u = (q.X*s.Y-q.Y*s.X)/k; v = (q.X*r.Y-q.Y*r.X)/k;
            return u >= 0 && u < 1 && v >= 0 && v < 1;
        }
        static List<(float a, float b, float sin)> Crossings(Curve x, Curve y)
        {
            var list = new List<(float, float, float)>(); const int hop = 12;
            for (int i = 0; i < x.Count-1; i += hop) for (int j = 0; j < y.Count-1; j += hop)
            {
                int i1 = Math.Min(x.Count-1, i+hop), j1 = Math.Min(y.Count-1, j+hop);
                if (Vector2.Distance(x.P[i], y.P[j]) > (i1-i+j1-j)*1.3f+1) continue;
                for (int a = i; a < i1; a++) for (int b = j; b < j1; b++)
                    if (Cross(x.P[a], x.P[a+1], y.P[b], y.P[b+1], out float u, out float v))
                        list.Add((Maths.Mix(x.S[a], x.S[a+1], u), Maths.Mix(y.S[b], y.S[b+1], v), MathF.Abs(x.T[a].X*y.T[b].Y-x.T[a].Y*y.T[b].X)));
            }
            return list;
        }
        void Profile(Line l)
        {
            int n = l.curve.Count; var c = l.curve; bool trench = l.style.family == Family.Trench;
            for (int i = 0; i < n; i++) l.y[i] = ground.Natural(c.P[i].X, c.P[i].Y)+Offset(l, c.S[i]);
            var k = c.Knot;
            for (int p = 0; p+1 < k.Length; p++)
                if (p < l.spec.bridge.Count && l.spec.bridge[p]) for (int i = 0; i < n; i++) if (c.S[i] >= k[p] && c.S[i] <= k[p+1]) l.air[i] = true;
            // Rivers are bridged without being asked.
            var wet = new List<(float s, float level, float wide)>();
            foreach (var r in lines)
            {
                if (r.style.family != Family.River || trench || r.curve.Count < 2) continue;
                foreach (var x in Crossings(c, r.curve))
                {
                    float w = (r.half+2.2f)/MathF.Max(.35f, x.sin)+2; wet.Add((x.a, r.Y(x.b), w));
                    for (int i = 0; i < n; i++) if (MathF.Abs(c.S[i]-x.a) < w) l.air[i] = true;
                }
            }
            Deck(l);
            Blur(l.y, null, l.style.family == Family.Rail ? 26 : l.style.half > 7 ? 18 : l.style.half < 1 ? 3 : trench ? 4 : 10, 3);
            Grade(l, l.style.grade);
            foreach (var w in wet)
            {
                float need = w.level+2.3f-l.Y(w.s), run = MathF.Max(30, need*14); if (need <= 0) continue;
                for (int i = 0; i < n; i++) l.y[i] += need*(1-Maths.Ease(w.wide, w.wide+run, MathF.Abs(c.S[i]-w.s)));
            }
            Deck(l); Blur(l.y, null, trench ? 2 : 5, 1);
            for (int i = 0; i < n; i++)
            {
                l.dig[i] = 0; if (!trench) continue;
                l.dig[i] = l.style.depth;
            }
        }
        /// A bridge deck is straight between its ends, with a slight camber.
        static void Deck(Line l)
        {
            var c = l.curve;
            for (int i = 0; i < c.Count; i++)
            {
                if (!l.air[i]) continue;
                int j = i; while (j+1 < c.Count && l.air[j+1]) j++;
                float a = l.y[Math.Max(0, i-1)], b = l.y[Math.Min(c.Count-1, j+1)], len = MathF.Max(1, c.S[j]-c.S[i]);
                for (int k = i; k <= j; k++) { float u = (c.S[k]-c.S[i])/len; l.y[k] = Maths.Mix(a, b, u)+MathF.Min(.5f, len*.008f)*4*u*(1-u); }
                i = j;
            }
        }
        /// Limits the climb by cutting crests and filling dips, half each.
        static void Grade(Line l, float most)
        {
            int n = l.y.Length; var s = l.curve.S; float[] top = (float[])l.y.Clone(), low = (float[])l.y.Clone();
            for (int i = 1; i < n; i++) { float r = most*(s[i]-s[i-1]); top[i] = MathF.Max(top[i], top[i-1]-r); low[i] = MathF.Min(low[i], low[i-1]+r); }
            for (int i = n-2; i >= 0; i--) { float r = most*(s[i+1]-s[i]); top[i] = MathF.Max(top[i], top[i+1]-r); low[i] = MathF.Min(low[i], low[i+1]+r); }
            for (int i = 0; i < n; i++) l.y[i] = (top[i]+low[i])*.5f;
        }

        // ------------------------------------------------------------------ junctions
        void Join(Family family)
        {
            var set = lines.FindAll(l => l.style.family == family && l.curve.Count > 1);
            set.Sort((a, b) => a.style.rank != b.style.rank ? b.style.rank.CompareTo(a.style.rank) : a.index.CompareTo(b.index));
            var found = new List<(Vector2 p, Line a, float sa, Line b, float sb)>();
            foreach (var a in set)
            {
                foreach (var b in set)
                {
                    if (a == b) continue;
                    if (!a.curve.Closed) foreach (bool tail in new[]{false, true})
                    {
                        float s = tail ? a.curve.Length : 0; var q = a.curve.P[tail ? a.curve.Count-1 : 0];
                        float at = b.curve.Nearest(q, out float d, out _); if (d > b.half+1.2f) continue;
                        // Close to the other one's end: both end here.
                        if (!b.curve.Closed && at < 3+b.half) at = 0; else if (!b.curve.Closed && at > b.curve.Length-3-b.half) at = b.curve.Length;
                        if (at > 0 && at < b.curve.Length || a.index < b.index || Vector2.Distance(q, b.curve.At(at, out _)) < b.half+1.2f) found.Add((b.curve.At(at, out _), b, at, a, s));
                    }
                    if (a.index >= b.index) continue;
                    foreach (var x in Crossings(a.curve, b.curve))
                    {
                        if (Flown(a, x.a) || Flown(b, x.b)) continue;       // one passes over the other
                        found.Add((a.curve.At(x.a, out _), a, x.a, b, x.b));
                    }
                }
            }
            foreach (var f in found)
            {
                float near = MathF.Max(f.a.half, f.b.half)+2.5f; Joint node = null;
                foreach (var j in joints) if (j.members.Count > 0 && j.members[0].line.style.family == family && Vector2.Distance(new Vector2(j.p.X, j.p.Z), f.p) < near) { node = j; break; }
                if (node == null) joints.Add(node = new Joint { p = new Vector3(f.p.X, 0, f.p.Y) });
                foreach (var m in new[]{(f.a, f.sa), (f.b, f.sb)})
                {
                    bool known = false;
                    foreach (var o in node.members) if (o.line == m.Item1 && MathF.Abs(o.s-m.Item2) < near*2) known = true;
                    if (!known) node.members.Add(m);
                }
            }
            foreach (var j in joints)
            {
                if (j.members.Count == 0 || j.members[0].line.style.family != family) continue;
                j.members.Sort((a, b) => a.line.style.rank != b.line.style.rank ? b.line.style.rank.CompareTo(a.line.style.rank) : Through(a) != Through(b) ? Through(b).CompareTo(Through(a)) : a.line.index.CompareTo(b.line.index));
                j.lead = j.members[0].line; j.leadS = j.members[0].s;
            }
        }
        static int Through((Line line, float s) m) => m.line.curve.Closed || m.s > m.line.half+3 && m.s < m.line.curve.Length-m.line.half-3 ? 1 : 0;
        static bool Flown(Line l, float s)
        {
            var k = l.curve.Knot;
            for (int p = 0; p+1 < k.Length; p++) if (p < l.spec.bridge.Count && l.spec.bridge[p] && s >= k[p] && s <= k[p+1]) return true;
            return false;
        }
        /// Bends the lesser road so that everybody meets at the height of the leading one.
        void Agree()
        {
            // Junctions only a few steps apart share one height, otherwise the road between them would be a ramp.
            var group = new int[joints.Count]; for (int i = 0; i < group.Length; i++) group[i] = i;
            for (int a = 0; a < joints.Count; a++) for (int b = a+1; b < joints.Count; b++)
            {
                bool close = false;
                foreach (var m in joints[a].members) foreach (var o in joints[b].members)
                    if (m.line == o.line) { float way = MathF.Abs(m.s-o.s); if (m.line.curve.Closed) way = MathF.Min(way, m.line.curve.Length-way); if (way < 34) close = true; }
                if (close && group[a] != group[b]) { int from = group[b]; for (int i = 0; i < group.Length; i++) if (group[i] == from) group[i] = group[a]; }
            }
            var level = new float[joints.Count];
            for (int g = 0; g < joints.Count; g++) { float sum = 0, all = 0; for (int i = 0; i < joints.Count; i++) if (group[i] == g) { sum += joints[i].lead.Y(joints[i].leadS); all++; } level[g] = all > 1 ? sum/all : float.NaN; }
            for (int round = 0; round < 12; round++)
                for (int jn = 0; jn < joints.Count; jn++)
                {
                    var j = joints[jn]; bool shared = !float.IsNaN(level[group[jn]]); float y = shared ? level[group[jn]] : j.lead.Y(j.leadS);
                    foreach (var m in j.members)
                    {
                        if (m.line == j.lead && !shared) continue;
                        float gap = y-m.line.Y(m.s); if (MathF.Abs(gap) < .002f) continue;
                        float run = Math.Clamp(MathF.Abs(gap)*12, m.line.half < 1 ? 10 : 24, 110); var c = m.line.curve;
                        // Leave the height of a neighbouring junction alone.
                        foreach (var other in joints) if (other != j) foreach (var o in other.members) if (o.line == m.line) { float way = MathF.Abs(o.s-m.s); if (way > 1) run = MathF.Min(run, MathF.Max(3, way-8.5f)); }
                        for (int i = 0; i < c.Count; i++)
                        {
                            float d = MathF.Abs(c.S[i]-m.s); if (c.Closed) d = MathF.Min(d, c.Length-d);
                            if (d < run+4) m.line.y[i] += gap*(1-Maths.Ease(4, run+4, d));
                        }
                    }
                }
            Ease();
            foreach (var j in joints) j.p.Y = j.lead.Y(j.leadS);
            foreach (var l in lines)
            {
                if (l.style.family != Family.Trench || l.curve.Closed) continue;
                // A trench that ends nowhere climbs out of the ground.
                bool head = true, tail = true;
                foreach (var j in joints) foreach (var m in j.members) if (m.line == l) { if (m.s < 1) head = false; if (m.s > l.curve.Length-1) tail = false; }
                float way = MathF.Min(5, l.curve.Length*.3f);
                for (int i = 0; i < l.curve.Count; i++)
                {
                    float s = l.curve.S[i], e = l.curve.Length-s;
                    if (head) l.dig[i] *= Maths.Smooth(s/way); if (tail) l.dig[i] *= Maths.Smooth(e/way);
                }
            }
        }
        /// Where several junctions crowd together the bends above can add up to a cliff: share the climb along the roads until none is too steep.
        void Ease()
        {
            if (joints.Count < 2) return;
            for (int round = 0; round < 240; round++)
            {
                bool steep = false;
                foreach (var l in lines)
                {
                    if (l.style.family == Family.Follower || l.style.family == Family.River || l.curve.Count < 3) continue; float limit = l.style.grade*1.7f+.1f;
                    for (int way = 0; way < 2; way++)
                        for (int k = 1; k < l.curve.Count; k++)
                        {
                            int i = way == 0 ? k : l.curve.Count-k; float most = (l.curve.S[i]-l.curve.S[i-1])*limit, gap = l.y[i]-l.y[i-1], over = MathF.Abs(gap)-most; if (over <= 1e-4f) continue;
                            if (over > most*.12f) steep = true; float move = MathF.Sign(gap)*over*.5f; l.y[i] -= move; l.y[i-1] += move;
                        }
                }
                if (round > 0 && !steep) break;
                foreach (var j in joints)
                {
                    float y = 0; foreach (var m in j.members) y += m.line.Y(m.s)/j.members.Count;
                    foreach (var m in j.members) Tie(m.line, m.s, y-m.line.Y(m.s), 3, 3);
                }
            }
            for (int k = 0; k < 4; k++) foreach (var j in joints) { float y = j.lead.Y(j.leadS); foreach (var m in j.members) if (m.line != j.lead) Tie(m.line, m.s, y-m.line.Y(m.s), 3, 6); }
        }
        static void Tie(Line l, float s, float gap, float flat, float run)
        {
            if (MathF.Abs(gap) < 1e-4f) return;
            for (int i = 0; i < l.curve.Count; i++) { float d = MathF.Abs(l.curve.S[i]-s); if (l.curve.Closed) d = MathF.Min(d, l.curve.Length-d); if (d < flat+run) l.y[i] += gap*(1-Maths.Ease(flat, flat+run, d)); }
        }
        void Trim(Joint j)
        {
            foreach (var m in j.members)
            {
                var c = m.line.curve; bool end = Through(m) == 0;
                if (!end || m.s <= c.Length*.5f) Arm(j, m.line, m.s, 1);
                if (!end || m.s > c.Length*.5f) Arm(j, m.line, m.s, -1);
            }
            j.arms.Sort((a, b) => a.angle != b.angle ? a.angle.CompareTo(b.angle) : a.line.index.CompareTo(b.line.index));
            // Roads that part at a very sharp angle simply run into each other, the lesser one a little lower.
            for (bool again = true; again && j.arms.Count > 1;)
            {
                again = false;
                for (int i = 0; i < j.arms.Count && !again; i++)
                {
                    int k = (i+1)%j.arms.Count; float turn = j.arms[k].angle-j.arms[i].angle; if (turn <= 0) turn += MathF.PI*2;
                    if (turn > .66f) continue; if (j.arms[i].line == j.arms[k].line) { if (MathF.Abs(j.arms[i].s-j.arms[k].s) < 2) continue; j.arms.RemoveAt(k); again = true; break; }
                    int lesser = j.arms[i].line == j.lead ? k : j.arms[k].line == j.lead ? i : j.arms[i].line.style.rank < j.arms[k].line.style.rank ? i : k; var l = j.arms[lesser].line; float at = j.arms[lesser].s;
                    if (!j.sunk.Add(l)) { j.arms.RemoveAt(lesser); again = true; break; }
                    for (int q = 0; q < l.curve.Count; q++) l.y[q] -= .045f*(1-Maths.Ease(25, 40, MathF.Abs(l.curve.S[q]-at)));
                    j.arms.RemoveAt(lesser); again = true;
                }
            }
            if (j.arms.Count < 2 || j.arms.Count == 2 && j.arms[0].line == j.arms[1].line) j.arms.Clear();
            int n = j.arms.Count; var need = new float[n];
            for (int i = 0; i < n; i++) need[i] = j.arms[i].line.style.corner*(n == 1 ? 0 : .35f)+.5f;
            for (int i = 0; i < n && n > 1; i++)
            {
                Arm a = j.arms[i], b = j.arms[(i+1)%n]; float turn = b.angle-a.angle; if (turn <= 0) turn += MathF.PI*2;
                float ha = Body(a.line), hb = Body(b.line), corner = MathF.Min(a.line.style.corner, b.line.style.corner), sin = MathF.Sin(turn), cos = MathF.Cos(turn);
                if (turn < 2.95f)
                {
                    float da = (hb+ha*cos)/MathF.Max(.12f, sin), db = (ha+hb*cos)/MathF.Max(.12f, sin);
                    need[i] = MathF.Max(need[i], da+corner); need[(i+1)%n] = MathF.Max(need[(i+1)%n], db+corner);
                }
            }
            for (int i = 0; i < n; i++) { var a = j.arms[i]; float left = a.line.curve.Closed ? 99 : a.dir > 0 ? a.line.curve.Length-a.s : a.s;
                a.trim = MathF.Min(MathF.Min(need[i], 34), MathF.Min(a.line.curve.Length*(Through((a.line, a.s)) == 1 ? .3f : .42f), left)); j.arms[i] = a; }
        }
        static float Body(Line l) => l.half+(l.style.family == Family.Trench ? .6f : 0);
        static void Arm(Joint j, Line l, float s, int dir)
        {
            l.curve.At(Math.Clamp(s+dir*MathF.Max(2, l.half), 0, l.curve.Length), out var t); t *= dir;
            j.arms.Add(new Arm { line = l, s = s, dir = dir, out_ = t, angle = MathF.Atan2(t.Y, t.X) });
        }
        void Cut(Line l)
        {
            foreach (var j in joints) foreach (var a in j.arms) if (a.line == l) l.cuts.Add((MathF.Min(a.s, a.s+a.dir*a.trim), MathF.Max(a.s, a.s+a.dir*a.trim), a.dir, j));
            l.cuts.Sort((a, b) => a.s0.CompareTo(b.s0));
            float from = 0, end = l.curve.Length;
            foreach (var c in l.cuts) { if (c.s0 > from+.05f) l.spans.Add(new Vector2(from, c.s0)); from = MathF.Max(from, c.s1); }
            if (end > from+.05f) l.spans.Add(new Vector2(from, end));
        }

        // ------------------------------------------------------------------ the ground underneath
        void Bed(Line l)
        {
            bool trench = l.style.family == Family.Trench; float cell = ground.cell;
            float firm = l.half+cell*1.45f+.3f, outer = l.style.Outer, reach = firm+20;
            Along(l, reach, (k, s, d) =>
            {
                float y = l.Y(s); bool air = l.Air(s); float natural = ground.natural[k];
                if (trench)
                {
                    // Ground at the height that the spoil banks expect; the pit itself is dug into the finer cells below.
                    float flat = outer-.2f+cell*.7f; ground.Stamp(k, y-.10f, 1-Maths.Ease(flat, flat+Math.Clamp(MathF.Abs(natural-y)*1.8f, 2, 10), d));
                    if (d < outer+.5f) ground.busy[k] = true;
                    if (d < l.half+cell*2.5f) for (int q = 0; q < 4; q++)
                        ground.Dig(k-(q&1)-(q>>1)*ground.wide, p => { float at = l.curve.Nearest(p, out float off, out _); return off < l.half+ground.Crumb*1.45f ? l.Y(at)-l.Dig(at)-.30f : float.MaxValue; });
                    return;
                }
                if (d < l.half+.8f && !air) ground.busy[k] = true;
                if (air)
                {
                    ground.cover[k] = MathF.Min(ground.cover[k], .3f);
                    if (natural > y-1.3f) ground.Stamp(k, y-1.3f, 1-Maths.Ease(firm, firm+Math.Clamp((natural-y+1.3f)*1.3f, 3, 18), d));      // a deck never runs through the soil
                    return;
                }
                float gap = MathF.Abs(natural-y), soft = Math.Clamp(gap*1.7f, 3, 18);
                ground.Stamp(k, y-Drop, 1-Maths.Ease(firm, firm+soft, d));
                ground.road[k] = MathF.Max(ground.road[k], l.style.mask*(1-Maths.Ease(outer-.4f, outer+cell*.9f, d)));
            });
        }

        /// Last check: wherever a grid triangle still pokes through a surface, its corners go down.
        void Clear()
        {
            foreach (var l in lines)
            {
                if (!Built(l) || l.style.family == Family.Trench) continue; int cols = Math.Max(1, (int)MathF.Ceiling(l.half/1.2f));
                for (int i = 0; i < l.curve.Count; i++)
                {
                    var r = Maths.Right(l.curve.T[i]); float y = l.y[i]-(l.air[i] ? 1 : .05f);
                    for (int c = -cols; c <= cols; c++) Press(l.curve.P[i]+r*(l.half*c/cols), y);
                }
            }
            foreach (var j in joints)
                if (j.rim != null && j.lead.style.family != Family.Trench) foreach (var p in j.rim) for (int k = 0; k < 6; k++) { var q = Vector3.Lerp(j.p-Vector3.UnitY*j.lead.Dig(j.leadS), p, k/5f); Press(new Vector2(q.X, q.Z), q.Y-.05f); }
        }
        void Press(Vector2 q, float y)
        {
            if (!ground.Contains(q.X, q.Y)) return; float over = ground.Height(q.X, q.Y)-y; if (over <= 0) return;
            int i = Math.Min(ground.n-1, (int)((q.X+ground.size*.5f)/ground.cell)), j = Math.Min(ground.n-1, (int)((q.Y+ground.size*.5f)/ground.cell)), k = i+j*ground.wide;
            float u = (q.X+ground.size*.5f)/ground.cell-i, v = (q.Y+ground.size*.5f)/ground.cell-j;
            ground.H[k+1] -= over; ground.H[k+ground.wide] -= over; if (u+v < 1) ground.H[k] -= over; else ground.H[k+ground.wide+1] -= over;
        }

        // ------------------------------------------------------------------ meshes
        struct Station { public Vector3 p; public Vector3 side, along; public float s, dig; }
        static Station At(Line l, float s)
        {
            var q = l.curve.At(s, out var t); float e = .6f, rise = (l.Y(s+e)-l.Y(s-e))/(MathF.Min(l.curve.Length, s+e)-MathF.Max(0, s-e)+1e-6f);
            var r = Maths.Right(t);
            return new Station { p = new Vector3(q.X, l.Y(s), q.Y), side = new Vector3(r.X, 0, r.Y), along = Vector3.Normalize(new Vector3(t.X, rise, t.Y)), s = s, dig = l.Dig(s) };
        }
        static List<Station> Stations(Line l, float s0, float s1, float step)
        {
            var list = new List<Station>(); int n = Math.Max(1, (int)MathF.Ceiling((s1-s0)/step));
            for (int k = 0; k <= n; k++) list.Add(At(l, Maths.Mix(s0, s1, k/(float)n)));
            return list;
        }
        static Vector3 Lift(Station a, LineStyle.Edge e, float o, float sign) => a.p+a.side*(o*sign)+Vector3.UnitY*(e.y+e.dig*a.dig-Sunk(a, e));
        static float Sunk(Station a, LineStyle.Edge e) => a.dig;           // trench floors lie below the line's own height
        /// Sweeps neighbouring edges along the stations. sign -1 mirrors the profile to the left side.
        static void Sweep(Shape m, List<Station> rail, LineStyle.Edge[] prof, float origin, float sign, bool closedUv = false, Func<Station, float, float> room = null)
        {
            float across = 0; int n = rail.Count; var at = new Vector3[prof.Length][];
            for (int e = 0; e < prof.Length; e++)
            {
                var p = at[e] = new Vector3[n]; for (int k = 0; k < n; k++)
                {
                    float o = origin+prof[e].o, free = room == null || prof[e].o < .1f ? o : room(rail[k], o); var edge = prof[e];
                    for (int q = 1; q <= e && free < o-1e-3f; q++)           // cut short: stop on the profile, not below its end
                        if (origin+prof[q].o >= free) { float u = Math.Clamp((free-origin-prof[q-1].o)/MathF.Max(1e-4f, prof[q].o-prof[q-1].o), 0, 1); edge.y = Maths.Mix(prof[q-1].y, prof[q].y, u); edge.dig = Maths.Mix(prof[q-1].dig, prof[q].dig, u); break; }
                    p[k] = Lift(rail[k], edge, free, sign);
                }
                // Inside a bend tighter than the profile the outer edge would run backwards: let it wait instead.
                for (int k = 1; k < n-1; k++) if (Vector3.Dot(p[k]-p[k-1], rail[k].along) < 0) p[k] = p[k-1];
                for (int k = n-2; k > 0; k--) if (Vector3.Dot(p[k+1]-p[k], rail[k].along) < 0) p[k] = p[k+1];
            }
            for (int e = 0; e+1 < prof.Length; e++)
            {
                LineStyle.Edge a = prof[e], b = prof[e+1]; float wide = MathF.Sqrt((b.o-a.o)*(b.o-a.o)+(b.y-a.y)*(b.y-a.y)); int first = m.v.Count;
                for (int k = 0; k < n; k++)
                {
                    var q = rail[k]; Vector3 pa = at[e][k], pb = at[e+1][k], up = Vector3.Cross(q.along, pb-pa)*sign;
                    if (up.LengthSquared() < 1e-10f) up = Vector3.Cross(q.along, q.side*(b.o-a.o)+Vector3.UnitY*(b.y-a.y+1e-4f))*sign;
                    up = Vector3.Normalize(up);
                    bool stand = MathF.Abs(up.Y) < .5f;
                    Vector2 ua = stand ? new Vector2(q.s, pa.Y-q.p.Y) : new Vector2((origin+a.o)*sign, q.s), ub = stand ? new Vector2(q.s, pb.Y-q.p.Y) : new Vector2((origin+b.o)*sign, q.s);
                    if (closedUv) { ua = new Vector2(q.s, across); ub = new Vector2(q.s, across+wide); }
                    m.Add(pa, up, ua, a.skin, a.tint); m.Add(pb, up, ub, a.skin, a.tint);
                }
                for (int k = 0; k+1 < rail.Count; k++)
                {
                    int i = first+k*2;
                    if (sign > 0) m.Quad(i, i+2, i+3, i+1); else m.Quad(i, i+1, i+3, i+2);
                }
                across += wide;
            }
        }
        static LineStyle.Edge[] Flat(params LineStyle.Edge[] e) => e;
        static readonly LineStyle.Edge[] Parapet =
        {
            new LineStyle.Edge(0, 0, "Concrete", .7f), new LineStyle.Edge(.02f, .16f, "Concrete", .85f), new LineStyle.Edge(.55f, .16f, "Concrete", .8f), new LineStyle.Edge(.58f, .95f, "Concrete", .9f),
            new LineStyle.Edge(.84f, .95f, "Concrete", .72f), new LineStyle.Edge(.86f, -.75f, "Concrete", .5f), new LineStyle.Edge(-.2f, -.75f, "Concrete", .5f)
        };
        void Draw(Line l)
        {
            var st = l.style; var white = new Vector3(.86f, .86f, .82f);
            foreach (var span in l.spans)
            {
                // Split the stretch where the road leaves the ground.
                float a = span.X; bool air = l.Air(a+.01f);
                while (a < span.Y-.02f)
                {
                    float b = a+.5f; while (b < span.Y && l.Air(b) == air) b += .5f; b = MathF.Min(b, span.Y);
                    if (span.Y-b < .6f) b = span.Y;
                    Stretch(l, a, b, air); a = b; if (a < span.Y-.02f) air = l.Air(a+.01f);
                }
                Ends(l, span);
                if (st.lanes) Paint(l, span, white);
                if (st.family == Family.Rail) Track(l, span);
            }
            Joints(l);
        }
        /// Banks of neighbouring arms meet halfway instead of running across each other.
        static float Room(List<Joint> near, Line own, float at, Station q, float sign, float from, float o)
        {
            Vector2 p = new Vector2(q.p.X, q.p.Z), d = new Vector2(q.side.X, q.side.Z)*sign;
            foreach (var j in near)
            {
                float reach = Vector2.Distance(p, new Vector2(j.p.X, j.p.Z)); if (reach > 45+o) continue;
                foreach (var m in j.members)
                {
                    if (m.line == own) continue;
                    float slack = MathF.Max(0, Local(own.curve, p+d*from, at, 20)-Local(m.line.curve, p+d*from, m.s, 60))+.02f;
                    bool Mine(float w) { var x = p+d*w; return Local(own.curve, x, at, 20) <= Local(m.line.curve, x, m.s, 60)+slack; }
                    if (Mine(o)) continue;
                    float a = from, b = o; for (int k = 0; k < 7; k++) { float c = (a+b)*.5f; if (Mine(c)) a = c; else b = c; }
                    o = a;
                }
            }
            return o;
        }
        static float Local(Curve c, Vector2 x, float s, float span)
        {
            float best = float.MaxValue; int a = c.Index(Math.Clamp(s-span, 0, c.Length)), b = Math.Min(c.Count-2, c.Index(Math.Clamp(s+span, 0, c.Length))+1);
            for (int k = a; k <= b; k++) { var v = c.P[k+1]-c.P[k]; float l = v.LengthSquared(), u = l > 1e-9f ? Math.Clamp(Vector2.Dot(x-c.P[k], v)/l, 0, 1) : 0; best = MathF.Min(best, Vector2.DistanceSquared(x, c.P[k]+v*u)); }
            return MathF.Sqrt(best);
        }
        void Stretch(Line l, float a, float b, bool air)
        {
            var rail = Stations(l, a, b, l.style.half < 1.5f ? 1 : 1.5f);
            Sweep(l.solid, rail, l.style.surface, 0, 1);
            var side = air ? Parapet : l.style.border;
            var near = joints.FindAll(j => j.members.Exists(m => m.line == l));
            foreach (float sign in new[]{1f, -1f}) Sweep(l.solid, rail, side, l.half, sign, false, near.Count == 0 ? null : (q, o) => Room(near, l, q.s, q, sign, l.half, o));
            if (!air) return;
            float w = l.half+.2f;
            Sweep(l.solid, rail, Flat(new LineStyle.Edge(w, -.75f, "Concrete", .45f), new LineStyle.Edge(-w, -.75f, "Concrete", .45f)), 0, 1);
            // Abutments at both ends and a pair of columns every sixteen metres.
            int n = Math.Max(1, (int)MathF.Round((b-a)/16));
            for (int k = 0; k <= n; k++)
            {
                bool end = k == 0 || k == n; float inset = MathF.Min(.6f, (b-a)*.3f); var q = At(l, Math.Clamp(Maths.Mix(a, b, k/(float)n), a+inset, b-inset));
                var fwd = Vector3.Normalize(Vector3.Cross(q.side, Vector3.UnitY));
                float foot = MathF.Min(ground.natural.Length > 0 ? ground.Height(q.p.X, q.p.Z) : q.p.Y-6, q.p.Y-1.5f)-2.5f, top = q.p.Y-.74f;
                foreach (float off in end ? new[]{0f} : l.half > 2 ? new[]{-.55f, .55f} : new[]{0f})
                {
                    var half = end ? new Vector2(l.half+.8f, .6f) : new Vector2(.5f, .5f);
                    l.solid.Box(new Vector3(q.p.X, (top+foot)*.5f, q.p.Z)+q.side*(off*l.half*2*.5f), q.side*half.X, Vector3.UnitY*((top-foot)*.5f), fwd*half.Y, "Concrete", new Vector3(.66f));
                }
                if (!end) l.solid.Box(q.p-Vector3.UnitY*1.05f, q.side*(l.half+.5f), Vector3.UnitY*.34f, fwd*.62f, "Concrete", new Vector3(.62f));
            }
        }
        /// Closes the open mouth of a line that simply stops.
        void Ends(Line l, Vector2 span)
        {
            if (l.curve.Closed) return;
            foreach (bool tail in new[]{false, true})
            {
                float s = tail ? span.Y : span.X; if (tail ? s < l.curve.Length-.01f : s > .01f) continue;
                var q = At(l, s); var o = Vector3.Normalize(Vector3.Cross(q.side, Vector3.UnitY))*(tail ? 1 : -1);
                var prof = l.style.surface; float deep = l.style.family == Family.Trench ? .1f : .35f;
                for (int e = 0; e+1 < prof.Length; e++)
                {
                    Vector3 a = Lift(q, prof[e], prof[e].o, 1), b = Lift(q, prof[e+1], prof[e+1].o, 1), c = a+o*.8f-Vector3.UnitY*deep, d = b+o*.8f-Vector3.UnitY*deep;
                    if (tail) l.solid.Face(a, c, d, b, prof[e].skin, prof[e].tint); else l.solid.Face(c, a, b, d, prof[e].skin, prof[e].tint);
                }
            }
        }
        static float Crown(LineStyle st, float o)
        {
            var p = st.surface; for (int k = 0; k+1 < p.Length; k++) if (o <= p[k+1].o) return Maths.Mix(p[k].y, p[k+1].y, Math.Clamp((o-p[k].o)/(p[k+1].o-p[k].o), 0, 1));
            return p[p.Length-1].y;
        }
        static void Stripe(Line l, float s0, float s1, float o, float w, Vector3 tint, float up = .012f)
        {
            float a = Crown(l.style, o-w*.5f)+up, b = Crown(l.style, o+w*.5f)+up;
            Sweep(l.solid, Stations(l, s0, s1, 1.5f), Flat(new LineStyle.Edge(o-w*.5f, a, "Paint").Tint(tint.X, tint.Y, tint.Z), new LineStyle.Edge(o+w*.5f, b, "Paint").Tint(tint.X, tint.Y, tint.Z)), 0, 1);
        }
        void Paint(Line l, Vector2 span, Vector3 white)
        {
            float h = l.half; var st = l.style;
            Stripe(l, span.X, span.Y, h-.28f, .12f, white); Stripe(l, span.X, span.Y, -h+.28f, .12f, white);
            void Dashes(float o) { for (float s = span.X+2; s+3 < span.Y; s += 7.5f) Stripe(l, s, s+3, o, .12f, white); }
            if (st.centre) Dashes(0);
            if (st.median)
            {
                Dashes(h*.54f); Dashes(-h*.54f);
                Sweep(l.solid, Stations(l, span.X, span.Y, 1.5f), Flat(new LineStyle.Edge(-.34f, .06f, "Concrete", .8f), new LineStyle.Edge(-.14f, .36f, "Concrete", .9f), new LineStyle.Edge(-.09f, .88f, "Concrete", .95f),
                    new LineStyle.Edge(.09f, .88f, "Concrete", .9f), new LineStyle.Edge(.14f, .36f, "Concrete", .8f), new LineStyle.Edge(.34f, .06f, "Concrete", .8f)), 0, 1, true);
            }
        }
        void Track(Line l, Vector2 span)
        {
            var steel = new Vector3(.52f, .47f, .43f);
            foreach (float o in new[]{-.7175f, .7175f})
                Sweep(l.solid, Stations(l, span.X, span.Y, 1.5f), Flat(new LineStyle.Edge(o-.06f, .27f, "MetalRust", .7f), new LineStyle.Edge(o-.035f, .40f, "MetalPainted").Tint(steel.X, steel.Y, steel.Z),
                    new LineStyle.Edge(o+.035f, .40f, "MetalRust", .7f), new LineStyle.Edge(o+.06f, .27f, "MetalRust")), 0, 1, true);
            for (float s = span.X+.3f; s < span.Y; s += .62f)
            {
                var q = At(l, s); var fwd = q.along; var up = Vector3.Normalize(Vector3.Cross(fwd, q.side));
                float v = .55f+.25f*Maths.Unit((int)(s*10), l.index, 5);
                l.solid.Box(q.p+up*.22f, q.side*1.25f, up*.07f, fwd*.12f, "WoodBeam", new Vector3(v, v*.93f, v*.84f));
            }
        }

        // Every joint is drawn by the line that leads it.
        void Joints(Line l)
        {
            foreach (var j in joints)
            {
                if (j.lead != l || j.rim == null) continue;
                var st = l.style; var m = l.solid; int n = j.rim.Count; float dig = l.Dig(j.leadS);
                var mid = j.p+Vector3.UnitY*(Crown(st, 0)-dig);
                int centre = m.Add(mid, Vector3.UnitY, new Vector2(mid.X, mid.Z), st.surface[0].skin, st.surface[0].tint), first = m.v.Count;
                foreach (var p in j.rim) m.Add(p, Vector3.UnitY, new Vector2(p.X, p.Z), st.surface[0].skin, st.surface[0].tint);
                // The outline runs counter-clockwise seen from above.
                for (int k = 0; k < n; k++) m.Tri(centre, first+(k+1)%n, first+k);
            }
        }
        /// Works out the outline of a joint and draws its rounded corners.
        void Corner(Joint j)
        {
            if (j.arms.Count == 0) return;
            j.rim = new List<Vector3>(); int n = j.arms.Count;
            for (int i = 0; i < n; i++)
            {
                Arm a = j.arms[i], b = j.arms[(i+1)%n]; var qa = At(a.line, a.s+a.dir*a.trim); var qb = At(b.line, b.s+b.dir*b.trim);
                var prof = a.line.style.surface;
                // Across this arm's mouth, from its right-hand edge to its left-hand edge as seen from the joint.
                for (int k = 0; k < prof.Length; k++) { var e = prof[a.dir > 0 ? prof.Length-1-k : k]; j.rim.Add(Lift(qa, e, e.o, 1)); }
                if (n == 1) break;
                Vector3 sa = -qa.side*a.dir, sb = qb.side*b.dir;                // outward normals of the two edges
                var ea = a.line.style.surface[a.dir > 0 ? 0 : prof.Length-1]; var pb = b.line.style.surface; var eb = pb[b.dir > 0 ? pb.Length-1 : 0];
                Vector3 p0 = Lift(qa, ea, ea.o, 1), p2 = Lift(qb, eb, eb.o, 1);
                Vector2 d0 = new Vector2(-sa.Z, sa.X), d1 = new Vector2(-sb.Z, sb.X);  // travelling with the outside on the right
                if (Vector2.Dot(d0, a.out_) > 0) d0 = -d0; if (Vector2.Dot(d1, b.out_) < 0) d1 = -d1;
                Vector2 f0 = new Vector2(p0.X, p0.Z), f2 = new Vector2(p2.X, p2.Z), mid = (f0+f2)*.5f;
                float det = d0.X*d1.Y-d0.Y*d1.X, span = Vector2.Distance(f0, f2); bool bent = false;
                if (MathF.Abs(det) > .05f)
                {
                    var g = f2-f0; float u = (g.X*d1.Y-g.Y*d1.X)/det, v = -(g.X*d0.Y-g.Y*d0.X)/det;
                    if (u > 0 && v > 0 && u < span*3 && v < span*3) { mid = f0+d0*u; bent = true; }
                }
                int steps = Math.Clamp((int)(span/1.2f), 2, 14); var rail = new List<Station>(); float run = 0; var last = f0;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k/(float)steps; var f = (f0*(1-t)+mid*t)*(1-t)+(mid*(1-t)+f2*t)*t;
                    var tan = bent ? (mid-f0)*(1-t)+(f2-mid)*t : f2-f0; if (tan.LengthSquared() < 1e-8f) tan = f2-f0;
                    var side2 = Maths.Right(Vector2.Normalize(tan)); var side = new Vector3(side2.X, 0, side2.Y);
                    if (k == 0) side = sa; if (k == steps) side = sb;
                    run += Vector2.Distance(last, f); last = f; float dig = Maths.Mix(qa.dig, qb.dig, t), y = Maths.Mix(p0.Y, p2.Y, Maths.Smooth(t))+dig;
                    rail.Add(new Station { p = new Vector3(f.X, y, f.Y), side = side, along = Vector3.Normalize(new Vector3(-side.Z, (p2.Y-p0.Y)/MathF.Max(.5f, span), side.X)), s = run, dig = dig });
                    if (k > 0 && k < steps) j.rim.Add(new Vector3(f.X, y-dig, f.Y));
                }
                var use = a.line.style.rank <= b.line.style.rank ? a.line.style : b.line.style;
                if (n == 2) use = a.line.style.rank >= b.line.style.rank ? a.line.style : b.line.style;
                // Each half of the corner belongs to the arm it starts from.
                var here = new List<Joint>{j}; Sweep(j.lead.solid, rail, use.border, 0, 1, false, a.line == b.line ? (Func<Station, float, float>)null : (q, o) => q.s < run*.5f ? Room(here, a.line, a.s, q, 1, 0, o) : Room(here, b.line, b.s, q, 1, 0, o));
            }
            // Stop lines on every road that has to give way.
            if (j.arms.Count > 2) foreach (var a in j.arms)
                if (a.line.style.stop && a.line.style.centre && (a.line != j.lead))
                {
                    float s = a.s+a.dir*(a.trim+.5f), h = a.line.half*.5f; if (s < 1 || s > a.line.curve.Length-1) continue;
                    Stripe(a.line, MathF.Min(s, s+a.dir*.4f), MathF.Max(s, s+a.dir*.4f), a.dir > 0 ? -h : h, a.line.half-.5f, new Vector3(.86f, .86f, .82f), .014f);
                }
            // Ground below the outline. Anything inside or just outside stays under the lowest neighbour.
            float reach = 0; foreach (var p in j.rim) reach = MathF.Max(reach, new Vector2(p.X-j.p.X, p.Z-j.p.Z).Length());
            bool trench = j.lead.style.family == Family.Trench; float firm = ground.cell*1.45f+.3f, dug = j.lead.Dig(j.leadS), rest = j.lead.style.Outer-j.lead.half-.2f+ground.cell*.7f;
            (float best, float y) Lie(Vector2 q)
            {
                float best = float.MaxValue, edge = 0; bool inside = true;
                for (int i = 0; i < j.rim.Count; i++)
                {
                    Vector3 a3 = j.rim[i], b3 = j.rim[(i+1)%j.rim.Count]; Vector2 a = new Vector2(a3.X, a3.Z), v = new Vector2(b3.X, b3.Z)-a; float l = v.LengthSquared(); if (l < 1e-8f) continue;
                    float u = Math.Clamp(Vector2.Dot(q-a, v)/l, 0, 1), d = Vector2.Distance(q, a+v*u); if (d < best) { best = d; edge = Maths.Mix(a3.Y, b3.Y, u); }
                    if (v.X*(q.Y-a.Y)-v.Y*(q.X-a.X) < 0) inside = false;
                }
                float radial = new Vector2(q.X-j.p.X, q.Y-j.p.Z).Length(); return inside ? (0, Maths.Mix(edge, j.p.Y-dug, best/(best+radial+1e-4f))) : (best, edge);
            }
            ground.Near(j.p.X, j.p.Z, reach+firm+8, k =>
            {
                var (best, y) = Lie(new Vector2(ground.X(k), ground.Z(k)));
                if (trench)
                {
                    ground.Stamp(k, j.p.Y-.10f, 1-Maths.Ease(rest, rest+3, best)); if (best < rest) ground.busy[k] = true;
                    if (best < ground.cell*2.5f) for (int c = 0; c < 4; c++) ground.Dig(k-(c&1)-(c>>1)*ground.wide, p => { var (off, low) = Lie(p); return off < ground.Crumb*1.45f ? low-.30f : float.MaxValue; });
                    return;
                }
                ground.Stamp(k, y-Drop-.05f, 1-Maths.Ease(firm, firm+5, best));
                ground.road[k] = MathF.Max(ground.road[k], j.lead.style.mask*(1-Maths.Ease(1, 1+ground.cell, best)));
                if (best < .8f) ground.busy[k] = true;
            });
        }

        // ------------------------------------------------------------------ water, walls, wires
        void Water(Line l)
        {
            if (l.curve.Count < 2) return;
            var rail = Stations(l, 0, l.curve.Length, 3); var m = l.water; bool down = l.y[l.y.Length-1] <= l.y[0]; const int cols = 6;
            foreach (var q in rail)
                for (int k = 0; k <= cols; k++)
                {
                    float u = k/(float)cols*2-1; var p = q.p+q.side*(u*(l.half+1.3f));
                    l.curve.At(q.s, out var dir); if (!down) dir = -dir;
                    float speed = Maths.Mix(.95f, .35f, u*u)*MathF.Min(1, 7/l.half);
                    m.v.Add(p); m.n.Add(Vector3.UnitY); m.uv.Add(Vector2.Zero); m.code.Add(Vector2.Zero);
                    m.tint.Add(new Vector4(dir.X*speed*.5f+.5f, dir.Y*speed*.5f+.5f, 0, .12f));
                }
            for (int i = 0; i+1 < rail.Count; i++) for (int k = 0; k < cols; k++) { int a = i*(cols+1)+k; m.Quad(a, a+cols+1, a+cols+2, a+1); }
        }
        Station Ground(Line l, float s)
        {
            var q = l.curve.At(s, out var t); var r = Maths.Right(t); float e = .5f;
            float y = Top(q)+Offset(l, s), rise = (Top(q+t*e)-Top(q-t*e))/(2*e);
            return new Station { p = new Vector3(q.X, y, q.Y), side = new Vector3(r.X, 0, r.Y), along = Vector3.Normalize(new Vector3(t.X, rise, t.Y)), s = s };
        }
        float Top(Vector2 q) => ground.Height(q.X, q.Y);
        void Follow(Line l)
        {
            var st = l.style; if (l.curve.Count < 2) return; float len = l.curve.Length;
            if (st.wall != null)
            {
                int n = Math.Max(1, (int)MathF.Ceiling(len/1.5f)); var rail = new List<Station>(); for (int k = 0; k <= n; k++) rail.Add(Ground(l, len*k/n));
                Sweep(l.solid, rail, st.wall, 0, 1, true);
                if (!l.curve.Closed && l.spec.kind == LineKind.StoneWall) foreach (int at in new[]{0, n})
                {
                    var q = rail[at]; var dir = Vector3.Normalize(Vector3.Cross(q.side, Vector3.UnitY))*(at == 0 ? -1 : 1); var w = st.wall;
                    int first = l.solid.Add(q.p+Vector3.UnitY, dir, new Vector2(0, 1), w[0].skin, w[1].tint);
                    foreach (var e in w) l.solid.Add(Lift(q, e, e.o, 1), dir, new Vector2(e.o, e.y), w[0].skin, w[1].tint);
                    for (int k = 1; k < w.Length; k++) if (at == 0) l.solid.Tri(first, first+k, first+k+1); else l.solid.Tri(first, first+k+1, first+k);
                }
            }
            if (st.module == null) return;
            if (l.spec.kind == LineKind.PowerLine) { Wires(l); return; }
            int count = Math.Max(1, (int)MathF.Round(len/st.pitch)); float part = len/count;
            bool posts = st.wall != null;
            for (int k = 0; k < count+(posts && !l.curve.Closed ? 1 : 0); k++)
            {
                if (posts) { var q = Ground(l, len*k/count); l.modules.Add(new Placed { key = st.module, p = q.p, yaw = Yaw(q.side), stretch = 1 }); continue; }
                // A straight module bridges the chord between two points of the path.
                Vector3 a = Ground(l, part*k).p, b = Ground(l, part*(k+1)).p, d = b-a; float flat = MathF.Sqrt(d.X*d.X+d.Z*d.Z);
                l.modules.Add(new Placed { key = st.module, p = (a+b)*.5f, yaw = MathF.Atan2(-d.Z, d.X)*180/MathF.PI, pitch = MathF.Atan2(d.Y, flat)*180/MathF.PI, stretch = d.Length()/st.pitch });
            }
            if (l.spec.kind == LineKind.Fence && !l.curve.Closed) { var q = Ground(l, len); l.modules.Add(new Placed { key = "PalingEnd", p = q.p, yaw = Yaw(q.side), stretch = 1 }); }
        }
        /// Turn that points a module's own x axis along the line.
        static float Yaw(Vector3 side) => MathF.Atan2(-side.X, -side.Z)*180/MathF.PI;
        void Wires(Line l)
        {
            // Poles stand on the control points; long stretches get extra ones in between.
            var at = new List<float>(); var k = l.curve.Knot;
            for (int i = 0; i+1 < k.Length; i++) { int n = Math.Max(1, (int)MathF.Ceiling((k[i+1]-k[i])/46)); for (int j = 0; j < n; j++) at.Add(Maths.Mix(k[i], k[i+1], j/(float)n)); }
            at.Add(l.curve.Length); var tops = new List<Station>();
            foreach (float s in at) { var q = Ground(l, s); tops.Add(q); l.modules.Add(new Placed { key = l.style.module, p = q.p, yaw = Yaw(q.side), stretch = 1 }); }
            for (int i = 0; i+1 < tops.Count; i++) foreach (float o in new[]{-.95f, 0, .95f})
            {
                Station a = tops[i], b = tops[i+1]; float up = o == 0 ? 8.35f : 7.75f; Vector3 p = a.p+a.side*o+Vector3.UnitY*up, q = b.p+b.side*o+Vector3.UnitY*up;
                float gap = Vector3.Distance(p, q), sag = gap*gap*.0011f; const int n = 14; var d = Vector3.Normalize(q-p); var r = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d))*.016f;
                for (int c = 0; c < 3; c++)
                {
                    float t0 = c*MathF.PI*2/3, t1 = (c+1)*MathF.PI*2/3; int first = l.loose.v.Count;
                    for (int j = 0; j <= n; j++)
                    {
                        float u = j/(float)n; var w = Vector3.Lerp(p, q, u)-Vector3.UnitY*(sag*4*u*(1-u));
                        foreach (float t in new[]{t0, t1}) { var e = r*MathF.Cos(t)+Vector3.UnitY*(.016f*MathF.Sin(t)); l.loose.Add(w+e, Vector3.Normalize(e), new Vector2(u*gap, t), "Plain", new Vector3(.12f)); }
                    }
                    for (int j = 0; j < n; j++) { int f = first+j*2; l.loose.Quad(f, f+1, f+3, f+2); }
                }
            }
        }
    }
}
