using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Kodla arayüz kurmak için ortak yardımcılar (menü, görev ekranı, oyun içi HUD).</summary>
public static class UIKit
{
    public static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
    public static readonly Color Red = new Color(1f, 0.38f, 0.32f);
    public static readonly Color Green = new Color(0.55f, 0.9f, 0.56f);
    public static readonly Color TextDim = new Color(0.7f, 0.7f, 0.72f);
    public static readonly Color PanelDark = new Color(0.05f, 0.05f, 0.06f, 0.92f);

    static Sprite gradientSprite, vignetteSprite, softDotSprite;

    // =====================================================================
    public static Canvas CreateCanvas(GameObject host, int sortingOrder)
    {
        var canvas = host.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = host.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        host.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>()) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rt = Rect(name, parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static Image Image(Transform parent, Color color, string name = "Image")
    {
        RectTransform rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Türkçe büyük harf: i→İ, ı→I (bilgisayarın dilinden bağımsız).</summary>
    public static string Upper(this string s) => s.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();

    public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
                                       TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool bold = false)
    {
        RectTransform rt = Rect("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.richText = true;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    public static VerticalLayoutGroup VerticalLayout(GameObject go, int padding, float spacing, TextAnchor align = TextAnchor.UpperLeft, bool fitHeight = true)
    {
        var layout = go.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = spacing;
        layout.childAlignment = align;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        if (fitHeight) go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return layout;
    }

    public static LayoutElement Layout(Component c, float preferredHeight = -1f, float preferredWidth = -1f)
    {
        if (!c.TryGetComponent(out LayoutElement le)) le = c.gameObject.AddComponent<LayoutElement>();
        if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
        if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
        return le;
    }

    // =====================================================================
    /// <summary>Altın vurgulu, üzerine gelince parlayan buton.</summary>
    public static Button Button(Transform parent, string label, UnityAction onClick, Vector2 size, float fontSize = 22f)
    {
        RectTransform rt = Rect(label, parent);
        rt.sizeDelta = size;
        Layout(rt, size.y, size.x);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.08f);

        var button = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.78f, 0.3f, 1f) * new Color(1f, 1f, 1f, 3.5f);
        colors.pressedColor = new Color(1f, 0.78f, 0.3f, 1f) * new Color(1f, 1f, 1f, 2f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => Sfx.PlayUI(Sfx.UIClick));
        if (onClick != null) button.onClick.AddListener(onClick);
        AddHoverSound(rt.gameObject);

        // sol kenar vurgusu
        Image accent = Image(rt, Gold, "Accent");
        accent.rectTransform.anchorMin = new Vector2(0f, 0f);
        accent.rectTransform.anchorMax = new Vector2(0f, 1f);
        accent.rectTransform.pivot = new Vector2(0f, 0.5f);
        accent.rectTransform.sizeDelta = new Vector2(4f, 0f);

        TextMeshProUGUI text = Text(rt, label, fontSize, Color.white, TextAlignmentOptions.Center, true);
        text.characterSpacing = 4f;
        Stretch(text.rectTransform);
        return button;
    }

    public static void AddHoverSound(GameObject go)
    {
        if (!go.TryGetComponent(out EventTrigger trigger)) trigger = go.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => Sfx.PlayUI(Sfx.UIHover, 0.5f));
        trigger.triggers.Add(entry);
    }

