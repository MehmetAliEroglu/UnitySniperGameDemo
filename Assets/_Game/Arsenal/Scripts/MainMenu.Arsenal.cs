using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Cephanelik vitrini: seçilen silahın döndürülebilen modeli ve takılı silahla karşılaştırması.</summary>
public partial class MainMenu
{
    const int PreviewLayer = 30;

    RectTransform studio;
    RawImage photo;
    TextMeshProUGUI readout;
    RenderTexture buffer;
    GameObject stage, turntable;
    Camera lens;
    ArmoryItem shown;
    float yaw, pitch;
    bool dragging;

    void CreateStudio(Transform view)
    {
        studio = UIKit.Rect("Workshop", view);
        studio.anchorMin = new Vector2(0.634f, 0.5f);
        studio.anchorMax = new Vector2(0.982f, 0.5f);
        studio.sizeDelta = new Vector2(0f, 790f);
        studio.anchoredPosition = new Vector2(0f, -60f);
        studio.gameObject.AddComponent<Image>().color = UIKit.PanelDark;

        RectTransform rt = UIKit.Rect("Turntable", studio);
        rt.anchorMin = new Vector2(0f, 0.58f);
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(16f, 0f);
        rt.offsetMax = new Vector2(-16f, -16f);
        photo = rt.gameObject.AddComponent<RawImage>();

        readout = UIKit.Text(studio, "", 18f, Color.white, TextAlignmentOptions.TopLeft);
        rt = readout.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(1f, 0.58f);
        rt.offsetMin = new Vector2(24f, 8f);
        rt.offsetMax = new Vector2(-16f, -12f);
    }

    /// <summary>Vitrin yalnızca Tüfekler sekmesinde görünür.</summary>
    void RefreshStudio()
    {
        bool weapons = armoryCategory == ArmoryCategory.Weapon;
        studio.gameObject.SetActive(weapons);
        if (weapons) ShowWeapon(shown ?? Armory.Get(Progression.EquippedWeaponId));
        else CloseStudio();
    }

    void CloseStudio()
    {
        if (stage) stage.SetActive(false);
    }

