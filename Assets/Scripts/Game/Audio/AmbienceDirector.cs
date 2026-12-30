using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dünyaya özel ortam sesleri: sürekli döngüler (rüzgâr şiddete göre, dalga, böcekler) ve dinleyicinin
/// çevresinde rastgele konumlarda tek seferlik sesler (kuş, martı, karga, baykuş, metal tıngırtısı).
/// Gece üssünde jeneratör uğultusu üssün içinde konumludur (yaklaştıkça artar).
/// </summary>
public class AmbienceDirector : MonoBehaviour
{
    class OneShot
    {
        public AudioClip clip;
        public Vector2 interval;
        public float volume;
        public float next;
    }

    AudioSource wind;
    readonly List<(AudioSource src, float volume)> beds = new List<(AudioSource, float)>();
    readonly List<OneShot> oneShots = new List<OneShot>();

    public static AmbienceDirector Create(WorldTheme theme, Vector3? generatorPosition)
    {
        foreach (AmbienceDirector old in FindObjectsByType<AmbienceDirector>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        var go = new GameObject("Ambience");
        var a = go.AddComponent<AmbienceDirector>();
        a.Build(theme, generatorPosition);
        return a;
    }

    void Build(WorldTheme theme, Vector3? generatorPosition)
    {
        wind = Bed(theme == WorldTheme.Snow ? AmbienceSynth.WindHowl : AmbienceSynth.Wind, 0f);

        switch (theme)
        {
            case WorldTheme.Desert:
                beds.Add((Bed(AmbienceSynth.Cicadas, 0.12f), 0.12f));
                AddShot(AmbienceSynth.Crow, 14f, 28f, 0.5f);
                break;
            case WorldTheme.Snow:
                AddShot(AmbienceSynth.Crow, 10f, 22f, 0.55f);
                break;
            case WorldTheme.Frontier:
            case WorldTheme.SilentValley:
                AddShot(AmbienceSynth.Crow, 16f, 34f, 0.4f);
                AddShot(AmbienceSynth.Bird, 9f, 22f, 0.3f);
                break;
            case WorldTheme.Survival:
                AddShot(AmbienceSynth.Crow, 8f, 18f, 0.5f);
                break;
            case WorldTheme.Canyon:
                AddShot(AmbienceSynth.Crow, 9f, 20f, 0.5f);
                AddShot(AmbienceSynth.Bird, 12f, 26f, 0.3f);
                break;
            case WorldTheme.Harbor:
                beds.Add((Bed(AmbienceSynth.Sea, 0.45f), 0.45f));
                AddShot(AmbienceSynth.Seagull, 4f, 10f, 0.6f);
                AddShot(AmbienceSynth.Clank, 8f, 18f, 0.5f);
                break;
            case WorldTheme.NightBase:
                beds.Add((Bed(AmbienceSynth.Crickets, 0.18f), 0.18f));
                AddShot(AmbienceSynth.Owl, 12f, 26f, 0.55f);
                if (generatorPosition.HasValue)
                {
                    // Konumlu jeneratör: üsse yaklaştıkça duyulur
                    var gen = new GameObject("GeneratorHum");
                    gen.transform.SetParent(transform, false);
                    gen.transform.position = generatorPosition.Value;
                    var src = gen.AddComponent<AudioSource>();
                    src.clip = AmbienceSynth.Generator;
                    src.loop = true;
                    src.spatialBlend = 1f;
                    src.rolloffMode = AudioRolloffMode.Linear;
                    src.minDistance = 8f;
                    src.maxDistance = 120f;
                    src.volume = 0.6f;
                    src.Play();
                }
                break;
            default:
                AddShot(AmbienceSynth.Bird, 3f, 8f, 0.45f);
                break;
        }
    }

    AudioSource Bed(AudioClip clip, float volume)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.volume = volume;
        src.spatialBlend = 0f;
        src.time = Random.Range(0f, clip.length * 0.9f);
        src.Play();
        return src;
    }

    void AddShot(AudioClip clip, float min, float max, float volume)
    {
        oneShots.Add(new OneShot { clip = clip, interval = new Vector2(min, max), volume = volume, next = Time.time + Random.Range(min * 0.3f, max) });
    }

    void Update()
    {
        bool paused = GameTime.Paused;
        float pitch = paused ? 1f : Mathf.Lerp(0.6f, 1f, Mathf.Sqrt(Mathf.Clamp01(Time.timeScale)));

        // Rüzgâr: gerçek rüzgâr şiddetiyle
        float windVolume = Mathf.Clamp01(0.08f + Wind.Speed / 9f) * 0.55f;
        wind.volume = Mathf.MoveTowards(wind.volume, paused ? windVolume * 0.4f : windVolume, Time.unscaledDeltaTime * 0.5f);
        wind.pitch = pitch * Mathf.Lerp(0.9f, 1.15f, Mathf.Clamp01(Wind.Speed / 8f));
        foreach (var (src, volume) in beds)
        {
            src.volume = paused ? volume * 0.4f : volume;
            src.pitch = pitch;
        }

        if (paused) return;
        Transform listener = Listener();
        if (!listener) return;

        foreach (OneShot s in oneShots)
        {
            if (Time.time < s.next) continue;
            s.next = Time.time + Random.Range(s.interval.x, s.interval.y);
            Vector2 c = Random.insideUnitCircle.normalized * Random.Range(25f, 70f);
            Vector3 pos = listener.position + new Vector3(c.x, Random.Range(2f, 12f), c.y);
            Sfx.Play3D(s.clip, pos, s.volume, 10f, 140f);
        }
    }

    static Transform Listener()
    {
        AudioListener l = FindAnyObjectByType<AudioListener>();
        if (l) return l.transform;
        return Camera.main ? Camera.main.transform : null;
    }
}
