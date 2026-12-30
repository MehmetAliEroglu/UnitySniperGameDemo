using UnityEngine;

/// <summary>Oyuncu ayarları (kalıcı). Ana menüden değiştirilir, oyun sahnesinde oyuncuya uygulanır.</summary>
public static class GameSettings
{
    const string SensKey = "settings_sensitivity";
    const string FovKey = "settings_fov";
    const string VolumeKey = "settings_volume";
    const string InvertKey = "settings_invert";
    const string MusicKey = "settings_music";

    /// <summary>Müzik seviyesi (ana ses seviyesinin üstüne çarpan).</summary>
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.7f);
        set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
    }

    public const float DefaultSensitivity = 2f;
    public const float DefaultFov = 69f;

    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat(SensKey, DefaultSensitivity);
        set => PlayerPrefs.SetFloat(SensKey, Mathf.Clamp(value, 0.2f, 8f));
    }

    public static float Fov
    {
        get => PlayerPrefs.GetFloat(FovKey, DefaultFov);
        set => PlayerPrefs.SetFloat(FovKey, Mathf.Clamp(value, 50f, 95f));
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            AudioListener.volume = Mathf.Clamp01(value);
        }
    }

    /// <summary>Kan efektleri (sıçrama ve izler). Kapalıysa vuruşta gri toz görünür.</summary>
    public static bool BloodEffects
    {
        get => PlayerPrefs.GetInt("settings_blood", 1) == 1;
        set => PlayerPrefs.SetInt("settings_blood", value ? 1 : 0);
    }

    public static bool InvertY
    {
        get => PlayerPrefs.GetInt(InvertKey, 0) == 1;
        set => PlayerPrefs.SetInt(InvertKey, value ? 1 : 0);
    }

    // ---- Oyun kolu ----
    /// <summary>Kol dönüş hızı çarpanı.</summary>
    public static float PadSensitivity
    {
        get => PlayerPrefs.GetFloat("settings_pad_sens", 1f);
        set => PlayerPrefs.SetFloat("settings_pad_sens", Mathf.Clamp(value, 0.3f, 2.5f));
    }

    /// <summary>Kolla nişan alırken düşmanın üstünde dönüş yavaşlasın.</summary>
    public static bool AimAssist
    {
        get => PlayerPrefs.GetInt("settings_pad_assist", 1) == 1;
        set => PlayerPrefs.SetInt("settings_pad_assist", value ? 1 : 0);
    }

    public static bool Vibration
    {
        get => PlayerPrefs.GetInt("settings_pad_rumble", 1) == 1;
        set => PlayerPrefs.SetInt("settings_pad_rumble", value ? 1 : 0);
    }

    public static void Save() => PlayerPrefs.Save();

    /// <summary>Ayarları oyuncuya uygular.</summary>
    public static void ApplyTo(FixedControllerPro player)
    {
        AudioListener.volume = Volume;
        if (!player) return;
        player.mouseSensitivity = Sensitivity;
        player.fov = Fov;
        player.invertCamera = InvertY;
    }
}