    void ShowWeapon(ArmoryItem item)
    {
        shown = item;
        ArmoryItem worn = Armory.Get(Progression.EquippedWeaponId);
        string Row(string title, float value, float old, string unit = "", bool lowIsGood = false)
        {
            float delta = value - old;
            string color = Mathf.Abs(delta) < 0.005f ? "#9A9A9A" : (delta > 0f) != lowIsGood ? "#8FD98F" : "#F38171";
            string change = Mathf.Abs(delta) < 0.005f ? "=" : delta.ToString("+0.##;-0.##");
            return $"{title}<pos=38%><b>{value:0.##}{unit}</b><pos=70%><color={color}>{change}</color>\n";
        }

        string state = Progression.Owns(item.id) ? "Koleksiyonda" : $"{item.cost:N0} kredi";
        if (item.legendary && !Progression.Owns(item.id))
            state += $"  ·  Rütbe {Career.Level}/{Career.MaxLevel}  ·  Hikâye {Progression.StoryDone()}/{LevelCatalog.Count}";
        readout.text =
            "<size=15><color=#FFC74D>" + Pad.Tip("SÜRÜKLE: ÇEVİR  ·  TEKERLEK: YAKINLAŞTIR", "SAĞ ÇUBUK: ÇEVİR  ·  {LT}/{RT}: YAKINLAŞTIR  ·  {LB}/{RB}: SEKME") + "</color></size>\n" +
            $"<size=26><b>{item.name}</b></size>  ·  Ustalık {Career.MasteryLevel(item.id)}/4\n{state}\n\n" +
            $"<color=#9A9A9A>Takılı silaha göre: {worn.name}</color>\n" +
            Row("Hasar", item.damage, worn.damage) +
            Row("Mermi hızı", item.muzzleVelocity, worn.muzzleVelocity, " m/s") +
            Row("Şarjör", item.magazine, worn.magazine) +
            Row("Atış aralığı", item.fireCooldown, worn.fireCooldown, " sn", true) +
            Row("Doldurma", item.reloadTime, worn.reloadTime, " sn", true) +
            Row("Nişan alma", item.ads * 1000f, worn.ads * 1000f, " ms", true) +
            Row("Denge", item.stability * 100f, worn.stability * 100f, "%") +
            Row("Ağırlık", item.weight, worn.weight, " kg", true) +
            Row("Ses", item.noise * 100f, worn.noise * 100f, "%", true);

        if (!stage) BuildStage();
        stage.SetActive(true);
        if (turntable)
        {
            turntable.SetActive(false);
            Destroy(turntable);
        }
        turntable = new GameObject("Pivot");
        turntable.transform.SetParent(stage.transform, false);
        var holder = new GameObject("Weapon");
        holder.transform.SetParent(turntable.transform, false);
        WeaponModels model = WeaponModels.Attach(holder.transform, item.id);
        if (model == null) return;
        foreach (Transform t in turntable.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PreviewLayer;

        Bounds b = ModelLibrary.LocalBounds(turntable);
        holder.transform.localPosition -= b.center;
        yaw = -70f;
        pitch = 9f;
        lens.orthographicSize = Mathf.Clamp(b.size.z * 0.29f, 0.24f, 0.6f);
        RotateWeapon();
    }

    void BuildStage()
    {
        stage = new GameObject("Armory Studio");
        stage.transform.position = Vector3.up * 4096f;
        lens = new GameObject("Product").AddComponent<Camera>();
        lens.transform.SetParent(stage.transform, false);
        lens.transform.localPosition = Vector3.back * 2f;
        lens.orthographic = true;
        lens.nearClipPlane = 0.02f;
        lens.farClipPlane = 5f;
        lens.cullingMask = 1 << PreviewLayer;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = new Color(0.102f, 0.123f, 0.143f);
        photo.texture = lens.targetTexture = buffer = new RenderTexture(1280, 600, 24) { antiAliasing = 4 };
        foreach (int side in new[] { -1, 1 })
        {
            var l = new GameObject("Softbox").AddComponent<Light>();
            l.transform.SetParent(stage.transform, false);
            l.transform.localPosition = new Vector3(side, 0.6f, -0.9f);
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 2f;
            l.color = side == 1 ? new Color(1f, 0.81f, 0.6f) : new Color(0.6f, 0.76f, 1f);
            l.cullingMask = 1 << PreviewLayer;
        }
    }

    void RotateWeapon()
    {
        UIFocus.StickTaken = stage && stage.activeSelf && turntable;
        if (!UIFocus.StickTaken) return;
        Vector2 stick = Pad.RightStick;
        yaw -= stick.x * 150f * Time.unscaledDeltaTime;
        pitch = Mathf.Clamp(pitch + stick.y * 90f * Time.unscaledDeltaTime, -80f, 80f);
        lens.orthographicSize = Mathf.Clamp(lens.orthographicSize - Pad.Zoom * 0.5f * Time.unscaledDeltaTime, 0.11f, 0.85f);
        bool over = RectTransformUtility.RectangleContainsScreenPoint(photo.rectTransform, Input.mousePosition);
        if (Input.GetMouseButtonDown(0)) dragging = over;
        if (!Input.GetMouseButton(0)) dragging = false;
        if (dragging)
        {
            yaw -= Input.GetAxisRaw("Mouse X") * 4f;
            pitch = Mathf.Clamp(pitch + Input.GetAxisRaw("Mouse Y") * 3f, -80f, 80f);
        }
        if (over) lens.orthographicSize = Mathf.Clamp(lens.orthographicSize - Input.mouseScrollDelta.y * 0.04f, 0.11f, 0.85f);
        turntable.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void LegendaryUnlock(ArmoryItem item)
    {
        RectTransform modal = UIKit.Rect("Legendary", armoryView.transform);
        UIKit.Stretch(modal);
        UIFocus.Modal = modal;
        UIFocus.Reset(0.5f);
        modal.gameObject.AddComponent<Image>().color = new Color(0.028f, 0.037f, 0.048f, 0.97f);
        var t = UIKit.Text(modal, $"<size=22>KOLEKSİYONA EKLENDİ  ·  EFSANEVİ</size>\n\n{item.name}\n<size=23>TİTANYUM  ·  KARBON</size>", 62f, UIKit.Gold, TextAlignmentOptions.Center, true);
        UIKit.Stretch(t.rectTransform);
        Button b = UIKit.Button(modal, "İNCELE", () => { Destroy(modal.gameObject); ShowWeapon(item); }, new Vector2(260f, 60f));
        ((RectTransform)b.transform).anchoredPosition = Vector2.down * 190f;
    }

    void OnDestroy()
    {
        UIFocus.StickTaken = false;
        if (stage) Destroy(stage);
        if (!buffer) return;
        buffer.Release();
        Destroy(buffer);
    }
}
