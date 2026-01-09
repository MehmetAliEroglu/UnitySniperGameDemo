using UnityEngine;
using UnityEngine.UI;

public class SniperGunNew : MonoBehaviour
{
    [Header("---- GELİŞMİŞ HEDEFLEME ----")]
    [Tooltip("Silahın hiyerarşisi içinde, dürbünün tam arkasına koyduğun boş obje.")]
    public Transform sightPoint;

    [Tooltip("Aim alındığında silahın kameradan ne kadar uzakta duracağı.")]
    public float scopedDistance = 0.05f; // Göz ile dürbün arasındaki mesafe

    // Eski manuel vektörleri siliyoruz, yerine dinamik hesaplama geliyor
    private Vector3 calculatedScopedPosition;
    private Vector3 hipPosition; // Kalça (Normal) pozisyonu

    // ... (Diğer değişkenlerin aynen kalıyor) ...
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

    [Header("Sniper Focus")]
    public KeyCode slowMotionScopeKey;
    public float slowMotionFactor = 0.3f;

    [Header("Recoil Link")]
    public CameraRecoil cameraRecoilScript;

    [Header("Gun Settings")]
    [SerializeField] GameObject bulletHolePrefab;
    [SerializeField] float damage = 100f;
    [SerializeField] float range = 1000f;
    [SerializeField] float bulletSpeed = 200f;
    [SerializeField] float fireCooldown = 0.8f;
    [SerializeField] LayerMask hitMask = ~0;

    [Header("Scope Settings")]
    [SerializeField] float zoomFOV = 20f;
    [SerializeField] float zoomSpeed = 10f;
    [SerializeField] float scopedSensitivity = 0.3f;
    [SerializeField] bool hideGunWhenScoped = true;
    [SerializeField] Renderer[] gunRenderers;
    [SerializeField] float scopeTransitionTime = 15f; // Hız faktörü

    float normalFOV;
    float normalSensitivity;
    float nextFireTime = 0f;
    bool isScoped = false;

    void Start()
    {
        // ... (Hata kontrollerin aynı) ...
        if (!playerCamera) Debug.LogError("PlayerCamera eksik!");

        normalFOV = playerCamera.fieldOfView;
        if (fpsController != null) normalSensitivity = fpsController.mouseSensitivity;

        // BAŞLANGIÇ POZİSYONUNU "HIP" (KALÇA) OLARAK KAYDET
        // Not: Bu scripti eklediğin obje, WeaponHolder'ın altında olmalı.
        hipPosition = transform.localPosition;

        if (hideGunWhenScoped && (gunRenderers == null || gunRenderers.Length == 0))
            gunRenderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        // Ateşleme
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            Fire();
            if (fpsController != null) fpsController.RecoilFire();
            if (cameraRecoilScript != null) cameraRecoilScript.FireRecoil();
        }

        // Scope Girdisi
        isScoped = Input.GetMouseButton(1);

        // Dinamik Pozisyon Hesaplama (Scope açılacağı zaman nereye gideceğini hesapla)
        CalculateScopePosition();

