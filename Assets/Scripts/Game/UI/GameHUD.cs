using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Oyun içi göstergeler: hitmarker, puan bildirimleri, şarjör, alarm uyarısı, hasar efekti,
/// hasar yönü ve düşmanların farkındalık işaretleri ("?" şüphe, "!" seni gördü).
/// MissionManager tarafından kodla oluşturulur.
/// </summary>
public class GameHUD : MonoBehaviour
{
    MissionManager mission;
    RectTransform canvasRect;

    // Hitmarker
    RectTransform hitmarker;
    readonly List<Image> hitmarkerLines = new List<Image>();
    float hitmarkerTimer;
    bool hitmarkerKill;

    // Puan bildirimleri
    RectTransform feed;
    readonly List<(TextMeshProUGUI text, float life)> feedLines = new List<(TextMeshProUGUI, float)>();
    TextMeshProUGUI scoreText;
    int shownScore;

    // Şarjör
    TextMeshProUGUI ammoText, ammoHint;
    Image reloadBar;
    SniperGunNew gun;

    // Alarm
    CanvasGroup alarmGroup;
    TextMeshProUGUI alarmText;
    float alarmFlash;
    TextMeshProUGUI warningText;

    // Hasar
    Image damageVignette;
    RectTransform damageArrowPivot;
    Image damageArrow;
    float damageFlash, arrowTimer;
    Vector3 lastDamageFrom;
    PlayerHealth playerHealth;
    FixedControllerPro player;

    // Farkındalık işaretleri
    readonly List<TextMeshProUGUI> markers = new List<TextMeshProUGUI>();

    // İşaretli düşmanlar ve ses maskesi
    readonly List<TextMeshProUGUI> tagMarkers = new List<TextMeshProUGUI>();
    readonly RaycastHit[] tagHits = new RaycastHit[8];
    TextMeshProUGUI maskText;
    static readonly Color TagColor = new Color(1f, 0.55f, 0.2f);

    // Balistik (dürbün çentikleri ve bilgi satırı)
    RectTransform ballisticRoot;
    readonly List<(Image line, TextMeshProUGUI label)> dropTicks = new List<(Image, TextMeshProUGUI)>();
    TextMeshProUGUI scopeReadout, hipReadout;
    static readonly float[] TickDistances = { 100f, 200f, 300f, 400f, 500f, 600f, 800f, 1000f };

    // Can barı (sahnedeki tasarım ya da yedek) ve dürbün nefes/odak barları
    RectTransform healthFill;
    Image healthFillImage;
    Color healthBaseColor = Color.white;
    Vector3 healthBaseScale = Vector3.one;
    bool vitalsHooked;
    CanvasGroup scopeVitals;
    Image breathFill, focusFill;
    TextMeshProUGUI breathLabel, focusLabel;

    public static GameHUD Create(MissionManager mission)
    {
        var go = new GameObject("GameHUD");
        var hud = go.AddComponent<GameHUD>();
        hud.Build(mission);
        return hud;
    }

    void OnDestroy()
    {
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.KillConfirmed -= OnKill;
        GameEvents.AlarmRaised -= OnAlarm;
        GameEvents.PlayerDamaged -= OnPlayerDamaged;
        GameEvents.BodyFound -= OnBodyFound;
        if (mission) mission.ScoreAwarded -= OnScore;
    }

