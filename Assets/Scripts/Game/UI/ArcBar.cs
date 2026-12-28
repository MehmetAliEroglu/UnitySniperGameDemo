using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Yarım ay biçiminde gösterge (can, güç, nefes, odak). Dolu kısım alttan başlar: azaldıkça yukarıdan aşağı iner.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class ArcBar : MaskableGraphic
{
    float radius, thickness, halfSpan;
    bool left;
    /// <summary>Ani düşüşte kaybedilen kısım bir an açık renkte kalsın (can).</summary>
    public bool showLoss;
    int segments;
    float value = 1f, trail = 1f, hold;

    /// <param name="halfSpan">Yatay eksenin üstünde ve altında kapladığı açı (derece)</param>
    /// <param name="segments">İnce çizgilerle kaç bölüme ayrılsın</param>
    public static ArcBar Create(Transform parent, string name, bool left, float radius, float thickness, float halfSpan, Color color, int segments = 4)
    {
        RectTransform rt = UIKit.Rect(name, parent);
        rt.sizeDelta = Vector2.one * (radius + thickness) * 2f;
        var bar = rt.gameObject.AddComponent<ArcBar>();
        bar.raycastTarget = false;
        bar.left = left;
        bar.radius = radius;
        bar.thickness = thickness;
        bar.halfSpan = halfSpan;
        bar.segments = segments;
        bar.color = color;
        return bar;
    }

    /// <summary>Yayın merkezine göre konum. t: 0 alt uç, 1 üst uç.</summary>
    public Vector2 PointAt(float t, float r)
    {
        float a = Mathf.LerpUnclamped(-halfSpan, halfSpan, t) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a) * (left ? -r : r), Mathf.Sin(a) * r);
    }

    public void Set(float target, Color fill, float dt)
    {
        target = Mathf.Clamp01(target);
        float oldValue = value, oldTrail = trail;
        if (target < value - 0.03f) hold = 0.45f;
        value = target;
        hold -= dt;
        if (trail < value || !showLoss) trail = value;
        else if (hold <= 0f) trail = Mathf.MoveTowards(trail, value, dt * 0.8f);
        if (!Mathf.Approximately(oldValue, value) || !Mathf.Approximately(oldTrail, trail)) SetVerticesDirty();
        if (color != fill) color = fill;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (radius <= 0f) return;
        float a = color.a, pad = 1.6f / (radius * halfSpan * Mathf.Deg2Rad);
        Band(vh, -pad, 1f + pad, thickness * 0.5f + 2f, new Color(0.02f, 0.02f, 0.02f, 0.62f * a));
        Band(vh, 0f, 1f, thickness * 0.5f, new Color(1f, 1f, 1f, 0.10f * a));
        if (trail > value + 0.002f) Band(vh, value, trail, thickness * 0.5f, new Color(1f, 0.93f, 0.82f, 0.75f * a));
        if (value > 0.002f) Band(vh, 0f, value, thickness * 0.5f, color);
        for (int i = 1; i < segments; i++)
            Band(vh, (float)i / segments - pad * 0.5f, (float)i / segments + pad * 0.5f, thickness * 0.5f + 0.5f, new Color(0.02f, 0.02f, 0.02f, 0.8f * a));
    }

    /// <summary>from-to arası şerit; iki kenarı bir piksellik geçişle yumuşar.</summary>
    void Band(VertexHelper vh, float from, float to, float half, Color c)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) * halfSpan)), start = vh.currentVertCount;
        Color32 solid = c, clear = new Color(c.r, c.g, c.b, 0f);
        for (int i = 0; i <= steps; i++)
        {
            float t = Mathf.Lerp(from, to, (float)i / steps);
            vh.AddVert(PointAt(t, radius - half - 0.6f), clear, Vector4.zero);
            vh.AddVert(PointAt(t, radius - half + 0.6f), solid, Vector4.zero);
            vh.AddVert(PointAt(t, radius + half - 0.6f), solid, Vector4.zero);
            vh.AddVert(PointAt(t, radius + half + 0.6f), clear, Vector4.zero);
            if (i == 0) continue;
            for (int k = 0; k < 3; k++)
            {
                int v = start + (i - 1) * 4 + k;
                vh.AddTriangle(v, v + 1, v + 5);
                vh.AddTriangle(v, v + 5, v + 4);
            }
        }
    }
}
