using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rigidbody tabanlı FPS kontrolcüsü.
/// - Eğim/merdiven desteği: zemine yapışma (ground snap), eğime paralel hareket, basamak çıkma (step-up)
/// - Akıcı kamera: ham mouse girdisi, basamak/iniş yumuşatma, yürürken kamera eğilmesi (tilt), head bob
/// - Silah hissi: sway, bob, koşu pozu, geri tepme
/// - FOV ve hassasiyet tek merkezden yönetilir (silah SetAimState ile bildirir)
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class FixedControllerPro : MonoBehaviour
{
    Rigidbody rb;
    CapsuleCollider capCollider;

    #region Inspector: Bullet Camera
    [Header("Bullet Camera State")]
    [Tooltip("Mermi kamerası aktifken true olur; oyuncu hareketi ve kamera durur.")]
    public bool isControllingBullet = false;
    #endregion

    #region Inspector: Weapon Recoil
    [Header("Weapon Recoil (silah modeli)")]
    public float recoilX = 0.2f;
    public float recoilY = 0.05f;
    public float recoilZ = 0.1f;
    public float snappiness = 15f;
    public float returnSpeed = 5f;
    [Tooltip("Ateş edince silahın geriye kayma miktarı (metre).")]
    public float recoilKickback = 0.06f;
    #endregion

    #region Inspector: Camera
    [Header("Camera")]
    public Camera playerCamera;
    public Transform cameraRoot;
    [Range(10f, 179f)] public float fov = 60f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    [Range(.1f, 10f)] public float mouseSensitivity = 2f;
    [Range(40f, 89f)] public float maxLookAngle = 80f;

    [Header("Camera Smoothing")]
    [Tooltip("Kapalı (önerilen): ham mouse girdisi, sıfır gecikme. Açık: mouseSmoothness hızında yumuşatılır.")]
    public bool smoothMouse = false;
    public float mouseSmoothness = 20f;
    [Tooltip("Gövde ölçeği (1,1,1) değilse kamera gövdeden ayrılıp kodla takip ettirilir. " +
             "Yukarı/aşağı bakarken silah modelinin yamulmasını (shear) engeller.")]
    public bool detachCameraFromScaledBody = true;

    [Header("Camera Feel")]
    [Tooltip("Sağa/sola yürürken kameranın yatma açısı (derece).")]
    public float strafeTilt = 1.2f;
    public float tiltSmooth = 8f;
    [Tooltip("Basamak çıkınca kameranın yeni yüksekliğe yumuşak geçiş süresi.")]
    public float stepSmoothTime = 0.1f;
    [Tooltip("Yere inince düşüş hızına göre kameranın çökme miktarı.")]
    public float landingDipPerSpeed = 0.03f;
    public float maxLandingDip = 0.3f;
    public float landingSpringStiffness = 120f;
    public float landingSpringDamping = 16f;

    [Header("Cursor & Crosshair")]
    public bool lockCursor = true;
    public bool crosshair = true;
    public Image crosshairImage;
    public Color crosshairColor = Color.white;

    [Header("Aim / FOV")]
    [Tooltip("Silah kendi zoom FOV'unu vermezse kullanılır.")]
    [Range(.1f, 179f)] public float zoomFOV = 30f;
    [Tooltip("Koşu vb. FOV geçiş hızı.")]
    [Range(.1f, 30f)] public float zoomStepTime = 10f;
    [Tooltip("Dürbüne girip çıkarken FOV geçiş hızı.")]
    [Range(1f, 60f)] public float scopeFovSpeed = 22f;
    public bool scaleSensitivityWithFOV = true;
    [Range(.05f, 1f)] public float zoomSensitivityMultiplier = 0.5f;

    [Header("Scope Sway (dürbünde nefes salınımı)")]
    [Tooltip("Dürbündeyken nişangahın doğal salınımı (derece). Nefes tutunca azalır.")]
    public float scopeSwayAmount = 0.3f;
    public float scopeSwaySpeed = 0.55f;
    #endregion

    #region Inspector: Movement
    [Header("Movement")]
    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    [Tooltip("Yerde hızlanma (m/s²). Yüksek = daha keskin.")]
    public float groundAcceleration = 55f;
    [Tooltip("Yerde durma/yavaşlama (m/s²).")]
    public float groundDeceleration = 70f;
    [Tooltip("Havada yön değiştirme kontrolü (m/s²).")]
    public float airAcceleration = 12f;
    [Range(0.1f, 1f)] public float aimSpeedMultiplier = 0.6f;

    [Header("Sprint")]
    public bool enableSprint = true;
    public bool unlimitedSprint = false;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public float sprintSpeed = 7f;
    public float sprintDuration = 5f;
    public float sprintCooldown = .5f;
    public float sprintFOV = 80f;

    [Header("Sprint Bar (UI)")]
    public bool useSprintBar = true;
    public bool hideBarWhenFull = true;
    public Image sprintBarBG;
    public Image sprintBar;

    [Header("Jump")]
    public bool enableJump = true;
    public KeyCode jumpKey = KeyCode.Space;
    [Tooltip("Zıplama anındaki dikey hız (m/s).")]
    public float jumpPower = 5f;
    [Tooltip("Kenardan düştükten sonra hâlâ zıplayabilme süresi.")]
    public float coyoteTime = 0.12f;
    [Tooltip("Yere inmeden hemen önce basılan zıplamayı hatırlama süresi.")]
    public float jumpBufferTime = 0.12f;
    [Tooltip("Düşerken yerçekimi çarpanı. >1 daha tok, daha az 'ay yüzeyi' hissi.")]
    public float fallGravityMultiplier = 1.6f;

    [Header("Crouch")]
    public bool enableCrouch = true;
    public bool holdToCrouch = true;
    public KeyCode crouchKey = KeyCode.LeftControl;
    [Range(.1f, 1f)] public float crouchHeightMultiplier = .5f;
    [Range(.1f, 1f)] public float speedReduction = .5f;
    public float crouchTransitionSpeed = 10f;

    [Header("Prone (yüzüstü)")]
    public bool enableProne = true;
    [Tooltip("Yüzüstü yat / kalk (aç-kapa).")]
    public KeyCode proneKey = KeyCode.Z;
    [Range(.1f, 1f)] public float proneHeightMultiplier = .3f;
    [Tooltip("Sürünme hızı (yürüme hızının oranı).")]
    [Range(.05f, 1f)] public float proneSpeedMultiplier = .28f;
    [Tooltip("Yatarken/kalkarken göz yüksekliğinin geçiş hızı (eğilmeden yavaş).")]
    public float proneTransitionSpeed = 4.5f;
    [Tooltip("Yatarken dürbün salınımı çarpanı.")]
    [Range(0f, 1f)] public float proneSwayMultiplier = .35f;
    [Tooltip("Yatarken iki ayak açıkken dürbün salınımı çarpanı.")]
    [Range(0f, 1f)] public float bipodSwayMultiplier = .12f;

    [Header("Ground / Slopes / Stairs")]
    public LayerMask groundLayer = ~0;
    [Tooltip("Yürünebilir en dik eğim.")]
    [Range(0f, 89f)] public float maxSlopeAngle = 50f;
    [Tooltip("Rampadan/basamaktan inerken zemine yapışma mesafesi (havalanmayı engeller).")]
    public float groundSnapDistance = 0.4f;
    [Tooltip("Otomatik çıkılabilecek en yüksek basamak (metre). <0 ise kapsül boyunun %30'u.")]
    public float maxStepHeight = -1f;
    public bool showGroundCheckDebug = false;
    #endregion

    #region Inspector: Head Bob
    [Header("Head Bob")]
    public bool enableHeadBob = true;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.08f, .05f, 0f);
    [Range(0.1f, 1f)] public float sprintBobReduction = 0.6f;
    [Tooltip("Head bob'a eşlik eden hafif kamera yatışı (derece).")]
    public float bobRoll = 0.25f;
    #endregion

    #region Inspector: Weapon Motion
    [Header("Weapon Sway / Bob")]
    [Tooltip("Boşsa otomatik bulunur.")]
    public Transform weaponHolder;
    [Tooltip("Sway/bob uygulanacak transform. Boşsa otomatik bulunur (silah scriptinin parent'ı).")]
    public Transform weapon;
    public float swayAmount = 1.25f;
    public float swaySmooth = 10f;
    public float maxSwayAngle = 7f;
    [Tooltip("Mouse hareketiyle silahın konum olarak gecikmesi.")]
    public float swayPositionAmount = 0.004f;
    public float zoomSwayReduction = 0.6f;
    public float breathSwayReduction = 0.25f;
    public float sprintSwayMultiplier = 1.5f;
    public Vector3 weaponBobAmount = new Vector3(0.01f, 0.008f, 0f);
    [Tooltip("Koşarken silahın pozu (lokal derece).")]
    public Vector3 sprintPoseRotation = new Vector3(10f, -16f, 8f);
    public Vector3 sprintPosePosition = new Vector3(0.03f, -0.03f, 0f);
    public float weaponPoseSmooth = 9f;
    #endregion

    #region Inspector: Steady Aim
    [Header("Steady Aim (nefes tutma)")]
    public KeyCode steadyAimKey = KeyCode.LeftShift;
    public bool useBreathLimit = true;
    public float steadySensitivityMultiplier = 0.35f;
    public float steadySwayMultiplier = 0.25f;
    public float breathDuration = 5f;
    public float breathRecovery = 1f;

    [Header("Breath UI")]
    public Image breathBar;
    public CanvasGroup breathBarCG;
    #endregion

    #region Inspector: Fall Damage
    [Header("Fall Damage")]
    public bool enableFallDamage = true;
    public float safeFallSpeed = -10f;
    public float lethalFallSpeed = -20f;
    public float maxFallDamage = 100f;
    public Action<float> onFallDamage;
    #endregion

    /// <summary>Her adımda tetiklenir (ayak sesi eklemek için).</summary>
    public event Action OnFootstep;
    /// <summary>Yere inince tetiklenir, parametre: iniş hızı (pozitif m/s).</summary>
    public event Action<float> OnLanded;

    /// <summary>Kamera ve silah tutucusu bu karedeki son yerine konunca (silah buna göre çizilir).</summary>
    public event Action WeaponPosed;

    float walkLoad = 1f, sprintLoad = 1f;
    /// <summary>Eldekinin ağırlığına göre yürüme ve koşma hızı çarpanları (silah bildirir).</summary>
    public void SetLoad(float walk, float sprint) { walkLoad = walk; sprintLoad = sprint; }

    /// <summary>Koşu gücü 0-1 (HUD).</summary>
    public float StaminaNormalized => unlimitedSprint ? 1f : sprintRemaining / Mathf.Max(0.01f, sprintDuration);
    /// <summary>Güç bitti, toparlanıyor.</summary>
    public bool IsWinded => isSprintCooldown;

    // ---------- Public state ----------
    public bool IsGrounded => isGrounded;
    public bool IsSprinting => isSprinting;
    public bool IsCrouched => isCrouched;
    /// <summary>Yüzüstü yatıyor mu?</summary>
    public bool IsProne => isProne;
    /// <summary>Silahta iki ayak var mı (silah bildirir).</summary>
    public bool BipodAvailable { get; set; }
    /// <summary>İki ayak yere açık mı: yüzüstü + iki ayaklı silah + sürünmüyor.</summary>
    public bool BipodDeployed => isProne && BipodAvailable && !IsCrawling;
    /// <summary>
    /// Yatarken hareket tuşuna basılıyor mu? (Hıza bakılmaz: fareyle dönerken gövdedeki küçük hız
    /// titremeleri durumu açıp kapatıyor, dürbün bir anda kayıyordu.)
    /// </summary>
    bool IsCrawling => isProne && (Mathf.Abs(inputH) > 0.1f || Mathf.Abs(inputV) > 0.1f);

    /// <summary>Duruşa göre dürbün salınımı çarpanı (ayakta 1).</summary>
    public float StanceSwayMultiplier
    {
        get
        {
            if (isProne)
            {
                if (IsCrawling) return 1.6f;                      // sürünürken nişan tutmaz
                return BipodAvailable ? bipodSwayMultiplier : proneSwayMultiplier;
            }
            return isCrouched ? 0.7f : 1f;
        }
    }

    /// <summary>Duruşa göre geri tepme çarpanı (ayakta 1).</summary>
    public float StanceRecoilMultiplier => BipodDeployed ? 0.35f : isProne ? 0.6f : isCrouched ? 0.85f : 1f;

    /// <summary>Duruşa göre isabet sapması çarpanı (ayakta 1).</summary>
    public float StanceSpreadMultiplier => BipodDeployed ? 0.45f : isProne ? 0.6f : isCrouched ? 0.8f : 1f;
    public bool IsAiming => isAiming;
    public bool IsScoped => isScoped;
    public bool IsHoldingBreath => isHoldingBreath;
    public bool IsOutOfBreath => outOfBreath;
    /// <summary>Nefes süresini çarpanla değiştirir ve nefesi doldurur (Derin nefes yeteneği).</summary>
    public void MultiplyBreath(float multiplier)
    {
        breathDuration *= multiplier;
        breathRecovery *= multiplier;
        breathRemaining = breathDuration;
    }

    /// <summary>Nefes 0-1 (HUD).</summary>
    public float BreathNormalized => breathRemaining / Mathf.Max(0.01f, breathDuration);
    /// <summary>Ayakta göz yüksekliği (m).</summary>
    public float EyeAboveFeet => eyeAboveFeet;
    public Vector3 Velocity => rb ? rb.linearVelocity : Vector3.zero;
    public float Yaw => yaw;
    public float Pitch => pitch;
    /// <summary>Oyuncuya ait tüm collider'lar (mermi bunları yok sayar).</summary>
    public Collider[] OwnColliders => ownColliders;

    // ---------- Input ----------
    float inputH, inputV;
    bool wantSprint;
    float jumpBufferedUntil = -1f;

    // ---------- Look ----------
    float yaw, pitch;
    Vector2 smoothedLook;
    Vector2 rawMouseDelta;
    float currentSensitivity;
    float currentTilt;

    // ---------- Aim (silahtan gelir) ----------
    bool isAiming, isScoped;
    float aimFov = -1f;
    float aimSensMultiplier = -1f;
    float fovKick;

    // ---------- Ground ----------
    bool isGrounded, wasGrounded;
    Vector3 groundNormal = Vector3.up;
    float groundDistance;
    float lastGroundedTime = -10f;
    float snapLockedUntil = -1f;
    const float GroundSkin = 0.05f;
    readonly RaycastHit[] castBuffer = new RaycastHit[12];
    readonly Collider[] overlapBuffer = new Collider[12];

    // ---------- Sprint / Crouch / Breath ----------
    bool isSprinting, isSprintCooldown;
    float sprintRemaining, sprintCooldownTimer;
    CanvasGroup sprintBarCG;
    bool isCrouched, isProne;
    float stanceSpeed = 10f;
    float originalCapsuleHeight;
    Vector3 originalCapsuleCenter;
    float crouchEyeOffset, crouchEyeOffsetTarget;
    float eyeAboveFeet = 1.7f;
    bool restoreInterpolation;
    float breathRemaining;
    bool outOfBreath, isHoldingBreath;

    // ---------- Camera position ----------
    bool cameraDetached;
    Vector3 eyeOffsetYawSpace;
    float stepCameraOffset, stepCameraVelocity;
    float pendingStepHeight, pendingStepTime;
    float landingOffset, landingVelocity;
    float pendingLandingSpeed;
    float bobTimer, bobBlend;
    int lastFootstepSign;

    // ---------- Weapon ----------
    Vector3 weaponOriginalPos;
    Quaternion weaponOriginalRot = Quaternion.identity;
    Vector2 weaponSwayRot;
    Vector3 weaponSwayPos;
    Vector3 weaponPoseRot, weaponPosePos;
    float strafeRoll;
    Vector3 currentRecoilRotation, targetRecoilRotation;
    float kickback, kickbackTarget;

    // ---------- Fall ----------
    float minYVelDuringFall;
    CameraRecoil cameraEffects;

    Collider[] ownColliders = Array.Empty<Collider>();

    // =====================================================================
    #region Unity lifecycle
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capCollider = GetComponent<CapsuleCollider>();

        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        rb.sleepThreshold = 0f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        EnsureFrictionlessMaterial();

        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        if (!cameraRoot && playerCamera)
            cameraRoot = playerCamera.transform.parent ? playerCamera.transform.parent : playerCamera.transform;

        AutoFindWeapon();
        if (weapon)
        {
            weaponOriginalPos = weapon.localPosition;
            weaponOriginalRot = weapon.localRotation;
        }

        if (crosshair && crosshairImage)
        {
            crosshairImage.enabled = true;
            crosshairImage.color = crosshairColor;
        }

        if (playerCamera)
        {
            playerCamera.fieldOfView = fov;
            // Duvara yaslanınca yakın kesme düzlemi duvarı kesip binanın içini göstermesin
            playerCamera.nearClipPlane = Mathf.Min(playerCamera.nearClipPlane, 0.04f);
            cameraEffects = playerCamera.GetComponent<CameraRecoil>();
        }
        originalCapsuleHeight = capCollider.height;
        originalCapsuleCenter = capCollider.center;

        sprintRemaining = sprintDuration;
        sprintCooldownTimer = sprintCooldown;
        breathRemaining = breathDuration;
        currentSensitivity = mouseSensitivity;

        yaw = transform.eulerAngles.y;
        if (cameraRoot)
        {
            float camPitch = cameraRoot.eulerAngles.x;
            pitch = camPitch > 180f ? camPitch - 360f : camPitch;
            eyeOffsetYawSpace = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * (cameraRoot.position - transform.position);
        }

        if (maxStepHeight < 0f) maxStepHeight = CapsuleWorldHeight() * 0.3f;

        GetCapsuleWorld(out _, out Vector3 capsuleBottom, out float capsuleRadius);
        float feetY = capsuleBottom.y - capsuleRadius;
        eyeAboveFeet = cameraRoot ? Mathf.Max(0.5f, cameraRoot.position.y - feetY) : CapsuleWorldHeight() * 0.9f;

        DetachCameraIfNeeded();
        RefreshOwnColliders();
    }

    void Start()
    {
        if (lockCursor) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (!crosshair && crosshairImage) crosshairImage.gameObject.SetActive(false);

        sprintBarCG = (useSprintBar && sprintBarBG) ? sprintBarBG.GetComponentInParent<CanvasGroup>() : null;

        if (useSprintBar && sprintBarBG && sprintBar)
        {
            sprintBarBG.gameObject.SetActive(true);
            sprintBar.gameObject.SetActive(true);
            if (hideBarWhenFull && sprintBarCG) sprintBarCG.alpha = 0f;
        }
        else
        {
            if (sprintBarBG) sprintBarBG.gameObject.SetActive(false);
            if (sprintBar) sprintBar.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        // Kamerayı gövdeden ayırdıysak oyuncuyla birlikte onu da temizle.
        if (cameraDetached && cameraRoot) Destroy(cameraRoot.gameObject);
    }

    void Update()
    {
        if (IsTimeFrozen) return;

        ReadInput();
        HandleCrouch();
        HandleBreath();
        HandleSprintStamina();
        UpdateSensitivity();
    }

    void FixedUpdate()
    {
        if (IsTimeFrozen) return;

        if (restoreInterpolation)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            restoreInterpolation = false;
        }

        float dt = Time.fixedDeltaTime;
        UpdateGround();

        rb.MoveRotation(Quaternion.Euler(0f, yaw, 0f));

        Vector3 wishDir = Quaternion.Euler(0f, yaw, 0f) * Vector3.ClampMagnitude(new Vector3(inputH, 0f, inputV), 1f);
        isSprinting = wantSprint && wishDir.sqrMagnitude > 0.01f && isGrounded;

        HandleJump();
        Move(wishDir, dt);
        if (isGrounded && !isControllingBullet) TryStepUp(wishDir);
        TrackLanding();
    }

    void LateUpdate()
    {
        if (IsTimeFrozen) return;

        float dtU = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        HandleCursorRelock();
        HandleLook(dtU);
        UpdateCameraTransform(dtU);
        UpdateFOV(dtU);
        UpdateWeaponMotion();
        WeaponPosed?.Invoke();
    }
    #endregion

    bool IsTimeFrozen => Time.timeScale == 0f || GameTime.Paused;

    // =====================================================================
    #region Input
    void ReadInput()
    {
        if (!playerCanMove || isControllingBullet)
        {
            inputH = inputV = 0f;
            wantSprint = padSprint = false;
            return;
        }

        Vector2 move = Pad.Active ? Pad.Move : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        inputH = move.x;
        inputV = move.y;

        // Kolda sol çubuğa bir kez basmak yeter: çubuk bırakılana ya da nişan alınana kadar koşar
        if (Pad.Sprint) padSprint = true;
        if (inputV < 0.4f || isAiming) padSprint = false;

        wantSprint = enableSprint && (Input.GetKey(sprintKey) || padSprint) && !isAiming && !isCrouched && !isProne && inputV > 0.1f
                     && (unlimitedSprint || (sprintRemaining > 0f && !isSprintCooldown));

        if (enableJump && (Input.GetKeyDown(jumpKey) || Pad.Jump)) jumpBufferedUntil = Time.time + jumpBufferTime;
    }

    bool padSprint;

    void HandleCursorRelock()
    {
        // Alt-Tab sonrası tıklayınca imleç tekrar kilitlensin.
        if (lockCursor && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    #endregion

    // =====================================================================
    #region Look & Camera
    void UpdateSensitivity()
    {
        float sens = mouseSensitivity;
        if (isScoped && scaleSensitivityWithFOV)
            sens *= aimSensMultiplier > 0f ? aimSensMultiplier : zoomSensitivityMultiplier;
        if (isHoldingBreath) sens *= steadySensitivityMultiplier;
        currentSensitivity = sens;
    }

    void HandleLook(float dtU)
    {
        rawMouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        bool cursorFree = lockCursor && Cursor.lockState != CursorLockMode.Locked;
        if (!cameraCanMove || isControllingBullet || cursorFree)
            rawMouseDelta = Vector2.zero;

        // Kol: derece cinsinden dönüş, fare birimine çevrilir (dürbün yavaşlatması ikisine de aynı uygulanır)
        if (cameraCanMove && !isControllingBullet && !Pad.UIOpen)
            rawMouseDelta += Pad.Look(dtU, isAiming) * ((isAiming && !isScoped ? 0.6f : 1f) / Mathf.Max(0.05f, mouseSensitivity));

        Vector2 look = rawMouseDelta;
        if (smoothMouse && mouseSmoothness > 0f)
        {
            smoothedLook = Vector2.Lerp(smoothedLook, look, 1f - Mathf.Exp(-mouseSmoothness * dtU));
            look = smoothedLook;
        }

        yaw += look.x * currentSensitivity;
        pitch += (invertCamera ? look.y : -look.y) * currentSensitivity;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
    }

    void UpdateCameraTransform(float dtU)
    {
        if (!cameraRoot) return;
        float dt = Time.deltaTime;

        // --- Crouch göz yüksekliği ---
        crouchEyeOffset = Mathf.Lerp(crouchEyeOffset, crouchEyeOffsetTarget, 1f - Mathf.Exp(-stanceSpeed * dt));

        // --- Basamak yumuşatma: step-up anında kamera eski yükseklikten yumuşakça yetişir ---
        if (dt > 0f)
            stepCameraOffset = Mathf.SmoothDamp(stepCameraOffset, 0f, ref stepCameraVelocity, stepSmoothTime, Mathf.Infinity, dt);

        // Interpolation henüz yükselişin tamamını göstermiyorsa sadece görünen kısmı telafi et
        float stepCompensation = 0f;
        if (pendingStepHeight > 0f)
        {
            float alpha = Mathf.Clamp01((Time.time - pendingStepTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime));
            if (alpha >= 1f)
            {
                stepCameraOffset = Mathf.Max(stepCameraOffset - pendingStepHeight, -maxStepHeight * 1.5f);
                pendingStepHeight = 0f;
            }
            else stepCompensation = -pendingStepHeight * alpha;
        }

        // --- İniş yaylanması ---
        if (pendingLandingSpeed > 0f)
        {
            landingVelocity -= Mathf.Min(pendingLandingSpeed * landingDipPerSpeed, maxLandingDip) * 12f;
            pendingLandingSpeed = 0f;
        }
        float springAccel = -landingSpringStiffness * landingOffset - landingSpringDamping * landingVelocity;
        landingVelocity += springAccel * dtU;
        landingOffset += landingVelocity * dtU;
        landingOffset = Mathf.Clamp(landingOffset, -maxLandingDip, maxLandingDip);

        // --- Head bob ---
        Vector3 horizVel = rb.linearVelocity; horizVel.y = 0f;
        float speed01 = isGrounded ? Mathf.Clamp01(horizVel.magnitude / Mathf.Max(0.01f, walkSpeed)) : 0f;
        bobBlend = Mathf.Lerp(bobBlend, speed01, 1f - Mathf.Exp(-10f * dt));
        Vector2 bob = Vector2.zero;
        float roll = 0f;
        if (enableHeadBob)
        {
            float freq = bobSpeed * (isSprinting ? 1.25f : isProne ? 0.55f : isCrouched ? 0.8f : 1f);
            bobTimer += dt * freq * Mathf.Max(speed01, 0.2f);
            float amp = bobBlend * (isScoped ? 0.15f : isAiming ? 0.5f : 1f) * (isSprinting ? sprintBobReduction * 1.4f : 1f)
                        * (isProne ? 0.6f : 1f);
            bob.x = Mathf.Sin(bobTimer) * bobAmount.x * amp;
            bob.y = (0.5f - Mathf.Cos(bobTimer * 2f) * 0.5f) * -bobAmount.y * amp; // her adımda hafif çökme
            roll = Mathf.Sin(bobTimer) * bobRoll * amp;

            int sign = Mathf.Cos(bobTimer * 2f) > 0f ? 1 : -1;
            if (sign != lastFootstepSign && sign > 0 && bobBlend > 0.3f) OnFootstep?.Invoke();
            lastFootstepSign = sign;
        }

        // --- Strafe tilt ---
        float targetTilt = isControllingBullet ? 0f : -inputH * strafeTilt * (isScoped ? 0.2f : 1f);
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, 1f - Mathf.Exp(-tiltSmooth * dt));

        // --- Dürbün salınımı (nefes) ---
        Vector2 sway = ScopeSway();

        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 right = yawRot * Vector3.right;
        float vertical = stepCameraOffset + stepCompensation + landingOffset - crouchEyeOffset + bob.y;

        cameraRoot.position = transform.position + yawRot * eyeOffsetYawSpace + Vector3.up * vertical + right * bob.x;
        cameraRoot.rotation = Quaternion.Euler(pitch + sway.y, yaw + sway.x, currentTilt + roll);
    }

    float swayAmountSmoothed = -1f;

    Vector2 ScopeSway()
    {
        if (!isScoped || scopeSwayAmount <= 0f) { swayAmountSmoothed = -1f; return Vector2.zero; }
        float t = Time.unscaledTime * scopeSwaySpeed;
        float target = scopeSwayAmount;
        if (isHoldingBreath) target *= steadySwayMultiplier;
        else if (outOfBreath) target *= 2.2f;
        target *= StanceSwayMultiplier;
        if (isSprinting || !isGrounded) target *= 2f;
        // Salınım miktarı yumuşakça değişsin: nefes tutma, yatma, iki ayak açılma/kapanma anında nişangâh sıçramasın
        float dtU = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (swayAmountSmoothed < 0f) swayAmountSmoothed = target;
        float rate = target < swayAmountSmoothed ? 2.5f : 1.5f;   // sakinleşmek biraz daha hızlı
        swayAmountSmoothed = Mathf.Lerp(swayAmountSmoothed, target, 1f - Mathf.Exp(-rate * dtU));
        float amount = swayAmountSmoothed;
        // Yavaş "8" çizen nefes hareketi + hafif gürültü
        float x = (Mathf.Sin(t) + (Mathf.PerlinNoise(t * 0.7f, 0.3f) - 0.5f) * 0.8f) * amount;
        float y = (Mathf.Sin(t * 2f) * 0.5f + (Mathf.PerlinNoise(0.7f, t * 0.7f) - 0.5f) * 0.8f) * amount;
        return new Vector2(x, y);
    }

    void UpdateFOV(float dtU)
    {
        if (!playerCamera) return;

        float target = fov;
        float speed = zoomStepTime;
        if (isScoped)
        {
            target = aimFov > 0f ? aimFov : zoomFOV;
            speed = scopeFovSpeed;
        }
        else if (isSprinting)
        {
            target = Mathf.Max(sprintFOV, fov + 7f);   // ayarlardan geniş FOV seçilse de koşu hissedilsin
        }
        else if (Mathf.Abs(playerCamera.fieldOfView - fov) > 15f)
        {
            speed = scopeFovSpeed; // dürbünden çıkış hızlı olsun
        }

        fovKick = Mathf.Lerp(fovKick, 0f, 1f - Mathf.Exp(-8f * dtU));
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, target + fovKick, 1f - Mathf.Exp(-speed * dtU));
    }

    /// <summary>Anlık FOV vuruşu (ateş, patlama vb.). Pozitif = geniş.</summary>
    public void AddFovKick(float degrees) => fovKick += degrees;

    /// <summary>Silah her kare nişan durumunu bildirir.</summary>
    /// <param name="aiming">Nişan tuşu basılı (ADS hareketi sürüyor olabilir)</param>
    /// <param name="scoped">Dürbün tamamen açık (zoom + overlay)</param>
    public void SetAimState(bool aiming, bool scoped, float scopedFov, float scopedSensitivityMultiplier)
    {
        isAiming = aiming;
        isScoped = scoped;
        aimFov = scopedFov;
        aimSensMultiplier = scopedSensitivityMultiplier;
    }

    void DetachCameraIfNeeded()
    {
        if (!detachCameraFromScaledBody || !cameraRoot || cameraRoot == transform || !cameraRoot.IsChildOf(transform)) return;

        Vector3 s = transform.lossyScale;
        bool uniform = Mathf.Approximately(s.x, s.y) && Mathf.Approximately(s.y, s.z);
        if (uniform) return;

        // Ölçekli bir parent altında dönen objeler yamulur (shear). Kamerayı kök seviyeye alıp
        // aynı dünya ölçeğini kendi üzerinde tutuyoruz: düz bakarken görüntü birebir aynı kalır.
        cameraRoot.SetParent(null, true);
        cameraRoot.name = name + "_" + cameraRoot.name;
        cameraDetached = true;
    }
    #endregion

    // =====================================================================
    #region Movement
    float CurrentMoveSpeed()
    {
        float walk = walkSpeed * walkLoad, speed = walk;
        if (isSprinting) speed = sprintSpeed * sprintLoad;
        if (isCrouched) speed = walk * speedReduction;
        if (isProne) speed = walk * proneSpeedMultiplier;
        if (isAiming) speed *= aimSpeedMultiplier;
        return speed;
    }

    void Move(Vector3 wishDir, float dt)
    {
        Vector3 vel = rb.linearVelocity;
        float targetSpeed = CurrentMoveSpeed();
        bool hasInput = wishDir.sqrMagnitude > 0.0001f;

        if (isControllingBullet)
        {
            rb.useGravity = !isGrounded;
            rb.linearVelocity = new Vector3(0f, isGrounded ? 0f : vel.y, 0f);
            return;
        }

        if (isGrounded)
        {
            // Hedef hızı zemin düzlemine yansıt: rampada/merdivende yukarı-aşağı akıcı hareket.
            Vector3 target = Vector3.zero;
            if (hasInput)
            {
                Vector3 onPlane = Vector3.ProjectOnPlane(wishDir, groundNormal);
                if (onPlane.sqrMagnitude > 0.0001f) target = onPlane.normalized * wishDir.magnitude * targetSpeed;
            }

            Vector3 currentOnPlane = Vector3.ProjectOnPlane(vel, groundNormal);
            float accel = hasInput ? groundAcceleration : groundDeceleration;
            Vector3 newVel = Vector3.MoveTowards(currentOnPlane, target, accel * dt);

            // Zemine yapış: küçük boşlukları kapat, basamaktan/rampadan inerken havalanma.
            if (groundDistance > GroundSkin)
                newVel += -groundNormal * Mathf.Min((groundDistance - GroundSkin) / dt, 12f);

            rb.useGravity = false; // yerde yerçekimi kapalı → eğimde kaymaz, durunca yerinde kalır
            rb.linearVelocity = newVel;
        }
        else
        {
            rb.useGravity = true;
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            if (hasInput)
                horiz = Vector3.MoveTowards(horiz, wishDir * targetSpeed, airAcceleration * dt);

            float vy = vel.y;
            if (vy < 0f) vy += Physics.gravity.y * (fallGravityMultiplier - 1f) * dt;
            rb.linearVelocity = new Vector3(horiz.x, vy, horiz.z);
        }
    }

    void HandleJump()
    {
        if (!enableJump || isControllingBullet || !playerCanMove) return;
        if (Time.time > jumpBufferedUntil) return;

        bool canJump = isGrounded || (Time.time - lastGroundedTime <= coyoteTime && Time.time > snapLockedUntil);
        if (!canJump) return;

        if (isProne)
        {
            jumpBufferedUntil = -1f;
            TryStandUp();   // yatarken zıplama tuşu: ayağa kalk
            return;
        }
        if (isCrouched && !TryStandUp()) return;

        jumpBufferedUntil = -1f;
        snapLockedUntil = Time.time + 0.2f; // zıplarken zemine yapıştırma
        isGrounded = false;
        rb.useGravity = true;

        Vector3 vel = rb.linearVelocity;
        vel.y = jumpPower;
        rb.linearVelocity = vel;
    }

    void TryStepUp(Vector3 wishDir)
    {
        if (maxStepHeight <= 0f || wishDir.sqrMagnitude < 0.01f) return;

        Vector3 dir = wishDir.normalized;
        GetCapsuleWorld(out Vector3 top, out Vector3 bottom, out float radius);
        Vector3 feet = bottom - Vector3.up * radius;
        float probe = radius + 0.2f;

        // 1) Ayak hizasında bir engel var mı ve dik mi?
        if (!Physics.Raycast(feet + Vector3.up * 0.04f, dir, out RaycastHit low, probe, groundLayer, QueryTriggerInteraction.Ignore))
            return;
        if (IsOwnCollider(low.collider)) return;
        if (Vector3.Angle(low.normal, Vector3.up) <= maxSlopeAngle) return; // eğim; normal hareket halleder

        // 2) Basamak yüksekliğinin üstü boş mu?
        if (Physics.Raycast(feet + Vector3.up * (maxStepHeight + 0.02f), dir, probe + 0.1f, groundLayer, QueryTriggerInteraction.Ignore))
            return;

        // 3) Basamağın üst yüzeyini bul
        Vector3 downOrigin = low.point + dir * 0.08f;
        downOrigin.y = feet.y + maxStepHeight + 0.05f;
        if (!Physics.Raycast(downOrigin, Vector3.down, out RaycastHit topHit, maxStepHeight + 0.05f, groundLayer, QueryTriggerInteraction.Ignore))
            return;
        if (Vector3.Angle(topHit.normal, Vector3.up) > maxSlopeAngle) return;

        float height = topHit.point.y - feet.y;
        if (height <= 0.02f || height > maxStepHeight) return;

        // 4) Yeni konumda kapsül sığıyor mu?
        Vector3 offset = Vector3.up * (height + 0.01f) + dir * 0.02f;
        int overlaps = Physics.OverlapCapsuleNonAlloc(top + offset, bottom + offset, radius * 0.95f, overlapBuffer, groundLayer, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlaps; i++)
            if (!IsOwnCollider(overlapBuffer[i])) return;

        rb.position += offset;
        // Kamera eski yükseklikte kalır, sonra yumuşakça yetişir. Rigidbody interpolation yükselişi
        // bir fizik adımına yaydığı için ofseti de aynı oranda uyguluyoruz (bkz. UpdateCameraTransform).
        pendingStepHeight += height;
        pendingStepTime = Time.fixedTime;
    }
    #endregion

    // =====================================================================
    #region Ground
    void UpdateGround()
    {
        wasGrounded = isGrounded;

        GetCapsuleWorld(out _, out Vector3 bottom, out float radius);
        float castRadius = radius * 0.9f;
        float castUp = radius * 0.5f;
        Vector3 origin = bottom + Vector3.up * castUp;
        float restDistance = castUp + (radius - castRadius);
        float castDistance = restDistance + groundSnapDistance + GroundSkin;

        bool hit = SphereCastIgnoringSelf(origin, castRadius, castDistance, out RaycastHit hitInfo);

        bool snapAllowed = Time.time > snapLockedUntil;
        isGrounded = false;
        groundNormal = Vector3.up;
        groundDistance = 0f;

        if (hit && Time.time > snapLockedUntil)
        {
            groundDistance = Mathf.Max(0f, hitInfo.distance - restDistance);
            Vector3 normal = hitInfo.normal;

            // Kenarlarda sphere cast'in normali yuvarlanır; mümkünse gerçek yüzey normalini al.
            if (Physics.Raycast(hitInfo.point + Vector3.up * 0.05f, Vector3.down, out RaycastHit surface, 0.15f, groundLayer, QueryTriggerInteraction.Ignore)
                && !IsOwnCollider(surface.collider)
                && Vector3.Angle(surface.normal, Vector3.up) <= maxSlopeAngle)
            {
                normal = surface.normal;
            }

            bool walkable = Vector3.Angle(normal, Vector3.up) <= maxSlopeAngle;
            bool closeEnough = groundDistance <= GroundSkin || (wasGrounded && snapAllowed);

            if (walkable && closeEnough)
            {
                isGrounded = true;
                groundNormal = normal;
            }
        }

        if (isGrounded) lastGroundedTime = Time.time;

        if (showGroundCheckDebug)
            Debug.DrawRay(origin, Vector3.down * castDistance, isGrounded ? Color.green : Color.red, Time.fixedDeltaTime);
    }

    bool SphereCastIgnoringSelf(Vector3 origin, float radius, float distance, out RaycastHit best)
    {
        best = default;
        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, castBuffer, distance, groundLayer, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = castBuffer[i];
            if (IsOwnCollider(h.collider) || h.distance <= 0f) continue;
            if (h.distance < bestDist) { bestDist = h.distance; best = h; found = true; }
        }
        return found;
    }

    void TrackLanding()
    {
        float vy = rb.linearVelocity.y;
        if (!isGrounded)
        {
            minYVelDuringFall = Mathf.Min(minYVelDuringFall, vy);
            return;
        }

        if (!wasGrounded)
        {
            float impact = -minYVelDuringFall;
            if (impact > 2f)
            {
                pendingLandingSpeed = impact;
                if (cameraEffects)
                {
                    cameraEffects.AddKick(new Vector3(Mathf.Min(impact * 0.3f, 4f), 0f, 0f)); // + X = aşağı bak
                    if (impact > 8f) cameraEffects.AddShake(Mathf.InverseLerp(8f, 20f, impact) * 0.6f);
                }
                if (impact > 4f) Pad.Rumble(Mathf.Clamp01(impact / 16f), 0.1f, 0.16f);
                OnLanded?.Invoke(impact);
            }

            if (enableFallDamage && minYVelDuringFall < safeFallSpeed)
            {
                float t = Mathf.InverseLerp(safeFallSpeed, lethalFallSpeed, minYVelDuringFall);
                onFallDamage?.Invoke(Mathf.Lerp(0f, maxFallDamage, t));
            }
        }
        minYVelDuringFall = 0f;
    }
    #endregion

    // =====================================================================
    #region Sprint / Crouch / Breath
    void HandleSprintStamina()
    {
        if (isSprinting && !unlimitedSprint)
        {
            sprintRemaining -= Time.deltaTime / Mathf.Max(0.5f, sprintLoad);   // ağır silah daha çabuk yorar
            if (sprintRemaining <= 0f)
            {
                sprintRemaining = 0f;
                isSprintCooldown = true;
                sprintCooldownTimer = sprintCooldown;
            }
        }
        else if (enableSprint && !unlimitedSprint)
        {
            sprintRemaining = Mathf.Min(sprintRemaining + Time.deltaTime, sprintDuration);
            if (isSprintCooldown)
            {
                sprintCooldownTimer -= Time.deltaTime;
                if (sprintCooldownTimer <= 0f) isSprintCooldown = false;
            }
        }

        if (useSprintBar && sprintBar)
            sprintBar.transform.localScale = new Vector3(sprintRemaining / Mathf.Max(0.01f, sprintDuration), 1f, 1f);

        if (hideBarWhenFull && sprintBarCG)
        {
            bool full = sprintRemaining >= sprintDuration * 0.99f;
            float target = full && !isSprinting ? 0f : 1f;
            sprintBarCG.alpha = Mathf.MoveTowards(sprintBarCG.alpha, target, (full ? 3f : 5f) * Time.deltaTime);
        }
    }

    void HandleCrouch()
    {
        if (!enableCrouch || isControllingBullet) return;

        // Yüzüstü yat / kalk (Z)
        if (enableProne && (Input.GetKeyDown(proneKey) || Pad.Prone))
        {
            if (isProne)
            {
                if (!TryStandUp() && HasHeadroom(crouchHeightMultiplier)) ApplyStance(true, false);
            }
            else if (isGrounded) ApplyStance(false, true);
            return;
        }

        if (isProne)
        {
            // Yatarken eğilme tuşu: dizlerin üstüne kalk
            if ((Input.GetKeyDown(crouchKey) || Pad.Crouch) && HasHeadroom(crouchHeightMultiplier))
            {
                ApplyStance(true, false);
                padCrouch = Pad.Active;
            }
            return;
        }

        // Kolda eğilme her zaman aç/kapa
        if (Pad.Crouch)
        {
            if (isCrouched) TryStandUp(); else ApplyStance(true, false);
            padCrouch = isCrouched;
            return;
        }

        if (holdToCrouch)
        {
            bool held = Input.GetKey(crouchKey);
            if (held && !isCrouched) ApplyStance(true, false);
            else if (held) padCrouch = false;
            else if (isCrouched && !padCrouch) TryStandUp();
        }
        else if (Input.GetKeyDown(crouchKey))
        {
            if (isCrouched) TryStandUp(); else ApplyStance(true, false);
        }
    }

    bool padCrouch;     // kolla eğildi: tuş basılı değil diye kaldırma

    /// <summary>Kapsül verilen boy oranına kadar uzayabilir mi (başın üstü boş mu)?</summary>
    bool HasHeadroom(float heightMultiplier)
    {
        GetCapsuleWorld(out Vector3 top, out _, out float radius);
        float target = Mathf.Max(originalCapsuleHeight * heightMultiplier, capCollider.radius * 2f + 0.01f);
        float extra = (target - capCollider.height) * Mathf.Abs(transform.lossyScale.y);
        if (extra <= 0.01f) return true;
        return !(Physics.SphereCast(top, radius * 0.9f, Vector3.up, out RaycastHit h, extra, groundLayer, QueryTriggerInteraction.Ignore)
                 && !IsOwnCollider(h.collider));
    }

    bool TryStandUp()
    {
        // Başının üstü kapalıysa ayağa kalkma (tavana gömülmeyi engeller).
        if (!HasHeadroom(1f)) return false;
        ApplyStance(false, false);
        return true;
    }

    /// <summary>Duruşu uygular: ayakta / eğilmiş / yüzüstü.</summary>
    void ApplyStance(bool crouch, bool prone)
    {
        bool wasProne = isProne;
        isCrouched = crouch && !prone;
        isProne = prone;
        float mult = prone ? proneHeightMultiplier : crouch ? crouchHeightMultiplier : 1f;
        float h = Mathf.Max(originalCapsuleHeight * mult, capCollider.radius * 2f + 0.01f);
        // Ayak noktası sabit kalsın diye merkezi aşağı kaydır (eskiden kapsül ortadan küçülüp havada kalıyordu).
        float centerShift = (originalCapsuleHeight - h) * 0.5f;
        capCollider.height = h;
        capCollider.center = originalCapsuleCenter - Vector3.up * centerShift;
        // Göz yüksekliği kapsülle orantılı alçalır
        crouchEyeOffsetTarget = eyeAboveFeet * (1f - mult);
        // Yere yatmak/kalkmak eğilmekten daha yavaş ve ağır hissettirsin
        stanceSpeed = prone || wasProne ? proneTransitionSpeed : crouchTransitionSpeed;
        if (prone != wasProne)
        {
            Sfx.Play2D(Sfx.Pouch, prone ? 0.35f : 0.25f, prone ? 0.8f : 0.95f);   // kumaş/teçhizat hışırtısı
            if (prone && cameraEffects) cameraEffects.AddKick(new Vector3(1.2f, 0f, 0.8f));
        }
    }

    void HandleBreath()
    {
        if (!useBreathLimit) { isHoldingBreath = false; return; }

        bool wantsToHoldBreath = isScoped && (Input.GetKey(steadyAimKey) || Pad.Breath) && !isControllingBullet;

        if (isHoldingBreath)
        {
            if (!wantsToHoldBreath || breathRemaining <= 0f)
            {
                isHoldingBreath = false;
                if (breathRemaining <= 0f) { outOfBreath = true; breathRemaining = 0f; }
            }
        }
        else
        {
            if (outOfBreath && breathRemaining > breathDuration * 0.35f) outOfBreath = false;
            if (!outOfBreath && wantsToHoldBreath && breathRemaining > 0.1f) isHoldingBreath = true;
        }

        // Nefes gerçek zamanla akar: slow-motion'da nefes tutmak "bedava" olmasın.
        if (isHoldingBreath) breathRemaining = Mathf.Max(0f, breathRemaining - Time.unscaledDeltaTime * (isProne ? 0.65f : 1f));
        else breathRemaining = Mathf.Min(breathDuration, breathRemaining + Time.unscaledDeltaTime * breathRecovery);

        if (breathBar)
        {
            breathBar.fillAmount = breathRemaining / Mathf.Max(0.01f, breathDuration);
            breathBar.color = outOfBreath ? new Color(1f, 0.35f, 0.3f) : Color.white;
        }

        if (breathBarCG)
        {
            float targetAlpha = (breathRemaining >= breathDuration * 0.99f) ? 0f : 1f;
            breathBarCG.alpha = Mathf.Lerp(breathBarCG.alpha, targetAlpha, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
        }
    }
    #endregion

    // =====================================================================
    #region Weapon motion
    void AutoFindWeapon()
    {
        if (weapon) return;
        if (weaponHolder) { weapon = weaponHolder; return; }

        Transform searchRoot = cameraRoot ? cameraRoot : transform;
        SniperGunNew gun = searchRoot.GetComponentInChildren<SniperGunNew>(true);
        if (gun && gun.transform.parent && (!playerCamera || gun.transform.parent != playerCamera.transform))
            weapon = gun.transform.parent;
    }

    /// <summary>Silah modelinin geri tepmesi. Kamera tepmesi CameraRecoil'da.</summary>
    public void RecoilFire()
    {
        targetRecoilRotation += new Vector3(
            -Mathf.Abs(recoilX) * 6f,
            UnityEngine.Random.Range(-recoilY, recoilY) * 6f,
            UnityEngine.Random.Range(-recoilZ, recoilZ) * 10f);
        kickbackTarget += recoilKickback;
    }

    void UpdateWeaponMotion()
    {
        float dt = Time.deltaTime;

        // Geri tepme: hızlı vuruş, yavaş dönüş (kare hızından bağımsız)
        targetRecoilRotation = Vector3.Lerp(targetRecoilRotation, Vector3.zero, 1f - Mathf.Exp(-returnSpeed * dt));
        currentRecoilRotation = Vector3.Lerp(currentRecoilRotation, targetRecoilRotation, 1f - Mathf.Exp(-snappiness * dt));
        kickbackTarget = Mathf.Lerp(kickbackTarget, 0f, 1f - Mathf.Exp(-returnSpeed * 1.5f * dt));
        kickback = Mathf.Lerp(kickback, kickbackTarget, 1f - Mathf.Exp(-snappiness * 1.5f * dt));

        if (!weapon) return;

        float swayMul = 1f;
        if (isAiming) swayMul *= zoomSwayReduction;
        if (isHoldingBreath) swayMul *= breathSwayReduction;
        if (isSprinting) swayMul *= sprintSwayMultiplier;

        // Mouse sway (silah bakışın biraz gerisinde kalır)
        Vector2 md = isControllingBullet ? Vector2.zero : rawMouseDelta;
        Vector2 targetSwayRot = new Vector2(
            Mathf.Clamp(-md.y * swayAmount * swayMul, -maxSwayAngle, maxSwayAngle),
            Mathf.Clamp(md.x * swayAmount * swayMul, -maxSwayAngle, maxSwayAngle));
        Vector3 targetSwayPos = Vector3.ClampMagnitude(new Vector3(-md.x, -md.y, 0f) * swayPositionAmount * swayMul, 0.03f);

        float k = 1f - Mathf.Exp(-swaySmooth * dt);
        weaponSwayRot = Vector2.Lerp(weaponSwayRot, targetSwayRot, k);
        weaponSwayPos = Vector3.Lerp(weaponSwayPos, targetSwayPos, k);

        // Yürüme bob'u
        float bobAmp = bobBlend * (isAiming ? 0.2f : 1f) * (isSprinting ? 1.6f : 1f);
        Vector3 bobPos = new Vector3(
            Mathf.Sin(bobTimer) * weaponBobAmount.x,
            -Mathf.Abs(Mathf.Cos(bobTimer)) * weaponBobAmount.y,
            0f) * bobAmp;

        // Koşu pozu + havadayken hafif aşağı + iniş yaylanması
        bool sprintPose = isSprinting && !isAiming;
        Vector3 poseRotTarget = sprintPose ? sprintPoseRotation : Vector3.zero;
        Vector3 posePosTarget = sprintPose ? sprintPosePosition : Vector3.zero;
        if (!isGrounded && !isControllingBullet) posePosTarget += new Vector3(0f, -0.015f, 0f);
        posePosTarget += new Vector3(0f, landingOffset * 0.15f, 0f);
        float pk = 1f - Mathf.Exp(-weaponPoseSmooth * dt);
        weaponPoseRot = Vector3.Lerp(weaponPoseRot, poseRotTarget, pk);
        weaponPosePos = Vector3.Lerp(weaponPosePos, posePosTarget, pk);

        // Yana yürürken silah yatışı
        strafeRoll = Mathf.Lerp(strafeRoll, -inputH * 2.5f * (isAiming ? 0.2f : 1f), pk);

        weapon.localPosition = weaponOriginalPos + weaponSwayPos + bobPos + weaponPosePos + new Vector3(0f, 0f, -kickback);
        weapon.localRotation = weaponOriginalRot
            * Quaternion.Euler(weaponPoseRot)
            * Quaternion.Euler(weaponSwayRot.x, weaponSwayRot.y, strafeRoll + weaponSwayRot.y * 0.5f)
            * Quaternion.Euler(currentRecoilRotation);
    }
    #endregion

    // =====================================================================
    #region Gövde ölçüsü
    /// <summary>
    /// Çarpışma gövdesini insan ölçüsüne getirir (sahnedeki kapsül 4 m boyunda; kapıdan ve çatı altından geçemiyor).
    /// Ayakların yeri değişmez. Awake'ten sonra, Teleport'tan önce çağrılmalı.
    /// </summary>
    public void SetBody(float height, float radius, float eyeHeight, float stepHeight)
    {
        GetCapsuleWorld(out _, out Vector3 bottom, out float oldRadius);
        float feet = bottom.y - oldRadius - rb.position.y;          // ayak, gövde merkezine göre
        Vector3 s = transform.lossyScale;
        float sy = Mathf.Max(0.01f, Mathf.Abs(s.y));

        capCollider.radius = radius / Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)));
        originalCapsuleHeight = height / sy;
        originalCapsuleCenter = new Vector3(0f, (feet + height * 0.5f) / sy, 0f);
        capCollider.height = originalCapsuleHeight;
        capCollider.center = originalCapsuleCenter;

        eyeOffsetYawSpace.y = feet + eyeHeight;
        eyeAboveFeet = eyeHeight;
        maxStepHeight = stepHeight;
    }
    #endregion

    // =====================================================================
    #region Teleport
    /// <summary>Oyuncuyu ayakları verilen noktada olacak şekilde ışınlar (level başlangıcı vb.).</summary>
    public void Teleport(Vector3 feetPosition, float newYaw)
    {
        GetCapsuleWorld(out _, out Vector3 bottom, out float radius);
        Vector3 feetNow = bottom - Vector3.up * radius;
        Vector3 pivot = feetPosition + (rb.position - feetNow) + Vector3.up * 0.05f;

        // Interpolation eski konumdan yeni konuma "kaymasın" diye bir fizik adımı kapat
        rb.interpolation = RigidbodyInterpolation.None;
        restoreInterpolation = true;

        yaw = newYaw;
        pitch = 0f;
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        rb.position = pivot;
        rb.rotation = rot;
        transform.SetPositionAndRotation(pivot, rot);
        rb.linearVelocity = Vector3.zero;

        stepCameraOffset = stepCameraVelocity = 0f;
        pendingStepHeight = 0f;
        landingOffset = landingVelocity = 0f;
        minYVelDuringFall = 0f;
        isGrounded = wasGrounded = true;

        if (cameraRoot)
        {
            cameraRoot.position = pivot + rot * eyeOffsetYawSpace;
            cameraRoot.rotation = rot;
        }
    }
    #endregion

    // =====================================================================
    #region Bullet camera
    /// <summary>Mermi kamerası açılınca/kapanınca çağrılır.</summary>
    public void ToggleBulletControl(bool state)
    {
        isControllingBullet = state;

        if (playerCamera) playerCamera.enabled = !state;
        if (crosshairImage) crosshairImage.enabled = !state && crosshair;

        rawMouseDelta = Vector2.zero;
        smoothedLook = Vector2.zero;
        inputH = inputV = 0f;
    }
    #endregion

    // =====================================================================
    #region Helpers
    void EnsureFrictionlessMaterial()
    {
        // Sürtünmeli kapsül duvara/basamağa sürtünüp takılır. Hareketi zaten kod yönettiği için sürtünmeyi sıfırlıyoruz.
        PhysicsMaterial mat = capCollider.sharedMaterial;
        if (mat && mat.dynamicFriction <= 0.001f && mat.staticFriction <= 0.001f) return;

        capCollider.material = new PhysicsMaterial("PlayerNoFriction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
    }

    void RefreshOwnColliders()
    {
        var list = new List<Collider>(GetComponentsInChildren<Collider>(true));
        if (cameraDetached && cameraRoot) list.AddRange(cameraRoot.GetComponentsInChildren<Collider>(true));
        ownColliders = list.ToArray();
    }

    bool IsOwnCollider(Collider c)
    {
        if (!c) return false;
        if (c == capCollider) return true;
        for (int i = 0; i < ownColliders.Length; i++) if (ownColliders[i] == c) return true;
        return false;
    }

    float CapsuleWorldHeight() => capCollider.height * Mathf.Abs(transform.lossyScale.y);

    /// <summary>Kapsülün dünya uzayındaki üst/alt küre merkezleri ve yarıçapı.</summary>
    void GetCapsuleWorld(out Vector3 top, out Vector3 bottom, out float radius)
    {
        Vector3 s = transform.lossyScale;
        radius = capCollider.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
        float half = Mathf.Max(capCollider.height * Mathf.Abs(s.y) * 0.5f, radius);
        Vector3 center = rb.position + rb.rotation * Vector3.Scale(capCollider.center, s);
        top = center + Vector3.up * (half - radius);
        bottom = center - Vector3.up * (half - radius);
    }
    #endregion
}
