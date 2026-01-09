using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class FirstPersonControllerV1 : MonoBehaviour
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
    public Image crosshairImage;        // Inspector’dan ata (GetComponentInChildren kullanmıyoruz)
    public Color crosshairColor = Color.white;

    // Internal
    private float yaw;
    private float pitch;

    [Header("Zoom")]
    public bool enableZoom = true;
    public bool holdToZoom = false;
    public KeyCode zoomKey = KeyCode.Mouse1;
    [Range(.1f, 179f)] public float zoomFOV = 30f;
    [Range(.1f, 20f)] public float zoomStepTime = 5f;
    private bool isZoomed = false;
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
    public LayerMask groundLayer = ~0; // varsayılan tüm katmanlar; istersen "Ground" layer ata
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

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Zorunlu referans koruması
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
    }

    private void Start()
    {
        if (lockCursor) Cursor.lockState = CursorLockMode.Locked;

        if (!crosshair && crosshairImage) crosshairImage.gameObject.SetActive(false);

        // Sprint bar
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
        HandleCamera();
        HandleZoom();
        HandleSprintUI();
        HandleJump();
        HandleCrouch();
        CheckGround();
        HandleHeadBob();
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    #region Handlers
    private void HandleCamera()
    {
        if (!cameraCanMove) return;

        yaw = transform.localEulerAngles.y + Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch += (invertCamera ? 1 : -1) * mouseSensitivity * Input.GetAxis("Mouse Y");
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

        transform.localEulerAngles = new Vector3(0f, yaw, 0f);
        playerCamera.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
    }

    private void HandleZoom()
    {
        if (!enableZoom) return;

        // toggle zoom
        if (Input.GetKeyDown(zoomKey) && !holdToZoom && !isSprinting) isZoomed = !isZoomed;

        // hold to zoom
        if (holdToZoom && !isSprinting)
        {
            if (Input.GetKeyDown(zoomKey)) isZoomed = true;
            else if (Input.GetKeyUp(zoomKey)) isZoomed = false;
        }

        // FOV geçişi
        float target = (isZoomed) ? zoomFOV : fov;
        // sprint FOV override edilmesin
        if (!isSprinting) playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, target, zoomStepTime * Time.deltaTime);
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
                isCrouched = false; // birazdan ToggleCrouch içinde terslenecek
                ToggleCrouch();
            }
            else if (Input.GetKeyUp(crouchKey))
            {
                isCrouched = true; // tersle
                ToggleCrouch();
            }
        }
    }

    private void HandleMovement()
    {
        if (!playerCanMove) return;



        Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));

        // yürüme durumu
        isWalking = (Mathf.Abs(input.x) > 0.001f || Mathf.Abs(input.z) > 0.001f) && isGrounded;

        bool canSprint = enableSprint && Input.GetKey(sprintKey) && sprintRemaining > 0f && !isSprintCooldown;

        if (canSprint)
        {
            Vector3 targetVelocity = transform.TransformDirection(input) * sprintSpeed;
            Vector3 velocity = rb.linearVelocity; // DÜZELTME: rb.linearVelocity -> rb.velocity
            Vector3 velocityChange = (targetVelocity - velocity);
            velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
            velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
            velocityChange.y = 0f;

            if (Mathf.Abs(velocityChange.x) > 0.001f || Mathf.Abs(velocityChange.z) > 0.001f)
            {
                isSprinting = true;

                if (isCrouched) ToggleCrouch(); // sprintte çömelme kapansın

                if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                    sprintBarCG.alpha = Mathf.Min(1f, sprintBarCG.alpha + 5f * Time.deltaTime);
            }

            rb.AddForce(velocityChange, ForceMode.VelocityChange);

            // sprint drain
            if (!unlimitedSprint)
            {
                sprintRemaining -= Time.deltaTime;
                if (sprintRemaining <= 0f)
                {
                    isSprinting = false;
                    isSprintCooldown = true;
                }
            }

            // sprint FOV
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime);
            isZoomed = false; // zoom iptal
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

            // sprint regen & cooldown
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

        if (isWalking)
        {
            if (isSprinting) bobTimer += Time.deltaTime * (bobSpeed + sprintSpeed);
            else if (isCrouched) bobTimer += Time.deltaTime * (bobSpeed * speedReduction);
            else bobTimer += Time.deltaTime * bobSpeed;

            joint.localPosition = new Vector3(
                jointOriginalPos.x + Mathf.Sin(bobTimer) * bobAmount.x,
                jointOriginalPos.y + Mathf.Sin(bobTimer) * bobAmount.y,
                jointOriginalPos.z + Mathf.Sin(bobTimer) * bobAmount.z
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
    #endregion

    #region Utility
    /*private void CheckGround()
    {
        Vector3 origin = new Vector3(transform.position.x, transform.position.y - (transform.localScale.y * .5f), transform.position.z);
        Vector3 dir = Vector3.down;
        float dist = groundCheckDistance;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, dist, groundLayer, QueryTriggerInteraction.Ignore))
        {
            Debug.DrawRay(origin, dir * dist, Color.red);
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }*/
    private void CheckGround()
    {
        Collider col = GetComponent<Collider>();

        // Collider'ın merkezinden aşağıya ray atıyoruz
        Vector3 origin = col.bounds.center;
        float dist = col.bounds.extents.y + groundCheckDistance;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, dist, groundLayer, QueryTriggerInteraction.Ignore))
        {
            Debug.DrawRay(origin, Vector3.down * dist, Color.red);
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

        rb.AddForce(0f, jumpPower, 0f, ForceMode.Impulse);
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
