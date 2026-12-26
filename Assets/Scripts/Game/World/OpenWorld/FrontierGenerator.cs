using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seed'den yaklaşık 1 km × 1 km savaş görmüş bir arazi üretir. Aynı seed her zaman aynı haritayı verir.
/// Sıra: tepeler → yerlerin seçimi → düzleştirme → yol ve patikalar → siper/krater → binalar →
/// keskin nişancı yuvaları (görüşü ölçülerek seçilir) → askerlerin rotaları → orman ve süsler.
/// Binaların içi ve yuvalar FrontierGenerator.Places.cs dosyasındadır.
/// </summary>
public partial class FrontierGenerator
{
    const int N = FrontierPlan.Size + 1;
    const float MinX = FrontierPlan.MinX, MaxX = -FrontierPlan.MinX, MaxZ = FrontierPlan.Size;

    readonly FrontierPlan plan = new FrontierPlan();
    readonly System.Random rng;
    readonly int noiseSeed;
    float[] h;
    float[] roadDist;     // yola/patikaya uzaklık (yakın çevrede), yoksa 99
    float[] scar;         // 0-1: savaş izi (yanık/çamur)

    public static FrontierPlan Generate(int seed) => new FrontierGenerator(seed).Run();

    FrontierGenerator(int seed)
    {
        plan.seed = seed;
        rng = new System.Random(seed);
        noiseSeed = seed * 7919 + 17;
    }

    FrontierPlan Run()
    {
        BaseTerrain();
        ChooseRoad();
        ChoosePlaces();
        FlattenPlaces();
        CarveRoads();
        CarveWar();
        ChooseNests();
        FinishHeights();
        BuildPlaces();
        BuildNests();
        RoadWrecks();
        StartAndExit();
        PlaceSoldiers();
        Vegetation();
        PaintGround();
        return plan;
    }

