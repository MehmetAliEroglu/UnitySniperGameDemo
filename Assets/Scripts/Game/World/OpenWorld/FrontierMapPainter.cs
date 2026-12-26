using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Açık dünyanın kâğıt haritası: kabartma gölgesi, eşyükselti çizgileri, orman, yol, patika, siper ve binalar.
/// Plandan çizilir (kamera gerekmez); mini harita ve büyük harita aynı resmi kullanır.
/// </summary>
public static class FrontierMapPainter
{
    static readonly Color Paper = new Color(0.86f, 0.82f, 0.70f), Meadow = new Color(0.74f, 0.75f, 0.56f), Forest = new Color(0.53f, 0.61f, 0.42f);
    static readonly Color Earth = new Color(0.77f, 0.68f, 0.53f), Rocky = new Color(0.72f, 0.69f, 0.63f);
    static readonly Color Contour = new Color(0.55f, 0.40f, 0.26f), Ink = new Color(0.17f, 0.16f, 0.14f), RoadFill = new Color(0.95f, 0.90f, 0.76f);
    static readonly Color Tree = new Color(0.30f, 0.41f, 0.26f), Leafy = new Color(0.47f, 0.50f, 0.25f), Building = new Color(0.36f, 0.22f, 0.18f), Steel = new Color(0.36f, 0.38f, 0.38f);

    static Color[] px;
    static int size;
    static float k;     // piksel / metre

    /// <summary>Alttan üste satırlar (Texture2D düzeni).</summary>
    public static Color32[] Paint(FrontierPlan plan, int resolution)
    {
        size = resolution;
        k = size / (float)FrontierPlan.Size;
        px = new Color[size * size];
        Base(plan);

        foreach (List<Vector3> path in plan.paths) Line(path, 1.1f, new Color(0.50f, 0.38f, 0.25f), 0.85f, 5f, 3f);
        Line(plan.road, 4.6f, Ink, 0.8f);
        Line(plan.road, 3.0f, RoadFill, 1f);

        foreach (FrontierProp p in plan.props)
            if (p.shape == FrontierProp.Shape.Model && p.collider && p.model.StartsWith("Foliage/") && !p.model.Contains("rock"))
            {
                bool pine = p.model.Contains("pine");
                Vector2 c = ToPx(p.pos);
                float r = Mathf.Clamp(p.size.x * (pine ? 0.20f : 0.28f), 1.4f, 3.4f) * k;
                Disc(c + new Vector2(0.6f, -0.8f) * k, r, Ink, 0.28f);
                Disc(c, r, pine ? Tree : Leafy, 0.92f);
                Disc(c + new Vector2(-0.3f, 0.35f) * r, r * 0.45f, Color.white, 0.13f);
            }

        foreach (List<Vector3> t in plan.trenches) { Line(t, 2.6f, Ink, 0.85f); Teeth(t); }
        foreach (FrontierProp p in plan.props) Structure(p, plan);
        Border();

        var result = new Color32[px.Length];
        for (int i = 0; i < px.Length; i++) result[i] = px[i];
        px = null;
        return result;
    }

    static Vector2 ToPx(Vector3 p) => new Vector2((p.x - FrontierPlan.MinX) * k, (p.z - FrontierPlan.MinZ) * k);