    // =====================================================================
    void Build(MissionManager m)
    {
        mission = m;
        Canvas canvas = UIKit.CreateCanvas(gameObject, 40);
        canvasRect = (RectTransform)canvas.transform;

        // Hasar vinyeti (en altta)
        damageVignette = UIKit.Image(transform, new Color(0.7f, 0f, 0f, 0f), "DamageVignette");
        damageVignette.sprite = UIKit.VignetteSprite;
        UIKit.Stretch(damageVignette.rectTransform);

        // Hasar yönü oku
        damageArrowPivot = UIKit.Rect("DamageArrow", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        damageArrow = UIKit.Image(damageArrowPivot, new Color(1f, 0.2f, 0.15f, 0f), "Arrow");
        damageArrow.rectTransform.anchoredPosition = new Vector2(0f, 210f);
        damageArrow.rectTransform.sizeDelta = new Vector2(150f, 12f);

        // Hitmarker (4 çizgi, X şeklinde)
        hitmarker = UIKit.Rect("Hitmarker", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        for (int i = 0; i < 4; i++)
        {
            float angle = 45f + i * 90f;
            Image line = UIKit.Image(hitmarker, Color.white, "Line");
            line.rectTransform.sizeDelta = new Vector2(4f, 16f);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            line.rectTransform.anchoredPosition = Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, 17f, 0f);
            hitmarkerLines.Add(line);
        }
        hitmarker.gameObject.SetActive(false);

        // Puan bildirimleri (nişangâhın altında)
        feed = UIKit.Rect("Feed", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(700f, 300f));
        var feedLayout = UIKit.VerticalLayout(feed.gameObject, 0, 2f, TextAnchor.UpperCenter, false);
        feedLayout.childControlHeight = false;

        // Puan ve şarjör (sağ alt)
        RectTransform ammoPanel = UIKit.Rect("Ammo", transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-44f, 40f), new Vector2(360f, 150f));
        scoreText = UIKit.Text(ammoPanel, "0", 22f, UIKit.TextDim, TextAlignmentOptions.BottomRight);
        scoreText.rectTransform.anchorMin = new Vector2(0f, 1f);
        scoreText.rectTransform.anchorMax = new Vector2(1f, 1f);
        scoreText.rectTransform.pivot = new Vector2(1f, 0f);
        scoreText.rectTransform.sizeDelta = new Vector2(0f, 30f);
        scoreText.rectTransform.anchoredPosition = Vector2.zero;

        ammoText = UIKit.Text(ammoPanel, "", 64f, Color.white, TextAlignmentOptions.BottomRight, true);
        ammoText.rectTransform.anchorMin = new Vector2(0f, 0f);
        ammoText.rectTransform.anchorMax = new Vector2(1f, 1f);
        ammoText.rectTransform.offsetMin = new Vector2(0f, 26f);
        ammoText.rectTransform.offsetMax = Vector2.zero;

        ammoHint = UIKit.Text(ammoPanel, "", 18f, UIKit.Gold, TextAlignmentOptions.BottomRight, true);
        ammoHint.rectTransform.anchorMin = new Vector2(0f, 0f);
        ammoHint.rectTransform.anchorMax = new Vector2(1f, 0f);
        ammoHint.rectTransform.pivot = new Vector2(1f, 0f);
        ammoHint.rectTransform.sizeDelta = new Vector2(0f, 24f);

        reloadBar = UIKit.Image(ammoPanel, UIKit.Gold, "ReloadBar");
        reloadBar.rectTransform.anchorMin = new Vector2(1f, 0f);
        reloadBar.rectTransform.anchorMax = new Vector2(1f, 0f);
        reloadBar.rectTransform.pivot = new Vector2(1f, 0f);
        reloadBar.rectTransform.anchoredPosition = new Vector2(0f, -8f);
        reloadBar.rectTransform.sizeDelta = new Vector2(0f, 4f);

        // Alarm şeridi
        RectTransform alarm = UIKit.Rect("Alarm", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(520f, 70f));
        UIKit.Image(alarm, new Color(0.55f, 0.05f, 0.04f, 0.75f), "Bg").rectTransform.sizeDelta = new Vector2(520f, 70f);
        alarmGroup = alarm.gameObject.AddComponent<CanvasGroup>();
        alarmGroup.alpha = 0f;
        alarmText = UIKit.Text(alarm, "ALARM!\n<size=17>Düşmanlar seni arıyor — siper al</size>", 30f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(alarmText.rectTransform);

        warningText = UIKit.Text(transform, "", 22f, UIKit.Red, TextAlignmentOptions.Center, true);
        warningText.rectTransform.anchorMin = warningText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        warningText.rectTransform.anchoredPosition = new Vector2(0f, 150f);
        warningText.rectTransform.sizeDelta = new Vector2(800f, 40f);

        BuildBallistics(ammoPanel);

        maskText = UIKit.Text(transform, "", 22f, new Color(0.55f, 0.85f, 1f), TextAlignmentOptions.Center, true);
        maskText.rectTransform.anchorMin = maskText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        maskText.rectTransform.pivot = new Vector2(0.5f, 1f);
        maskText.rectTransform.anchoredPosition = new Vector2(0f, -122f);
        maskText.rectTransform.sizeDelta = new Vector2(900f, 34f);
        maskText.outlineWidth = 0.2f;
        maskText.outlineColor = new Color32(0, 0, 0, 220);

        GameEvents.ShotHit += OnShotHit;
        GameEvents.KillConfirmed += OnKill;
        GameEvents.AlarmRaised += OnAlarm;
        GameEvents.PlayerDamaged += OnPlayerDamaged;
        GameEvents.BodyFound += OnBodyFound;
        mission.ScoreAwarded += OnScore;
    }

    // =====================================================================
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (!player)
        {
            player = FindAnyObjectByType<FixedControllerPro>();
            if (player) playerHealth = player.GetComponent<PlayerHealth>();
        }
        if (!gun) gun = FindAnyObjectByType<SniperGunNew>();

        bool cinematic = BulletCamera.Instance && BulletCamera.Instance.IsActive;

        UpdateHitmarker(dt);
        if (!cinematic) UpdateFeed(dt);
        UpdateAmmo();
        UpdateAlarm(dt);
        UpdateDamage(dt);
        UpdateHeartbeat(dt);
        UpdateMarkers(cinematic);
        UpdateBallistics(cinematic);
        UpdateVitals(cinematic);
        UpdateTagMarkers(cinematic);
        UpdateMasking();

        shownScore = (int)Mathf.MoveTowards(shownScore, mission ? mission.Score : 0, Mathf.Max(20f, dt * 2000f));
        scoreText.text = $"PUAN  <color=#FFFFFF><b>{shownScore:N0}</b></color>";
    }

