using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bir levelin görevini yönetir.
///
/// Kurulum: sahnede boş bir obje oluştur, bu bileşeni ekle, ardından aynı objeye (veya alt objelerine)
/// görev bileşenleri ekle: EliminateAllObjective, EliminateTargetsObjective, HeadshotObjective,
/// TimeLimitObjective, NoAlarmObjective, ReachZoneObjective...
///
/// Akış: brifing → oynanış → (son öldürmede mermi kamerası) → sonuç ekranı (yıldızlar, istatistik).
/// Yıldız: görev başarılı = 1 yıldız, her tamamlanan bonus görev +1 (en fazla 3).
/// </summary>
[DefaultExecutionOrder(-50)]
public class MissionManager : MonoBehaviour
{
    public enum MissionState { Playing, Success, Failed }

    public static MissionManager Instance { get; private set; }

    [Header("Görev Bilgisi")]
    [Tooltip("Kayıt anahtarı. Her level için benzersiz olmalı (örn. level_1).")]
    public string levelId = "level_1";
    public string missionTitle = "Görev";
    [TextArea(3, 6)] public string briefing;

    [Header("Akış")]
    [Tooltip("Brifing metninin ekranda kalma süresi (saniye).")]
    public float briefingDuration = 6f;
    [Tooltip("Görev bitince sonuç ekranından önce ağır çekim süresi (gerçek saniye).")]
    public float endSlowMotionTime = 1.2f;
    [Range(0.05f, 1f)] public float endSlowMotionScale = 0.3f;

    [Header("Sahneler")]
    [Tooltip("Sonraki levelin sahne adı (Build Settings'de olmalı). Boşsa buton görünmez.")]
    public string nextSceneName;
    public string mainMenuSceneName = "MainMenu";

    // ---- Durum ----
    public MissionState State { get; private set; } = MissionState.Playing;
    public bool IsPlaying => State == MissionState.Playing;
    public IReadOnlyList<Objective> Objectives => objectives;
    public float ElapsedTime { get; private set; }
    public int Stars { get; private set; }
    public bool IsNewBest { get; private set; }
    public string FailReason { get; private set; }

    // ---- İstatistik ----
    public int Kills { get; private set; }
    public int Headshots { get; private set; }
    public int ShotsFired { get; private set; }
    public int EnemyHits { get; private set; }
    public MissionRecord Record { get; private set; }
    public int SuccessfulShots => Record != null ? Record.EnemyShots : Mathf.Min(ShotsFired, EnemyHits);
    public float Accuracy => ShotsFired > 0 ? Mathf.Clamp01((float)SuccessfulShots / ShotsFired) : 0f;
    public int Score { get; private set; }
    /// <summary>Bu görevden kazanılan kredi (cephanelikte harcanır).</summary>
    public int CreditsEarned { get; private set; }
    public float LongestShot { get; private set; }
    /// <summary>Görev sonu bonusları (sonuç ekranında gösterilir).</summary>
    public readonly List<(string label, int points)> EndBonuses = new List<(string, int)>();

    /// <summary>LevelDirector açar: Sonraki/Tekrar/Menü butonları level oturumunu kullanır.</summary>
    [System.NonSerialized] public bool useLevelSession;
    /// <summary>Hayatta kalma modu: görev yalnızca ölüm ya da mevzi düşünce biter, kazanılan kredi kesilmez.</summary>
    [System.NonSerialized] public bool survivalMode;

    /// <summary>Hayatta kalmayı bitirir (mevzi düştü vb.).</summary>
    public void EndSurvival(string reason)
    {
        if (IsPlaying) Finish(false, reason);
    }

    /// <summary>Dışarıdan puan ver (dalga bonusu vb.).</summary>
    public void AwardBonus(string label, int points) => Award(label, points);

    /// <summary>Görev listesi veya bir görevin ilerlemesi değişti.</summary>
    public event Action ObjectivesChanged;
    /// <summary>Bir görev tamamlandı/başarısız oldu (bildirim için).</summary>
    public event Action<Objective> ObjectiveResolved;
    /// <summary>Görev bitti, sonuç ekranı gösterilmeli.</summary>
    public event Action MissionEnded;
    /// <summary>Görev sonucu belli oldu (yıldız ve puan hesaplandı) — kariyer XP'si burada hesaplanır.</summary>
    public event Action MissionFinished;
    /// <summary>Puan kazanıldı (etiket, puan) — oyun içi bildirimler için.</summary>
    public event Action<string, int> ScoreAwarded;

