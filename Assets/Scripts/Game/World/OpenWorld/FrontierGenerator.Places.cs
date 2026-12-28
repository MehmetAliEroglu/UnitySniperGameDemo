using System.Collections.Generic;
using UnityEngine;

/// <summary>Binalar, kamp ve karakollar, keskin nişancı yuvaları, enkaz, askerler ve bitki örtüsü.</summary>
public partial class FrontierGenerator
{
    // ---- Renkler ----
    // Yüzey türü rengin alfasında taşınır (1 + FrontierProp.Surface); Add bunu ayırıp alfayı 1 yapar
    const float S1 = 2f, S2 = 3f, S3 = 4f, S4 = 5f, S5 = 6f, S6 = 7f;
    static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    static readonly Color Plaster = new Color(0.66f, 0.61f, 0.52f, S1), Brick = new Color(0.47f, 0.30f, 0.23f, S2), StoneWall = new Color(0.47f, 0.45f, 0.41f, S3);
    static readonly Color RoofTile = new Color(0.36f, 0.225f, 0.175f, S6), WoodC = new Color(0.36f, 0.27f, 0.18f, S5), WoodDark = new Color(0.23f, 0.18f, 0.13f, S5);
    static readonly Color Burnt = new Color(0.17f, 0.15f, 0.135f), Bags = new Color(0.50f, 0.44f, 0.31f), Metal = new Color(0.27f, 0.29f, 0.29f);
    static readonly Color Olive = new Color(0.27f, 0.30f, 0.19f), Concrete = new Color(0.52f, 0.51f, 0.48f, S4), Net = new Color(0.24f, 0.29f, 0.17f);
    static readonly Color Rust = new Color(0.38f, 0.23f, 0.15f);

    static readonly string[] Pines = { "Foliage/pine_a", "Foliage/pine_b", "Foliage/pine_c", "Foliage/pine_d" };
    static readonly string[] Leafy = { "Foliage/broad_a", "Foliage/broad_b", "Foliage/broad_c", "Foliage/birch_a" };
    static readonly string[] Rocks = { "Foliage/rock_a", "Foliage/rock_b", "Foliage/rock_c", "Foliage/rock_d", "Foliage/rock_e" };
    static readonly string[] Stones = { "Foliage/rock_b", "Foliage/rock_d", "Foliage/rock_e" };
    static readonly string[] Tufts = { "Foliage/tuft_a", "Foliage/tuft_b", "Foliage/flower" };
    static readonly string[] Bushes = { "Foliage/bush_a", "Foliage/bush_b", "Foliage/bush_a", "Foliage/fern" };
    static readonly string[] Tents = { "Nature/tent_detailedOpen", "Nature/tent_detailedClosed" };
    static readonly string[] Containers = { "Industrial/shipping-container-a", "Industrial/shipping-container-b", "Industrial/shipping-container-c" };

    /// <summary>Bir yerin yerel eksenleri: (sağ, yukarı, ileri) → dünya.</summary>
    struct Frame
    {
        public Vector3 o; public float yaw;
        public Frame(Vector3 origin, float yaw) { o = origin; this.yaw = yaw; }
        public Vector3 At(float x, float y, float z) => o + Rot(yaw, x, y, z);
        public Frame Sub(float x, float z, float turn) => new Frame(At(x, 0f, z), yaw + turn);
    }

    /// <summary>Yürümeyi engelleyen parçanın yerdeki izi.</summary>
    struct Blocker { public Vector3 c; public float sin, cos, hx, hz; }
    readonly List<Blocker> blockers = new List<Blocker>();
    /// <summary>Ağaç dikilmeyecek hatlar (rota ve yuvaların atış koridorları).</summary>
    readonly List<(Vector3 a, Vector3 b, float r)> corridors = new List<(Vector3, Vector3, float)>();

    // =====================================================================
    #region Parça koyma
    FrontierProp Add(FrontierProp p)
    {
        p.surface = (FrontierProp.Surface)Mathf.Clamp(Mathf.RoundToInt(p.color.a) - 1, 0, 6);
        p.color.a = 1f;
        plan.props.Add(p);
        return p;
    }

    void Block(Vector3 c, float yaw, float hx, float hz)
    {
        float r = yaw * Mathf.Deg2Rad;
        blockers.Add(new Blocker { c = c, sin = Mathf.Sin(r), cos = Mathf.Cos(r), hx = hx, hz = hz });
    }

    Color Vary(Color c, float a = 0.035f)
    {
        float v = Mathf.Round(Range(-1.4f, 1.4f)) * a;    // az sayıda ton: aynı renkler birlikte çizilir
        return new Color(Mathf.Clamp01(c.r + v), Mathf.Clamp01(c.g + v), Mathf.Clamp01(c.b + v), c.a);
    }

    /// <summary>Tabanı (x, y, z)'de duran kutu.</summary>
    FrontierProp Box(Frame f, float x, float y, float z, float w, float hgt, float d, Color c, float turn = 0f, float pitch = 0f, float roll = 0f, bool collider = true)
    {
        Vector3 pos = f.At(x, y + hgt * 0.5f, z);
        if (collider && y < 1.5f && y + hgt > 0.5f && hgt > 0.35f) Block(pos, f.yaw + turn, w * 0.5f, d * 0.5f);
        return Add(new FrontierProp { shape = FrontierProp.Shape.Box, pos = pos, euler = V(pitch, f.yaw + turn, roll), size = V(w, hgt, d), color = c, collider = collider });
    }

    FrontierProp Cyl(Frame f, float x, float y, float z, float radius, float hgt, Color c, bool collider = true, float pitch = 0f, float roll = 0f)
    {
        Vector3 pos = f.At(x, y + hgt * 0.5f, z);
        if (collider && y < 1.5f && hgt > 0.5f) Block(pos, f.yaw, radius, radius);
        return Add(new FrontierProp { shape = FrontierProp.Shape.Cylinder, pos = pos, euler = V(pitch, f.yaw, roll), size = V(radius * 2f, hgt, radius * 2f), color = c, collider = collider });
    }

    FrontierProp Model(string path, Vector3 pos, float yaw, float size, bool fitHeight = false, bool collider = true, float blockRadius = -1f)
    {
        // Paket modellerinin parlak renkleri yerine savaş paleti
        Color? paint = path.StartsWith("Survival/box") ? Vary(new Color(0.37f, 0.31f, 0.20f), 0.03f)
                     : path == "Survival/barrel" ? Pick(new[] { Rust, Olive, Metal })
                     : path == "Survival/workbench" ? WoodC
                     : path.Contains("container-a") ? new Color(0.27f, 0.31f, 0.33f) : path.Contains("container-b") ? new Color(0.42f, 0.25f, 0.18f)
                     : path.Contains("container-c") ? new Color(0.31f, 0.34f, 0.23f) : path.Contains("detail-tank") ? new Color(0.45f, 0.45f, 0.42f) : (Color?)null;
        if (collider) Block(pos, yaw, blockRadius > 0f ? blockRadius : size * 0.36f, blockRadius > 0f ? blockRadius : size * 0.5f);
        return Add(new FrontierProp { shape = FrontierProp.Shape.Model, model = path, pos = pos, euler = V(0f, yaw, 0f), size = V(size, size, size), fitHeight = fitHeight, collider = collider, tint = paint.HasValue, color = paint ?? Color.white });
    }

