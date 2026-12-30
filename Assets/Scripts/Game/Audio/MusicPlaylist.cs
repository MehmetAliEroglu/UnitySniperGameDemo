using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kayıtlı müzik listesi: Resources/Audio/Music/&lt;tema&gt;/ içindeki parçaları oyunun yoğunluğuna göre çalar.
/// Dosya adının başı hangi durumda çalacağını söyler: sakin_, gerilim_, aksiyon_. Klasöre dosya eklemek
/// ya da silmek yeterli, kod değişmez. Parçalar birbirine yumuşak geçer, aynı parça art arda gelmez.
/// </summary>
public class MusicPlaylist
{
    static readonly string[] Prefixes = { "sakin_", "gerilim_", "aksiyon_" };
    static readonly string[] ModeNames = { "SAKİN", "GERİLİM", "AKSİYON" };
    const float EndFade = 5f;          // parça bitmeden bu kadar önce sıradakine geçilir
    const float ResumeWindow = 90f;    // sakin/gerilim müziği bu süre içinde dönülürse kaldığı yerden sürer
    const float MinCombat = 18f;       // aksiyon müziği en az bu kadar çalar
    const float TensionDelay = 1f, TensionHold = 12f;

    class Deck { public AudioSource src; public float volume, target, speed; }

    readonly List<AudioClip>[] pools = { new List<AudioClip>(), new List<AudioClip>(), new List<AudioClip>() };
    readonly List<AudioClip>[] queues = { new List<AudioClip>(), new List<AudioClip>(), new List<AudioClip>() };
    readonly Deck[] decks = new Deck[4];
    readonly AudioClip[] lastClip = new AudioClip[3];
    readonly float[] lastTime = new float[3], leftAt = { -999f, -999f, -999f };
    Deck current;
    int mode = -1, forced = -1;
    float clock, modeSince, tensionFor, tensionHold;

    /// <summary>Çalan parçanın görünen adı ve ne kadar süre önce başladığı (HUD yazısı için).</summary>
    public static string NowPlaying { get; private set; } = "";
    public static float LabelTime { get; private set; }

    /// <summary>Temanın klasöründe müzik yoksa null döner (o zaman kodla üretilen katmanlar çalar).</summary>
    public static MusicPlaylist TryCreate(WorldTheme theme, GameObject host)
    {
        NowPlaying = "";
        LabelTime = 0f;
        AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio/Music/" + (theme == WorldTheme.SilentValley ? WorldTheme.Frontier : theme));   // iki büyük harita aynı parçaları paylaşır
        var list = new MusicPlaylist();
        foreach (AudioClip c in clips)
            for (int i = 0; i < 3; i++)
                if (c.name.StartsWith(Prefixes[i], System.StringComparison.OrdinalIgnoreCase)) list.pools[i].Add(c);
        if (list.pools[0].Count == 0 && list.pools[1].Count == 0 && list.pools[2].Count == 0) return null;

        for (int i = 0; i < list.decks.Length; i++)
        {
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.ignoreListenerPause = true;
            list.decks[i] = new Deck { src = src };
        }
        return list;
    }

    /// <summary>Sıradaki parça (deneme tuşu).</summary>
    public void Next() { if (mode >= 0) Play(mode, 1f, false); }

    /// <summary>Deneme: otomatik → sakin → gerilim → aksiyon → otomatik.</summary>
    public void CycleForced()
    {
        forced = forced >= 2 ? -1 : forced + 1;
        if (forced >= 0 && forced != mode) Switch(forced, 1f);
        Label(forced < 0 ? "OTOMATİK  ·  " : "SABİT  ·  ");
    }

    /// <param name="intensity">0 sakin, 1 gerilim, 2 çatışma</param>
    /// <param name="silence">Görev bitti: müziği söndür</param>
    public void Tick(float dt, int intensity, bool silence, float master, float pitch)
    {
        clock += dt;
        LabelTime -= dt;
        int want = forced >= 0 ? forced : Smooth(intensity, dt);

        if (silence)
        {
            if (current != null) FadeOut(current, 2.5f);
            current = null;
        }
        else if (want != mode) Switch(want, want == 2 ? 0.9f : mode < 0 ? 3f : 4f);
        else if (current != null && (!current.src.isPlaying || current.src.time > current.src.clip.length - EndFade)) Play(mode, EndFade, false);

        foreach (Deck d in decks)
        {
            if (d.volume <= 0f && d.target <= 0f)
            {
                if (d.src.isPlaying) d.src.Stop();
                continue;
            }
            d.volume = Mathf.MoveTowards(d.volume, d.target, dt * d.speed);
            d.src.volume = Mathf.Sin(d.volume * Mathf.PI * 0.5f) * master;   // eşit güçte geçiş: arada ses çökmez
            d.src.pitch = pitch;
        }
    }

    /// <summary>Kısa süreli şüphelerde müzik sürekli değişmesin.</summary>
    int Smooth(int intensity, float dt)
    {
        tensionFor = intensity == 1 ? tensionFor + dt : 0f;
        if (tensionFor > TensionDelay) tensionHold = TensionHold;
        else tensionHold -= dt;

        if (intensity == 2) return 2;
        if (mode == 2 && clock - modeSince < MinCombat) return 2;
        if (mode == 2 && intensity == 1) return 1;
        return tensionHold > 0f ? 1 : 0;
    }

    void Switch(int to, float fade)
    {
        if (mode >= 0 && current != null)
        {
            lastTime[mode] = current.src.time;
            leftAt[mode] = clock;
        }
        mode = to;
        modeSince = clock;
        Play(to, fade, to != 2 && clock - leftAt[to] < ResumeWindow);
    }

    void Play(int to, float fade, bool resume)
    {
        AudioClip clip = resume && lastClip[to] ? lastClip[to] : Pick(to);
        if (!clip) { if (current != null) FadeOut(current, fade); current = null; return; }

        Deck next = null;
        foreach (Deck d in decks)
            if (d != current && (next == null || d.volume < next.volume)) next = d;
        if (current != null) FadeOut(current, fade);

        next.src.Stop();
        next.src.clip = clip;
        next.volume = 0f;
        next.target = 1f;
        next.speed = 1f / Mathf.Max(0.05f, fade);
        next.src.volume = 0f;
        next.src.time = resume && lastTime[to] < clip.length - EndFade * 2f ? lastTime[to] : 0f;
        next.src.Play();
        current = next;
        lastClip[to] = clip;
        Label("");
    }

    static void FadeOut(Deck d, float time)
    {
        d.target = 0f;
        d.speed = 1f / Mathf.Max(0.05f, time);
    }

    /// <summary>Karıştırılmış sıradan çeker; liste bitince yeniden karışır.</summary>
    AudioClip Pick(int m)
    {
        if (pools[m].Count == 0) return null;
        List<AudioClip> q = queues[m];
        if (q.Count == 0)
        {
            q.AddRange(pools[m]);
            for (int i = q.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (q[i], q[j]) = (q[j], q[i]);
            }
            if (q.Count > 1 && q[0] == lastClip[m]) (q[0], q[q.Count - 1]) = (q[q.Count - 1], q[0]);
        }
        AudioClip c = q[0];
        q.RemoveAt(0);
        return c;
    }

    void Label(string prefix)
    {
        string title = current != null ? current.src.clip.name : "";
        int cut = title.IndexOf('_');
        if (cut > 0) title = title.Substring(cut + 1).Replace('_', ' ');
        NowPlaying = $"MÜZİK  ·  {prefix}{(mode >= 0 ? ModeNames[mode] : "")} {title}";
        LabelTime = 4f;
    }
}
