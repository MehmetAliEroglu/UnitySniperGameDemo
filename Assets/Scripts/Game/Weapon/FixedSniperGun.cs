using UnityEngine;
using UnityEngine.UI;

public class FixedSniperGun : MonoBehaviour
{
    [Header("UI References")]
    public CrosshairController crosshairScript; // YENİ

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
    [Tooltip("Focus modunda zaman ne kadar yavaşlasın? (0.1 = Çok yavaş, 1 = Normal)")]
    public KeyCode slowMotionScopeKey;
    public float slowMotionFactor = 0.3f;

    [Header("Recoil Link")]
    public CameraRecoil cameraRecoilScript;

    [Header("Effects")]
    public GameObject bulletHolePrefab; // Editörden buraya atacağız

    [Header("Gun Settings")]
    [SerializeField] float damage = 100f;
    [SerializeField] float range = 1000f;
    [SerializeField] float bulletSpeed = 200f;
    [SerializeField] float fireCooldown = 0.8f;
    [SerializeField] LayerMask hitMask = ~0;

    [Header("Scope")]
    [SerializeField] float zoomFOV = 20f;
    [SerializeField] float zoomSpeed = 10f;
    [SerializeField] float scopedSensitivity = 0.3f;

    [Header("Scope Gun Visibility")]
    [Tooltip("Scope açıldığında silahı gizle")]
    [SerializeField] bool hideGunWhenScoped = true;
    [Tooltip("Silahın renderer'ları (Model mesh'leri)")]
    [SerializeField] Renderer[] gunRenderers;
    [Tooltip("Scope geçiş süresi")]
    [SerializeField] float scopeTransitionTime = 0.3f;

    [Header("Alternative: Position Based Hiding")]
    [Tooltip("Pozisyon ile gizleme kullan (renderer yerine)")]
    [SerializeField] bool usePositionHiding = false;
    [SerializeField] Vector3 hiddenPosition = new Vector3(0, -2f, 0); // Kamera altına gönder

    [Header("Optional: Scope Movement")]
    [Tooltip("Scope açılınca silah pozisyonunu değiştir")]
    [SerializeField] bool enableScopeMovement = false;
    [SerializeField] Vector3 normalLocalPosition = Vector3.zero;
    [SerializeField] Vector3 scopedLocalPosition = Vector3.zero;
    [SerializeField] Vector3 normalLocalRotation = Vector3.zero;
    [SerializeField] Vector3 scopedLocalRotation = Vector3.zero;

    float normalFOV;
    float normalSensitivity;
    float nextFireTime = 0f;
    bool isScoped = false;
    public CameraRecoil recoilScript;

    // ✅ Başlangıç pozisyonunu kaydet
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    void Start()
    {
        // Hata kontrolleri
        if (!playerCamera) Debug.LogError("[SniperGun] PlayerCamera atanmadı!");
        if (!fpsController) Debug.LogError("[SniperGun] FPS Controller atanmadı!");

        // Kamera ve controller ayarları
        normalFOV = playerCamera.fieldOfView;
        if (fpsController != null)
            normalSensitivity = fpsController.mouseSensitivity;

        // UI elementlerini gizle
        if (scopeOverlay) scopeOverlay.SetActive(false);
        if (vignetteOverlay) vignetteOverlay.SetActive(false);

        // ✅ Başlangıç pozisyonunu kaydet
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;

        // ✅ Gun renderer'ları otomatik bul (eğer atanmamışsa)
        if (hideGunWhenScoped && (gunRenderers == null || gunRenderers.Length == 0))
        {
            gunRenderers = GetComponentsInChildren<Renderer>();
            Debug.Log($"[SniperGun] {gunRenderers.Length} renderer bulundu.");
        }

        Debug.Log($"[SniperGun] Başlangıç pozisyonu: {originalLocalPosition}");
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        // --- ATEŞ ETME ---
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            Fire();

            if (fpsController != null) fpsController.RecoilFire();
            if (cameraRecoilScript != null) cameraRecoilScript.FireRecoil();
        }