    static void Base(FrontierPlan plan)
    {
        const int N = FrontierPlan.Size + 1;
        float[] h = plan.heights;
        // Çizgiler ve gölge pürüzsüz olsun diye yumuşatılmış yükseklik
        float[] s = Blur(h, N, 3), g = Blur(h, N, 1);
        float[] woods = new float[N * N], bare = new float[N * N];
        for (int i = 0; i < woods.Length; i++)
        {
            Color32 w = plan.layers[i];
            woods[i] = w.a / 255f;
            bare[i] = Mathf.Max(w.r, w.g) / 255f;
        }
        woods = Blur(woods, N, 6);
        bare = Blur(bare, N, 1);
        for (int y = 0; y < size; y++)
        {
            float gz = Mathf.Min((y + 0.5f) / k, N - 1.01f);
            int iz = (int)gz; float fz = gz - iz;
            for (int x = 0; x < size; x++)
            {
                float gx = Mathf.Min((x + 0.5f) / k, N - 1.01f);
                int ix = (int)gx; float fx = gx - ix;
                int i = iz * N + ix;

                float a = s[i], b = s[i + 1], c = s[i + N], d = s[i + N + 1];
                float height = (a + (b - a) * fx) * (1f - fz) + (c + (d - c) * fx) * fz;
                float dx = (b - a) * (1f - fz) + (d - c) * fz, dz = (c - a) * (1f - fx) + (d - b) * fx;
                float grade = Mathf.Sqrt(dx * dx + dz * dz);

                float wood = Mathf.Clamp01(woods[i] * 1.6f - 0.25f), dirt = bare[i], rock = plan.layers[i].b / 255f;
                Color col = Color.Lerp(Color.Lerp(Paper, Meadow, 0.75f), Forest, wood * 0.85f);
                col = Color.Lerp(col, Earth, dirt * 0.65f);
                col = Color.Lerp(col, Rocky, rock * 0.6f);

                // Işık kuzeybatıdan
                float gx2 = g[i + 1] - g[i], gz2 = g[i + N] - g[i];
                float shade = Mathf.Clamp((gx2 - gz2) * 0.55f, -0.30f, 0.22f);
                col = shade < 0f ? Color.Lerp(col, new Color(0.30f, 0.28f, 0.27f), -shade * 1.25f) : Color.Lerp(col, new Color(1f, 0.98f, 0.90f), shade);

                float lines = Mathf.Max(ContourAt(height, grade, 5f, 0.55f) * 0.38f, ContourAt(height, grade, 25f, 1.0f) * 0.75f);
                col = Color.Lerp(col, Contour, lines);
                px[y * size + x] = col;
            }
        }
    }

    /// <summary>Eşyükselti çizgisi: eğimden bağımsız sabit kalınlık (piksel).</summary>
    static float ContourAt(float height, float grade, float every, float halfWidth)
    {
        if (grade < 0.012f) return 0f;
        float f = height / every;
        float dist = Mathf.Abs(f - Mathf.Round(f)) * every / grade * k;
        return Mathf.Clamp01(halfWidth + 0.5f - dist);
    }

    static float[] Blur(float[] src, int n, int radius)
    {
        var tmp = new float[src.Length];
        var dst = new float[src.Length];
        float inv = 1f / (radius * 2 + 1);
        for (int pass = 0; pass < 2; pass++)
        {
            float[] from = pass == 0 ? src : tmp, to = pass == 0 ? tmp : dst;
            int stepIn = pass == 0 ? 1 : n, stepOut = pass == 0 ? n : 1;
            for (int j = 0; j < n; j++)
            {
                int o = j * stepOut;
                float sum = 0f;
                for (int i = -radius; i <= radius; i++) sum += from[o + Mathf.Clamp(i, 0, n - 1) * stepIn];
                for (int i = 0; i < n; i++)
                {
                    to[o + i * stepIn] = sum * inv;
                    sum += from[o + Mathf.Min(n - 1, i + radius + 1) * stepIn] - from[o + Mathf.Max(0, i - radius) * stepIn];
                }
            }
        }
        return dst;
    }

    // =====================================================================
    static void Blend(int x, int y, Color c, float a)
    {
        if (a <= 0f || x < 0 || y < 0 || x >= size || y >= size) return;
        int i = y * size + x;
        px[i] = Color.Lerp(px[i], c, Mathf.Min(1f, a));
    }