    public static Slider Slider(Transform parent, string label, float min, float max, float value, UnityAction<float> onChange,
                                System.Func<float, string> format)
    {
        RectTransform row = Rect(label, parent);
        Layout(row, 64f);

        TextMeshProUGUI title = Text(row, label, 22f, Color.white, TextAlignmentOptions.Left);
        title.rectTransform.anchorMin = new Vector2(0f, 0f);
        title.rectTransform.anchorMax = new Vector2(0.42f, 1f);
        title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI valueText = Text(row, format(value), 22f, Gold, TextAlignmentOptions.Right, true);
        valueText.textWrappingMode = TextWrappingModes.NoWrap;
        valueText.rectTransform.anchorMin = new Vector2(0.86f, 0f);
        valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
        valueText.rectTransform.offsetMin = valueText.rectTransform.offsetMax = Vector2.zero;

        RectTransform sliderRt = Rect("Slider", row);
        sliderRt.anchorMin = new Vector2(0.44f, 0.5f);
        sliderRt.anchorMax = new Vector2(0.84f, 0.5f);
        sliderRt.sizeDelta = new Vector2(0f, 28f);

        Image bg = Image(sliderRt, new Color(1f, 1f, 1f, 0.12f), "Background");
        bg.rectTransform.anchorMin = new Vector2(0f, 0.4f);
        bg.rectTransform.anchorMax = new Vector2(1f, 0.6f);
        bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

        RectTransform fillArea = Rect("Fill Area", sliderRt);
        fillArea.anchorMin = new Vector2(0f, 0.4f);
        fillArea.anchorMax = new Vector2(1f, 0.6f);
        fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
        Image fill = Image(fillArea, Gold, "Fill");
        fill.rectTransform.sizeDelta = Vector2.zero;

        RectTransform handleArea = Rect("Handle Area", sliderRt);
        Stretch(handleArea);
        Image handle = Image(handleArea, Color.white, "Handle");
        handle.rectTransform.sizeDelta = new Vector2(16f, 28f);
        handle.raycastTarget = true;

        var slider = sliderRt.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(v =>
        {
            valueText.text = format(v);
            onChange?.Invoke(v);
        });
        bg.raycastTarget = true;
        return slider;
    }

    public static Toggle Toggle(Transform parent, string label, bool value, UnityAction<bool> onChange)
    {
        RectTransform row = Rect(label, parent);
        Layout(row, 56f);

        TextMeshProUGUI title = Text(row, label, 22f, Color.white, TextAlignmentOptions.Left);
        title.rectTransform.anchorMin = new Vector2(0f, 0f);
        title.rectTransform.anchorMax = new Vector2(0.8f, 1f);
        title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

        RectTransform box = Rect("Box", row);
        box.anchorMin = box.anchorMax = new Vector2(1f, 0.5f);
        box.pivot = new Vector2(1f, 0.5f);
        box.sizeDelta = new Vector2(34f, 34f);
        Image bg = Image(box, new Color(1f, 1f, 1f, 0.15f), "Background");
        Stretch(bg.rectTransform);
        bg.raycastTarget = true;
        Image check = Image(box, Gold, "Check");
        check.rectTransform.anchorMin = Vector2.zero;
        check.rectTransform.anchorMax = Vector2.one;
        check.rectTransform.offsetMin = new Vector2(7f, 7f);
        check.rectTransform.offsetMax = new Vector2(-7f, -7f);

        var toggle = box.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = bg;
        toggle.graphic = check;
        toggle.isOn = value;
        toggle.onValueChanged.AddListener(v =>
        {
            Sfx.PlayUI(Sfx.UIClick);
            onChange?.Invoke(v);
        });
        return toggle;
    }

    /// <summary>45° döndürülmüş kare (yıldız yerine elmas).</summary>
    public static Image Diamond(Transform parent, float size, Color color)
    {
        RectTransform holder = Rect("Diamond", parent);
        holder.sizeDelta = new Vector2(size * 1.45f, size * 1.45f);
        Layout(holder, size * 1.45f, size * 1.45f);
        Image img = Image(holder, color, "Shape");
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        return img;
    }

    // =====================================================================
    /// <summary>Soldan sağa siyahtan şeffafa geçiş.</summary>
    public static Sprite GradientSprite
    {
        get
        {
            if (gradientSprite) return gradientSprite;
            var tex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float t = x / 255f;
                tex.SetPixel(x, 0, new Color(0f, 0f, 0f, Mathf.Pow(1f - t, 1.6f)));
            }
            tex.Apply();
            gradientSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
            return gradientSprite;
        }
    }

    /// <summary>Kenarlarda koyu, ortası şeffaf (hasar ve sinematik vinyeti).</summary>
    public static Sprite VignetteSprite
    {
        get
        {
            if (vignetteSprite) return vignetteSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (size - 1f)) * 2f - 1f;
                    float dy = (y / (size - 1f)) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                    float a = Mathf.SmoothStep(0.35f, 1f, d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            vignetteSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return vignetteSprite;
        }
    }

    /// <summary>Yumuşak kenarlı yuvarlak nokta (göstergeler, parçacıklar).</summary>
    public static Sprite SoftDotSprite
    {
        get
        {
            if (softDotSprite) return softDotSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (size - 1f)) * 2f - 1f;
                    float dy = (y / (size - 1f)) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
                }
            tex.Apply();
            softDotSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return softDotSprite;
        }
    }
}
