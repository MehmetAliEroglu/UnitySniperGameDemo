using UnityEngine;
using UnityEngine.UI;
using System;

[RequireComponent(typeof(Rigidbody))]
public class FirstPersonControllerPro : MonoBehaviour
{
    private Rigidbody rb;

    #region Camera
    [Header("Camera")]
    public Camera playerCamera;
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
    public CanvasGroup scopeOverlay;      // Zoom’da fade-in/out
    public float scopeFadeSpeed = 10f;

    [Header("Sensitivity Scaling")]
    [Tooltip("Zoom’da hassasiyeti otomatik düþür")]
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

    [Header("Ground Check")]
    public LayerMask groundLayer = ~0;
    public float groundCheckDistance = .75f;
    #endregion

    #region Head Bob
    [Header("Head Bob")]
    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);

    private Vector3 jointOriginalPos;
    private float bobTimer = 0f;
    #endregion

    #region Weapon Sway
    [Header("Weapon Sway")]
    public Transform weapon;                 // silah/elde taþýnan obje (opsiyonel)
    public float swayAmount = 1.25f;         // mouse delta çarpaný
    public float swaySmooth = 10f;           // dönüþ smoothing
    public float maxSwayAngle = 7f;          // clamp
    private Vector2 lastMouseDelta;
    #endregion

    #region Steady Aim (Breath)
    [Header("Steady Aim (Breath)")]
    public KeyCode steadyAimKey = KeyCode.LeftShift; // Zoom'dayken Shift nefes tutma
    public bool useBreathLimit = true;
    public float steadySensitivityMultiplier = 0.35f;  // hassasiyet düþür
    public float steadySwayMultiplier = 0.25f;         // sway azalt
    public float breathDuration = 4f;                  // nefes süresi
    public float breathRecovery = 1.5f;                // nefes toparlama
    private float breathRemaining;
    private bool isHoldingBreath => isZoomed && Input.GetKey(steadyAimKey) && (!useBreathLimit || breathRemaining > 0f);
    #endregion

    #region Fall Damage
    [Header("Fall Damage")]
    public bool enableFallDamage = true;
    public float safeFallSpeed = -10f;     // bu deðerden daha hýzlý düþerse
    public float lethalFallSpeed = -20f;   // bu deðerden hýzlý düþüþ max hasar
    public float maxFallDamage = 100f;
    public Action<float> onFallDamage;     // dýþarýdan abone ol (health sistemine ilet)
    private float minYVelDuringFall = 0f;
    private bool wasGroundedLastFrame = true;
    #endregion

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();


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
        HandleCamera();
        HandleZoomAndScope();
        HandleSprintUI();
        HandleJump();
        HandleCrouch();
        CheckGround();
        HandleHeadBob();
        ApplyWeaponSway();
        HandleBreath();
        TrackFallForDamage();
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

    private void HandleCamera()
    {
        if (!cameraCanMove) return;

        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");
        lastMouseDelta = new Vector2(mx, my);

        yaw = transform.localEulerAngles.y + mx * currentSensitivity;
        pitch += (invertCamera ? 1 : -1) * currentSensitivity * my;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

        transform.localEulerAngles = new Vector3(0f, yaw, 0f);
        playerCamera.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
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

        // scope overlay fade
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

        Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));
        isWalking = (Mathf.Abs(input.x) > 0.001f || Mathf.Abs(input.z) > 0.001f) && isGrounded;

        // Sprint mi? (Zoom sýrasýnda sprint kapalý)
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

            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime);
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

    private void HandleHeadBob()
    {
        if (!enableHeadBob || !joint) return;

        // Zoom + nefes tutma sýrasýnda bob’u azalt
        float bobScale = 1f;
        if (isZoomed) bobScale *= 0.75f;
        if (isHoldingBreath) bobScale *= 0.35f;

        if (isWalking)
        {
            float speed = bobSpeed * bobScale;
            if (isSprinting) speed += sprintSpeed * 0.5f;
            else if (isCrouched) speed *= speedReduction;

            bobTimer += Time.deltaTime * speed;

            joint.localPosition = new Vector3(
                jointOriginalPos.x + Mathf.Sin(bobTimer) * bobAmount.x * bobScale,
                jointOriginalPos.y + Mathf.Sin(bobTimer) * bobAmount.y * bobScale,
                jointOriginalPos.z + Mathf.Sin(bobTimer) * bobAmount.z * bobScale
            );
        }
        else
        {
            bobTimer = 0f;
            joint.localPosition = new Vector3(
                Mathf.Lerp(joint.localPosition.x, jointOriginalPos.x, Time.deltaTime * bobSpeed),
                Mathf.Lerp(joint.localPosition.y, jointOriginalPos.y, Time.deltaTime * bobSpeed),
                Mathf.Lerp(joint.localPosition.z, jointOriginalPos.z, Time.deltaTime * bobSpeed)
            );
        }
    }

    private void ApplyWeaponSway()
    {
        if (!weapon) return;

        // Mouse hareketine göre hedef açý
        float targetX = Mathf.Clamp(-lastMouseDelta.y * swayAmount, -maxSwayAngle, maxSwayAngle);
        float targetY = Mathf.Clamp(lastMouseDelta.x * swayAmount, -maxSwayAngle, maxSwayAngle);

        Quaternion targetRot = Quaternion.Euler(targetX, targetY, 0f);
        weapon.localRotation = Quaternion.Slerp(weapon.localRotation, targetRot, Time.deltaTime * swaySmooth);

        // Zoom + nefes tutma sway’i azaltýr
        if (isZoomed || isHoldingBreath)
        {
            float mul = (isHoldingBreath ? steadySwayMultiplier : 0.6f);
            weapon.localRotation = Quaternion.Slerp(weapon.localRotation, Quaternion.Euler(targetX * mul, targetY * mul, 0f), Time.deltaTime * (swaySmooth + 2f));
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
            // havadayken en düþük (en negatif) Y hýzýný takip et
            minYVelDuringFall = Mathf.Min(minYVelDuringFall, rb.linearVelocity.y);
        }

        // yere yeni bastýysa hasar uygula
        if (isGrounded && !wasGroundedLastFrame)
        {
            if (minYVelDuringFall < safeFallSpeed)
            {
                float t = Mathf.InverseLerp(safeFallSpeed, lethalFallSpeed, minYVelDuringFall);
                float dmg = Mathf.Lerp(0f, maxFallDamage, t);
                onFallDamage?.Invoke(dmg);
                // Debug.Log($"FallDamage: speed={minYVelDuringFall:F2}, damage={dmg:F1}");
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
        float radius = 0.2f;
        float dist = groundCheckDistance + radius;

        if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, dist, groundLayer))
        {
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }

    private void Jump()
    {
        if (!isGrounded) return;

        // Önce mevcut Y velocity sýfýrlanýr
        Vector3 vel = rb.linearVelocity;
        vel.y = 0f;
        rb.linearVelocity = vel;

        // Yukarýya doðru kuvvet uygula (Impulse daha iyi çalýþýr)
        rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);
        //isGrounded = false; // Bu satýrý kaldýrýn veya comment out yapýn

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
