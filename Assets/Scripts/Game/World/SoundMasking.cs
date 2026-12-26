using UnityEngine;

/// <summary>
/// Ses maskeleme: leveldeki gürültülü olaylar (jet geçişi, gemi düdüğü, gök gürültüsü, jeneratör teklemesi,
/// topçu atışı) sırasında atılan atışların sesi bastırılır. Olay aralıklarla kendiliğinden gerçekleşir;
/// HUD kalan süreyi gösterir. "Doğru anı bekle" oynanışı.
/// </summary>
public class SoundMasking : MonoBehaviour
{
    /// <summary>Maske aktifken atış sesi yarıçapı bu oranla çarpılır.</summary>
    public const float MaskedFactor = 0.2f;

    static float activeUntil = -1f;
    static float duration = 1f;

    public static bool IsActive => Time.time < activeUntil;
    /// <summary>Kalan maske süresi (oyun saniyesi).</summary>
    public static float Remaining => Mathf.Max(0f, activeUntil - Time.time);
    public static float Progress => IsActive ? Remaining / Mathf.Max(0.01f, duration) : 0f;
    /// <summary>Şu anki olayın adı (HUD).</summary>
    public static string EventName { get; private set; } = "";
    /// <summary>Atış sesi yarıçapı çarpanı (1 = maske yok).</summary>
    public static float NoiseFactor => IsActive ? MaskedFactor : 1f;
    /// <summary>Bir sonraki olaya kalan süre (HUD'da "yaklaşıyor" ipucu için).</summary>
    public static float TimeToNext { get; private set; } = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        activeUntil = -1f;
        EventName = "";
        TimeToNext = -1f;
    }

    /// <summary>Başka bir gürültü (hava saldırısı) da atışları bastırabilir.</summary>
    public static void Trigger(string name, float seconds)
    {
        if (Remaining >= seconds) return;
        duration = seconds;
        activeUntil = Time.time + seconds;
        EventName = name;
    }

    string eventName;
    AudioClip clip;
    float eventDuration;
    Vector2 interval;
    float nextAt;

    /// <summary>Temaya uygun gürültü olayını kurar.</summary>
    public static SoundMasking Create(WorldTheme theme)
    {
        foreach (SoundMasking old in FindObjectsByType<SoundMasking>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        activeUntil = -1f;

        var go = new GameObject("SoundMasking");
        var m = go.AddComponent<SoundMasking>();
        switch (theme)
        {
            case WorldTheme.Desert:
            case WorldTheme.Canyon: m.Setup("Jet geçişi", Sfx.JetFlyover, 5.5f); break;
            case WorldTheme.Snow: m.Setup("Gök gürültüsü", Sfx.Thunder, 4.5f); break;
            case WorldTheme.Harbor: m.Setup("Gemi düdüğü", Sfx.ShipHorn, 4.5f); break;
            case WorldTheme.NightBase: m.Setup("Jeneratör teklemesi", Sfx.GeneratorSputter, 5f); break;
            default: m.Setup("Topçu atışı", Sfx.Artillery, 5f); break;
        }
        return m;
    }

    void Setup(string name, AudioClip sound, float length)
    {
        eventName = name;
        clip = sound;
        eventDuration = length;
        interval = new Vector2(35f, 55f);
        nextAt = Time.time + 20f;
    }

    void Update()
    {
        if (GameTime.Paused) return;
        TimeToNext = Mathf.Max(0f, nextAt - Time.time);
        if (Time.time < nextAt) return;

        nextAt = Time.time + Random.Range(interval.x, interval.y);
        duration = eventDuration;
        activeUntil = Time.time + eventDuration;
        EventName = eventName;
        Sfx.Play2D(clip, 0.85f);
    }

    void OnDestroy()
    {
        activeUntil = -1f;
        TimeToNext = -1f;
    }
}
