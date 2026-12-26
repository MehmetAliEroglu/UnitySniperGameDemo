using System.Collections.Generic;
using UnityEngine;

/// <summary>Açık arazideki tek bir parça: hazır model ya da basit şekil.</summary>
public class FrontierProp
{
    public enum Shape { Model, Box, Prism, Cylinder, Cone }
    public Shape shape;
    /// <summary>Resources/Models altındaki model yolu (shape == Model).</summary>
    public string model;
    /// <summary>Kutu ve silindirde merkez; model, prizma ve konide taban ortası.</summary>
    public Vector3 pos;
    /// <summary>Unity Euler açıları.</summary>
    public Vector3 euler;
    /// <summary>Şekillerde metre ölçüsü; modelde x = hedef ölçü.</summary>
    public Vector3 size;
    /// <summary>Modelde size.x yüksekliği mi verir (yoksa en uzun kenarı mı)?</summary>
    public bool fitHeight;
    public Color color;
    /// <summary>Şeklin yüzeyi. Doku ve kurşun izleri buna göre gelir; Flat düz renktir.</summary>
    public enum Surface { Flat, Plaster, Brick, Stone, Concrete, Wood, Tiles }
    public Surface surface;
    /// <summary>Modelin kendi rengi yerine color kullanılsın (yanık araç, ölü ağaç).</summary>
    public bool tint;
    public bool collider = true, visible = true;
    /// <summary>Küçük süs: uzaktan çizilmez.</summary>
    public bool detail;
}

/// <summary>Haritadaki adı olan yer (köy, kamp, siper hattı...).</summary>
public class FrontierPlace
{
    public enum Kind { Checkpoint, Frontline, Village, Depot, Camp, Relay, Farm }
    public Kind kind;
    public string name;
    public Vector3 center;
    public float radius, yaw;
    public bool onRoad;
    /// <summary>Askerlerin gün içinde dolaştığı noktalar (ateş başı, sandıklar, gözcü yeri...).</summary>
    public readonly List<Vector3> spots = new List<Vector3>();
}

/// <summary>Keskin nişancı yuvası.</summary>
public class FrontierNest
{
    public enum Kind { Ridge, Stand, House, Tower }
    public Kind kind;
    /// <summary>Atış yerinin zemini.</summary>
    public Vector3 stand;
    public float yaw;
    /// <summary>İçinde düşman nişancı bekliyor.</summary>
    public bool occupied;
    public int visiblePlaces;
}

/// <summary>Seed'den üretilen haritanın tamamı. Unity objesi içermez; FrontierBuilder bunu sahneye kurar.</summary>
public class FrontierPlan
{
    public const int Size = 960;          // metre
    public const int ChunkSize = 64;      // metre
    public const int Chunks = Size / ChunkSize;
    public const float MinX = -Size * 0.5f, MinZ = 0f;

    public int seed;
    /// <summary>1 m aralıklı yükseklikler, [z * (Size + 1) + x].</summary>
    public float[] heights;
    public Color[] colors;
    /// <summary>Yeni zemin görünümü: çimen tonu ve katman payları (r toprak, g çamur, b kaya, a orman tabanı).</summary>
    public Color32[] tints, layers;
    /// <summary>Bu parça 1 m ayrıntıda mı çizilmeli (siper, krater, bina)? Değilse 2 m yeter.</summary>
    public bool[] fine = new bool[Chunks * Chunks];

    public readonly List<FrontierProp> props = new List<FrontierProp>();
    public readonly List<FrontierPlace> places = new List<FrontierPlace>();
    public readonly List<FrontierNest> nests = new List<FrontierNest>();
    public readonly List<Vector3> road = new List<Vector3>();
    public readonly List<List<Vector3>> paths = new List<List<Vector3>>();
    public readonly List<List<Vector3>> trenches = new List<List<Vector3>>();
    public readonly List<SoldierSpawn> soldiers = new List<SoldierSpawn>();
    public readonly List<Vector3> smokes = new List<Vector3>();
    public readonly List<Vector3> fires = new List<Vector3>();
    public readonly List<Vector3> ammo = new List<Vector3>();
    public readonly List<Vector3> crows = new List<Vector3>();
    public Vector3 start, exit;
    public float startYaw;

    const int N = Size + 1;

    /// <summary>Zemin yüksekliği (çizilen yüzeyle aynı).</summary>
    public float Height(float x, float z)
    {
        float gx = Mathf.Clamp(x - MinX, 0f, Size - 0.001f), gz = Mathf.Clamp(z - MinZ, 0f, Size - 0.001f);
        int ix = (int)gx, iz = (int)gz;
        float fx = gx - ix, fz = gz - iz;
        int i = iz * N + ix;
        float a = heights[i], b = heights[i + 1], c = heights[i + N], d = heights[i + N + 1];
        return (a + (b - a) * fx) * (1f - fz) + (c + (d - c) * fx) * fz;
    }

    public Vector3 Ground(float x, float z) => new Vector3(x, Height(x, z), z);

    /// <summary>Zemin eğimi (derece).</summary>
    public float Slope(float x, float z)
    {
        float dx = Height(x + 1f, z) - Height(x - 1f, z), dz = Height(x, z + 1f) - Height(x, z - 1f);
        return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) * 0.5f) * Mathf.Rad2Deg;
    }

    /// <summary>Arazi iki nokta arasını kapatıyor mu? (ağaç ve bina hariç)</summary>
    public bool Sees(Vector3 from, Vector3 to)
    {
        float dist = Vector3.Distance(from, to);
        int steps = Mathf.Max(2, Mathf.CeilToInt(dist / 3f));
        for (int i = 1; i < steps; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, i / (float)steps);
            if (Height(p.x, p.z) > p.y) return false;
        }
        return true;
    }
}
