using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Max Payne / Sniper Elite tarzı sinematik mermi kamerası.
///
/// B tuşu modu değiştirir: Kapalı → Her Atış → Sadece Düşman.
/// Mod açıkken ateş edince:
///   1) Zaman anında yavaşlar (hedef mesafesine göre otomatik ayarlanır, uçuş hep ~2 sn sürer)
///   2) Kamera mermiyi arkadan-yandan, yavaşça etrafında dönerek takip eder
///   3) Çarpmaya yaklaşırken zaman daha da yavaşlar, kamera yana açılır ve yakınlaşır
///   4) Çarpmada kısa bir an donar, vuruş noktasının etrafında döner, sonra oyuncuya döner
/// Boşluk veya sol tık sinematiği geçer.
///
/// Sahneye eklemek zorunlu değil: silah ilk atışta otomatik oluşturur. Ayarları değiştirmek
/// istersen sahneye boş bir obje + bu bileşeni ekle, silah onu kullanır.
/// </summary>
[DisallowMultipleComponent]
public class BulletCamera : MonoBehaviour
{
    public enum Mode { Off, EveryShot, EnemyOnly }

    [Header("Aktivasyon")]
    [Tooltip("Mod değiştirme tuşu: Kapalı → Her Atış → Sadece Düşman → Kapalı")]
    public KeyCode toggleKey = KeyCode.B;
    public Mode mode = Mode.Off;
    [Tooltip("Bu mesafeden yakın atışlarda sinematik açılmaz (metre).")]
    public float minDistance = 10f;
    [Tooltip("Görevi bitiren son öldürmede, mod kapalı olsa bile sinematik aç.")]
    public bool alwaysOnFinalKill = true;
    [Tooltip("Son öldürme sinematiği için en kısa mesafe (metre).")]
    public float finalKillMinDistance = 5f;
    [Tooltip("Sinematiği geçme tuşu (sol tık da geçer).")]
    public KeyCode skipKey = KeyCode.Space;

    [Header("Zaman (gerçek saniye)")]
    [Tooltip("Mermi uçuşunun gerçek zamanda yaklaşık süresi. Mesafeye göre zaman ölçeği otomatik ayarlanır.")]
    public float targetFlightTime = 2f;
    public float minTimeScale = 0.015f;
    public float maxTimeScale = 0.3f;
    [Tooltip("Çarpmadan önceki son anlarda ekstra yavaşlama çarpanı.")]
    [Range(0.05f, 1f)] public float finalApproachSlowdown = 0.3f;
    [Tooltip("Çarpmaya kaç saniye kala ekstra yavaşlama başlasın.")]
    public float finalApproachTime = 0.5f;
    [Tooltip("Çarpma anındaki zaman ölçeği (neredeyse donuk).")]
    public float impactTimeScale = 0.04f;
    [Tooltip("Bekleme sonunda ulaşılan zaman ölçeği (düşmanın devrilişini ağır çekimde görmek için).")]
    public float impactEndTimeScale = 0.35f;
    public float enemyHoldTime = 1.6f;
    public float missHoldTime = 0.5f;
    [Tooltip("Oyuncuya dönerken zamanın normale dönme süresi.")]
    public float timeRampOut = 0.35f;
    public float maxCinematicTime = 8f;

    [Header("Takip Kamerası")]
    public float followDistance = 0.4f;
    public float followHeight = 0.06f;
    public float sideOffset = 0.1f;
    [Tooltip("Kameranın mermi etrafında dönme hızı (derece/sn).")]
    public float orbitSpeed = 18f;
    public float offsetSmoothTime = 0.15f;
    [Tooltip("Oyuncunun gözünden mermiye uçuş süresi.")]
    public float introBlendTime = 0.3f;
    public float flightFov = 50f;
    public float finalFov = 34f;
    [Tooltip("Max Payne tarzı hafif yan yatma (derece).")]
    public float dutchAngle = 6f;
    [Tooltip("El kamerası titremesi (derece).")]
    public float handheldShake = 0.3f;

    [Header("Çarpma Anı")]
    public float impactCameraDistance = 1.6f;
    public float impactOrbitSpeed = 30f;
    public float impactShake = 2f;

