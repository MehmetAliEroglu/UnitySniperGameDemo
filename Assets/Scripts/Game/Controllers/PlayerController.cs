/*using UnityEngine;
using UnityEngine.UI;
using System;

[RequireComponent(typeof(Rigidbody))]
public class FixedControllerPro : MonoBehaviour
{
    private Rigidbody rb;

    #region Recoil System
    [Header("Recoil System")]
    // Silahın ne kadar yukarı tepeceği
    public float recoilX = 2f;
    // Silahın ne kadar sağa/sola tepeceği (Rastgelelik için)
    public float recoilY = 0.5f;
    // Silahın ne kadar geriye tepeceği (Kickback - Görsel)
    public float recoilZ = 0.35f;

    // Tepmenin ne kadar sert olacağı (Yüksek = Küt diye vurur)
    public float snappiness = 6f;
    // Silahın eski yerine ne kadar hızlı döneceği (Düşük = Kontrol zorlaşır)
    public float returnSpeed = 2f;

    private Vector3 currentRecoilRotation;
    private Vector3 targetRecoilRotation;
    #endregion

    #region Camera
    [Header("Camera")]
    public Camera playerCamera;
    public Transform cameraRoot;
    [Range(10f, 179f)] public float fov = 60f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    [Range(.1f, 10f)] public float mouseSensitivity = 2f;
    [Range(40f, 90f)] public float maxLookAngle = 50f;

    [Header("Cursor & Crosshair")]
    public bool lockCursor = true;
    public bool crosshair = true;
    public Image crosshairImage;
    public Color crosshairColor = Color.white;

    private float yaw;
    private float pitch;

    [Header("Zoom")]
    public bool enableZoom = true;
    public bool holdToZoom = false;
    public KeyCode zoomKey = KeyCode.Mouse1;
    [Range(.1f, 179f)] public float zoomFOV = 30f;
    [Range(.1f, 20f)] public float zoomStepTime = 5f;
    private bool isZoomed = false;

    [Header("Scope Overlay (UI)")]
    public CanvasGroup scopeOverlay;
    public float scopeFadeSpeed = 10f;

    [Header("Sensitivity Scaling")]
    [Tooltip("Zoom'da hassasiyeti otomatik düşür")]
    public bool scaleSensitivityWithFOV = true;
    [Range(.05f, 1f)] public float zoomSensitivityMultiplier = 0.5f;
    private float currentSensitivity;
    #endregion

    #region Movement
    [Header("Movement")]
    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    public float maxVelocityChange = 10f;

    private bool isWalking = false;

    [Header("Sprint")]
    public bool enableSprint = true;
    public bool unlimitedSprint = false;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public float sprintSpeed = 7f;
    public float sprintDuration = 5f;
    public float sprintCooldown = .5f;
    public float sprintFOV = 80f;
    public float sprintFOVStepTime = 10f;

    [Header("Sprint Bar (UI)")]
    public bool useSprintBar = true;
    public bool hideBarWhenFull = true;
    public Image sprintBarBG;
    public Image sprintBar;
    [Range(.1f, .5f)] public float sprintBarWidthPercent = .3f;
    [Range(.001f, .025f)] public float sprintBarHeightPercent = .015f;

    private CanvasGroup sprintBarCG;
    private bool isSprinting = false;
    private float sprintRemaining;
    private float sprintBarWidth;
    private float sprintBarHeight;
    private bool isSprintCooldown = false;
    private float sprintCooldownReset;

    [Header("Jump")]
    public bool enableJump = true;
    public KeyCode jumpKey = KeyCode.Space;
    public float jumpPower = 5f;
    private bool isGrounded = false;

    [Header("Crouch")]
    public bool enableCrouch = true;
    public bool holdToCrouch = true;
    public KeyCode crouchKey = KeyCode.LeftControl;
    [Range(.1f, 1f)] public float crouchHeight = .75f;
    [Range(.1f, 1f)] public float speedReduction = .5f;
    private bool isCrouched = false;
    private Vector3 originalScale;

    [Header("Ground Check - FIXED")]
    public LayerMask groundLayer = ~0;
    [Tooltip("Ground check mesafesi - çok küçükse zıplamaz")]
    [Range(0.1f, 2f)] public float groundCheckDistance = 1.1f;
    [Tooltip("Ground check radius - daha büyük = daha güvenilir")]
    [Range(0.1f, 1f)] public float groundCheckRadius = 0.4f;
    [Tooltip("Debug için ground check'i göster")]
    public bool showGroundCheckDebug = true;
    #endregion

    #region Head Bob
    [Header("Head Bob")]
    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);

    [Header("Sprint Head Bob Control")]
    [Tooltip("Sprint'te head bob miktarını azalt")]
    [Range(0.1f, 1f)] public float sprintBobReduction = 0.6f;
    [Tooltip("Sprint FOV geçiş hızını azalt (titreme önleme)")]
    [Range(0.1f, 1f)] public float sprintFOVSmoothing = 0.5f;

    private Vector3 jointOriginalPos;
    private float bobTimer = 0f;
    #endregion

    #region Weapon Sway - FIXED
    [Header("Weapon Sway - OPTIMIZED")]
    [Tooltip("Weapon Holder transform (Camera'nın child'ı olmalı)")]
    public Transform weaponHolder;           // 🔹 Weapon Holder
    [Tooltip("Ana silah transform (Weapon Holder'ın child'ı)")]
    public Transform weapon;                 // 🔹 Ana silah

    [Space(5)]
    public float swayAmount = 1.25f;
    public float swaySmooth = 10f;
    public float maxSwayAngle = 7f;

    [Header("Sway Reduction")]
    public float zoomSwayReduction = 0.6f;      // Zoom'da sway azaltma
    public float breathSwayReduction = 0.25f;   // Nefes tutmada sway azaltma
    public float sprintSwayMultiplier = 1.5f;   // Sprint'te sway artırma

    private Vector2 currentMouseDelta;
    private Vector2 smoothedMouseDelta;
    private Quaternion weaponOriginalRotation;
    #endregion

    #region Steady Aim (Breath)
    [Header("Steady Aim (Breath)")]
    public KeyCode steadyAimKey = KeyCode.LeftShift;
    public bool useBreathLimit = true;
    public float steadySensitivityMultiplier = 0.35f;
    public float steadySwayMultiplier = 0.25f;
    public float breathDuration = 4f;
    public float breathRecovery = 1.5f;
    private float breathRemaining;
    private bool isHoldingBreath => isZoomed && Input.GetKey(steadyAimKey) && (!useBreathLimit || breathRemaining > 0f);
    #endregion

    #region Fall Damage
    [Header("Fall Damage")]
    public bool enableFallDamage = true;
    public float safeFallSpeed = -10f;
    public float lethalFallSpeed = -20f;
    public float maxFallDamage = 100f;
    public Action<float> onFallDamage;
    private float minYVelDuringFall = 0f;
    private bool wasGroundedLastFrame = true;
    #endregion

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation; // Fiziksel dönüşü engelle
        rb.linearDamping = 0f; // Yavaşlamayı kaldır
        rb.angularDamping = 0.05f; // Dönüş sürtünmesi

        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();

        // 🔹 Weapon original rotation'ını kaydet
        if (weapon) weaponOriginalRotation = weapon.localRotation;

        if (crosshair && crosshairImage)
        {
            crosshairImage.enabled = true;
            crosshairImage.color = crosshairColor;
        }

        playerCamera.fieldOfView = fov;
        originalScale = transform.localScale;
        if (joint) jointOriginalPos = joint.localPosition;

        if (!unlimitedSprint)
        {
            sprintRemaining = sprintDuration;
            sprintCooldownReset = sprintCooldown;
        }

        breathRemaining = breathDuration;
        currentSensitivity = mouseSensitivity;

        if (scopeOverlay) scopeOverlay.alpha = 0f;

        //yaw = transform.localEulerAngles.y;
        //rb.sleepThreshold = 0f;
    }

    private void Start()
    {
        if (lockCursor) Cursor.lockState = CursorLockMode.Locked;

        if (!crosshair && crosshairImage) crosshairImage.gameObject.SetActive(false);

        sprintBarCG = (useSprintBar) ? (sprintBarBG ? sprintBarBG.GetComponentInParent<CanvasGroup>() : null) : null;
        if (useSprintBar && sprintBarBG && sprintBar)
        {
            sprintBarBG.gameObject.SetActive(true);
            sprintBar.gameObject.SetActive(true);

            float screenWidth = Screen.width;
            float screenHeight = Screen.height;

            sprintBarWidth = screenWidth * sprintBarWidthPercent;
            sprintBarHeight = screenHeight * sprintBarHeightPercent;

            sprintBarBG.rectTransform.sizeDelta = new Vector2(sprintBarWidth, sprintBarHeight);
            sprintBar.rectTransform.sizeDelta = new Vector2(sprintBarWidth - 2f, sprintBarHeight - 2f);

            if (hideBarWhenFull && sprintBarCG) sprintBarCG.alpha = 0f;
        }
        else
        {
            if (sprintBarBG) sprintBarBG.gameObject.SetActive(false);
            if (sprintBar) sprintBar.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        UpdateSensitivity();
        //HandleCamera();
        HandleZoomAndScope();
        HandleSprintUI();
        HandleJump();
        HandleCrouch();
        CheckGround();
        HandleHeadBob();
        ApplyWeaponSway(); // 🔹 Optimize edildi
        HandleBreath();
        TrackFallForDamage();

        HandleRecoil();

    }
    private void LateUpdate()
    {
        HandleCamera();
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    #region Handlers
    private void UpdateSensitivity()
    {
        float baseSens = mouseSensitivity;
        float sens = baseSens;

        if (scaleSensitivityWithFOV && isZoomed)
            sens *= zoomSensitivityMultiplier;

        if (isHoldingBreath)
            sens *= steadySensitivityMultiplier;

        currentSensitivity = sens;
    }
    private void HandleRecoil()
    {
        // Hedef tepme açısını yavaşça sıfıra çek (Silah toparlansın)
        targetRecoilRotation = Vector3.Lerp(targetRecoilRotation, Vector3.zero, returnSpeed * Time.deltaTime);

        // Mevcut tepmeyi hedefe doğru yaylandır (Snappiness burada devreye girer)
        currentRecoilRotation = Vector3.Slerp(currentRecoilRotation, targetRecoilRotation, snappiness * Time.fixedDeltaTime);

        // Bu değerleri hem kamera hem silah için kullanacağız
    }

    // Ateş etme fonksiyonu (Şimdilik sol tık ile test etmek için)
    public void RecoilFire()
    {
        // Her atışta hedef rotasyona rastgelelik ekle
        targetRecoilRotation += new Vector3(
            recoilX,
            UnityEngine.Random.Range(-recoilY, recoilY),
            UnityEngine.Random.Range(-recoilZ, recoilZ)
        );
    }
    private void HandleCamera()
    {
        if (!cameraCanMove) return;

        // 1. Mouse verisini al (Raw kullanıyoruz, takılma olmasın diye)
        float mx = Input.GetAxisRaw("Mouse X");
        float my = Input.GetAxisRaw("Mouse Y");

        float rotationAmountX = mx * currentSensitivity;
        float rotationAmountY = my * currentSensitivity;

        // Açıları hesapla
        yaw += rotationAmountX;
        pitch -= rotationAmountY;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

        // --- KRİTİK DÜZELTME ---

        // 1. SAĞA/SOLA DÖNÜŞ (YAW) -> GÖVDEYE UYGULA
        // Karakterin tamamı döner, böylece W tuşu hep baktığın yere gider.
        transform.localEulerAngles = new Vector3(0f, yaw, 0f);

        // 2. YUKARI/AŞAĞI BAKIŞ (PITCH) -> CAMERA ROOT'A UYGULA
        // Sadece boyun/kafa oynar.
        if (cameraRoot != null)
        {
            cameraRoot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }
    }

    private void HandleZoomAndScope()
    {
        if (!enableZoom) return;

        if (Input.GetKeyDown(zoomKey) && !holdToZoom && !isSprinting) isZoomed = !isZoomed;

        if (holdToZoom && !isSprinting)
        {
            if (Input.GetKeyDown(zoomKey)) isZoomed = true;
            else if (Input.GetKeyUp(zoomKey)) isZoomed = false;
        }

        float targetFov = (isZoomed) ? zoomFOV : fov;
        if (!isSprinting) playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, zoomStepTime * Time.deltaTime);

        if (scopeOverlay)
        {
            float targetAlpha = isZoomed ? 1f : 0f;
            scopeOverlay.alpha = Mathf.MoveTowards(scopeOverlay.alpha, targetAlpha, scopeFadeSpeed * Time.deltaTime);
            scopeOverlay.blocksRaycasts = isZoomed;
            scopeOverlay.interactable = isZoomed;
        }
    }

    private void HandleSprintUI()
    {
        if (!enableSprint || unlimitedSprint || !useSprintBar || !sprintBar) return;

        float sprintRemainingPercent = sprintRemaining / sprintDuration;
        sprintBar.transform.localScale = new Vector3(sprintRemainingPercent, 1f, 1f);
    }

    private void HandleJump()
    {
        if (!enableJump) return;
        if (Input.GetKeyDown(jumpKey) && isGrounded) Jump();
    }

    private void HandleCrouch()
    {
        if (!enableCrouch) return;

        if (Input.GetKeyDown(crouchKey) && !holdToCrouch)
        {
            ToggleCrouch();
        }

        if (holdToCrouch)
        {
            if (Input.GetKeyDown(crouchKey))
            {
                isCrouched = false;
                ToggleCrouch();
            }
            else if (Input.GetKeyUp(crouchKey))
            {
                isCrouched = true;
                ToggleCrouch();
            }
        }
    }
    private void HandleMovement()
    {
        if (!playerCanMove) return;

        float h = Input.GetAxisRaw("Horizontal"); // ✅ GetAxisRaw kullan (smoothing yok)
        float v = Input.GetAxisRaw("Vertical");   // ✅ GetAxisRaw kullan

        // ✅ Karakterin döndüğü yönü kullan (kamera değil)
        Vector3 bodyForward = transform.forward;
        Vector3 bodyRight = transform.right;

        bodyForward.y = 0f;
        bodyRight.y = 0f;
        bodyForward.Normalize();
        bodyRight.Normalize();

        Vector3 moveDir = (bodyForward * v) + (bodyRight * h);

        isWalking = (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f) && isGrounded;

        bool wantSprint = enableSprint && Input.GetKey(sprintKey) && !isZoomed;
        bool canSprint = wantSprint && (unlimitedSprint || (sprintRemaining > 0f && !isSprintCooldown));

        float currentSpeed = canSprint ? sprintSpeed : walkSpeed;

        // ✅ Hedef hız hesapla
        Vector3 targetVelocity = moveDir * currentSpeed;

        // ✅ Mevcut hız farkını hesapla
        Vector3 velocity = rb.linearVelocity;
        Vector3 velocityChange = (targetVelocity - velocity);

        // ✅ ARTIRILMIŞ maxVelocityChange ile clamp
        float maxChange = maxVelocityChange * 2f; // Daha agresif hızlanma
        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxChange, maxChange);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxChange, maxChange);
        velocityChange.y = 0f;

        // ✅ DEBUG - Konsola yazdır (sorunlu anı yakala)
        if (Input.GetKeyDown(KeyCode.W))
        {
            Debug.Log($"[W BASILDI] MoveDir: {moveDir}, TargetVel: {targetVelocity}, VelChange: {velocityChange}");
            Debug.Log($"[W BASILDI] Body Forward: {bodyForward}, Camera Forward: {playerCamera.transform.forward}");
        }

        // Sprint mantığı (aynı kalıyor)
        if (canSprint)
        {
            if (Mathf.Abs(velocityChange.x) > 0.001f || Mathf.Abs(velocityChange.z) > 0.001f)
            {
                isSprinting = true;
                if (isCrouched) ToggleCrouch();
                if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                    sprintBarCG.alpha = Mathf.Min(1f, sprintBarCG.alpha + 5f * Time.deltaTime);
            }

            if (!unlimitedSprint)
            {
                sprintRemaining -= Time.deltaTime;
                if (sprintRemaining <= 0f)
                {
                    isSprinting = false;
                    isSprintCooldown = true;
                }
            }

            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV,
                sprintFOVStepTime * Time.deltaTime * sprintFOVSmoothing);
        }
        else
        {
            isSprinting = false;

            if (hideBarWhenFull && useSprintBar && sprintRemaining == sprintDuration && sprintBarCG)
                sprintBarCG.alpha = Mathf.Max(0f, sprintBarCG.alpha - 3f * Time.deltaTime);

            if (enableSprint && !unlimitedSprint)
            {
                sprintRemaining = Mathf.Clamp(sprintRemaining + Time.deltaTime, 0f, sprintDuration);

                if (isSprintCooldown)
                {
                    sprintCooldown -= Time.deltaTime;
                    if (sprintCooldown <= 0f)
                    {
                        isSprintCooldown = false;
                        sprintCooldown = sprintCooldownReset;
                    }
                }
                else
                {
                    sprintCooldown = sprintCooldownReset;
                }
            }
        }

        // ✅ Kuvvet uygula
        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    /*

    private void HandleMovement()
    {
        if (!playerCanMove) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // --- ESKİ YÖNTEMLERİ UNUT (TransformDirection, transform.forward vs.) ---

        // YENİ YÖNTEM: Hareketi direkt "Kameranın Baktığı Yöne" göre hesapla.
        // Böylece Mavi ok nereye bakarsa baksın, W tuşu hep ekranın ortasına götürür.

        /*ESKİ HALİ
         * 
        Transform camTransform = playerCamera.transform;

        // Kameranın önünü ve sağını al
        Vector3 camForward = camTransform.forward;
        Vector3 camRight = camTransform.right;

        // Yükseklik (Y) etkisini sıfırla (Yoksa havaya/yere yürümeye çalışır)
        camForward.y = 0f;
        camRight.y = 0f;

        // Vektörleri normalize et (Uzunluklarını 1 yap)
        camForward.Normalize();
        camRight.Normalize();

        // Yönü hesapla
        Vector3 moveDir = (camForward * v) + (camRight * h);

        */
