using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Oyuncunun çevresinde sık, rüzgârda sallanan çimen. Haritanın tamamı için milyonlarca ot tutmak yerine
/// 8 m'lik kareler oyuncu yürüdükçe üretilir, arkada kalanlar yeniden kullanılır. Aynı kare hep aynı çimeni üretir.
/// Boyu diz altındadır: yüzüstü nişan almayı ve düşmanı görmeyi engellemez.
/// </summary>
public class FrontierGrass : MonoBehaviour
{
    const float Cell = 8f, Radius = 46f;
    const int Tufts = 130, PerFrame = 2, Blade = 5;

    class Tile { public Vector2Int key; public Mesh mesh; public GameObject go; }

    FrontierPlan plan;
    Material material;
    Camera view;
    readonly Dictionary<Vector2Int, Tile> live = new Dictionary<Vector2Int, Tile>();
    readonly Stack<Tile> free = new Stack<Tile>();
    readonly List<Vector2Int> wanted = new List<Vector2Int>(), drop = new List<Vector2Int>();
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    readonly List<Color> c = new List<Color>();
    readonly List<Vector2> up = new List<Vector2>();
    readonly List<int> t = new List<int>();
    uint state;

    public static void Create(FrontierPlan plan, Transform parent, Camera view)
    {
        Material m = FrontierLook.Grass(Radius);
        if (!m || !view || plan == null || plan.tints == null) return;
        var g = new GameObject("FrontierGrass").AddComponent<FrontierGrass>();
        g.transform.SetParent(parent, false);
        g.plan = plan;
        g.material = m;
        g.view = view;
        g.Refresh(int.MaxValue);        // ilk görüntü hazır gelsin
    }

    void LateUpdate() => Refresh(PerFrame);

    void Refresh(int budget)
    {
        if (!view) return;
        Vector3 p = view.transform.position;
        int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell), r = Mathf.CeilToInt(Radius / Cell);

        drop.Clear();
        foreach (var kv in live)
            if (Distance(kv.Key, p) > Radius + Cell) drop.Add(kv.Key);
        foreach (Vector2Int k in drop)
        {
            Tile old = live[k];
            live.Remove(k);
            old.go.SetActive(false);
            free.Push(old);
        }

        wanted.Clear();
        for (int z = cz - r; z <= cz + r; z++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                var k = new Vector2Int(x, z);
                if (!live.ContainsKey(k) && Distance(k, p) < Radius) wanted.Add(k);
            }
        if (wanted.Count == 0) return;
        if (wanted.Count > budget) wanted.Sort((a, b) => Distance(a, p).CompareTo(Distance(b, p)));
        for (int i = 0; i < wanted.Count && i < budget; i++) Fill(wanted[i]);
    }

    /// <summary>Kareye en yakın uzaklık.</summary>
    static float Distance(Vector2Int k, Vector3 p)
    {
        float dx = Mathf.Max(0f, Mathf.Abs((k.x + 0.5f) * Cell - p.x) - Cell * 0.5f), dz = Mathf.Max(0f, Mathf.Abs((k.y + 0.5f) * Cell - p.z) - Cell * 0.5f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    float Rnd()
    {
        state ^= state << 13; state ^= state >> 17; state ^= state << 5;
        return (state & 0xFFFFFF) / 16777216f;
    }

    void Fill(Vector2Int k)
    {
        Tile tile;
        if (free.Count > 0) { tile = free.Pop(); tile.go.SetActive(true); }
        else
        {
            tile = new Tile { mesh = new Mesh { name = "Grass" }, go = new GameObject("Grass") };
            tile.mesh.MarkDynamic();
            tile.go.transform.SetParent(transform, false);
            tile.go.AddComponent<MeshFilter>().sharedMesh = tile.mesh;
            var mr = tile.go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        tile.key = k;
        live[k] = tile;

        v.Clear(); n.Clear(); c.Clear(); up.Clear(); t.Clear();
        state = (uint)(k.x * 73856093 ^ k.y * 19349663) | 1u;
        for (int i = 0; i < 4; i++) Rnd();
        const int N = FrontierPlan.Size + 1;
        for (int i = 0; i < Tufts; i++)
        {
            float x = (k.x + Rnd()) * Cell, z = (k.y + Rnd()) * Cell, luck = Rnd(), size = Rnd(), heat = Rnd();
            int ix = Mathf.RoundToInt(x - FrontierPlan.MinX), iz = Mathf.RoundToInt(z);
            if (ix < 1 || iz < 1 || ix >= N - 1 || iz >= N - 1) continue;
            Color32 w = plan.layers[iz * N + ix];
            // Yolda, çamurda, kayada bitmez; ağaç altında seyrek
            float room = 1f - Mathf.Max(w.r, Mathf.Max(w.g, w.b)) / 255f * 1.7f - w.a / 255f * 0.75f;
            if (luck > room) continue;
            Color tone = ((Color)plan.tints[iz * N + ix]).linear;
            if (heat > 0.86f) tone = Color.Lerp(tone, new Color(0.60f, 0.51f, 0.31f).linear, 0.6f);     // kuru öbekler
            Tuft(plan.Ground(x, z), (0.16f + 0.20f * size * size) * Mathf.Lerp(0.7f, 1f, room), tone);
        }
        Mesh m = tile.mesh;
        m.Clear();
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetColors(c);
        m.SetUVs(0, up);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
    }

    void Tuft(Vector3 root, float height, Color tone)
    {
        int blades = 5 + (int)(Rnd() * 4f);
        for (int b = 0; b < blades; b++)
        {
            float a = Rnd() * 6.2832f, off = Rnd() * 0.13f, h = height * (0.65f + 0.5f * Rnd()), lean = h * (0.15f + 0.55f * Rnd()), half = 0.011f + 0.008f * Rnd();
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector3 o = root + new Vector3(ca * off, -0.02f, sa * off), d = new Vector3(ca, 0f, sa), s = new Vector3(-sa, 0f, ca) * half;
            Vector3 mid = o + d * (lean * 0.35f) + Vector3.up * (h * 0.55f), tip = o + d * lean + Vector3.up * h;
            int i = v.Count;
            v.Add(o - s); v.Add(o + s); v.Add(mid - s * 0.8f); v.Add(mid + s * 0.8f); v.Add(tip);
            Vector3 normal = (Vector3.up + d * 0.25f).normalized;
            float bright = 0.9f + 0.35f * Rnd();
            for (int j = 0; j < Blade; j++)
            {
                n.Add(normal);
                float at = j < 2 ? 0f : j < 4 ? 0.55f : 1f, shade = Mathf.Lerp(0.80f, 1.60f, at) * bright;
                c.Add(new Color(tone.r * shade, tone.g * shade, tone.b * shade, at));
                up.Add(new Vector2(at * h + 0.04f, 0f));
            }
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
            t.Add(i + 1); t.Add(i + 2); t.Add(i + 3);
            t.Add(i + 2); t.Add(i + 4); t.Add(i + 3);
        }
    }

    void OnDestroy()
    {
        foreach (Tile x in live.Values) Destroy(x.mesh);
        foreach (Tile x in free) Destroy(x.mesh);
        if (material) Destroy(material);
    }
}
