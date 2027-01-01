// Dünya kiti çekirdeğinin denetimi: dotnet run -c Release --project Tools/WorldKit [dışa aktarma.json]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Kit;

static class Verify
{
    static int errors, checks; static readonly Dictionary<string, int> seen = new();
    static void Check(bool ok, string what)
    {
        checks++; if (ok) return; errors++; string head = what.Split('|')[0]; seen.TryGetValue(head, out int n); seen[head] = n+1; if (n < 4) Console.WriteLine("  HATA "+what);
    }
    static LineSpec Line(LineKind k, params float[] xz) { var l = new LineSpec { kind = k }; for (int i = 0; i < xz.Length; i += 2) { l.points.Add(new Vector3(xz[i], 0, xz[i+1])); l.bridge.Add(false); } return l; }
    static bool Skirt(Line l, Vector3 a, Vector3 b, Vector3 c) { if (l.curve.Closed) return false; foreach (var p in new[]{a, b, c}) foreach (float s in new[]{0, l.curve.Length}) { var e = l.curve.At(s, out var d); if (s == 0) d = -d; if (Vector2.Distance(e, new Vector2(p.X, p.Z)) < l.half+1.2f && Vector2.Dot(new Vector2(p.X, p.Z)-e, d) > .3f) return true; } return false; }
    /// Outside the surface itself, or squeezed by a second road that runs alongside without a junction.
    static bool Edge(Network w, Line l, Vector3 q)
    {
        float s = l.curve.Nearest(new Vector2(q.X, q.Z), out float d, out _); bool node = w.joints.Any(j => j.lead == l && Vector3.Distance(j.p, q) < 34); if (d > l.half+.02f && !node) return true;
        if (Bend(l, s) < l.half+5) { bends++; return true; }
        foreach (var o in w.lines) if (o != l && o.style.family != Family.River && o.style.family != Family.Follower) { float t = o.curve.Nearest(new Vector2(q.X, q.Z), out float e, out _); if (e < o.half+7 && MathF.Abs(o.Y(t)-q.Y) > .3f) { beside++; return true; } }
        return false;
    }
    static float Bend(Line l, float s)
    {
        float low = 999; for (float q = s-4; q <= s+4; q += 2) { l.curve.At(q-3, out var a); l.curve.At(q+3, out var b); float t = MathF.Acos(Math.Clamp(Vector2.Dot(a, b), -1, 1)); if (t > 1e-3f) low = MathF.Min(low, 6/t); }
        return low;
    }
    static float folds, faces; static int jammed, steepPaths;
    static int sharp, beside, bends;
    static bool Sharp(Joint j)
    {
        for (int i = 0; i < j.arms.Count; i++) { var a = j.arms[i]; var b = j.arms[(i+1)%j.arms.Count]; float t = b.angle-a.angle; if (t <= 0) t += MathF.PI*2; if (j.arms.Count > 1 && t < .7f || a.line.curve.Length < 30) return true; }
        return false;
    }
    static string Near(Network w, Line me, Vector3 p) => string.Join(" ", w.lines.Select(l => { float s = l.curve.Nearest(new Vector2(p.X, p.Z), out float d, out _); return (l, s, d); }).Where(x => x.d < 30).Select(x => $"[{(x.l == me ? "*" : "")}{x.l.spec.kind} d={x.d:F1} y={x.l.Y(x.s):F1}{(x.l.Air(x.s) ? " hava" : "")}]"))+" kavşak "+string.Join(" ", w.joints.Select(j => Vector3.Distance(j.p, p)).Where(d => d < 40).Select(d => d.ToString("F0")));
    static readonly int[] Top = {10, 11, 12};
    static void Inspect(string name, Relief r, Network w)
    {
        foreach (var h in r.H) if (!float.IsFinite(h)) { Check(false, name+"|arazi sayı değil"); break; }
        foreach (var l in w.lines)
        {
            foreach (var m in new[]{l.solid, l.loose, l.water})
            {
                Check(m.v.Count == m.n.Count && m.v.Count == m.uv.Count && m.v.Count == m.tint.Count && m.v.Count == m.code.Count, name+"|dizi boyları "+l.spec.kind);
                bool finite = true; foreach (var p in m.v) finite &= float.IsFinite(p.X+p.Y+p.Z); foreach (var p in m.n) finite &= MathF.Abs(p.Length()-1) < .01f;
                Check(finite, name+"|köşe veya normal bozuk "+l.spec.kind);
                float all = 0, bad = 0; Vector3 spot = default;
                for (int i = 0; i < m.t.Count; i += 3)
                {
                    Vector3 a = m.v[m.t[i]], b = m.v[m.t[i+1]], c = m.v[m.t[i+2]], n = Vector3.Cross(b-a, c-a); float area = n.Length()*.5f; if (area < 1e-5f) continue; all += area;
                    if (Vector3.Dot(n, m.n[m.t[i]]+m.n[m.t[i+1]]+m.n[m.t[i+2]]) < 0) { bad += area; spot = a; }
                }
                // Junctions on top of each other, or a road running back over itself: nothing sensible can be drawn there.
                var knot = w.joints.OrderBy(j => Vector3.Distance(j.p, spot)).FirstOrDefault(); if (bad > 0 && knot != null && (w.joints.Any(j => j != knot && Vector3.Distance(j.p, knot.p) < 12) || knot.members.GroupBy(x => x.line).Any(g => g.Count() > 1) || knot.arms.Any(x => x.trim > 33))) { jammed++; folds += bad; continue; }
                // Folds can only appear in corners tighter than the road is wide.
                Check(bad <= all*.006f+.3f, $"{name}|ters yüz {l.spec.kind} {bad:F1} / {all:F0} m² @ {spot} {Near(w, l, spot)}"); folds += bad; faces += all;
            }
            if (l.style.family == Family.Road || l.style.family == Family.Trench || l.style.family == Family.Rail)
            {
                var m = l.solid; float worst = 0; Vector3 where = default; int floor = LineStyle.Skins["WoodPlank"].slice, gravel = LineStyle.Skins["Gravel"].slice;
                for (int i = 0; i < m.t.Count; i += 3)
                {
                    int slice = (int)(m.code[m.t[i]].X*64); bool walk = Top.Contains(slice) || slice == floor || slice == gravel && l.style.family == Family.Rail && m.n[m.t[i]].Y > .97f;
                    Vector3 a = m.v[m.t[i]], b = m.v[m.t[i+1]], c = m.v[m.t[i+2]], n = Vector3.Cross(b-a, c-a); if (!walk || n.LengthSquared() < 1e-8f || Vector3.Normalize(n).Y < .8f || MathF.Abs(m.n[m.t[i]].Y-Vector3.Normalize(n).Y) > .2f || Skirt(l, a, b, c)) continue;
                    foreach (var q in new[]{(a+b+c)/3, a*.98f+b*.01f+c*.01f, (a+b)/2})
                    {
                        if (!r.Contains(q.X, q.Z)) continue; float poke = r.Height(q.X, q.Z)-q.Y; if (poke > .02f && poke > worst && Edge(w, l, q)) continue;
                        // Edges slope into the ground on purpose; only look inside the surface.
                        if (poke > worst) { worst = poke; where = q; }
                    }
                }
                if (worst > .02f && worst < .25f && l.spec.kind == LineKind.Path) steepPaths++; else Check(worst < .02f, $"{name}|toprak yolun üstüne çıkıyor {l.spec.kind} {worst:F2} m @ {where} {(worst > .1f ? Near(w, l, where) : "")}");
                float most = 0; for (int i = 1; i < l.y.Length; i++) most = MathF.Max(most, MathF.Abs(l.y[i]-l.y[i-1])/(l.curve.S[i]-l.curve.S[i-1]));
                Check(most < l.style.grade*2.4f+.25f, $"{name}|eğim {l.spec.kind} {most:F2}");
            }
            if (l.style.family == Family.River)
                for (int i = 2; i < l.y.Length-2; i += 5) { var p = l.curve.P[i]; if (!r.Contains(p.X, p.Y)) continue; Check(r.Height(p.X, p.Y) < l.y[i]-.3f || r.weight[0] < 0, $"{name}|nehir kuru @ {p}"); }
        }
        foreach (var j in w.joints)
        {
            if (j.arms.Count == 0) { sharp++; continue; }
            Check(j.rim != null && j.rim.Count >= 3, name+"|kavşak boş");
            foreach (var a in j.arms)
            {
                // The mouth of every arm must meet the patch exactly.
                float s = a.s+a.dir*a.trim; bool met = a.line.spans.Count == 0 || s < .1f || s > a.line.curve.Length-.1f || w.joints.Any(q => q != j && Vector3.Distance(q.p, j.p) < 40) || a.line.spans.Any(q => MathF.Abs(q.X-s) < .06f || MathF.Abs(q.Y-s) < .06f) || a.line.cuts.Any(q => q.node != j && q.s0 <= s+.06f && q.s1 >= s-.06f);
                Check(met, $"{name}|kol kopuk {a.line.spec.kind} s={s:F1}");
                Check(MathF.Abs(a.line.Y(a.s)-j.p.Y) < .15f, $"{name}|kavşak yüksekliği {a.line.Y(a.s)-j.p.Y:F2}");
            }
            float area = 0; for (int i = 0; i < j.rim.Count; i++) { var a = j.rim[i]; var b = j.rim[(i+1)%j.rim.Count]; area += a.X*b.Z-a.Z*b.X; }
            Check(j.arms.Count < 2 || area > 0, name+"|kavşak çevresi ters");
        }
    }
    static Relief Land(float size, int n, int seed, bool mountains)
    {
        var r = new Relief(size, n) { seed = seed };
        if (mountains)
        {
            r.forms.Add(new Landform { kind = Form.Mountain, x = -size*.27f, z = size*.28f, a = size*.2f, b = size*.24f, h = size*.15f, rough = .7f, seed = seed, yaw = 20 });
            r.forms.Add(new Landform { kind = Form.Ridge, x = size*.30f, z = size*.12f, a = size*.11f, b = size*.3f, h = size*.07f, rough = .6f, seed = seed+1, yaw = -15 });
            r.forms.Add(new Landform { kind = Form.Hill, x = size*.06f, z = -size*.3f, a = size*.1f, b = size*.14f, h = 14, rough = .4f, seed = seed+2 });
            r.forms.Add(new Landform { kind = Form.Crater, x = size*.1f, z = -size*.05f, a = 9, b = 9, h = 2.5f, rough = .4f, seed = seed+3 });
        }
        return r;
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length == 2 && args[1] == "harita") { Stages.Map(args[0], 2048); return; }       // yalnızca harita resmi
        if (args.Length > 2) { Stages.Export(args[0], args[1], Data); return; }       // yalnızca aktar
        Textures();
        var clock = Stopwatch.StartNew();
        // 1. Every landform on its own: finite, returns to the plain at its edge, sensible height
        foreach (Form f in Enum.GetValues(typeof(Form))) for (int seed = 1; seed < 9; seed++)
        {
            var q = new Landform { kind = f, a = 90, b = 120, h = 40, rough = .2f*(seed%5), seed = seed, yaw = seed*37 }; float top = -999, low = 999, rim = 0;
            for (int i = -60; i <= 60; i++) for (int j = -60; j <= 60; j++)
            {
                float y = q.Apply(0, i*3, j*3); top = MathF.Max(top, y); low = MathF.Min(low, y); Check(float.IsFinite(y), "form|sayı değil "+f); if (MathF.Sqrt(i*i+j*j)*3 > q.Reach-1) rim = MathF.Max(rim, MathF.Abs(y));
            }
            Check(rim < .5f, $"form|kenarda basamak {f} {rim:F2}");
            bool pit = f == Form.Valley || f == Form.Basin || f == Form.Crater;
            Check(pit ? low < -24 && low > -60 : top > 20 && top < 76, $"form|yükseklik {f} {low:F0}..{top:F0}");
        }
        // 2. Joints of every sort
        for (int seed = 1; seed < 5; seed++)
        {
            var r = Land(600, 200, seed, true); r.Raise();
            var w = new Network(r, new[]{Line(LineKind.Asphalt, -290, -40, -90, -30, 60, -60, 290, -20), Line(LineKind.Dirt, 10, -46, 30, 60, -10, 150), Line(LineKind.Town, -120, -200, -100, -90, -110, 60),
                Line(LineKind.Path, 30, 60, 90, 90, 130, 180), Line(LineKind.River, 200, 290, 170, 80, 190, -60, 160, -290), Line(LineKind.Trench, -200, 60, -180, 90, -150, 84, -130, 110), Line(LineKind.Trench, -165, 87, -170, 130),
                Line(LineKind.Rail, -290, -120, 0, -130, 290, -110), Line(LineKind.StoneWall, 20, -20, 60, 10, 90, 8), Line(LineKind.PowerLine, -250, -20, -60, 0, 120, -10), Line(LineKind.Wire, -210, 70, -190, 104, -150, 98)});
            w.Solve(); Inspect("karma"+seed, r, w);
            Check(w.joints.Count(j => j.arms.Count == 4) >= 1 && w.joints.Count(j => j.arms.Count == 3) >= 2, $"karma|kavşak sayısı {string.Join(",", w.joints.Select(j => j.arms.Count))}");
            Check(w.lines[0].air.Any(a => a), "karma|nehirde köprü yok"); Check(w.lines[5].solid.t.Count > 0, "karma|siper boş");
        }
        // 3. Random nets on rough ground
        var rnd = new Random(5); int nets = 260, crossings = 0; var hard = new[]{LineKind.Asphalt, LineKind.Narrow, LineKind.Highway, LineKind.Town, LineKind.Dirt, LineKind.Path};
        for (int k = 0; k < nets; k++)
        {
            var r = Land(400, 133, k+1, k%3 > 0); r.Raise(); var list = new List<LineSpec>();
            for (int q = 0; q < 2+k%4; q++)
            {
                float a = (float)rnd.NextDouble()*6.28f, c = MathF.Cos(a), s = MathF.Sin(a), o = (float)rnd.NextDouble()*160-80; var l = new LineSpec { kind = hard[rnd.Next(hard.Length)] };
                int pts = 3+rnd.Next(3); for (int i = 0; i < pts; i++) { float u = -170+340f*i/(pts-1), v = o+(float)rnd.NextDouble()*40-20; l.points.Add(new Vector3(c*u-s*v, 0, s*u+c*v)); l.bridge.Add(rnd.Next(12) == 0); }
                if (q > 0 && rnd.Next(2) == 0) { var host = list[rnd.Next(list.Count)]; var p = host.points[rnd.Next(host.points.Count)]; l.points[0] = new Vector3(p.X, 0, p.Z); }
                list.Add(l);
            }
            try { var w = new Network(r, list); w.Solve(); Inspect("rastgele"+k, r, w); if (Environment.GetEnvironmentVariable("J") == k.ToString()) { foreach (var j in w.joints) Console.WriteLine($"J {j.p} " + string.Join(" | ", j.members.Select(m => $"{m.line.index}{m.line.spec.kind} s={m.s:F1}/{m.line.curve.Length:F0}"))+" -> "+string.Join(" | ", j.arms.Select(a => $"{a.line.index} d{a.dir} ang={a.angle:F2} trim={a.trim:F1}"))); foreach (var l in w.lines) Console.WriteLine($"L {l.index} spans "+string.Join(" ", l.spans)); } crossings += w.joints.Count; }
            catch (Exception e) { Check(false, "rastgele|istisna "+k+" "+e); }
        }
        // 4. Brushes survive saving
        {
            var s = new Sculpt(); s.Dab(Sculpt.Tool.Raise, 20, -30, 40, 3, 600); s.Dab(Sculpt.Tool.Lower, -90, 10, 30, 2, 600); s.Dab(Sculpt.Tool.Track, 0, 0, 20, 1, 600); s.Dab(Sculpt.Tool.Smooth, 20, -30, 20, .5f, 600);
            string text = s.Save(); var t = Sculpt.Load(text); Check(t != null && t.height.SequenceEqual(s.height) && t.paint[1].SequenceEqual(s.paint[1]), "fırça|kayıt"); Check(Sculpt.Load("bozuk!") == null && Sculpt.Load("") == null, "fırça|bozuk kayıt");
            Check(new Sculpt().Save() == "", "fırça|boş kayıt"); Check(MathF.Abs(s.Height(20/600f+.5f, -30/600f+.5f)-3) < .6f, "fırça|yükseklik");
            Console.WriteLine($"fırça kaydı {text.Length/1024f:F1} KB");
        }
        // 5. Degenerate input must not throw
        foreach (LineKind kind in Enum.GetValues(typeof(LineKind))) foreach (var pts in new[]{new float[0], new float[]{5, 5}, new float[]{5, 5, 5, 5}, new float[]{0, 0, .4f, 0}, new float[]{0, 0, 40, 0, 0, .1f}, new float[]{900, 900, 990, 950}})
            foreach (bool closed in new[]{false, true})
                try { var r = Land(200, 66, 3, false); r.Raise(); var l = Line(kind, pts); l.closed = closed; if (pts.Length == 0) continue; new Network(r, new[]{l}).Solve(); checks++; } catch (Exception e) { Check(false, $"uç durum|{kind} {pts.Length/2} {closed} {e.GetType().Name} {e.StackTrace.Split('\n')[0]}"); }
        Stages.Check = Check; Stages.Run();
        long all = clock.ElapsedMilliseconds;
        clock.Restart(); var big = Land(1024, 384, 3, true); big.Raise(); long a1 = clock.ElapsedMilliseconds;
        var net = new Network(big, new[]{Line(LineKind.Asphalt, -500, -40, -90, -30, 60, -60, 500, -20), Line(LineKind.Dirt, 10, -46, 30, 60, -10, 450), Line(LineKind.River, 300, 500, 270, 80, 290, -60, 260, -500)}); net.Solve(); Inspect("büyük", big, net);
        Console.WriteLine($"1024 m, 384² hücre: arazi {a1} ms, yollar {clock.ElapsedMilliseconds-a1} ms   ·   {nets} rastgele ağ, {crossings} kavşak, toplam {all/1000f:F1} sn");
        if (args.Length == 1) Export(args[0]); else if (args.Length > 1) Stages.Export(args[0], args[1], Data);
        Console.WriteLine($"ayrıca sayılan: {sharp} çok dar açılı birleşme, {folds:F0} m² / {faces:F0} m² katlanan yüzey, {steepPaths} dik yamaçta toprağa 25 cm'den az değen patika, {jammed} üst üste binen kavşak, {bends} çok keskin dönüş, {beside} bitişik geçen farklı yükseklikte yol noktası");
        foreach (var s in seen) Console.WriteLine($"  {s.Key}: {s.Value}");
        Console.WriteLine((errors == 0 ? "TAMAM" : "SORUN")+$": {checks} denetim, {errors} hata"); Environment.Exit(errors == 0 ? 0 : 1);
    }
    static void Textures()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory); while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "ArtSource"))) dir = dir.Parent; if (dir == null) return;
        string src = File.ReadAllText(Path.Combine(dir.FullName, "ArtSource/LivingWorld/layers.py")); src = src.Substring(src.IndexOf("LAYERS = {")); int k = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src.Substring(0, src.IndexOf("\n}")), "\"(\\w+)\": \\(([\\d.]+)"))
        {
            if (LineStyle.Skins.TryGetValue(m.Groups[1].Value, out var s)) Check(s.slice == k && MathF.Abs(s.tile-float.Parse(m.Groups[2].Value)) < 1e-4f, $"doku|{m.Groups[1].Value} {k} {m.Groups[2].Value}"); k++;
        }
        Check(k == 38, "doku|katman sayısı "+k);
        foreach (LineKind kind in Enum.GetValues(typeof(LineKind))) { var s = LineStyle.Of(kind); foreach (var e in (s.surface ?? new LineStyle.Edge[0]).Concat(s.border ?? new LineStyle.Edge[0]).Concat(s.wall ?? new LineStyle.Edge[0])) Check(LineStyle.Skins.ContainsKey(e.skin), "doku|tanımsız "+e.skin); }
    }
    // Scene for the Blender preview
    static void Export(string path)
    {
        var r = new Relief(700, 233) { seed = 4, swell = 3.2f };
        r.forms.Add(new Landform { kind = Form.Mountain, x = -190, z = 250, a = 150, b = 170, h = 120, rough = .75f, seed = 5, yaw = 20 });
        r.forms.Add(new Landform { kind = Form.Mountain, x = 60, z = 330, a = 170, b = 120, h = 90, rough = .6f, seed = 9 });
        r.forms.Add(new Landform { kind = Form.Ridge, x = 270, z = 60, a = 75, b = 190, h = 46, rough = .6f, seed = 8, yaw = -14 });
        r.forms.Add(new Landform { kind = Form.Hill, x = -240, z = -120, a = 80, b = 100, h = 20, rough = .4f, seed = 3 });
        r.forms.Add(new Landform { kind = Form.Plateau, x = -260, z = 60, a = 70, b = 60, h = 26, rough = .7f, seed = 13 });
        foreach (var c in new[]{(-20f, 75f), (-44f, 96f), (14f, 102f), (-8f, 52f)}) r.forms.Add(new Landform { kind = Form.Crater, x = c.Item1, z = c.Item2, a = 5+c.Item2%3, b = 5+c.Item2%3, h = 1.8f, rough = .5f, seed = (int)c.Item1 });
        r.Raise();
        var w = new Network(r, new[]{Line(LineKind.Asphalt, -345, -60, -200, -30, -60, -52, 70, -40, 200, -70, 345, -60), Line(LineKind.Dirt, -60, -52, -50, 30, -120, 110, -150, 170), Line(LineKind.Town, 40, -43, 60, -130, 50, -250), Line(LineKind.Narrow, 54, -160, 140, -190, 240, -170),
            Line(LineKind.River, 120, 330, 110, 140, 150, 20, 130, -90, 170, -340), Line(LineKind.Trench, -70, 70, -50, 84, -30, 76, -10, 90, 20, 84, 40, 96), Line(LineKind.Trench, -10, 90, -14, 120), Line(LineKind.Path, -50, 30, 10, 40, 60, 80),
            Line(LineKind.Rail, -345, -190, -100, -210, 100, -290, 345, -300), Line(LineKind.StoneWall, 6, -60, 30, -64, 34, -120), Line(LineKind.PowerLine, -330, -48, -180, -14, -50, -34, 90, -24, 250, -60)});
        w.Solve(); Inspect("örnek", r, w);
        File.WriteAllText(path, Data(r, w));
    }
    static string Data(Relief r, Network w)
    {
        string F(float v) => v.ToString("0.###"); var gv = new List<Vector3>(); var gn = new List<Vector3>(); var gc = new List<Vector4>(); var gt = new List<int>(); r.Surface(0, 0, r.n, r.n, gv, gn, gc, gt);
        var b = new StringBuilder("{\"n\":"+r.wide+",\"size\":"+F(r.size)+",\"H\":["+string.Join(",", r.H.Select(F))+"],\"gv\":["+string.Join(",", gv.Select(p => F(p.X)+","+F(p.Z)+","+F(p.Y)))+"],\"gt\":["+string.Join(",", gt)+"],\"gc\":["+string.Join(",", gc.Select(p => F(p.X)+","+F(p.Y)+","+F(p.Z)))+"],\"lines\":[");
        b.Append(string.Join(",", w.lines.SelectMany(l => new[]{("solid", l.solid), ("loose", l.loose), ("water", l.water)}).Where(x => x.Item2.t.Count > 0).Select(x => "{\"k\":\""+x.Item1+"\",\"v\":["+string.Join(",", x.Item2.v.Select(p => F(p.X)+","+F(p.Z)+","+F(p.Y)))+"],\"uv\":["+string.Join(",", x.Item2.uv.Select(p => F(p.X)+","+F(p.Y)))+"],\"c\":["+string.Join(",", x.Item2.code.Select(p => ((int)(p.X*64)).ToString()))+"],\"q\":["+string.Join(",", x.Item2.tint.Select(p => F(p.X)+","+F(p.Y)+","+F(p.Z)))+"],\"t\":["+string.Join(",", x.Item2.t)+"]}")));
        b.Append("],\"mod\":["+string.Join(",", w.lines.SelectMany(l => l.modules).Select(m => $"[\"{m.key}\",{F(m.p.X)},{F(m.p.Z)},{F(m.p.Y)},{F(m.yaw)}]"))+"]}"); return b.ToString();
    }
}