/*

    Vector3 bodyForward = transform.forward; // Karakterin gövdesinin baktığı yön
    Vector3 bodyRight = transform.right;

    bodyForward.y = 0f;
    bodyRight.y = 0f;
    bodyForward.Normalize();
    bodyRight.Normalize();

    Vector3 moveDir = (bodyForward * v) + (bodyRight * h);

    // Yürüyor mu kontrolü (Animasyon vs için lazım olabilir)
    isWalking = (Mathf.Abs(h) > 0.001f || Mathf.Abs(v) > 0.001f) && isGrounded;

    bool wantSprint = enableSprint && Input.GetKey(sprintKey) && !isZoomed;
    bool canSprint = wantSprint && (unlimitedSprint || (sprintRemaining > 0f && !isSprintCooldown));

    // Hangi hızı kullanacağız?
    float currentSpeed = canSprint ? sprintSpeed : walkSpeed;

    // Hedef Hız Vektörü (Yön * Hız)
    Vector3 targetVelocity = moveDir * currentSpeed;

    // --- FİZİK HESAPLAMALARI (Aynı mantık, sadece targetVelocity kaynağı değişti) ---
    Vector3 velocity = rb.linearVelocity;
    Vector3 velocityChange = (targetVelocity - velocity);
    velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
    velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
    velocityChange.y = 0f;

    // Sprint Mantığı (UI ve Değişkenler)
    if (canSprint)
    {
        if (Mathf.Abs(velocityChange.x) > 0.001f || Mathf.Abs(velocityChange.z) > 0.001f)
        {
            isSprinting = true;
            if (isCrouched) ToggleCrouch();
            if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                sprintBarCG.alpha = Mathf.Min(1f, sprintBarCG.alpha + 5f * Time.deltaTime);
        }

        // Sprint Süresi Azaltma
        if (!unlimitedSprint)
        {
            sprintRemaining -= Time.deltaTime;
            if (sprintRemaining <= 0f)
            {
                isSprinting = false;
                isSprintCooldown = true;
            }
        }

        // FOV Efekti
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime * sprintFOVSmoothing);
    }
    else
    {
        isSprinting = false;

        // Sprint Bar Gizleme
        if (hideBarWhenFull && useSprintBar && sprintRemaining == sprintDuration && sprintBarCG)
            sprintBarCG.alpha = Mathf.Max(0f, sprintBarCG.alpha - 3f * Time.deltaTime);

        // Sprint Yenilenmesi
        if (enableSprint && !unlimitedSprint)
        {
            sprintRemaining = Mathf.Clamp(sprintRemaining + Time.deltaTime, 0f, sprintDuration);
            if (isSprintCooldown)
            {
                sprintCooldown -= Time.deltaTime;
                if (sprintCooldown <= 0f)
                {
                    isSprintCooldown = false;
                    sprintCooldown = sprintCooldownReset;
                }
            }
            else
            {
                sprintCooldown = sprintCooldownReset;
            }
        }
    }

    // Son vuruş: Gücü uygula
    rb.AddForce(velocityChange, ForceMode.VelocityChange);
}

*/
/*
private void HandleMovement()
{
    if (!playerCanMove) return;

    Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));
    isWalking = (Mathf.Abs(input.x) > 0.001f || Mathf.Abs(input.z) > 0.001f) && isGrounded;

    bool wantSprint = enableSprint && Input.GetKey(sprintKey) && !isZoomed;
    bool canSprint = wantSprint && (unlimitedSprint || (sprintRemaining > 0f && !isSprintCooldown));

    if (canSprint)
    {
        Vector3 targetVelocity = transform.TransformDirection(input) * sprintSpeed;
        Vector3 velocity = rb.linearVelocity;
        Vector3 velocityChange = (targetVelocity - velocity);
        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
        velocityChange.y = 0f;

        if (Mathf.Abs(velocityChange.x) > 0.001f || Mathf.Abs(velocityChange.z) > 0.001f)
        {
            isSprinting = true;

            if (isCrouched) ToggleCrouch();

            if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                sprintBarCG.alpha = Mathf.Min(1f, sprintBarCG.alpha + 5f * Time.deltaTime);
        }

        rb.AddForce(velocityChange, ForceMode.VelocityChange);

        if (!unlimitedSprint)
        {
            sprintRemaining -= Time.deltaTime;
            if (sprintRemaining <= 0f)
            {
                isSprinting = false;
                isSprintCooldown = true;
            }
        }

        // ✅ FOV geçişini daha smooth yap
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime * sprintFOVSmoothing);
    }
    else
    {
        isSprinting = false;

        if (hideBarWhenFull && useSprintBar && sprintRemaining == sprintDuration && sprintBarCG)
            sprintBarCG.alpha = Mathf.Max(0f, sprintBarCG.alpha - 3f * Time.deltaTime);

        Vector3 targetVelocity = transform.TransformDirection(input) * walkSpeed;

        Vector3 velocity = rb.linearVelocity;
        Vector3 velocityChange = (targetVelocity - velocity);
        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
        velocityChange.y = 0f;

        rb.AddForce(velocityChange, ForceMode.VelocityChange);

        if (enableSprint && !unlimitedSprint)
        {
            sprintRemaining = Mathf.Clamp(sprintRemaining + Time.deltaTime, 0f, sprintDuration);

            if (isSprintCooldown)
            {
                sprintCooldown -= Time.deltaTime;
                if (sprintCooldown <= 0f)
                {
                    isSprintCooldown = false;
                    sprintCooldown = sprintCooldownReset;
                }
            }
            else
            {
                sprintCooldown = sprintCooldownReset;
            }
        }
    }
}
*/
/*
private void HandleHeadBob()
{
    if (!enableHeadBob || !joint) return;

    float bobScale = 1f;
    if (isZoomed) bobScale *= 0.75f;
    if (isHoldingBreath) bobScale *= 0.35f;

    if (isWalking)
    {
        float speed = bobSpeed * bobScale;

        // ✅ Sprint'te head bob'u AZALT, artırma!
        if (isSprinting)
        {
            speed *= 0.7f; // Sprint'te bob'u %70'e düşür
            bobScale *= sprintBobReduction; // Inspector'dan ayarlanabilir
        }
        else if (isCrouched)
        {
            speed *= speedReduction;
        }

        bobTimer += Time.deltaTime * speed;

        // ✅ Daha smooth bob için sine wave'i yumuşat
        float smoothBobX = Mathf.Sin(bobTimer) * bobAmount.x * bobScale;
        float smoothBobY = Mathf.Abs(Mathf.Sin(bobTimer * 2f)) * bobAmount.y * bobScale; // Y için daha smooth
        float smoothBobZ = Mathf.Sin(bobTimer * 0.5f) * bobAmount.z * bobScale; // Z için yavaş hareket

        joint.localPosition = new Vector3(
            jointOriginalPos.x + smoothBobX,
            jointOriginalPos.y + smoothBobY,
            jointOriginalPos.z + smoothBobZ
        );
    }
    else
    {
        bobTimer = 0f;
        // ✅ Daha hızlı durma geçişi
        float returnSpeed = bobSpeed * 2f;
        joint.localPosition = new Vector3(
            Mathf.Lerp(joint.localPosition.x, jointOriginalPos.x, Time.deltaTime * returnSpeed),
            Mathf.Lerp(joint.localPosition.y, jointOriginalPos.y, Time.deltaTime * returnSpeed),
            Mathf.Lerp(joint.localPosition.z, jointOriginalPos.z, Time.deltaTime * returnSpeed)
        );
    }
}

// 🔹 OPTIMIZE EDİLEN WEAPON SWAY FUNCTION
private void ApplyWeaponSway()
{
    // Weapon yoksa hiçbir şey yapma
    if (!weapon) return;

    // 🔹 Sway multiplier hesapla (durum bazlı)
    float swayMultiplier = 1f;

    if (isZoomed)
        swayMultiplier *= zoomSwayReduction;

    if (isHoldingBreath)
        swayMultiplier *= breathSwayReduction;

    if (isSprinting)
        swayMultiplier *= sprintSwayMultiplier;

    // 🔹 Mouse delta ile target rotation hesapla
    float targetX = Mathf.Clamp(-smoothedMouseDelta.y * swayAmount * swayMultiplier, -maxSwayAngle, maxSwayAngle);
    float targetY = Mathf.Clamp(smoothedMouseDelta.x * swayAmount * swayMultiplier, -maxSwayAngle, maxSwayAngle);

    Quaternion targetRotation = weaponOriginalRotation * Quaternion.Euler(targetX, targetY, 0f);

    // 🔹 Smooth geçiş (optimize edilmiş smoothing speed)
    float smoothSpeed = swaySmooth;
    if (isZoomed || isHoldingBreath) smoothSpeed += 3f; // Zoom'da daha hızlı smooth

    Quaternion recoilRot = Quaternion.Euler(currentRecoilRotation.x, currentRecoilRotation.y, currentRecoilRotation.z);

    // targetRotation ile recoilRot'u çarpıyoruz (Rotasyonları birleştirme)
    Quaternion finalRotation = targetRotation * recoilRot; // targetRotation senin kodundaki değişken

    // weapon.localRotation = ... satırını güncelle:
    weapon.localRotation = Quaternion.Slerp(weapon.localRotation, finalRotation, Time.deltaTime * smoothSpeed);

    //weapon.localRotation = Quaternion.Slerp(weapon.localRotation, targetRotation, Time.deltaTime * smoothSpeed);

    // 🔹 Weapon Holder varsa onu da hafif hareket ettir
    if (weaponHolder)
    {
        float holderSway = 0.3f * swayMultiplier;
        Vector3 targetPos = new Vector3(
            smoothedMouseDelta.x * holderSway * 0.01f,
            -Mathf.Abs(smoothedMouseDelta.y) * holderSway * 0.005f,
            0f
        );

        weaponHolder.localPosition = Vector3.Lerp(weaponHolder.localPosition, targetPos, Time.deltaTime * swaySmooth);
    }
}

private void HandleBreath()
{
    if (!useBreathLimit) return;

    if (isHoldingBreath)
    {
        breathRemaining -= Time.deltaTime;
        breathRemaining = Mathf.Max(0f, breathRemaining);
    }
    else
    {
        breathRemaining += Time.deltaTime * (1f / Mathf.Max(0.01f, breathRecovery)) * breathDuration;
        breathRemaining = Mathf.Min(breathRemaining, breathDuration);
    }
}

private void TrackFallForDamage()
{
    if (!enableFallDamage) return;

    if (!isGrounded)
    {
        minYVelDuringFall = Mathf.Min(minYVelDuringFall, rb.linearVelocity.y);
    }

    if (isGrounded && !wasGroundedLastFrame)
    {
        if (minYVelDuringFall < safeFallSpeed)
        {
            float t = Mathf.InverseLerp(safeFallSpeed, lethalFallSpeed, minYVelDuringFall);
            float dmg = Mathf.Lerp(0f, maxFallDamage, t);
            onFallDamage?.Invoke(dmg);
        }
        minYVelDuringFall = 0f;
    }

    wasGroundedLastFrame = isGrounded;
}
#endregion

#region Utility
private void CheckGround()
{
    Vector3 origin = transform.position;
    float radius = groundCheckRadius;
    float dist = groundCheckDistance;

    // ✅ Capsule collider varsa onun center'ını kullan
    CapsuleCollider capsule = GetComponent<CapsuleCollider>();
    if (capsule != null)
    {
        origin = transform.position + Vector3.up * (capsule.center.y - capsule.height * 0.5f + 0.1f);
    }

    bool wasGrounded = isGrounded;

    // ✅ Hem SphereCast hem de Raycast kullan (daha güvenilir)
    bool sphereHit = Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit sphereHitInfo, dist, groundLayer);
    bool rayHit = Physics.Raycast(origin, Vector3.down, out RaycastHit rayHitInfo, dist + radius, groundLayer);

    isGrounded = sphereHit || rayHit;

    // ✅ Debug görselleştirme
    if (showGroundCheckDebug)
    {
        Color debugColor = isGrounded ? Color.green : Color.red;
        Debug.DrawRay(origin, Vector3.down * (dist + radius), debugColor, 0.1f);

        // Console'a bilgi yazdır (sadece durum değişirse)
        if (wasGrounded != isGrounded)
        {
            Debug.Log($"[GroundCheck] Grounded: {isGrounded}, Y Velocity: {rb.linearVelocity.y:F2}");
        }
    }
}

private void Jump()
{
    if (!isGrounded) return;

    Vector3 vel = rb.linearVelocity;
    vel.y = 0f;
    rb.linearVelocity = vel;

    // Applying jump force 
    rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);

    Debug.Log($"[Jump] Y Velocity sonrası: {rb.linearVelocity.y}");

    // Arbitrarily disabling the Ground check (to prevent multijump)
    isGrounded = false;

    if (isCrouched && !holdToCrouch) ToggleCrouch();
}

private void ToggleCrouch()
{
    if (isCrouched)
    {
        transform.localScale = new Vector3(originalScale.x, originalScale.y, originalScale.z);
        walkSpeed /= Mathf.Max(0.0001f, speedReduction);
        isCrouched = false;
    }
    else
    {
        transform.localScale = new Vector3(originalScale.x, crouchHeight, originalScale.z);
        walkSpeed *= speedReduction;
        isCrouched = true;
    }
}
#endregion
}
*/