    [Header("Sinematik Görünüm")]
    public bool letterbox = true;
    [Range(0f, 0.25f)] public float letterboxSize = 0.1f;
    [Tooltip("Sinematik boyunca ekran arayüzünü (HUD) gizle.")]
    public bool hideHud = true;
    [Tooltip("Vignette, hafif renk solması ve kromatik sapma ekler (URP post-processing).")]
    public bool cinematicLook = true;
    [Range(0f, 1f)] public float vignetteIntensity = 0.4f;
    [Range(-100f, 0f)] public float desaturation = -30f;
    [Range(0f, 1f)] public float chromaticAberration = 0.35f;

    [Header("Yönlendirme (opsiyonel)")]
    [Tooltip("Uçuş sırasında mouse ile mermiyi hafifçe yönlendir (mermide ControlledBullet olmalı).")]
    public bool allowSteering = false;

    public static BulletCamera Instance { get; private set; }
    public bool IsActive => state != State.Idle;

    enum State { Idle, Flight, Impact }
    State state = State.Idle;

    Camera cam;
    Bullet bullet;
    FixedControllerPro player;
    Camera playerCam;

    float elapsed;
    float cruiseScale, currentScale;
    float sideSign;
    float orbitAngle;
    Vector3 offsetLocal, offsetVelocity;
    Vector3 introPos;
    Quaternion introRot;
    float introFov;
    Vector3 lastBulletPos, lastBulletDir;

    BulletImpact impact;
    float holdTimer, impactHoldTotal;
    Vector3 impactOrbitDir;
    float impactDistance;
    Vector3 camVelocity;

    bool rampingOut;
    float rampScale = 1f;

    float trauma;
    float letterboxAmount;
    float messageTimer;
    string message;

    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    Volume cinematicVolume;
    float volumeWeight;

