using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kodla ortam sesleri: kesintisiz döngüler (rüzgâr, uğultu, dalga, cırcır böceği, ağustos böceği, jeneratör)
/// ve tek seferlik sesler (kuş, martı, karga, baykuş, metal tıngırtısı).
/// </summary>
public static class AmbienceSynth
{
    const int Rate = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static readonly System.Random rng = new System.Random(777);
    static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

    static AudioClip Cached(string key, Func<AudioClip> make)
    {
        if (cache.TryGetValue(key, out AudioClip c) && c) return c;
        c = make();
        cache[key] = c;
        return c;
    }

    // ---- Döngüler ----
    public static AudioClip Wind => Cached("wind", () => Loop("Wind", 10f, t => 0f, WindSample(false)));
    public static AudioClip WindHowl => Cached("howl", () => Loop("WindHowl", 12f, t => 0f, WindSample(true)));
    public static AudioClip Sea => Cached("sea", () => Loop("Sea", 10f, t => 0f, SeaSample()));
    public static AudioClip Crickets => Cached("crickets", () => Loop("Crickets", 6f, CricketSample, null));
    public static AudioClip Cicadas => Cached("cicadas", () => Loop("Cicadas", 8f, CicadaSample, null));
    public static AudioClip Generator => Cached("generator", () => Loop("Generator", 4f, GeneratorSample, null));
    /// <summary>Dizel araç motoru (rölantiden biraz yüksek devir). Perde = devir: AudioSource.pitch ile hızlandırılır.</summary>
    public static AudioClip DieselEngine => Cached("diesel", MakeDieselEngine);

    // ---- Tek seferlik ----
    public static AudioClip Bird => Cached("bird", MakeBird);
    public static AudioClip Seagull => Cached("seagull", MakeSeagull);
    public static AudioClip Crow => Cached("crow", MakeCrow);
    public static AudioClip Owl => Cached("owl", MakeOwl);
    public static AudioClip Clank => Cached("clank", MakeClank);