    /// <summary>Kum torbası duvarı. Araziye uyar: iki ucu zemine oturur, eğimde duvar da yatar.</summary>
    /// <param name="level">Döşeme ya da mevzi üstünde: araziye uydurma, f'nin yüksekliğinde düz dursun</param>
    void SandbagWall(Frame f, float x, float z, float length, float hgt, float turn, bool level = false)
    {
        int rows = Mathf.Max(1, Mathf.RoundToInt(hgt / 0.28f));
        Frame w = f.Sub(x, z, turn);
        float left = w.o.y, right = w.o.y;
        if (!level)
        {
            left = GroundUnder(w.At(-length * 0.5f, 0f, 0f));
            right = GroundUnder(w.At(length * 0.5f, 0f, 0f));
            float sink = 0f;            // ortadaki çukurda da altı boş kalmasın
            for (float t = 0.2f; t < 0.9f; t += 0.2f)
                sink = Mathf.Max(sink, Mathf.Lerp(left, right, t) - GroundUnder(w.At((t - 0.5f) * length, 0f, 0f)));
            left -= Mathf.Min(sink, 0.35f);
            right -= Mathf.Min(sink, 0.35f);
        }
        float slope = Mathf.Atan2(right - left, length) * Mathf.Rad2Deg;
        for (int r = 0; r < rows; r++)
        {
            // tek tek torbalar; sıralar tuğla gibi kaydırılır
            float len = length - (r % 2) * 0.34f;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.66f));
            for (int i = 0; i < n; i++)
            {
                float bx = (i + 0.5f) * len / n - len * 0.5f, rise = Mathf.Lerp(left, right, bx / length + 0.5f) - w.o.y;
                Box(w, bx, rise + r * 0.27f - 0.02f, Range(-0.03f, 0.03f), len / n - 0.035f, 0.265f, Range(0.5f, 0.58f) - r * 0.03f, Vary(Bags, 0.03f), Range(-5f, 5f), 0f, slope + Range(-3.5f, 3.5f), false);
            }
        }
        var body = new Frame(V(w.o.x, (left + right) * 0.5f, w.o.z), w.yaw);
        Box(body, 0f, 0f, 0f, length, rows * 0.28f, 0.6f, Color.white, 0f, 0f, slope).visible = false;
    }

    /// <summary>Kalın bir parçanın altındaki en alçak zemin (çevresindeki 30 cm dahil).</summary>
    float GroundUnder(Vector3 p)
    {
        float y = plan.Height(p.x, p.z);
        foreach (float s in new[] { -0.3f, 0.3f }) y = Mathf.Min(y, Mathf.Min(plan.Height(p.x + s, p.z), plan.Height(p.x, p.z + s)));
        return y;
    }

    /// <summary>Zeminin eğimi: (öne yatma, yana yatma) derece. Araçlar ve ağır parçalar yere paralel dursun.</summary>
    (float pitch, float roll) Lean(Vector3 pos, float yaw, float length, float width)
    {
        var f = new Frame(pos, yaw);
        float H(float x, float z) { Vector3 q = f.At(x, 0f, z); return plan.Height(q.x, q.z); }
        return (-Mathf.Atan2(H(0f, length * 0.5f) - H(0f, -length * 0.5f), length) * Mathf.Rad2Deg,
                Mathf.Atan2(H(width * 0.5f, 0f) - H(-width * 0.5f, 0f), width) * Mathf.Rad2Deg);
    }

    /// <summary>Yola konan beton blok: zemine oturur ve eğimle yatar.</summary>
    void ConcreteBlock(Frame f, float x, float z, float turn)
    {
        Vector3 pos = OnGround(f, x, z);
        var (pitch, roll) = Lean(pos, f.yaw + turn, 0.6f, 2.2f);
        Box(new Frame(pos, f.yaw), 0f, -0.05f, 0f, 2.2f, 0.95f, 0.6f, Concrete, turn, pitch, roll);
    }

    /// <summary>Görünmez çarpışma kutusu.</summary>
    void Collider(Frame f, float x, float y, float z, float w, float hgt, float d, float turn = 0f)
        => Box(f, x, y, z, w, hgt, d, Color.white, turn).visible = false;

    /// <summary>Merdiven: ince basamaklar + altında takılmadan çıkılan görünmez rampa. (x, z): ilk basamağın önü, +z yönünde çıkar.</summary>
    void Stairs(Frame f, float x, float y, float z, float turn, float rise, float run, float width, Color c)
    {
        Frame s = f.Sub(x, z, turn);
        s.o += Vector3.up * y;
        int n = Mathf.CeilToInt(rise / 0.24f);
        for (int i = 0; i < n; i++)
            Box(s, 0f, rise * (i + 1) / n - 0.09f, run * (i + 0.5f) / n, width, 0.09f, run / n + 0.05f, c, 0f, 0f, 0f, false);
        float len = Mathf.Sqrt(rise * rise + run * run) + 0.35f;
        float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        Vector3 up = V(0f, Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad));
        Vector3 mid = V(0f, rise * 0.5f, run * 0.5f) - up * 0.1f;
        Add(new FrontierProp
        {
            shape = FrontierProp.Shape.Box, pos = s.At(mid.x, mid.y, mid.z), euler = V(-angle, s.yaw, 0f),
            size = V(width, 0.2f, len), color = c, visible = false
        });
        // iki yan kiriş
        foreach (float sx in new[] { -1f, 1f })
            Add(new FrontierProp
            {
                shape = FrontierProp.Shape.Box, pos = s.At(sx * width * 0.5f, rise * 0.5f - 0.12f, run * 0.5f), euler = V(-angle, s.yaw, 0f),
                size = V(0.08f, 0.2f, len - 0.3f), color = Dim(c, 0.85f), collider = false
            });
    }

    void AmmoCrate(Vector3 pos, float yaw)
    {
        var f = new Frame(pos, yaw);
        Box(f, 0f, 0f, 0f, 0.8f, 0.34f, 0.42f, Olive);
        Box(f, 0f, 0.33f, 0f, 0.84f, 0.06f, 0.46f, Olive * 0.8f, 0f, 0f, 0f, false);
        Box(f, 0f, 0.12f, 0.215f, 0.5f, 0.1f, 0.01f, new Color(0.75f, 0.68f, 0.35f), 0f, 0f, 0f, false);
        plan.ammo.Add(pos);
    }
    #endregion

    // =====================================================================
    #region Yıkık evler
    /// <summary>
    /// 1 m'lik duvar sütunlarından ev. damage 0: sağlam (içi kapalı, çatılı); 0,3-1: gittikçe yıkık, içine girilir.
    /// Kapı -z yüzünde. nest: üst katta atış yeri olan iki katlı ev.
    /// </summary>
    void House(Frame f, int w, int d, float wallH, float damage, Color wall, bool nest = false)
    {
        wall = Vary(wall);
        float hx = w * 0.5f, hz = d * 0.5f;
        int broken = RangeInt(0, 4);            // en çok yıkılan köşe
        Vector3 hole = V(broken % 2 == 0 ? -hx : hx, 0f, broken < 2 ? -hz : hz);
        float reach = Mathf.Lerp(0f, (w + d) * 0.62f, damage);
        var ends = new float[8];                // her cephenin ilk ve son sütununun boyu

        for (int side = 0; side < 4; side++)
        {
            int count = side < 2 ? w : d;
            int start = 0; float runTop = -1f;
            for (int i = 0; i <= count; i++)
            {
                float top = -2f; int open = 0;
                if (i < count)
                {
                    float along = -count * 0.5f + i + 0.5f;
                    Vector3 p = side == 0 ? V(along, 0f, -hz) : side == 1 ? V(along, 0f, hz) : side == 2 ? V(-hx, 0f, along) : V(hx, 0f, along);
                    top = wallH;
                    if (damage > 0f)
                    {
                        float dist = Flat(p, hole);
                        if (dist < reach) top = Mathf.Lerp(0.35f, wallH, Mathf.Clamp01(dist / reach) * 0.85f + Range(-0.12f, 0.15f));
                        if (nest && side == 1) top = Mathf.Max(top, 3.85f);
                    }
                    if (side == 0 && i == count / 2) open = 1;                                        // kapı
                    else if (i % 3 == 1 && i < count - 1) open = 2;                                   // pencere
                    if (open == 1)
                    {
                        if (top > 2.3f) WallPiece(f, side, along, 1f, 2.15f, top, hx, hz, wall);
                    }
                    else if (open == 2)
                    {
                        WallPiece(f, side, along, 1f, 0f, Mathf.Min(0.95f, top), hx, hz, wall);
                        if (top > 2.3f) WallPiece(f, side, along, 1f, 2.05f, top, hx, hz, wall);
                        if (damage <= 0f) WallPiece(f, side, along, 1f, 0.95f, 2.05f, hx, hz, new Color(0.10f, 0.11f, 0.12f), 0.12f);
                        Window(f, side, along, hx, hz, top, damage <= 0f);
                    }
                    if (nest && side == 1 && open == 0 && top > 3.9f) top = 3.85f;                     // üst kat ön cephesi: siper boyu
                    if (i == 0) ends[side * 2] = top;
                    if (i == count - 1) ends[side * 2 + 1] = top;
                    if (open != 0) top = -2f;
                }
                // aynı boydaki komşu sütunları tek parça yap
                if (i == 0) { runTop = top; start = 0; continue; }
                if (Mathf.Abs(top - runTop) > 0.01f)
                {
                    if (runTop > 0f) WallPiece(f, side, -count * 0.5f + (start + i) * 0.5f, i - start, 0f, runTop, hx, hz, wall);
                    start = i; runTop = top;
                }
            }
        }

        // Köşe taşları: iki duvarın buluştuğu boşluğu kapatır
        for (int k = 0; k < 4; k++)
        {
            bool right = k % 2 == 1, back = k > 1;
            float post = Mathf.Min(ends[(back ? 2 : 0) + (right ? 1 : 0)], ends[(right ? 6 : 4) + (back ? 1 : 0)]);
            if (post > 0.3f) Box(f, right ? hx : -hx, -0.3f, back ? hz : -hz, 0.40f, post + 0.3f, 0.40f, wall.a == S5 ? WoodDark : wall.a == S1 ? StoneWall : wall, 0f, 0f, 0f, false);
        }

        if (damage <= 0f)
        {
            Box(f, 0f, 0.02f, -hz - 0.02f, 1f, 2.13f, 0.1f, WoodDark);
            Add(new FrontierProp { shape = FrontierProp.Shape.Prism, pos = f.At(0f, wallH, 0f), euler = V(0f, f.yaw, 0f), size = V(w + 0.9f, d * 0.42f, d + 0.9f), color = Vary(RoofTile) });
            Box(f, hx * 0.5f, wallH + 0.3f, hz * 0.4f, 0.7f, d * 0.42f, 0.7f, Brick, 0f, 0f, 0f, false);
            return;
        }

        // Moloz ve yanık kirişler
        Vector3 hc = hole * 0.72f;
        int rubble = Mathf.RoundToInt(5 + damage * 9);
        for (int i = 0; i < rubble; i++)
        {
            float s = Range(0.25f, 0.8f);
            float rx = hc.x + Range(-2.4f, 2.4f), rz = hc.z + Range(-2.4f, 2.4f);
            bool outside = Mathf.Abs(rx) > hx || Mathf.Abs(rz) > hz;        // duvarın dışına saçılan moloz araziye düşer
            Box(f, rx, (outside ? OnGround(f, rx, rz).y - f.o.y : 0f) - 0.12f, rz, s, s * 0.6f, s * Range(0.7f, 1.4f), Vary(i % 3 == 0 ? Brick : Dim(wall, 0.85f)), Range(0f, 90f), Range(-18f, 18f), Range(-18f, 18f), false);
        }
        if (!nest)
            for (int i = 0; i < 3; i++)
                Box(f, Range(-hx * 0.5f, hx * 0.5f), Range(0.9f, 1.5f), Range(-hz * 0.4f, hz * 0.4f), 0.18f, 0.2f, Range(d * 0.6f, d * 0.95f), Burnt, Range(-50f, 50f), Range(14f, 32f), 0f, false);

        if (nest)
        {
            // Üst kat: ön cephede balkon gibi kalan döşeme + içeriden merdiven
            const float floor = 2.75f;
            Box(f, 0f, floor - 0.2f, hz - 1.9f, w - 0.3f, 0.2f, 3.5f, WoodC);
            Stairs(f, hx - 0.95f, 0f, hz - 3.6f - 3.4f, 0f, floor, 3.4f, 1.1f, WoodDark);
            foreach (float px in new[] { -hx * 0.45f, hx * 0.2f }) Box(f, px, 0f, hz - 3.5f, 0.2f, floor - 0.2f, 0.2f, WoodDark);
            SandbagWall(new Frame(f.At(0f, floor, hz - 0.65f), f.yaw), 0f, 0f, 2f, 0.55f, 0f, true);
        }
    }

    /// <summary>Pencere: taş denizlik, ahşap hatıl ve kasa. Sağlam evde kepenkler kapalı. Yalnızca görünüş.</summary>
    void Window(Frame f, int side, float along, float hx, float hz, float top, bool shut)
    {
        void Piece(float u, float y, float w, float hgt, float d, Color c, float shift = 0f)
        {
            float edge = side == 0 ? -hz - shift : side == 1 ? hz + shift : side == 2 ? -hx - shift : hx + shift;
            if (side < 2) Box(f, along + u, y, edge, w, hgt, d, c, 0f, 0f, 0f, false);
            else Box(f, edge, y, along + u, d, hgt, w, c, 0f, 0f, 0f, false);
        }
        if (top > 0.94f) Piece(0f, 0.93f, 1.16f, 0.07f, 0.46f, Dim(StoneWall, 1.1f));
        if (top <= 2.3f) return;
        Piece(0f, 2.05f, 1.3f, 0.16f, 0.38f, WoodDark);
        foreach (float s in new[] { -1f, 1f })
        {
            Piece(s * 0.465f, 1f, 0.07f, 1.05f, 0.36f, WoodC);
            if (shut) Piece(s * 0.215f, 1.01f, 0.42f, 1.03f, 0.05f, Dim(WoodC, 0.9f), 0.13f);
        }
    }

    void WallPiece(Frame f, int side, float along, float length, float bottom, float top, float hx, float hz, Color c, float thick = 0.32f)
    {
        if (top - bottom < 0.05f) return;
        if (bottom <= 0f && top > 0.6f && c.a == S1)      // sıvalı evin taş kaidesi
        {
            float t = thick + 0.09f;
            if (side < 2) Box(f, along, -0.3f, side == 0 ? -hz : hz, length + 0.004f, 0.72f, t, StoneWall, 0f, 0f, 0f, false);
            else Box(f, side == 2 ? -hx : hx, -0.3f, along, t, 0.72f, length + 0.004f, StoneWall, 0f, 0f, 0f, false);
        }
        if (side < 2) Box(f, along, bottom, side == 0 ? -hz : hz, length, top - bottom, thick, c);
        else Box(f, side == 2 ? -hx : hx, bottom, along, thick, top - bottom, length, c);
    }

    /// <summary>Kulesine çıkılabilen yıkık kilise. Atış yeri kulenin tepesinde (+z yönüne bakar).</summary>
    Vector3 BellTower(Frame f)
    {
        const float half = 2.7f, rise = 2.12f, floor = rise * 4f, roomH = 2.9f, th = 0.35f;
        Color wall = Vary(StoneWall);
        // Gövde duvarları (kapı -z'de)
        Box(f, 0f, 0f, half, half * 2f, floor, th, wall);
        Box(f, -half, 0f, 0f, th, floor, half * 2f, wall);
        Box(f, half, 0f, 0f, th, floor, half * 2f, wall);
        Box(f, -half * 0.5f - 0.3f, 0f, -half, half - 0.6f, floor, th, wall);
        Box(f, half * 0.5f + 0.3f, 0f, -half, half - 0.6f, floor, th, wall);
        Box(f, 0f, 2.3f, -half, 1.25f, floor - 2.3f, th, wall);
        // Dört kollu merdiven, köşelerde sahanlık
        const float lane = 1.05f, c0 = half - th * 0.5f - lane * 0.5f;
        float run = (c0 - lane * 0.5f) * 2f;
        for (int i = 0; i < 4; i++)
        {
            Frame q = new Frame(f.o, f.yaw - i * 90f);         // sol duvardan başlar, saat yönünün tersi
            float y = i * rise;
            Stairs(q, c0, y, -run * 0.5f, 0f, rise, run, lane, WoodC);
            if (i < 3) Box(q, c0, y + rise - 0.14f, c0, lane, 0.14f, lane, WoodC);
        }
        // Üst döşeme: son kolun üstü açık kalır
        Frame last = new Frame(f.o, f.yaw - 270f);
        float inner = half - th * 0.5f;
        const float back = 0.45f;       // son kola dönerken baş çarpmasın
        Box(last, -lane * 0.5f - back * 0.5f, floor - 0.16f, 0f, inner * 2f - lane - back, 0.16f, inner * 2f, WoodC);
        Box(last, inner - lane - back * 0.5f, floor - 0.16f, inner * 0.35f, back, 0.16f, inner * 1.3f, WoodC);
        Box(last, c0, floor - 0.16f, c0, lane + 0.06f, 0.16f, lane + 0.06f, WoodC);
        // Çan odası: köşe ayakları, parapet, çatı
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box(f, sx * (half - 0.25f), floor, sz * (half - 0.25f), 0.7f, roomH, 0.7f, wall);
        for (int i = 0; i < 4; i++)
        {
            Frame q = new Frame(f.o, f.yaw + i * 90f);
            Box(q, 0f, floor, half, half * 2f - 1f, 0.8f, th, wall);
        }
        Box(f, 0f, floor + roomH, 0f, half * 2f + 0.5f, 0.25f, half * 2f + 0.5f, Dim(wall, 0.9f));
        Add(new FrontierProp { shape = FrontierProp.Shape.Cone, pos = f.At(0f, floor + roomH + 0.25f, 0f), euler = V(0f, f.yaw, 0f), size = V(half * 2.3f, 4.2f, half * 2.3f), color = Vary(RoofTile), collider = false });
        return f.At(0f, floor, 0.3f);
    }
    #endregion

    // =====================================================================
    #region Yerlerin içi
    void BuildPlaces()
    {
        foreach (FrontierPlace p in plan.places)
        {
            var f = new Frame(p.center, p.yaw);
            switch (p.kind)
            {
                case FrontierPlace.Kind.Village: Village(p, f); break;
                case FrontierPlace.Kind.Frontline: Frontline(p, f); break;
                case FrontierPlace.Kind.Checkpoint: Checkpoint(p, f); break;
                case FrontierPlace.Kind.Depot: Depot(p, f); break;
                case FrontierPlace.Kind.Camp: Camp(p, f); break;
                case FrontierPlace.Kind.Relay: Relay(p, f); break;
                default: Farm(p, f); break;
            }
        }
    }

    void Spot(FrontierPlace p, Frame f, float x, float z)
    {
        Vector3 q = f.At(x, 0f, z);
        p.spots.Add(plan.Ground(q.x, q.z));
    }

    /// <summary>Yolun (x≈0, ±z) iki yanına dizilmiş evler, ortada meydan ve çan kulesi.</summary>
    void Village(FrontierPlace p, Frame f)
    {
        // Kule meydanın bir yanında; oyuncunun geldiği yöne (güney) bakar
        float ts = Chance(0.5f) ? 1f : -1f;
        Frame tower = f.Sub(ts * 17f, 0f, 180f);
        Vector3 stand = BellTower(tower);
        House(new Frame(tower.At(0f, 0f, 9.2f), tower.yaw + 180f), 8, 13, 4.5f, 0.75f, StoneWall);
        plan.nests.Add(new FrontierNest { kind = FrontierNest.Kind.Tower, stand = stand, yaw = tower.yaw, occupied = true });
        plan.crows.Add(tower.At(0f, 12f, 0f));

        var slots = new List<(float x, float z)>();
        foreach (float z in new[] { -44f, -26f, 22f, 41f })
            foreach (float x in new[] { -1f, 1f }) slots.Add((x * Range(15f, 18f), z + Range(-2f, 2f)));
        foreach (float x in new[] { -38f, 38f }) { slots.Add((x + Range(-2f, 2f), Range(-16f, -12f))); slots.Add((x + Range(-2f, 2f), Range(14f, 18f))); }
        Shuffle(slots);
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            float face = s.x > 0f ? -90f : 90f;     // kapı (−z) yola baksın
            Frame h1 = f.Sub(s.x, s.z, face + 180f + 180f + Range(-6f, 6f));
            float damage = i < 4 ? 0f : i < 7 ? Range(0.3f, 0.5f) : Range(0.65f, 1f);
            House(h1, RangeInt(7, 9), RangeInt(7, 9), 3f, damage, Pick(new[] { Plaster, Plaster, Brick, StoneWall }));
            if (damage > 0.8f && plan.smokes.Count < 5) plan.smokes.Add(h1.At(0f, 0.6f, 0f));
        }

        Frame sq = f.Sub(-ts * 13f, 1f, 0f);
        Cyl(sq, 0f, 0f, 0f, 1.1f, 0.85f, StoneWall);          // kuyu
        Model("Survival/workbench", sq.At(3f, 0f, 4f), 20f, 1.8f);
        SandbagWall(f, 5.5f, -9f, 4f, 1f, 0f);
        SandbagWall(f, -5.5f, 9f, 4f, 1f, 0f);
        for (int i = 0; i < 4; i++) Model("Survival/box", f.At(-ts * (7f + i % 2 * 1.2f), 0f, -4f + i / 2 * 1.3f), Range(-8f, 8f), 1.1f, true, true, 0.6f);
        Wreck(f.At(3.4f, 0f, 32f), f.yaw + 24f, "Cars/suv", 4.4f, false);
        Fire(f.At(-ts * 9f, 0f, 6f));

        Spot(p, f, -ts * 7.2f, 6f); Spot(p, f, -ts * 6f, -1.6f); Spot(p, f, ts * 8f, 0f);
        Spot(p, f, 0f, -14f); Spot(p, f, 0f, 16f); Spot(p, f, 5f, -34f); Spot(p, f, -5f, 33f);
        Spot(p, f, 27f, -20f); Spot(p, f, -27f, -20f); Spot(p, f, 27f, 30f); Spot(p, f, -27f, 30f);
    }

    void Frontline(FrontierPlace p, Frame f)
    {
        // Dikenli tel, tank engelleri, enkaz; siper içinde sığınaklar
        foreach (float z in new[] { -17f, 17f })
            foreach (float sx in new[] { -1f, 1f })
                for (float x = 12f; x < 105f; x += 5f)
                {
                    if (Chance(0.22f)) continue;
                    Vector3 q = f.At(sx * x, 0f, z + Mathf.Sin(x * 0.2f) * 2.5f);
                    if (!Inside(q, 30f) || OtherPlaceNear(q, p, 4f)) continue;
                    Wire(plan.Ground(q.x, q.z), f.yaw + Range(-6f, 6f));
                }
        for (int i = 0; i < 12; i++)
        {
            Vector3 q = f.At((i % 2 == 0 ? -1f : 1f) * Range(8f, 60f), 0f, Range(-9f, 9f));
            Hedgehog(plan.Ground(q.x, q.z), Range(0f, 90f));
        }
        Wreck(OnGround(f, -13f, -4f), f.yaw + 62f, "Cars/truck", 7f, true);
        Wreck(OnGround(f, 19f, 6f), f.yaw - 35f, "Cars/truck-flat", 7f, true);
        Wreck(OnGround(f, 44f, -7f), f.yaw + 120f, "Cars/van", 5f, false);
        // Yolda barikat
        SandbagWall(f, 5f, -22f, 4f, 1f, 0f); SandbagWall(f, -5f, 22f, 4f, 1f, 0f);
        // Mezarlar
        for (int i = 0; i < 9; i++)
        {
            Frame g = new Frame(OnGround(f, -24f - i % 3 * 2.2f, 44f + i / 3 * 2.6f), f.yaw);
            Box(g, 0f, -0.1f, 0f, 0.09f, 1.2f, 0.09f, WoodC, 0f, Range(-9f, 9f), Range(-8f, 8f), false);
            Box(g, 0f, 0.72f, 0f, 0.6f, 0.09f, 0.08f, WoodC, 0f, 0f, Range(-6f, 6f), false);
            Box(g, 0f, -0.08f, -0.95f, 0.7f, 0.2f, 1.5f, new Color(0.30f, 0.24f, 0.17f), 0f, 0f, 0f, false);
        }
        // Siper içi kaplama ve sığınak çatıları
        foreach (var line in plan.trenches)
            for (int i = 2; i < line.Count - 1; i += 4)
            {
                Vector3 a = line[i], b = line[i + 1], m = plan.Ground((a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f);
                Frame t = new Frame(m, YawTo(a, b));
                Box(t, 0f, 1.95f, 0f, 5f, 0.22f, 3.2f, WoodDark);
                Box(t, 0f, 2.15f, 0f, 4.6f, 0.35f, 2.8f, new Color(0.30f, 0.25f, 0.17f), 0f, 0f, 0f, false);
                foreach (float sz in new[] { -1.4f, 1.4f }) foreach (float sx in new[] { -0.95f, 0.95f }) Cyl(t, sx, 0f, sz, 0.09f, 1.98f, WoodC, false);
                Model("Survival/box", t.At(0.55f, 0.02f, 0.9f), Range(0f, 90f), 0.5f, true, false);
            }
        plan.crows.Add(OnGround(f, 19f, 6f) + Vector3.up * 2.4f);
        plan.crows.Add(OnGround(f, -40f, 3f));
        foreach (var s in new[] { (-4f, -27f), (4f, 27f), (-30f, -26f), (28f, -26f), (-28f, 25f), (30f, 26f), (0f, 0f), (-6f, 12f), (7f, -11f) })
        {
            Vector3 q = OnGround(f, s.Item1, s.Item2);
            p.spots.Add(q);
        }
    }

    Vector3 OnGround(Frame f, float x, float z)
    {
        Vector3 q = f.At(x, 0f, z);
        return plan.Ground(q.x, q.z);
    }

    static bool Inside(Vector3 q, float margin) => q.x > MinX + margin && q.x < MaxX - margin && q.z > margin && q.z < MaxZ - margin;

    void Checkpoint(FrontierPlace p, Frame f)
    {
        House(f.Sub(-10f, 1f, 90f), 5, 4, 2.7f, 0f, Concrete);
        SandbagWall(f, 5.2f, -8f, 4.5f, 1.1f, 0f); SandbagWall(f, -5.2f, -8f, 4.5f, 1.1f, 0f);
        SandbagWall(f, 5.2f, 8f, 4.5f, 1.1f, 0f); SandbagWall(f, 7.6f, -6f, 4f, 1.1f, 90f);
        foreach (float z in new[] { -13f, 13f }) { ConcreteBlock(f, -1.9f, z, 8f); ConcreteBlock(f, 1.9f, z + 4.5f, -6f); }
        // kalkık bariyer
        Box(f, 3.6f, 0f, 0f, 0.35f, 1.1f, 0.35f, Metal);
        for (int i = 0; i < 6; i++)
            Box(f, 3.6f - 0.35f * i, 1.05f + i * 0.72f, 0f, 0.14f, 0.8f, 0.14f, i % 2 == 0 ? new Color(0.62f, 0.14f, 0.11f) : new Color(0.8f, 0.78f, 0.72f), 0f, 0f, 26f, false);
        Truck(f.At(10.5f, 0f, 3f), f.yaw + 6f);
        Hedgehog(f.At(-6f, 0f, -15f), 20f); Hedgehog(f.At(6.5f, 0f, -16f), 55f);
        Model("Survival/barrel", f.At(6.5f, 0f, -4.5f), 0f, 0.95f, true, true, 0.4f);
        Fire(f.At(-6f, 0f, 6.5f));
        Spot(p, f, -4.6f, 5.2f); Spot(p, f, 0f, -4f); Spot(p, f, 4.6f, 4.5f); Spot(p, f, -5.5f, -5f); Spot(p, f, 0f, 9.5f);
    }

    void Depot(FrontierPlace p, Frame f)
    {
        float s = Chance(0.5f) ? 1f : -1f;
        for (int i = 0; i < 5; i++)
        {
            Vector3 q = f.At(s * (13f + i % 3 * 5.2f), 0f, -13f + i / 3 * 9f);
            Model(Containers[i % 3], q, f.yaw + (i == 4 ? 12f : 0f), 6.1f, false, true).size.y = 2.6f;
        }
        House(f.Sub(s * 18f, 14f, -s * 90f + 180f), 9, 11, 4f, 0.35f, Metal * 1.25f);
        Truck(f.At(-s * 9f, 0f, -9f), f.yaw + 90f); Truck(f.At(-s * 9f, 0f, -3f), f.yaw + 90f);
        for (int i = 0; i < 9; i++)
        {
            Vector3 q = f.At(-s * (12f + i % 3 * 1.4f), 0f, 9f + i / 3 * 1.4f);
            Model("Survival/box", q, Range(-6f, 6f), 1.15f, true, true, 0.6f);
        }
        for (int i = 0; i < 7; i++) Model("Survival/barrel", f.At(-s * (20f + i % 4 * 0.9f), 0f, 2f + i / 4 * 0.9f), Range(0f, 360f), 0.95f, true, true, 0.4f);
        SandbagWall(f, 5.5f, -20f, 5f, 1.1f, 0f); SandbagWall(f, -5.5f, 21f, 5f, 1.1f, 0f);
        Watchtower(f.Sub(-s * 22f, 17f, 180f), true);
        Fire(f.At(-s * 7f, 0f, 4f));
        Spot(p, f, -s * 5.2f, 3.5f); Spot(p, f, s * 7f, -7f); Spot(p, f, s * 8f, 6f); Spot(p, f, -s * 8f, 15f); Spot(p, f, 0f, -17f); Spot(p, f, 0f, 18f); Spot(p, f, -s * 15f, -6f);
    }

    void Camp(FrontierPlace p, Frame f)
    {
        Fire(f.At(0f, 0f, 0f));
        foreach (float a in new[] { 30f, 150f, 270f }) Model("Nature/log", f.At(Mathf.Sin(a * Mathf.Deg2Rad) * 2.4f, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * 2.4f), f.yaw + a + 90f, 1.9f, false, false);
        for (int i = 0; i < 6; i++)
        {
            float a = 25f + i * 55f + Range(-5f, 5f);
            Model(Tents[i % 2], f.At(Mathf.Sin(a * Mathf.Deg2Rad) * 11f, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * 11f), f.yaw + a + 180f, 3.8f);
        }
        Truck(f.At(-13f, 0f, 14f), f.yaw + 70f);
        Model("Nature/log_stack", f.At(15f, 0f, -5f), f.yaw + 80f, 2.4f);
        Model("Survival/workbench", f.At(-6f, 0f, -13.5f), f.yaw + 10f, 1.9f);
        for (int i = 0; i < 4; i++) Model("Survival/box", f.At(5f + i % 2 * 1.1f, 0f, -14f - i / 2 * 1.1f), Range(-9f, 9f), 0.95f, true, true, 0.5f);
        SandbagWall(f, 0f, 20f, 5f, 1f, 0f); SandbagWall(f, 19f, 4f, 5f, 1f, 90f);
        Spot(p, f, 0f, 3.6f); Spot(p, f, -3.6f, -1.6f); Spot(p, f, 3.7f, -1.7f); Spot(p, f, -5.5f, -11.8f); Spot(p, f, 0f, 17f); Spot(p, f, 16f, 3f); Spot(p, f, 10f, -13f);
    }

    void Relay(FrontierPlace p, Frame f)
    {
        House(f.Sub(-7f, -5f, 90f), 7, 5, 2.8f, 0f, Concrete);
        // Kafes direk
        Frame m = f.Sub(4f, 5f, 0f);
        for (int s = 0; s < 6; s++)
        {
            float w = 1.5f - s * 0.18f;
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) Box(m, sx * w * 0.5f, s * 3f, sz * w * 0.5f, 0.1f, 3f, 0.1f, Rust, 0f, 0f, 0f, s == 0);
            Box(m, 0f, s * 3f + 2.9f, 0f, w, 0.08f, 0.08f, Rust, 0f, 0f, 0f, false); Box(m, 0f, s * 3f + 2.9f, 0f, 0.08f, 0.08f, w, Rust, 0f, 0f, 0f, false);
            Box(m, w * 0.5f, s * 3f, 0f, 0.06f, 3.1f, 0.06f, Rust, 0f, 26f, 0f, false); Box(m, 0f, s * 3f, w * 0.5f, 0.06f, 3.1f, 0.06f, Rust, 0f, 0f, 26f, false);
        }
        Box(m, 0f, 18f, 0f, 0.07f, 4f, 0.07f, Metal, 0f, 0f, 0f, false);
        Model("Industrial/detail-tank", f.At(-1.5f, 0f, -11f), f.yaw, 2.2f, true, true, 1f);
        Model("Industrial/shipping-container-b", f.At(11f, 0f, -7f), f.yaw + 15f, 6.1f).size.y = 2.6f;
        SandbagWall(f, 0f, 17f, 6f, 1.1f, 0f); SandbagWall(f, -17f, 4f, 5f, 1.1f, 90f); SandbagWall(f, 17f, 3f, 5f, 1.1f, 90f);
        Watchtower(f.Sub(-12f, 11f, 180f), true);
        Fire(f.At(1f, 0f, -3f));
        Spot(p, f, 2.8f, -1.5f); Spot(p, f, 0f, 14.5f); Spot(p, f, -14.5f, 3f); Spot(p, f, 14.5f, 2f); Spot(p, f, 5f, -12f);
    }

    void Farm(FrontierPlace p, Frame f)
    {
        House(f.Sub(-13f, 5f, 90f), 9, 8, 3f, 0.45f, Plaster);
        // İki katlı yıkık ahır: üst katı boş bir yuva
        Frame barn = f.Sub(13f, 6f, Range(150f, 210f) - f.yaw);
        House(barn, 8, 10, 5.2f, 0.55f, Dim(WoodC, 1.15f), true);
        plan.nests.Add(new FrontierNest { kind = FrontierNest.Kind.House, stand = barn.At(-0.6f, 2.75f, 3.1f), yaw = barn.yaw });
        for (int i = 0; i < 7; i++)
        {
            FrontierProp hay = Cyl(f, -4f + i % 4 * 2.2f, 0f, -13f - i / 4 * 2f, 0.75f, 1.3f, new Color(0.62f, 0.52f, 0.27f), true, 0f, 90f);
            hay.pos.y = p.center.y + 0.75f;
        }
        for (int r = 0; r < 3; r++)
            for (int i = 0; i < 4; i++)
                if (Chance(0.7f)) Tree(f.At(-24f + r * 4.5f, 0f, -20f + i * 4.6f), false, 4.6f);
        Wreck(f.At(3f, 0f, 15f), f.yaw + 200f, "Cars/truck-flat", 6.4f, false);
        plan.crows.Add(barn.At(0f, 5.4f, -4.8f));
        Spot(p, f, 0f, 2f); Spot(p, f, -5f, -8f); Spot(p, f, 6f, -5f); Spot(p, f, -2f, 11f);
    }

    /// <summary>Merdivenli ahşap gözcü kulesi. +z yönüne bakar, merdiven arkadan çıkar.</summary>
    Vector3 Watchtower(Frame f, bool guard)
    {
        const float half = 1.6f, floor = 4.6f, run = 5.6f;
        f.o = plan.Ground(f.o.x, f.o.z);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
        {
            Box(f, sx * half, -1f, sz * half, 0.24f, floor + 1f, 0.24f, WoodC);
            Box(f, sx * half, floor, sz * half, 0.14f, 2.3f, 0.14f, WoodC, 0f, 0f, 0f, false);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            Box(f, s * half, 1.2f, 0f, 0.1f, 3.9f, 0.12f, WoodDark, 0f, 52f * s, 0f, false);
            Box(f, 0f, 1.2f, s * half, 0.12f, 3.9f, 0.1f, WoodDark, 0f, 0f, 52f * s, false);
        }
        Box(f, 0f, floor - 0.18f, 0f, half * 2f + 0.5f, 0.18f, half * 2f + 0.5f, WoodC);
        Box(f, 0f, floor, half + 0.15f, half * 2f + 0.4f, 0.8f, 0.1f, WoodC);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(f, s * (half + 0.15f), floor, 0f, 0.1f, 0.8f, half * 2f + 0.4f, WoodC);
            Box(f, s * 1.2f, floor, -half - 0.15f, 1.1f, 0.8f, 0.1f, WoodC);
        }
        Box(f, 0f, floor + 0.45f, half + 0.24f, half * 2f, 0.35f, 0.06f, Net, 0f, 0f, 0f, false);
        // Yokuşta merdivenin ayağı havada kalmasın: aynı eğimle zemine kadar uzar
        float foot = 0f, len = run;
        for (int i = 0; i < 6; i++)
        {
            Vector3 q = f.At(0f, 0f, -half - 0.25f - len);
            foot = Mathf.Clamp(plan.Ground(q.x, q.z).y - f.o.y, -4f, 1.5f);
            len = run * (floor - foot) / floor;
        }
        Stairs(f, 0f, foot, -half - 0.25f - len, 0f, floor - foot, len, 1.1f, WoodC);
        Add(new FrontierProp { shape = FrontierProp.Shape.Prism, pos = f.At(0f, floor + 2.3f, 0f), euler = V(0f, f.yaw, 0f), size = V(half * 2f + 1f, 0.9f, half * 2f + 1f), color = WoodDark, collider = false });
        Vector3 stand = f.At(0f, floor, 0.4f);
        if (guard) plan.soldiers.Add(new SoldierSpawn { position = stand, yaw = f.yaw, stationary = true });
        return stand;
    }

    void Fire(Vector3 pos)
    {
        pos = plan.Ground(pos.x, pos.z);
        Model("Nature/campfire_logs", pos, Range(0f, 360f), 1.2f, false, false);
        Model("Nature/campfire_stones", pos, Range(0f, 360f), 1.5f, false, false);
        Block(pos, 0f, 0.7f, 0.7f);
        plan.fires.Add(pos);
    }

    void Truck(Vector3 pos, float yaw)
    {
        FrontierProp t = Model(Chance(0.6f) ? "Cars/truck" : "Cars/truck-flat", plan.Ground(pos.x, pos.z), yaw, 7f);
        t.tint = true; t.color = Vary(Olive);
        var (pitch, roll) = Lean(pos, yaw, 4.5f, 2f);
        t.euler = V(pitch, yaw, roll);
    }

    void Wreck(Vector3 pos, float yaw, string model, float size, bool smoke)
    {
        pos = plan.Ground(pos.x, pos.z);
        FrontierProp w = Model(model, pos + Vector3.up * -0.12f, yaw, size);
        w.tint = true; w.color = Chance(0.45f) ? Rust * 0.8f : Burnt;
        var (pitch, roll) = Lean(pos, yaw, size * 0.65f, 2f);
        w.euler = V(pitch + Range(-5f, 5f), yaw, roll + Range(-7f, 7f));
        var f = new Frame(pos, yaw);
        for (int i = 0; i < 4; i++)
        {
            Vector3 q = OnGround(f, Range(-2.6f, 2.6f), Range(-4f, 4f));
            Box(new Frame(q, Range(0f, 360f)), 0f, 0f, 0f, Range(0.3f, 0.9f), 0.06f, Range(0.3f, 0.8f), Burnt, 0f, Range(-15f, 15f), 0f, false).detail = true;
        }
        Model("Cars/debris-tire", OnGround(f, 2.4f, 2.4f), Range(0f, 360f), 0.75f, false, false).detail = true;
        ForDisc(pos.x, pos.z, size * 0.85f, (i, x, z, d) => scar[i] = Mathf.Max(scar[i], Smooth(1.3f - d / (size * 0.85f))));
        if (smoke) plan.smokes.Add(pos + Vector3.up * 1.2f);
    }

    void Hedgehog(Vector3 pos, float yaw)
    {
        var f = new Frame(plan.Ground(pos.x, pos.z), yaw);
        Box(f, 0f, 0.5f, 0f, 0.13f, 0.13f, 1.9f, Rust, 0f, 42f, 0f, false);
        Box(f, 0f, 0.5f, 0f, 0.13f, 0.13f, 1.9f, Rust, 120f, 42f, 0f, false);
        Box(f, 0f, 0.5f, 0f, 0.13f, 0.13f, 1.9f, Rust, 240f, 42f, 0f, false);
        Collider(f, 0f, 0f, 0f, 0.9f, 1f, 0.9f);
    }

    void Wire(Vector3 pos, float yaw)
    {
        var f = new Frame(pos, yaw);
        Vector3 end = f.At(5f, 0f, 0f);
        float rise = plan.Height(end.x, end.z) - pos.y, slope = Mathf.Clamp(Mathf.Atan2(rise, 5f) * Mathf.Rad2Deg, -30f, 30f);   // tel sonraki kazığa uzanır
        rise = Mathf.Tan(slope * Mathf.Deg2Rad) * 2.5f;
        foreach (float s in new[] { -1f, 1f })
            Box(f, 0f, -0.1f, 0f, 0.07f, 1.35f, 0.07f, WoodDark, 0f, 0f, 32f * s, false).detail = true;
        for (int i = 0; i < 3; i++)
            Box(f, 2.5f, rise + 0.3f + i * 0.3f, 0f, 5f, 0.025f, 0.025f, Metal, 0f, 0f, slope + Range(-2.5f, 2.5f), false).detail = true;
    }
    #endregion

    // =====================================================================
    #region Keskin nişancı yuvaları
    readonly List<FrontierNest> ridgeNests = new List<FrontierNest>();

    /// <summary>
    /// Arazide görüşü gerçekten iyi noktaları arar: her aday için kaç düşman bölgesinin ve yol parçasının
    /// 110-430 m arasından görüldüğü ölçülür. İlk yuva her zaman oyuncunun başlangıcına yakındır.
    /// </summary>
    void ChooseNests()
    {
        var cand = new List<(Vector3 p, float score, int places, float yaw)>();
        for (float z = 60f; z < MaxZ - 60f; z += 13f)
            for (float x = MinX + 60f; x < MaxX - 60f; x += 13f)
            {
                Vector3 p = V(x + Range(-5f, 5f), 0f, z + Range(-5f, 5f));
                float rd = roadDist[Cell(p.x, p.z)];
                if (rd < 14f || plan.Slope(p.x, p.z) > 24f) continue;
                bool ok = true;
                foreach (FrontierPlace o in plan.places) if (Flat(o.center, p) < o.radius + 35f) { ok = false; break; }
                if (!ok) continue;
                foreach (var t in plan.trenches) foreach (Vector3 q in t) if (Flat(q, p) < 12f) ok = false;
                if (!ok) continue;
                Vector3 eye = plan.Ground(p.x, p.z) + Vector3.up * 1.3f;
                int places = 0; float road = 0f; Vector3 look = Vector3.zero;
                foreach (FrontierPlace o in plan.places)
                {
                    float d = Flat(o.center, p);
                    if (d < 110f || d > 430f) continue;
                    int seen = 0;
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 q = k == 0 ? o.center : o.center + Rot(o.yaw + k * 90f, 0f, 0f, o.radius * 0.45f);
                        if (plan.Sees(eye, plan.Ground(q.x, q.z) + Vector3.up * 1.3f)) seen++;
                    }
                    if (seen < 3) continue;
                    places++;
                    look += (o.center - p).normalized * (300f / d);
                }
                for (int k = 0; k < plan.road.Count; k += 9)
                {
                    float d = Flat(plan.road[k], p);
                    if (d < 60f || d > 380f || !plan.Sees(eye, plan.road[k] + Vector3.up * 1.2f)) continue;
                    road += 1f;
                    look += (plan.road[k] - p).normalized * 0.25f;
                }
                if (places == 0 && road < 5f) continue;
                cand.Add((plan.Ground(p.x, p.z), places * 6f + road, places, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg));
            }
        cand.Sort((a, b) => b.score.CompareTo(a.score));

        void Take(float zMin, float zMax, int count, float apart)
        {
            foreach (var c in cand)
            {
                if (count == 0) return;
                if (c.p.z < zMin || c.p.z > zMax) continue;
                bool far = true;
                foreach (FrontierNest n in ridgeNests) if (Flat(n.stand, c.p) < apart) { far = false; break; }
                if (!far) continue;
                ridgeNests.Add(new FrontierNest { stand = c.p, yaw = c.yaw, visiblePlaces = c.places });
                count--;
            }
        }
        Take(60f, 250f, 1, 0f);
        for (int band = 0; band < 3; band++) Take(180f + band * 235f, 415f + band * 235f, 2, 130f);
        Take(60f, MaxZ, 2, 130f);

        for (int i = 0; i < ridgeNests.Count; i++)
        {
            FrontierNest n = ridgeNests[i];
            n.kind = i % 3 == 1 ? FrontierNest.Kind.Stand : FrontierNest.Kind.Ridge;
            float y = n.stand.y;
            MarkFine(n.stand.x, n.stand.z, 8f);
            ForDisc(n.stand.x, n.stand.z, 9f, (k, x, z, d) => h[k] = Mathf.Lerp(h[k], y, 1f - Smooth((d - 3.4f) / 5.6f)));
        }
    }

    void BuildNests()
    {
        // Başlangıca yakın yuva boş; uzaktakilerin bir kısmında düşman nişancı var
        int enemy = 0;
        for (int i = 0; i < ridgeNests.Count; i++)
        {
            FrontierNest n = ridgeNests[i];
            n.stand = plan.Ground(n.stand.x, n.stand.z);
            var f = new Frame(n.stand, n.yaw);
            n.occupied = i > 0 && n.stand.z > 260f && enemy < 3 && i % 2 == 0;
            if (n.occupied) enemy++;
            if (n.kind == FrontierNest.Kind.Stand)
            {
                n.stand = Watchtower(f, false);
                if (!n.occupied) AmmoCrate(n.stand + Rot(n.yaw, 1.1f, 0f, -1f), n.yaw + 90f);
            }
            else RidgeNest(f, n.occupied);
            plan.nests.Add(n);
        }
        foreach (FrontierNest n in plan.nests)
        {
            if (n.kind == FrontierNest.Kind.House) AmmoCrate(n.stand + Rot(n.yaw, -2.4f, 0f, -0.9f), n.yaw);
            if (n.occupied) plan.soldiers.Add(new SoldierSpawn { position = n.stand, yaw = n.yaw, stationary = true, sniper = true });
            // Atış koridoru: görülen yerlere giden hatta, yuvanın önünde ağaç olmasın
            foreach (FrontierPlace p in plan.places)
            {
                float d = Flat(p.center, n.stand);
                if (d < 60f || d > 450f || !plan.Sees(n.stand + Vector3.up * 1.2f, p.center + Vector3.up * 1.3f)) continue;
                Vector3 dir = (p.center - n.stand) / d;
                corridors.Add((n.stand, n.stand + dir * Mathf.Min(d, 90f), 6f));
                corridors.Add((n.stand + dir * Mathf.Min(d, 90f), p.center, 3.5f));
            }
        }
    }

    /// <summary>Sırt mevzisi: kum torbası hilali (ortası yüzüstü atış için alçak), kayalar, kamuflaj ağı, mühimmat.</summary>
    void RidgeNest(Frame f, bool enemy)
    {
        SandbagWall(f, 0f, 1.7f, 1.5f, 0.3f, 0f, true);
        foreach (float s in new[] { -1f, 1f })
        {
            SandbagWall(f, s * 1.75f, 1.45f, 2f, 0.85f, s * 14f);
            SandbagWall(f, s * 2.85f, 0.1f, 2.4f, 0.85f, s * 80f);
            Model(Pick(Rocks), OnGround(f, s * 4.6f, 0.9f) + Vector3.up * -0.25f, Range(0f, 360f), 3.1f);
            foreach (float z in new[] { -1.7f, 1.2f }) Cyl(f, s * 2.3f, 0f, z, 0.05f, 2.05f, WoodC, false);
        }
        Box(f, 0f, 2f, -0.25f, 5.2f, 0.05f, 3.6f, Net, 0f, 5f, 0f, false);
        for (int i = 0; i < 7; i++)                                    // ağdan sarkan yaprak şeritler
            Box(f, Range(-2.4f, 2.4f), 1.72f, i < 4 ? 1.5f : -2f, Range(0.25f, 0.6f), Range(0.2f, 0.36f), 0.03f, Vary(Net, 0.025f), Range(-20f, 20f), 0f, 0f, false).detail = true;
        Box(f, 0f, 0.01f, 0f, 0.75f, 0.05f, 1.9f, Olive * 0.8f, 0f, 0f, 0f, false);      // mat
        if (!enemy) AmmoCrate(f.At(-1.9f, 0f, -0.9f), f.yaw + 78f);
        else Model("Survival/box", f.At(-1.9f, 0f, -0.9f), f.yaw, 0.5f, true, false);
    }
    #endregion

    // =====================================================================
    #region Yol enkazı, başlangıç ve çıkış
    void RoadWrecks()
    {
        string[] cars = { "Cars/truck", "Cars/truck-flat", "Cars/van", "Cars/suv" };
        int made = 0;
        for (float t = 0.12f; t < 0.95f; t += Range(0.07f, 0.13f))
        {
            int i = RoadIndex(t);
            Vector3 c = plan.road[i];
            bool near = false;
            foreach (FrontierPlace p in plan.places) if (Flat(p.center, c) < p.radius + 12f) near = true;
            if (near) continue;
            string car = Pick(cars);
            Vector3 q = c + Rot(RoadYaw(i), (Chance(0.5f) ? 1f : -1f) * Range(4.5f, 6.5f), 0f, 0f);
            Wreck(q, RoadYaw(i) + Range(-55f, 55f), car, car.Contains("truck") ? 7f : 4.8f, made++ % 2 == 0);
        }
        // Seyrek yalnız harabeler: arazide siper ve soluklanma yeri
        int ruins = 0;
        for (int tries = 0; tries < 400 && ruins < 7; tries++)
        {
            Vector3 q = V(Range(MinX + 90f, MaxX - 90f), 0f, Range(110f, MaxZ - 90f));
            if (roadDist[Cell(q.x, q.z)] < 16f || plan.Slope(q.x, q.z) > 9f || AnyPlaceNear(q, 45f) || NearNest(q, 30f)) continue;
            Vector3 g = plan.Ground(q.x, q.z);
            bool flat = true;
            for (int a = 0; a < 8; a++) { Vector3 e = g + Rot(a * 45f, 0f, 0f, 6f); if (Mathf.Abs(plan.Height(e.x, e.z) - g.y) > 0.8f) flat = false; }
            if (!flat) continue;
            g.y -= 0.35f;
            House(new Frame(g, Range(0f, 360f)), RangeInt(6, 9), RangeInt(6, 8), 3.2f, Range(0.6f, 1f), Pick(new[] { StoneWall, Brick, Plaster }));
            if (ruins % 2 == 0) plan.crows.Add(g + Vector3.up * 3.3f);
            ruins++;
        }
    }

    bool AnyPlaceNear(Vector3 q, float margin)
    {
        foreach (FrontierPlace o in plan.places) if (Flat(o.center, q) < o.radius + margin) return true;
        return false;
    }

    bool NearNest(Vector3 q, float r)
    {
        foreach (FrontierNest n in plan.nests) if (Flat(n.stand, q) < r) return true;
        return false;
    }

    void StartAndExit()
    {
        int si = RoadIndex(0.045f), ei = RoadIndex(0.955f);
        Vector3 s = plan.road[si];
        plan.startYaw = RoadYaw(si + 3);
        var f = new Frame(s, plan.startYaw);
        // Vurulmuş kendi aracımız: buradan yaya devam ediyoruz
        Wreck(OnGround(f, 1.2f, 9f), plan.startYaw + 38f, "Cars/truck", 7f, true);
        SandbagWall(new Frame(OnGround(f, -4f, 5f), plan.startYaw), 0f, 0f, 3.5f, 1f, 0f);
        AmmoCrate(OnGround(f, -3.2f, 3f), plan.startYaw + 20f);
        plan.start = OnGround(f, -1.5f, 0f);
        plan.exit = plan.road[ei];
        var e = new Frame(plan.exit, RoadYaw(ei));
        foreach (float sx in new[] { -1f, 1f })
        {
            SandbagWall(new Frame(OnGround(e, sx * 6f, 6f), e.yaw), 0f, 0f, 4f, 1.1f, 0f);
            Hedgehog(OnGround(e, sx * 5f, -8f), 30f * sx);
        }
        Truck(OnGround(e, 8f, 12f), e.yaw + 160f);
    }
    #endregion

    // =====================================================================
    #region Askerler
    /// <summary>İki nokta arasında gövde genişliğinde engel var mı?</summary>
    bool Clear(Vector3 a, Vector3 b, float r = 0.45f)
    {
        float len = Flat(a, b);
        int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.4f));
        foreach (Blocker k in blockers)
        {
            float reach = len * 0.5f + k.hx + k.hz + r;
            if (Flat(k.c, (a + b) * 0.5f) > reach) continue;
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)n) - k.c;
                float lx = p.x * k.cos - p.z * k.sin, lz = p.x * k.sin + p.z * k.cos;
                if (Mathf.Abs(lx) < k.hx + r && Mathf.Abs(lz) < k.hz + r) return false;
            }
        }
        for (int i = 0; i <= n; i += 2)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)n);
            if (plan.Slope(p.x, p.z) > 38f) return false;
        }
        return true;
    }

    /// <summary>Noktaları, arası açık olan sıraya dizer; kapalı olanları atlar. Dönüş yolu da açık kalsın diye gidip gelir.</summary>
    Vector3[] DailyRoute(List<Vector3> spots, int first, int max)
    {
        var left = new List<Vector3>(spots);
        var route = new List<Vector3> { left[first] };
        left.RemoveAt(first);
        while (route.Count < max)
        {
            int pick = -1;
            Shuffle(left);
            for (int i = 0; i < left.Count; i++) if (Clear(route[route.Count - 1], left[i])) { pick = i; break; }
            if (pick < 0) break;
            route.Add(left[pick]);
            left.RemoveAt(pick);
        }
        for (int i = route.Count - 2; i > 0; i--) route.Add(route[i]);
        return route.ToArray();
    }

    void PlaceSoldiers()
    {
        foreach (FrontierPlace p in plan.places)
        {
            p.spots.RemoveAll(s => !Clear(s, s));
            if (p.spots.Count == 0) continue;
            int count = p.kind == FrontierPlace.Kind.Village ? 8 : p.kind == FrontierPlace.Kind.Frontline ? 6 : p.kind == FrontierPlace.Kind.Depot ? 5
                      : p.kind == FrontierPlace.Kind.Camp ? 5 : p.kind == FrontierPlace.Kind.Farm ? 2 : 4;
            for (int i = 0; i < count; i++)
            {
                // Kimi ateş başında uzun oturur, kimi yer değiştirip iş görür
                bool idle = i % 3 == 0;
                Vector3[] route = DailyRoute(p.spots, i % p.spots.Count, idle ? 2 : 5);
                plan.soldiers.Add(new SoldierSpawn
                {
                    position = route[0], yaw = Range(0f, 360f), route = route, stationary = route.Length < 2,
                    waitMin = idle ? 14f : 4f, waitMax = idle ? 40f : 15f
                });
                for (int k = 0; k < route.Length - 1; k++) corridors.Add((route[k], route[k + 1], 1.6f));
            }
        }

        // Yol devriyeleri: yerler arasında ikişerli gidip gelir
        for (int g = 0; g < 4; g++)
        {
            float a = 0.2f + g * 0.185f, b = a + 0.15f;
            var line = new List<Vector3>();
            for (int i = RoadIndex(a); i <= RoadIndex(b); i += 3) line.Add(plan.road[i]);
            PatrolPair(line);
        }
        // Patika devriyeleri: yan yerlerle yol arasında tek kişi
        foreach (var path in plan.paths)
        {
            var line = new List<Vector3>();
            for (int i = 7; i < path.Count; i += 3) line.Add(path[i]);
            if (line.Count > 3) Patrol(line, 0f);
        }
    }

    void PatrolPair(List<Vector3> line) { Patrol(line, -1.1f); Patrol(line, 1.1f); }

    void Patrol(List<Vector3> line, float offset)
    {
        var pts = new List<Vector3>();
        for (int i = 0; i < line.Count; i++)
        {
            float yaw = YawTo(line[Mathf.Max(0, i - 1)], line[Mathf.Min(line.Count - 1, i + 1)]);
            Vector3 q = line[i] + Rot(yaw, offset, 0f, 0f);
            // Engel varsa yolun öbür yanına kay
            foreach (float o in new[] { 0f, 2f, -2f, 3.2f, -3.2f, 4.5f, -4.5f, 6f, -6f })
            {
                Vector3 t = q + Rot(yaw, o, 0f, 0f);
                if (!Clear(t, t) || (pts.Count > 0 && !Clear(pts[pts.Count - 1], t))) continue;
                pts.Add(plan.Ground(t.x, t.z));
                break;
            }
        }
        if (pts.Count < 3) return;
        for (int k = 0; k < pts.Count - 1; k++) corridors.Add((pts[k], pts[k + 1], 1.6f));
        int n = pts.Count;
        for (int i = n - 2; i > 0; i--) pts.Add(pts[i]);
        // Yolda durmadan yürür, uçlarda mola verir
        plan.soldiers.Add(new SoldierSpawn { position = pts[0], yaw = 0f, route = pts.ToArray(), waitMin = 0f, waitMax = 0.3f, restMin = 10f, restMax = 22f, restIndex = n - 1 });
    }
    #endregion

    // =====================================================================
    #region Bitki örtüsü
    float ForestDensity(float x, float z) => Noise(x, z, 120f, 11) * 0.75f + Noise(x, z, 37f, 12) * 0.35f;

    static float SegDist(Vector3 p, Vector3 a, Vector3 b)
    {
        float dx = b.x - a.x, dz = b.z - a.z, l = dx * dx + dz * dz;
        float t = l < 0.001f ? 0f : Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / l);
        return Flat(p, V(a.x + dx * t, 0f, a.z + dz * t));
    }

    bool Free(Vector3 p, float margin)
    {
        foreach (var c in corridors) if (SegDist(p, c.a, c.b) < c.r + margin) return false;
        foreach (FrontierNest n in plan.nests) if (Flat(n.stand, p) < 7f + margin) return false;
        foreach (Blocker k in blockers)
        {
            if (Mathf.Abs(k.c.x - p.x) + Mathf.Abs(k.c.z - p.z) > 14f + margin) continue;
            Vector3 q = p - k.c;
            float lx = q.x * k.cos - q.z * k.sin, lz = q.x * k.sin + q.z * k.cos;
            if (Mathf.Abs(lx) < k.hx + margin + 0.5f && Mathf.Abs(lz) < k.hz + margin + 0.5f) return false;
        }
        return Flat(plan.start, p) > 7f && Flat(plan.exit, p) > 10f;
    }

    void Tree(Vector3 p, bool pine, float height)
    {
        p = plan.Ground(p.x, p.z);
        Add(new FrontierProp { shape = FrontierProp.Shape.Model, model = Pick(pine ? Pines : Leafy), pos = p + Vector3.up * -0.12f, euler = V(0f, Range(0f, 360f), 0f), size = V(height, height, height), fitHeight = true });
    }

    /// <summary>Topçu ateşinde kırılmış ağaç gövdesi.</summary>
    void DeadTree(Vector3 p)
    {
        p = plan.Ground(p.x, p.z);
        var f = new Frame(p, Range(0f, 360f));
        float hgt = Range(1.6f, 5.5f), r = Range(0.14f, 0.24f);
        Add(new FrontierProp { shape = FrontierProp.Shape.Cylinder, pos = f.At(0f, hgt * 0.5f - 0.2f, 0f), euler = V(Range(-7f, 7f), f.yaw, Range(-7f, 7f)), size = V(r * 2f, hgt, r * 2f), color = Dim(Burnt, 1.6f) });
        if (hgt > 3f)
            for (int i = 0; i < 2; i++)
                Box(f, 0f, hgt * Range(0.55f, 0.8f), 0.35f, 0.09f, 0.09f, Range(0.7f, 1.4f), Dim(Burnt, 1.6f), Range(0f, 360f), -35f, 0f, false).detail = true;
    }

    void Vegetation()
    {
        const float step = 7.6f;
        for (float z = 6f; z < MaxZ - 4f; z += step)
            for (float x = MinX + 5f; x < MaxX - 4f; x += step)
            {
                Vector3 p = V(x + Range(-3f, 3f), 0f, z + Range(-3f, 3f));
                int cell = Cell(p.x, p.z);
                float dens = ForestDensity(p.x, p.z);
                float edge = Mathf.Min(Mathf.Min(p.x - MinX, MaxX - p.x), Mathf.Min(p.z, MaxZ - p.z));
                if (edge < 60f) dens = Mathf.Max(dens, 0.62f);
                float slope = plan.Slope(p.x, p.z);
                bool treeOk = roadDist[cell] > 7f && slope < 41f && !InsidePlace(p, 2f);
                if (treeOk && Range(0.47f, 0.76f) < dens)
                {
                    if (!Free(p, 0.6f)) continue;
                    if (scar[cell] > 0.25f || (scar[cell] > 0.05f && Chance(0.5f))) { if (Chance(0.55f)) DeadTree(p); continue; }
                    bool pine = Noise(p.x, p.z, 170f, 13) > 0.38f ? Chance(0.93f) : Chance(0.25f);
                    Tree(p, pine, pine ? Range(8f, 14.5f) : Range(6.5f, 10f));
                    continue;
                }
                // Açıklık: kaya, çalı, tek tük ağaç
                float roll = Range(0f, 1f);
                if (roadDist[cell] < 5f || scar[cell] > 0.5f || InsidePlace(p, -6f) || !Free(p, 0.8f)) continue;
                Vector3 g = plan.Ground(p.x, p.z);
                if (roll < 0.05f || (slope > 34f && roll < 0.3f))
                {
                    float s = Range(1.2f, slope > 30f ? 5f : 3.4f);
                    Model(Pick(Rocks), g + Vector3.up * -0.18f * s, Range(0f, 360f), s);
                }
                else if (roll < 0.085f && treeOk) Tree(p, Chance(0.5f), Range(6f, 11f));
                else if (roll < 0.10f) Model(Pick(Stones), g + Vector3.up * -0.1f, Range(0f, 360f), Range(0.6f, 1.5f)).detail = true;
                else if (roll < 0.38f)
                {
                    string bush = Pick(Bushes);
                    float tall = Range(0.6f, 1.35f);
                    if (bush == "Foliage/fern") tall *= 0.55f;      // eğreltiotu alçak ve yayvandır
                    Model(bush, g + Vector3.up * -0.05f, Range(0f, 360f), tall, true, false).detail = true;
                }
                else if (roll < 0.40f) Model("Nature/stump_round", g + Vector3.up * -0.05f, Range(0f, 360f), Range(0.5f, 0.8f), false, false).detail = true;
            }
        // Ot öbekleri
        for (int i = 0; i < 1500; i++)
        {
            Vector3 p = V(Range(MinX + 40f, MaxX - 40f), 0f, Range(20f, MaxZ - 20f));
            int cell = Cell(p.x, p.z);
            if (roadDist[cell] < 3.6f || scar[cell] > 0.35f || plan.Slope(p.x, p.z) > 33f || !Free(p, -0.6f)) continue;
            Model(Pick(Tufts), plan.Ground(p.x, p.z), Range(0f, 360f), Range(0.4f, 0.85f), true, false).detail = true;
        }
        // Siper içi ve kenarı: birkaç kırık tahta
        foreach (var line in plan.trenches)
            for (int i = 0; i < line.Count - 1; i++)
            {
                float yaw = YawTo(line[i], line[i + 1]);
                Vector3 mid = new Frame(line[i], yaw).At(0f, 0f, 2.5f);
                mid = plan.Ground(mid.x, mid.z);
                Box(new Frame(mid, yaw), 0f, 0.01f, 0f, 0.75f, 0.05f, 3.2f, WoodDark, Range(-7f, 7f), Lean(mid, yaw, 3.2f, 0.75f).pitch, 0f, false).detail = true;
            }
    }

    bool InsidePlace(Vector3 p, float margin)
    {
        foreach (FrontierPlace o in plan.places)
            if (o.kind != FrontierPlace.Kind.Frontline && Flat(o.center, p) < o.radius + margin) return true;
        return false;
    }
    #endregion
}
