using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Hangi levelin oynandığını sahneler arası taşır ve level kilitlerini yönetir.
/// Tüm leveller aynı oyun sahnesini (GameScene) kullanır; LevelDirector dünyayı seçili levele göre kurar.
/// </summary>
public static class LevelSession
{
    public const string GameSceneName = "GameScene";
    public const string MenuSceneName = "MainMenu";
    const string UnlockAllKey = "unlock_all_levels";

    /// <summary>Ekipman: susturucu (cephanelikten satın alınıp takılır).</summary>
    public static bool UseSuppressor
    {
        get => Progression.SuppressorEquipped;
        set => Progression.SuppressorEquipped = value;
    }

    public static int CurrentIndex { get; private set; }
    /// <summary>Hayatta kalma modu oynanıyor mu? (Tekrar oyna da aynı modda kalır.)</summary>
    public static bool IsSurvival { get; private set; }
    /// <summary>Atış poligonu / serbest mod oynanıyor mu?</summary>
    public static bool IsSandbox { get; private set; }
    /// <summary>Açık arazi oynanıyor mu? (Tekrar oyna aynı haritayı açar.)</summary>
    public static bool IsFrontier { get; private set; }
    static LevelInfo frontier;
    public static LevelInfo Current => IsFrontier ? frontier : IsSandbox ? LevelCatalog.Range : IsSurvival ? LevelCatalog.Survival : LevelCatalog.Get(CurrentIndex);
    public static bool HasNext => !IsFrontier && !IsSurvival && !IsSandbox && CurrentIndex + 1 < LevelCatalog.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        CurrentIndex = 0;
        IsSurvival = false;
        IsSandbox = false;
        IsFrontier = false;
    }

    public static void PlaySurvival()
    {
        IsSurvival = true;
        IsSandbox = false;
        IsFrontier = false;
        LoadScene(GameSceneName);
    }

    public static void PlaySandbox()
    {
        IsSandbox = true;
        IsSurvival = false;
        IsFrontier = false;
        LoadScene(GameSceneName);
    }

    /// <summary>Açık araziyi verilen haritayla açar. Aynı seed hep aynı haritadır.</summary>
    public static void PlayFrontier(int seed)
    {
        IsFrontier = true;
        IsSandbox = false;
        IsSurvival = false;
        frontier = LevelCatalog.Frontier(seed);
        LoadScene(GameSceneName);
    }

    public static bool UnlockAll
    {
        get => PlayerPrefs.GetInt(UnlockAllKey, 0) == 1;
        set { PlayerPrefs.SetInt(UnlockAllKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>Level açık mı? İlk level hep açık; diğerleri bir önceki tamamlanınca açılır.</summary>
    public static bool IsUnlocked(int index)
    {
        if (index <= 0 || UnlockAll) return true;
        return LevelProgress.IsCompleted(LevelCatalog.Get(index - 1).id);
    }

    public static void Play(int index)
    {
        IsSurvival = false;
        IsSandbox = false;
        IsFrontier = false;
        CurrentIndex = Mathf.Clamp(index, 0, LevelCatalog.Count - 1);
        LoadScene(GameSceneName);
    }

    public static void PlayNext()
    {
        if (HasNext) Play(CurrentIndex + 1);
    }

    public static void Restart() => LoadScene(GameSceneName);
    public static void GoToMenu() => LoadScene(MenuSceneName);

    static void LoadScene(string sceneName)
    {
        GameTime.SetPaused(false);
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>Tüm yıldızları ve kilitleri sıfırla.</summary>
    public static void ResetProgress()
    {
        foreach (LevelInfo level in LevelCatalog.Levels) LevelProgress.ResetLevel(level.id);
        UnlockAll = false;
    }
}
