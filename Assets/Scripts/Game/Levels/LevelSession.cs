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
    /// <summary>Oyuncunun kendi kurduğu dünya oynanıyor (Dünya Kurucu).</summary>
    public static bool IsOwnWorld => ownInfo != null;
    static LevelInfo ownInfo;
    static string ownScene;
    public static LevelInfo Current => ownInfo != null ? ownInfo : OperationSession.Active ? OperationSession.Info : IsSandbox ? LevelCatalog.Range : IsSurvival ? LevelCatalog.Survival : LevelCatalog.Get(CurrentIndex);
    public static bool HasNext => !IsOwnWorld && !OperationSession.Active && !IsSurvival && !IsSandbox && CurrentIndex + 1 < LevelCatalog.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        OperationSession.Clear();
        CurrentIndex = 0;
        IsSurvival = false;
        IsSandbox = false;
        LeaveOwnWorld();
    }

    /// <summary>KitWorld çağırır: kendi sahnesi açıldı, GameScene üstüne yüklenecek.</summary>
    public static void EnterOwnWorld(LevelInfo info, string scenePath)
    {
        OperationSession.Clear();
        IsSurvival = IsSandbox = false;
        ownInfo = info;
        ownScene = scenePath;
        GameTime.SetPaused(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void LeaveOwnWorld()
    {
        ownInfo = null;
        ownScene = null;
    }

    /// <summary>Menüden ya da "Yeniden başla" ile: kullanıcının sahnesini yükler, gerisini KitWorld yapar.</summary>
    public static void PlayOwnWorld(string scenePath)
    {
        GameTime.SetPaused(false);
        if (KitWorld.Loader != null && KitWorld.Loader(scenePath)) return;
        SceneManager.LoadScene(scenePath);
    }

    public static void PlaySurvival()
    {
        LeaveOwnWorld();
        OperationSession.Clear();
        IsSurvival = true;
        IsSandbox = false;
        LoadScene(GameSceneName);
    }

    public static void PlaySandbox()
    {
        LeaveOwnWorld();
        OperationSession.Clear();
        IsSandbox = true;
        IsSurvival = false;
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
        LeaveOwnWorld();
        OperationSession.Clear();
        IsSurvival = false;
        IsSandbox = false;
        CurrentIndex = Mathf.Clamp(index, 0, LevelCatalog.Count - 1);
        LoadScene(GameSceneName);
    }

    public static void PlayOperation(Operations.Land layout)
    {
        LeaveOwnWorld();
        IsSurvival = IsSandbox = false;
        OperationSession.Select(layout);
        LoadScene(GameSceneName);
    }

    public static void PlayNext()
    {
        if (HasNext) Play(CurrentIndex + 1);
    }

    public static void Restart()
    {
        if (IsOwnWorld) PlayOwnWorld(ownScene);
        else LoadScene(GameSceneName);
    }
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
