using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menülerde kol (ve ok tuşları) ile gezinme: seçili öğenin çevresine beyaz çerçeve çizer.
/// Etkileşimli bütün arayüz öğelerini kendisi bulur; ekranların ayrıca bir şey yapması gerekmez.
/// Seçili öğe yok olursa (liste yenilendi) yerine en yakındaki geçer.
/// </summary>
public static class UIFocus
{
    /// <summary>Ekranda gezilebilir arayüz var mı (menü, duraklatma, sonuç)?</summary>
    public static bool HasTargets => targets.Count > 0;
    /// <summary>Doluyken yalnızca bu nesnenin altındaki öğeler seçilebilir (açılır pencere).</summary>
    public static Transform Modal;
    /// <summary>Sağ çubuğu ekranın kendisi kullanıyor (silah vitrini): liste kaydırılmaz.</summary>
    public static bool StickTaken;
    public static Selectable Current => current;

    static readonly List<Selectable> targets = new List<Selectable>();
    static Selectable[] buffer = new Selectable[96];
    static readonly Vector3[] corners = new Vector3[4];

    static Selectable current, preferred;
    static Vector2 lastPoint;
    static bool hasLast, keyboard;
    static string lastItem;     // listedeki kartın adı: liste yeniden kurulunca aynı kart seçilir
    static int settleUntil;
    static float readyAt, nextRepeat, scrollUntil;
    static Vector2Int heldDir;
    static RectTransform frame;

    /// <summary>Ekran değişti: seçim baştan yapılır. delay: bu süre boyunca onay düğmesi sayılmaz.</summary>
    public static void Reset(float delay = 0.12f, Selectable prefer = null)
    {
        current = null;
        preferred = prefer;
        hasLast = false;
        settleUntil = 0;
        readyAt = Time.unscaledTime + delay;
    }

