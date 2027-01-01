using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyun sahnesi (GameScene) yüklenince seçili leveli kurar. Sahneye eklemek gerekmez; kendiliğinden çalışır.
/// - Eğitim (Level 1): elle yapılmış sahne aynen kullanılır, sadece görev bilgileri ve ayarlar uygulanır.
/// - Diğer leveller: sahnedeki eğitim içeriği kapatılır, WorldBuilder ile yeni dünya kurulur,
///   askerler yerleştirilir, oyuncu atış noktasına ışınlanır ve görevler levele göre oluşturulur.
/// </summary>
public static class LevelDirector
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // sceneLoaded: sahnedeki objelerin Awake'inden SONRA, Start'ından ÖNCE çağrılır.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == LevelSession.MenuSceneName) { OperationSession.Clear(); LevelSession.LeaveOwnWorld(); }
        if (scene.name != LevelSession.GameSceneName) return;

        // Önemli: sahne geçişi sırasında "aktif sahne" hâlâ menü olabilir. Yeni objeler aktif sahneye
        // oluşturulduğu için önce oyun sahnesini aktif yapıyoruz; yoksa dünya kapanan menüyle birlikte silinir.
        if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);

        LevelInfo info = LevelSession.Current;
        Debug.Log($"[LevelDirector] Level kuruluyor: {LevelSession.CurrentIndex + 1} - {info.title} ({info.theme})");
        try
        {
            Apply(info, scene);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LevelDirector] '{info.title}' kurulurken hata oluştu, aşağıdaki hatayı bana iletebilirsin.");
            Debug.LogException(e);
        }
    }

    static void Apply(LevelInfo info, Scene scene)
    {
        var operationRoots = OperationSession.Active ? scene.GetRootGameObjects() : null;
        GameEvents.ResetLevelState();
        GameTime.SetPaused(false);

        FixedControllerPro player = Object.FindAnyObjectByType<FixedControllerPro>();
        GameSettings.ApplyTo(player);
        // Cephanelik donanımı ve yetenekler
        Loadout loadout = Progression.Current();
        SniperGunNew gun = Object.FindAnyObjectByType<SniperGunNew>();
        if (gun) gun.ApplyLoadout(loadout);
        if (player && !Mathf.Approximately(loadout.breathMultiplier, 1f)) player.MultiplyBreath(loadout.breathMultiplier);
        if (player && loadout.swayMultiplier > 0f) player.scopeSwayAmount *= loadout.swayMultiplier;

        // Kariyer: gizlilik yetenekleri düşman algısını etkiler; görev boyunca XP/meydan okuma takibi
        SoldierBrain.PlayerDetectionMultiplier = Career.DetectionMultiplier;
        SoldierBrain.AlarmDelayMultiplier = Career.AlarmDelayMultiplier;
        SoldierBrain.ProneDetectionMultiplier = Career.ProneDetectionMultiplier;
        if (!info.sandbox && !OperationSession.Active && !LevelSession.IsOwnWorld) CareerTracker.Create();   // poligonda XP/meydan okuma çiftliği olmasın

        if (player)
        {
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (!health) health = player.gameObject.AddComponent<PlayerHealth>();
            health.SetMaxHealth(loadout.maxHealth);
            if (player.playerCamera) player.playerCamera.farClipPlane = Mathf.Max(player.playerCamera.farClipPlane, 1500f);
        }

        MissionManager mission = Object.FindAnyObjectByType<MissionManager>();
        if (!mission) mission = new GameObject("Mission").AddComponent<MissionManager>();
        mission.levelId = info.id;
        mission.missionTitle = info.title;
        mission.briefing = info.briefing;
        mission.useLevelSession = true;

        Wind.Create(info.windSpeed, info.windGust, info.windDirection);
        if (!info.sandbox) SoundMasking.Create(info.theme);
        MusicDirector.Create(info.theme, false);
        AmbienceDirector.Create(info.theme, info.theme == WorldTheme.NightBase ? new Vector3(0f, 0f, 150f) : (Vector3?)null);
        if (player) EnemyTag.HideLayerFrom(player.playerCamera);   // işaret ikonları sadece haritada

        if (OperationSession.Active)
        {
            DisableHandmadeContent(scene, operationRoots);
            OperationWorld.Build(mission, player);
            return;
        }

        FullMapView.Lift = 0f;
        if (LevelSession.IsOwnWorld)
        {
            // Oyuncunun kendi dünyası başka bir sahnede hazır; burada yalnızca oyun tarafı bağlanır.
            DisableHandmadeContent(scene);
            WorldLayout own = KitPlay.Build(player, out List<EnemyHealth> targets);
            ConfigureObjectives(mission, info, own, targets);
            return;
        }

        if (info.theme == WorldTheme.Training)
        {
            // Elle yapılmış eğitim sahnesi: dünya aynen kalır, sadece görevler katalogla eşitlenir.
            ConfigureObjectives(mission, info, null, null);
            return;
        }

        DisableHandmadeContent(scene);

        var root = new GameObject("World_" + info.theme);
        if (root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
        WorldLayout layout = WorldBuilder.Build(info.theme, info.seed, root.transform, false);
        WorldBuilder.ApplyAtmosphere(info.theme);

        if (player) player.Teleport(layout.playerSpawn, layout.playerYaw);

        SoldierBrain.SetCoverPoints(layout.coverPoints);
        var vips = new List<EnemyHealth>();
        foreach (SoldierSpawn spawn in layout.soldiers)
        {
            SoldierBrain soldier = SoldierFactory.Create(spawn, layout.style, root.transform, layout.sightRange, false);
            if (spawn.isVip) vips.Add(soldier.GetComponent<EnemyHealth>());
        }

        // Hareketli hedef: konvoy (komutan araçta)
        Convoy convoy = null;
        if (layout.convoy != null)
        {
            convoy = Convoy.Create(layout.convoy, layout.style, root.transform, layout.sightRange);
            if (convoy.Vip) vips.Add(convoy.Vip);
        }

        // Atış poligonu / serbest mod
        if (layout.range != null) RangeDirector.Create(layout.range, layout.style, root.transform, layout.sightRange);

        // Hayatta kalma: dalga yöneticisi
        if (layout.survival != null)
        {
            mission.survivalMode = true;
            SurvivalDirector.Create(layout.survival, layout.style, root.transform, layout.sightRange);
        }

        ConfigureObjectives(mission, info, layout, vips, convoy);

        if (layout.weather != WeatherFX.Kind.None && player && player.playerCamera)
            WeatherFX.Create(layout.weather, player.playerCamera.transform);
    }

    /// <summary>
    /// Elle yapılmış eğitim içeriğini (zemin, ağaçlar, eski düşmanlar, merdiven) kapatır.
    /// Oyuncu, kameralar, arayüz, ışık, post-process ve görev objesi kalır.
    /// </summary>
    static void DisableHandmadeContent(Scene scene, GameObject[] initialRoots = null)
    {
        foreach (GameObject go in initialRoots ?? scene.GetRootGameObjects())
        {
            if (!go.activeSelf) continue;
            bool keep =
                (OperationSession.Active && go.GetComponentInChildren<FullMapController>(true)) ||
                go.GetComponentInChildren<FixedControllerPro>(true) ||
                go.GetComponent<CareerTracker>() ||
                go.GetComponentInChildren<MissionManager>(true) ||
                go.GetComponentInChildren<Canvas>(true) ||
                go.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) ||
                go.GetComponentInChildren<Volume>(true) ||
                go.GetComponentInChildren<Camera>(true) ||
                go.GetComponentInChildren<BulletCamera>(true) ||
                IsSun(go);
            if (!keep) go.SetActive(false);
        }
    }

    static bool IsSun(GameObject go)
    {
        Light l = go.GetComponent<Light>();
        return l && l.type == LightType.Directional;
    }

    /// <summary>Görev objesindeki eski görevleri kapatıp levelin görevlerini ekler.</summary>
    static void ConfigureObjectives(MissionManager mission, LevelInfo info, WorldLayout layout, List<EnemyHealth> vips, Convoy convoy = null)
    {
        foreach (Objective o in mission.GetComponentsInChildren<Objective>(true)) o.enabled = false;
        GameObject host = mission.gameObject;

        if (info.vipTargets > 0 && vips != null && vips.Count > 0)
        {
            var t = host.AddComponent<EliminateTargetsObjective>();
            t.targets = vips.ToArray();
            t.description = vips.Count > 1 ? $"{vips.Count} subayı etkisiz hale getir" : info.vipDescription;
        }

        if (convoy) host.AddComponent<ConvoyEscapeObjective>().convoy = convoy;
        if (info.survival) host.AddComponent<SurvivalObjective>();

        if (info.eliminateAll) host.AddComponent<EliminateAllObjective>();

        if (info.extraction && layout != null && layout.extraction.HasValue)
        {
            var zone = new GameObject("Extraction");
            zone.transform.SetParent(host.transform, false);
            zone.transform.position = layout.extraction.Value;
            var reach = zone.AddComponent<ReachZoneObjective>();
            reach.radius = 4f;
            reach.waitForOtherGoals = true;
            zone.AddComponent<ExtractionBeacon>().objective = reach;
        }

        if (info.requiredTimeLimit > 0f)
        {
            var time = host.AddComponent<TimeLimitObjective>();
            time.timeLimit = info.requiredTimeLimit;
        }

        if (info.bonusHeadshots > 0)
        {
            var hs = host.AddComponent<HeadshotObjective>();
            hs.requiredHeadshots = info.bonusHeadshots;
            hs.optional = true;
        }

        if (info.bonusNoAlarm) host.AddComponent<NoAlarmObjective>().optional = true;

        if (info.bonusTimeLimit > 0f)
        {
            var time = host.AddComponent<TimeLimitObjective>();
            time.timeLimit = info.bonusTimeLimit;
            time.optional = true;
        }
    }
}
