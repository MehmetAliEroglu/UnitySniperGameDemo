using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mini harita ve büyük harita (M). Sahnedeki eski harita objelerini gizleyip arayüzü kodla kurar.
/// Açık dünyada kâğıt harita plandan çizilir (FrontierMapPainter); diğer bölümlerde yukarıdan bir kez
/// fotoğraf çekilip aynı kâğıt tonlarına çevrilir. İkisi de hava saldırısının kırmızı alanını gösterir.
/// </summary>
public class FullMapController : MonoBehaviour
{
    [Header("References")]
    public GameObject fullMapPanel;
    public Camera fullMapCamera;
    public Transform playerTransform;
    public FixedControllerPro playerController;

    [Header("Camera World Bounds")]
    public Vector2 worldMin = new Vector2(-100, -100);
    public Vector2 worldMax = new Vector2(100, 100);

    const float MiniSize = 236f, MiniRange = 95f;       // piksel; kenara kadar görünen metre
    const float MapSize = 940f, MaxZoom = 5f;

    static readonly Color Ink = new Color(0.13f, 0.12f, 0.10f), PaperTone = new Color(0.86f, 0.82f, 0.70f), Danger = new Color(0.92f, 0.16f, 0.12f);
    static readonly Color Soot = new Color(0.075f, 0.075f, 0.065f, 0.94f), Bone = new Color(0.94f, 0.92f, 0.85f), Exit = new Color(0.36f, 0.82f, 0.45f);

    Texture2D paper;
    Vector2 origin;             // haritanın sol alt köşesi (x, z)
    float world = 200f;         // haritanın boyu (metre)
    FrontierPlan plan;
    MissionManager mission;
    SniperGunNew gun;
    ReachZoneObjective exit;

    // Mini harita
    CanvasGroup mini;
    RectTransform miniMap;
    Marks miniMarks;
    readonly RectTransform[] winds = new RectTransform[4];
    ArcBar healthArc, staminaArc;       // haritanın solunda can, sağında koşu gücü
    PlayerHealth health;
    CanvasGroup alert;
    TextMeshProUGUI alertText;

    // Büyük harita
    GameObject full;
    CanvasScaler scaler;
    RectTransform sheet;
    Marks fullMarks;
    TextMeshProUGUI status, position;
    readonly List<(RectTransform rt, Vector2 at)> labels = new List<(RectTransform, Vector2)>();
    readonly List<(RectTransform rt, bool vertical, float at)> grid = new List<(RectTransform, bool, float)>();
    bool open, rightPressed;
    /// <summary>Haritanın kapandığı kare: aynı Esc duraklatma menüsünü de açmasın.</summary>
    public static int ClosedFrame { get; private set; } = -1;
    GameObject miniHost;
    float zoom = 1f;
    Vector2 pan, lastMouse;

    // =====================================================================
    #region Kurulum
    void Awake() => HideOldMap();

    void Start()
    {
        mission = FindAnyObjectByType<MissionManager>();
        gun = FindAnyObjectByType<SniperGunNew>();
        plan = LevelSession.Current != null && LevelSession.Current.openWorld ? FrontierBuilder.Current : null;
        BuildMini();
        BuildFull();
        if (plan != null)
        {
            const int px = 1536;
            origin = new Vector2(FrontierPlan.MinX, FrontierPlan.MinZ);
            world = FrontierPlan.Size;
            SetPaper(FrontierMapPainter.Paint(plan, px), px);
        }
        else if (survey)
        {
            origin = Vector2.one * (-surveySize * 0.5f);
            world = surveySize;
            SetPaper(survey);
            // Çizim dünyadan geniş: yalnızca oynanan orta kare gösterilir
            float side = surveySize / surveyCover, edge = (1f - side) * 0.5f;
            miniMap.GetComponent<RawImage>().uvRect = sheet.GetComponent<RawImage>().uvRect = new Rect(edge, edge, side, side);
        }
        else StartCoroutine(Photograph());
    }

    void HideOldMap()
    {
        if (fullMapPanel) fullMapPanel.SetActive(false);
        if (fullMapCamera) fullMapCamera.enabled = false;
        foreach (Graphic g in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (g.name == "MiniMap" || g.name == "MiniMapBG") g.gameObject.SetActive(false);
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.name == "MiniMapCamera") c.gameObject.SetActive(false);
    }