    public static void Tick()
    {
        bool had = HasTargets;
        Collect();
        if (EventSystem.current && EventSystem.current.sendNavigationEvents) EventSystem.current.sendNavigationEvents = false;   // gezinme burada
        if (!HasTargets)
        {
            current = null;
            hasLast = keyboard = false;
            Frame(null);
            return;
        }
        if (!had && readyAt < Time.unscaledTime) readyAt = Time.unscaledTime + 0.12f;

        Vector2Int dir = Direction();
        if (Pad.Active) keyboard = false;
        else if (dir != Vector2Int.zero) keyboard = true;
        else if (Input.GetMouseButtonDown(0) || Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.4f) keyboard = false;
        if (!Pad.Active && !keyboard) { Frame(null); heldDir = Vector2Int.zero; return; }

        if (!current || !targets.Contains(current))
        {
            // Yenilenen listenin yerleşimi bir iki kare sürer; erken seçilirse yanlış karta gidiyordu
            if (hasLast && settleUntil == 0) settleUntil = Time.frameCount + 4;
            if (hasLast && Time.frameCount < settleUntil) { heldDir = dir; Frame(null); return; }
            settleUntil = 0;
            Select(Pick());
        }
        else if (Step(dir)) Navigate(dir);

        if (current)
        {
            lastPoint = ScreenRect(current).center;
            lastItem = Item(current);
            hasLast = true;
            KeepVisible();
        }
        Frame(current);
        ScrollFreely();

        bool submit = Pad.Submit || (keyboard && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)));
        if (submit && current && Time.unscaledTime >= readyAt)
            ExecuteEvents.Execute(current.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    public static void Select(Selectable s)
    {
        current = s;
        scrollUntil = Time.unscaledTime + 0.3f;
    }

    // =====================================================================
    static void Collect()
    {
        targets.Clear();
        int total = Selectable.allSelectableCount;
        if (total > buffer.Length) buffer = new Selectable[total * 2];
        int count = Selectable.AllSelectablesNoAlloc(buffer);
        for (int i = 0; i < count; i++)
        {
            Selectable s = buffer[i];
            if (!s || s is Scrollbar || !s.IsActive() || !s.IsInteractable()) continue;
            if (Modal && !s.transform.IsChildOf(Modal)) continue;
            Canvas canvas = s.GetComponentInParent<Canvas>();
            if (canvas && canvas.isActiveAndEnabled) targets.Add(s);
        }
    }

    static Selectable Pick()
    {
        if (preferred && targets.Contains(preferred)) { Selectable p = preferred; preferred = null; return p; }
        Selectable best = null;
        float bestScore = float.PositiveInfinity;
        foreach (Selectable s in targets)
        {
            Rect r = ScreenRect(s);
            // Liste yenilendiyse en yakındaki; yeni ekranda listenin (yoksa ekranın) en üstü, en solu
            float score = hasLast ? (r.center - lastPoint).sqrMagnitude
                                    + (lastItem != null && Item(s) == lastItem ? 0f : 1e8f)
                                  : -r.yMax + r.xMin * 0.05f + (Scroller(s) ? 0f : 100000f);
            if (score >= bestScore) continue;
            best = s;
            bestScore = score;
        }
        return best;
    }

    static Vector2Int Direction()
    {
        Vector2 v = Pad.DPad;
        if (v.sqrMagnitude < 0.2f) v = Pad.LeftStick;
        if (v.sqrMagnitude < 0.3f)
            v = new Vector2((Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                            (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f));
        if (v.sqrMagnitude < 0.3f) return Vector2Int.zero;
        return Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2Int(v.x > 0f ? 1 : -1, 0) : new Vector2Int(0, v.y > 0f ? 1 : -1);
    }

    /// <summary>Basınca bir adım; basılı tutunca kısa beklemeden sonra art arda.</summary>
    static bool Step(Vector2Int dir)
    {
        float now = Time.unscaledTime;
        bool fresh = dir != heldDir;
        heldDir = dir;
        if (dir == Vector2Int.zero || (!fresh && now < nextRepeat)) return false;
        nextRepeat = now + (fresh ? 0.36f : 0.09f);
        return true;
    }

    static void Navigate(Vector2Int dir)
    {
        if (current is Slider slider && dir.x != 0)
        {
            slider.value += dir.x * (slider.wholeNumbers ? 1f : (slider.maxValue - slider.minValue) * 0.025f);
            return;
        }

        ScrollRect list = Scroller(current);
        Selectable next = null;
        if (list && dir.y != 0) next = Nearest(dir, list);      // önce listenin içinde, sonra dışarı
        if (!next) next = Nearest(dir, null);
        if (!next) return;
        Select(next);
        Sfx.PlayUI(Sfx.UIHover, 0.5f);
    }

    static Selectable Nearest(Vector2Int dir, ScrollRect within)
    {
        ScrollRect own = Scroller(current);
        Rect from = ScreenRect(current);
        bool vertical = dir.y != 0;
        Selectable best = null;
        float bestScore = float.PositiveInfinity;
        foreach (Selectable s in targets)
        {
            if (s == current) continue;
            ScrollRect list = Scroller(s);
            if (within && list != within) continue;
            Rect r = ScreenRect(s);
            if (list && list != own && !Rect(list.viewport ? list.viewport : (RectTransform)list.transform).Overlaps(r)) continue;   // başka listenin kaymış öğesi
            Vector2 delta = r.center - from.center;
            float along = vertical ? delta.y * dir.y : delta.x * dir.x;
            if (along < 4f) continue;
            float gap = vertical ? Gap(from.xMin, from.xMax, r.xMin, r.xMax) : Gap(from.yMin, from.yMax, r.yMin, r.yMax);
            float score = along + gap * (vertical ? 0.5f : 3f) + 0.3f * (vertical ? Mathf.Min(Mathf.Abs(delta.x), Mathf.Abs(r.xMin - from.xMin)) : Mathf.Abs(delta.y));
            if (score >= bestScore) continue;
            best = s;
            bestScore = score;
        }
        return best;
    }

    static float Gap(float aMin, float aMax, float bMin, float bMax) => Mathf.Max(0f, Mathf.Max(bMin - aMax, aMin - bMax));

    // =====================================================================
    static ScrollRect Scroller(Selectable s) => s.GetComponentInParent<ScrollRect>();

    /// <summary>Kaydırılan listede öğenin ait olduğu kartın adı; liste dışındaysa null.</summary>
    static string Item(Selectable s)
    {
        ScrollRect list = Scroller(s);
        if (!list || !list.content) return null;
        Transform t = s.transform;
        while (t.parent && t.parent != list.content) t = t.parent;
        return t.name;
    }

    /// <summary>Çerçevenin sardığı alan: kaydırıcı ve onay kutusunda bütün satır.</summary>
    static RectTransform Area(Selectable s) => (RectTransform)(s is Slider || s is Toggle ? s.transform.parent : s.transform);

    static Rect ScreenRect(Selectable s) => Rect(Area(s));

    static Rect Rect(RectTransform rt)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        rt.GetWorldCorners(corners);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
        return UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    static void KeepVisible()
    {
        if (Time.unscaledTime > scrollUntil) return;
        ScrollRect list = Scroller(current);
        if (!list || !list.content) return;
        RectTransform view = list.viewport ? list.viewport : (RectTransform)list.transform;
        Area(current).GetWorldCorners(corners);
        float bottom = view.InverseTransformPoint(corners[0]).y, top = view.InverseTransformPoint(corners[1]).y, move = 0f;
        if (top > view.rect.yMax) move = view.rect.yMax - top;
        else if (bottom < view.rect.yMin) move = view.rect.yMin - bottom;
        if (Mathf.Abs(move) > 0.5f)
            list.content.anchoredPosition += Vector2.up * (move * (1f - Mathf.Exp(-22f * Time.unscaledDeltaTime)));
    }

    /// <summary>Sağ çubuk: düğmesi olmayan uzun listeleri kaydırır.</summary>
    static void ScrollFreely()
    {
        float y = Pad.RightStick.y;
        if (StickTaken || Mathf.Abs(y) < 0.15f) return;
        foreach (ScrollRect list in Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
        {
            CanvasGroup group = list.GetComponentInParent<CanvasGroup>();
            if (!list.isActiveAndEnabled || !list.content || (group && !group.interactable)) continue;
            float room = list.content.rect.height - ((RectTransform)list.transform).rect.height;
            if (room > 1f) list.verticalNormalizedPosition = Mathf.Clamp01(list.verticalNormalizedPosition + y * 900f * Time.unscaledDeltaTime / room);
        }
    }

    static void Frame(Selectable s)
    {
        if (!s) { if (frame) frame.gameObject.SetActive(false); return; }
        if (!frame) Build();
        RectTransform area = Area(s);
        if (frame.parent != area)
        {
            frame.SetParent(area, false);
            UIKit.Stretch(frame);
            if (s is Slider || s is Toggle) { frame.offsetMin = new Vector2(-12f, 2f); frame.offsetMax = new Vector2(12f, -2f); }
        }
        frame.SetAsLastSibling();
        frame.gameObject.SetActive(true);
    }

    static void Build()
    {
        frame = UIKit.Rect("Focus", null);
        frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        UIKit.Stretch(UIKit.Image(frame, new Color(1f, 1f, 1f, 0.07f), "Fill").rectTransform);
        foreach (var (min, max, size) in new[]
        {
            (Vector2.zero, Vector2.right, new Vector2(0f, 3f)), (Vector2.up, Vector2.one, new Vector2(0f, 3f)),
            (Vector2.zero, Vector2.up, new Vector2(3f, 0f)), (Vector2.right, Vector2.one, new Vector2(3f, 0f)),
        })
        {
            RectTransform edge = UIKit.Image(frame, Color.white, "Edge").rectTransform;
            edge.anchorMin = min;
            edge.anchorMax = max;
            edge.pivot = (min + max) * 0.5f;       // çerçeve içeride kalsın: liste maskesi kesmesin
            edge.sizeDelta = size;
            edge.anchoredPosition = Vector2.zero;
        }
    }
}