    readonly List<Objective> objectives = new List<Objective>();
    MissionUI ui;
    bool pausedByMission;

    // =====================================================================
    void Awake()
    {
        Instance = this;
        GameEvents.ResetLevelState();
    }

    void Start()
    {
        GetComponentsInChildren(objectives);
        objectives.RemoveAll(o => !o.enabled);
        // Zorunlu görevler önce, bonuslar sonra (kendi aralarında sıra korunur)
        var ordered = new List<Objective>(objectives.FindAll(o => !o.optional));
        ordered.AddRange(objectives.FindAll(o => o.optional));
        objectives.Clear();
        objectives.AddRange(ordered);

        foreach (Objective o in objectives)
        {
            o.Begin(this);
            o.Changed += OnObjectiveChanged;
        }

        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.ShotFired += OnShotFired;
        GameEvents.ShotHit += OnShotHit;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.KillConfirmed += OnKillConfirmed;

        Record = new MissionRecord(this);
        ui = MissionUI.Create(this);
        GameHUD.Create(this);
        Evaluate();
    }

    void OnDestroy()
    {
        Record?.Detach();
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.ShotFired -= OnShotFired;
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.KillConfirmed -= OnKillConfirmed;
        GameTime.Release(this);
        if (pausedByMission) GameTime.SetPaused(false);
        if (ui) Destroy(ui.gameObject);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsPlaying || GameTime.Paused) return;

