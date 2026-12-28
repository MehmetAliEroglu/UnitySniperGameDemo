using System;
using UnityEngine;

/// <summary>
/// Ses efektleri. Silah sesleri gerçek CC0 kayıtlardan gelir (Resources/Audio/Weapons, bkz. License.txt);
/// kaydı olmayan sesler kodla sentezlenir.
/// Silah sesi, uzak düşman atışı, hitmarker, sürgü, şarjör, alarmlar, mermi vızıltısı, arayüz sesleri.
/// Kendi ses dosyalarını eklediğinde ilgili alanlara AudioClip vererek değiştirebilirsin.
/// </summary>
public static class Sfx
{
    const int Rate = 44100;

    static AudioClip gunshot, enemyShot, hitmarker, kill, bolt, reload, dryFire, whizz, hurt, uiClick, uiHover, star, impact;
    static AudioClip suppressed, tagPing, jet, horn, thunder, artillery, generator, crossbow;
    public static AudioClip CrossbowShot => File("CrossbowShot") ?? (crossbow ? crossbow : crossbow = MakeCrossbow());

    // Gerçek kayıtlar (CC0) Resources/Audio/Weapons/<Ad>/ klasörlerinden gelir; klasörde birden fazla
    // dosya varsa her çalışta rastgele biri seçilir. Dosya yoksa kodla sentezlenen ses kullanılır.
    public static AudioClip Gunshot => File("Gunshot") ?? (gunshot ? gunshot : gunshot = MakeGunshot("Gunshot", 1f, 2.2f));
    public static AudioClip EnemyShot => File("EnemyShot") ?? (enemyShot ? enemyShot : enemyShot = MakeDistantShot());
    public static AudioClip Hitmarker => hitmarker ? hitmarker : hitmarker = MakeTick("Hitmarker", 1900f, 3100f, 0.11f, 45f);
    public static AudioClip Kill => kill ? kill : kill = MakeKill();
    public static AudioClip Bolt => File("Bolt") ?? (bolt ? bolt : bolt = MakeBolt());
    static AudioClip magOut, magIn, pouch, crossbowCock, steel, ricochet;
    static readonly AudioClip[] surfaceClips = new AudioClip[7];

    /// <summary>Merminin yüzeye çarpma sesi (toprak, kum, kar, taş, ahşap, metal, et).</summary>
    public static AudioClip SurfaceImpact(Surface s)
    {
        int i = (int)s;
        if (surfaceClips[i]) return surfaceClips[i];
        return surfaceClips[i] = MakeSurfaceImpact(s);
    }

    /// <summary>Sekme: merminin yüzeyden sekip vızıldayarak uzaklaşması.</summary>
    public static AudioClip Ricochet => ricochet ? ricochet : ricochet = MakeRicochet();
    /// <summary>Çelik hedef "çın"ı: uzun çınlayan metal plaka.</summary>
    public static AudioClip SteelDing => steel ? steel : steel = MakeSteel();
    /// <summary>Şarjör mandalı + şarjörün kayarak çıkması.</summary>
    public static AudioClip MagOut => File("MagOut") ?? (magOut ? magOut : magOut = MakeMagOut());
    /// <summary>Kısa sürtünme + tok metalik oturma + mandal kilidi (oturma anı klibin 0,07. saniyesinde).</summary>
    public static AudioClip MagIn => File("MagIn") ?? (magIn ? magIn : magIn = MakeMagIn());
    /// <summary>Cepten yeni şarjör alma (kumaş hışırtısı).</summary>
    public static AudioClip Pouch => File("Pouch") ?? (pouch ? pouch : pouch = MakePouch());
    /// <summary>Arbalet kirişini germe gıcırtısı + mandal (mandal 0,8. saniyede).</summary>
    public static AudioClip CrossbowCock => File("CrossbowCock") ?? (crossbowCock ? crossbowCock : crossbowCock = MakeCrossbowCock());
    public static AudioClip Reload => reload ? reload : reload = MakeClicks("Reload", 1.5f, new[] { 0.05f, 0.12f, 1.05f, 1.15f }, new[] { 0.6f, 0.4f, 1f, 0.7f });
    public static AudioClip DryFire => File("DryFire") ?? (dryFire ? dryFire : dryFire = MakeClicks("DryFire", 0.15f, new[] { 0f }, new[] { 0.7f }));