    // =====================================================================
    /// <summary>
    /// Döngü üretir. pure: zamana bağlı saf fonksiyon (doğal olarak döngüsel), stateful: filtre durumu olan örnekleyici.
    /// Durumlu sesler sonda başa çapraz geçişle birleştirilir (tık olmaz).
    /// </summary>
    static AudioClip Loop(string name, float length, Func<float, float> pure, Func<float, float> stateful)
    {
        int n = Mathf.RoundToInt(length * Rate);
        int fade = Rate / 2;
        var data = new float[n];
        if (stateful == null)
        {
            for (int i = 0; i < n; i++) data[i] = pure(i / (float)Rate);
        }
        else
        {
            var extra = new float[n + fade];
            for (int i = 0; i < extra.Length; i++) extra[i] = stateful(i / (float)Rate);
            for (int i = 0; i < n; i++) data[i] = extra[i];
            // Fazladan üretilen son yarım saniyeyi başa karıştır
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                data[i] = extra[n + i] * (1f - a) + data[i] * a;
            }
        }
        return Create(name, data);
    }

    static Func<float, float> WindSample(bool howl)
    {
        float lp = 0f, lp2 = 0f, bp = 0f, bpv = 0f;
        return t =>
        {
            float x = Noise();
            lp += (x - lp) * 0.02f;
            lp2 += (x - lp2) * 0.08f;
            float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.7f) + 0.15f * Mathf.Sin(t * 1.9f + 1f);
            float v = lp * 4f * gust + lp2 * 0.6f * gust * gust;
            if (howl)
            {
                // Rezonanslı uğultu: merkez frekansı yavaşça gezinir
                float f = 320f + 260f * Mathf.Sin(t * 0.45f) + 90f * Mathf.Sin(t * 1.3f);
                float w = 2f * Mathf.Sin(Mathf.PI * f / Rate);
                bp += w * bpv;
                bpv += w * (x * 0.3f - bp - 0.04f * bpv);
                v += bp * 1.5f * gust;
            }
            return v;
        };
    }

    static Func<float, float> SeaSample()
    {
        float lp = 0f, hp = 0f;
        return t =>
        {
            float x = Noise();
            lp += (x - lp) * 0.015f;
            hp += (x - hp) * 0.4f;
            // Dalgalar: ~5 sn'de bir kabaran ve köpüren
            float swell = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 5f), 2f);
            float swell2 = Mathf.Pow(Mathf.Sin(Mathf.PI * (t + 1.7f) / 3.3f), 2f) * 0.4f;
            float foam = (x - hp) * Mathf.Pow(swell, 6f) * 0.5f;
            return lp * 5f * (0.3f + swell + swell2) + foam;
        };
    }

    static float CricketSample(float t)
    {
        // İki cırcır böceği: 0.5 sn'de bir 3 vuruşluk cıvıltı
        float v = 0f;
        for (int c = 0; c < 2; c++)
        {
            float period = c == 0 ? 0.5f : 0.75f;      // 6 sn döngüye tam bölünür
            float local = (t + c * 0.21f) % period;
            if (local < 0.12f)
            {
                float pulse = Mathf.Sin(Mathf.PI * (local % 0.04f) / 0.04f);
                v += Mathf.Sin(2f * Mathf.PI * (c == 0 ? 4400f : 4900f) * t) * pulse * pulse;
            }
        }
        return v * 0.6f;
    }

    static float CicadaSample(float t)
    {
        // Ağustos böceği: yüksek frekanslı vızıltı, yavaşça kabarıp sönen
        float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 8f);
        float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 120f * t)) * 0.5f + 0.5f;
        return Mathf.Sin(2f * Mathf.PI * 6200f * t) * buzz * (0.25f + 0.75f * swell) * 0.5f
             + Mathf.Sin(2f * Mathf.PI * 7300f * t) * buzz * swell * 0.25f;
    }

    static float GeneratorSample(float t)
    {
        // 50 Hz motor uğultusu + armonikler + mekanik titreşim
        float v = Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 100f * t)
                + 0.35f * Mathf.Sin(2f * Mathf.PI * 150f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * 25f * t);
        float rattle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 12.5f * t)), 12f);
        return v * 0.4f + rattle * Noise() * 0.5f;
    }

    /// <summary>
    /// Dizel motor döngüsü: 6 silindirin patlama darbeleri (her silindirin kendi tınısı ve şiddeti),
    /// egzoz "pıt"ı, gövde/şasi gürlemesi ve hafif mekanik takırtı. Darbeler döngü boyuna tam bölünür,
    /// sona taşanlar başa eklenir: dikişsiz döngü.
    /// </summary>
    static AudioClip MakeDieselEngine()
    {
        const float length = 3f;
        const int firings = 96;                       // 32 Hz ateşleme (6 silindir, ~640 dev/dk)
        int n = Mathf.RoundToInt(length * Rate);
        var data = new float[n];
        var rand = new System.Random(4242);
        float R() => (float)(rand.NextDouble() * 2.0 - 1.0);

        // 6 silindir için darbe şablonları (0,11 sn)
        int tLen = (int)(0.11f * Rate);
        var templates = new float[6][];
        var cylAmp = new float[6];
        for (int c = 0; c < 6; c++)
        {
            var tp = new float[tLen];
            float bodyF = 70f + c * 3.5f + R() * 4f;      // gövde/egzoz borusu rezonansı
            float pipeF = 410f + R() * 60f;               // egzoz "pıt"ı
            float lp = 0f, lp2 = 0f;
            for (int j = 0; j < tLen; j++)
            {
                float t = j / (float)Rate;
                float attack = Mathf.Clamp01(t / 0.0025f);
                float nz = R();
                lp += (nz - lp) * 0.18f;                   // ~1,3 kHz altı
                lp2 += (lp - lp2) * 0.05f;
                float burst = (lp - lp2) * Mathf.Exp(-t * 55f) * 1.4f;                       // egzoz patlaması (bant)
                float body = Mathf.Sin(2f * Mathf.PI * bodyF * t) * Mathf.Exp(-t * 32f);      // tok gövde
                float pipe = Mathf.Sin(2f * Mathf.PI * pipeF * t + nz * 0.3f) * Mathf.Exp(-t * 90f) * 0.25f;
                float clatter = nz * Mathf.Exp(-t * 400f) * 0.12f;                             // enjektör/supap tıkırtısı
                tp[j] = (burst + body * 0.9f + pipe + clatter) * attack;
            }
            templates[c] = tp;
            cylAmp[c] = 0.8f + (float)rand.NextDouble() * 0.35f;   // silindirler tam eşit çalışmaz: dizelin "tık tık"ı
        }
        // Ateşleme sırası 1-5-3-6-2-4
        int[] order = { 0, 4, 2, 5, 1, 3 };
        for (int k = 0; k < firings; k++)
        {
            int c = order[k % 6];
            int start = Mathf.RoundToInt(k * (float)n / firings);
            float amp = cylAmp[c] * (0.94f + (float)rand.NextDouble() * 0.12f);
            float[] tp = templates[c];
            for (int j = 0; j < tp.Length; j++) data[(start + j) % n] += tp[j] * amp;
        }

        // Şasi gürlemesi + turbo ıslığı (dikişsiz: fazlası başa çapraz karışır)
        int fade = Rate / 2;
        var rumble = new float[n + fade];
        float a = 0f, b = 0f;
        for (int i = 0; i < rumble.Length; i++)
        {
            a += (R() - a) * 0.012f;                       // ~85 Hz altı gürleme
            b += (a - b) * 0.2f;
            rumble[i] = b * 6f;
        }
        for (int i = 0; i < n; i++)
        {
            float r = rumble[i];
            if (i < fade)
            {
                float w = i / (float)fade;
                r = rumble[n + i] * (1f - w) + r * w;
            }
            float t = i / (float)Rate;
            float whine = Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.012f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * (1f / length) * t));
            data[i] = data[i] * 0.85f + r * 0.35f + whine;
        }
        return Create("DieselEngine", data);
    }

    // =====================================================================
    static AudioClip MakeBird()
    {
        int n = (int)(Rate * 1.1f);
        var d = new float[n];
        float phase = 0f;
        for (int k = 0; k < 4; k++)
        {
            float start = k * 0.22f + (float)rng.NextDouble() * 0.05f;
            float f0 = 2800f + (float)rng.NextDouble() * 1500f, f1 = f0 + 1200f;
            for (int i = 0; i < (int)(0.12f * Rate); i++)
            {
                int idx = (int)(start * Rate) + i;
                if (idx >= n) break;
                float t = i / (float)Rate;
                float f = Mathf.Lerp(f0, f1, Mathf.Sin(t / 0.12f * Mathf.PI));
                phase += 2f * Mathf.PI * f / Rate;
                d[idx] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * t / 0.12f);
            }
        }
        return Create("Bird", d);
    }

    static AudioClip MakeSeagull()
    {
        int n = (int)(Rate * 1.4f);
        var d = new float[n];
        float phase = 0f;
        for (int k = 0; k < 2; k++)
        {
            float start = k * 0.6f;
            for (int i = 0; i < (int)(0.55f * Rate); i++)
            {
                int idx = (int)(start * Rate) + i;
                if (idx >= n) break;
                float t = i / (float)Rate;
                float f = Mathf.Lerp(1500f, 850f, t / 0.55f) * (1f + 0.03f * Mathf.Sin(t * 60f));
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.55f - t) / 0.2f);
                d[idx] += (Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase) + 0.3f * Mathf.Sin(3f * phase)) * env;
            }
        }
        return Create("Seagull", d);
    }

    static AudioClip MakeCrow()
    {
        int n = (int)(Rate * 1.3f);
        var d = new float[n];
        float lp = 0f;
        for (int k = 0; k < 3; k++)
        {
            float start = k * 0.38f;
            for (int i = 0; i < (int)(0.26f * Rate); i++)
            {
                int idx = (int)(start * Rate) + i;
                if (idx >= n) break;
                float t = i / (float)Rate;
                float x = Noise();
                lp += (x - lp) * 0.3f;
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 480f, t / 0.26f) * t));
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 6f);
                d[idx] += (buzz * 0.5f + lp * 0.8f) * env;
            }
        }
        return Create("Crow", d);
    }

    static AudioClip MakeOwl()
    {
        int n = (int)(Rate * 1.6f);
        var d = new float[n];
        float[] starts = { 0f, 0.55f, 0.8f };
        foreach (float s in starts)
        {
            for (int i = 0; i < (int)(0.4f * Rate); i++)
            {
                int idx = (int)(s * Rate) + i;
                if (idx >= n) break;
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f));
                d[idx] += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(410f, 380f, t / 0.4f) * t) * env * env;
            }
        }
        return Create("Owl", d);
    }

    static AudioClip MakeClank()
    {
        int n = (int)(Rate * 1.5f);
        var d = new float[n];
        float[] partials = { 520f, 1370f, 2290f, 3410f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float v = 0f;
            for (int p = 0; p < partials.Length; p++) v += Mathf.Sin(2f * Mathf.PI * partials[p] * t) * Mathf.Exp(-t * (3f + p * 2f)) / (p + 1);
            d[i] = v + Noise() * Mathf.Exp(-t * 60f) * 0.5f;
        }
        return Create("Clank", d);
    }

    static AudioClip Create(string name, float[] data)
    {
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = 0.9f / peak;
        for (int i = 0; i < data.Length; i++) data[i] *= gain;
        AudioClip clip = AudioClip.Create("Amb_" + name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
