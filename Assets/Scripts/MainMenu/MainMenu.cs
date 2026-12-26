using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü. Arayüz kodla kurulur (sahnedeki eski butonlar gizlenir).
/// - Arka planda seçili levelin dünyası canlı kurulur, kamera etrafında döner, askerler devriye gezer.
/// - OYNA: level seçimi (yıldızlar, kilitler, görev özeti)
/// - AYARLAR: hassasiyet, görüş alanı, ses, fare ters çevirme, kilitleri aç / ilerlemeyi sıfırla
/// </summary>
public partial class MainMenu : MonoBehaviour
{
    // Eski butonların çağırdığı metotlar (geriye dönük uyumluluk)
    public void PlayGame() => LevelSession.Play(FirstUnfinishedLevel());
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    CanvasGroup mainView, levelView, settingsView, armoryView;

    // Cephanelik
    ArmoryCategory armoryCategory = ArmoryCategory.Weapon;
    RectTransform armoryList;
    TextMeshProUGUI armoryCredits, mainCredits, detailLoadout;
    readonly List<(Image bg, ArmoryCategory cat)> armoryTabs = new List<(Image, ArmoryCategory)>();
    CanvasGroup returnViewAfterArmory;
    CanvasGroup activeView;

    readonly List<(Button button, Image bg, Image[] stars, TextMeshProUGUI title)> cards = new List<(Button, Image, Image[], TextMeshProUGUI)>();
    TextMeshProUGUI detailTitle, detailWorld, detailTagline, detailObjectives, detailBest;
    Button startButton;
    TextMeshProUGUI startLabel;
    int selectedLevel;

    // Önizleme dünyası
    GameObject previewRoot;
    WorldLayout previewLayout;
    int previewLevel = -1;
    Camera menuCamera;
    float orbitAngle;
    CanvasGroup fade;
    float fadeTarget;