        HandleScopeVisuals(); // UI, FOV vb.
        HandleGunMovement();  // Pozisyon değişimi (En önemlisi burası)
        HandleFocus();        // Slow motion
        HandleGunVisibility();
    }

    // ✅ YENİ: Otomatik Pozisyon Hesaplayıcı
    void CalculateScopePosition()
    {
        if (sightPoint == null) return;

        // Matematik: Silahın local pozisyonu ne olmalı ki, SightPoint tam (0,0,0)'a (Kamera merkezine) gelsin?
        // Cevap: SightPoint'in silaha göre local pozisyonunun tersini alırız.
        // Ayrıca Z ekseninde biraz öne iteriz ki kameranın içine girmesin.

        Vector3 offset = transform.InverseTransformPoint(sightPoint.position);
        calculatedScopedPosition = -offset + (Vector3.forward * scopedDistance);

        // Rotasyonu sıfırla ki dürbün düz dursun (veya ince ayar yap)
        // Eğer silahın yamuk duruyorsa buraya Quaternion hesaplaması da eklenir.
    }

    void HandleGunMovement()
    {
        Vector3 targetPos = isScoped ? calculatedScopedPosition : hipPosition;

        // Quaternion hedefi (Şimdilik Aim'de rotasyonu sıfırlıyoruz, hip'te normal duruyor)
        Quaternion targetRot = isScoped ? Quaternion.identity : Quaternion.Euler(Vector3.zero); // Başlangıç rotasyonunu da saklayabilirsin

        // Smooth Geçiş (Lerp)
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * scopeTransitionTime);

        // Rotasyon Aim alındığında düzelmeli
        // transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * scopeTransitionTime);
    }

    void HandleScopeVisuals()
    {
        // UI
        if (scopeOverlay) scopeOverlay.SetActive(isScoped);
        if (vignetteOverlay) vignetteOverlay.SetActive(isScoped);
        if (crosshairScript) crosshairScript.SetVisibility(!isScoped);

        // FOV
        float targetFOV = isScoped ? zoomFOV : normalFOV;
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * zoomSpeed);

        // Mouse Sensitivity
        if (fpsController)
        {
            fpsController.mouseSensitivity = isScoped ? normalSensitivity * scopedSensitivity : normalSensitivity;
        }
    }

    // ... (Fire, HandleFocus, HandleGunVisibility fonksiyonların aynen kalıyor) ...
    // Sadece Fire() fonksiyonunu aşağıya tekrar ekliyorum çünkü referans olsun:

    void HandleFocus()
    {
        // Eğer dürbün açıksa VE Shift'e basılıyorsa
        if (isScoped && Input.GetKey(slowMotionScopeKey))
        {
            // Zamanı yavaşlat
            Time.timeScale = slowMotionFactor;
            // Fizik motorunu da yavaşlat (Yoksa titreme olur)
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }
        else
        {
            // Bırakınca (veya dürbün kapanınca) normal hıza dön
            // SADECE oyun duraklatılmamışsa 1 yap (Harita çakışmasını önlemek için)
            if (Time.timeScale != 0f)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }
    }

    void HandleGunVisibility()
    {
        if (!hideGunWhenScoped || gunRenderers == null) return;

        // ✅ Smooth fade yerine instant gizleme/gösterme
        foreach (Renderer renderer in gunRenderers)
        {
            if (renderer != null)
            {
                renderer.enabled = !isScoped;
            }
        }
    }

    void Fire()
    {
        if (shootSfx) shootSfx.Play();
        if (muzzleFlash) muzzleFlash.Play();

        if (bulletPrefab != null && muzzlePoint != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
            Collider playerCol = fpsController.GetComponent<Collider>();
            Collider bulletCol = bullet.GetComponent<Collider>();
            if (playerCol && bulletCol) Physics.IgnoreCollision(playerCol, bulletCol);

            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Paralaks Düzeltmesi (Kamera ortasına git)
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
                ray.origin = playerCamera.transform.position + playerCamera.transform.forward * 0.5f;

                Vector3 targetPoint = Physics.Raycast(ray, out RaycastHit hit, range, hitMask) ? hit.point : ray.GetPoint(range);
                Vector3 direction = (targetPoint - muzzlePoint.position).normalized;

                rb.linearVelocity = direction * bulletSpeed;
                bullet.transform.forward = direction;
            }

            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript) bulletScript.Initialize(damage, range, impactVFX, bulletHolePrefab, hitMask);
        }

        if (crosshairScript) crosshairScript.FireExpand();
    }

    // Helper: SightPoint'i görmek için
    void OnDrawGizmos()
    {
        if (sightPoint)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(sightPoint.position, 0.02f);
            Gizmos.DrawLine(sightPoint.position, sightPoint.position + sightPoint.forward * 0.5f);
        }
    }
}