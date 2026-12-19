using UnityEngine;

/// <summary>
/// Leveldeki rüzgâr. Yön ve şiddet zamanla hafifçe dalgalanır (hamleler).
/// Mermiyi yana sürükler, kar/toz parçacıklarını savurur. Wind.Current her yerden okunabilir.
/// </summary>
public class Wind : MonoBehaviour
{
    /// <summary>Anlık rüzgâr hızı (yatay, m/s). Esmediğinde sıfır.</summary>
    public static Vector3 Current { get; private set; }
    public static float Speed => Current.magnitude;

    float baseSpeed, gustiness, baseDirection, seed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = Vector3.zero;

    /// <summary>speed: ortalama hız (m/s), gust: 0-1 dalgalanma, direction: rüzgârın estiği yön (derece, 0 = +Z).</summary>
    public static Wind Create(float speed, float gust, float direction)
    {
        foreach (Wind old in FindObjectsByType<Wind>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        var wind = new GameObject("Wind").AddComponent<Wind>();
        wind.baseSpeed = Mathf.Max(0f, speed);
        wind.gustiness = Mathf.Clamp01(gust);
        wind.baseDirection = direction;
        wind.seed = Random.value * 100f;
        wind.Sample(0f);
        return wind;
    }

    /// <summary>Çalışırken rüzgârı değiştirir (atış poligonu ayarları). Rüzgâr yoksa oluşturur.</summary>
    public static void Adjust(float speed, float direction, float gust)
    {
        Wind w = FindAnyObjectByType<Wind>();
        if (!w) { Create(speed, gust, direction); return; }
        w.baseSpeed = Mathf.Max(0f, speed);
        w.baseDirection = direction;
        w.gustiness = Mathf.Clamp01(gust);
        w.Sample(Time.time);
    }

    void Update() => Sample(Time.time);

    void Sample(float time)
    {
        float t = time * 0.12f;
        float gust = (Mathf.PerlinNoise(seed, t) * 2f - 1f) * gustiness;
        float speed = Mathf.Max(0f, baseSpeed * (1f + gust));
        float dir = baseDirection + (Mathf.PerlinNoise(t * 0.7f, seed) - 0.5f) * 35f * gustiness;
        Current = Quaternion.Euler(0f, dir, 0f) * Vector3.forward * speed;
    }

    void OnDestroy()
    {
        if (FindObjectsByType<Wind>(FindObjectsSortMode.None).Length <= 1) Current = Vector3.zero;
    }
}