    // ==================================================================
    /// <summary>Sahnedeki BulletCamera'yı bulur, yoksa oluşturur.</summary>
    public static BulletCamera GetOrCreate()
    {
        if (Instance) return Instance;
        Instance = FindAnyObjectByType<BulletCamera>();
        if (Instance) return Instance;

        var go = new GameObject("BulletCamera");
        Instance = go.AddComponent<BulletCamera>();
        return Instance;
    }

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        cam = GetComponent<Camera>();
        if (!cam) cam = gameObject.AddComponent<Camera>();
        cam.enabled = false;
    }

    void OnDisable()
    {
        if (IsActive) End();
        GameTime.Release(this);
        rampingOut = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (cinematicVolume && cinematicVolume.profile) Destroy(cinematicVolume.profile);
    }

    // ==================================================================
    #region Public API
    /// <summary>Bu atış için sinematik açılmalı mı? finalKill: görevi bitiren son öldürme.</summary>
    public bool ShouldTrigger(bool didHit, RaycastHit hit, float distance, bool finalKill = false)
    {
        if (IsActive || GameTime.Paused) return false;
        if (finalKill && alwaysOnFinalKill && distance >= finalKillMinDistance) return true;
        if (mode == Mode.Off) return false;
        if (distance < minDistance) return false;

        if (mode == Mode.EnemyOnly)
        {
            if (!didHit || !hit.collider) return false;
            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            return enemy && !enemy.IsDead;
        }
        return true;
    }

    /// <summary>Sinematiği başlatır.</summary>
    public void Begin(Bullet target, FixedControllerPro controller, Camera fromCamera, float expectedDistance)
    {
        if (IsActive || !target || !fromCamera) return;

        // Önceki dönüş rampası sürüyorsa iptal et
        rampingOut = false;

        bullet = target;
        player = controller;
        playerCam = fromCamera;
        bullet.Impacted += OnBulletImpact;
        bullet.Expired += OnBulletExpired;

        float speed = Mathf.Max(1f, bullet.Velocity.magnitude);

        // Uzun iz kameranın dibinden geçip görüntüyü kapatmasın: kısa ve ince bir iz bırak.
        if (bullet.TryGetComponent(out TrailRenderer trail))
        {
            trail.time = 3f / speed;
            trail.widthMultiplier *= 0.4f;
        }
        cruiseScale = Mathf.Clamp(expectedDistance / (speed * Mathf.Max(0.1f, targetFlightTime)), minTimeScale, maxTimeScale);
        currentScale = cruiseScale;
        GameTime.Request(this, currentScale); // Max Payne usulü: zaman anında yavaşlar

        SyncCameraSettings(fromCamera);
        introPos = fromCamera.transform.position;
        introRot = fromCamera.transform.rotation;
        introFov = fromCamera.fieldOfView;
        transform.SetPositionAndRotation(introPos, introRot);
        cam.fieldOfView = introFov;

        lastBulletPos = bullet.transform.position;
        lastBulletDir = bullet.Velocity.normalized;
        sideSign = Random.value < 0.5f ? -1f : 1f;
        orbitAngle = Random.Range(-25f, 25f);
        offsetLocal = new Vector3(sideOffset * sideSign, followHeight, -followDistance * 3f);
        offsetVelocity = Vector3.zero;
        elapsed = 0f;
        trauma = 0f;

        cam.enabled = true;
        if (player) player.ToggleBulletControl(true);
        else fromCamera.enabled = false;

        if (hideHud) HideHud();
        state = State.Flight;
    }

    /// <summary>Sinematiği bitirip oyuncuya döner.</summary>
    public void End()
    {
        if (state == State.Idle) return;

        if (bullet)
        {
            bullet.Impacted -= OnBulletImpact;
            bullet.Expired -= OnBulletExpired;
        }
        bullet = null;
        state = State.Idle;

        cam.enabled = false;
        if (player) player.ToggleBulletControl(false);
        else if (playerCam) playerCam.enabled = true;
        RestoreHud();

        // Zaman yumuşakça normale dönsün
        rampingOut = true;
        rampScale = Mathf.Min(currentScale, 1f);
        GameTime.Request(this, rampScale);
    }
    #endregion

    // ==================================================================
    #region Update
    void Update()
    {
        if (GameTime.Paused) return;

        if ((Input.GetKeyDown(toggleKey) || (Pad.Left && !Pad.Aim)) && !IsActive)
        {
            mode = (Mode)(((int)mode + 1) % 3);
            message = mode switch
            {
                Mode.EveryShot => "MERMİ KAMERASI: HER ATIŞ",
                Mode.EnemyOnly => "MERMİ KAMERASI: SADECE DÜŞMAN",
                _ => "MERMİ KAMERASI: KAPALI"
            };
            messageTimer = 1.6f;
        }
    }

    void LateUpdate()
    {
        if (GameTime.Paused) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        messageTimer -= dt;
        letterboxAmount = Mathf.MoveTowards(letterboxAmount, IsActive ? 1f : 0f, dt * 4f);
        UpdateCinematicLook(dt);

        if (rampingOut)
        {
            rampScale = Mathf.MoveTowards(rampScale, 1f, dt / Mathf.Max(0.01f, timeRampOut));
            if (rampScale >= 1f) { rampingOut = false; GameTime.Release(this); }
            else GameTime.Request(this, rampScale * rampScale); // ease-in
        }

        if (state == State.Flight) UpdateFlight(dt);
        else if (state == State.Impact) UpdateImpact(dt);
    }

    bool SkipPressed => elapsed > 0.25f && (Input.GetKeyDown(skipKey) || Input.GetMouseButtonDown(0) || Pad.Jump || Pad.Fire);

    void UpdateFlight(float dt)
    {
        elapsed += dt;
        if (SkipPressed || elapsed > maxCinematicTime) { End(); return; }

        if (!bullet)
        {
            // Mermi olay bildirmeden yok olduysa
            End();
            return;
        }

        Vector3 pos = bullet.transform.position;
        Vector3 vel = bullet.Velocity;
        Vector3 dir = vel.sqrMagnitude > 0.0001f ? vel.normalized : lastBulletDir;
        lastBulletPos = pos;
        lastBulletDir = dir;

        // Opsiyonel yönlendirme
        if (allowSteering && bullet.TryGetComponent(out ControlledBullet steer))
            steer.Steer(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")), dt);

        // --- Zaman: çarpmaya yaklaştıkça daha da yavaşla ---
        float remaining = float.PositiveInfinity;
        if (Physics.Raycast(pos, dir, out RaycastHit ahead, 3000f, bullet.HitMask, QueryTriggerInteraction.Ignore))
            remaining = ahead.distance;

        float speed = Mathf.Max(0.01f, vel.magnitude);
        float realTimeToImpact = remaining / (speed * cruiseScale);
        float approach = 1f - Mathf.Clamp01(realTimeToImpact / Mathf.Max(0.01f, finalApproachTime));
        approach = approach * approach * (3f - 2f * approach);

        currentScale = cruiseScale * Mathf.Lerp(1f, finalApproachSlowdown, approach);
        GameTime.Request(this, currentScale);

        // --- Kamera: merminin arkasında/yanında, yavaşça etrafında dönerek ---
        orbitAngle += orbitSpeed * sideSign * dt;
        float side = Mathf.Lerp(sideOffset, sideOffset * 5f, approach);
        float back = Mathf.Lerp(followDistance, followDistance * 0.55f, approach);
        Vector3 desiredLocal = Quaternion.AngleAxis(orbitAngle, Vector3.forward) * new Vector3(side * sideSign, followHeight, 0f)
                               + new Vector3(0f, 0f, -back);
        offsetLocal = Vector3.SmoothDamp(offsetLocal, desiredLocal, ref offsetVelocity, offsetSmoothTime, Mathf.Infinity, dt);

        Quaternion frame = Quaternion.LookRotation(dir, Vector3.up);
        Vector3 camPos = pos + frame * offsetLocal;
        Vector3 lookTarget = pos + dir * Mathf.Lerp(0.5f, 0.1f, approach);
        Quaternion camRot = Quaternion.LookRotation(lookTarget - camPos, Vector3.up)
                            * Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 0.9f) * dutchAngle * sideSign)
                            * ShakeRotation(handheldShake);

        // Oyuncunun gözünden mermiye yumuşak geçiş
        float blend = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, introBlendTime));
        blend = blend * blend * (3f - 2f * blend);
        transform.SetPositionAndRotation(
            Vector3.Lerp(introPos, camPos, blend),
            Quaternion.Slerp(introRot, camRot, blend));
        cam.fieldOfView = Mathf.Lerp(introFov, Mathf.Lerp(flightFov, finalFov, approach), blend);
    }

    void UpdateImpact(float dt)
    {
        elapsed += dt;
        holdTimer -= dt;
        if (holdTimer <= 0f || SkipPressed) { End(); return; }

        // Vuruş noktasının etrafında yavaşça dön
        impactOrbitDir = Quaternion.AngleAxis(impactOrbitSpeed * sideSign * dt, Vector3.up) * impactOrbitDir;
        impactDistance = Mathf.Lerp(impactDistance, impactCameraDistance, 1f - Mathf.Exp(-3f * dt));

        Vector3 desired = impact.point + impactOrbitDir * impactDistance;

        // Kamera duvarın içine girmesin
        Vector3 from = impact.point + impact.normal * 0.05f;
        Vector3 toCam = desired - from;
        if (Physics.SphereCast(from, 0.1f, toCam.normalized, out RaycastHit block, toCam.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
            desired = from + toCam.normalized * Mathf.Max(0.2f, block.distance - 0.05f);

        Vector3 pos = Vector3.SmoothDamp(transform.position, desired, ref camVelocity, 0.12f, Mathf.Infinity, dt);
        Quaternion rot = Quaternion.LookRotation(impact.point - pos, Vector3.up)
                         * Quaternion.Euler(0f, 0f, dutchAngle * 0.5f * sideSign)
                         * ShakeRotation(handheldShake);
        transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, finalFov * 1.1f, 1f - Mathf.Exp(-4f * dt));

        trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.5f);

        // Vuruş anı neredeyse donuk başlar, sonra düşüşü görmek için ağır çekim açılır.
        float holdProgress = 1f - Mathf.Clamp01(holdTimer / Mathf.Max(0.01f, impactHoldTotal));
        currentScale = Mathf.Lerp(impactTimeScale, impactEndTimeScale, holdProgress * holdProgress);
        GameTime.Request(this, currentScale);
    }

    void OnBulletImpact(Bullet b, BulletImpact hit)
    {
        if (state != State.Flight) return;

        impact = hit;
        state = State.Impact;
        holdTimer = hit.isEnemy ? enemyHoldTime : missHoldTime;
        impactHoldTotal = holdTimer;
        trauma = Mathf.Clamp01(trauma + (hit.isEnemy ? 1f : 0.5f));

        Vector3 fromPoint = transform.position - hit.point;
        if (fromPoint.sqrMagnitude < 0.0001f) fromPoint = -hit.direction;
        impactDistance = fromPoint.magnitude;
        impactOrbitDir = fromPoint.normalized;
        camVelocity = Vector3.zero;

        currentScale = impactTimeScale;
        GameTime.Request(this, currentScale);
        Unsubscribe(b);
    }

    void OnBulletExpired(Bullet b)
    {
        Unsubscribe(b);
        if (state == State.Flight) End();
    }

    void Unsubscribe(Bullet b)
    {
        if (!b) return;
        b.Impacted -= OnBulletImpact;
        b.Expired -= OnBulletExpired;
    }

    Quaternion ShakeRotation(float baseAmount)
    {
        float t = Time.unscaledTime;
        float amount = baseAmount + trauma * trauma * impactShake;
        return Quaternion.Euler(
            (Mathf.PerlinNoise(t * 1.3f, 0.1f) - 0.5f) * 2f * amount,
            (Mathf.PerlinNoise(0.3f, t * 1.1f) - 0.5f) * 2f * amount,
            (Mathf.PerlinNoise(t * 0.9f, 0.7f) - 0.5f) * amount);
    }
    #endregion

    // ==================================================================
    #region Camera / HUD / Look
    void SyncCameraSettings(Camera src)
    {
        cam.cullingMask = src.cullingMask;
        cam.clearFlags = src.clearFlags;
        cam.backgroundColor = src.backgroundColor;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = Mathf.Max(src.farClipPlane, 1500f);
        cam.depth = src.depth;
        cam.allowHDR = src.allowHDR;
        cam.allowMSAA = src.allowMSAA;

        var srcData = src.GetUniversalAdditionalCameraData();
        var dstData = cam.GetUniversalAdditionalCameraData();
        if (srcData && dstData)
        {
            dstData.renderShadows = srcData.renderShadows;
            dstData.antialiasing = srcData.antialiasing;
            dstData.antialiasingQuality = srcData.antialiasingQuality;
            dstData.volumeLayerMask = srcData.volumeLayerMask | (1 << gameObject.layer);
            dstData.renderPostProcessing = srcData.renderPostProcessing || cinematicLook;
        }
    }

    void HideHud()
    {
        hiddenCanvases.Clear();
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || !c.enabled || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.enabled = false;
            hiddenCanvases.Add(c);
        }
    }

    void RestoreHud()
    {
        foreach (Canvas c in hiddenCanvases) if (c) c.enabled = true;
        hiddenCanvases.Clear();
    }

    void UpdateCinematicLook(float dt)
    {
        if (!cinematicLook) return;

        if (!cinematicVolume)
        {
            if (!IsActive) return;
            CreateCinematicVolume();
        }

        volumeWeight = Mathf.MoveTowards(volumeWeight, IsActive ? 1f : 0f, dt * 3f);
        cinematicVolume.weight = volumeWeight;
        cinematicVolume.enabled = volumeWeight > 0f;
    }

    void CreateCinematicVolume()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "BulletCam (runtime)";

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(vignetteIntensity);
        vignette.smoothness.Override(0.45f);

        var color = profile.Add<ColorAdjustments>(true);
        color.saturation.Override(desaturation);
        color.contrast.Override(12f);

        var chroma = profile.Add<ChromaticAberration>(true);
        chroma.intensity.Override(chromaticAberration);

        cinematicVolume = gameObject.AddComponent<Volume>();
        cinematicVolume.isGlobal = true;
        cinematicVolume.priority = 100f;
        cinematicVolume.sharedProfile = profile;
        cinematicVolume.weight = 0f;
    }

    void OnGUI()
    {
        // Sinematik siyah bantlar
        if (letterbox && letterboxAmount > 0f)
        {
            float eased = letterboxAmount * letterboxAmount * (3f - 2f * letterboxAmount);
            float h = Screen.height * letterboxSize * eased;
            Color prev = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        // Mod değişim bildirimi
        if (messageTimer > 0f && !string.IsNullOrEmpty(message))
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(Screen.height * 0.028f),
                fontStyle = FontStyle.Bold
            };
            float a = Mathf.Clamp01(messageTimer / 0.4f);
            Rect r = new Rect(0, Screen.height * 0.78f, Screen.width, Screen.height * 0.06f);
            style.normal.textColor = new Color(0f, 0f, 0f, 0.6f * a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), message, style);
            style.normal.textColor = new Color(1f, 0.92f, 0.75f, a);
            GUI.Label(r, message, style);
        }
    }
    #endregion
}