    static void Disc(Vector2 c, float r, Color color, float alpha)
    {
        int x0 = Mathf.FloorToInt(c.x - r - 1f), x1 = Mathf.CeilToInt(c.x + r + 1f), y0 = Mathf.FloorToInt(c.y - r - 1f), y1 = Mathf.CeilToInt(c.y + r + 1f);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y;
                Blend(x, y, color, Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(dx * dx + dy * dy)) * alpha);
            }
    }

    /// <summary>Kalın çizgi (metre). dash > 0: kesik çizgi. Her piksel en yakın noktaya göre bir kez boyanır.</summary>
    static void Line(List<Vector3> pts, float width, Color color, float alpha, float dash = 0f, float gap = 0f)
    {
        float half = Mathf.Max(0.6f, width * 0.5f * k), run = 0f;
        var cover = new Dictionary<int, float>();
        for (int s = 1; s < pts.Count; s++)
        {
            Vector2 a = ToPx(pts[s - 1]), b = ToPx(pts[s]), d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) continue;
            d /= len;
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1f), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1f);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half - 1f), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + half + 1f);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(size - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(size - 1, x1); x++)
                {
                    var p = new Vector2(x + 0.5f - a.x, y + 0.5f - a.y);
                    float t = Mathf.Clamp(p.x * d.x + p.y * d.y, 0f, len);
                    if (dash > 0f && (run + t) / k % (dash + gap) > dash) continue;
                    float ox = p.x - d.x * t, oy = p.y - d.y * t;
                    float c = Mathf.Clamp01(half + 0.5f - Mathf.Sqrt(ox * ox + oy * oy));
                    if (c <= 0f) continue;
                    int i = y * size + x;
                    if (!cover.TryGetValue(i, out float old) || c > old) cover[i] = c;
                }
            run += len;
        }
        foreach (KeyValuePair<int, float> e in cover) px[e.Key] = Color.Lerp(px[e.Key], color, e.Value * alpha);
    }

    /// <summary>Siper çizgisinin dişleri (askerî harita işareti).</summary>
    static void Teeth(List<Vector3> pts)
    {
        float next = 3f, run = 0f;
        for (int s = 1; s < pts.Count; s++)
        {
            Vector3 a = pts[s - 1], d = pts[s] - a;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.01f) continue;
            d /= len;
            while (next <= run + len)
            {
                Vector3 p = a + d * (next - run);
                Line(new List<Vector3> { p, p + new Vector3(-d.z, 0f, d.x) * 3.4f }, 1.2f, Ink, 0.85f);
                next += 5f;
            }
            run += len;
        }
    }

    static void Structure(FrontierProp p, FrontierPlan plan)
    {
        if (!p.visible) return;
        if (p.shape == FrontierProp.Shape.Model)
        {
            if (p.model.Contains("container") || p.model.Contains("Cars/truck")) Quad(p, p.size.x * 0.40f, p.size.x, Steel);
            return;
        }
        if (p.surface == FrontierProp.Surface.Tiles && p.shape != FrontierProp.Shape.Box) { Quad(p, p.size.x, p.size.z, Building); return; }
        if (p.shape != FrontierProp.Shape.Box || !p.collider || p.surface == FrontierProp.Surface.Flat || p.size.y < 0.5f) return;
        float low = p.pos.y - p.size.y * 0.5f - plan.Height(p.pos.x, p.pos.z);
        if (low > 1.5f) return;
        Quad(p, Mathf.Max(1.3f, p.size.x), Mathf.Max(1.3f, p.size.z), p.surface == FrontierProp.Surface.Wood ? new Color(0.33f, 0.24f, 0.16f) : Ink);
    }

    static void Quad(FrontierProp p, float w, float d, Color color)
    {
        Vector2 c = ToPx(p.pos);
        float yaw = p.euler.y * Mathf.Deg2Rad, sin = Mathf.Sin(yaw), cos = Mathf.Cos(yaw);
        float hw = w * 0.5f * k, hd = d * 0.5f * k, reach = Mathf.Sqrt(hw * hw + hd * hd) + 1f;
        for (int y = Mathf.FloorToInt(c.y - reach); y <= Mathf.CeilToInt(c.y + reach); y++)
            for (int x = Mathf.FloorToInt(c.x - reach); x <= Mathf.CeilToInt(c.x + reach); x++)
            {
                float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y;
                float u = Mathf.Abs(dx * cos - dy * sin), v = Mathf.Abs(dx * sin + dy * cos);
                Blend(x, y, color, Mathf.Clamp01(hw + 0.5f - u) * Mathf.Clamp01(hd + 0.5f - v));
            }
    }

    /// <summary>Kâğıdın kenarı: oynanamayan sınır taralı görünür.</summary>
    static void Border()
    {
        float edge = 8f * k;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                if (d > edge) continue;
                bool stripe = (x + y) % 9 < 3;
                Blend(x, y, Ink, stripe ? 0.45f : 0.12f);
            }
    }
}
