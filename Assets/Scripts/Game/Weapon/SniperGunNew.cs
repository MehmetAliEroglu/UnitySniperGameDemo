using UnityEngine;

/// <summary>
/// Keskin nişancı tüfeği:
/// - Sağ tık: silah göze gelir (ADS), sonra dürbün açılır (klasik sniper geçişi)
/// - Sol tık: ateş (mermi kamerası açıksa sinematik başlar)
/// - Dürbündeyken F (slowMotionScopeKey): odaklanma / zaman yavaşlar
/// FOV ve hassasiyet artık FixedControllerPro'ya bildiriliyor; iki script birbirini ezmiyor.
/// </summary>
public class SniperGunNew : MonoBehaviour
{
    [Header("---- GELİŞMİŞ HEDEFLEME ----")]
    [Tooltip("Silahın hiyerarşisi içinde, dürbünün tam arkasına koyduğun boş obje.")]
    public Transform sightPoint;
    [Tooltip("Aim alındığında dürbünün gözden ne kadar uzakta duracağı.")]
    public float scopedDistance = 0.05f;

    [Header("UI References")]
    public CrosshairController crosshairScript;

    [Header("References")]
    [SerializeField] Camera playerCamera;
    [SerializeField] FixedControllerPro fpsController;
    [SerializeField] Transform muzzlePoint;
    [SerializeField] GameObject bulletPrefab;
    [SerializeField] GameObject impactVFX;
    [SerializeField] AudioSource shootSfx;
    [SerializeField] ParticleSystem muzzleFlash;
    [SerializeField] GameObject scopeOverlay;
    [SerializeField] GameObject vignetteOverlay;

    [Header("Sniper Focus (yavaş çekim)")]
    public KeyCode slowMotionScopeKey = KeyCode.F;
    public float slowMotionFactor = 0.3f;
    [Tooltip("Odaklanmaya giriş/çıkış hızı.")]
    public float focusBlendSpeed = 5f;

    [Header("Recoil Link")]
    public CameraRecoil cameraRecoilScript;

    [Header("Bullet Camera")]
    [Tooltip("Boşsa otomatik oluşturulur. B tuşu ile mod değiştirilir.")]
    public BulletCamera bulletCamera;

    [Header("Gun Settings")]
    [SerializeField] GameObject bulletHolePrefab;
    [SerializeField] float damage = 100f;
    [SerializeField] float range = 1000f;
    [SerializeField] float bulletSpeed = 200f;
    [SerializeField] float fireCooldown = 0.8f;
    [SerializeField] LayerMask hitMask = ~0;
    [Tooltip("Ateş anında FOV'a verilen anlık darbe (derece).")]
    [SerializeField] float fireFovKick = 2.5f;
    [Tooltip("Ateş anında kamera sarsıntısı (0-1).")]
    [SerializeField] float fireShake = 0.35f;

    [Header("Scope Settings")]
    [SerializeField] float zoomFOV = 20f;
    [Tooltip("(Eski ayar, FOV hızı artık controller'da: scopeFovSpeed)")]
    [SerializeField] float zoomSpeed = 10f;
    [SerializeField] float scopedSensitivity = 0.3f;
    [SerializeField] bool hideGunWhenScoped = true;
    [SerializeField] Renderer[] gunRenderers;
    [Tooltip("Silahın kalçadan göze gelme süresi (saniye).")]
    [SerializeField] float adsTime = 0.18f;
    [Tooltip("Silah göze bu oranda yaklaşınca dürbün açılır.")]
    [Range(0.5f, 1f)] [SerializeField] float scopeInThreshold = 0.9f;

    float nextFireTime;
    float aimProgress;
    bool aimInput, isScoped;
    float focusScale = 1f;
    bool focusRequested;
    Vector3 hipPosition;
    Vector3 calculatedScopedPosition;

    const int IgnoreRaycastLayerMask = 1 << 2;
    readonly RaycastHit[] aimHits = new RaycastHit[16];

    public bool IsScoped => isScoped;

    void Start()
    {
        if (!playerCamera) Debug.LogError("[SniperGunNew] PlayerCamera eksik!", this);

        // Başlangıç pozisyonu "hip" (kalça) pozu.
        hipPosition = transform.localPosition;

        if (hideGunWhenScoped && (gunRenderers == null || gunRenderers.Length == 0))
            gunRenderers = GetComponentsInChildren<Renderer>();

        if (!bulletCamera) bulletCamera = BulletCamera.GetOrCreate();
    }

    void OnDisable()
    {
        ReleaseFocus(true);
    }

    void Update()
    {
        if (Time.timeScale == 0f || GameTime.Paused) return;

        bool cinematic = (fpsController && fpsController.isControllingBullet) || (bulletCamera && bulletCamera.IsActive);
        float dtU = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // --- Nişan ---
        aimInput = !cinematic && Input.GetMouseButton(1);
        aimProgress = Mathf.MoveTowards(aimProgress, aimInput ? 1f : 0f, dtU / Mathf.Max(0.01f, adsTime));
        isScoped = aimInput && aimProgress >= scopeInThreshold;

        CalculateScopePosition();
        HandleGunMovement();
        HandleScopeVisuals(cinematic);
        HandleFocus(dtU);

        // --- Ateş ---
        if (!cinematic && Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            Fire();
        }
    }