    /// <summary>Hazır çizilmiş harita (merkezi 0,0). Start'tan önce verilir; targets kırmızı hedef bölgeleridir.</summary>
    public void UseSurvey(Texture2D drawing, float size, float cover, List<Vector3> targets)
    {
        survey = drawing;
        surveySize = size;
        surveyCover = cover;
        surveyTargets = targets;
    }
    Texture2D survey;
    float surveySize, surveyCover;
    List<Vector3> surveyTargets;

    void SetPaper(Color32[] px, int size)
    {
        var paper = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "MapPaper", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        paper.SetPixels32(px);
        paper.Apply(true, true);
        SetPaper(paper);
    }

    void SetPaper(Texture2D drawing)
    {
        paper = drawing;
        miniMap.GetComponent<RawImage>().texture = paper;
        miniMap.sizeDelta = Vector2.one * (world * MiniSize * 0.5f / MiniRange);
        sheet.GetComponent<RawImage>().texture = paper;
        Labels();
    }

    /// <summary>Elle ya da WorldBuilder ile kurulan bölümler: yukarıdan tek kare, kâğıt tonlarında.</summary>
    IEnumerator Photograph()
    {
        yield return null;
        yield return null;
        if (!fullMapCamera) yield break;

        // Oyuncuyu, bütün düşmanları ve çıkışı içine alan kare
        Vector3 me = playerTransform ? playerTransform.position : Vector3.zero;
        var min = new Vector2(me.x, me.z);
        Vector2 max = min;
        void Include(Vector3 p) { min = Vector2.Min(min, new Vector2(p.x, p.z)); max = Vector2.Max(max, new Vector2(p.x, p.z)); }
        foreach (EnemyHealth e in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) Include(e.transform.position);
        if (FindExit()) Include(exit.transform.position);
        world = Mathf.Max(170f, Mathf.Max(max.x - min.x, max.y - min.y) + 110f);
        Vector2 center = (min + max) * 0.5f;
        origin = center - Vector2.one * (world * 0.5f);

        const int size = 1024;
        RenderTexture target = RenderTexture.GetTemporary(size, size, 24);
        Camera cam = fullMapCamera;
        cam.transform.SetPositionAndRotation(new Vector3(center.x, me.y + 300f, center.y), Quaternion.Euler(90f, 0f, 0f));
        cam.orthographic = true;
        cam.orthographicSize = world * 0.5f;
        cam.aspect = 1f;
        cam.farClipPlane = 1000f;
        cam.cullingMask = ~((1 << EnemyTag.MinimapLayer) | (1 << 5) | (1 << 7) | (1 << 8));
        cam.targetTexture = target;
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        cam.Render();
        RenderSettings.fog = fog;
        cam.targetTexture = null;

        RenderTexture old = RenderTexture.active;
        RenderTexture.active = target;
        var shot = new Texture2D(size, size, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        shot.Apply();
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(target);
        Color32[] px = shot.GetPixels32();
        Destroy(shot);
        SetPaper(ToPaper(px), size);
    }

    /// <summary>Gece ya da kar fark etmez: parlaklık yayılıp mürekkep-kâğıt arasına oturtulur, renk hafifçe kalır.</summary>
    static Color32[] ToPaper(Color32[] px)
    {
        var count = new int[256];
        foreach (Color32 c in px) count[(c.r * 77 + c.g * 150 + c.b * 29) >> 8]++;
        int lo = 0, hi = 255, cut = px.Length / 50;
        for (int sum = 0; lo < 254 && (sum += count[lo]) < cut;) lo++;
        for (int sum = 0; hi > lo + 1 && (sum += count[hi]) < cut;) hi--;

        Color dark = new Color(0.24f, 0.23f, 0.19f), mid = new Color(0.62f, 0.60f, 0.46f), light = new Color(0.93f, 0.90f, 0.79f);
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f, v = Mathf.Clamp01((l * 255f - lo) / (hi - lo));
            Color tone = v < 0.5f ? Color.Lerp(dark, mid, v * 2f) : Color.Lerp(mid, light, v * 2f - 1f);
            float k = 0.45f * v / Mathf.Max(0.08f, l);
            px[i] = new Color(Mathf.Clamp01(tone.r + (c.r - l) * k), Mathf.Clamp01(tone.g + (c.g - l) * k), Mathf.Clamp01(tone.b + (c.b - l) * k), 1f);
        }
        return px;
    }