    // =====================================================================
    void Start()
    {
        GameTime.SetPaused(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = GameSettings.Volume;
        MusicDirector.Create(WorldTheme.Training, true);

        // Sahnedeki eski menüyü gizle (bu script onun altında olsa da çalışmaya devam eder)
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;

        menuCamera = Camera.main;
        if (menuCamera)
        {
            menuCamera.farClipPlane = 1500f;
            menuCamera.fieldOfView = 50f;
        }

        selectedLevel = FirstUnfinishedLevel();
        BuildUI();
        ShowView(mainView);
        ShowPreview(selectedLevel);
    }

    static int FirstUnfinishedLevel()
    {
        for (int i = 0; i < LevelCatalog.Count; i++)
            if (!LevelProgress.IsCompleted(LevelCatalog.Get(i).id) && LevelSession.IsUnlocked(i)) return i;
        return 0;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        foreach (CanvasGroup v in new[] { mainView, levelView, settingsView, armoryView, careerView })
        {
            float target = v == activeView ? 1f : 0f;
            v.alpha = Mathf.MoveTowards(v.alpha, target, dt * 5f);
            v.blocksRaycasts = v.interactable = v == activeView;
        }

        fade.alpha = Mathf.MoveTowards(fade.alpha, fadeTarget, dt * 3f);

        if (Input.GetKeyDown(KeyCode.Escape) && activeView != mainView) ShowView(mainView);

        OrbitCamera(dt);
    }

    // =====================================================================
    #region Önizleme dünyası
    void ShowPreview(int levelIndex)
    {
        if (levelIndex == previewLevel) return;
        previewLevel = levelIndex;
        StopAllCoroutines();
        StartCoroutine(SwapPreview(levelIndex));
    }

    System.Collections.IEnumerator SwapPreview(int levelIndex)
    {
        // Kısa karartma ile dünya değişimi
        fadeTarget = 1f;
        while (fade.alpha < 0.98f && previewRoot) yield return null;

        if (previewRoot) Destroy(previewRoot);
        foreach (WeatherFX w in FindObjectsByType<WeatherFX>(FindObjectsSortMode.None)) Destroy(w.gameObject);
        yield return null;

        LevelInfo info = LevelCatalog.Get(levelIndex);
        previewRoot = new GameObject("MenuPreview_" + info.theme);
        previewLayout = WorldBuilder.Build(info.theme, info.seed, previewRoot.transform, true);
        WorldBuilder.ApplyAtmosphere(info.theme);
        SoldierBrain.SetCoverPoints(previewLayout.coverPoints);
        foreach (SoldierSpawn s in previewLayout.soldiers)
            SoldierFactory.Create(s, previewLayout.style, previewRoot.transform, previewLayout.sightRange, true);
        if (menuCamera) WeatherFX.Create(previewLayout.weather, menuCamera.transform);
        Wind.Create(info.windSpeed, info.windGust, info.windDirection);
        AmbienceDirector.Create(info.theme, info.theme == WorldTheme.NightBase ? new Vector3(0f, 0f, 150f) : (Vector3?)null);

        orbitAngle = 200f;
        fadeTarget = 0f;
    }

    void OrbitCamera(float dt)
    {
        if (!menuCamera || previewLayout == null) return;
        orbitAngle += dt * 3.5f;
        Vector3 focus = previewLayout.focus;
        float r = 85f;
        Vector3 pos = focus + new Vector3(Mathf.Sin(orbitAngle * Mathf.Deg2Rad) * r, 32f, Mathf.Cos(orbitAngle * Mathf.Deg2Rad) * r);
        menuCamera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus + Vector3.up * 2f - pos));
    }
    #endregion

    // =====================================================================
    #region Arayüz
    void BuildUI()
    {
        var host = new GameObject("MenuUI");
        UIKit.CreateCanvas(host, 10);
        Transform root = host.transform;

        // Sol taraf karartma geçişi
        Image gradient = UIKit.Image(root, Color.white, "Gradient");
        gradient.sprite = UIKit.GradientSprite;
        gradient.rectTransform.anchorMin = new Vector2(0f, 0f);
        gradient.rectTransform.anchorMax = new Vector2(0.75f, 1f);
        gradient.rectTransform.offsetMin = gradient.rectTransform.offsetMax = Vector2.zero;

        Image vignette = UIKit.Image(root, new Color(0f, 0f, 0f, 0.55f), "Vignette");
        vignette.sprite = UIKit.VignetteSprite;
        UIKit.Stretch(vignette.rectTransform);

        // Başlık
        RectTransform titleBlock = UIKit.Rect("Title", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -90f), new Vector2(900f, 220f));
        var title = UIKit.Text(titleBlock, "SNIPER", 128f, Color.white, TextAlignmentOptions.TopLeft, true);
        title.characterSpacing = 18f;
        UIKit.Stretch(title.rectTransform);
        Image accent = UIKit.Image(titleBlock, UIKit.Gold, "Accent");
        accent.rectTransform.anchorMin = accent.rectTransform.anchorMax = new Vector2(0f, 0f);
        accent.rectTransform.pivot = new Vector2(0f, 0f);
        accent.rectTransform.anchoredPosition = new Vector2(6f, 48f);
        accent.rectTransform.sizeDelta = new Vector2(120f, 5f);
        var tagline = UIKit.Text(titleBlock, "TEK ATIŞ.  TEK ŞANS.", 24f, UIKit.TextDim, TextAlignmentOptions.BottomLeft, true);
        tagline.characterSpacing = 10f;
        UIKit.Stretch(tagline.rectTransform);

        mainView = BuildMainView(root);
        levelView = BuildLevelView(root);
        settingsView = BuildSettingsView(root);
        armoryView = BuildArmoryView(root);
        careerView = BuildCareerView(root);

        var version = UIKit.Text(root, "Prototip · Unity 6", 16f, new Color(1f, 1f, 1f, 0.35f), TextAlignmentOptions.BottomRight);
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(1f, 0f);
        version.rectTransform.pivot = new Vector2(1f, 0f);
        version.rectTransform.anchoredPosition = new Vector2(-30f, 20f);
        version.rectTransform.sizeDelta = new Vector2(400f, 30f);

        // Dünya değişiminde karartma
        Image fadeImg = UIKit.Image(root, Color.black, "Fade");
        UIKit.Stretch(fadeImg.rectTransform);
        fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f;
        fade.blocksRaycasts = false;
    }

    CanvasGroup View(Transform root, string name)
    {
        RectTransform rt = UIKit.Rect(name, root);
        UIKit.Stretch(rt);
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    void ShowView(CanvasGroup view)
    {
        activeView = view;
        if (view == levelView) RefreshLevelCards();
        if (view == armoryView) RefreshArmory();
        if (view == careerView) RefreshCareer();
        UpdateMainRank();
        if (mainCredits) mainCredits.text = $"<color=#FFC74D>{Progression.Credits:N0}</color> kredi";
    }

    void OpenArmory(CanvasGroup returnTo)
    {
        returnViewAfterArmory = returnTo;
        ShowView(armoryView);
    }

    CanvasGroup BuildMainView(Transform root)
    {
        CanvasGroup view = View(root, "MainView");
        RectTransform col = UIKit.Rect("Buttons", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -137f), new Vector2(420f, 0f));
        UIKit.VerticalLayout(col.gameObject, 0, 10f);

        int next = FirstUnfinishedLevel();
        UIKit.Button(col, next > 0 ? $"DEVAM ET  ·  {LevelCatalog.Get(next).title.ToUpperInvariant()}" : "OYNA",
            () => LevelSession.Play(FirstUnfinishedLevel()), new Vector2(420f, 56f), 21f);
        UIKit.Button(col, "GÖREV SEÇ", () => ShowView(levelView), new Vector2(420f, 56f));
        int bestWave = Mathf.RoundToInt(Career.Record("best_wave"));
        UIKit.Button(col, bestWave > 0 ? $"HAYATTA KAL  ·  REKOR {bestWave}. DALGA" : "HAYATTA KAL", () => LevelSession.PlaySurvival(), new Vector2(420f, 56f), 21f);
        // Açık arazi: sabit harita ve her seferinde yeni harita
        RectTransform wide = UIKit.Rect("Frontier", col);
        var wideLayout = wide.gameObject.AddComponent<HorizontalLayoutGroup>();
        wideLayout.spacing = 10f;
        wideLayout.childControlWidth = wideLayout.childControlHeight = false;
        UIKit.Layout(wide, 56f);
        UIKit.Button(wide, "CEPHENİN ÖTESİ", () => LevelSession.PlayFrontier(LevelCatalog.FrontierSeed), new Vector2(245f, 56f), 20f);
        UIKit.Button(wide, "YENİ HARİTA", () => LevelSession.PlayFrontier(Random.Range(1, 100000)), new Vector2(165f, 56f), 17f);
        UIKit.Button(col, "ATIŞ POLİGONU", () => LevelSession.PlaySandbox(), new Vector2(420f, 56f));
        UIKit.Button(col, "CEPHANELİK", () => OpenArmory(mainView), new Vector2(420f, 56f));
        UIKit.Button(col, "KARİYER", () => ShowView(careerView), new Vector2(420f, 56f));
        UIKit.Button(col, "AYARLAR", () => ShowView(settingsView), new Vector2(420f, 56f));
        UIKit.Button(col, "ÇIKIŞ", QuitGame, new Vector2(420f, 56f));

        int totalStars = LevelCatalog.Levels.Sum(l => LevelProgress.GetBestStars(l.id));
        var progress = UIKit.Text(col, $"<color=#FFC74D>◊</color> {totalStars} / {LevelCatalog.Count * 3} yıldız", 20f, UIKit.TextDim);
        UIKit.Layout(progress, 40f);
        mainCredits = UIKit.Text(col, "", 20f, UIKit.TextDim);
        UIKit.Layout(mainCredits, 30f);
        mainRank = UIKit.Text(col, "", 20f, UIKit.TextDim);
        UIKit.Layout(mainRank, 30f);
        return view;
    }

    CanvasGroup BuildLevelView(Transform root)
    {
        CanvasGroup view = View(root, "LevelView");

        // Sol: level kartları
        RectTransform list = UIKit.Rect("Levels", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -110f), new Vector2(560f, 0f));
        UIKit.VerticalLayout(list.gameObject, 0, 10f);

        for (int i = 0; i < LevelCatalog.Count; i++)
        {
            int index = i;
            LevelInfo info = LevelCatalog.Get(i);

            RectTransform card = UIKit.Rect("Card" + i, list);
            UIKit.Layout(card, 88f);
            Image bg = card.gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => { Sfx.PlayUI(Sfx.UIClick); SelectLevel(index); });
            UIKit.AddHoverSound(card.gameObject);

            var number = UIKit.Text(card, $"{i + 1:00}", 40f, UIKit.Gold, TextAlignmentOptions.Center, true);
            number.rectTransform.anchorMin = new Vector2(0f, 0f);
            number.rectTransform.anchorMax = new Vector2(0f, 1f);
            number.rectTransform.pivot = new Vector2(0f, 0.5f);
            number.rectTransform.sizeDelta = new Vector2(90f, 0f);

            var cardTitle = UIKit.Text(card, "", 26f, Color.white, TextAlignmentOptions.BottomLeft, true);
            cardTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            cardTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            cardTitle.rectTransform.offsetMin = new Vector2(95f, 0f);
            cardTitle.rectTransform.offsetMax = new Vector2(-150f, -10f);

            var world = UIKit.Text(card, info.worldName.ToUpperInvariant(), 16f, UIKit.TextDim, TextAlignmentOptions.TopLeft);
            world.characterSpacing = 6f;
            world.rectTransform.anchorMin = new Vector2(0f, 0f);
            world.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            world.rectTransform.offsetMin = new Vector2(95f, 10f);
            world.rectTransform.offsetMax = new Vector2(-150f, -4f);

            RectTransform starRow = UIKit.Rect("Stars", card, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(120f, 40f));
            var h = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 4f;
            h.childAlignment = TextAnchor.MiddleRight;
            h.childControlWidth = h.childControlHeight = false;
            var starImgs = new Image[3];
            for (int s = 0; s < 3; s++) starImgs[s] = UIKit.Diamond(starRow, 18f, Color.white);

            cards.Add((button, bg, starImgs, cardTitle));
        }

        // Sağ: detay paneli
        RectTransform detail = UIKit.Rect("Detail", view.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-90f, 90f), new Vector2(640f, 0f));
        detail.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(detail.gameObject, 34, 10f);
        layout.padding = new RectOffset(38, 38, 32, 34);

        detailWorld = UIKit.Text(detail, "", 18f, UIKit.Gold, TextAlignmentOptions.TopLeft, true);
        detailWorld.characterSpacing = 8f;
        detailTitle = UIKit.Text(detail, "", 50f, Color.white, TextAlignmentOptions.TopLeft, true);
        detailTagline = UIKit.Text(detail, "", 21f, UIKit.TextDim);
        detailObjectives = UIKit.Text(detail, "", 21f, Color.white);
        detailObjectives.lineSpacing = 8f;
        detailBest = UIKit.Text(detail, "", 19f, UIKit.TextDim);
        detailLoadout = UIKit.Text(detail, "", 18f, UIKit.TextDim);
        Button armoryButton = UIKit.Button(detail, "DONANIMI DEĞİŞTİR", () => OpenArmory(levelView), new Vector2(330f, 50f), 18f);
        UIKit.Layout(armoryButton, 50f, 330f);

        RectTransform row = UIKit.Rect("Row", detail);
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 14f;
        rowLayout.childControlWidth = rowLayout.childControlHeight = false;
        UIKit.Layout(row, 70f);
        startButton = UIKit.Button(row, "GÖREVE BAŞLA", () => LevelSession.Play(selectedLevel), new Vector2(330f, 64f), 24f);
        startLabel = startButton.GetComponentInChildren<TextMeshProUGUI>();
        UIKit.Button(row, "GERİ", () => ShowView(mainView), new Vector2(180f, 64f));

        return view;
    }

    void SelectLevel(int index)
    {
        selectedLevel = index;
        RefreshLevelCards();
        ShowPreview(index);
    }

    void RefreshLevelCards()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            var (button, bg, starImgs, title) = cards[i];
            LevelInfo info = LevelCatalog.Get(i);
            bool unlocked = LevelSession.IsUnlocked(i);
            int best = LevelProgress.GetBestStars(info.id);

            title.text = unlocked ? info.title : $"<color=#8A8A8A>{info.title}</color>  <size=16><color=#8A8A8A>KİLİTLİ</color></size>";
            bg.color = i == selectedLevel ? new Color(1f, 0.78f, 0.3f, 0.28f) : new Color(0f, 0f, 0f, unlocked ? 0.55f : 0.35f);
            for (int s = 0; s < 3; s++) starImgs[s].color = s < best ? UIKit.Gold : new Color(1f, 1f, 1f, 0.15f);
        }

        LevelInfo sel = LevelCatalog.Get(selectedLevel);
        bool open = LevelSession.IsUnlocked(selectedLevel);
        int bestStars = LevelProgress.GetBestStars(sel.id);
        detailWorld.text = $"GÖREV {selectedLevel + 1:00}  ·  {sel.worldName.ToUpperInvariant()}";
        detailTitle.text = sel.title;
        detailTagline.text = sel.tagline;
        detailObjectives.text = string.Join("\n", sel.ObjectiveSummary().Select(o =>
            o.StartsWith("BONUS") ? $"<color=#FFC74D>◊</color>  {o}" : $"<color=#FFFFFF>■</color>  {o}"));
        detailBest.text = bestStars > 0 ? $"En iyi sonuç: {bestStars} / 3 yıldız" : open ? "Henüz tamamlanmadı" : "Önceki görevi tamamlayınca açılır";
        startButton.interactable = open;
        startLabel.text = open ? "GÖREVE BAŞLA" : "KİLİTLİ";
        detailLoadout.text = LoadoutSummary();
    }

    CanvasGroup BuildSettingsView(Transform root)
    {
        CanvasGroup view = View(root, "SettingsView");
        RectTransform panel = UIKit.Rect("Settings", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -110f), new Vector2(760f, 0f));
        panel.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(panel.gameObject, 36, 8f);
        layout.padding = new RectOffset(40, 40, 32, 34);

        UIKit.Text(panel, "AYARLAR", 36f, UIKit.Gold, TextAlignmentOptions.TopLeft, true);

        UIKit.Slider(panel, "Fare hassasiyeti", 0.2f, 8f, GameSettings.Sensitivity, v => GameSettings.Sensitivity = v, v => v.ToString("0.0"));
        UIKit.Slider(panel, "Görüş alanı (FOV)", 50f, 95f, GameSettings.Fov, v => GameSettings.Fov = Mathf.Round(v), v => Mathf.RoundToInt(v).ToString());
        UIKit.Slider(panel, "Ses seviyesi", 0f, 1f, GameSettings.Volume, v => GameSettings.Volume = v, v => $"%{Mathf.RoundToInt(v * 100f)}");
        UIKit.Slider(panel, "Müzik", 0f, 1f, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v, v => $"%{Mathf.RoundToInt(v * 100f)}");
        UIKit.Toggle(panel, "Fareyi ters çevir (Y ekseni)", GameSettings.InvertY, v => GameSettings.InvertY = v);
        UIKit.Toggle(panel, "Kan efektleri", GameSettings.BloodEffects, v => GameSettings.BloodEffects = v);
        UIKit.Toggle(panel, "Tüm görevlerin kilidini aç", LevelSession.UnlockAll, v => { LevelSession.UnlockAll = v; RefreshLevelCards(); });

        RectTransform row = UIKit.Rect("Row", panel);
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 14f;
        rowLayout.childControlWidth = rowLayout.childControlHeight = false;
        UIKit.Layout(row, 80f);
        UIKit.Button(row, "KAYDET VE GERİ", () => { GameSettings.Save(); ShowView(mainView); }, new Vector2(330f, 60f));
        UIKit.Button(row, "İLERLEMEYİ SIFIRLA", () => { LevelSession.ResetProgress(); Progression.Reset(); Career.Reset(); RefreshLevelCards(); UpdateMainRank(); }, new Vector2(330f, 60f), 18f);

        RectTransform row2 = UIKit.Rect("Row2", panel);
        var rowLayout2 = row2.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout2.childControlWidth = rowLayout2.childControlHeight = false;
        UIKit.Layout(row2, 60f);
        UIKit.Button(row2, "TEST: +5.000 KREDİ", () => Progression.AddCredits(5000), new Vector2(330f, 50f), 16f);
        UIKit.Button(row2, "TEST: +3.000 XP", () => { Career.AddXp(3000); UpdateMainRank(); }, new Vector2(330f, 50f), 16f);

        return view;
    }

    // =====================================================================
    #region Cephanelik
    static string LoadoutSummary()
    {
        Loadout l = Progression.Current();
        string s = $"Donanım:  <color=#FFFFFF>{l.weapon?.name}</color>  ·  {l.scope?.name}";
        if (l.suppressor) s += "  ·  Susturucu";
        return s;
    }

    CanvasGroup BuildArmoryView(Transform root)
    {
        CanvasGroup view = View(root, "ArmoryView");
        RectTransform panel = UIKit.Rect("Armory", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -60f), new Vector2(1180f, 0f));
        panel.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(panel.gameObject, 30, 12f);
        layout.padding = new RectOffset(36, 36, 28, 30);

        // Başlık + kredi
        RectTransform header = UIKit.Rect("Header", panel);
        UIKit.Layout(header, 50f);
        var title = UIKit.Text(header, "CEPHANELİK", 36f, UIKit.Gold, TextAlignmentOptions.MidlineLeft, true);
        UIKit.Stretch(title.rectTransform);
        armoryCredits = UIKit.Text(header, "", 26f, Color.white, TextAlignmentOptions.MidlineRight, true);
        UIKit.Stretch(armoryCredits.rectTransform);

        // Kategori sekmeleri
        RectTransform tabs = UIKit.Rect("Tabs", panel);
        var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 10f;
        tabLayout.childControlWidth = tabLayout.childControlHeight = false;
        UIKit.Layout(tabs, 52f);
        foreach (ArmoryCategory cat in new[] { ArmoryCategory.Weapon, ArmoryCategory.Scope, ArmoryCategory.Equipment, ArmoryCategory.Skill })
        {
            ArmoryCategory c = cat;
            Button b = UIKit.Button(tabs, Armory.CategoryName(cat), () => { armoryCategory = c; RefreshArmory(); }, new Vector2(260f, 48f), 18f);
            armoryTabs.Add((b.GetComponent<Image>(), cat));
        }

        // Öğe listesi
        RectTransform listArea = UIKit.Rect("ListArea", panel);
        armoryListHeight = UIKit.Layout(listArea, ArmoryListMax);
        armoryList = ScrollList(listArea, 8f);

        RectTransform footer = UIKit.Rect("Footer", panel);
        var footerLayout = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        footerLayout.childControlWidth = footerLayout.childControlHeight = false;
        UIKit.Layout(footer, 64f);
        UIKit.Button(footer, "GERİ", () => ShowView(returnViewAfterArmory ? returnViewAfterArmory : mainView), new Vector2(220f, 56f));
        return view;
    }

    void RefreshArmory()
    {
        armoryCredits.text = $"<color=#FFC74D>{Progression.Credits:N0}</color> <size=18><color=#9A9A9A>KREDİ</color></size>";
        foreach (var (bg, cat) in armoryTabs)
            bg.color = cat == armoryCategory ? new Color(1f, 0.78f, 0.3f, 0.35f) : new Color(1f, 1f, 1f, 0.08f);

        for (int i = armoryList.childCount - 1; i >= 0; i--) Destroy(armoryList.GetChild(i).gameObject);
        int count = 0;
        foreach (ArmoryItem item in Armory.InCategory(armoryCategory)) { BuildArmoryCard(item); count++; }
        // Az öğe varsa panel küçülür; çoksa liste tekerlekle kayar
        armoryListHeight.preferredHeight = armoryListHeight.minHeight = Mathf.Min(ArmoryListMax, count * 112f - 8f);
    }

    const float ArmoryListMax = 5 * 112f - 8f;
    LayoutElement armoryListHeight;

    /// <summary>Alanı dolduran, fare tekerleğiyle kayan dikey liste; içeriğin ekleneceği nesneyi döndürür.</summary>
    static RectTransform ScrollList(RectTransform area, float spacing)
    {
        area.gameObject.AddComponent<RectMask2D>();
        area.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // tekerlek boşluklarda da çalışsın
        RectTransform list = UIKit.Rect("List", area);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = Vector2.one;
        list.pivot = new Vector2(0.5f, 1f);
        list.sizeDelta = list.anchoredPosition = Vector2.zero;
        UIKit.VerticalLayout(list.gameObject, 0, spacing);

        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = area;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        // Sağda ince kaydırma çubuğu: listenin devamı olduğunu gösterir
        RectTransform bar = UIKit.Rect("Scrollbar", area);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1f, 0.5f);
        bar.sizeDelta = new Vector2(5f, 0f);
        bar.anchoredPosition = Vector2.zero;
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
        RectTransform handle = UIKit.Rect("Handle", bar);
        UIKit.Stretch(handle);
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = UIKit.Gold;
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return list;
    }

    void BuildArmoryCard(ArmoryItem item)
    {
        bool owned = Progression.Owns(item.id);
        bool equipped = Progression.IsEquipped(item);
        bool rifle = item.category == ArmoryCategory.Weapon, second = rifle && owned && Progression.SecondWeaponId == item.id;

        RectTransform card = UIKit.Rect(item.id, armoryList);
        UIKit.Layout(card, 104f);
        card.gameObject.AddComponent<Image>().color = equipped || second ? new Color(1f, 0.78f, 0.3f, 0.16f) : new Color(1f, 1f, 1f, 0.05f);

        var name = UIKit.Text(card, item.name + (equipped || second ? $"  <size=15><color=#FFC74D>{(rifle ? equipped ? "1. YUVA" : "3. YUVA" : "SEÇİLİ")}</color></size>" : ""), 25f, Color.white, TextAlignmentOptions.TopLeft, true);
        name.rectTransform.anchorMin = new Vector2(0f, 0f);
        name.rectTransform.anchorMax = new Vector2(1f, 1f);
        name.rectTransform.offsetMin = new Vector2(20f, 10f);
        name.rectTransform.offsetMax = new Vector2(-280f, -10f);

        var info = UIKit.Text(card, item.description + "\n<color=#C8C8C8>" + ItemStats(item) + "</color>", 16f, UIKit.TextDim, TextAlignmentOptions.BottomLeft);
        info.rectTransform.anchorMin = new Vector2(0f, 0f);
        info.rectTransform.anchorMax = new Vector2(1f, 1f);
        info.rectTransform.offsetMin = new Vector2(20f, 10f);
        info.rectTransform.offsetMax = new Vector2(-280f, -40f);
        info.lineSpacing = 4f;

        // Tüfek: hangi yuvada taşınacağı seçilir (2. yuva tabancanın)
        if (rifle && owned)
        {
            SlotButton(card, "1. YUVA", -146f, !equipped, () => Progression.EquippedWeaponId = item.id);
            SlotButton(card, "3. YUVA", -20f, !second && !(equipped && Progression.SecondWeaponId == null), () => Progression.SecondWeaponId = item.id);
            return;
        }

        // Eylem butonu
        string label;
        bool interactable = true;
        UnityEngine.Events.UnityAction action;
        if (!owned)
        {
            bool afford = Progression.Credits >= item.cost;
            label = afford ? $"SATIN AL  ·  {item.cost:N0}" : $"{item.cost:N0} KREDİ";
            interactable = afford;
            action = () => { if (Progression.Buy(item.id)) Sfx.PlayUI(Sfx.Star, 0.7f); RefreshArmory(); };
        }
        else if (item.toggleable)
        {
            label = equipped ? "ÇIKAR" : "TAK";
            action = () => { Progression.SuppressorEquipped = !Progression.SuppressorEquipped; RefreshArmory(); };
        }
        else if (item.category == ArmoryCategory.Scope)
        {
            label = equipped ? "SEÇİLİ" : "SEÇ";
            interactable = !equipped;
            action = () =>
            {
                Progression.EquippedScopeId = item.id;
                RefreshArmory();
            };
        }
        else
        {
            label = "SAHİP";
            interactable = false;
            action = null;
        }

        Button button = UIKit.Button(card, label, action, new Vector2(240f, 56f), 18f);
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-20f, 0f);
        button.interactable = interactable;
    }

    void SlotButton(RectTransform card, string label, float x, bool interactable, System.Action select)
    {
        Button b = UIKit.Button(card, label, () => { select(); RefreshArmory(); }, new Vector2(114f, 56f), 17f);
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        b.interactable = interactable;
    }

    static string ItemStats(ArmoryItem i)
    {
        switch (i.category)
        {
            case ArmoryCategory.Weapon:
                return $"<color=#FFC74D>{Armory.StyleName(i.style)}</color>  ·  Hasar {i.damage:0}  ·  {i.muzzleVelocity:0} m/s  ·  Şarjör {i.magazine}  ·  " +
                       $"Atış aralığı {i.fireCooldown:0.0} sn  ·  Ses %{i.noise * 100f:0}  ·  Rüzgâr %{i.windEffect * 100f:0}" +
                       (i.penetration > 0f ? $"  ·  <color=#FFFFFF>Delme {i.penetration:0.00} m</color>" : "");
            case ArmoryCategory.Scope:
                return "Büyütme: " + string.Join(" · ", i.magnifications.Select(m => $"{m:0}x"));
            default:
                return i.toggleable ? "Takılıp çıkarılabilir" : "Satın alınca her görevde etkin";
        }
    }
    #endregion
    #endregion
}
