// Hazır sahnelerin denetimi: eksik model, iç içe geçen eşya, duvara gömülen asker, yola taşan nesne. Ayrıca sahneyi Blender'a aktarır.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Kit;

static class Stages
{
    public static Action<bool, string> Check;
    static Dictionary<string, float[]> boxes;
    // Hulls with room inside or on top: a box says nothing about them, they are checked by eye.
    static readonly HashSet<string> Open = new("Nest MortarPit RuinA RuinB RuinC NestTower NestStand NestRubble NestHide NestNet NestTrench Pillbox CamoNet Tent Booth Dugout Ruin MapTable Antenna NestMat NestRoof TruckBroken".Split(' '));
    static readonly HashSet<string> Flat = new("Skid Oil Debris CraterRim Wrench Binocular NestMat Triangle Bollard SignMine Ladder Jerrycan AmmoBox Cone".Split(' '));
    static readonly HashSet<string> Street = new("Boom Jersey Cone Skid Debris Triangle Truck CraterRim Oil".Split(' '));
    static readonly string[] Roles = "Nobetci Devriye Nisanci Komutan Gorevli".Split(' '), Jobs = "TekerTamiri MotorTamiri AracAltiTamiri Gozetim Isaret Durbun Oturma Sohbet".Split(' ');
    public static string Root() { var dir = new DirectoryInfo(AppContext.BaseDirectory); while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "ArtSource"))) dir = dir.Parent; return dir?.FullName; }
    public static LineSpec Spec(Scene.Way w) { var l = new LineSpec { kind = w.kind, closed = w.closed }; foreach (var p in w.p) { l.points.Add(new Vector3(p.X, 0, p.Y)); l.bridge.Add(false); } return l; }
    public static (Relief, Network, Deck) Build(Scene s, float size)
    {
        var r = new Relief(size, (int)(size/2)) { seed = 7, swell = s.playable ? 3 : 1.2f }; r.forms.AddRange(s.forms);
        foreach (var p in s.props) if (Padded(p.key)) r.pads.Add(new Pad { x = p.x, z = p.z, yaw = p.yaw, w = 8, d = 7.6f, cellar = Kits.Cellar(p.key) });
        r.Raise(); var n = new Network(r, s.ways.Select(Spec)); n.Solve(); return (r, n, new Deck(n));
    }
    static bool Padded(string k) => Kits.Houses.Contains(k);
    struct Box { public string key; public Vector2 c, h; public float yaw, y0, y1; }
    static Box Of(Scene.Prop p, float ground)
    {
        var b = boxes.TryGetValue(p.key+"_LC", out var v) && v[5]-v[2] > .1f ? v : boxes[p.key+"_L0"]; var m = Scene.Turn((b[0]+b[3])/2*p.size, (b[1]+b[4])/2*p.size, p.yaw);
        return new Box { key = p.key, c = new Vector2(p.x, p.z)+m, h = new Vector2((b[3]-b[0])/2, (b[4]-b[1])/2)*p.size, yaw = p.yaw, y0 = ground+p.lift+b[2]*p.size, y1 = ground+p.lift+b[5]*p.size };
    }
    static float Depth(Box a, Box b)        // separating axes; >0 is penetration in metres
    {
        if (a.y0 > b.y1-.05f || b.y0 > a.y1-.05f) return -1; float best = 99;
        foreach (var q in new[]{a, b}) foreach (var ax in new[]{Scene.Turn(1, 0, q.yaw), Scene.Turn(0, 1, q.yaw)})
        {
            float R(Box o) => MathF.Abs(Vector2.Dot(Scene.Turn(1, 0, o.yaw), ax))*o.h.X+MathF.Abs(Vector2.Dot(Scene.Turn(0, 1, o.yaw), ax))*o.h.Y;
            best = MathF.Min(best, R(a)+R(b)-MathF.Abs(Vector2.Dot(a.c-b.c, ax)));
        }
        return best;
    }
    static float Gap(Box b, Vector2 p) { var d = p-b.c; var ax = Scene.Turn(1, 0, b.yaw); var az = Scene.Turn(0, 1, b.yaw); float u = MathF.Abs(Vector2.Dot(d, ax))-b.h.X, v = MathF.Abs(Vector2.Dot(d, az))-b.h.Y; return MathF.Max(u, v); }
    public static void Run()
    {
        boxes = JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(Path.Combine(Root(), "Tools/WorldKit/boxes.json")));
        foreach (var s in Scene.All().Append(Scene.World()))
        {
            string n = "sahne "+s.title; var (r, net, deck) = Build(s, s.playable ? 800 : 200); var all = new List<Box>();
            foreach (var l in net.lines) if (l.curve != null && l.style.family != Family.Follower) Check(l.y.All(float.IsFinite), n+"|yol bozuk");
            foreach (var p in s.props)
            {
                bool known = boxes.ContainsKey(p.key+"_L0"); Check(known, $"{n}|model yok {p.key}"); if (!known) continue;
                float y = Deck.Stand(r, deck, p.x, p.z, 999, out _); var b = Of(p, y); Check(r.Contains(p.x, p.z), $"{n}|arazi dışında {p.key}");
                if (!Flat.Contains(p.key) && !Open.Contains(p.key)) foreach (var o in all) { float d = Depth(b, o); Check(d < .12f, $"{n}|iç içe {p.key} ({p.x:F1},{p.z:F1}) - {o.key} {d:F2} m"); }
                if (!Flat.Contains(p.key) && !Open.Contains(p.key)) all.Add(b);
                if (!Street.Contains(p.key)) foreach (var l in net.lines)
                {
                    if (l.style.family != Family.Road && l.style.family != Family.Rail && l.style.family != Family.River) continue;
                    for (float q = 0; q < l.curve.Length; q += .5f) { float g = Gap(b, l.curve.At(q, out _)); if (g < l.half-.25f) { Check(false, $"{n}|yola taşıyor {p.key} ({p.x:F1},{p.z:F1}) {l.spec.kind} {l.half-g:F2} m"); break; } }
                }
            }
            foreach (var m in s.men)
            {
                Check(Roles.Contains(m.role) && (m.role == "Gorevli" ? Jobs.Contains(m.job) : m.job == null), $"{n}|rol {m.role} {m.job}"); Check(m.route.Length%2 == 0, n+"|rota");
                float y = Deck.Stand(r, deck, m.x, m.z, 999, out var up); Check(up.Y > .8f || m.lift > 0, $"{n}|asker yamaçta {m.role} ({m.x:F1},{m.z:F1}) {up.Y:F2}");
                if (m.lift > 0) continue;
                foreach (var b in all) if (b.y1 > y+.3f && b.y0 < y+1.6f && m.job != "Oturma") Check(Gap(b, new Vector2(m.x, m.z)) > .12f, $"{n}|asker eşyanın içinde {m.role} {m.job} ({m.x:F1},{m.z:F1}) {b.key} {Gap(b, new Vector2(m.x, m.z)):F2}");
                var at = new Vector2(m.x, m.z); var way = new List<Vector2>(); for (int i = 0; i+1 < m.route.Length; i += 2) way.Add(new Vector2(m.route[i], m.route[i+1])); if (way.Count > 0) way.Add(at);
                foreach (var to in way)
                {
                    float len = Vector2.Distance(at, to);
                    for (float q = 0; q <= len; q += .25f) { var v = Vector2.Lerp(at, to, q/MathF.Max(.01f, len)); bool hit = false; foreach (var b in all) if (b.y1 > y+.4f && b.y0 < y+1.6f && Gap(b, v) < .25f) { Check(false, $"{n}|rota {b.key} içinden geçiyor ({v.X:F1},{v.Y:F1}) {m.role}"); hit = true; } if (hit) break; if (r.Height(v.X, v.Y) < -900) break; }
                    at = to;
                }
            }
            // Drivable cars: level, clear of everything, and able to leave.
            foreach (var c in s.cars)
            {
                float y = Deck.Stand(r, deck, c.x, c.z, 999, out var up); var b = new Box { key = "araç", c = new Vector2(c.x, c.z), h = c.model > 2 ? new Vector2(.7f, 1.25f) : new Vector2(1.25f, 2.7f), yaw = c.yaw, y0 = y+.25f, y1 = y+1.9f };
                Check(up.Y > .94f, $"{n}|sürülebilir araç eğimde {c.model} ({c.x:F1},{c.z:F1}) {up.Y:F3}"); foreach (var o in all) Check(Depth(b, o) < -.05f, $"{n}|sürülebilir araç {c.model} ({c.x:F1},{c.z:F1}) {o.key} içinde");
                foreach (var m in s.men) Check(Gap(b, new Vector2(m.x, m.z)) > .3f || m.lift > 0, $"{n}|sürülebilir araç askerin üstünde"); foreach (var o in s.cars) Check(o.Equals(c) || Vector2.Distance(new Vector2(o.x, o.z), b.c) > 6, $"{n}|araçlar üst üste");
                float road = net.lines.Where(l => l.style.family == Family.Road).Min(l => { l.curve.Nearest(b.c, out float d, out _); return d-l.half; }); Check(road < 14, $"{n}|araç yola uzak {c.model} {road:F0} m");
            }
            foreach (var p in s.pumps) { Deck.Stand(r, deck, p.X, p.Y, 999, out var up); Check(up.Y > .94f && all.All(o => Gap(o, new Vector2(p.X, p.Y)) > .8f), $"{n}|servis noktası ({p.X:F0},{p.Y:F0}) {up.Y:F2}"); }
            if (s.playable) foreach (var p in new[]{s.start, s.exit}) { Deck.Stand(r, deck, p.X, p.Y, 999, out var up); Check(up.Y > .9f, $"{n}|başlangıç/kaçış eğimi {up.Y:F2}"); }
        }
        // Soldiers in a trench look over the parapet when they stand, and hide when they crouch.
        {
            var s = Scene.Front(); var (r, net, deck) = Build(s, 200); int low = 0;
            foreach (var m in s.men.Where(m => MathF.Abs(m.z) < 6))
            {
                float y = Deck.Stand(r, deck, m.x, m.z, 999, out _), rim = float.MinValue; for (float q = .8f; q < 4; q += .1f) rim = MathF.Max(rim, Deck.Stand(r, deck, m.x, m.z+q, 999, out _));
                low++; Check(rim-y > 1 && rim-y < 1.42f, $"siper|set yüksekliği {rim-y:F2} ({m.x},{m.z})");
            }
            Check(low >= 5, "siper|asker siperde değil "+low);
        }
        // A border that folds back leaves a vertical step in the verge. Trench styles depend on the cell size.
        foreach (LineKind k in Enum.GetValues(typeof(LineKind))) foreach (float cell in new[]{.5f, 1, 2, 3, 4})
        { var e = LineStyle.Of(k, cell).border; for (int i = 1; e != null && i < e.Length; i++) Check(e[i].o > e[i-1].o, $"kesit|{k} {cell} kenar {i} geri dönüyor"); }
        // Cellars: the opening is exactly there, its size is right, and the rest of the mesh still covers the land once.
        foreach (float yaw in new[]{0f, 90f, 33f})
        {
            var r = new Relief(120, 60) { swell = 2 }; r.pads.Add(new Pad { x = 3.3f, z = -7.1f, yaw = yaw, w = 8, d = 7.6f, cellar = true }); r.Raise(); new Network(r, new LineSpec[0]).Solve();
            var v = new List<Vector3>(); var no = new List<Vector3>(); var c = new List<Vector4>(); var t = new List<int>(); r.Surface(0, 0, r.n, r.n, v, no, c, t); float area = 0; bool back = false;
            for (int i = 0; i < t.Count; i += 3) { var k = Vector3.Cross(v[t[i+1]]-v[t[i]], v[t[i+2]]-v[t[i]]); area += k.Y*.5f; back |= k.Y < -1e-5f; }
            Check(!back, "bodrum|ters yüz"); Check(MathF.Abs(120*120-area-7.2f*6.4f) < .2f, $"bodrum|açıklık {120*120-area:F2} m²"); Check(v.Count == no.Count && v.Count == c.Count, "bodrum|dizi boyu");
            int a = r.Marks(0, 0, r.n, r.n); r.pads[0] = new Pad { x = 4.3f, z = -7.1f, yaw = yaw, w = 8, d = 7.6f, cellar = true }; Check(a != r.Marks(0, 0, r.n, r.n), "bodrum|değişiklik fark edilmedi");
        }
        Roads();
        // Deck: a bridge is stood on from above and passed below.
        {
            var r = new Relief(200, 100) { swell = 0 }; r.Raise(); var road = new LineSpec { kind = LineKind.Asphalt }; foreach (var p in new[]{(-80f, 0f, false), (-20f, 6f, true), (20f, 6f, false), (80f, 0f, false)}) { road.points.Add(new Vector3(p.Item1, p.Item2, 0)); road.bridge.Add(p.Item3); }
            var net = new Network(r, new[]{road}); net.Solve(); var deck = new Deck(net); float over = Deck.Stand(r, deck, 0, 0, 999, out _), under = Deck.Stand(r, deck, 0, 0, 2, out _);
            Check(over > 5 && under < .1f, $"köprü|üst {over:F2} alt {under:F2}"); Check(MathF.Abs(Deck.Stand(r, deck, 0, 60, 999, out _)) < .01f, "köprü|uzak zemin");
        }
    }
    /// What wheels feel: no step along or across a road, through junctions and over bridges, and the right kind of ground below the tyre.
    static void Roads()
    {
        var s = Scene.World(); var (r, net, deck) = Build(s, 800); int wet = 0, samples = 0; float worst = 0; string where = "";
        foreach (var l in net.lines)
        {
            if (l.style.family == Family.River) for (float q = 20; q < l.curve.Length-20; q += 10)
            {
                var p = l.curve.At(q, out _); bool over = deck.Top(p.X, p.Y, 999, out _, out _); float bed = r.Height(p.X, p.Y); Check(deck.Water(p.X, p.Y, out float pool) && pool > bed, $"zemin|nehir yüzeyi yok {p}"); wet++;
                Check(Deck.Under(r, deck, p.X, bed, p.Y) == Sole.Water, $"zemin|nehir yatağı su değil {p} {Deck.Under(r, deck, p.X, bed, p.Y)}"); if (over) { deck.Top(p.X, p.Y, 999, out float y, out _); Check(Deck.Under(r, deck, p.X, y, p.Y) != Sole.Water, $"zemin|köprü üstü su {p}"); }
            }
            if (l.style.family != Family.Road || l.spec.kind == LineKind.Path) continue;
            foreach (float side in new[]{-.8f, 0, .8f})
            {
                float last = float.NaN, before = 0;
                for (float q = 1; q < l.curve.Length-1; q += .25f)
                {
                    var p = l.curve.At(q, out var dir); p += Maths.Right(dir)*side; float y = Deck.Stand(r, deck, p.X, p.Y, l.Y(q)+1, out _); var sole = Deck.Under(r, deck, p.X, y, p.Y); samples++;
                    Check(l.spec.kind == LineKind.Dirt ? sole != Sole.Soil && sole != Sole.Water : sole == Sole.Paved || net.joints.Any(j => Vector3.Distance(j.p, new Vector3(p.X, j.p.Y, p.Y)) < 20), $"zemin|{l.spec.kind} üstünde {sole} ({p.X:F1},{p.Y:F1})");
                    if (!float.IsNaN(last)) { float jolt = MathF.Abs(y-last-before); if (jolt > worst) { worst = jolt; where = $"{l.spec.kind} ({p.X:F1},{p.Y:F1})"; } before = y-last; }
                    last = y;
                }
            }
        }
        Check(worst < .09f, $"zemin|yolda basamak {worst*100:F0} cm {where}"); Console.WriteLine($"Örnek Dünya yolları: {samples} tekerlek noktası, en büyük sarsıntı {worst*100:F1} cm ({where}), {wet} nehir noktası");
    }
    /// The navigation map of the sample world as a picture for the eye (raw RGBA, first row south).
    public static void Map(string path, int px)
    {
        var s = Scene.World(); var (r, net, _) = Build(s, 800); var rng = new Random(3); var trees = new List<Vector3>();
        foreach (var w in s.woods) for (int i = 0; i < w.a*w.b*w.dense*.12f; i++) { float t = (float)rng.NextDouble()*6.283f, q = MathF.Sqrt((float)rng.NextDouble()); var v = Scene.Turn(MathF.Cos(t)*q*w.a, MathF.Sin(t)*q*w.b, w.yaw); trees.Add(new Vector3(w.x+v.X, w.z+v.Y, 2.2f)); }
        var clock = System.Diagnostics.Stopwatch.StartNew(); var m = Chart.Paint(Chart.Take(r, net, trees, 0), px); Console.WriteLine($"harita {px} px: {clock.ElapsedMilliseconds} ms, {m.Length} düzey"); File.WriteAllBytes(path, m[0]);
    }
    static string F(float v) => v.ToString("0.###");
    public static void Export(string path, string name, Func<Relief, Network, string> land)
    {
        var s = Scene.All().Append(Scene.World()).First(x => x.title.StartsWith(name)); var (r, net, deck) = Build(s, s.playable ? 800 : 200);
        string json = land(r, net); var b = new StringBuilder(json.Substring(0, json.Length-1)); float Y(float x, float z) => Deck.Stand(r, deck, x, z, 999, out _);
        string Up(float x, float z) { Deck.Stand(r, deck, x, z, 999, out var n); return F(n.X)+","+F(n.Z)+","+F(n.Y); }
        b.Append(",\"props\":["+string.Join(",", s.props.Select(p => $"[\"{p.key}\",{F(p.x)},{F(p.z)},{F(Y(p.x, p.z)+p.lift)},{F(p.yaw)},{F(p.size)},{(p.tilt ? Up(p.x, p.z) : "0,0,1")}]"))+"]");
        b.Append(",\"men\":["+string.Join(",", s.men.Select(m => $"[\"{m.role}\",\"{m.job}\",{F(m.x)},{F(m.z)},{F(Y(m.x, m.z)+m.lift)},{F(m.yaw)},{(m.prone ? 1 : 0)}]"))+"]}"); File.WriteAllText(path, b.ToString());
    }
}
static class Kits
{
    // Which shells get level ground and a cellar; LivingPlans.All holds the same in Unity.
    public static readonly HashSet<string> Houses = new("House Farm Flats Market Chapel Archive Station Mill Depot Hangar Barn Pump Power".Split(' '));
    public static bool Cellar(string k) => k is "House" or "Farm" or "Flats" or "Market" or "Archive";
}
