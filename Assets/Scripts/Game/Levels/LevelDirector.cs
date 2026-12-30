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

    /// <summary>Sahnedeki Tree Creator ağaçlarının gölgelendiricisi URP'de çalışmaz, pembe görünür: düz renge boyanır.</summary>
    static void RepaintOldTrees()
    {
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Material[] mats = r.sharedMaterials;
            if (!System.Array.Exists(mats, m => m && m.shader.name.Contains("Tree Creator"))) continue;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i])
                    mats[i] = WorldKit.Mat(mats[i].name.Contains("Leaf") ? new Color(0.24f, 0.33f, 0.13f) : new Color(0.27f, 0.2f, 0.14f), 0.05f);
            r.sharedMaterials = mats;
        }
    }

    static void Apply(LevelInfo info, Scene scene)
    {
        GameEvents.ResetLevelState();
        RepaintOldTrees();
        GameTime.SetPaused(false);

        // Müzik, ortam sesi, rüzgâr gibi yöneticiler oluşturulmadan ÖNCE: sonra çağrılırsa onları da kapatır.
        if (info.theme != WorldTheme.Training) DisableHandmadeContent(scene);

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
        SoldierBrain.OpenWorld = info.openWorld;
        if (!info.sandbox) CareerTracker.Create();   // poligonda XP/meydan okuma çiftliği olmasın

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

        if (info.theme == WorldTheme.Training)
        {
            // Elle yapılmış eğitim sahnesi: dünya aynen kalır; eski düşmanların yerine yeni askerler gelir.
            ReplaceTrainingEnemies(info, scene);
            PressureDirector.Create(info.pressure, info.enemyGrenades);
            ConfigureObjectives(mission, info, null, null);
            return;
        }

        var root = new GameObject("World_" + info.theme);
        if (root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
        WorldLayout layout = WorldBuilder.Build(info.theme, info.seed, root.transform, false);
        WorldBuilder.ApplyAtmosphere(info.theme);

        if (gun && layout.style.uniform.a > 0f) gun.SleeveColor = layout.style.uniform;   // eller o bölgenin üniformasıyla
        if (player && (info.openWorld || info.theme == WorldTheme.SilentValley)) player.SetBody(1.8f, 0.3f, 1.65f, 0.45f);   // kapı, kule ve yuvalara sığsın
        if (player) player.Teleport(layout.playerSpawn, layout.playerYaw);
        if (info.alarmRadius > 0f) GameEvents.AlarmRadius = info.alarmRadius;   // alarmı yalnızca o bölge duyar
        if (info.openWorld)
        {
            FrontierDirector.Create(FrontierBuilder.Current, root.transform);
            FrontierAirRaid.Create(FrontierBuilder.Current, root.transform);
            if (player && player.playerCamera)
            {
                FrontierLook.Create(root.transform, player.playerCamera);
                FrontierGrass.Create(FrontierBuilder.Current, root.transform, player.playerCamera);
            }
        }

        SoldierBrain.SetCoverPoints(layout.coverPoints);
        SoldierBrain.SetGates(layout.gates);
        if (!info.sandbox) PressureDirector.Create(info.pressure, info.enemyGrenades);
        var vips = new List<EnemyHealth>();
        foreach (SoldierSpawn spawn in layout.soldiers)
        {
            spawn.accuracy = info.enemyAccuracy;
            spawn.warningShots = info.enemyWarningShots;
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
    /// İlk level: sahneye elle konmuş eski düşmanları kapatıp aynı konum ve devriye noktalarında yeni yapay
    /// zekâlı askerler oluşturur. Eski düşmanlar yalnızca 15 m'yi görüyor ve hasar veremiyordu.
    /// </summary>
    static void ReplaceTrainingEnemies(LevelInfo info, Scene scene)
    {
        var spawns = new List<SoldierSpawn>();
        var old = new List<GameObject>();
        foreach (EnemyHealth health in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (health.GetComponentInParent<SoldierBrain>()) continue;
            var points = new List<Vector3>();
            var walker = health.GetComponentInParent<navmeshagent>();
            if (!walker) walker = health.GetComponentInChildren<navmeshagent>();
            var ai = health.GetComponentInParent<EnemyAI>();
            Transform[] source = walker ? walker.patrolPoints : ai ? ai.patrolPoints : null;
            if (source != null) foreach (Transform t in source) if (t) points.Add(OnGround(t.position));

            Vector3 position = OnGround(health.transform.position);
            points.RemoveAll(p => (p - position).sqrMagnitude < 0.5f);
            points.Insert(0, position);
            spawns.Add(new SoldierSpawn
            {
                position = position,
                yaw = health.transform.eulerAngles.y,
                route = points.ToArray(),
                stationary = points.Count < 2,
                accuracy = info.enemyAccuracy,
                warningShots = info.enemyWarningShots
            });
            old.Add(walker ? walker.gameObject : ai ? ai.gameObject : health.gameObject);
        }
        foreach (GameObject go in old) go.SetActive(false);

        var root = new GameObject("TrainingSoldiers");
        if (root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
        AddTrainingCover(root.transform, spawns);
        SoldierBrain.SetCoverPoints(new Vector3[0]);
        SoldierBrain.SetGates(null);
        foreach (SoldierSpawn spawn in spawns)
            SoldierFactory.Create(spawn, WorldBuilder.TrainingStyle(), root.transform, 62f, false);
    }

    /// <summary>Açık eğitim alanına birkaç alçak kum torbası: askerlerin saklanacak yeri olsun. Boş olmayan yere koymaz.</summary>
    static void AddTrainingCover(Transform parent, List<SoldierSpawn> spawns)
    {
        FixedControllerPro player = Object.FindAnyObjectByType<FixedControllerPro>();
        if (!player || spawns.Count == 0) return;
        var kit = new WorldKit(parent, 7);
        Color canvas = new Color(0.62f, 0.55f, 0.4f);
        Vector3 from = player.transform.position;
        foreach (SoldierSpawn s in spawns)
            foreach (float t in new[] { 0.45f, 0.72f, 0.93f })
            {
                // Oyuncu ile askerin arasında ama atış hattının yanında: yatan oyuncunun görüşünü kapatmasın
                Vector3 line = s.position - from; line.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, line.normalized) * (s.position.x < 0f ? -5f : 5f);
                Vector3 c = Vector3.Lerp(from, s.position, t) + side;
                if ((c - from).magnitude < 20f) continue;
                if (spawns.Exists(o => SideDistance(from, o.position, c) < 2.8f))
                {
                    c -= side * 2f;
                    if (spawns.Exists(o => SideDistance(from, o.position, c) < 2.8f)) continue;
                }
                c = OnGround(new Vector3(c.x, s.position.y, c.z));
                if (Physics.CheckBox(c + Vector3.up * 1.3f, new Vector3(2.2f, 0.9f, 1.4f), Quaternion.identity, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                Vector3 across = Vector3.Cross(Vector3.up, (from - c).normalized); across.y = 0f;
                kit.Sandbags(c - across * 1.5f, c + across * 1.5f, 1.5f, canvas);
                Physics.SyncTransforms();
            }
    }

    /// <summary>c noktasının a→b görüş hattına yatay uzaklığı.</summary>
    static float SideDistance(Vector3 a, Vector3 b, Vector3 c)
    {
        a.y = b.y = c.y = 0f;
        Vector3 d = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(c - a, d) / Mathf.Max(0.01f, d.sqrMagnitude));
        return Vector3.Distance(a + d * t, c);
    }

    static Vector3 OnGround(Vector3 p)
    {
        float best = float.MaxValue;
        Vector3 result = p;
        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<EnemyHealth>() || h.distance >= best) continue;
            best = h.distance;
            result.y = h.point.y;
        }
        return result;
    }

    /// <summary>
    /// Elle yapılmış eğitim içeriğini (zemin, ağaçlar, eski düşmanlar, merdiven) kapatır.
    /// Oyuncu, kameralar, arayüz, ışık, post-process ve görev objesi kalır.
    /// </summary>
    static void DisableHandmadeContent(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (!go.activeSelf) continue;
            bool keep =
                go.GetComponentInChildren<FixedControllerPro>(true) ||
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