using UnityEngine;
using UnityEngine.UI;
using System;

[RequireComponent(typeof(Rigidbody))]
public class FixedControllerPro : MonoBehaviour
{
    private Rigidbody rb;

    #region Recoil System
    [Header("Recoil System")]
    public float recoilX = 0.2f;
    public float recoilY = 0.05f;
    public float recoilZ = 0.1f;
    public float snappiness = 15f;
    public float returnSpeed = 5f;

    private Vector3 currentRecoilRotation;
    private Vector3 targetRecoilRotation;
    #endregion

    #region Camera
    [Header("Camera")]
    public Camera playerCamera;
    public Transform cameraRoot; // Mutlaka atanmalı!
    [Range(10f, 179f)] public float fov = 60f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    [Range(.1f, 10f)] public float mouseSensitivity = 2f;
    [Range(40f, 90f)] public float maxLookAngle = 50f;
    [Header("Camera Smoothing")]
    public float mouseSmoothness = 20f;

    [Header("Cursor & Crosshair")]
    public bool lockCursor = true;
    public bool crosshair = true;
    public Image crosshairImage;
    public Color crosshairColor = Color.white;

    private float yaw;
    private float pitch;
    private Vector2 currentMouseDelta; // Smooth mouse için

    [Header("Zoom")]
    public bool enableZoom = true;
    public bool holdToZoom = false;
    public KeyCode zoomKey = KeyCode.Mouse1;
    [Range(.1f, 179f)] public float zoomFOV = 30f;
    [Range(.1f, 20f)] public float zoomStepTime = 5f;
    private bool isZoomed = false;

