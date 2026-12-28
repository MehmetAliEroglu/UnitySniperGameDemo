using UnityEngine;

/// <summary>
/// Dinamik müzik. Üç katman (gizlilik, gerilim, çatışma) senkron çalar; oyunun durumuna göre karışır:
/// - Gizlilik: kimse bir şeyden şüphelenmiyor
/// - Gerilim: bir asker şüpheleniyor / tetikte / ceset buldu
/// - Çatışma: alarm, ateş eden asker ya da nişan alan keskin nişancı (bittikten sonra 8 sn daha sürer)
/// Temanın kayıtlı müziği varsa (Resources/Audio/Music/) katmanların yerine o liste çalar: bkz. MusicPlaylist.
/// Ağır çekimde perde düşer, duraklatınca kısılır, görev bitince kapanış akoru çalar.
/// </summary>
public class MusicDirector : MonoBehaviour
{
    const float CombatHoldTime = 8f;

    readonly AudioSource[] layers = new AudioSource[3];
    readonly float[] volumes = new float[3];
    AudioSource stingerSource;
    MusicSynth.Style style;
    MusicPlaylist playlist;
    bool menuMode, ended;
    float combatHold;
    int intensity;

    /// <summary>Şu anki yoğunluk: 0 gizlilik, 1 gerilim, 2 çatışma.</summary>
    public int Intensity => intensity;

    public static MusicDirector Create(WorldTheme theme, bool menu)
    {
        foreach (MusicDirector old in FindObjectsByType<MusicDirector>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        var go = new GameObject("Music");
        var m = go.AddComponent<MusicDirector>();
        m.style = MusicSynth.ForTheme(theme);
        m.menuMode = menu;
        if (!menu) m.playlist = MusicPlaylist.TryCreate(theme, go);
        m.Build();
        return m;
    }

    void Build()
    {
        double startAt = AudioSettings.dspTime + 0.15;
        for (int i = 0; i < layers.Length && playlist == null; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = MusicSynth.Layer(style, i);
            src.loop = true;
            src.volume = 0f;
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.ignoreListenerPause = true;
            src.PlayScheduled(startAt);   // hepsi aynı anda → katmanlar senkron kalır
            layers[i] = src;
        }
        stingerSource = gameObject.AddComponent<AudioSource>();
        stingerSource.spatialBlend = 0f;
        stingerSource.playOnAwake = false;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        int target = menuMode ? 0 : ComputeIntensity(dt);
        intensity = target;

        // Hedef karışım
        float[] mix = target switch
        {
            2 => new[] { 0.35f, 0.55f, 1f },
            1 => new[] { 0.6f, 0.9f, 0f },
            _ => new[] { 1f, 0f, 0f }
        };
        if (menuMode) mix = new[] { 0.85f, 0.18f, 0f };

        // Görev bitti: müziği söndür, kapanış akorunu bir kez çal
        MissionManager mission = MissionManager.Instance;
        if (!menuMode && mission && !mission.IsPlaying)
        {
            mix = new[] { 0f, 0f, 0f };
            if (!ended)
            {
                ended = true;
                stingerSource.clip = MusicSynth.Stinger(style, mission.State == MissionManager.MissionState.Success);
                stingerSource.volume = Master * 0.9f;
                stingerSource.Play();
            }
        }

        float duck = GameTime.Paused && !ended ? 0.35f : 1f;
        float pitch = GameTime.Paused ? 1f : Mathf.Lerp(0.7f, 1f, Mathf.Sqrt(Mathf.Clamp01(Time.timeScale)));

        if (playlist != null)
        {
            // Deneme tuşları: N sıradaki parça, Shift+N türü sabitle (sakin / gerilim / aksiyon / otomatik)
            if (!GameTime.Paused && !ended && Input.GetKeyDown(KeyCode.N))
            {
                if (Input.GetKey(KeyCode.LeftShift)) playlist.CycleForced();
                else playlist.Next();
            }
            playlist.Tick(dt, target, ended, Master * duck, pitch);
            return;
        }

        for (int i = 0; i < layers.Length; i++)
        {
            // Çatışmaya hızlı gir, yavaş çık
            float speed = mix[i] > volumes[i] ? (i == 2 ? 2.5f : 0.8f) : (ended ? 0.4f : 0.25f);
            volumes[i] = Mathf.MoveTowards(volumes[i], mix[i], dt * speed);
            layers[i].volume = volumes[i] * Master * duck;
            layers[i].pitch = pitch;
        }
    }

    static float Master => GameSettings.MusicVolume * 0.6f;

    int ComputeIntensity(float dt)
    {
        bool combat = GameEvents.AlarmActive;
        bool tension = false;
        foreach (SoldierBrain s in SoldierBrain.All)
        {
            if (s.CurrentState == SoldierBrain.State.Combat || s.IsAimingAtPlayer) { combat = true; break; }
            if (s.CurrentState != SoldierBrain.State.Patrol || s.Awareness > 0.3f || s.WitnessProgress > 0f) tension = true;
        }
        foreach (Searchlight l in Searchlight.All) if (l.Awareness > 0.2f) tension = true;

        if (combat) combatHold = CombatHoldTime;
        else combatHold = Mathf.Max(0f, combatHold - dt);

        if (combatHold > 0f) return 2;
        return tension ? 1 : 0;
    }
}
