using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Oyun kolu (Xbox, PlayStation, Switch, Steam Deck). Klavye/fare okumaları yerinde kalır, her eylem ayrıca buraya sorar.
/// - Menü, harita veya duraklatma açıkken basılan düğmeler oyuna sızmaz: bırakılıp yeniden basılmaları gerekir.
/// - Son kullanılan aygıt izlenir; ekrandaki tuş yazıları ona göre değişir (Prompt).
/// </summary>
public static class Pad
{
    public enum Brand { Xbox, PlayStation, Switch }

    /// <summary>Oyuncu en son kolu mu kullandı?</summary>
    public static bool Active { get; private set; }
    public static event Action DeviceChanged;
    /// <summary>Kullanılan kolun bağlantısı kesildi.</summary>
    public static event Action Lost;

    /// <summary>Nişan yardımı: düşmanın üstünde dönüş yavaşlar (1 = kapalı). Silah her karede günceller.</summary>
    public static float AimFriction = 1f;

    static Gamepad pad;
    static ulong blocked;               // menü açıkken basılmış, henüz bırakılmamış düğmeler
    static float turnTime;
    static readonly HoldButton east = new HoldButton(GamepadButton.East), north = new HoldButton(GamepadButton.North);

    // =====================================================================
    #region Oynanış
    public static Vector2 Move => pad == null ? Vector2.zero : pad.leftStick.ReadValue();
    public static bool Aim => Held(GamepadButton.LeftTrigger);
    public static bool FireHeld => Held(GamepadButton.RightTrigger);
    public static bool Fire => Down(GamepadButton.RightTrigger);
    public static bool Jump => Down(GamepadButton.South);
    public static bool Reload => Down(GamepadButton.West);
    /// <summary>B/Daire kısa basış: eğil. Uzun basış: yüzüstü yat.</summary>
    public static bool Crouch => east.Tap;
    public static bool Prone => east.Long;
    /// <summary>Y/Üçgen kısa basış: tüfek ↔ tabanca. Uzun basış: boş el.</summary>
    public static bool SwitchWeapon => north.Tap;
    public static bool Holster => north.Long;
    public static bool Sprint => Down(GamepadButton.LeftStick);
    public static bool Breath => Held(GamepadButton.LeftShoulder);
    public static bool Focus => Held(GamepadButton.RightShoulder);
    public static bool Tag => Down(GamepadButton.RightStick);
    public static bool Up => Down(GamepadButton.DpadUp);
    public static bool DownArrow => Down(GamepadButton.DpadDown);
    public static bool Left => Down(GamepadButton.DpadLeft);
    public static bool Right => Down(GamepadButton.DpadRight);

    /// <summary>Sağ çubuğun bu karedeki dönüşü (derece; dürbün yavaşlatmasından önce).</summary>
    public static Vector2 Look(float dt, bool aiming)
    {
        if (pad == null) return Vector2.zero;
        Vector2 stick = pad.rightStick.ReadValue();
        float m = Mathf.Min(1f, stick.magnitude);
        // Çubuk sonuna kadar itili kalınca dönüş hızlanır (yalnızca nişan almıyorken)
        turnTime = m > 0.95f && !aiming ? turnTime + dt : 0f;
        if (m < 0.001f) return Vector2.zero;
        float speed = (0.25f * m + 0.75f * m * m) * (1f + 0.6f * Mathf.Clamp01((turnTime - 0.25f) / 0.4f));
        return Vector2.Scale(stick / m, new Vector2(190f, 125f)) * (speed * dt * GameSettings.PadSensitivity * AimFriction);
    }
    #endregion

    // =====================================================================
    #region Menü (engellenmeyen, ham düğmeler)
    public static bool Pause => Raw(GamepadButton.Start);
    /// <summary>VIEW; PlayStation'da dokunmatik yüzey de açar.</summary>
    public static bool Map => Raw(GamepadButton.Select) ||
        (pad is UnityEngine.InputSystem.DualShock.DualShockGamepad ps && ps.touchpadButton != null && ps.touchpadButton.wasPressedThisFrame);
    public static bool Submit => Raw(GamepadButton.South);
    public static bool Back => UIOpen && Raw(GamepadButton.East);
    public static bool PrevTab => Raw(GamepadButton.LeftShoulder);
    public static bool NextTab => Raw(GamepadButton.RightShoulder);
    public static Vector2 LeftStick => Move;
    public static Vector2 RightStick => pad == null ? Vector2.zero : pad.rightStick.ReadValue();
    /// <summary>Sağ tetik artı, sol tetik eksi: yakınlaştırma.</summary>
    public static float Zoom => pad == null ? 0f : pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
    public static Vector2 DPad => pad == null ? Vector2.zero : pad.dpad.ReadValue();
    public static bool UIOpen { get; private set; }
    #endregion

