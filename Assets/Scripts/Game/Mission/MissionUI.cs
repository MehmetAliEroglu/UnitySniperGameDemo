using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Görev arayüzü. MissionManager tarafından kodla oluşturulur; sahnede kurulum gerekmez.
/// - Sol üst: görev listesi (ilerlemeyle)
/// - Başlangıç: brifing
/// - Görev güncellenince: bildirim
/// - Esc: duraklatma menüsü
/// - Bitiş: sonuç ekranı (yıldızlar, puan, istatistik, butonlar)
/// </summary>
public class MissionUI : MonoBehaviour
{
    const string GreenHex = "#8BE38F";
    const string RedHex = "#FF7A6E";
    const string GreyHex = "#9A9A9A";
    const string GoldHex = "#FFC74D";

    MissionManager mission;

    TextMeshProUGUI objectiveText;
    CanvasGroup objectiveGroup;

    CanvasGroup briefingGroup;
    float briefingTimer;

    CanvasGroup toastGroup;
    TextMeshProUGUI toastText;
    float toastTimer;
    readonly Queue<string> toastQueue = new Queue<string>();

    CanvasGroup pauseGroup;
    bool paused;

    CanvasGroup resultGroup;
    TextMeshProUGUI resultHeader, resultSubtitle, resultBest, resultScore, resultStats, resultObjectives;
    readonly List<Image> stars = new List<Image>();
    Button nextButton;
    float resultTime;
    bool resultShown;
    int starsAnnounced;

    float refreshTimer;

    // Kariyer paneli (sonuç ekranının sağında)
    RectTransform careerPanel, careerBarFill;
    TextMeshProUGUI careerRank, careerXp, careerLevelUp, careerLines, careerExtra;
    CareerResult careerResult;
    int careerLevelShown;

    static MissionUI current;

    public static MissionUI Create(MissionManager mission)
    {
        var go = new GameObject("MissionUI");
        var ui = go.AddComponent<MissionUI>();
        ui.Build(mission);
        current = ui;
        return ui;
    }

    /// <summary>Ekranın ortasında kısa bir duyuru gösterir (sıraya girer). Görev olayları için.</summary>
    public static void Announce(string text)
    {
        if (!current) return;
        current.toastQueue.Enqueue(text);
        Sfx.PlayUI(Sfx.TagPing, 0.45f);
    }

    /// <summary>Kolun bağlantısı kesildi: oyun duraklar (konsolların da şartı).</summary>
    void OnPadLost()
    {
        if (!mission || !mission.IsPlaying || resultShown || GameTime.Paused) return;
        SetPaused(true);
        pauseNote.text = $"<color={RedHex}>Oyun kolunun bağlantısı kesildi</color>";
    }

    void OnDestroy()
    {
        Pad.Lost -= OnPadLost;
        if (current == this) current = null;
        if (!mission) return;
        mission.ObjectivesChanged -= RefreshObjectives;
        mission.ObjectiveResolved -= OnObjectiveResolved;
        mission.MissionEnded -= ShowResult;
        if (paused) GameTime.SetPaused(false);
    }

    // =====================================================================
    #region Kurulum
    void Build(MissionManager m)
    {
        mission = m;
        UIKit.CreateCanvas(gameObject, 50);

        BuildObjectivePanel();
        BuildBriefing();
        BuildToast();
        BuildPause();
        BuildResult();
        BuildCareerPanel();

        mission.ObjectivesChanged += RefreshObjectives;
        mission.ObjectiveResolved += OnObjectiveResolved;
        mission.MissionEnded += ShowResult;
        Pad.Lost += OnPadLost;

        briefingTimer = mission.briefingDuration;
        RefreshObjectives();
    }

    void BuildObjectivePanel()
    {
        RectTransform panel = UIKit.Rect("Objectives", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(580f, 0f));
        panel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        objectiveGroup = panel.gameObject.AddComponent<CanvasGroup>();
        objectiveGroup.blocksRaycasts = false;
        var layout = UIKit.VerticalLayout(panel.gameObject, 16, 0f);
        layout.padding = new RectOffset(18, 18, 14, 14);

        objectiveText = UIKit.Text(panel, "", 21f, Color.white);
        objectiveText.lineSpacing = 8f;
    }