        // --- SCOPE KONTROLLERİ ---
        isScoped = Input.GetMouseButton(1);
        HandleScope();
        HandleGunVisibility();
        if (enableScopeMovement) HandleScopeTransition();

        // 🕒 2. SNIPER FOCUS (ZAMAN YAVAŞLATMA)
        HandleFocus();

        isScoped = Input.GetMouseButton(1);
        HandleScope();
        HandleGunVisibility(); // ✅ Silah görünürlüğü

        // Opsiyonel: Scope movement
        if (enableScopeMovement)
        {
            HandleScopeTransition();
        }

    }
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

    void HandlePositionBasedHiding()
    {
        // ✅ Alternatif: Pozisyon ile gizleme
        Vector3 targetPosition = isScoped ? hiddenPosition : originalLocalPosition;
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime / scopeTransitionTime);
    }

    void HandleScopeTransition()
    {
        // Eğer hareket özelliği kapalıysa veya silahın Renderler'ı kapalıysa (hideGunWhenScoped)
        // pozisyonu zorlama. Bırak Controller sallasın.
        if (!enableScopeMovement) return;

        // Hedef pozisyon ve rotasyonu belirle
        Vector3 targetPosition = isScoped ? scopedLocalPosition : normalLocalPosition;
        Vector3 targetRotation = isScoped ? scopedLocalRotation : normalLocalRotation;

        // --- DÜZELTME BURADA ---
        // Eğer dürbün kapalıysa (isScoped = false) ve zaten yerine oturduysa (mesafe çok azsa),
        // artık pozisyonu sürekli (0,0,0)'a zorlama ki 'Bobbing' çalışabilsin.
        if (!isScoped && Vector3.Distance(transform.localPosition, targetPosition) < 0.001f)
        {
            // Hiçbir şey yapma, kontrolü FixedControllerPro'ya bırak
            return;
        }

        // Dürbün açılıyorsa veya kapanma animasyonu henüz bitmediyse müdahale et
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime * 5f);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(targetRotation), Time.deltaTime * 5f);
    }

    void HandleScope()
    {
        // ✅ SADECE UI ve kamera değişiklikleri
        if (scopeOverlay) scopeOverlay.SetActive(isScoped);
        if (vignetteOverlay) vignetteOverlay.SetActive(isScoped);

        if (crosshairScript != null)
        {
            // Eğer Scope açıksa (isScoped == true), Crosshair GİZLİ olmalı (false).
            // Eğer Scope kapalıysa (isScoped == false), Crosshair GÖRÜNÜR olmalı (true).
            // Yani tam tersi (!isScoped).
            crosshairScript.SetVisibility(!isScoped);
        }

        // FOV geçişi
        float targetFOV = isScoped ? zoomFOV : normalFOV;
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * zoomSpeed);

        // Mouse sensitivity
        if (fpsController != null)
        {
            fpsController.mouseSensitivity = isScoped
                ? normalSensitivity * scopedSensitivity
                : normalSensitivity;
        }
    }
    void Fire()
    {
        // 1. Efektler
        if (shootSfx) shootSfx.Play();
        if (muzzleFlash) muzzleFlash.Play();

        // 2. Mermiyi Oluştur
        if (bulletPrefab != null && muzzlePoint != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
            Collider playerCollider = fpsController.GetComponent<Collider>();

            // 2. Merminin üzerindeki Collider'ı bul
            Collider bulletCollider = bullet.GetComponent<Collider>();

            // 3. İkisi arasındaki fiziksel çarpışmayı SONSUZA KADAR kapat
            if (playerCollider != null && bulletCollider != null)
            {
                Physics.IgnoreCollision(playerCollider, bulletCollider);
            }

            Rigidbody rb = bullet.GetComponent<Rigidbody>();

            // --- HEDEFLEME MANTIĞI (PARALAKS DÜZELTME) ---
            if (rb != null)
            {
                // A) Kameranın tam ortasından sanal bir ışın çıkar
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

                // İsteğe Bağlı: Kendi kafana çarpmasın diye ışını çok az önden başlat
                ray.origin = playerCamera.transform.position + (playerCamera.transform.forward * 0.5f);

                RaycastHit hit;
                Vector3 targetPoint;

                // B) Işın bir şeye çarptı mı?
                if (Physics.Raycast(ray, out hit, range, hitMask))
                {
                    targetPoint = hit.point; // Vurulan yer hedefimizdir
                }
                else
                {
                    // Havaya sıkıyorsak uzak bir nokta seç
                    targetPoint = ray.GetPoint(range);
                }

                // C) Namludan -> Hedefe doğru olan yönü hesapla
                Vector3 direction = (targetPoint - muzzlePoint.position).normalized;

                // D) Mermiyi bu YENİ yöne fırlat
                rb.linearVelocity = direction * bulletSpeed;

                // Merminin ucunu da hedefe döndür (Görsel düzeltme)
                bullet.transform.forward = direction;
            }

            // 3. Mermi Özelliklerini Ata (Mermi İzi vb.)
            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.Initialize(damage, range, impactVFX, bulletHolePrefab, hitMask);
            }
        }

        // 4. Sarsıntı ve UI Efektleri
        if (crosshairScript != null) crosshairScript.FireExpand();
        if (fpsController != null) fpsController.RecoilFire();
        if (cameraRecoilScript != null) cameraRecoilScript.FireRecoil();
    }
    /*
    void Fire()
    {
        if (shootSfx) shootSfx.Play();
        if (muzzleFlash) muzzleFlash.Play();

        if (bulletPrefab != null && muzzlePoint != null)
        {
            // Mermiyi oluştur
            GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);

            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // --- ESKİ YÖNTEM (SİLİNECEK) ---
                // rb.linearVelocity = muzzlePoint.forward * bulletSpeed; 
                // (Bu kod mermiyi hep sağdan gönderiyordu)

                // --- YENİ YÖNTEM (MERKEZE ODAKLA) ---

                // 1. Kameranın tam ortasından sanal bir ışın çıkar
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
                RaycastHit hit;
                Vector3 targetPoint;

                // 2. Işın bir şeye çarptı mı? (Duvar, düşman vs.)
                if (Physics.Raycast(ray, out hit, range, hitMask))
                {
                    targetPoint = hit.point; // Hedef, vurulan noktadır
                }
                else
                {
                    // Hiçbir şeye çarpmadıysa (Havaya sıkıyorsak) çok uzak bir nokta seç
                    targetPoint = ray.GetPoint(range);
                }

                // 3. Namludan -> Hedefe doğru olan yönü hesapla
                // Formül: (Hedef - Başlangıç).normalized
                Vector3 direction = (targetPoint - muzzlePoint.position).normalized;

                // 4. Mermiyi bu YENİ yöne doğru fırlat
                rb.linearVelocity = direction * bulletSpeed;

                // (Opsiyonel) Merminin fiziksel olarak da hedefe dönmesini istersen:
                bullet.transform.forward = direction;
            }

            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.Initialize(damage, range, impactVFX, bulletHolePrefab, hitMask);
            }
        }

        // ... (Recoil ve Crosshair kodların aynen kalsın) ...
        if (crosshairScript != null) crosshairScript.FireExpand();
        if (fpsController != null) fpsController.RecoilFire();
        if (cameraRecoilScript != null) cameraRecoilScript.FireRecoil();
    }

    */
    /*
    void Fire()
    {
        if (shootSfx) shootSfx.Play();
        if (muzzleFlash) muzzleFlash.Play();

        if (bulletPrefab != null && muzzlePoint != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);

            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = muzzlePoint.forward * bulletSpeed;
            }

            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.Initialize(damage, range, impactVFX, bulletHolePrefab, hitMask);
            }
        }

        if (cameraRecoilScript != null)
        {
            cameraRecoilScript.FireRecoil();

        }
        else
            Debug.LogWarning("Recoil Scripti Tetiklenmedi.");

        if (crosshairScript != null)
            crosshairScript.FireExpand();

    }
    */

    // ✅ DEBUG: Hierarchy kontrolü
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(originalLocalPosition, 0.01f);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.localPosition, 0.005f);
        }
    }
}