    // Alarmlar: Resources/Audio/Alarms/<Ad>/ içinden rastgele biri. Beğenilmeyen dosya klasörden silinebilir.
    /// <summary>Düşman alarmı: düdük, korna ya da demire vurma.</summary>
    public static AudioClip EnemyAlert => Pick("Audio/Alarms/EnemyAlert");
    /// <summary>Hava saldırısı: uzaktan, elle çevrilen siren.</summary>
    public static AudioClip AirRaid => Pick("Audio/Alarms/AirRaid");
    /// <summary>Oyuncu bombalanacak alanın içinde: telsiz bipleri.</summary>
    public static AudioClip DangerZone => Pick("Audio/Alarms/DangerZone");
    /// <summary>Hayatta kalma: yeni dalga (savaş borusu).</summary>
    public static AudioClip WaveHorn => Pick("Audio/Alarms/Wave");
    /// <summary>Hayatta kalma: düşman mevziye sızdı.</summary>
    public static AudioClip Breach => Pick("Audio/Alarms/Breach");

    public static AudioClip Whizz => whizz ? whizz : whizz = MakeWhizz();
    public static AudioClip Hurt => hurt ? hurt : hurt = MakeThud("Hurt", 85f, 0.35f);
    public static AudioClip Impact => impact ? impact : impact = MakeThud("Impact", 140f, 0.25f);
    public static AudioClip UIClick => uiClick ? uiClick : uiClick = MakeTick("UIClick", 1250f, 2500f, 0.06f, 70f);
    public static AudioClip UIHover => uiHover ? uiHover : uiHover = MakeTick("UIHover", 2600f, 3900f, 0.04f, 110f);
    public static AudioClip Star => star ? star : star = MakeChime();
    public static AudioClip SuppressedShot => File("SuppressedShot") ?? (suppressed ? suppressed : suppressed = MakeSuppressed());
    /// <summary>Ağır kalibre (.338 / .50) atış; kayıt yoksa normal atış sesi.</summary>
    public static AudioClip HeavyShot => File("HeavyShot") ?? Gunshot;
    /// <summary>Yarı otomatik tüfek atışı; kayıt yoksa normal atış sesi.</summary>
    public static AudioClip SemiAutoShot => File("SemiAutoShot") ?? Gunshot;

    static readonly System.Collections.Generic.Dictionary<string, AudioClip[]> fileClips =
        new System.Collections.Generic.Dictionary<string, AudioClip[]>();
    static readonly System.Collections.Generic.Dictionary<string, int> lastPick =
        new System.Collections.Generic.Dictionary<string, int>();

    /// <summary>Resources/Audio/Weapons/&lt;key&gt;/ içinden rastgele (art arda aynısı gelmeyen) bir kayıt; yoksa null.</summary>
    static AudioClip File(string key) => Pick("Audio/Weapons/" + key);

    /// <summary>Resources altındaki bir klasörden rastgele (art arda aynısı gelmeyen) bir kayıt; yoksa null.</summary>
    static AudioClip Pick(string key)
    {
        if (!fileClips.TryGetValue(key, out AudioClip[] clips))
        {
            clips = Resources.LoadAll<AudioClip>(key);
            fileClips[key] = clips;
        }
        if (clips.Length == 0) return null;
        int i = rng.Next(clips.Length);
        if (clips.Length > 1 && lastPick.TryGetValue(key, out int prev) && prev == i) i = (i + 1) % clips.Length;
        lastPick[key] = i;
        AudioClip c = clips[i];
        return c ? c : null;
    }
    static AudioClip casingDrop;
    /// <summary>Boş kovanın yere düşme "tın"ı.</summary>
    public static AudioClip CasingDrop => File("CasingDrop") ?? (casingDrop ? casingDrop : casingDrop = MakeCasingDrop());
    public static AudioClip TagPing => tagPing ? tagPing : tagPing = MakeTagPing();
    public static AudioClip JetFlyover => jet ? jet : jet = MakeRumble("Jet", 6f, 0.02f, true, 0f);
    static AudioClip explosion;
    /// <summary>Yakın bomba patlaması: sert çatırtı, derin gövde, uzayan gürültü.</summary>
    public static AudioClip Explosion => File("Explosion") ?? (explosion ? explosion : explosion = MakeExplosion());
    public static AudioClip ShipHorn => horn ? horn : horn = MakeHorn();
    public static AudioClip Thunder => thunder ? thunder : thunder = MakeRumble("Thunder", 5f, 0.012f, false, 0.15f);
    public static AudioClip Artillery => artillery ? artillery : artillery = MakeArtillery();
    public static AudioClip GeneratorSputter => generator ? generator : generator = MakeGenerator();