    static ulong Bit(GamepadButton b) => 1UL << (int)b;
    static bool Raw(GamepadButton b) => pad != null && pad[b].wasPressedThisFrame;
    static bool Held(GamepadButton b) => pad != null && (blocked & Bit(b)) == 0 && pad[b].isPressed;
    static bool Down(GamepadButton b) => (blocked & Bit(b)) == 0 && Raw(b);

    /// <summary>Aynı düğmede kısa ve uzun basış.</summary>
    class HoldButton
    {
        const float LongTime = 0.32f;
        readonly GamepadButton button;
        float time = -1f;
        public bool Tap, Long;
        public HoldButton(GamepadButton b) => button = b;

        public void Tick(float dt)
        {
            Tap = Long = false;
            if (Down(button)) time = 0f;
            if (time < 0f) return;
            if ((blocked & Bit(button)) != 0) { time = -1f; return; }
            if (!Held(button)) { Tap = true; time = -1f; return; }
            time += dt;
            if (time < LongTime) return;
            Long = true;
            time = -1f;
        }
    }

    // =====================================================================
    #region Tuş yazıları
    public static Brand Type
    {
        get
        {
            if (pad == null) return Brand.Xbox;
            if (pad is UnityEngine.InputSystem.DualShock.DualShockGamepad) return Brand.PlayStation;
            string name = pad.layout + pad.description.product;
            return name.IndexOf("Switch", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("Pro Controller") ? Brand.Switch : Brand.Xbox;
        }
    }

    // Xbox adı → PlayStation, Switch
    static readonly (string xbox, string ps, string nintendo)[] names =
    {
        ("A", "Çarpı", "B"), ("B", "Daire", "A"), ("X", "Kare", "Y"), ("Y", "Üçgen", "X"),
        ("LB", "L1", "L"), ("RB", "R1", "R"), ("LT", "L2", "ZL"), ("RT", "R2", "ZR"),
        ("VIEW", "Dokunmatik yüzey", "−"), ("MENU", "Options", "+"),
    };

    static string Name(string xbox)
    {
        Brand type = Type;
        foreach (var n in names)
            if (n.xbox == xbox) return type == Brand.PlayStation ? n.ps : type == Brand.Switch ? n.nintendo : n.xbox;
        return xbox;
    }

    /// <summary>Kullanılan aygıta göre metin. Kol metnindeki {A}, {LT} gibi adlar kolun markasına çevrilir.</summary>
    public static string Tip(string keyboard, string gamepad) =>
        Active && gamepad != null ? Regex.Replace(gamepad, @"\{(\w+)\}", m => Name(m.Groups[1].Value)) : keyboard;

    /// <summary>Yazıyı aygıt değiştikçe kendiliğinden günceller.</summary>
    public static void Prompt(TextMeshProUGUI text, string keyboard, string gamepad) =>
        text.gameObject.AddComponent<PromptText>().Set(text, keyboard, gamepad);

    /// <summary>Tek metinde iki aygıt: "[Sağ tık|{LT}]: dürbün" — klavyede solu, kolda sağı görünür.</summary>
    public static void Prompt(TextMeshProUGUI text, string template) =>
        Prompt(text, Regex.Replace(template, @"\[([^|\]]*)\|([^\]]*)\]", "$1"), Regex.Replace(template, @"\[([^|\]]*)\|([^\]]*)\]", "$2"));

    class PromptText : MonoBehaviour
    {
        TextMeshProUGUI label;
        string keyboard, gamepad;
        public void Set(TextMeshProUGUI text, string kb, string gp) { label = text; keyboard = kb; gamepad = gp; Refresh(); }
        void OnEnable() { DeviceChanged += Refresh; Refresh(); }
        void OnDisable() => DeviceChanged -= Refresh;
        void Refresh() { if (label) label.text = Tip(keyboard, gamepad); }
    }
    #endregion

    // =====================================================================
    #region Titreşim
    static float low, high, rumbleLeft, rumbleTime = 1f;

    /// <summary>Kol titreşimi: low ağır, high ince motor (0-1); süre içinde söner.</summary>
    public static void Rumble(float lowMotor, float highMotor, float seconds)
    {
        if (!Active || pad == null || !GameSettings.Vibration) return;
        float now = rumbleLeft / rumbleTime;
        if (lowMotor + highMotor < (low + high) * now) return;      // güçlü titreşimi zayıfı kesmesin
        low = lowMotor;
        high = highMotor;
        rumbleLeft = rumbleTime = Mathf.Max(0.02f, seconds);
    }

    static void StopRumble()
    {
        if (rumbleLeft <= 0f) return;
        rumbleLeft = 0f;
        pad?.SetMotorSpeeds(0f, 0f);
    }

    static void TickRumble(float dt)
    {
        if (rumbleLeft <= 0f || pad == null) return;
        if (GameTime.Paused) { StopRumble(); return; }
        rumbleLeft -= dt;
        float k = Mathf.Clamp01(rumbleLeft / rumbleTime);
        pad.SetMotorSpeeds(low * k, high * k);
    }
    #endregion

    // =====================================================================
    #region Her kare
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        pad = Gamepad.current;
        Active = Application.isConsolePlatform || (pad != null && Keyboard.current == null);
        DeviceChanged = null;
        Lost = null;
        blocked = 0;
        AimFriction = 1f;
        rumbleLeft = 0f;
        UIOpen = false;
        UIFocus.Reset();
        var go = new GameObject("Pad");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Driver>();
    }