    [Header("Scope Overlay (UI)")]
    public CanvasGroup scopeOverlay;
    public float scopeFadeSpeed = 10f;

    [Header("Sensitivity Scaling")]
    public bool scaleSensitivityWithFOV = true;
    [Range(.05f, 1f)] public float zoomSensitivityMultiplier = 0.5f;
    private float currentSensitivity;
    #endregion

    #region Movement
    [Header("Movement")]
    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    public float maxVelocityChange = 10f;

    private bool isWalking = false;

    [Header("Sprint")]
    public bool enableSprint = true;
    public bool unlimitedSprint = false;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public float sprintSpeed = 7f;
    public float sprintDuration = 5f;
    public float sprintCooldown = .5f;
    public float sprintFOV = 80f;
    public float sprintFOVStepTime = 10f;

    [Header("Sprint Bar (UI)")]
    public bool useSprintBar = true;
    public bool hideBarWhenFull = true;
    public Image sprintBarBG;
    public Image sprintBar;
    [Range(.1f, .5f)] public float sprintBarWidthPercent = .3f;
    [Range(.001f, .025f)] public float sprintBarHeightPercent = .015f;

    private CanvasGroup sprintBarCG;
    private bool isSprinting = false;
    private float sprintRemaining;
    private bool isSprintCooldown = false;
    private float sprintCooldownReset;