    // ------------------------------------------------------------------
    void CalculateScopePosition()
    {
        if (sightPoint == null || playerCamera == null)
        {
            calculatedScopedPosition = hipPosition;
            return;
        }

        // Dürbün noktası tam göz hizasına gelsin diye gereken lokal konumu hesapla.
        Transform camT = playerCamera.transform;
        Vector3 target = camT.position + camT.forward * scopedDistance;
        Vector3 offset = target - sightPoint.position;
        Transform parent = transform.parent;
        calculatedScopedPosition = transform.localPosition
            + (parent != null ? parent.InverseTransformVector(offset) : offset);
    }

    void HandleGunMovement()
    {
        // Ease-in-out: silah ağırlıklı hissettirir
        float t = aimProgress * aimProgress * (3f - 2f * aimProgress);
        transform.localPosition = Vector3.Lerp(hipPosition, calculatedScopedPosition, t);
    }

    void HandleScopeVisuals(bool cinematic)
    {
        if (scopeOverlay && scopeOverlay.activeSelf != isScoped) scopeOverlay.SetActive(isScoped);
        if (vignetteOverlay && vignetteOverlay.activeSelf != isScoped) vignetteOverlay.SetActive(isScoped);
        if (crosshairScript) crosshairScript.SetVisibility(!aimInput && !cinematic);

        if (hideGunWhenScoped && gunRenderers != null)
        {
            foreach (Renderer r in gunRenderers)
                if (r && r.enabled == isScoped) r.enabled = !isScoped;
        }

        if (fpsController)
        {
            fpsController.SetAimState(aimInput, isScoped, zoomFOV, scopedSensitivity);
        }
        else if (playerCamera)
        {
            // Controller yoksa FOV'u burada yönet
            float targetFOV = isScoped ? zoomFOV : 60f;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, 1f - Mathf.Exp(-zoomSpeed * Time.unscaledDeltaTime));
        }
    }

    void HandleFocus(float dtU)
    {
        bool wantFocus = isScoped && Input.GetKey(slowMotionScopeKey);
        float target = wantFocus ? Mathf.Clamp(slowMotionFactor, 0.05f, 1f) : 1f;
        focusScale = Mathf.MoveTowards(focusScale, target, dtU * focusBlendSpeed);

        if (focusScale < 0.999f)
        {
            GameTime.Request(this, focusScale);
            focusRequested = true;
        }
        else ReleaseFocus(false);
    }

    void ReleaseFocus(bool resetScale)
    {
        if (resetScale) focusScale = 1f;
        if (!focusRequested) return;
        GameTime.Release(this);
        focusRequested = false;
    }

    // ------------------------------------------------------------------
    void Fire()
    {
        if (shootSfx) shootSfx.Play();
        if (muzzleFlash) muzzleFlash.Play();

        if (bulletPrefab != null && muzzlePoint != null && playerCamera != null)
        {
            // Nişangâhın (ekran ortası) vurduğu noktayı bul; mermi namludan oraya gider.
            int mask = hitMask & ~IgnoreRaycastLayerMask;
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            bool didHit = RaycastIgnoringPlayer(ray, range, mask, out RaycastHit hit);
            Vector3 targetPoint = didHit ? hit.point : ray.GetPoint(range);
            Vector3 direction = (targetPoint - muzzlePoint.position).normalized;
            if (Vector3.Dot(direction, ray.direction) < 0.5f) direction = ray.direction; // hedef namlunun arkasındaysa

            GameObject go = Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(direction));
            Bullet bullet = go.GetComponent<Bullet>();
            if (!bullet) bullet = go.AddComponent<Bullet>();
            bullet.Initialize(damage, range, impactVFX, bulletHolePrefab, mask);
            bullet.Launch(direction * bulletSpeed, fpsController ? fpsController.OwnColliders : null);

            float distance = didHit ? hit.distance : range;
            if (bulletCamera && bulletCamera.ShouldTrigger(didHit, hit, distance))
                bulletCamera.Begin(bullet, fpsController, playerCamera, distance);
        }

        // Geri bildirim: tepme, sarsıntı, FOV darbesi, crosshair
        if (crosshairScript) crosshairScript.FireExpand();
        if (fpsController)
        {
            fpsController.RecoilFire();
            fpsController.AddFovKick(isScoped ? fireFovKick * 0.4f : fireFovKick);
        }
        if (cameraRecoilScript)
        {
            cameraRecoilScript.FireRecoil();
            cameraRecoilScript.AddShake(fireShake);
        }
    }

    bool RaycastIgnoringPlayer(Ray ray, float maxDistance, int mask, out RaycastHit best)
    {
        best = default;
        int count = Physics.RaycastNonAlloc(ray, aimHits, maxDistance, mask, QueryTriggerInteraction.Ignore);
        Collider[] own = fpsController ? fpsController.OwnColliders : null;
        float bestDist = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = aimHits[i];
            if (own != null && System.Array.IndexOf(own, h.collider) >= 0) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < bestDist) { bestDist = h.distance; best = h; found = true; }
        }
        return found;
    }

    void OnDrawGizmos()
    {
        if (!sightPoint) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(sightPoint.position, 0.02f);
        Gizmos.DrawLine(sightPoint.position, sightPoint.position + sightPoint.forward * 0.5f);
    }
}
