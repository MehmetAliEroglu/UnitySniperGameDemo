using System;
using UnityEngine;

/// <summary>Harita simgeleri: hepsi kodla çizilir, dosya gerekmez.</summary>
public static class MapIcons
{
    static Sprite disc, ring, arrow, cone, jet, nest, flag, diamond, crate, cross, bolt;

    public static Sprite Disc => disc ? disc : disc = Make(256, (x, y) => x * x + y * y < 0.98f ? 1f : 0f);
    public static Sprite Ring => ring ? ring : ring = Make(256, (x, y) => { float r = x * x + y * y; return r < 0.98f && r > 0.90f ? 1f : 0f; });
    /// <summary>Bakış yönü: uca doğru solan dilim.</summary>
    public static Sprite Cone => cone ? cone : cone = Make(128, (x, y) =>
    {
        float r = Mathf.Sqrt(x * x + y * y);
        return y > 0f && r < 0.98f && Mathf.Abs(x) < y * 0.62f ? (1f - r) * 0.9f : 0f;
    });
    public static Sprite Arrow => arrow ? arrow : arrow = Shape(64, 0f, 0.92f, 0.68f, -0.78f, 0f, -0.38f, -0.68f, -0.78f);
    public static Sprite Diamond => diamond ? diamond : diamond = Shape(48, 0f, 0.95f, 0.8f, 0f, 0f, -0.95f, -0.8f, 0f);
    /// <summary>Atış yeri: tepe üstünde nişangâh.</summary>
    public static Sprite Nest => nest ? nest : nest = Shape(48, 0f, 0.85f, 0.92f, -0.72f, 0.42f, -0.72f, 0f, 0.05f, -0.42f, -0.72f, -0.92f, -0.72f);
    /// <summary>Can simgesi (artı) ve koşu gücü simgesi (şimşek).</summary>
    /// <summary>Hedef: halka ve ortasında nokta.</summary>
    public static Sprite Target => target ? target : target = Make(64, (x, y) => { float r = x * x + y * y; return r < 0.94f && r > 0.5f || r < 0.09f ? 1f : 0f; });
    static Sprite target;
    public static Sprite Cross => cross ? cross : cross = Make(48, (x, y) =>
        Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 0.9f && Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)) < 0.32f ? 1f : 0f);
    public static Sprite Bolt => bolt ? bolt : bolt = Shape(48, 0.25f, 0.95f, -0.62f, -0.12f, -0.08f, -0.12f, -0.25f, -0.95f, 0.62f, 0.18f, 0.08f, 0.18f);
    public static Sprite Crate => crate ? crate : crate = Make(48, (x, y) =>
        Mathf.Abs(x) < 0.85f && Mathf.Abs(y) < 0.6f && !(Mathf.Abs(y) < 0.1f) && !(Mathf.Abs(x) < 0.09f) ? 1f : 0f);
    public static Sprite Flag => flag ? flag : flag = Shape(64, -0.55f, -0.95f, -0.38f, -0.95f, -0.38f, -0.02f, 0.75f, 0.42f, -0.38f, 0.92f, -0.55f, 0.92f);
    public static Sprite Jet => jet ? jet : jet = Shape(64,
        0f, 0.98f, 0.12f, 0.45f, 0.16f, 0.15f, 0.88f, -0.38f, 0.88f, -0.56f, 0.18f, -0.42f, 0.16f, -0.62f, 0.46f, -0.86f, 0.46f, -0.97f,
        0f, -0.84f, -0.46f, -0.97f, -0.46f, -0.86f, -0.16f, -0.62f, -0.18f, -0.42f, -0.88f, -0.56f, -0.88f, -0.38f, -0.16f, 0.15f, -0.12f, 0.45f);

    static Sprite Shape(int size, params float[] p)
    {
        return Make(size, (x, y) =>
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                if (p[i + 1] > y != p[j + 1] > y && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) inside = !inside;
            return inside ? 1f : 0f;
        });
    }

    /// <summary>shape: -1..1 karede (y yukarı) örtme miktarı; kenarlar 3x3 örnekle yumuşatılır.</summary>
    static Sprite Make(int size, Func<float, float, float> shape)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sum = 0f;
                for (int k = 0; k < 9; k++)
                    sum += shape((x + (k % 3 + 0.5f) / 3f) / size * 2f - 1f, (y + (k / 3 + 0.5f) / 3f) / size * 2f - 1f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(sum / 9f * 255f));
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "MapIcon", wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