    // ---------------------------------------------------------------------
    void OnShotHit(bool hitEnemy)
    {
        if (!hitEnemy) return;
        hitmarkerTimer = 0.28f;
        hitmarkerKill = false;
        Sfx.PlayUI(Sfx.Hitmarker, 0.7f);
    }

    void OnKill(KillInfo info)
    {
        hitmarkerTimer = 0.45f;
        hitmarkerKill = true;
        Sfx.PlayUI(Sfx.Kill, 0.8f);
    }

    void UpdateHitmarker(float dt)
    {
        hitmarkerTimer -= dt;
        bool show = hitmarkerTimer > 0f;
        if (hitmarker.gameObject.activeSelf != show) hitmarker.gameObject.SetActive(show);
        if (!show) return;

        float t = hitmarkerTimer / (hitmarkerKill ? 0.45f : 0.28f);
        float scale = hitmarkerKill ? 1.3f + (1f - t) * 0.3f : 1f + (1f - t) * 0.25f;
        hitmarker.localScale = Vector3.one * scale;
        Color c = hitmarkerKill ? UIKit.Red : Color.white;
        c.a = Mathf.Clamp01(t * 1.5f);
        foreach (Image line in hitmarkerLines) line.color = c;
    }

    void OnScore(string label, int points)
    {
        TextMeshProUGUI line = UIKit.Text(feed, $"{label.ToUpperInvariant()}  <color=#FFC74D>+{points}</color>", 22f, Color.white,
            TextAlignmentOptions.Center, true);
        line.rectTransform.sizeDelta = new Vector2(700f, 30f);
        line.outlineWidth = 0.12f;
        line.outlineColor = new Color32(0, 0, 0, 180);
        feedLines.Add((line, 2.8f));
        if (feedLines.Count > 5)
        {
            Destroy(feedLines[0].text.gameObject);
            feedLines.RemoveAt(0);
        }
    }

    void UpdateFeed(float dt)
    {
        for (int i = feedLines.Count - 1; i >= 0; i--)
        {
            var (text, life) = feedLines[i];
            life -= dt;
            if (life <= 0f)
            {
                Destroy(text.gameObject);
                feedLines.RemoveAt(i);
                continue;
            }
            feedLines[i] = (text, life);
            Color c = text.color;
            c.a = Mathf.Clamp01(life / 0.5f) * Mathf.Clamp01((2.8f - life) / 0.12f);
            text.color = c;
        }
    }

    void UpdateAmmo()
    {
        if (!gun) { ammoText.text = ""; return; }
        string reserve = gun.InfiniteReserve ? "∞" : gun.ActiveReserve.ToString();
        string magColor = gun.ActiveAmmo == 0 ? "#FF6A5E" : "#FFFFFF";
        ammoText.text = $"<color={magColor}>{gun.ActiveAmmo}</color><size=32><color=#9A9A9A> / {reserve}</color></size>";

        if (gun.ActiveReloading)
        {
            ammoHint.text = "ŞARJÖR DEĞİŞTİRİLİYOR";
            reloadBar.rectTransform.sizeDelta = new Vector2(220f * gun.ActiveReloadProgress, 4f);
        }
        else
        {
            reloadBar.rectTransform.sizeDelta = new Vector2(0f, 4f);
            ammoHint.text = gun.ActiveAmmo == 0
                ? (gun.ActiveReserve > 0 ? "R: ŞARJÖR DEĞİŞTİR" : "MERMİ BİTTİ")
                : "";
        }
    }

    void OnAlarm(Vector3 source)
    {
        alarmFlash = 1f;
        Sfx.PlayUI(Sfx.Siren, 0.55f);
    }

