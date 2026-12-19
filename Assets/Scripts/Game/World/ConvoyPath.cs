using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kontrol noktalarından geçen yumuşak yol (Catmull-Rom). Konvoy araçları bu yol boyunca
/// "kat edilen mesafe" ile ilerler; yol çizimi de aynı örneklemeyi kullanır.
/// </summary>
public class ConvoyPath
{
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<float> cumulative = new List<float>();

    public float Length { get; private set; }
    public IReadOnlyList<Vector3> Points => points;

    public ConvoyPath(IList<Vector3> control, float step = 1f)
    {
        int n = control.Count;
        if (n == 0) return;
        if (n == 1) { points.Add(control[0]); cumulative.Add(0f); return; }

        for (int i = 0; i < n - 1; i++)
        {
            Vector3 p0 = control[Mathf.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1], p3 = control[Mathf.Min(i + 2, n - 1)];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / Mathf.Max(0.1f, step)));
            for (int s = 0; s < steps; s++) points.Add(CatmullRom(p0, p1, p2, p3, s / (float)steps));
        }
        points.Add(control[n - 1]);

        cumulative.Add(0f);
        for (int i = 1; i < points.Count; i++) cumulative.Add(cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]));
        Length = cumulative[cumulative.Count - 1];
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    /// <summary>Yolun başından 'distance' metre ilerideki nokta.</summary>
    public Vector3 PointAt(float distance)
    {
        if (points.Count == 0) return Vector3.zero;
        if (distance <= 0f) return points[0];
        if (distance >= Length) return points[points.Count - 1];
        int lo = 0, hi = cumulative.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (cumulative[mid] <= distance) lo = mid; else hi = mid;
        }
        float seg = cumulative[hi] - cumulative[lo];
        float t = seg > 0.0001f ? (distance - cumulative[lo]) / seg : 0f;
        return Vector3.Lerp(points[lo], points[hi], t);
    }

    /// <summary>Yolun o noktadaki (yatay) yönü.</summary>
    public Vector3 DirectionAt(float distance)
    {
        Vector3 d = PointAt(distance + 2f) - PointAt(distance - 2f);
        d.y = 0f;
        return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
    }

    /// <summary>Verilen noktaya en yakın yol noktasının mesafesi (yol başından).</summary>
    public float ClosestDistance(Vector3 p)
    {
        float best = float.MaxValue, at = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            float d = (points[i] - p).sqrMagnitude;
            if (d < best) { best = d; at = cumulative[i]; }
        }
        return at;
    }

    /// <summary>Noktanın yola yatay uzaklığı (metre).</summary>
    public float DistanceToPath(Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 1; i < points.Count; i++)
        {
            Vector3 a = points[i - 1], b = points[i];
            a.y = b.y = p.y;
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
        }
        return Mathf.Sqrt(best);
    }
}