    [Header("Jump")]
    public bool enableJump = true;
    public KeyCode jumpKey = KeyCode.Space;
    public float jumpPower = 5f;
    private bool isGrounded = false;

    [Header("Crouch")]
    public bool enableCrouch = true;
    public bool holdToCrouch = true;
    public KeyCode crouchKey = KeyCode.LeftControl;
    [Range(.1f, 1f)] public float crouchHeight = .75f;
    [Range(.1f, 1f)] public float speedReduction = .5f;
    private bool isCrouched = false;
    private Vector3 originalScale;

    [Header("Ground Check - FIXED")]
    public LayerMask groundLayer = ~0;
    [Range(0.1f, 2f)] public float groundCheckDistance = 1.1f;
    [Range(0.1f, 1f)] public float groundCheckRadius = 0.4f;
    public bool showGroundCheckDebug = true;
    #endregion

    #region Head Bob (Sadece Kamera İçin)
    [Header("Head Bob")]
    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);
    [Range(0.1f, 1f)] public float sprintBobReduction = 0.6f;
    [Range(0.1f, 1f)] public float sprintFOVSmoothing = 0.5f;

    private Vector3 jointOriginalPos;
    private float bobTimer = 0f;
    #endregion

    #region Weapon Sway
    [Header("Weapon Sway")]
    public Transform weaponHolder;
    public Transform weapon;
    public float swayAmount = 1.25f;
    public float swaySmooth = 10f;
    public float maxSwayAngle = 7f;
    public float zoomSwayReduction = 0.6f;
    public float breathSwayReduction = 0.25f;
    public float sprintSwayMultiplier = 1.5f;

    private Vector2 smoothedMouseDelta;
    private Quaternion weaponOriginalRotation;
    #endregion

    /*
    #region Steady Aim (Breath)
    [Header("Steady Aim")]
    public KeyCode steadyAimKey = KeyCode.LeftShift;
    public bool useBreathLimit = true;
    public float steadySensitivityMultiplier = 0.35f;
    public float steadySwayMultiplier = 0.25f;
    public float breathDuration = 4f;
    public float breathRecovery = 1.5f;
    private float breathRemaining;
    private bool isHoldingBreath => isZoomed && Input.GetKey(steadyAimKey) && (!useBreathLimit || breathRemaining > 0f);
    #endregion
    */

    #region Steady Aim (Breath)
    [Header("Steady Aim")]
    public KeyCode steadyAimKey; 
    public bool useBreathLimit = true;
    public float steadySensitivityMultiplier = 0.35f;
    public float steadySwayMultiplier = 0.25f; // Sallantıyı ne kadar azaltsın?
    public float breathDuration = 5f; // Kaç saniye tutabilirsin?
    public float breathRecovery = 1f; // Ne kadar sürede dolsun?

    [Header("Breath UI")]
    public Image breathBar;       // ✅ Unity'den atayacağın bar resmi
    public CanvasGroup breathBarCG; // ✅ Görünürlüğü açıp kapatmak için

    private float breathRemaining;
    private bool outOfBreath = false; // nefes tamamen tükendi mi

    // Nefes tutuyor mu? (Zoom açık + F basılı + Nefes var)
    //private bool isHoldingBreath => isZoomed && Input.GetKey(steadyAimKey) && (!useBreathLimit || breathRemaining > 0f);
    // ✅ Nefes gerçekten tutuluyorsa true döner
    //private bool isHoldingBreath => isZoomed && Input.GetKey(steadyAimKey) && breathRemaining > 0.01f;

    private bool isHoldingBreath = false;
    #endregion
    #region Fall Damage
    [Header("Fall Damage")]
    public bool enableFallDamage = true;
    public float safeFallSpeed = -10f;
    public float lethalFallSpeed = -20f;
    public float maxFallDamage = 100f;
    public Action<float> onFallDamage;
    private float minYVelDuringFall = 0f;
    private bool wasGroundedLastFrame = true;
    #endregion

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        rb.sleepThreshold = 0f; // Asla uyuma (Gecikmeyi önler)

        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();

        if (weapon) weaponOriginalRotation = weapon.localRotation;

        if (crosshair && crosshairImage)
        {
            crosshairImage.enabled = true;
            crosshairImage.color = crosshairColor;
        }

        playerCamera.fieldOfView = fov;
        originalScale = transform.localScale;
        if (joint) jointOriginalPos = joint.localPosition;

        if (!unlimitedSprint)
        {
            sprintRemaining = sprintDuration;
            sprintCooldownReset = sprintCooldown;
        }

        breathRemaining = breathDuration;
        currentSensitivity = mouseSensitivity;

        if (scopeOverlay) scopeOverlay.alpha = 0f;

        yaw = transform.localEulerAngles.y; // Başlangıç yönünü kaydet
    }

    private void Start()
    {
        if (lockCursor) Cursor.lockState = CursorLockMode.Locked;

        if (!crosshair && crosshairImage) crosshairImage.gameObject.SetActive(false);

        sprintBarCG = (useSprintBar) ? (sprintBarBG ? sprintBarBG.GetComponentInParent<CanvasGroup>() : null) : null;

        // Sprint bar boyutlandırma kodları (Eğer UI Canvas Scaler kullanıyorsan burayı silebilirsin)
        if (useSprintBar && sprintBarBG && sprintBar)
        {
            sprintBarBG.gameObject.SetActive(true);
            sprintBar.gameObject.SetActive(true);
            // ... (Eski boyut kodların varsa burada kalabilir) ...
            if (hideBarWhenFull && sprintBarCG) sprintBarCG.alpha = 0f;
        }
        else
        {
            if (sprintBarBG) sprintBarBG.gameObject.SetActive(false);
            if (sprintBar) sprintBar.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return; // Oyun duraklatıldıysa çalışma

        UpdateSensitivity();
        HandleZoomAndScope();
        HandleSprintUI();
        HandleJump();
        HandleCrouch();
        CheckGround();
        HandleHeadBob();
        ApplyWeaponSway(); // Sway + Weapon Bob burada
        HandleBreath();
        TrackFallForDamage();
        HandleRecoil();
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        HandleCamera();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;
        HandleMovement();
    }

    #region Handlers
    private void UpdateSensitivity()
    {
        float baseSens = mouseSensitivity;
        float sens = baseSens;

        if (scaleSensitivityWithFOV && isZoomed)
            sens *= zoomSensitivityMultiplier;

        if (isHoldingBreath)
            sens *= steadySensitivityMultiplier;

        currentSensitivity = sens;
    }

    private void HandleRecoil()
    {
        targetRecoilRotation = Vector3.Lerp(targetRecoilRotation, Vector3.zero, returnSpeed * Time.deltaTime);
        currentRecoilRotation = Vector3.Slerp(currentRecoilRotation, targetRecoilRotation, snappiness * Time.fixedDeltaTime);
    }

    public void RecoilFire()
    {
        targetRecoilRotation += new Vector3(
            recoilX,
            UnityEngine.Random.Range(-recoilY, recoilY),
            UnityEngine.Random.Range(-recoilZ, recoilZ)
        );
    }

    private void HandleCamera()
    {
        if (!cameraCanMove) return;

        float targetMx = Input.GetAxisRaw("Mouse X");
        float targetMy = Input.GetAxisRaw("Mouse Y");

        // Smooth Mouse
        currentMouseDelta = Vector2.Lerp(currentMouseDelta, new Vector2(targetMx, targetMy), Time.deltaTime * mouseSmoothness);

        float rotationAmountX = currentMouseDelta.x * currentSensitivity;
        float rotationAmountY = currentMouseDelta.y * currentSensitivity;

        yaw += rotationAmountX;
        pitch -= rotationAmountY;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

        // Gövde döner
        transform.localEulerAngles = new Vector3(0f, yaw, 0f);

        // Kafa (Kamera) döner
        if (cameraRoot != null)
        {
            cameraRoot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }
    }

    private void HandleMovement()
    {
        if (!playerCanMove) return;

        // 1. Girdileri al (Raw)
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        // 2. Yönü Kameraya Göre Hesapla (Paralaks hatasını çözer)
        Transform camTransform = playerCamera.transform;
        Vector3 camForward = camTransform.forward;
        Vector3 camRight = camTransform.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = (camForward * v) + (camRight * h);
        if (moveDir.magnitude > 1f) moveDir.Normalize();

        isWalking = (moveDir.magnitude > 0.001f) && isGrounded;

        // Sprint Kontrolü
        bool wantSprint = enableSprint && Input.GetKey(sprintKey) && !isZoomed;
        bool canSprint = wantSprint && (unlimitedSprint || (sprintRemaining > 0f && !isSprintCooldown));
        float currentSpeed = canSprint ? sprintSpeed : walkSpeed;

        // 3. Hedef Hızı Hesapla
        Vector3 targetVelocity = moveDir * currentSpeed;

        // 4. Hız Değişimi (Fizik)
        Vector3 velocity = rb.linearVelocity;
        Vector3 velocityChange = (targetVelocity - velocity);

        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
        velocityChange.y = 0f; // Yerçekimine dokunma

        // 5. Durma Anında Hızlı Sönümleme (Gecikmeyi önler)
        if (h == 0 && v == 0)
        {
            // Yürüme tuşu bırakıldıysa hızı hızla sıfırla (Lerp)
            Vector3 currentVel = rb.linearVelocity;
            Vector3 dampedVel = Vector3.Lerp(new Vector3(currentVel.x, 0, currentVel.z), Vector3.zero, Time.deltaTime * 15f);
            rb.linearVelocity = new Vector3(dampedVel.x, currentVel.y, dampedVel.z);
        }
        else
        {
            rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }

        // Sprint Mantığı (UI ve Değişkenler)
        if (canSprint && moveDir.magnitude > 0.1f)
        {
            isSprinting = true;
            if (isCrouched) ToggleCrouch();
            if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                sprintBarCG.alpha = Mathf.Min(1f, sprintBarCG.alpha + 5f * Time.deltaTime);

            if (!unlimitedSprint)
            {
                sprintRemaining -= Time.deltaTime;
                if (sprintRemaining <= 0f) { isSprinting = false; isSprintCooldown = true; }
            }
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime * sprintFOVSmoothing);
        }
        else
        {
            isSprinting = false;
            if (hideBarWhenFull && useSprintBar && sprintRemaining == sprintDuration && sprintBarCG)
                sprintBarCG.alpha = Mathf.Max(0f, sprintBarCG.alpha - 3f * Time.deltaTime);

            if (enableSprint && !unlimitedSprint)
            {
                sprintRemaining = Mathf.Clamp(sprintRemaining + Time.deltaTime, 0f, sprintDuration);
                if (isSprintCooldown)
                {
                    sprintCooldown -= Time.deltaTime;
                    if (sprintCooldown <= 0f) { isSprintCooldown = false; sprintCooldown = sprintCooldownReset; }
                }
                else sprintCooldown = sprintCooldownReset;
            }
        }
    }

    private void HandleZoomAndScope()
    {
        if (!enableZoom) return;

        if (Input.GetKeyDown(zoomKey) && !holdToZoom && !isSprinting) isZoomed = !isZoomed;

        if (holdToZoom && !isSprinting)
        {
            if (Input.GetKeyDown(zoomKey)) isZoomed = true;
            else if (Input.GetKeyUp(zoomKey)) isZoomed = false;
        }

        float targetFov = (isZoomed) ? zoomFOV : fov;
        if (!isSprinting) playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, zoomStepTime * Time.deltaTime);

        if (scopeOverlay)
        {
            float targetAlpha = isZoomed ? 1f : 0f;
            scopeOverlay.alpha = Mathf.MoveTowards(scopeOverlay.alpha, targetAlpha, scopeFadeSpeed * Time.deltaTime);
            scopeOverlay.blocksRaycasts = isZoomed;
            scopeOverlay.interactable = isZoomed;
        }
    }

    private void HandleSprintUI()
    {
        if (!enableSprint || unlimitedSprint || !useSprintBar || !sprintBar) return;
        float sprintRemainingPercent = sprintRemaining / sprintDuration;
        sprintBar.transform.localScale = new Vector3(sprintRemainingPercent, 1f, 1f);
    }

    private void HandleJump()
    {
        if (!enableJump) return;
        if (Input.GetKeyDown(jumpKey) && isGrounded) Jump();
    }

    private void HandleCrouch()
    {
        if (!enableCrouch) return;
        if (Input.GetKeyDown(crouchKey) && !holdToCrouch) ToggleCrouch();

        if (holdToCrouch)
        {
            if (Input.GetKeyDown(crouchKey)) { isCrouched = false; ToggleCrouch(); }
            else if (Input.GetKeyUp(crouchKey)) { isCrouched = true; ToggleCrouch(); }
        }
    }

    private void HandleHeadBob()
    {
        if (!enableHeadBob || !joint) return;
        float bobScale = 1f;
        if (isZoomed) bobScale *= 0.75f;
        if (isHoldingBreath) bobScale *= 0.35f;

        if (isWalking)
        {
            float speed = bobSpeed * bobScale;
            if (isSprinting) { speed *= 0.7f; bobScale *= sprintBobReduction; }
            else if (isCrouched) { speed *= speedReduction; }

            bobTimer += Time.deltaTime * speed;
            float smoothBobX = Mathf.Sin(bobTimer) * bobAmount.x * bobScale;
            float smoothBobY = Mathf.Abs(Mathf.Sin(bobTimer * 2f)) * bobAmount.y * bobScale;
            float smoothBobZ = Mathf.Sin(bobTimer * 0.5f) * bobAmount.z * bobScale;

            joint.localPosition = new Vector3(jointOriginalPos.x + smoothBobX, jointOriginalPos.y + smoothBobY, jointOriginalPos.z + smoothBobZ);
        }
        else
        {
            bobTimer = 0f;
            float returnSpeed = bobSpeed * 2f;
            joint.localPosition = Vector3.Lerp(joint.localPosition, jointOriginalPos, Time.deltaTime * returnSpeed);
        }
    }

    private void ApplyWeaponSway()
    {
        if (!weapon) return;

        // --- 1. SADECE MOUSE SWAY (DÖNÜŞ GECİKMESİ) ---
        // Pozisyon değiştirme kodlarını sildik, onu artık WeaponBobbing scripti yapıyor.

        float swayMultiplier = 1f;
        if (isZoomed) swayMultiplier *= zoomSwayReduction;
        if (isHoldingBreath) swayMultiplier *= breathSwayReduction;
        if (isSprinting) swayMultiplier *= sprintSwayMultiplier;

        // Smooth Mouse Delta'yı hesapla
        smoothedMouseDelta = Vector2.Lerp(smoothedMouseDelta, new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")), Time.deltaTime * swaySmooth);

        // Hedef rotasyonu hesapla
        float targetX = Mathf.Clamp(-smoothedMouseDelta.y * swayAmount * swayMultiplier, -maxSwayAngle, maxSwayAngle);
        float targetY = Mathf.Clamp(smoothedMouseDelta.x * swayAmount * swayMultiplier, -maxSwayAngle, maxSwayAngle);

        Quaternion targetRotation = weaponOriginalRotation * Quaternion.Euler(targetX, targetY, 0f);

        float smoothSpeed = swaySmooth;
        if (isZoomed || isHoldingBreath) smoothSpeed += 3f;

        // Recoil (Geri Tepme) varsa onu da ekle
        Quaternion recoilRot = Quaternion.Euler(currentRecoilRotation.x, currentRecoilRotation.y, currentRecoilRotation.z);
        Quaternion finalRotation = targetRotation * recoilRot;

        // SADECE ROTASYONU UYGULA
        weapon.localRotation = Quaternion.Slerp(weapon.localRotation, finalRotation, Time.deltaTime * smoothSpeed);

        // --- 2. WEAPON BOB KISMI SİLİNDİ ---
        // Artık WeaponHolder'ın pozisyonuna bu script dokunmuyor.
    }
    /*
    private void HandleBreath()
    {
        if (!useBreathLimit) return;

        // 1. Nefes Mantığı (Azalma / Artma)
        if (isHoldingBreath)
        {
            // Nefes tutuyorsan azalt
            breathRemaining -= Time.deltaTime;
            breathRemaining = Mathf.Max(0f, breathRemaining);
        }
        else
        {
            // Tutmuyorsan doldur (Recovery hızıyla)
            breathRemaining += Time.deltaTime * breathRecovery;
            breathRemaining = Mathf.Min(breathRemaining, breathDuration);
        }

        // 2. UI Barını Güncelle
        if (breathBar)
        {
            // 0 ile 1 arasında oranla
            float breathPercent = breathRemaining / breathDuration;
            breathBar.fillAmount = breathPercent;

            // Rengi değiştir (İsteğe bağlı): Nefes azaldıkça kırmızılaşsın
            // breathBar.color = Color.Lerp(Color.red, Color.white, breathPercent);
        }

        // 3. Barı Göster/Gizle (Fade Effect)
        if (breathBarCG)
        {
            // Eğer nefes tam doluysa (kimse nefes tutmuyorsa) barı gizle (Alpha 0)
            // Eğer nefes azalıyorsa veya doluyorsa barı göster (Alpha 1)
            float targetAlpha = (breathRemaining >= breathDuration * 0.99f) ? 0f : 1f;

            // Yumuşak geçiş
            breathBarCG.alpha = Mathf.Lerp(breathBarCG.alpha, targetAlpha, Time.deltaTime * 5f);
        }
    }   
    */
    private void HandleBreath()
    {
        if (!useBreathLimit)
        {
            isHoldingBreath = false;
            return;
        }

        bool wantsToHoldBreath = isZoomed && Input.GetKey(steadyAimKey);

        // 1. Durum Kontrolü:
        if (isHoldingBreath)
        {
            // Eğer şu an nefes tutuyorsak:
            // Tuşu bıraktıysa VEYA nefes bittiyse durdur.
            if (!wantsToHoldBreath || breathRemaining <= 0f)
            {
                isHoldingBreath = false;

                // Eğer nefes bittiği için durduysa, 'outOfBreath' kilidini aç
                if (breathRemaining <= 0f)
                {
                    outOfBreath = true;
                    breathRemaining = 0f; // Tam 0'a eşitle
                }
            }
        }
        else
        {
            // Eğer şu an nefes tutmuyorsak:
            // Tekrar başlamak için 'outOfBreath' kilidinin kalkmış olması lazım.
            // Yani nefes biraz dolana kadar (örneğin %20) tekrar tutamazsın.

            if (outOfBreath)
            {
                // Nefes %20'nin (veya 1 saniyenin) üzerine çıkarsa kilidi kaldır
                if (breathRemaining > 1f)
                {
                    outOfBreath = false;
                }
            }

            // Kilit yoksa ve tuşa basıyorsa başlat
            if (!outOfBreath && wantsToHoldBreath && breathRemaining > 0.1f)
            {
                isHoldingBreath = true;
            }
        }

        // 2. Nefes Azaltma / Doldurma İşlemi
        if (isHoldingBreath)
        {
            breathRemaining -= Time.deltaTime;
            breathRemaining = Mathf.Max(0f, breathRemaining);
        }
        else
        {
            breathRemaining += Time.deltaTime * breathRecovery;
            breathRemaining = Mathf.Min(breathRemaining, breathDuration);
        }

        // 3. UI Güncelleme (Bar ve Görünürlük)
        if (breathBar)
        {
            float breathPercent = breathRemaining / breathDuration;
            breathBar.fillAmount = breathPercent;

            // İsteğe bağlı: Nefes tükendiyse bar kırmızı olsun, dolunca beyaza dönsün
            if (outOfBreath) breathBar.color = Color.red;
            else breathBar.color = Color.white;
        }

        if (breathBarCG)
        {
            // Bar doluyken gizle, azalınca göster
            float targetAlpha = (breathRemaining >= breathDuration * 0.99f) ? 0f : 1f;
            breathBarCG.alpha = Mathf.Lerp(breathBarCG.alpha, targetAlpha, Time.deltaTime * 5f);
        }
    }
    private void TrackFallForDamage()
    {
        if (!enableFallDamage) return;
        if (!isGrounded) minYVelDuringFall = Mathf.Min(minYVelDuringFall, rb.linearVelocity.y);
        if (isGrounded && !wasGroundedLastFrame)
        {
            if (minYVelDuringFall < safeFallSpeed)
            {
                float t = Mathf.InverseLerp(safeFallSpeed, lethalFallSpeed, minYVelDuringFall);
                float dmg = Mathf.Lerp(0f, maxFallDamage, t);
                onFallDamage?.Invoke(dmg);
            }
            minYVelDuringFall = 0f;
        }
        wasGroundedLastFrame = isGrounded;
    }
    #endregion

    #region Utility
    private void CheckGround()
    {
        Vector3 origin = transform.position;
        float radius = groundCheckRadius;
        float dist = groundCheckDistance;
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null) origin = transform.position + Vector3.up * (capsule.center.y - capsule.height * 0.5f + 0.1f);

        bool wasGrounded = isGrounded;
        bool sphereHit = Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit sphereHitInfo, dist, groundLayer);
        bool rayHit = Physics.Raycast(origin, Vector3.down, out RaycastHit rayHitInfo, dist + radius, groundLayer);
        isGrounded = sphereHit || rayHit;

        if (showGroundCheckDebug)
        {
            Color debugColor = isGrounded ? Color.green : Color.red;
            Debug.DrawRay(origin, Vector3.down * (dist + radius), debugColor, 0.1f);
        }
    }

    private void Jump()
    {
        if (!isGrounded) return;
        Vector3 vel = rb.linearVelocity;
        vel.y = 0f;
        rb.linearVelocity = vel;
        rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);
        isGrounded = false;
        if (isCrouched && !holdToCrouch) ToggleCrouch();
    }

    private void ToggleCrouch()
    {
        if (isCrouched)
        {
            transform.localScale = new Vector3(originalScale.x, originalScale.y, originalScale.z);
            walkSpeed /= Mathf.Max(0.0001f, speedReduction);
            isCrouched = false;
        }
        else
        {
            transform.localScale = new Vector3(originalScale.x, crouchHeight, originalScale.z);
            walkSpeed *= speedReduction;
            isCrouched = true;
        }
    }
    #endregion
}