    static void SetActive(bool value)
    {
        if (Active == value) return;
        Active = value;
        if (!value) StopRumble();
        if (UIOpen) Cursor.visible = !value;
        DeviceChanged?.Invoke();
    }

    static void Poll()
    {
        // Birden çok kol varsa en son kullanılan
        if (Gamepad.current != pad)
        {
            StopRumble();
            pad = Gamepad.current;
            if (Active) DeviceChanged?.Invoke();
        }

        ulong pressed = 0;
        if (pad != null)
        {
            foreach (GamepadButton b in buttons) if (pad[b].isPressed) pressed |= Bit(b);
            if (pressed != 0 || pad.leftStick.ReadValue().sqrMagnitude > 0.09f || pad.rightStick.ReadValue().sqrMagnitude > 0.09f) SetActive(true);
        }
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        if (pressed == 0 && ((keys != null && keys.anyKey.wasPressedThisFrame) ||
                             (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 9f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))))
            SetActive(false);

        UIOpen = GameTime.Paused || UIFocus.HasTargets;
        blocked = UIOpen ? ulong.MaxValue : blocked & pressed;
        if (UIOpen && Active && Cursor.visible) Cursor.visible = false;

        float dt = Time.unscaledDeltaTime;
        east.Tick(dt);
        north.Tick(dt);
        TickRumble(dt);
    }

    static readonly GamepadButton[] buttons =
    {
        GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadRight,
        GamepadButton.North, GamepadButton.East, GamepadButton.South, GamepadButton.West,
        GamepadButton.LeftStick, GamepadButton.RightStick, GamepadButton.LeftShoulder, GamepadButton.RightShoulder,
        GamepadButton.Start, GamepadButton.Select, GamepadButton.LeftTrigger, GamepadButton.RightTrigger,
    };

    [DefaultExecutionOrder(-1000)]
    class Driver : MonoBehaviour
    {
        void OnEnable()
        {
            InputSystem.onDeviceChange += OnDevice;
            GameEvents.PlayerDamaged += OnDamage;
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDevice;
            GameEvents.PlayerDamaged -= OnDamage;
            StopRumble();
        }

        void OnApplicationPause(bool value) { if (value) StopRumble(); }

        static void OnDamage(float amount, Vector3 from) => Rumble(Mathf.Clamp01(0.35f + amount * 0.012f), 0.5f, 0.28f);

        static void OnDevice(InputDevice device, InputDeviceChange change)
        {
            if (device != pad || (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)) return;
            rumbleLeft = 0f;
            pad = null;
            if (Active) Lost?.Invoke();
        }

        void Update()
        {
            Poll();
            UIFocus.Tick();
        }
    }
    #endregion
}
