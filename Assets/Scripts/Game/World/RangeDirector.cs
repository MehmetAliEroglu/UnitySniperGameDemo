using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Atış poligonu haritasının önemli noktaları (WorldBuilder doldurur).</summary>
public class RangePlan
{
    /// <summary>Atış hattının merkezi.</summary>
    public Vector3 firingLine;
    /// <summary>Düşman ekleme alanının yönü (atış hattından).</summary>
    public Vector3 enemyDirection = Vector3.forward;
}

/// <summary>
/// Atış poligonu / serbest mod: çelik hedef isabetlerini raporlar, istatistik tutar, TAB ile açılan ayar
/// paneli (rüzgâr, günün saati, sis, hareketli hedef hızı, sınırsız mermi, ölümsüzlük, mermi kamerası,
/// pasif / gerçek düşman ekleme) sunar.
/// </summary>
public class RangeDirector : MonoBehaviour
{
    public static RangeDirector Instance { get; private set; }

    RangePlan plan;
    SoldierStyle style;
    Transform root;
    float sightRange;

    // ayarlar
    float windSpeed = 2f, windDirection = 90f, timeOfDay = 0.55f, fog = 0.0007f, enemyDistance = 300f;
    bool infiniteAmmo = true, invulnerable = true, bulletCamAlways;

    // istatistik
    int shots, steelHits, headHits;
    float longestHit;
    readonly SortedDictionary<int, int> hitsByDistance = new SortedDictionary<int, int>();
    float lastShotTime = -1f;
    readonly List<GameObject> spawned = new List<GameObject>();

    CanvasGroup panel;
    bool panelOpen;
    TextMeshProUGUI report, stats, hint;
    float reportTimer;

    FixedControllerPro player;
    SniperGunNew gun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    public static RangeDirector Create(RangePlan plan, SoldierStyle style, Transform root, float sightRange)
    {
        var go = new GameObject("RangeDirector");
        go.transform.SetParent(root, false);
        var d = go.AddComponent<RangeDirector>();
        d.plan = plan;
        d.style = style;
        d.root = root;
        d.sightRange = sightRange;
        Instance = d;
        return d;
    }

    void OnEnable()
    {
        SteelTarget.Hit += OnSteelHit;
        GameEvents.ShotFired += OnShot;
    }

    void OnDisable()
    {
        SteelTarget.Hit -= OnSteelHit;
        GameEvents.ShotFired -= OnShot;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        player = FindAnyObjectByType<FixedControllerPro>();
        gun = FindAnyObjectByType<SniperGunNew>();
        BuildUI();
        ApplySettings();
    }