    void UpdateAlarm(float dt)
    {
        bool active = GameEvents.AlarmActive && mission && mission.IsPlaying;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        alarmFlash = Mathf.MoveTowards(alarmFlash, 0f, dt * 0.25f);
        alarmGroup.alpha = active ? Mathf.Max(0.35f, alarmFlash) * pulse : 0f;

        // Uyarılar (öncelik sırasıyla): keskin nişancı nişan alıyor > projektör > ceset bulundu
        bodyFoundTimer -= dt;
        float sniperAim = SoldierBrain.SniperAimProgress;
        bool spotted = false;
        foreach (Searchlight s in Searchlight.All) if (s.SeesPlayer && !GameEvents.AlarmActive) { spotted = true; break; }

        Grenade grenade = NearestGrenade(out float grenadeDistance);
        PressureDirector pressure = PressureDirector.Instance;
        if (grenade && mission && mission.IsPlaying)
        {
            warningText.text = $"EL BOMBASI!  {DirectionArrow(grenade.transform.position)}  {grenadeDistance:0} m  <size=17>— uzaklaş ya da siper al</size>";
            warningText.color = UIKit.Red;
            warningText.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 22f);
        }
        else if (sniperAim >= 0f && mission && mission.IsPlaying)
        {
            warningText.text = "KESKİN NİŞANCI NİŞAN ALIYOR — SİPER AL!";
            warningText.color = UIKit.Red;
            warningText.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * (8f + sniperAim * 20f));
        }
        else if (spotted)
        {
            warningText.text = "PROJEKTÖR IŞIĞINDASIN!";
            warningText.color = UIKit.Red;
            warningText.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 12f);
        }
        else if (pressure && pressure.NearestPusher > 0f && pressure.NearestPusher < 55f && mission && mission.IsPlaying)
        {
            warningText.text = $"DÜŞMAN YAKLAŞIYOR  {DirectionArrow(pressure.NearestPusherPosition)}  {pressure.NearestPusher:0} m";
            warningText.color = Color.Lerp(UIKit.Gold, UIKit.Red, pressure.Tension);
            warningText.alpha = 0.6f + 0.25f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(3f, 9f, pressure.Tension));
        }
        else if (bodyFoundTimer > 0f)
        {
            warningText.text = "Bir asker cesedi buldu! <size=17>— alarm vermeden onu durdur</size>";
            warningText.color = UIKit.Gold;
            warningText.alpha = Mathf.Clamp01(bodyFoundTimer / 0.5f);
        }
        else if (Convoy.Instance && Convoy.Instance.State == Convoy.Phase.Fleeing && !Convoy.Instance.VipOnFoot
                 && Convoy.Instance.Vip && !Convoy.Instance.Vip.IsDead)
        {
            warningText.text = $"KONVOY KAÇIYOR! <size=17>— hedefin kalan yolu {Mathf.CeilToInt(Convoy.Instance.VipRemainingDistance)} m</size>";
            warningText.color = UIKit.Gold;
            warningText.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
        }
        else warningText.text = "";
    }

    float bodyFoundTimer, heartTimer;

    const float GrenadeWarnRange = 11f;

    Grenade NearestGrenade(out float distance)
    {
        distance = float.MaxValue;
        Grenade best = null;
        if (!player) return null;
        foreach (Grenade g in Grenade.All)
        {
            float d = Vector3.Distance(g.transform.position, player.transform.position);
            if (d < distance) { distance = d; best = g; }
        }
        return distance < GrenadeWarnRange ? best : null;
    }

    /// <summary>Oyuncunun baktığı yöne göre ok: ön ↑, sağ →, arka ↓, sol ←.</summary>
    string DirectionArrow(Vector3 world)
    {
        if (!player) return "";
        Vector3 to = world - player.transform.position;
        float a = Mathf.DeltaAngle(player.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        if (Mathf.Abs(a) < 45f) return "↑";
        if (Mathf.Abs(a) > 135f) return "↓";
        return a > 0f ? "→" : "←";
    }

    /// <summary>Can azaldıkça ya da düşman yaklaştıkça hızlanan kalp atışı.</summary>
    void UpdateHeartbeat(float dt)
    {
        if (!mission || !mission.IsPlaying || !playerHealth || playerHealth.IsDead || GameTime.Paused) return;
        float wound = Mathf.InverseLerp(0.45f, 0.1f, playerHealth.Normalized);
        float tension = PressureDirector.Instance ? PressureDirector.Instance.Tension * 0.8f : 0f;
        float stress = Mathf.Max(wound, tension);
        if (stress < 0.12f) { heartTimer = 0f; return; }
        heartTimer -= dt;
        if (heartTimer > 0f) return;
        heartTimer = Mathf.Lerp(1.05f, 0.5f, stress);
        Sfx.PlayUI(Sfx.Heartbeat, Mathf.Lerp(0.2f, 0.75f, stress));
    }

    void OnBodyFound(Vector3 position)
    {
        bodyFoundTimer = 3f;
        Sfx.PlayUI(Sfx.DryFire, 0.6f);
    }

    void OnPlayerDamaged(float amount, Vector3 from)
    {
        damageFlash = Mathf.Min(1f, damageFlash + amount / 40f);
        lastDamageFrom = from;
        arrowTimer = 1.4f;
    }

    void UpdateDamage(float dt)
    {
        damageFlash = Mathf.MoveTowards(damageFlash, 0f, dt * 1.4f);
        float lowHealth = playerHealth ? Mathf.Clamp01(1f - playerHealth.Normalized / 0.5f) : 0f;
        float pulse = lowHealth > 0f ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
        damageVignette.color = new Color(0.7f, 0f, 0f, Mathf.Clamp01(damageFlash * 0.8f + lowHealth * 0.55f * pulse));

        arrowTimer -= dt;
        if (arrowTimer > 0f && player && player.playerCamera)
        {
            Vector3 to = lastDamageFrom - player.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1f) { damageArrow.color = Color.clear; return; } // düşme hasarı: yön yok
            Vector3 fwd = player.playerCamera.transform.forward;
            float angle = Vector3.SignedAngle(new Vector3(fwd.x, 0f, fwd.z), new Vector3(to.x, 0f, to.z), Vector3.up);
            damageArrowPivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
            damageArrow.color = new Color(1f, 0.2f, 0.15f, Mathf.Clamp01(arrowTimer / 0.6f) * 0.85f);
        }
        else damageArrow.color = Color.clear;
    }

    // ---------------------------------------------------------------------
    void BuildBallistics(RectTransform ammoPanel)
    {
        ballisticRoot = UIKit.Rect("Ballistics", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        foreach (float d in TickDistances)
        {
            Image line = UIKit.Image(ballisticRoot, new Color(1f, 0.85f, 0.4f, 0.9f), "Tick");
            line.rectTransform.sizeDelta = new Vector2(26f, 2f);
            TextMeshProUGUI label = UIKit.Text(line.rectTransform, Mathf.RoundToInt(d / 100f).ToString(), 15f,
                new Color(1f, 0.85f, 0.4f, 0.95f), TextAlignmentOptions.MidlineLeft, true);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.anchoredPosition = new Vector2(5f, 0f);
            label.rectTransform.sizeDelta = new Vector2(30f, 20f);
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(0, 0, 0, 200);
            dropTicks.Add((line, label));
        }

        scopeReadout = UIKit.Text(transform, "", 19f, new Color(1f, 0.9f, 0.65f), TextAlignmentOptions.Center, true);
        scopeReadout.rectTransform.anchorMin = scopeReadout.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        scopeReadout.rectTransform.pivot = new Vector2(0.5f, 0f);
        scopeReadout.rectTransform.anchoredPosition = new Vector2(0f, 70f);
        scopeReadout.rectTransform.sizeDelta = new Vector2(1000f, 60f);
        scopeReadout.outlineWidth = 0.2f;
        scopeReadout.outlineColor = new Color32(0, 0, 0, 220);
        scopeReadout.lineSpacing = 6f;

        hipReadout = UIKit.Text(ammoPanel, "", 16f, UIKit.TextDim, TextAlignmentOptions.BottomRight);
        hipReadout.rectTransform.anchorMin = new Vector2(0f, 1f);
        hipReadout.rectTransform.anchorMax = new Vector2(1f, 1f);
        hipReadout.rectTransform.pivot = new Vector2(1f, 0f);
        hipReadout.rectTransform.anchoredPosition = new Vector2(0f, 32f);
        hipReadout.rectTransform.sizeDelta = new Vector2(0f, 24f);

        // Dürbündeyken: NEFES ve ODAK barları (etiketli, ne işe yaradıkları belli)
        RectTransform vitals = UIKit.Rect("ScopeVitals", transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(520f, 52f));
        scopeVitals = vitals.gameObject.AddComponent<CanvasGroup>();
        scopeVitals.alpha = 0f;
        scopeVitals.blocksRaycasts = false;
        (breathLabel, breathFill) = VitalBar(vitals, 26f, new Color(0.55f, 0.85f, 1f));
        (focusLabel, focusFill) = VitalBar(vitals, 0f, UIKit.Gold);
    }

    (TextMeshProUGUI, Image) VitalBar(RectTransform parent, float y, Color color)
    {
        TextMeshProUGUI label = UIKit.Text(parent, "", 15f, color, TextAlignmentOptions.MidlineRight, true);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0f, 0f);
        label.rectTransform.pivot = new Vector2(0f, 0f);
        label.rectTransform.anchoredPosition = new Vector2(0f, y);
        label.rectTransform.sizeDelta = new Vector2(190f, 20f);
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(0, 0, 0, 200);

        Image bg = UIKit.Image(parent, new Color(0f, 0f, 0f, 0.55f), "BarBG");
        bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0f, 0f);
        bg.rectTransform.pivot = new Vector2(0f, 0f);
        bg.rectTransform.anchoredPosition = new Vector2(200f, y + 6f);
        bg.rectTransform.sizeDelta = new Vector2(300f, 8f);

        Image fill = UIKit.Image(bg.rectTransform, color, "Fill");
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill.rectTransform.sizeDelta = new Vector2(300f, 0f);
        return (label, fill);
    }

    /// <summary>Sahnedeki can barını bulur ve eski etiketsiz nefes barını kapatır (bir kez).</summary>
    void HookVitals()
    {
        if (vitalsHooked || !player) return;
        vitalsHooked = true;

        // Sahnedeki tasarım: Canvas/Health/HealthBarBG/<dolgu>
        GameObject bg = GameObject.Find("HealthBarBG");
        if (bg && bg.transform.childCount > 0 && bg.transform.GetChild(0).TryGetComponent(out Image fill))
        {
            healthFillImage = fill;
            healthFill = fill.rectTransform;
            healthBaseColor = fill.color;
            healthBaseScale = healthFill.localScale;
            // Sola dayalı kısalsın
            Vector2 size = healthFill.rect.size;
            Vector2 oldPivot = healthFill.pivot;
            healthFill.pivot = new Vector2(0f, oldPivot.y);
            healthFill.anchoredPosition += new Vector2((0f - oldPivot.x) * size.x * healthBaseScale.x, 0f);
        }
        else
        {
            // Yedek: sol altta ince can barı
            RectTransform root = UIKit.Rect("HealthFallback", transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(44f, 44f), new Vector2(320f, 34f));
            UIKit.Text(root, "CAN", 15f, UIKit.TextDim, TextAlignmentOptions.TopLeft, true).rectTransform.sizeDelta = new Vector2(100f, 18f);
            Image back = UIKit.Image(root, new Color(0f, 0f, 0f, 0.55f), "BG");
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = new Vector2(0f, 0f);
            back.rectTransform.pivot = Vector2.zero;
            back.rectTransform.sizeDelta = new Vector2(320f, 10f);
            healthFillImage = UIKit.Image(back.rectTransform, new Color(0.85f, 0.25f, 0.2f), "Fill");
            healthFill = healthFillImage.rectTransform;
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax = new Vector2(0f, 1f);
            healthFill.pivot = new Vector2(0f, 0.5f);
            healthFill.sizeDelta = new Vector2(320f, 0f);
            healthBaseColor = healthFillImage.color;
            healthBaseScale = Vector3.one;
        }

        // Dürbün içindeki etiketsiz nefes barı yerine kendi etiketli barımız var
        if (player.breathBarCG) player.breathBarCG.gameObject.SetActive(false);
        player.breathBar = null;
        player.breathBarCG = null;
    }

    void UpdateVitals(bool cinematic)
    {
        HookVitals();

        if (healthFill && playerHealth)
        {
            float n = playerHealth.Normalized;
            healthFill.localScale = new Vector3(healthBaseScale.x * n, healthBaseScale.y, healthBaseScale.z);
            Color low = new Color(0.95f, 0.15f, 0.12f, healthBaseColor.a);
            float pulse = n < 0.35f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            healthFillImage.color = Color.Lerp(healthBaseColor, low, Mathf.Clamp01((1f - n) * 1.4f) * (0.7f + 0.3f * pulse));
        }

        bool scoped = gun && gun.IsScoped && !cinematic && player;
        scopeVitals.alpha = Mathf.MoveTowards(scopeVitals.alpha, scoped ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        if (!player || !gun) return;

        float breath = player.BreathNormalized;
        breathFill.rectTransform.sizeDelta = new Vector2(300f * breath, 0f);
        breathFill.color = player.IsOutOfBreath ? UIKit.Red : new Color(0.55f, 0.85f, 1f);
        breathLabel.text = player.IsOutOfBreath ? "NEFES  <size=12>NEFESSİZ</size>"
                         : player.IsHoldingBreath ? "NEFES  <size=12>TUTULUYOR</size>"
                         : "NEFES  <size=12>[SHIFT] TUT</size>";

        float focus = gun.FocusNormalized;
        focusFill.rectTransform.sizeDelta = new Vector2(300f * focus, 0f);
        focusFill.color = gun.IsFocusLocked ? new Color(0.6f, 0.5f, 0.3f) : UIKit.Gold;
        focusLabel.text = gun.IsFocusLocked ? "ODAK  <size=12>DOLUYOR</size>"
                        : gun.IsFocusing ? "ODAK  <size=12>AĞIR ÇEKİM</size>"
                        : "ODAK  <size=12>[F] YAVAŞLAT</size>";
    }

    void UpdateBallistics(bool cinematic)
    {
        bool scoped = gun && gun.IsScoped && !cinematic && gun.ViewCamera && mission && mission.IsPlaying;
        if (ballisticRoot.gameObject.activeSelf != scoped) ballisticRoot.gameObject.SetActive(scoped);
        scopeReadout.text = "";
        hipReadout.text = "";
        if (!gun) return;

        Camera cam = gun.ViewCamera;
        string windText = WindText(cam);

        if (!scoped)
        {
            if (gun.JustSwitched)
            {
                hipReadout.text = SlotText();
                return;
            }
            if (gun.SidearmDrawn)
            {
                hipReadout.text = StanceText(true) + $"<color=#FFFFFF>{gun.ActiveName.ToUpperInvariant()}</color>";
                return;
            }
            hipReadout.text = StanceText(true) +
                              (string.IsNullOrEmpty(gun.WeaponName) ? "" : $"<color=#FFFFFF>{gun.WeaponName.ToUpperInvariant()}</color>   ·   ") +
                              $"SIFIR {Mathf.RoundToInt(gun.ZeroDistance)} m   ·   RÜZGÂR {windText}" +
                              (gun.HasSuppressor ? "   ·   <color=#8FD3FF>SUSTURUCU</color>" : "");
            return;
        }

        // Çentikler: her mesafede merminin düşeceği yer (rüzgâr dahil)
        float halfH = canvasRect.rect.height * 0.5f;
        float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 right = cam.transform.right;
        float lastShownY = 0f;   // nişangâh merkezi
        for (int i = 0; i < dropTicks.Count; i++)
        {
            float d = TickDistances[i];
            var (line, label) = dropTicks[i];
            float drop = gun.DropAt(d);
            float drift = Vector3.Dot(gun.DriftAt(d), right);
            float y = drop / d / tanHalf * halfH;
            float x = drift / d / tanHalf * halfH;
            // Okunaklılık: bir öncekine (veya merkeze) çok yakın çentikleri gizle
            bool show = Mathf.Abs(d - gun.ZeroDistance) > 25f && Mathf.Abs(y - lastShownY) >= 14f && Mathf.Abs(y) < halfH * 0.85f;
            if (line.gameObject.activeSelf != show) line.gameObject.SetActive(show);
            if (show)
            {
                line.rectTransform.anchoredPosition = new Vector2(x, y);
                lastShownY = y;
            }
        }

        // Bilgi satırı
        string range = gun.RangeToTarget > 0f ? $"{Mathf.RoundToInt(gun.RangeToTarget)} m" : "--";
        string line2 = "";
        if (gun.RangeToTarget > 0f)
        {
            float r = gun.RangeToTarget;
            float drop = gun.DropAt(r);
            float drift = Vector3.Dot(gun.DriftAt(r), right);
            string dropDir = drop < 0f ? "↓" : "↑";
            string driftDir = drift > 0f ? "→" : "←";
            line2 = $"\n<size=16>Bu mesafede: düşüş {Mathf.Abs(drop):0.00} m {dropDir}   ·   sapma {Mathf.Abs(drift):0.00} m {driftDir}</size>";
        }
        string noise = SoundMasking.IsActive
            ? $"<color=#8FD3FF>SES ~{Mathf.RoundToInt(gun.CurrentNoiseRadius)} m (maske)</color>"
            : $"SES <color=#FFFFFF>~{Mathf.RoundToInt(gun.CurrentNoiseRadius)} m</color>";
        scopeReadout.text = StanceText(false) + $"<color=#FFFFFF>{gun.Magnification:0}x</color>   ·   SIFIR <color=#FFFFFF>{Mathf.RoundToInt(gun.ZeroDistance)} m</color>   ·   " +
                            $"MESAFE <color=#FFFFFF>{range}</color>   ·   RÜZGÂR <color=#FFFFFF>{windText}</color>   ·   {noise}{line2}";
    }

    /// <summary>Duruş göstergesi: yüzüstü / iki ayak / eğilmiş (ayaktayken boş).</summary>
    /// <summary>Silah değişince: yuvalar, eldeki sarı.</summary>
    string SlotText()
    {
        string text = "";
        for (int i = 1; i <= 3; i++)
        {
            string n = gun.SlotName(i);
            if (n == null) continue;
            if (text != "") text += "   ";
            text += i == gun.ActiveSlot ? $"<color=#FFC74D>{i} {n.ToUpperInvariant()}</color>" : $"{i} {n}";
        }
        return text;
    }

    string StanceText(bool hip)
    {
        if (!player) return "";
        if (player.BipodDeployed) return "<color=#9BE36B>İKİ AYAK AÇIK</color>   ·   ";
        if (player.IsProne) return player.BipodAvailable ? "<color=#9BE36B>YÜZÜSTÜ</color> <size=80%>(durunca iki ayak açılır)</size>   ·   "
                                                         : "<color=#9BE36B>YÜZÜSTÜ</color>   ·   ";
        if (player.IsCrouched && hip) return "EĞİLMİŞ   ·   ";
        return "";
    }

    /// <summary>Rüzgâr hızı ve kameraya göre yönü (ok).</summary>
    static string WindText(Camera cam)
    {
        Vector3 w = Wind.Current;
        float speed = w.magnitude;
        if (speed < 0.2f || !cam) return "sakin";
        float side = Vector3.Dot(w, cam.transform.right);
        float fwd = Vector3.Dot(w, Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized);
        string arrow = Mathf.Abs(side) >= Mathf.Abs(fwd) ? (side > 0f ? "→" : "←") : (fwd > 0f ? "↑" : "↓");
        return $"{speed:0.0} m/s {arrow}";
    }

    void UpdateMarkers(bool cinematic)
    {
        Camera cam = player && player.playerCamera && player.playerCamera.enabled ? player.playerCamera : null;
        int used = 0;

        if (cam && !cinematic && mission && mission.IsPlaying)
        {
            foreach (SoldierBrain s in SoldierBrain.All)
            {
                float witness = s.WitnessProgress;
                bool combat = s.CurrentState == SoldierBrain.State.Combat;
                if (s.Awareness < 0.08f && witness <= 0f && !combat) continue;

                Vector3 world = (s.Head ? s.Head.position : s.transform.position + Vector3.up * 1.7f) + Vector3.up * 0.7f;
                Vector3 screen = cam.WorldToScreenPoint(world);
                bool behind = screen.z < 0f;
                if (behind) screen = new Vector3(Screen.width - screen.x, Screen.height - screen.y, 0f);

                bool offscreen = behind || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height;
                if (offscreen && s.Awareness < 0.35f && !combat && witness <= 0f) continue;

                float margin = 40f;
                screen.x = Mathf.Clamp(screen.x, margin, Screen.width - margin);
                screen.y = Mathf.Clamp(screen.y, margin, Screen.height - margin);

                TextMeshProUGUI m = GetMarker(used++);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
                m.rectTransform.anchoredPosition = local;

                if (combat && s.IsCallingAlarm && !GameEvents.AlarmActive)
                {
                    // Telsize uzanıyor: vurursan alarm çalmaz (sarıdan kırmızıya, gittikçe hızlanan nabız)
                    float w = s.WitnessProgress;
                    m.text = "!";
                    m.color = Color.Lerp(UIKit.Gold, UIKit.Red, w);
                    m.fontSize = 44f + Mathf.Sin(Time.unscaledTime * (8f + w * 14f)) * 6f;
                }
                else if (combat)
                {
                    m.text = "!";
                    m.color = UIKit.Red;
                    m.fontSize = 46f;
                }
                else if (witness > 0f)
                {
                    m.text = "!";
                    m.color = Color.Lerp(UIKit.Gold, UIKit.Red, witness);
                    m.fontSize = 40f + witness * 10f;
                }
                else
                {
                    m.text = "?";
                    m.color = Color.Lerp(new Color(1f, 1f, 1f, 0.5f), UIKit.Gold, s.Awareness);
                    m.fontSize = 30f + s.Awareness * 14f;
                }
            }
        }

        for (int i = used; i < markers.Count; i++)
            if (markers[i].gameObject.activeSelf) markers[i].gameObject.SetActive(false);
    }

    /// <summary>İşaretli düşmanlar: ▼ ve mesafe, duvar arkasında soluk; ekran dışındaysa kenarda.</summary>
    void UpdateTagMarkers(bool cinematic)
    {
        Camera cam = player && player.playerCamera && player.playerCamera.enabled ? player.playerCamera : null;
        int used = 0;
        if (cam && !cinematic && mission && mission.IsPlaying)
        {
            foreach (EnemyTag tag in EnemyTag.All)
            {
                if (!tag || !tag.Health || tag.Health.IsDead) continue;
                Vector3 world = tag.MarkerPosition + Vector3.up * 1.2f;
                Vector3 screen = cam.WorldToScreenPoint(world);
                bool behind = screen.z < 0f;
                if (behind) screen = new Vector3(Screen.width - screen.x, Screen.height - screen.y, 0f);
                float margin = 50f;
                screen.x = Mathf.Clamp(screen.x, margin, Screen.width - margin);
                screen.y = Mathf.Clamp(screen.y, margin, Screen.height - margin);

                TextMeshProUGUI m = GetTagMarker(used++);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
                m.rectTransform.anchoredPosition = local;

                float dist = Vector3.Distance(cam.transform.position, tag.MarkerPosition);
                bool visible = !behind && TagVisible(cam.transform.position, tag);
                Color c = TagColor;
                c.a = visible ? 1f : 0.45f;
                m.color = c;
                m.text = $"▼\n<size=14>{Mathf.RoundToInt(dist)} m</size>";
            }
        }
        for (int i = used; i < tagMarkers.Count; i++)
            if (tagMarkers[i].gameObject.activeSelf) tagMarkers[i].gameObject.SetActive(false);
    }

    bool TagVisible(Vector3 from, EnemyTag tag)
    {
        Vector3 to = tag.MarkerPosition - from;
        int count = Physics.RaycastNonAlloc(from, to.normalized, tagHits, to.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = tagHits[i].collider;
            if (c.transform.IsChildOf(tag.transform)) continue;
            if (player && System.Array.IndexOf(player.OwnColliders, c) >= 0) continue;
            return false;
        }
        return true;
    }

    TextMeshProUGUI GetTagMarker(int index)
    {
        while (tagMarkers.Count <= index)
        {
            TextMeshProUGUI t = UIKit.Text(transform, "▼", 26f, TagColor, TextAlignmentOptions.Center, true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(90f, 60f);
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 220);
            t.lineSpacing = -20f;
            tagMarkers.Add(t);
        }
        TextMeshProUGUI m = tagMarkers[index];
        if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
        return m;
    }

    /// <summary>Ses maskesi göstergesi: olay sırasında "şimdi ateş et", hemen öncesinde "yaklaşıyor".</summary>
    void UpdateMasking()
    {
        if (!mission || !mission.IsPlaying) { maskText.text = ""; return; }
        if (SoundMasking.IsActive)
        {
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f);
            maskText.alpha = pulse;
            maskText.text = $"SES MASKESİ  ·  {SoundMasking.EventName}  ·  {Mathf.CeilToInt(SoundMasking.Remaining)} sn  <size=16>— şimdi ateş et, duyulmazsın</size>";
        }
        else if (SoundMasking.TimeToNext >= 0f && SoundMasking.TimeToNext < 5f)
        {
            maskText.alpha = 0.6f;
            maskText.text = $"<size=17>Gürültü yaklaşıyor… {Mathf.CeilToInt(SoundMasking.TimeToNext)}</size>";
        }
        else maskText.text = "";
    }

    TextMeshProUGUI GetMarker(int index)
    {
        while (markers.Count <= index)
        {
            TextMeshProUGUI t = UIKit.Text(transform, "?", 34f, Color.white, TextAlignmentOptions.Center, true);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(60f, 60f);
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 220);
            markers.Add(t);
        }
        TextMeshProUGUI m = markers[index];
        if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
        return m;
    }
}