    static Image Icon(Transform parent, Sprite sprite, Color color, float size, string name)
    {
        Image img = UIKit.Image(parent, color, name);
        img.sprite = sprite;
        img.rectTransform.sizeDelta = Vector2.one * size;
        return img;
    }

    static RawImage Paper(Transform parent)
    {
        RectTransform rt = UIKit.Rect("Paper", parent);
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.color = Color.white;
        raw.raycastTarget = false;
        return raw;
    }

    void BuildMini()
    {
        var host = new GameObject("MiniMapUI");
        miniHost = host;         // sahne kökünde: oyuncunun ölçeği (dikeyde 2) arayüzü uzatmasın
        UIKit.CreateCanvas(host, 30);
        mini = host.AddComponent<CanvasGroup>();
        mini.blocksRaycasts = mini.interactable = false;

        RectTransform root = UIKit.Rect("MiniMap", host.transform, Vector2.zero, Vector2.zero, new Vector2(44f, 46f), Vector2.one * (MiniSize + 18f));
        Icon(root, MapIcons.Disc, new Color(Soot.r, Soot.g, Soot.b, 0.85f), MiniSize + 18f, "Back");

        Image window = Icon(root, MapIcons.Disc, PaperTone, MiniSize, "Window");
        window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        miniMap = Paper(window.transform).rectTransform;
        Icon(window.transform, MapIcons.Cone, new Color(1f, 1f, 1f, 0.65f), MiniSize * 0.85f, "View");
        RectTransform marks = UIKit.Rect("Marks", window.transform);
        miniMarks = new Marks(marks);
        Image me = Icon(window.transform, MapIcons.Arrow, Ink, 30f, "MeOutline");
        Icon(me.transform, MapIcons.Arrow, UIKit.Gold, 21f, "Me");

        Icon(root, MapIcons.Ring, new Color(0f, 0f, 0f, 0.35f), MiniSize + 2f, "Rim");
        string[] names = { "K", "D", "G", "B" };
        for (int i = 0; i < 4; i++)
        {
            Image chip = Icon(root, MapIcons.Disc, Soot, i == 0 ? 30f : 24f, "Wind");
            TextMeshProUGUI t = UIKit.Text(chip.transform, names[i], i == 0 ? 20f : 15f, i == 0 ? UIKit.Gold : Bone, TextAlignmentOptions.Center, true);
            UIKit.Stretch(t.rectTransform);
            winds[i] = chip.rectTransform;
        }

        const float arc = MiniSize * 0.5f + 26f;
        healthArc = ArcBar.Create(root, "Health", true, arc, 10f, 58f, UIKit.Red);
        healthArc.showLoss = true;
        staminaArc = ArcBar.Create(root, "Stamina", false, arc, 10f, 58f, Bone);
        Icon(root, MapIcons.Cross, new Color(1f, 0.45f, 0.4f), 17f, "HealthIcon").rectTransform.anchoredPosition = healthArc.PointAt(-0.09f, arc);
        Icon(root, MapIcons.Bolt, Bone, 20f, "StaminaIcon").rectTransform.anchoredPosition = staminaArc.PointAt(-0.09f, arc);

        // Hava saldırısı uyarısı: haritanın hemen üstünde
        RectTransform a = UIKit.Rect("Alert", host.transform, Vector2.zero, Vector2.zero, new Vector2(44f, MiniSize + 88f), new Vector2(MiniSize + 18f, 40f));
        var back = a.gameObject.AddComponent<Image>();
        back.color = new Color(0.62f, 0.09f, 0.07f, 0.92f);
        back.raycastTarget = false;
        alert = a.gameObject.AddComponent<CanvasGroup>();
        alert.alpha = 0f;
        alertText = UIKit.Text(a, "", 21f, Color.white, TextAlignmentOptions.Center, true);
        UIKit.Stretch(alertText.rectTransform);
    }