    // =====================================================================
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) SetPanel(!panelOpen);
        else if (panelOpen && (Pad.Back || Pad.Pause)) { SetPanel(false); closedFrame = Time.frameCount; }
        else if (!panelOpen && !GameTime.Paused && Pad.Right && !Pad.Aim) SetPanel(true);
        panel.alpha = Mathf.MoveTowards(panel.alpha, panelOpen ? 1f : 0f, Time.unscaledDeltaTime * 8f);

        if (reportTimer > 0f)
        {
            reportTimer -= Time.unscaledDeltaTime;
            report.alpha = Mathf.Clamp01(reportTimer / 0.6f);
        }
        hint.alpha = panelOpen ? 0f : 0.6f;
    }

    static int closedFrame = -1;
    /// <summary>Panel bu karede kapandı: aynı düğme duraklatma menüsünü açmasın.</summary>
    public static bool JustClosed => closedFrame == Time.frameCount;

    void SetPanel(bool open)
    {
        panelOpen = open;
        panel.blocksRaycasts = panel.interactable = open;
        GameTime.SetPaused(open);
        if (player)
        {
            player.cameraCanMove = !open;
            player.lockCursor = !open;
        }
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        if (open) RefreshStats();
    }

    void ApplySettings()
    {
        Wind.Adjust(windSpeed, windDirection, 0.25f);
        RenderSettings.fogDensity = fog;
        Light sun = RenderSettings.sun;
        if (sun)
        {
            float pitch = Mathf.Lerp(3f, 70f, Mathf.Sin(timeOfDay * Mathf.PI));          // öğlen tepede
            float yaw = Mathf.Lerp(-80f, 80f, timeOfDay);
            sun.transform.rotation = Quaternion.Euler(pitch, yaw + 180f, 0f);
            float low = 1f - Mathf.Clamp01((pitch - 3f) / 30f);                             // alçak güneş turuncu ve sönük
            sun.color = Color.Lerp(new Color(1f, 0.96f, 0.9f), new Color(1f, 0.55f, 0.3f), low);
            sun.intensity = Mathf.Lerp(1.35f, 0.65f, low);
        }
        if (gun) gun.SetInfiniteReserve(infiniteAmmo);
        if (player && player.TryGetComponent(out PlayerHealth h)) h.invulnerable = invulnerable;
        if (BulletCamera.Instance) BulletCamera.Instance.mode = bulletCamAlways ? BulletCamera.Mode.EveryShot : BulletCamera.Mode.EnemyOnly;
    }

    // =====================================================================
    void OnShot(Vector3 position)
    {
        shots++;
        lastShotTime = Time.time;
    }

    void OnSteelHit(SteelTarget target, RaycastHit hit, bool head, float offsetCm, float traveled)
    {
        steelHits++;
        if (head) headHits++;
        int d = Mathf.RoundToInt(target.distance);
        hitsByDistance[d] = (hitsByDistance.TryGetValue(d, out int n) ? n : 0) + 1;
        float flight = lastShotTime >= 0f ? Time.time - lastShotTime : 0f;

        bool record = false;
        if (target.distance > longestHit) longestHit = target.distance;
        if (Career.SubmitRecord("longest_steel", target.distance)) record = true;

        report.text = $"<color=#FFC74D>{d} m</color>   ·   {(head ? "<color=#FF7A6E>KAFA</color>" : "GÖVDE")}   ·   merkezden {offsetCm:0} cm   ·   uçuş {flight:0.00} sn" +
                      (record ? "\n<size=20><color=#FFC74D>YENİ POLİGON REKORU</color></size>" : "");
        reportTimer = 4f;
        report.alpha = 1f;

        Award(Career.Increment("steel_hits"));
        if (target.distance >= 1000f) Award(Career.Increment("steel1000"));
        if (panelOpen) RefreshStats();
    }

    /// <summary>Poligonda görev sonu olmadığı için meydan okuma ödülü hemen verilir.</summary>
    static void Award(List<ChallengeDef> done)
    {
        foreach (ChallengeDef c in done)
        {
            Career.AddXp(c.rewardXp);
            if (c.rewardCredits > 0) Progression.AddCredits(c.rewardCredits);
            string reward = $"+{c.rewardXp} XP" + (c.rewardCredits > 0 ? $"  ·  +{c.rewardCredits:N0} kredi" : "");
            MissionUI.Announce($"<color=#FFC74D>MEYDAN OKUMA: {c.name.Upper()}</color>\n<size=22>{c.description}  ·  {reward}</size>");
        }
    }

    // =====================================================================
    void SpawnEnemy(bool passive, bool sniper)
    {
        Vector3 dir = plan.enemyDirection; dir.y = 0f; dir.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, dir);
        Vector3 p = plan.firingLine + dir * enemyDistance + right * Random.Range(-14f, 14f);
        if (Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 150f, ~(1 << 2), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;

        var spawn = new SoldierSpawn
        {
            position = p,
            yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg,
            stationary = sniper,
            sniper = sniper,
            route = sniper ? null : new[] { p + right * 7f, p - right * 7f }
        };
        SoldierBrain s = SoldierFactory.Create(spawn, style, root, sightRange, false);
        if (!s) return;
        s.Passive = passive;
        if (s.TryGetComponent(out EnemyHealth h)) h.destroyDelay = 30f;
        spawned.Add(s.gameObject);
        Sfx.PlayUI(Sfx.UIClick, 0.6f);
    }

    void ClearEnemies()
    {
        foreach (GameObject g in spawned) if (g) Destroy(g);
        spawned.Clear();
    }

    // =====================================================================
    #region Arayüz
    void BuildUI()
    {
        var host = new GameObject("RangeUI");
        host.transform.SetParent(transform, false);
        UIKit.CreateCanvas(host, 30);
        UIKit.EnsureEventSystem();
        Transform t = host.transform;

        report = UIKit.Text(t, "", 26f, Color.white, TextAlignmentOptions.Center, true);
        report.rectTransform.anchorMin = report.rectTransform.anchorMax = new Vector2(0.5f, 0.24f);
        report.rectTransform.sizeDelta = new Vector2(1200f, 80f);
        report.outlineWidth = 0.15f;
        report.outlineColor = new Color32(0, 0, 0, 200);
        report.alpha = 0f;

        hint = UIKit.Text(t, "", 17f, Color.white, TextAlignmentOptions.TopRight);
        Pad.Prompt(hint, "TAB: poligon ayarları", "Yön tuşu sağ: poligon ayarları");
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(1f, 1f);
        hint.rectTransform.pivot = new Vector2(1f, 1f);
        hint.rectTransform.anchoredPosition = new Vector2(-30f, -24f);
        hint.rectTransform.sizeDelta = new Vector2(500f, 30f);

        // Ayar paneli
        RectTransform rootRt = UIKit.Rect("Panel", t);
        UIKit.Stretch(rootRt);
        rootRt.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        panel = rootRt.gameObject.AddComponent<CanvasGroup>();
        panel.alpha = 0f;
        panel.blocksRaycasts = panel.interactable = false;

        RectTransform left = UIKit.Rect("Settings", rootRt, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(640f, 0f));
        left.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var l1 = UIKit.VerticalLayout(left.gameObject, 30, 8f);
        l1.padding = new RectOffset(32, 32, 26, 28);
        var title = UIKit.Text(left, "POLİGON AYARLARI", 30f, UIKit.Gold, TextAlignmentOptions.Left, true);
        UIKit.Layout(title, 44f);

        UIKit.Slider(left, "Rüzgâr hızı", 0f, 12f, windSpeed, v => { windSpeed = v; ApplySettings(); }, v => $"{v:0.0} m/s");
        UIKit.Slider(left, "Rüzgâr yönü", 0f, 360f, windDirection, v => { windDirection = v; ApplySettings(); }, v => $"{v:0}°");
        UIKit.Slider(left, "Günün saati", 0f, 1f, timeOfDay, v => { timeOfDay = v; ApplySettings(); }, v => $"{Mathf.RoundToInt(Mathf.Lerp(6f, 19f, v)):00}:00");
        UIKit.Slider(left, "Sis", 0f, 0.006f, fog, v => { fog = v; ApplySettings(); }, v => $"%{Mathf.RoundToInt(v / 0.006f * 100f)}");
        UIKit.Slider(left, "Hareketli hedef hızı", 0f, 8f, MovingTarget.Speed, v => MovingTarget.Speed = v, v => $"{v:0.0} m/s");
        UIKit.Toggle(left, "Sınırsız mermi", infiniteAmmo, v => { infiniteAmmo = v; ApplySettings(); });
        UIKit.Toggle(left, "Ölümsüzlük", invulnerable, v => { invulnerable = v; ApplySettings(); });
        UIKit.Toggle(left, "Her atışta mermi kamerası", bulletCamAlways, v => { bulletCamAlways = v; ApplySettings(); });

        RectTransform right = UIKit.Rect("Enemies", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(560f, 0f));
        right.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var l2 = UIKit.VerticalLayout(right.gameObject, 30, 10f);
        l2.padding = new RectOffset(32, 32, 26, 28);
        var title2 = UIKit.Text(right, "SERBEST OPERASYON", 30f, UIKit.Gold, TextAlignmentOptions.Left, true);
        UIKit.Layout(title2, 44f);
        var info = UIKit.Text(right, "Sağdaki alana düşman ekle. Pasif düşman devriye gezer ama seni görmez; gerçek düşman tam yapay zekâyla savaşır.", 16f, UIKit.TextDim);
        UIKit.Layout(info, 46f);
        UIKit.Slider(right, "Mesafe", 100f, 800f, enemyDistance, v => enemyDistance = v, v => $"{v:0} m");
        Row(right, ("PASİF ASKER", () => SpawnEnemy(true, false)), ("GERÇEK ASKER", () => SpawnEnemy(false, false)));
        Row(right, ("KESKİN NİŞANCI", () => SpawnEnemy(false, true)), ("TEMİZLE", ClearEnemies));

        stats = UIKit.Text(right, "", 18f, Color.white);
        stats.lineSpacing = 6f;
        UIKit.Layout(stats, 170f);

        Row(right, ("KAPAT", () => SetPanel(false)), ("ANA MENÜ", () =>
        {
            SetPanel(false);
            if (MissionManager.Instance) MissionManager.Instance.LoadMainMenu();
            else LevelSession.GoToMenu();
        }));
    }

    static void Row(Transform parent, params (string label, UnityEngine.Events.UnityAction action)[] buttons)
    {
        RectTransform row = UIKit.Rect("Row", parent);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 12f;
        h.childControlWidth = h.childControlHeight = false;
        UIKit.Layout(row, 54f);
        foreach (var (label, action) in buttons) UIKit.Button(row, label, action, new Vector2(236f, 50f), 17f);
    }

    void RefreshStats()
    {
        var sb = new StringBuilder();
        float acc = shots > 0 ? steelHits * 100f / shots : 0f;
        sb.Append($"Atış <b>{shots}</b>   ·   çelik isabet <b>{steelHits}</b> <color=#9A9A9A>(%{acc:0})</color>   ·   kafa <b>{headHits}</b>\n");
        sb.Append($"En uzun isabet: <color=#FFC74D><b>{Mathf.RoundToInt(longestHit)} m</b></color>   <color=#9A9A9A>· rekor {Mathf.RoundToInt(Career.Record("longest_steel"))} m</color>\n");
        if (hitsByDistance.Count > 0)
        {
            sb.Append("<color=#9A9A9A>");
            foreach (var kv in hitsByDistance) sb.Append($"{kv.Key} m: {kv.Value}   ");
            sb.Append("</color>");
        }
        stats.text = sb.ToString();
    }
    #endregion
}