    void BuildBriefing()
    {
        RectTransform root = UIKit.Rect("Briefing", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1100f, 0f));
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        briefingGroup = root.gameObject.AddComponent<CanvasGroup>();
        briefingGroup.blocksRaycasts = false;
        var layout = UIKit.VerticalLayout(root.gameObject, 30, 10f, TextAnchor.UpperCenter);
        layout.padding = new RectOffset(40, 40, 26, 30);

        var label = UIKit.Text(root, "GÖREV", 20f, UIKit.Gold, TextAlignmentOptions.Center);
        label.characterSpacing = 12f;
        var title = UIKit.Text(root, mission.missionTitle, 46f, Color.white, TextAlignmentOptions.Center, true);
        title.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        var body = UIKit.Text(root, "", 23f, new Color(0.88f, 0.88f, 0.88f), TextAlignmentOptions.Center);
        Pad.Prompt(body, mission.briefing ?? "");
        body.gameObject.SetActive(!string.IsNullOrEmpty(mission.briefing));
    }

    void BuildToast()
    {
        RectTransform root = UIKit.Rect("Toast", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 70f));
        toastGroup = root.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastText = UIKit.Text(root, "", 30f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(toastText.rectTransform);
        toastText.outlineWidth = 0.15f;
        toastText.outlineColor = new Color32(0, 0, 0, 200);
    }

    void BuildPause()
    {
        RectTransform root = UIKit.Rect("Pause", transform);
        UIKit.Stretch(root);
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
        pauseGroup = root.gameObject.AddComponent<CanvasGroup>();
        pauseGroup.alpha = 0f;
        pauseGroup.blocksRaycasts = false;
        pauseGroup.interactable = false;

        RectTransform card = UIKit.Rect("Card", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 0f));
        card.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        UIKit.VerticalLayout(card.gameObject, 40, 14f, TextAnchor.UpperCenter);

        UIKit.Text(card, "DURAKLATILDI", 44f, UIKit.Gold, TextAlignmentOptions.Center, true);
        pauseNote = UIKit.Text(card, mission.missionTitle, 22f, UIKit.TextDim, TextAlignmentOptions.Center);

        UIKit.Button(card, "DEVAM ET", () => SetPaused(false), new Vector2(540f, 62f));
        UIKit.Button(card, "YENİDEN BAŞLA", () => { SetPaused(false); mission.RestartLevel(); }, new Vector2(540f, 62f));
        UIKit.Button(card, "ANA MENÜ", () => { SetPaused(false); mission.LoadMainMenu(); }, new Vector2(540f, 62f));

        var help = UIKit.Text(card, "", 18f, UIKit.TextDim, TextAlignmentOptions.Center);
        Pad.Prompt(help,
            $"<color={GoldHex}>KONTROLLER</color>\n" +
            "WASD hareket  ·  Shift koş  ·  C eğil  ·  Z yüzüstü yat (iki ayak)  ·  Boşluk zıpla\n" +
            "Sağ tık dürbün  ·  Shift (dürbünde) nefes tut  ·  F odaklan\n" +
            "Sol tık ateş  ·  R şarjör  ·  1 tüfek  ·  2 tabanca  ·  3 boş el (en hızlı koşu)  ·  I silahı incele  ·  B mermi kamerası  ·  M harita\n" +
            "Nişan alırken tekerlek: yakınlaştırma (4x-12x)  ·  Q/E: sıfırlama mesafesi\n" +
            "Dürbündeki çentikler (2, 3, 4…) o mesafede merminin düşeceği yeri gösterir, rüzgâr dahil\n" +
            "Dürbünde T / orta tık: düşmanı işaretle  ·  SES MASKESİ sırasında atışlar duyulmaz\n" +
            "Dürbünsüz atış isabetsizdir; dürbüne girince yarım saniye bekle, mermi tam nişangâha gitsin",
            $"<color={GoldHex}>KONTROLLER</color>\n" +
            "Sol çubuk hareket  ·  {L3} koş  ·  {B} eğil  ·  {B} basılı tut: yüzüstü yat  ·  {A} zıpla\n" +
            "{LT} dürbün  ·  {RT} ateş  ·  {X} şarjör  ·  {Y} tüfek / tabanca  ·  {Y} basılı tut: boş el (en hızlı koşu)\n" +
            "Dürbünde {LB} nefes tut  ·  {RB} odaklan  ·  {R3} düşmanı işaretle\n" +
            "Dürbünde yön yukarı/aşağı: yakınlaştırma (4x-12x)  ·  sol/sağ: sıfırlama mesafesi\n" +
            "Yön yukarı: silahı incele  ·  Yön sol: mermi kamerası  ·  {VIEW} harita  ·  {MENU} duraklat\n" +
            "Dürbündeki çentikler (2, 3, 4…) o mesafede merminin düşeceği yeri gösterir, rüzgâr dahil\n" +
            "Dürbünsüz atış isabetsizdir; dürbüne girince yarım saniye bekle, mermi tam nişangâha gitsin");
        help.lineSpacing = 10f;
    }

    void BuildCareerPanel()
    {
        Transform resultRoot = resultGroup.transform;
        careerPanel = UIKit.Rect("Career", resultRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(450f, 0f));
        careerPanel.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(careerPanel.gameObject, 30, 10f);
        layout.padding = new RectOffset(30, 30, 26, 28);

        var title = UIKit.Text(careerPanel, "KARİYER", 18f, UIKit.Gold, TextAlignmentOptions.Left, true);
        title.characterSpacing = 8f;
        careerRank = UIKit.Text(careerPanel, "", 32f, Color.white, TextAlignmentOptions.Left, true);

        RectTransform bar = UIKit.Rect("XpBar", careerPanel);
        UIKit.Layout(bar, 14f);
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
        careerBarFill = UIKit.Rect("Fill", bar);
        careerBarFill.anchorMin = Vector2.zero;
        careerBarFill.anchorMax = new Vector2(0f, 1f);
        careerBarFill.offsetMin = careerBarFill.offsetMax = Vector2.zero;
        careerBarFill.gameObject.AddComponent<Image>().color = UIKit.Gold;

        careerXp = UIKit.Text(careerPanel, "", 17f, UIKit.TextDim, TextAlignmentOptions.Left);
        careerLevelUp = UIKit.Text(careerPanel, "", 26f, UIKit.Gold, TextAlignmentOptions.Left, true);
        careerLines = UIKit.Text(careerPanel, "", 17f, Color.white, TextAlignmentOptions.Left);
        careerLines.lineSpacing = 6f;
        careerExtra = UIKit.Text(careerPanel, "", 17f, Color.white, TextAlignmentOptions.Left);
        careerExtra.lineSpacing = 6f;
        careerPanel.gameObject.SetActive(false);
    }

    void ShowCareer()
    {
        careerResult = CareerTracker.LastResult;
        careerPanel.gameObject.SetActive(careerResult != null);
        if (careerResult == null) return;
        CareerResult r = careerResult;
        careerLevelShown = r.levelBefore;
        careerLevelUp.text = "";

        var lines = new StringBuilder();
        foreach (var (label, xp) in r.lines)
        {
            if (lines.Length > 0) lines.Append('\n');
            lines.Append(xp > 0 ? $"{label}<pos=78%><color={GoldHex}>+{xp}</color>" : $"<color={GreyHex}>{label}</color>");
        }
        careerLines.text = lines.ToString();

        var extra = new StringBuilder();
        if (!string.IsNullOrEmpty(r.weaponName))
        {
            int max = Career.MasteryThresholds.Length;
            if (r.masteryAfter > r.masteryBefore)
                extra.Append($"<color={GoldHex}>{r.weaponName} USTALIĞI {r.masteryAfter}</color>\n<size=15><color={GreyHex}>Açıldı: {Career.MasteryRewards[r.masteryAfter - 1]}</color></size>");
            else if (r.masteryAfter < max)
                extra.Append($"<color={GreyHex}>{r.weaponName} ustalığı {r.masteryAfter}  ·  {r.masteryPointsAfter}/{Career.MasteryThresholds[r.masteryAfter]}</color>");
            else
                extra.Append($"<color={GreyHex}>{r.weaponName}: en yüksek ustalık</color>");
        }
        foreach (ChallengeDef c in r.challenges)
            extra.Append($"\n<color={GreenHex}>■ {c.name}</color> <size=15><color={GreyHex}>{c.description}</color></size>");
        foreach (string rec in r.records)
            extra.Append($"\n<color={GoldHex}>YENİ REKOR</color>  {rec}");
        careerExtra.text = extra.ToString();
        UpdateCareerBar(r.xpBefore);
    }

    void UpdateCareerBar(int xp)
    {
        int level = Career.LevelFor(xp);
        careerRank.text = $"{Career.RankName(level)}  <size=18><color={GreyHex}>seviye {level}</color></size>";
        float fill = Career.LevelProgress(xp);
        careerBarFill.anchorMax = new Vector2(fill, 1f);
        string next = level >= Career.MaxLevel ? "en yüksek rütbe" : $"{xp - Career.XpForLevel(level):N0} / {Career.XpForLevel(level + 1) - Career.XpForLevel(level):N0} XP";
        careerXp.text = $"{next}   <color={GoldHex}>+{careerResult.xpGained:N0} XP</color>";
    }

    void AnimateCareer()
    {
        if (careerResult == null) return;
        CareerResult r = careerResult;
        float t = Mathf.Clamp01((resultTime - 1.4f) / 1.8f);
        t = 1f - (1f - t) * (1f - t);
        int xp = Mathf.RoundToInt(Mathf.Lerp(r.xpBefore, r.xpAfter, t));
        UpdateCareerBar(xp);

        int level = Career.LevelFor(xp);
        if (level > careerLevelShown)
        {
            careerLevelShown = level;
            int gained = level - r.levelBefore;
            careerLevelUp.text = $"RÜTBE ATLADIN!\n<size=18><color=#FFFFFF>+{gained} yetenek puanı  ·  ana menü → KARİYER</color></size>";
            Sfx.PlayUI(Sfx.Star, 0.8f);
        }
        if (careerLevelUp.text.Length > 0)
            careerLevelUp.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f));
    }

    void BuildResult()
    {
        RectTransform root = UIKit.Rect("Result", transform);
        UIKit.Stretch(root);
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        resultGroup = root.gameObject.AddComponent<CanvasGroup>();
        resultGroup.alpha = 0f;
        resultGroup.blocksRaycasts = false;
        resultGroup.interactable = false;

        RectTransform card = UIKit.Rect("Card", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 0f));
        card.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(card.gameObject, 44, 14f, TextAnchor.UpperCenter);
        layout.padding = new RectOffset(54, 54, 40, 40);

        resultHeader = UIKit.Text(card, "", 50f, UIKit.Gold, TextAlignmentOptions.Center, true);
        resultSubtitle = UIKit.Text(card, "", 22f, UIKit.TextDim, TextAlignmentOptions.Center);

        RectTransform starRow = UIKit.Rect("Stars", card);
        var starLayout = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        starLayout.spacing = 30f;
        starLayout.childAlignment = TextAnchor.MiddleCenter;
        starLayout.childControlWidth = false;
        starLayout.childControlHeight = false;
        UIKit.Layout(starRow, 90f);
        for (int i = 0; i < 3; i++) stars.Add(UIKit.Diamond(starRow, 48f, new Color(1f, 1f, 1f, 0.12f)));

        resultBest = UIKit.Text(card, "YENİ REKOR!", 22f, UIKit.Gold, TextAlignmentOptions.Center, true);
        resultScore = UIKit.Text(card, "", 26f, Color.white, TextAlignmentOptions.Center);
        resultStats = UIKit.Text(card, "", 22f, Color.white);
        resultStats.lineSpacing = 8f;
        resultObjectives = UIKit.Text(card, "", 20f, Color.white);
        resultObjectives.lineSpacing = 8f;

        RectTransform buttons = UIKit.Rect("Buttons", card);
        var buttonLayout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        buttonLayout.spacing = 16f;
        buttonLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonLayout.childControlWidth = false;
        buttonLayout.childControlHeight = false;
        UIKit.Layout(buttons, 70f);

        UIKit.Button(buttons, "TEKRAR OYNA", () => mission.RestartLevel(), new Vector2(230f, 62f));
        nextButton = UIKit.Button(buttons, "SONRAKİ GÖREV", () => mission.LoadNextLevel(), new Vector2(230f, 62f));
        UIKit.Button(buttons, "ANA MENÜ", () => mission.LoadMainMenu(), new Vector2(230f, 62f));
    }
    #endregion

    // =====================================================================
    #region Güncelleme
    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if ((Input.GetKeyDown(KeyCode.Escape) || Pad.Pause || (paused && Pad.Back)) && mission.IsPlaying && !resultShown &&
            FullMapController.ClosedFrame != Time.frameCount && !RangeDirector.JustClosed)
        {
            // Harita gibi başka bir sistem oyunu durdurduysa Esc'e karışma
            if (paused || !GameTime.Paused) SetPaused(!paused);
        }
        pauseGroup.alpha = Mathf.MoveTowards(pauseGroup.alpha, paused ? 1f : 0f, dt * 8f);

        if (briefingTimer > 0f && !paused) briefingTimer -= dt;
        float briefingTarget = briefingTimer > 0f && mission.IsPlaying ? 1f : 0f;
        briefingGroup.alpha = Mathf.MoveTowards(briefingGroup.alpha, briefingTarget, dt * (briefingTarget > 0f ? 3f : 1.2f));

        if (toastTimer > 0f)
        {
            toastTimer -= dt;
            toastGroup.alpha = Mathf.Clamp01(Mathf.Min(toastTimer / 0.4f, (2.6f - toastTimer) / 0.15f));
        }
        else if (toastQueue.Count > 0)
        {
            toastText.text = toastQueue.Dequeue();
            toastTimer = 2.6f;
        }
        else toastGroup.alpha = 0f;

        refreshTimer -= dt;
        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.25f;
            RefreshObjectives();
        }

        objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, resultShown || paused ? 0f : 1f, dt * 4f);

        if (resultShown) AnimateResult(dt);
    }

    TextMeshProUGUI pauseNote;

    void SetPaused(bool value)
    {
        if (paused == value) return;
        pauseNote.text = mission.missionTitle;
        paused = value;
        GameTime.SetPaused(value);
        pauseGroup.blocksRaycasts = value;
        pauseGroup.interactable = value;

        var player = FindAnyObjectByType<FixedControllerPro>();
        if (player) player.lockCursor = !value;
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
    }

    void RefreshObjectives()
    {
        if (!objectiveText || !mission) return;

        var sb = new StringBuilder();
        sb.Append($"<size=17><color={GoldHex}><cspace=4>GÖREV</cspace></color>  <b>{mission.missionTitle}</b></size>\n");
        foreach (Objective o in mission.Objectives) sb.Append('\n').Append(FormatObjective(o, true));
        objectiveText.text = sb.ToString();
    }

    static string FormatObjective(Objective o, bool showProgress)
    {
        string prefix = o.optional ? $"<color={GoldHex}>BONUS</color>  " : "";
        string progress = showProgress && !string.IsNullOrEmpty(o.Progress) ? $"  <color={GreyHex}>{o.Progress}</color>" : "";

        switch (o.State)
        {
            case Objective.Status.Completed:
                return $"<color={GreenHex}>■</color>  {prefix}<color={GreenHex}>{o.Description}</color>";
            case Objective.Status.Failed:
                return $"<color={RedHex}>■</color>  {prefix}<color={RedHex}><s>{o.Description}</s></color>";
            default:
                if (o.IsLocked) return $"<color={GreyHex}>□  {prefix}<i>{o.Description}</i>  (kilitli)</color>";
                return $"□  {prefix}{o.Description}{progress}";
        }
    }

    void OnObjectiveResolved(Objective o)
    {
        string text = o.State == Objective.Status.Completed
            ? $"<color={GreenHex}>{(o.optional ? "BONUS TAMAMLANDI" : "GÖREV GÜNCELLENDİ")}</color>\n<size=22>{o.Description}</size>"
            : $"<color={RedHex}>{(o.optional ? "BONUS KAÇIRILDI" : "GÖREV BAŞARISIZ")}</color>\n<size=22>{o.Description}</size>";
        toastQueue.Enqueue(text);
        Sfx.PlayUI(o.State == Objective.Status.Completed ? Sfx.Star : Sfx.DryFire, 0.6f);
        RefreshObjectives();
    }

    void ShowResult()
    {
        bool success = mission.State == MissionManager.MissionState.Success;
        if (paused) SetPaused(false);

        resultHeader.text = success ? "GÖREV TAMAMLANDI" : "GÖREV BAŞARISIZ";
        resultHeader.color = success ? UIKit.Gold : UIKit.Red;
        resultSubtitle.text = success ? mission.missionTitle : $"{mission.missionTitle}  ·  {mission.FailReason}";
        if (mission.survivalMode)
        {
            SurvivalDirector d = SurvivalDirector.Instance;
            int waves = d ? d.WavesCompleted : 0;
            int best = Mathf.RoundToInt(Career.Record("best_wave"));
            resultHeader.text = "HAYATTA KALMA SONA ERDİ";
            resultHeader.color = UIKit.Gold;
            resultSubtitle.text = $"{waves} dalga atlatıldı  ·  rekor {best}  ·  {mission.FailReason}";
        }
        resultBest.gameObject.SetActive(success && mission.IsNewBest);
        stars[0].transform.parent.parent.gameObject.SetActive(success);

        var score = new StringBuilder();
        score.Append($"<size=20><color={GreyHex}>PUAN</color></size>\n<size=46><b>{mission.Score:N0}</b></size>");
        foreach (var (label, points) in mission.EndBonuses)
            score.Append($"\n<size=18><color={GreyHex}>{label}</color>  <color={GoldHex}>+{points}</color></size>");
        score.Append($"\n<size=22><color={GoldHex}>+{mission.CreditsEarned:N0} KREDİ</color></size>" +
                     $"<size=17><color={GreyHex}>   ·   toplam {Progression.Credits:N0} — cephanelikte harca</color></size>");
        resultScore.text = score.ToString();

        resultStats.text =
            $"Süre<pos=60%><b>{FormatTime(mission.ElapsedTime)}</b>\n" +
            $"Etkisiz hale getirilen<pos=60%><b>{mission.Kills}</b>\n" +
            $"Kafadan vuruş<pos=60%><b>{mission.Headshots}</b>\n" +
            $"En uzun atış<pos=60%><b>{Mathf.RoundToInt(mission.LongestShot)} m</b>\n" +
            $"İsabet<pos=60%><b>%{Mathf.RoundToInt(mission.Accuracy * 100f)}</b>  <color={GreyHex}>({mission.EnemyHits}/{mission.ShotsFired})</color>";

        var sb = new StringBuilder();
        foreach (Objective o in mission.Objectives)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(FormatObjective(o, false));
        }
        resultObjectives.text = sb.ToString();

        nextButton.gameObject.SetActive(mission.HasNextLevel);

        var canvas = GetComponent<Canvas>();
        if (canvas) canvas.enabled = true;
        resultGroup.blocksRaycasts = true;
        resultGroup.interactable = true;
        resultShown = true;
        resultTime = 0f;
        UIFocus.Reset(0.9f, nextButton.gameObject.activeSelf ? nextButton : null);    // son atışın tuşu düğmeye basmasın
        starsAnnounced = 0;
        foreach (Image s in stars) s.transform.localScale = Vector3.zero;
        ShowCareer();
    }

    void AnimateResult(float dt)
    {
        resultTime += dt;
        resultGroup.alpha = Mathf.Clamp01(resultTime / 0.35f);
        AnimateCareer();

        for (int i = 0; i < stars.Count; i++)
        {
            bool earned = i < mission.Stars;
            float t = Mathf.Clamp01((resultTime - 0.5f - i * 0.32f) / 0.3f);
            float scale = t <= 0f ? 0f : 1f + Mathf.Sin(t * Mathf.PI) * 0.35f;
            stars[i].transform.localScale = Vector3.one * scale;
            stars[i].color = earned ? UIKit.Gold : new Color(1f, 1f, 1f, 0.12f);

            if (t > 0f && i >= starsAnnounced && mission.State == MissionManager.MissionState.Success)
            {
                starsAnnounced = i + 1;
                if (earned) Sfx.PlayUI(Sfx.Star, 0.7f);
            }
        }
    }

    static string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m}:{s:00}";
    }
    #endregion
}
