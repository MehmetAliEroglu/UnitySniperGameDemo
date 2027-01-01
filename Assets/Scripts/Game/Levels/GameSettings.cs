using UnityEngine;

/// <summary>Oyuncu ayarları (kalıcı). Ana menüden değiştirilir, oyun sahnesinde oyuncuya uygulanır.</summary>
public static class GameSettings
{
    const string SensKey = "settings_sensitivity";
    const string VehicleSensKey = "settings_vehicle_sensitivity";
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

    /// <summary>Araç içi kamera hassasiyeti; yaya ve dürbün hassasiyetinden bağımsızdır.</summary>
    public static float VehicleSensitivity
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(VehicleSensKey, Roaming.DriveTuning.View.Default), Roaming.DriveTuning.View.Min, Roaming.DriveTuning.View.Max);
        set => PlayerPrefs.SetFloat(VehicleSensKey, Mathf.Clamp(value, Roaming.DriveTuning.View.Min, Roaming.DriveTuning.View.Max));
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

    public static bool InvertY
    {
        get => PlayerPrefs.GetInt(InvertKey, 0) == 1;
        set => PlayerPrefs.SetInt(InvertKey, value ? 1 : 0);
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
