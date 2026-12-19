using UnityEngine;

/// <summary>Level ilerlemesini (en iyi yıldız sayısı) kalıcı olarak saklar.</summary>
public static class LevelProgress
{
    const string Prefix = "level_stars_";

    public static int GetBestStars(string levelId) => PlayerPrefs.GetInt(Prefix + levelId, 0);
    public static bool IsCompleted(string levelId) => GetBestStars(levelId) > 0;

    /// <summary>Yeni sonuç öncekinden iyiyse kaydeder. Yeni rekorsa true döner.</summary>
    public static bool SubmitStars(string levelId, int stars)
    {
        if (string.IsNullOrEmpty(levelId) || stars <= GetBestStars(levelId)) return false;
        PlayerPrefs.SetInt(Prefix + levelId, stars);
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetLevel(string levelId) => PlayerPrefs.DeleteKey(Prefix + levelId);
}