    void BuildFull()
    {
        full = new GameObject("FullMapUI");
        UIKit.CreateCanvas(full, 60);
        scaler = full.GetComponent<CanvasScaler>();
        Image shade = UIKit.Image(full.transform, new Color(0.03f, 0.03f, 0.025f, 0.86f), "Shade");
        UIKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true;

        var mid = new Vector2(0.5f, 0.5f);
        RectTransform frame = UIKit.Rect("Frame", full.transform, mid, mid, new Vector2(-190f, 0f), Vector2.one * (MapSize + 20f));
        var border = frame.gameObject.AddComponent<Image>();
        border.color = Bone;
        border.raycastTarget = false;
        RectTransform view = UIKit.Rect("View", frame, mid, mid, Vector2.zero, Vector2.one * MapSize);
        view.gameObject.AddComponent<RectMask2D>();
        sheet = Paper(view).rectTransform;
        RectTransform marks = UIKit.Rect("Marks", view);
        fullMarks = new Marks(marks);

        // Yan sütun
        RectTransform side = UIKit.Rect("Side", full.transform, mid, new Vector2(0f, 0.5f), new Vector2(322f, 0f), new Vector2(390f, MapSize));
        string title = LevelSession.Current != null ? LevelSession.Current.title : "Harita";
        Line(side, title, 44f, Bone, 0f, 110f, true);
        position = Line(side, "", 24f, UIKit.Gold, 112f, 34f, true);
        status = Line(side, "", 24f, new Color(1f, 0.52f, 0.45f), 150f, 70f, true);

        float y = 250f;
        void Row(Sprite s, Color c, string text, float size = 26f)
        {
            Image i = Icon(side, s, c, size, "Key");
            i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0f, 1f);
            i.rectTransform.anchoredPosition = new Vector2(18f, -y - 17f);
            TextMeshProUGUI t = Line(side, text, 23f, Bone, y, 34f, false);
            t.rectTransform.offsetMin += new Vector2(52f, 0f);
            y += 44f;
        }
        Row(MapIcons.Arrow, UIKit.Gold, "Sen");
        Row(MapIcons.Diamond, UIKit.Red, "İşaretlediğin düşman");
        if (surveyTargets != null) Row(MapIcons.Target, Danger, "Hedef bölgesi");
        Row(MapIcons.Flag, Exit, "Çıkış noktası");
        if (plan != null)
        {
            Row(MapIcons.Nest, Bone, "Keskin nişancı yeri");
            Row(MapIcons.Crate, new Color(0.80f, 0.72f, 0.42f), "Mühimmat sandığı");
            Row(MapIcons.Jet, Bone, "Savaş uçağı");
            Row(MapIcons.Disc, new Color(Danger.r, Danger.g, Danger.b, 0.6f), "Bombalanacak alan");
        }
        TextMeshProUGUI keys = Line(side, "", 22f, new Color(0.72f, 0.70f, 0.63f), MapSize - 100f, 100f, false);
        Pad.Prompt(keys, "Tekerlek: yakınlaştır\nSürükle: kaydır\nM, Esc, sağ tık: kapat", "{LT} / {RT}: yakınlaştır\nÇubuklar: kaydır\n{B}, {VIEW}: kapat");
        full.SetActive(false);
    }

    /// <summary>Yan sütunda üstten y uzaklığında yazı satırı.</summary>
    static TextMeshProUGUI Line(RectTransform parent, string text, float size, Color color, float y, float height, bool bold)
    {
        TextMeshProUGUI t = UIKit.Text(parent, text, size, color, TextAlignmentOptions.TopLeft, bold);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(0f, -y - height);
        rt.offsetMax = new Vector2(0f, -y);
        return t;
    }

    float Cell => plan != null ? 120f : Mathf.Max(25f, Mathf.Round(world / 8f / 5f) * 5f);

    /// <summary>Kareler (A1, B3...) ve yer adları.</summary>
    void Labels()
    {
        int cells = Mathf.CeilToInt(world / Cell);
        for (int i = 0; i <= cells; i++)
            foreach (bool vertical in new[] { true, false })
            {
                Image line = UIKit.Image(sheet, new Color(Ink.r, Ink.g, Ink.b, 0.22f), "Grid");
                grid.Add((line.rectTransform, vertical, Mathf.Min(world, i * Cell)));
            }
        for (int x = 0; x < cells; x++)
            for (int z = 0; z < cells; z++)
            {
                TextMeshProUGUI t = UIKit.Text(sheet, $"{(char)('A' + x)}{z + 1}", 17f, new Color(Ink.r, Ink.g, Ink.b, 0.5f), TextAlignmentOptions.TopLeft, true);
                t.rectTransform.sizeDelta = new Vector2(60f, 24f);
                t.rectTransform.pivot = new Vector2(0f, 1f);
                labels.Add((t.rectTransform, origin + new Vector2(x * Cell + 1f, world - z * Cell - 1f)));
            }
        if (plan == null) return;
        var used = new List<Vector2>();
        foreach (FrontierPlace p in plan.places)
        {
            // Yakın iki yerin adı üst üste binmesin: ikincisi yerin altına yazılır
            var at = new Vector2(p.center.x, p.center.z + p.radius * 0.8f);
            if (used.Exists(o => Mathf.Abs(o.x - at.x) < 230f && Mathf.Abs(o.y - at.y) < 36f)) at.y = p.center.z - p.radius * 0.8f - 12f;
            used.Add(at);
            Image tag = UIKit.Image(sheet, new Color(0.95f, 0.92f, 0.82f, 0.86f), "Place");
            tag.rectTransform.sizeDelta = new Vector2(24f + p.name.Length * 11.5f, 32f);
            TextMeshProUGUI t = UIKit.Text(tag.transform, p.name, 20f, Ink, TextAlignmentOptions.Center, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Stretch(t.rectTransform);
            labels.Add((tag.rectTransform, at));
        }
    }
    #endregion

    // =====================================================================
    #region Her kare
    bool FindExit()
    {
        if (!exit) exit = FindAnyObjectByType<ReachZoneObjective>();
        return exit;
    }

    void Update()
    {
        if (open && Input.GetMouseButtonDown(1)) rightPressed = true;
        // Sağ tuş bırakılınca kapanır: basılınca kapansa oyuna nişan alarak dönülürdü
        bool back = open && (Input.GetKeyDown(KeyCode.Escape) || (rightPressed && Input.GetMouseButtonUp(1)) || Pad.Back);
        if (back) Toggle(false);
        else if (Input.GetKeyDown(KeyCode.M) || Pad.Map)
        {
            if (open) Toggle(false);
            else if (!GameTime.Paused && (!mission || mission.IsPlaying)) Toggle(true);
        }
        else if (open && !GameTime.Paused) Show(false);     // duraklatma menüsünden devam edildi
    }

    void LateUpdate()
    {
        if (!playerTransform) return;
        if (Time.frameCount % 60 == 0) FindExit();
        if (open) DrawFull();
        else DrawMini();
    }

    void OnDisable()
    {
        Show(false);
        if (mini) mini.alpha = 0f;
    }

    void OnDestroy()
    {
        if (paper && paper != survey) Destroy(paper);
        if (miniHost) Destroy(miniHost);
        if (full) Destroy(full);
    }

    float Yaw => (playerController && playerController.playerCamera ? playerController.playerCamera.transform : playerTransform).eulerAngles.y;

    void DrawMini()
    {
        bool cinematic = BulletCamera.Instance && BulletCamera.Instance.IsActive;
        bool visible = paper && !cinematic && !(gun && gun.IsScoped) && (!mission || mission.IsPlaying);
        mini.alpha = Mathf.MoveTowards(mini.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        if (mini.alpha <= 0f) return;

        Vitals();

        // Harita döner, oyuncu hep yukarı bakar
        float yaw = Yaw, scale = MiniSize * 0.5f / MiniRange;
        Vector3 me = playerTransform.position;
        miniMap.pivot = new Vector2((me.x - origin.x) / world, (me.z - origin.y) / world);
        miniMap.anchoredPosition = Vector2.zero;
        miniMap.localRotation = Quaternion.Euler(0f, 0f, yaw);
        for (int i = 0; i < 4; i++) winds[i].anchoredPosition = Quaternion.Euler(0f, 0f, yaw - i * 90f) * Vector3.up * (MiniSize * 0.5f + 1f);

        Quaternion turn = Quaternion.Euler(0f, 0f, yaw);
        Vector2 At(Vector3 p) => turn * new Vector3((p.x - me.x) * scale, (p.z - me.z) * scale, 0f);
        miniMarks.Begin();
        Zone(miniMarks, At, scale);
        if (plan != null)
        {
            foreach (FrontierNest n in plan.nests) miniMarks.Put(MapIcons.Nest, At(n.stand), 17f, Ink);
            foreach (Transform j in FrontierAirRaid.Jets) if (j) miniMarks.Put(MapIcons.Jet, At(j.position), 30f, Color.white, yaw - j.eulerAngles.y, true);
        }
        Enemies(miniMarks, At, 17f);
        if (exit)
        {
            Vector2 p = At(exit.transform.position);
            float edge = MiniSize * 0.5f - 15f;
            miniMarks.Put(MapIcons.Flag, p.magnitude > edge ? p.normalized * edge : p, 24f, Exit, 0f, true);
        }
        miniMarks.End();
        Alert();
    }

    void Vitals()
    {
        float dt = Time.unscaledDeltaTime;
        if (!health && playerTransform) health = playerTransform.GetComponentInParent<PlayerHealth>();
        if (health) healthArc.Set(health.Normalized, GameHUD.HealthTint(health.Normalized), dt);
        if (!playerController) return;
        float s = playerController.StaminaNormalized;
        staminaArc.Set(s, playerController.IsWinded ? UIKit.Red : Color.Lerp(new Color(1f, 0.62f, 0.25f), Bone, s * 2f), dt);
    }

    void Alert()
    {
        bool raid = plan != null && FrontierAirRaid.ZoneActive;
        alert.alpha = Mathf.MoveTowards(alert.alpha, raid ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (raid) alertText.text = RaidText(FrontierAirRaid.Inside(playerTransform.position));
    }

    static string RaidText(bool inside)
    {
        int left = Mathf.CeilToInt(FrontierAirRaid.TimeLeft);
        if (inside) return left > 0 ? $"BÖLGEDEN ÇIK  {left}" : "SİPER AL";
        return left > 0 ? $"HAVA SALDIRISI  {left}" : "BOMBARDIMAN";
    }

    void Zone(Marks marks, System.Func<Vector3, Vector2> at, float scale)
    {
        if (plan == null || !FrontierAirRaid.ZoneActive) return;
        float size = FrontierAirRaid.ZoneRadius * 2f * scale, pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        Vector2 p = at(FrontierAirRaid.ZoneCenter);
        marks.Put(MapIcons.Disc, p, size, new Color(Danger.r, Danger.g, Danger.b, 0.26f + 0.12f * pulse));
        marks.Put(MapIcons.Ring, p, size, new Color(Danger.r, Danger.g, Danger.b, 0.95f));
    }

    static void Enemies(Marks marks, System.Func<Vector3, Vector2> at, float size)
    {
        foreach (EnemyTag t in EnemyTag.All)
            if (t && t.Health && !t.Health.IsDead) marks.Put(MapIcons.Diamond, at(t.transform.position), size, UIKit.Red, 0f, true);
    }

    // ---------------------------------------------------------------------
    void Toggle(bool value)
    {
        Show(value);
        GameTime.SetPaused(value);
        if (!playerController) return;
        playerController.playerCanMove = playerController.cameraCanMove = playerController.lockCursor = !value;
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
    }

    void Show(bool value)
    {
        if (open == value) return;
        open = value;
        rightPressed = false;
        if (!value) ClosedFrame = Time.frameCount;
        if (full) full.SetActive(value);
        if (mini) mini.alpha = 0f;
        if (!value) return;
        zoom = 1f;
        pan = Vector2.zero;
        lastMouse = Input.mousePosition;
        Sfx.PlayUI(Sfx.UIClick);
    }

    void DrawFull()
    {
        // Yakınlaştırma ve kaydırma (oyun duruyor: gerçek zamanlı girdi)
        float unit = Screen.height > 0 ? scaler.referenceResolution.y / Screen.height : 1f;
        Vector2 mouse = Input.mousePosition;
        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) > 0.01f)
        {
            float next = Mathf.Clamp(zoom * Mathf.Exp(wheel * 0.18f), 1f, MaxZoom);
            pan *= next / zoom;
            zoom = next;
        }
        if (Input.GetMouseButton(0)) pan += (mouse - lastMouse) * unit;
        lastMouse = mouse;
        // Kol: tetikler yakınlaştırır, çubuklar kaydırır
        float pull = Pad.Zoom;
        if (Mathf.Abs(pull) > 0.05f)
        {
            float next = Mathf.Clamp(zoom * Mathf.Exp(pull * 1.8f * Time.unscaledDeltaTime), 1f, MaxZoom);
            pan *= next / zoom;
            zoom = next;
        }
        Vector2 stick = Pad.LeftStick + Pad.RightStick;
        if (stick.sqrMagnitude > 0.02f) pan -= stick * (900f * Time.unscaledDeltaTime);
        float limit = MapSize * (zoom - 1f) * 0.5f;
        pan = new Vector2(Mathf.Clamp(pan.x, -limit, limit), Mathf.Clamp(pan.y, -limit, limit));

        float side = MapSize * zoom, scale = side / world;
        sheet.sizeDelta = Vector2.one * side;
        sheet.anchoredPosition = pan;
        Vector2 On(Vector2 p) => (p - origin) * scale - Vector2.one * (side * 0.5f);
        foreach (var (rt, at) in labels) rt.anchoredPosition = On(at);
        foreach (var (rt, vertical, at) in grid)
        {
            float o = at * scale - side * 0.5f;
            rt.anchoredPosition = vertical ? new Vector2(o, 0f) : new Vector2(0f, o);
            rt.sizeDelta = vertical ? new Vector2(1.5f, side) : new Vector2(side, 1.5f);
        }

        Vector2 At(Vector3 p) => On(new Vector2(p.x, p.z)) + pan;
        Vector3 me = playerTransform.position;
        fullMarks.Begin();
        Zone(fullMarks, At, scale);
        if (plan != null)
        {
            foreach (FrontierNest n in plan.nests) fullMarks.Put(MapIcons.Nest, At(n.stand), 22f, Ink);
            foreach (Vector3 a in plan.ammo) fullMarks.Put(MapIcons.Crate, At(a), 17f, new Color(0.45f, 0.33f, 0.10f));
            foreach (Transform j in FrontierAirRaid.Jets) if (j) fullMarks.Put(MapIcons.Jet, At(j.position), 34f, Color.white, -j.eulerAngles.y, true);
        }
        if (surveyTargets != null)
            foreach (Vector3 t in surveyTargets) fullMarks.Put(MapIcons.Target, At(t), 32f, Danger, 0f, true);
        Enemies(fullMarks, At, 22f);
        if (exit) fullMarks.Put(MapIcons.Flag, At(exit.transform.position), 34f, Exit, 0f, true);
        fullMarks.Put(MapIcons.Cone, At(me), 150f, new Color(1f, 1f, 1f, 0.8f), -Yaw);
        fullMarks.Put(MapIcons.Arrow, At(me), 28f, UIKit.Gold, -Yaw, true);
        fullMarks.End();

        int cx = Mathf.Clamp((int)((me.x - origin.x) / Cell), 0, 25), cz = Mathf.Max(0, (int)((origin.y + world - me.z) / Cell));
        position.text = $"Konumun: {(char)('A' + cx)}{cz + 1}";
        status.text = plan != null && FrontierAirRaid.ZoneActive ? RaidText(FrontierAirRaid.Inside(me)) : "";
    }
    #endregion

    /// <summary>Her karede yeniden dizilen simge havuzu.</summary>
    class Marks
    {
        readonly RectTransform parent;
        readonly List<Image> pool = new List<Image>();
        int used;

        public Marks(RectTransform parent) { this.parent = parent; }

        public void Begin() => used = 0;

        public void Put(Sprite sprite, Vector2 at, float size, Color color, float angle = 0f, bool outline = false)
        {
            if (outline) Put(sprite, at, size + 7f, Ink, angle);
            if (used == pool.Count) pool.Add(UIKit.Image(parent, color, "Mark"));
            Image img = pool[used++];
            if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
            img.sprite = sprite;
            img.color = color;
            img.rectTransform.sizeDelta = Vector2.one * size;
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void End()
        {
            for (int i = used; i < pool.Count; i++) if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }
    }
}