    // =====================================================================
    #region Çalma
    static AudioSource[] pool;
    static int poolIndex;

    static AudioSource Next2D()
    {
        if (pool == null || pool[0] == null)
        {
            var host = new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(host);
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = host.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
        }
        poolIndex = (poolIndex + 1) % pool.Length;
        return pool[poolIndex];
    }

    /// <summary>Slow-motion'da dünya sesleri kalınlaşır (Max Payne hissi).</summary>
    /// <summary>Ağır çekimde seslerin yavaşlama oranı.</summary>
    public static float TimePitch => Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(Mathf.Clamp01(Time.timeScale)));

    /// <summary>2D (konumsuz) oyun sesi.</summary>
    public static void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (!clip) return;
        AudioSource src = Next2D();
        src.pitch = pitch * TimePitch;
        src.PlayOneShot(clip, volume);
    }

    /// <summary>Arayüz sesi (zaman ölçeğinden etkilenmez).</summary>
    public static void PlayUI(AudioClip clip, float volume = 0.8f)
    {
        if (!clip) return;
        AudioSource src = Next2D();
        src.pitch = 1f;
        src.PlayOneShot(clip, volume);
    }

    /// <summary>3D (konumlu) ses: uzaklaştıkça kısılır.</summary>
    public static void Play3D(AudioClip clip, Vector3 position, float volume = 1f, float minDistance = 5f, float maxDistance = 250f)
    {
        if (!clip) return;
        var go = new GameObject("Sfx3D");
        go.transform.position = position;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.dopplerLevel = 0f;
        src.pitch = TimePitch * UnityEngine.Random.Range(0.94f, 1.06f);
        src.Play();
        UnityEngine.Object.Destroy(go, clip.length / Mathf.Max(0.1f, src.pitch) + 0.1f);
    }
    #endregion

    // =====================================================================
    #region Sentez
    static readonly System.Random rng = new System.Random(1234);
    static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

    static AudioClip Create(string name, float[] data)
    {
        // Ani tepeleri yumuşat ve normalize et
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = 0.95f / peak;
        for (int i = 0; i < data.Length; i++) data[i] *= gain;

        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeGunshot(string name, float power, float length)
    {
        int n = (int)(Rate * length);
        var d = new float[n];
        float lp1 = 0f, lp2 = 0f, lpTail = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp1 += (x - lp1) * 0.25f;     // orta frekans gövde
            lp2 += (x - lp2) * 0.04f;     // alçak frekans gövde
            lpTail += (x - lpTail) * 0.015f;

            float crack = (x - lp1) * Mathf.Exp(-t * 70f) * 1.2f;                   // namlu çatlaması
            float body = lp1 * Mathf.Exp(-t * 14f) * 1.4f + lp2 * Mathf.Exp(-t * 6f) * 3f;
            float thump = Mathf.Sin(2f * Mathf.PI * 52f * t * (1f - t * 1.5f)) * Mathf.Exp(-t * 11f) * 0.9f;
            // ortam yankısı: gecikmeli, kısık, boğuk kopyalar
            float echo = 0f;
            if (t > 0.24f) echo += lpTail * Mathf.Exp(-(t - 0.24f) * 5f) * 3.2f;
            if (t > 0.58f) echo += lpTail * Mathf.Exp(-(t - 0.58f) * 4f) * 1.8f;
            float tail = lpTail * Mathf.Exp(-t * 2.2f) * 1.6f;

            float s = (crack + body + thump + echo + tail) * power;
            d[i] = (float)Math.Tanh(s * 1.4f);
        }
        return Create(name, d);
    }

    static AudioClip MakeDistantShot()
    {
        int n = (int)(Rate * 1.5f);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp += (x - lp) * 0.06f;
            lp2 += (x - lp2) * 0.012f;
            float crack = (x - lp) * Mathf.Exp(-t * 120f) * 0.35f;
            float body = lp * Mathf.Exp(-t * 9f) * 2f;
            float echo = t > 0.3f ? lp2 * Mathf.Exp(-(t - 0.3f) * 3.5f) * 3f : 0f;
            d[i] = (float)Math.Tanh((crack + body + echo) * 1.5f);
        }
        return Create("EnemyShot", d);
    }

    static AudioClip MakeTick(string name, float f1, float f2, float length, float decay)
    {
        int n = (int)(Rate * length);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            d[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.4f) * Mathf.Exp(-t * decay);
        }
        return Create(name, d);
    }

    static AudioClip MakeKill()
    {
        int n = (int)(Rate * 0.35f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(420f, 140f, t / 0.35f);
            phase += 2f * Mathf.PI * f / Rate;
            float tick = Mathf.Sin(2f * Mathf.PI * 2200f * t) * Mathf.Exp(-t * 60f) * 0.6f;
            d[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 14f) + tick;
        }
        return Create("Kill", d);
    }

    // ---------------- Mekanik silah sesleri (modal sentez) ----------------
    /// <summary>Metal darbe: ilk temas gürültüsü + sönümlü uyumsuz rezonanslar + isteğe bağlı gövde tokluğu.</summary>
    static void AddHit(float[] d, float at, float amp, float[] freqs, float decay, float noiseAmt, float body)
    {
        int start = (int)(at * Rate);
        int len = (int)(Rate * 0.3f);
        float lpN = 0f;
        for (int i = 0; i < len && start + i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float n = Noise();
            lpN += (n - lpN) * 0.45f;
            float s = (n - lpN) * noiseAmt * Mathf.Exp(-t * 500f);
            for (int k = 0; k < freqs.Length; k++)
                s += Mathf.Sin(2f * Mathf.PI * freqs[k] * t + k * 1.3f) * Mathf.Exp(-t * decay * (1f + k * 0.5f)) * (0.7f / (1f + k * 0.4f));
            if (body > 0f) s += Mathf.Sin(2f * Mathf.PI * body * t) * Mathf.Exp(-t * 38f) * 0.9f;
            d[start + i] += s * amp;
        }
    }

    /// <summary>Sürtünme/kayma: bant geçiren pürüzlü gürültü, yumuşak zarf.</summary>
    static void AddScrape(float[] d, float at, float dur, float amp, float cutoff, float rough)
    {
        int start = (int)(at * Rate);
        int len = Mathf.Max(1, (int)(Rate * dur));
        float a1 = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
        float a2 = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff * 0.25f / Rate);
        float lp1 = 0f, lp2 = 0f, seed = at * 37f;
        for (int i = 0; i < len && start + i < d.Length; i++)
        {
            float u = i / (float)len;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.6f);
            float grain = Mathf.Lerp(1f, 0.35f + 1.3f * Mathf.PerlinNoise(i * 0.006f, seed), rough);
            float n = Noise();
            lp1 += (n - lp1) * a1;
            lp2 += (lp1 - lp2) * a2;
            d[start + i] += (lp1 - lp2) * env * grain * amp * 2.2f;
        }
    }

    /// <summary>Küçük oda yansıması (silah elde, yakın ses kuru kalmasın).</summary>
    static void AddRoom(float[] d, float gain)
    {
        int t1 = (int)(Rate * 0.011f), t2 = (int)(Rate * 0.023f);
        for (int i = d.Length - 1; i >= t2; i--) d[i] += d[i - t1] * gain + d[i - t2] * gain * 0.6f;
    }

    static AudioClip MakeSurfaceImpact(Surface s)
    {
        var d = new float[(int)(Rate * 0.45f)];
        switch (s)
        {
            case Surface.Metal:
                AddHit(d, 0f, 1f, new[] { 1850f, 2900f, 4100f, 5600f }, 14f, 1f, 0f);
                AddHit(d, 0.004f, 0.4f, new[] { 980f }, 18f, 0.2f, 0f);
                break;
            case Surface.Wood:
                AddHit(d, 0f, 1f, new[] { 420f, 780f, 1300f }, 28f, 0.7f, 160f);
                AddScrape(d, 0.005f, 0.06f, 0.3f, 1800f, 1f);    // kıymık
                break;
            case Surface.Stone:
                AddHit(d, 0f, 1f, new[] { 2400f, 3800f, 5200f }, 60f, 1.3f, 0f);
                AddScrape(d, 0.01f, 0.12f, 0.5f, 2500f, 1f);     // dökülen taş parçaları
                break;
            case Surface.Snow:
                AddHit(d, 0f, 0.5f, new float[0], 40f, 0.4f, 70f);
                AddScrape(d, 0f, 0.14f, 0.7f, 650f, 0.6f);
                break;
            case Surface.Flesh:
                AddHit(d, 0f, 1f, new float[0], 28f, 0.5f, 72f);
                AddScrape(d, 0f, 0.08f, 0.4f, 420f, 0.5f);
                break;
            default: // toprak / kum
                AddHit(d, 0f, 1f, new float[0], 40f, 0.8f, 88f);
                AddScrape(d, 0.008f, 0.16f, 0.55f, s == Surface.Sand ? 1300f : 900f, 1f);
                break;
        }
        return Create("Impact_" + s, d);
    }

    static AudioClip MakeRicochet()
    {
        int n = (int)(Rate * 0.55f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(3200f, 700f, Mathf.Sqrt(t / 0.55f)) * (1f + 0.04f * Mathf.Sin(t * 90f));
            phase += 2f * Mathf.PI * f / Rate;
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 5f);
            d[i] = (Mathf.Sin(phase) * 0.8f + Noise() * 0.15f) * env;
        }
        AddHit(d, 0f, 0.6f, new[] { 2600f, 4100f }, 70f, 1f, 0f);   // ilk çarpma
        return Create("Ricochet", d);
    }

    static AudioClip MakeCasingDrop()
    {
        var d = new float[(int)(Rate * 0.4f)];
        AddHit(d, 0f, 0.7f, new[] { 3650f, 5480f, 8120f }, 22f, 0.5f, 0f);
        return Create("CasingDrop", d);
    }

    static AudioClip MakeSteel()
    {
        // Çelik plakanın uyumsuz titreşim modları: uzun, yavaşça sönen çınlama + ilk vuruşun "tak"ı
        int n = (int)(Rate * 1.6f);
        var d = new float[n];
        float[] freqs = { 620f, 1180f, 1735f, 2630f, 3410f, 4870f };
        float[] amps = { 0.5f, 1f, 0.75f, 0.5f, 0.35f, 0.2f };
        float[] decay = { 2.2f, 3f, 3.8f, 5f, 6.5f, 9f };
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float s = 0f;
            for (int k = 0; k < freqs.Length; k++)
                s += Mathf.Sin(2f * Mathf.PI * freqs[k] * t + k) * Mathf.Exp(-t * decay[k]) * amps[k];
            float nz = Noise();
            lp += (nz - lp) * 0.5f;
            s += (nz - lp) * Mathf.Exp(-t * 300f) * 1.2f;                 // çarpma anı
            d[i] = s * Mathf.Clamp01(t / 0.001f);
        }
        return Create("SteelDing", d);
    }

    /// <summary>Konumlu ses, gecikmeli (uzaktaki çeliğin sesi ışıktan sonra gelir).</summary>
    public static void Play3DDelayed(AudioClip clip, Vector3 position, float delay, float volume = 1f, float minDistance = 5f, float maxDistance = 250f)
    {
        if (!clip) return;
        var go = new GameObject("Sfx3D");
        go.transform.position = position;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.dopplerLevel = 0f;
        src.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
        src.PlayDelayed(Mathf.Max(0f, delay));
        UnityEngine.Object.Destroy(go, delay + clip.length / Mathf.Max(0.1f, src.pitch) + 0.2f);
    }

    static AudioClip MakeMagOut()
    {
        var d = new float[(int)(Rate * 0.45f)];
        AddHit(d, 0f, 0.55f, new[] { 3300f, 5200f, 7600f }, 70f, 1f, 0f);            // mandal düğmesi
        AddScrape(d, 0.02f, 0.15f, 0.5f, 2600f, 0.8f);                                // şarjör kayıyor
        AddHit(d, 0.17f, 0.45f, new[] { 1450f, 2350f, 3700f }, 45f, 0.6f, 230f);    // şarjör yuvadan çıktı
        AddRoom(d, 0.18f);
        return Create("MagOut", d);
    }

    static AudioClip MakeMagIn()
    {
        var d = new float[(int)(Rate * 0.45f)];
        AddScrape(d, 0f, 0.075f, 0.45f, 1900f, 0.6f);                                 // yuvaya giriyor
        AddHit(d, 0.07f, 1f, new[] { 1150f, 1870f, 2950f, 4300f }, 32f, 1.2f, 165f); // tok oturma
        AddHit(d, 0.1f, 0.4f, new[] { 3900f, 6100f }, 80f, 0.6f, 0f);                // mandal kilidi
        AddHit(d, 0.17f, 0.3f, new float[0], 40f, 0.25f, 120f);                       // avuç vuruşu
        AddRoom(d, 0.2f);
        return Create("MagIn", d);
    }

    static AudioClip MakeBolt()
    {
        var d = new float[(int)(Rate * 0.6f)];
        AddHit(d, 0f, 0.55f, new[] { 2600f, 4200f, 6300f }, 65f, 0.8f, 0f);          // kol kalkıyor
        AddScrape(d, 0.04f, 0.13f, 0.55f, 3100f, 0.7f);                               // geri çekiliyor
        AddHit(d, 0.17f, 0.6f, new[] { 1700f, 2900f, 4400f }, 45f, 0.8f, 260f);     // arkada durdu
        AddScrape(d, 0.25f, 0.09f, 0.5f, 2700f, 0.7f);                                // ileri itiliyor
        AddHit(d, 0.34f, 0.9f, new[] { 1300f, 2100f, 3400f, 5000f }, 38f, 1f, 180f); // fişek yatağa girdi
        AddHit(d, 0.42f, 0.5f, new[] { 3000f, 4700f }, 75f, 0.6f, 0f);               // kol kilitlendi
        AddRoom(d, 0.18f);
        return Create("Bolt", d);
    }

    static AudioClip MakePouch()
    {
        var d = new float[(int)(Rate * 0.4f)];
        AddScrape(d, 0f, 0.18f, 0.6f, 900f, 1f);                                      // kumaş
        AddScrape(d, 0.15f, 0.2f, 0.45f, 1300f, 1f);
        AddHit(d, 0.3f, 0.15f, new[] { 1900f, 2800f }, 60f, 0.3f, 0f);               // şarjör ele geldi
        return Create("Pouch", d);
    }

    static AudioClip MakeCrossbowCock()
    {
        int n = (int)(Rate * 1.05f);
        var d = new float[n];
        // Gerilen kiriş: yapış-kay (stick-slip) gıcırtısı, gerildikçe hızlanır
        float next = 0.05f;
        while (next < 0.76f)
        {
            float u = next / 0.76f;
            AddHit(d, next, 0.25f + 0.25f * u, new[] { 650f + 500f * u, 1500f + 900f * u }, 140f, 0.15f, 0f);
            next += Mathf.Lerp(0.032f, 0.012f, u) * (0.8f + 0.4f * (float)rng.NextDouble());
        }
        AddScrape(d, 0.05f, 0.72f, 0.25f, 700f, 1f);                                  // yay kollarının esnemesi
        AddHit(d, 0.8f, 1f, new[] { 3400f, 5200f, 2200f }, 50f, 1f, 300f);           // mandal oturdu
        AddRoom(d, 0.15f);
        return Create("CrossbowCock", d);
    }

    static AudioClip MakeClicks(string name, float length, float[] times, float[] volumes)
    {
        int n = (int)(Rate * length);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp += (x - lp) * 0.35f;
            float s = 0f;
            for (int k = 0; k < times.Length; k++)
            {
                float dt = t - times[k];
                if (dt < 0f || dt > 0.12f) continue;
                float env = Mathf.Exp(-dt * 90f) * volumes[k];
                s += ((x - lp) * 0.9f + Mathf.Sin(2f * Mathf.PI * (2400f + k * 380f) * dt) * 0.6f
                      + Mathf.Sin(2f * Mathf.PI * 700f * dt) * 0.5f) * env;
            }
            d[i] = s;
        }
        return Create(name, d);
    }

    static AudioClip MakeWhizz()
    {
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        float lp = 0f, phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp += (x - lp) * 0.3f;
            float env = Mathf.Exp(-Mathf.Pow((t - 0.12f) / 0.07f, 2f));
            float f = Mathf.Lerp(2600f, 800f, t / 0.45f);
            phase += 2f * Mathf.PI * f / Rate;
            d[i] = ((x - lp) * 0.7f + Mathf.Sin(phase) * 0.5f) * env;
        }
        return Create("Whizz", d);
    }

    static AudioClip MakeThud(string name, float freq, float length)
    {
        int n = (int)(Rate * length);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise() - lp) * 0.08f;
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 14f) + lp * Mathf.Exp(-t * 30f) * 2f;
        }
        return Create(name, d);
    }

    static AudioClip MakeSuppressed()
    {
        // Susturuculu atış: kısa, boğuk "püf" + mekanik tık, yankı yok
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp += (x - lp) * 0.12f;
            float puff = lp * Mathf.Exp(-t * 28f) * 2.2f;
            float click = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f) * 0.35f;
            float thump = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 22f) * 0.5f;
            d[i] = (float)Math.Tanh((puff + click + thump) * 1.2f);
        }
        return Create("SuppressedShot", d);
    }

    static AudioClip MakeCrossbow()
    {
        // Kiriş "tıngırtısı" (gergin tel, Karplus-Strong) + mekanik tık + boğuk gövde sesi
        int n = (int)(Rate * 0.6f);
        var d = new float[n];
        int period = Rate / 95;
        var line = new float[period];
        for (int i = 0; i < period; i++) line[i] = Noise();
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            int a = i % period, b = (i + 1) % period;
            float s = line[a];
            line[a] = 0.5f * (line[a] + line[b]) * 0.985f;
            float click = Noise() * Mathf.Exp(-t * 120f) * 0.8f;
            float thump = Mathf.Sin(2f * Mathf.PI * 80f * t) * Mathf.Exp(-t * 20f) * 0.6f;
            d[i] = s * Mathf.Exp(-t * 6f) + click + thump;
        }
        return Create("Crossbow", d);
    }

    static AudioClip MakeTagPing()
    {
        int n = (int)(Rate * 0.32f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = t < 0.09f ? 1320f : 1760f;
            float env = t < 0.09f ? Mathf.Exp(-t * 30f) : Mathf.Exp(-(t - 0.09f) * 14f);
            d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env;
        }
        return Create("TagPing", d);
    }

    /// <summary>Uzun, alçak gürültü (jet geçişi, gök gürültüsü). sweep: yaklaşıp uzaklaşan zarf.</summary>
    static AudioClip MakeRumble(string name, float length, float lowpass, bool sweep, float crackle)
    {
        int n = (int)(Rate * length);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = Noise();
            lp += (x - lp) * lowpass;
            lp2 += (x - lp2) * lowpass * 6f;
            float env = sweep
                ? Mathf.Exp(-Mathf.Pow((t - length * 0.45f) / (length * 0.22f), 2f))
                : Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 0.7f) * (1f + 0.5f * Mathf.Sin(t * 7f));
            float c = crackle > 0f && t < 0.6f ? (x - lp2) * Mathf.Exp(-t * 6f) * crackle * 6f : 0f;
            d[i] = (lp * 6f + lp2 * (sweep ? 1.2f : 0.4f)) * env + c;
        }
        return Create(name, d);
    }

    static AudioClip MakeExplosion()
    {
        int n = (int)(Rate * 3.6f);
        var d = new float[n];
        float lp = 0f, deep = 0f, phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate, x = Noise();
            lp += (x - lp) * Mathf.Lerp(0.5f, 0.03f, Mathf.Clamp01(t * 3f));
            deep += (x - deep) * 0.012f;
            phase += 2f * Mathf.PI * Mathf.Lerp(78f, 28f, Mathf.Clamp01(t * 2.2f)) / Rate;
            float s = x * Mathf.Exp(-t * 60f) * 0.8f                                   // çatırtı
                    + lp * Mathf.Exp(-t * 5f) * 1.7f                                   // gövde
                    + Mathf.Sin(phase) * Mathf.Exp(-t * 4.2f) * 1.3f                   // göğse vuran dalga
                    + deep * 7f * Mathf.Exp(-t * 1.1f) * Mathf.Clamp01(t * 8f);        // uzayan gürültü
            if (t > 0.35f && t < 2.2f && rng.NextDouble() < 0.0009) lp += Noise() * 0.6f;   // dökülen toprak
            d[i] = (float)Math.Tanh(s * 1.5f);
        }
        return Create("Explosion", d);
    }

    static AudioClip MakeHorn()
    {
        int n = (int)(Rate * 5f);
        var d = new float[n];
        float p1 = 0f, p2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            p1 += 2f * Mathf.PI * 110f / Rate;
            p2 += 2f * Mathf.PI * 138.6f / Rate;
            // testere dişi benzeri zengin ton
            float s = 0f;
            for (int h = 1; h <= 6; h++) s += (Mathf.Sin(p1 * h) + Mathf.Sin(p2 * h) * 0.8f) / h;
            float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((4.4f - t) / 0.6f);
            d[i] = s * env * 0.4f;
        }
        return Create("ShipHorn", d);
    }

    static AudioClip heartbeat;
    /// <summary>Tek kalp atışı ("lup-dup").</summary>
    public static AudioClip Heartbeat => heartbeat ? heartbeat : heartbeat = MakeHeartbeat();

    static AudioClip MakeHeartbeat()
    {
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float a = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 26f);
            float u = t - 0.17f;
            float b = u > 0f ? Mathf.Sin(2f * Mathf.PI * 62f * u) * Mathf.Exp(-u * 30f) * 0.7f : 0f;
            d[i] = (a + b) * Mathf.Clamp01(t / 0.004f);
        }
        return Create("Heartbeat", d);
    }

    static AudioClip MakeArtillery()
    {
        // Uzak topçu: art arda birkaç boğuk patlama
        int n = (int)(Rate * 5f);
        var d = new float[n];
        float lp = 0f;
        float[] booms = { 0f, 0.9f, 1.6f, 2.8f, 3.3f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise() - lp) * 0.02f;
            float s = 0f;
            foreach (float b in booms)
            {
                float dt = t - b;
                if (dt < 0f) continue;
                s += (lp * 5f + Mathf.Sin(2f * Mathf.PI * 45f * dt) * 0.6f) * Mathf.Exp(-dt * 3.2f);
            }
            d[i] = (float)Math.Tanh(s);
        }
        return Create("Artillery", d);
    }

    static AudioClip MakeGenerator()
    {
        // Jeneratör teklemesi: hızlı motor vuruşları ve arada patlamalar
        int n = (int)(Rate * 5f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise() - lp) * 0.08f;
            float rpm = 18f + Mathf.Sin(t * 2.3f) * 6f;
            float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * rpm * t)), 8f);
            float backfire = 0f;
            foreach (float b in new[] { 0.7f, 1.9f, 3.1f })
            {
                float dt = t - b;
                if (dt >= 0f) backfire += lp * 6f * Mathf.Exp(-dt * 12f);
            }
            float env = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((5f - t) / 0.5f);
            d[i] = (float)Math.Tanh((lp * pulse * 4f + backfire) * env);
        }
        return Create("Generator", d);
    }

    static AudioClip MakeChime()
    {
        int n = (int)(Rate * 0.8f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 880f * t) + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.6f
                    + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.3f) * Mathf.Exp(-t * 5f);
        }
        return Create("Star", d);
    }
    #endregion
}
