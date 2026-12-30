using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kodla müzik üretir (projede müzik dosyası yok). Her tema için aynı tempo ve uzunlukta 3 katman:
/// 0 = gizlilik (akor dokusu + arpej), 1 = gerilim (nabız bas, tik tak, kalp atışı), 2 = çatışma (davul, yaylı ostinato, nefesli vuruş).
/// Katmanlar birlikte çalınıp ses seviyeleriyle karıştırılır (dikey katmanlama). Döngüler kesintisizdir.
/// </summary>
public static class MusicSynth
{
    const int Rate = 44100;

    public struct Style
    {
        public string name;
        public float rootHz;
        /// <summary>Dizinin yarım ses aralıkları (7 nota).</summary>
        public int[] scale;
        /// <summary>Her ölçünün akor kökü (dizi derecesi, 4 ölçü).</summary>
        public int[] progression;
        public float bpm;
        /// <summary>0-1: genel parlaklık (alçak geçiren filtre).</summary>
        public float brightness;
        public bool arp;
    }

    static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
    static readonly int[] Phrygian = { 0, 1, 4, 5, 7, 8, 10 };   // çöl: doğu esintili (Hicaz benzeri)
    static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };

    public static Style ForTheme(WorldTheme theme) => theme switch
    {
        WorldTheme.Desert => new Style { name = "desert", rootHz = 146.83f, scale = Phrygian, progression = new[] { 0, 1, 0, 6 }, bpm = 92f, brightness = 0.55f, arp = true },
        WorldTheme.Snow => new Style { name = "snow", rootHz = 164.81f, scale = Minor, progression = new[] { 0, 5, 3, 4 }, bpm = 84f, brightness = 0.35f, arp = true },
        WorldTheme.Harbor => new Style { name = "harbor", rootHz = 130.81f, scale = Dorian, progression = new[] { 0, 6, 5, 6 }, bpm = 96f, brightness = 0.5f, arp = true },
        WorldTheme.Range => new Style { name = "range", rootHz = 130.81f, scale = Dorian, progression = new[] { 0, 3, 4, 3 }, bpm = 84f, brightness = 0.45f, arp = true },
        WorldTheme.Frontier or WorldTheme.SilentValley => new Style { name = "frontier", rootHz = 110f, scale = Minor, progression = new[] { 0, 3, 5, 4 }, bpm = 76f, brightness = 0.3f, arp = false },
        WorldTheme.Survival => new Style { name = "survival", rootHz = 98f, scale = Minor, progression = new[] { 0, 5, 3, 6 }, bpm = 112f, brightness = 0.4f, arp = true },
        WorldTheme.Canyon => new Style { name = "canyon", rootHz = 138.59f, scale = Phrygian, progression = new[] { 0, 1, 6, 0 }, bpm = 104f, brightness = 0.5f, arp = true },
        WorldTheme.NightBase => new Style { name = "night", rootHz = 92.5f, scale = Minor, progression = new[] { 0, 5, 1, 4 }, bpm = 100f, brightness = 0.3f, arp = false },
        _ => new Style { name = "training", rootHz = 110f, scale = Minor, progression = new[] { 0, 5, 2, 6 }, bpm = 96f, brightness = 0.5f, arp = true },
    };

    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static readonly Dictionary<int, float[]> plucks = new Dictionary<int, float[]>();

    /// <summary>Katmanı üretir (önbellekli). layer: 0 gizlilik, 1 gerilim, 2 çatışma.</summary>
    public static AudioClip Layer(Style s, int layer)
    {
        string key = s.name + "_" + layer;
        if (cache.TryGetValue(key, out AudioClip c) && c) return c;

        float beat = 60f / s.bpm;
        float bar = beat * 4f;
        var buf = new float[Mathf.RoundToInt(Rate * bar * 4f)];
        var rng = new System.Random(key.GetHashCode());

        switch (layer)
        {
            case 0: RenderCalm(buf, s, beat, bar, rng); break;
            case 1: RenderTension(buf, s, beat, bar, rng); break;
            default: RenderCombat(buf, s, beat, bar, rng); break;
        }

        LowpassLoop(buf, Mathf.Lerp(0.08f, 0.45f, s.brightness) * (layer == 2 ? 1.6f : 1f));
        c = Create($"Music_{key}", buf);
        cache[key] = c;
        return c;
    }

    /// <summary>Görev sonu kapanış akoru (döngü değil).</summary>
    public static AudioClip Stinger(Style s, bool success)
    {
        string key = s.name + (success ? "_win" : "_lose");
        if (cache.TryGetValue(key, out AudioClip c) && c) return c;

        int n = Rate * 4;
        var buf = new float[n];
        int[] chord = success ? new[] { 0, 4, 7, 12, 16 } : new[] { 0, 3, 6, 12, 15 };
        float root = s.rootHz * (success ? 1f : 0.5f);
        for (int k = 0; k < chord.Length; k++)
        {
            float f = root * Mathf.Pow(2f, chord[k] / 12f);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float glide = success ? 1f : 1f - 0.04f * Mathf.Clamp01(t / 3f);
                phase += 2f * Mathf.PI * f * glide / Rate;
                float env = Mathf.Clamp01(t / 0.6f) * Mathf.Exp(-Mathf.Max(0f, t - 1.2f) * 1.2f);
                buf[i] += (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 3f)) * env * 0.2f;
            }
        }
        c = Create($"Stinger_{key}", buf);
        cache[key] = c;
        return c;
    }

    // =====================================================================
    #region Katmanlar
    static void RenderCalm(float[] buf, Style s, float beat, float bar, System.Random rng)
    {
        for (int b = 0; b < 4; b++)
        {
            int degree = s.progression[b];
            float start = b * bar;
            // Akor dokusu: üçlü + alt oktav kök, ölçüler arası yumuşak geçiş
            foreach (int d in new[] { degree, degree + 2, degree + 4 })
                Pad(buf, Freq(s, d, 0), start - 0.35f, bar + 0.7f, 0.11f);
            Pad(buf, Freq(s, degree, -1), start - 0.35f, bar + 0.7f, 0.14f);

            if (s.arp)
            {
                // Tıngırdatılan arpej: sekizlik notalar, akor sesleri arasında gezinir
                int[] pattern = { 0, 2, 4, 2, 7, 4, 2, 4 };
                for (int k = 0; k < 8; k++)
                {
                    if (rng.NextDouble() < 0.18) continue; // nefes payı
                    float f = Freq(s, degree + pattern[k], 1);
                    Pluck(buf, f, start + k * beat * 0.5f, 0.09f);
                }
            }
        }
        // Hafif "hava" (rüzgâr gibi doku)
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.01f;
            buf[i] += lp * 0.12f;
        }
    }

    static void RenderTension(float[] buf, Style s, float beat, float bar, System.Random rng)
    {
        for (int b = 0; b < 4; b++)
        {
            int degree = s.progression[b];
            float start = b * bar;
            float bass = Freq(s, degree, -1);
            Pad(buf, bass * 0.5f, start - 0.2f, bar + 0.4f, 0.12f);   // alçak drone

            for (int k = 0; k < 8; k++)                                 // sekizlik nabız bas
                Tone(buf, bass, start + k * beat * 0.5f, beat * 0.45f, k % 2 == 0 ? 0.32f : 0.2f, 9f, 2);

            for (int k = 0; k < 16; k++)                                // tik tak
                Noise(buf, start + k * beat * 0.25f, 0.05f, k % 4 == 0 ? 0.1f : 0.05f, 90f, true, rng);

            Kick(buf, start, 0.45f, 0.8f);                              // kalp atışı (lub-dub)
            Kick(buf, start + beat * 0.45f, 0.3f, 0.8f);
        }
    }

    static void RenderCombat(float[] buf, Style s, float beat, float bar, System.Random rng)
    {
        float[] kicks = { 0f, 0.75f, 2f, 2.5f };
        for (int b = 0; b < 4; b++)
        {
            int degree = s.progression[b];
            float start = b * bar;

            foreach (float k in kicks) Kick(buf, start + k * beat, 0.6f, 1f);
            Snare(buf, start + beat, 0.35f, rng);
            Snare(buf, start + beat * 3f, 0.35f, rng);
            if (b == 3)
            {
                float[] toms = { 190f, 160f, 130f, 105f };
                for (int t = 0; t < 4; t++) Tom(buf, toms[t], start + beat * (2f + t * 0.5f), 0.4f);
            }

            // Yaylı ostinato: on altılıklar, kök ve beşli
            float root = Freq(s, degree, 1), fifth = Freq(s, degree + 4, 1);
            for (int k = 0; k < 16; k++)
                Tone(buf, k % 4 == 3 ? fifth : root, start + k * beat * 0.25f, beat * 0.22f, k % 4 == 0 ? 0.14f : 0.09f, 14f, 5);

            // Nefesli vuruş (ölçü başı akor)
            foreach (int d in new[] { degree, degree + 2, degree + 4 })
                Tone(buf, Freq(s, d, 0), start, 0.9f, 0.12f, 3f, 6);
            Pad(buf, Freq(s, degree, -1) * 0.5f, start - 0.1f, bar + 0.2f, 0.12f);
        }
    }
    #endregion

    // =====================================================================
    #region Enstrümanlar (döngü sınırında başa sarar → kesintisiz)
    static float Freq(Style s, int degree, int octave)
    {
        int idx = ((degree % 7) + 7) % 7;
        int oct = (degree - idx) / 7 + octave;
        return s.rootHz * Mathf.Pow(2f, (s.scale[idx] + 12 * oct) / 12f);
    }

    static void Add(float[] buf, int index, float v)
    {
        int n = buf.Length;
        index %= n;
        if (index < 0) index += n;
        buf[index] += v;
    }

    /// <summary>Yumuşak akor sesi: iki hafif detune ses, yavaş giriş ve çıkış.</summary>
    static void Pad(float[] buf, float f, float start, float length, float amp)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(length * Rate);
        float p1 = 0f, p2 = 0f;
        float w1 = 2f * Mathf.PI * f / Rate, w2 = w1 * 1.004f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Clamp01(t / 0.45f) * Mathf.Clamp01((length - t) / 0.55f);
            p1 += w1; p2 += w2;
            float v = Mathf.Sin(p1) + 0.3f * Mathf.Sin(2f * p1) + Mathf.Sin(p2) * 0.8f + 0.12f * Mathf.Sin(3f * p2);
            Add(buf, s0 + i, v * env * amp * 0.5f);
        }
    }

    /// <summary>Kısa ton: harmonics kadar armonik (zengin = testere dişi benzeri), üstel sönüm.</summary>
    static void Tone(float[] buf, float f, float start, float length, float amp, float decay, int harmonics)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(length * Rate);
        float w = 2f * Mathf.PI * f / Rate;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * decay) * Mathf.Clamp01((length - t) / 0.02f);
            float v = 0f;
            for (int h = 1; h <= harmonics; h++) v += Mathf.Sin(w * i * h) / h;
            Add(buf, s0 + i, v * env * amp);
        }
    }

    /// <summary>Karplus-Strong tel sesi (gitar/ud benzeri).</summary>
    static void Pluck(float[] buf, float f, float start, float amp)
    {
        int key = Mathf.RoundToInt(f * 10f);
        if (!plucks.TryGetValue(key, out float[] p))
        {
            int n = Rate;
            p = new float[n];
            int period = Mathf.Max(2, Mathf.RoundToInt(Rate / f));
            var line = new float[period];
            var r = new System.Random(key);
            float prev = 0f;
            for (int i = 0; i < period; i++) { float x = (float)r.NextDouble() * 2f - 1f; prev = prev * 0.5f + x * 0.5f; line[i] = prev; }
            for (int i = 0; i < n; i++)
            {
                int a = i % period, b = (i + 1) % period;
                p[i] = line[a];
                line[a] = 0.5f * (line[a] + line[b]) * 0.996f;
            }
            plucks[key] = p;
        }
        int s0 = Mathf.RoundToInt(start * Rate);
        for (int i = 0; i < p.Length; i++) Add(buf, s0 + i, p[i] * amp);
    }

    static void Kick(float[] buf, float start, float amp, float length)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(0.35f * length * Rate);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.12f));
            phase += 2f * Mathf.PI * f / Rate;
            Add(buf, s0 + i, Mathf.Sin(phase) * Mathf.Exp(-t * 9f) * amp);
        }
    }

    static void Snare(float[] buf, float start, float amp, System.Random rng)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(0.25f * Rate);
        float lp = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float x = (float)rng.NextDouble() * 2f - 1f;
            lp += (x - lp) * 0.5f;
            float v = (x - lp * 0.6f) * Mathf.Exp(-t * 18f) + Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 25f) * 0.6f;
            Add(buf, s0 + i, v * amp);
        }
    }

    static void Tom(float[] buf, float f, float start, float amp)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(0.35f * Rate);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            phase += 2f * Mathf.PI * f * (1f - 0.25f * Mathf.Clamp01(t / 0.2f)) / Rate;
            Add(buf, s0 + i, Mathf.Sin(phase) * Mathf.Exp(-t * 10f) * amp);
        }
    }

    static void Noise(float[] buf, float start, float length, float amp, float decay, bool highpass, System.Random rng)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(length * Rate);
        float lp = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float x = (float)rng.NextDouble() * 2f - 1f;
            lp += (x - lp) * 0.3f;
            Add(buf, s0 + i, (highpass ? x - lp : lp) * Mathf.Exp(-t * decay) * amp);
        }
    }

    /// <summary>Döngüye uygun alçak geçiren filtre: iki tur çalışır, böylece başta tık olmaz.</summary>
    static void LowpassLoop(float[] buf, float a)
    {
        a = Mathf.Clamp(a, 0.01f, 1f);
        float y = 0f;
        for (int i = 0; i < buf.Length; i++) y += (buf[i] - y) * a;     // durum ısınır
        for (int i = 0; i < buf.Length; i++) { y += (buf[i] - y) * a; buf[i] = y; }
    }
    #endregion

    static AudioClip Create(string name, float[] data)
    {
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = 0.9f / peak;
        for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i] * gain * 1.1f);
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