        ElapsedTime += Time.deltaTime;
        Record?.Tick();
        foreach (Objective o in objectives) o.Tick(Time.deltaTime);
        Evaluate();
    }

    // =====================================================================
    #region Değerlendirme
    static bool IsRequiredGoal(Objective o) => !o.optional && !o.IsConstraint;

    void Evaluate()
    {
        if (!IsPlaying) return;

        foreach (Objective o in objectives)
        {
            if (!o.optional && o.State == Objective.Status.Failed)
            {
                Finish(false, o.Description);
                return;
            }
        }

        bool hasGoal = false;
        foreach (Objective o in objectives)
        {
            if (!IsRequiredGoal(o)) continue;
            hasGoal = true;
            if (o.State != Objective.Status.Completed) return;
        }

        if (hasGoal) Finish(true, null);
    }

    /// <summary>Verilen görev dışındaki tüm zorunlu hedefler tamam mı? (kaçış noktası kilidi için)</summary>
    public bool AreOtherRequiredGoalsComplete(Objective except)
    {
        foreach (Objective o in objectives)
            if (o != except && IsRequiredGoal(o) && o.State != Objective.Status.Completed) return false;
        return true;
    }

    /// <summary>Bu düşmanı öldürmek görevi bitirir mi? (son öldürmede mermi kamerası için)</summary>
    public bool IsFinalKill(EnemyHealth enemy, float damage)
    {
        if (!IsPlaying || !enemy) return false;

        Objective remaining = null;
        foreach (Objective o in objectives)
        {
            if (!IsRequiredGoal(o) || o.State == Objective.Status.Completed) continue;
            if (remaining != null) return false; // birden fazla bitmemiş hedef var
            remaining = o;
        }
        return remaining != null && remaining.IsFinalKillFor(enemy, damage);
    }

    void Finish(bool success, string failReason)
    {
        State = success ? MissionState.Success : MissionState.Failed;
        FailReason = failReason;

        foreach (Objective o in objectives) o.OnMissionEnding(success);

        if (success)
        {
            int bonus = 0;
            foreach (Objective o in objectives)
                if (o.optional && o.State == Objective.Status.Completed) bonus++;
            Stars = Mathf.Clamp(1 + bonus, 1, 3);
            IsNewBest = !OperationSession.Active && LevelProgress.SubmitStars(levelId, Stars);

            AddEndBonus("Görev tamamlandı", 500);
            if (!GameEvents.AlarmActive) AddEndBonus("Hayalet: alarm çalmadı", 400);
            if (bonus > 0) AddEndBonus($"Bonus görevler ({bonus})", bonus * 250);
            if (ShotsFired > 0 && Accuracy >= 0.8f) AddEndBonus("Keskin göz: %80+ isabet", 300);
        }

        // Kredi: başarıda puanın tamamı, başarısızlıkta dörtte biri
        CreditsEarned = success || survivalMode ? Score : Mathf.RoundToInt(Score * 0.25f);
        if (OperationSession.Active) CreditsEarned = 0; // operation ledger handles the only payout
        else if (LevelSession.IsOwnWorld) CreditsEarned = 0; // kendi dünyası: kredi çiftliği olmasın (poligon gibi)
        else if (CreditsEarned > 0) Progression.AddCredits(CreditsEarned);

        MissionFinished?.Invoke();
        try { Record?.Finish(); }
        catch (Exception error) { Debug.LogException(error); }
        if (OperationSession.Active && Record != null) CreditsEarned = Record.data.credits;
        ObjectivesChanged?.Invoke();
        StartCoroutine(EndSequence(success));
    }
    #endregion

    // =====================================================================
    #region Bitiş akışı
    IEnumerator EndSequence(bool success)
    {
        var player = FindAnyObjectByType<FixedControllerPro>();
        if (player) player.playerCanMove = false;

        // Son öldürmede mermi kamerası açıldıysa bitmesini bekle
        bool hadCinematic = false;
        while (BulletCamera.Instance && BulletCamera.Instance.IsActive)
        {
            hadCinematic = true;
            yield return null;
        }

        // Kısa ağır çekim (sinematik olmadıysa)
        if (!hadCinematic && endSlowMotionTime > 0f)
        {
            GameTime.Request(this, endSlowMotionScale);
            yield return new WaitForSecondsRealtime(endSlowMotionTime);
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }
        GameTime.Release(this);

        // Dünyayı dondur, imleci serbest bırak
        foreach (var map in FindObjectsByType<FullMapController>(FindObjectsSortMode.None)) map.enabled = false;
        if (player)
        {
            player.cameraCanMove = false;
            player.lockCursor = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameTime.SetPaused(true);
        pausedByMission = true;

        MissionEnded?.Invoke();
    }

    public bool HasNextLevel => State == MissionState.Success && (useLevelSession
        ? LevelSession.HasNext
        : !string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName));

    public void RestartLevel()
    {
        if (LevelSession.IsOwnWorld) { ReleaseForSceneChange(); LevelSession.Restart(); return; }
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadNextLevel()
    {
        if (!HasNextLevel) return;
        if (useLevelSession) { ReleaseForSceneChange(); LevelSession.PlayNext(); }
        else LoadScene(nextSceneName);
    }

    public void LoadMainMenu() => LoadScene(mainMenuSceneName);

    void ReleaseForSceneChange()
    {
        GameTime.Release(this);
        GameTime.SetPaused(false);
        pausedByMission = false;
    }

    void AddEndBonus(string label, int points)
    {
        EndBonuses.Add((label, points));
        Score += points;
    }

    void LoadScene(string sceneName)
    {
        ReleaseForSceneChange();
        SceneManager.LoadScene(sceneName);
    }
    #endregion

    // =====================================================================
    #region Olaylar
    void OnObjectiveChanged(Objective o)
    {
        if (IsPlaying && o.State != Objective.Status.Active) ObjectiveResolved?.Invoke(o);
        ObjectivesChanged?.Invoke();
    }

    void OnEnemyKilled(EnemyHealth enemy, bool headshot)
    {
        if (!IsPlaying) return;
        Kills++;
        if (headshot) Headshots++;
    }

    void OnShotFired(Vector3 position)
    {
        if (IsPlaying) ShotsFired++;
    }

    void OnShotHit(bool hitEnemy)
    {
        if (IsPlaying && hitEnemy) EnemyHits++;
    }

    void OnKillConfirmed(KillInfo kill)
    {
        if (!IsPlaying) return;
        Award("Etkisiz hale getirildi", 100);
        if (kill.headshot) Award("Kafadan vuruş", 150);
        if (kill.isVip) Award("Hedef vuruldu", 250);
        if (kill.multiKill >= 2) Award(kill.multiKill == 2 ? "Çift vuruş: delip geçti" : $"Çoklu vuruş x{kill.multiKill}", 200 * (kill.multiKill - 1));
        if (kill.distance >= 60f) Award($"Uzun mesafe {Mathf.RoundToInt(kill.distance)} m", Mathf.RoundToInt((kill.distance - 50f) * 1.5f));
        LongestShot = Mathf.Max(LongestShot, kill.distance);
    }

    void Award(string label, int points)
    {
        Score += points;
        ScoreAwarded?.Invoke(label, points);
    }

    void OnPlayerDied()
    {
        if (IsPlaying) Finish(false, "Öldün");
    }
    #endregion
}