    // =====================================================================
    #region Yardımcılar
    float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    int RangeInt(int a, int bExclusive) => rng.Next(a, bExclusive);
    bool Chance(float p) => rng.NextDouble() < p;
    T Pick<T>(IList<T> list) => list[rng.Next(list.Count)];
    void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T t = list[i]; list[i] = list[j]; list[j] = t;
        }
    }
    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
    static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
    /// <summary>Yerel (sağ, yukarı, ileri) ofseti yaw kadar döndürür.</summary>
    static Vector3 Rot(float yaw, float x, float y, float z)
    {
        float r = yaw * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
        return new Vector3(x * c + z * s, y, -x * s + z * c);
    }

    float Hash(int x, int z, int salt)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + z * 668265263 + (noiseSeed + salt) * 144269);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>0-1 yumuşak gürültü. Mathf.PerlinNoise yerine: her platformda aynı harita çıksın diye.</summary>
    float Noise(float x, float z, float wave, int salt)
    {
        x /= wave; z /= wave;
        int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
        float fx = x - ix, fz = z - iz;
        fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        fz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
        float a = Hash(ix, iz, salt), b = Hash(ix + 1, iz, salt), c = Hash(ix, iz + 1, salt), d = Hash(ix + 1, iz + 1, salt);
        return (a + (b - a) * fx) * (1f - fz) + (c + (d - c) * fx) * fz;
    }

    static int Cell(float x, float z)
    {
        int ix = Mathf.Clamp(Mathf.RoundToInt(x - MinX), 0, N - 1), iz = Mathf.Clamp(Mathf.RoundToInt(z), 0, N - 1);
        return iz * N + ix;
    }

    void MarkFine(float x, float z, float r)
    {
        for (float dx = -r; dx <= r; dx += Mathf.Max(1f, r))
            for (float dz = -r; dz <= r; dz += Mathf.Max(1f, r))
            {
                int cx = Mathf.Clamp((int)((x + dx - MinX) / FrontierPlan.ChunkSize), 0, FrontierPlan.Chunks - 1);
                int cz = Mathf.Clamp((int)((z + dz) / FrontierPlan.ChunkSize), 0, FrontierPlan.Chunks - 1);
                plan.fine[cz * FrontierPlan.Chunks + cx] = true;
            }
    }

    delegate void CellAction(int index, float x, float z, float dist);

    void ForDisc(float cx, float cz, float r, CellAction action)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - MinX)), x1 = Mathf.Min(N - 1, Mathf.CeilToInt(cx + r - MinX));
        int z0 = Mathf.Max(0, Mathf.FloorToInt(cz - r)), z1 = Mathf.Min(N - 1, Mathf.CeilToInt(cz + r));
        for (int iz = z0; iz <= z1; iz++)
            for (int ix = x0; ix <= x1; ix++)
            {
                float x = ix + MinX, z = iz;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
                if (d <= r) action(iz * N + ix, x, z, d);
            }
    }
    #endregion

    // =====================================================================
    #region Arazi
    void BaseTerrain()
    {
        h = plan.heights = new float[N * N];
        roadDist = new float[N * N];
        scar = new float[N * N];
        for (int iz = 0; iz < N; iz++)
            for (int ix = 0; ix < N; ix++)
            {
                float x = ix + MinX, z = iz;
                float big = Noise(x, z, 250f, 1);
                float y = big * big * 58f + Noise(x, z, 105f, 2) * 15f + Noise(x, z, 38f, 3) * 2.6f + Noise(x, z, 13f, 4) * 0.5f;
                // Haritanın kenarları dik tepelerle kapanır (doğal sınır)
                float edge = Mathf.Min(Mathf.Min(x - MinX, MaxX - x), Mathf.Min(z, MaxZ - z));
                float rise = Mathf.Clamp01(1f - edge / 75f);
                y += rise * rise * 42f;
                int i = iz * N + ix;
                h[i] = y;
                roadDist[i] = 99f;
            }
    }

    void ChooseRoad()
    {
        // Güneyden kuzeye kıvrılan ana yol
        const int count = 8;
        var ctrl = new Vector3[count + 3];
        float phase = Range(0f, 6.28f), amp = Range(110f, 170f);
        for (int i = 0; i < ctrl.Length; i++)
        {
            float t = (i - 1) / (float)count;
            float x = Mathf.Sin(t * Mathf.PI * 2f * 1.15f + phase) * amp + Range(-45f, 45f);
            ctrl[i] = V(x, 0f, t * MaxZ);
        }
        for (int s = 1; s < ctrl.Length - 2; s++)
            for (int k = 0; k < 40; k++)
                plan.road.Add(Catmull(ctrl[s - 1], ctrl[s], ctrl[s + 1], ctrl[s + 2], k / 40f));
        plan.road.Add(ctrl[count + 1]);
    }

    static Vector3 Catmull(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
    }

    int RoadIndex(float t) => Mathf.Clamp(Mathf.RoundToInt(t * (plan.road.Count - 1)), 0, plan.road.Count - 1);

    float RoadYaw(int i)
    {
        Vector3 a = plan.road[Mathf.Max(0, i - 2)], b = plan.road[Mathf.Min(plan.road.Count - 1, i + 2)];
        return YawTo(a, b);
    }

    float DistToRoad(Vector3 p)
    {
        float best = 9999f;
        foreach (Vector3 r in plan.road) best = Mathf.Min(best, Flat(r, p));
        return best;
    }
    #endregion

    // =====================================================================
    #region Yerler
    static readonly string[] VillageNames = { "Taşlıca", "Karaören", "Çamlıbel", "Akpınar", "Kızılağaç", "Söğütlü" };

    void ChoosePlaces()
    {
        // Yol üstündeki yerler: sırası her seed'de değişir
        var onRoad = new List<FrontierPlace.Kind> { FrontierPlace.Kind.Checkpoint, FrontierPlace.Kind.Frontline, FrontierPlace.Kind.Village, FrontierPlace.Kind.Depot };
        Shuffle(onRoad);
        float[] slots = { 0.25f, 0.43f, 0.62f, 0.81f };
        for (int i = 0; i < onRoad.Count; i++)
        {
            int ri = RoadIndex(slots[i] + Range(-0.015f, 0.015f));
            AddPlace(onRoad[i], plan.road[ri], RoadYaw(ri), true);
        }

        // Yoldan uzak yerler: yola 95-240 m, birbirinden ayrık. Telsiz karakolu en yüksek noktayı seçer.
        foreach (var kind in new[] { FrontierPlace.Kind.Relay, FrontierPlace.Kind.Camp, FrontierPlace.Kind.Farm })
        {
            Vector3 best = Vector3.zero;
            float bestScore = -9999f;
            for (int attempt = 0; attempt < 500; attempt++)
            {
                Vector3 p = V(Range(MinX + 100f, MaxX - 100f), 0f, Range(190f, MaxZ - 150f));
                float road = DistToRoad(p);
                if (road < 95f || road > 250f) continue;
                float near = 9999f;
                foreach (FrontierPlace o in plan.places) near = Mathf.Min(near, Flat(o.center, p) - o.radius);
                if (near < 75f) continue;
                float slope = 0f;
                for (int a = 0; a < 8; a++)
                {
                    Vector3 q = p + Rot(a * 45f, 0f, 0f, 24f);
                    slope = Mathf.Max(slope, Mathf.Abs(plan.Height(q.x, q.z) - plan.Height(p.x, p.z)));
                }
                float score = Mathf.Min(near, 200f) * 0.05f - slope * 1.6f + Range(0f, 5f);
                if (kind == FrontierPlace.Kind.Relay) score += plan.Height(p.x, p.z) * 0.8f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            if (bestScore <= -9999f) continue;
            AddPlace(kind, best, Range(0f, 360f), false);
        }
    }

    void AddPlace(FrontierPlace.Kind kind, Vector3 center, float yaw, bool onRoad)
    {
        var p = new FrontierPlace { kind = kind, center = center, yaw = yaw, onRoad = onRoad };
        switch (kind)
        {
            case FrontierPlace.Kind.Village: p.radius = 62f; p.name = Pick(VillageNames) + " Köyü"; break;
            case FrontierPlace.Kind.Frontline: p.radius = 55f; p.name = "Eski Cephe Hattı"; break;
            case FrontierPlace.Kind.Checkpoint: p.radius = 24f; p.name = "Kontrol Noktası"; break;
            case FrontierPlace.Kind.Depot: p.radius = 34f; p.name = "İkmal Deposu"; break;
            case FrontierPlace.Kind.Camp: p.radius = 26f; p.name = "Orman Kampı"; break;
            case FrontierPlace.Kind.Relay: p.radius = 24f; p.name = "Telsiz Karakolu"; break;
            default: p.radius = 32f; p.name = "Terk Edilmiş Çiftlik"; break;
        }
        plan.places.Add(p);
    }

    /// <summary>Yolun yükseklik profili: yumuşatılmış arazi.</summary>
    float[] Profile(List<Vector3> line, int window)
    {
        var raw = new float[line.Count];
        for (int i = 0; i < raw.Length; i++) raw[i] = plan.Height(line[i].x, line[i].z);
        // Haritanın kenarındaki dik tepelerden yol tırmanmaz, geçit gibi yarıp geçer
        int first = 0, last = raw.Length - 1;
        while (first < last && EdgeDist(line[first]) < 85f) first++;
        while (last > first && EdgeDist(line[last]) < 85f) last--;
        for (int i = 0; i < raw.Length; i++) raw[i] = raw[Mathf.Clamp(i, first, last)];
        var res = raw;
        for (int pass = 0; pass < 2; pass++)
        {
            var src = res;
            res = new float[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                float sum = 0f; int n = 0;
                for (int k = -window; k <= window; k++)
                {
                    sum += src[Mathf.Clamp(i + k, 0, raw.Length - 1)];
                    n++;
                }
                res[i] = sum / n;
            }
        }
        return res;
    }

    static float EdgeDist(Vector3 p) => Mathf.Min(Mathf.Min(p.x - MinX, MaxX - p.x), Mathf.Min(p.z, MaxZ - p.z));

    void FlattenPlaces()
    {
        float[] profile = Profile(plan.road, 16);
        foreach (FrontierPlace p in plan.places)
        {
            float y;
            if (p.onRoad)
            {
                int best = 0;
                for (int i = 0; i < plan.road.Count; i++)
                    if (Flat(plan.road[i], p.center) < Flat(plan.road[best], p.center)) best = i;
                y = profile[best];
            }
            else
            {
                float sum = 0f; int n = 0;
                ForDisc(p.center.x, p.center.z, p.radius, (i, x, z, d) => { sum += h[i]; n++; });
                y = sum / Mathf.Max(1, n);
                if (p.kind == FrontierPlace.Kind.Relay) y = Mathf.Lerp(y, plan.Height(p.center.x, p.center.z), 0.6f);
            }
            p.center = V(p.center.x, y, p.center.z);
            // Cephe hattı tam düz olmasın: engebenin bir kısmı kalır
            float keep = p.kind == FrontierPlace.Kind.Frontline ? 0.35f : 0f;
            float outer = p.radius + (p.kind == FrontierPlace.Kind.Relay ? 26f : p.onRoad ? 72f : 45f);
            ForDisc(p.center.x, p.center.z, outer, (i, x, z, d) =>
            {
                float t = 1f - Smooth((d - p.radius) / (outer - p.radius));
                h[i] = Mathf.Lerp(h[i], y, t * (1f - keep));
            });
        }
    }

    void CarveRoads()
    {
        CarveLine(plan.road, 9, 3.2f, 26f, 0f);
        foreach (FrontierPlace p in plan.places)
        {
            if (p.onRoad) continue;
            Vector3 target = plan.road[0];
            foreach (Vector3 r in plan.road)
                if (Flat(r, p.center) < Flat(target, p.center)) target = r;
            // Hafif kıvrılan patika
            var line = new List<Vector3>();
            float len = Flat(target, p.center);
            Vector3 dir = (target - p.center) / Mathf.Max(1f, len);
            Vector3 side = V(dir.z, 0f, -dir.x);
            float bend = Range(-1f, 1f) * len * 0.16f, wig = Range(-1f, 1f) * len * 0.06f;
            int n = Mathf.CeilToInt(len / 4f);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 q = Vector3.Lerp(p.center, target, t) + side * (Mathf.Sin(t * Mathf.PI) * bend + Mathf.Sin(t * Mathf.PI * 2f) * wig);
                line.Add(V(q.x, 0f, q.z));
            }
            CarveLine(line, 4, 1.4f, 11f, 1.8f);
            plan.paths.Add(line);
        }
        for (int i = 0; i < plan.road.Count; i++) plan.road[i] = plan.Ground(plan.road[i].x, plan.road[i].z);
        foreach (var line in plan.paths)
            for (int i = 0; i < line.Count; i++) line[i] = plan.Ground(line[i].x, line[i].z);
    }

    /// <summary>Çizgi boyunca araziyi düzleyip yol yatağı açar. penalty: boyamada patika yoldan dar görünsün diye.</summary>
    void CarveLine(List<Vector3> line, int window, float half, float outer, float penalty)
    {
        float[] y = Profile(line, window);
        var bestD = new Dictionary<int, float>();
        var bestY = new Dictionary<int, float>();
        for (int s = 0; s < line.Count - 1; s++)
        {
            Vector3 a = line[s], b = line[s + 1];
            int sub = Mathf.Max(1, Mathf.CeilToInt(Flat(a, b)));
            for (int k = 0; k < sub; k++)
            {
                float t = k / (float)sub;
                Vector3 p = Vector3.Lerp(a, b, t);
                float py = Mathf.Lerp(y[s], y[s + 1], t);
                ForDisc(p.x, p.z, outer, (i, cx, cz, d) =>
                {
                    if (bestD.TryGetValue(i, out float old) && old <= d) return;
                    bestD[i] = d;
                    bestY[i] = py;
                });
            }
        }
        foreach (var kv in bestD)
        {
            float t = 1f - Smooth((kv.Value - half) / (outer - half));
            h[kv.Key] = Mathf.Lerp(h[kv.Key], bestY[kv.Key], t);
            roadDist[kv.Key] = Mathf.Min(roadDist[kv.Key], kv.Value + penalty);
        }
    }
    #endregion

    // =====================================================================
    #region Savaş izleri (siper, krater)
    void CarveWar()
    {
        foreach (FrontierPlace p in plan.places)
        {
            if (p.kind != FrontierPlace.Kind.Frontline) continue;
            // Karşılıklı iki siper hattı, yolda kesilir
            foreach (float dz in new[] { -34f, 34f })
                foreach (float sx in new[] { -1f, 1f })
                {
                    var line = new List<Vector3>();
                    float jag = Range(0f, 6f);
                    for (int i = 0; i <= 13; i++)
                    {
                        float x = sx * (10f + i * 9f);
                        float z = dz + (i % 2 == 0 ? 3.2f : -3.2f) + Mathf.Sin(i * 0.7f + jag) * 5f;
                        Vector3 q = p.center + Rot(p.yaw, x, 0f, z);
                        if (q.x < MinX + 45f || q.x > MaxX - 45f || OtherPlaceNear(q, p, 6f)) break;
                        line.Add(V(q.x, 0f, q.z));
                    }
                    if (line.Count < 4) continue;
                    CarveTrench(line);
                    plan.trenches.Add(line);
                }
            // Arada kalan toprak: krater tarlası
            for (int i = 0; i < 46; i++)
            {
                Vector3 q = p.center + Rot(p.yaw, Range(-120f, 120f), 0f, Range(-26f, 26f));
                Crater(q, Range(1.8f, 5f), 8f);
            }
            ForDisc(p.center.x, p.center.z, 120f, (i, x, z, d) => scar[i] = Mathf.Max(scar[i], Smooth(1.25f - d / 95f)));
        }
        // Haritanın her yerinde seyrek kraterler
        for (int i = 0; i < 70; i++)
            Crater(V(Range(MinX + 60f, MaxX - 60f), 0f, Range(50f, MaxZ - 50f)), Range(1.6f, 4.2f), 9f);
    }

    bool OtherPlaceNear(Vector3 q, FrontierPlace self, float margin)
    {
        foreach (FrontierPlace o in plan.places)
            if (o != self && Flat(o.center, q) < o.radius + margin) return true;
        return false;
    }

    void CarveTrench(List<Vector3> line)
    {
        var best = new Dictionary<int, float>();
        for (int s = 0; s < line.Count - 1; s++)
        {
            int sub = Mathf.CeilToInt(Flat(line[s], line[s + 1]) * 2f);
            for (int k = 0; k <= sub; k++)
            {
                Vector3 p = Vector3.Lerp(line[s], line[s + 1], k / (float)sub);
                MarkFine(p.x, p.z, 4f);
                ForDisc(p.x, p.z, 4.6f, (i, x, z, d) =>
                {
                    if (!best.TryGetValue(i, out float old) || d < old) best[i] = d;
                });
            }
        }
        foreach (var kv in best)
        {
            float d = kv.Value;
            if (roadDist[kv.Key] < 7f) continue;
            // Taban 0,8 m yarı genişlik, kenarlar tırmanılabilir eğimde, dışta alçak toprak set
            float cut = -1.45f * (1f - Mathf.Clamp01((d - 0.8f) / 1.7f));
            float berm = 0.4f * Mathf.Clamp01(1f - Mathf.Abs(d - 3.3f) / 1.2f);
            h[kv.Key] += cut + berm;
            scar[kv.Key] = Mathf.Max(scar[kv.Key], Mathf.Clamp01(1.3f - d / 4.6f));
        }
    }

    void Crater(Vector3 c, float r, float roadMargin)
    {
        if (roadDist[Cell(c.x, c.z)] < roadMargin + r) return;
        foreach (FrontierPlace p in plan.places)
            if (p.kind != FrontierPlace.Kind.Frontline && Flat(p.center, c) < p.radius + r) return;
        foreach (var line in plan.trenches)
            foreach (Vector3 t in line) if (Flat(t, c) < r + 6f) return;
        MarkFine(c.x, c.z, r * 1.6f);
        ForDisc(c.x, c.z, r * 1.7f, (i, x, z, d) =>
        {
            float t = d / r;
            h[i] += t < 1f ? -0.34f * r * (1f - t * t) + 0.09f * r * t * t : 0.09f * r * Mathf.Clamp01(1f - (t - 1f) / 0.7f);
            scar[i] = Mathf.Max(scar[i], Smooth(1.7f - t) * 0.95f);
        });
    }

    /// <summary>2 m ayrıntılı parçalarda ara noktaları kenarlara oturtur: hesaplanan yükseklik çizilenle aynı olur, ek yerinde çatlak kalmaz.</summary>
    void FinishHeights()
    {
        foreach (FrontierPlace p in plan.places) MarkFine(p.center.x, p.center.z, p.kind == FrontierPlace.Kind.Village ? 40f : 20f);
        int C = FrontierPlan.ChunkSize, K = FrontierPlan.Chunks;
        bool Coarse(int cx, int cz) => cx >= 0 && cz >= 0 && cx < K && cz < K && !plan.fine[cz * K + cx];
        for (int iz = 0; iz < N; iz++)
            for (int ix = 0; ix < N; ix++)
            {
                if ((ix & 1) == 0 && (iz & 1) == 0) continue;
                int cx = Mathf.Min(ix / C, K - 1), cz = Mathf.Min(iz / C, K - 1);
                bool snap = Coarse(cx, cz) || (ix % C == 0 && Coarse(cx - 1, cz)) || (iz % C == 0 && Coarse(cx, cz - 1));
                if (!snap) continue;
                int i = iz * N + ix;
                if ((ix & 1) == 1 && (iz & 1) == 0) h[i] = (h[i - 1] + h[i + 1]) * 0.5f;
                else if ((ix & 1) == 0) h[i] = (h[i - N] + h[i + N]) * 0.5f;
                else h[i] = (h[i - N - 1] + h[i + N + 1]) * 0.5f;    // çizimde köşegen bu iki köşeyi birleştirir
            }
        foreach (var line in plan.trenches)
            for (int i = 0; i < line.Count; i++) line[i] = plan.Ground(line[i].x, line[i].z);
    }
    #endregion

    // =====================================================================
    #region Zemin rengi
    void PaintGround()
    {
        plan.colors = new Color[N * N];
        plan.tints = new Color32[N * N];
        plan.layers = new Color32[N * N];
        byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f);
        Color grass = new Color(0.36f, 0.38f, 0.23f), dry = new Color(0.51f, 0.47f, 0.31f), forest = new Color(0.26f, 0.27f, 0.17f);
        Color rock = new Color(0.44f, 0.42f, 0.38f), mud = new Color(0.27f, 0.21f, 0.15f), dirt = new Color(0.50f, 0.42f, 0.31f), rut = new Color(0.40f, 0.33f, 0.24f);
        for (int iz = 0; iz < N; iz++)
            for (int ix = 0; ix < N; ix++)
            {
                int i = iz * N + ix;
                float x = ix + MinX, z = iz;
                Color c = Color.Lerp(grass, dry, Smooth(Noise(x, z, 70f, 21) * 1.5f - 0.3f) * 0.75f);
                float wood = Smooth((ForestDensity(x, z) - 0.42f) * 5f), stone = 0f, path = 0f;
                c = Color.Lerp(c, forest, wood * 0.8f);
                Color tint = c;
                int xa = Mathf.Max(0, ix - 1), xb = Mathf.Min(N - 1, ix + 1), za = Mathf.Max(0, iz - 1), zb = Mathf.Min(N - 1, iz + 1);
                float dx = (h[iz * N + xb] - h[iz * N + xa]) * 0.5f, dz = (h[zb * N + ix] - h[za * N + ix]) * 0.5f;
                float steep = Mathf.Sqrt(dx * dx + dz * dz);
                stone = Smooth((steep - 0.62f) * 3.2f);
                c = Color.Lerp(c, rock, stone);
                c = Color.Lerp(c, mud, scar[i] * (0.55f + 0.35f * Noise(x, z, 5f, 22)));
                float rd = roadDist[i] + (Noise(x, z, 6f, 23) - 0.5f) * 1.4f;
                if (rd < 5f)
                {
                    Color road = Color.Lerp(dirt, rut, Mathf.Clamp01(1f - Mathf.Abs(roadDist[i] - 1.3f) / 0.8f));
                    c = Color.Lerp(c, road, Smooth((4.4f - rd) / 1.6f));
                    path = Smooth((4.4f - rd) / 1.6f);
                }
                foreach (FrontierPlace p in plan.places)
                {
                    if (p.kind == FrontierPlace.Kind.Frontline) continue;
                    float d = Mathf.Abs(x - p.center.x) + Mathf.Abs(z - p.center.z);
                    if (d > p.radius * 1.5f) continue;
                    d = Mathf.Sqrt((x - p.center.x) * (x - p.center.x) + (z - p.center.z) * (z - p.center.z));
                    float worn = Smooth(1.15f - d / p.radius) * Smooth(Noise(x, z, 11f, 24) * 1.7f - 0.25f) * 0.75f;
                    c = Color.Lerp(c, dirt * 0.92f, worn);
                    path = Mathf.Max(path, worn);
                }
                float v = (Noise(x, z, 3f, 25) - 0.5f) * 0.07f;
                plan.colors[i] = new Color(c.r + v, c.g + v, c.b + v, 1f);
                // Siper ve çukur duvarları dik ama kazılmış topraktır, kaya değil
                float dug = Mathf.Clamp01(scar[i] * 4f) * stone;
                stone -= dug;
                path = Mathf.Max(path, dug);
                float rutDepth = path * Mathf.Clamp01(1f - Mathf.Abs(roadDist[i] - 1.3f) / 0.8f);
                plan.tints[i] = new Color32(B(tint.r + v), B(tint.g + v), B(tint.b + v), 255);
                plan.layers[i] = new Color32(B(path), B(Mathf.Max(scar[i] * (0.62f + 0.38f * Noise(x, z, 5f, 22)), rutDepth * 0.42f)), B(stone), B(wood * Mathf.Lerp(0.30f, 1f, Smooth(Noise(x, z, 14f, 25) * 2.4f - 0.6f))));
            }
    }
    #endregion
}
