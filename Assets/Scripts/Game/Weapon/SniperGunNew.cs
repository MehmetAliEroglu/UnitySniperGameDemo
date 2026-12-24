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
    [Tooltip("Odaklanma enerjisi (gerçek saniye). Bitince %30 dolana kadar kullanılamaz.")]
    public float focusDuration = 6f;
    [Tooltip("Odak kullanılmazken saniyede dolan enerji (saniye).")]
    public float focusRecovery = 0.5f;

    [Header("Recoil Link")]
    public CameraRecoil cameraRecoilScript;

    [Header("Bullet Camera")]
    [Tooltip("Boşsa otomatik oluşturulur. B tuşu ile mod değiştirilir.")]
    public BulletCamera bulletCamera;

    [Header("Gun Settings")]
    [SerializeField] GameObject bulletHolePrefab;
    [SerializeField] float damage = 100f;
    [SerializeField] float range = 1000f;
    [Tooltip("Namlu çıkış hızı (m/s).")]
    [SerializeField] float bulletSpeed = 520f;
    [SerializeField] float fireCooldown = 0.8f;
    [SerializeField] LayerMask hitMask = ~0;
    [Tooltip("Ateş anında FOV'a verilen anlık darbe (derece).")]
    [SerializeField] float fireFovKick = 2.5f;
    [Tooltip("Ateş anında kamera sarsıntısı (0-1).")]
    [SerializeField] float fireShake = 0.35f;

    [Header("Scope Settings")]
    [Tooltip("Hassasiyet referansı: 'Scoped Sensitivity' bu görüş alanında geçerlidir; diğer yakınlaştırmalarda orantılı ölçeklenir.")]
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

    [Header("İsabet sapması (no-scope / quickscope)")]
    [Tooltip("Dürbünsüz (kalçadan) atışta merminin sapabileceği en büyük açı (derece).")]
    [SerializeField] float hipSpread = 5f;
    [Tooltip("Dürbüne girer girmez ateş edilirse sapma (derece). Dürbün oturdukça sıfırlanır.")]
    [SerializeField] float quickScopeSpread = 1.2f;
    [Tooltip("Dürbünün oturma süresi (saniye): bu süre dolmadan atılan mermi sapar.")]
    [SerializeField] float scopeSettleTime = 0.35f;
    float scopedTimer;
    Canvas crosshairCanvas;

    /// <summary>Şu anki isabet sapması (derece, koninin yarı açısı).</summary>
    public float CurrentSpread { get; private set; }

    [Header("Ses ve Susturucu")]
    [Tooltip("Susturucusuz atışın duyulma yarıçapı (m).")]
    [SerializeField] float gunshotNoiseRadius = 180f;
    [Tooltip("Susturuculu atışın duyulma yarıçapı (m).")]
    [SerializeField] float suppressedNoiseRadius = 30f;
    [Tooltip("Susturucunun namlu hızına etkisi (çarpan).")]
    [SerializeField] float suppressorVelocityFactor = 0.87f;

    [Header("İşaretleme")]
    [Tooltip("Dürbündeyken düşman işaretleme tuşu (orta fare tuşu da çalışır).")]
    [SerializeField] KeyCode tagKey = KeyCode.T;
    [SerializeField] float tagRange = 450f;

    [Header("Dürbün Yakınlaştırma")]
    [Tooltip("Seçilebilir büyütmeler (x). Dürbündeyken fare tekerleğiyle değişir.")]
    [SerializeField] float[] magnifications = { 4f, 6f, 8f, 12f };
    [SerializeField] int defaultMagnification = 1;

    [Header("Balistik")]
    [Tooltip("Yerçekimi (m/s²). Mermi uzakta düşer.")]
    [SerializeField] float gravity = 9.81f;
    [Tooltip("Rüzgârın mermiyi sürükleme oranı (rüzgâr m/s başına yanal ivme).")]
    [SerializeField] float windEffect = 1f;
    [Tooltip("Seçilebilir sıfırlama mesafeleri (m). E / Q (veya PageUp / PageDown) ile değişir.")]
    [SerializeField] float[] zeroDistances = { 100f, 150f, 200f, 250f, 300f, 400f, 500f, 600f, 700f, 800f, 1000f };
    [SerializeField] KeyCode zeroUpKey = KeyCode.E;
    [SerializeField] KeyCode zeroDownKey = KeyCode.Q;

    [Header("Mermi")]
    [SerializeField] int magazineSize = 5;
    [SerializeField] int reserveAmmo = 25;
    [Tooltip("Yedek mermi hiç bitmesin.")]
    [SerializeField] bool infiniteReserve = false;
    [SerializeField] float reloadTime = 2.4f;
    [SerializeField] KeyCode reloadKey = KeyCode.R;
    [Tooltip("Sürgü çekme sesi atıştan kaç saniye sonra.")]
    [SerializeField] float boltDelay = 0.35f;

    float nextFireTime;
    float aimProgress;
    bool aimInput, isScoped;
    float focusScale = 1f;
    bool focusRequested;
    Vector3 hipPosition;
    Vector3 calculatedScopedPosition;
    Quaternion baseLocalRotation = Quaternion.identity;

    int ammoInMag;
    bool reloading;
    float reloadTimer, boltTimer, autoReloadTimer;
    bool magInDone, reloadBoltDone, pouchSoundDone, magInSoundDone;
    Vector3 reloadPos, reloadRot;
    bool boltSoundPlayed = true;

    public int AmmoInMagazine => ammoInMag;
    public int MagazineSize => magazineSize;
    public int ReserveAmmo => infiniteReserve ? 999 : reserveAmmo;
    public bool InfiniteReserve => infiniteReserve;
    /// <summary>Sınırsız yedek mermi (atış poligonu).</summary>
    public void SetInfiniteReserve(bool value) => infiniteReserve = value;
    public bool IsReloading => reloading;
    public float ReloadProgress => reloading ? 1f - reloadTimer / Mathf.Max(0.01f, reloadTime) : 0f;

    const int IgnoreRaycastLayerMask = 1 << 2;
    readonly RaycastHit[] aimHits = new RaycastHit[16];

    public bool IsScoped => isScoped;

    // ---- Yakınlaştırma ----
    int zoomIndex = -1;
    /// <summary>Şu anki dürbün büyütmesi (x).</summary>
    public float Magnification
    {
        get
        {
            if (magnifications == null || magnifications.Length == 0) return 4f;
            if (zoomIndex < 0) zoomIndex = Mathf.Clamp(defaultMagnification, 0, magnifications.Length - 1);
            return Mathf.Max(1f, magnifications[Mathf.Clamp(zoomIndex, 0, magnifications.Length - 1)]);
        }
    }

    /// <summary>Büyütmeye karşılık gelen dikey görüş alanı: FOV = 2·atan(tan(temelFOV/2) / büyütme).</summary>
    public float ScopeFov
    {
        get
        {
            float baseFov = fpsController ? fpsController.fov : 60f;
            float half = Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) / Magnification;
            return 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
        }
    }

    /// <summary>Hassasiyet çarpanı: görüş alanı daraldıkça nişangâh aynı oranda yavaşlar.</summary>
    float ScopeSensitivity =>
        scopedSensitivity * Mathf.Tan(ScopeFov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Mathf.Clamp(zoomFOV, 1f, 120f) * 0.5f * Mathf.Deg2Rad);

    // ---- Balistik (HUD için) ----
    int zeroIndex;
    float rangeTimer;
    public float ZeroDistance => zeroDistances != null && zeroDistances.Length > 0 ? zeroDistances[Mathf.Clamp(zeroIndex, 0, zeroDistances.Length - 1)] : 100f;
    public float MuzzleVelocity => bulletSpeed;
    public float Gravity => gravity;
    public float WindEffect => windEffect;
    /// <summary>Nişangâhın altındaki hedefin mesafesi (m). Hedef yoksa -1.</summary>
    public float RangeToTarget { get; private set; } = -1f;
    public Camera ViewCamera => playerCamera;

    /// <summary>Sıfırlamaya göre namlunun yukarı kalkma açısı (radyan).</summary>
    float ZeroAngle => Mathf.Atan(0.5f * gravity * ZeroDistance / Mathf.Max(1f, bulletSpeed * bulletSpeed));

    /// <summary>Verilen mesafede merminin nişan çizgisine göre yüksekliği (m). Negatif = nişangâhın altında.</summary>
    public float DropAt(float distance)
    {
        float t = distance / Mathf.Max(1f, bulletSpeed);
        return distance * Mathf.Tan(ZeroAngle) - 0.5f * gravity * t * t;
    }

    /// <summary>Verilen mesafede rüzgârın mermiyi sürükleyeceği yatay yer değiştirme (dünya, m).</summary>
    public Vector3 DriftAt(float distance)
    {
        float t = distance / Mathf.Max(1f, bulletSpeed);
        return 0.5f * Wind.Current * windEffect * t * t;
    }

    void Start()
    {
        if (!playerCamera) Debug.LogError("[SniperGunNew] PlayerCamera eksik!", this);

        // Başlangıç pozisyonu "hip" (kalça) pozu.
        hipPosition = transform.localPosition;

        // Donanım LevelDirector'dan gelmediyse (ör. başka bir sahne) kayıtlı donanımı kullan
        if (!loadoutApplied) ApplyLoadout(Progression.Current());
        // Ağır tüfeklerin iki ayağı var: yüzüstü yatınca açılır
        if (fpsController) fpsController.BipodAvailable = weaponItem != null && weaponItem.style == WeaponStyle.HeavyPenetrator;

        // Ekipman: susturucu (cephanelikten)
        // Silah tarzına göre görünür ekler (şarjör, namlu freni, iki ayak, arbalet yayı...)
        // Yerleşim tüfek modelinin kendisinden ölçülür (namlu ekseni + ucu), kamera yönünden değil.
        if (muzzlePoint && playerCamera)
        {
            Transform cam = playerCamera.transform;
            bool needsFrame = (weaponItem != null && weaponItem.style != WeaponStyle.BoltAction) || wantSuppressor;
            // Namlu çerçevesi her silahta ölçülür (kovan çıkış yeri için de gerekir)
            if (!WeaponAttachments.Measure(transform, cam.forward, cam.up, out gunFrame))
                gunFrame = WeaponAttachments.Fallback(muzzlePoint.position, cam.forward, cam.up);
            hasGunFrame = true;
            if (needsFrame)
            {
                float shift = WeaponAttachments.Build(transform, gunFrame, weaponItem);
                if (gunFrame.measured || shift > 0f) muzzlePoint.position = gunFrame.tip + gunFrame.forward * shift;
            }
            // Kovan çıkış penceresi: namlu ucundan tüfek boyunun ~%60'ı geride, sağ üstte
            Vector3 port = gunFrame.tip - gunFrame.forward * gunFrame.length * 0.6f + gunFrame.up * 0.03f + gunFrame.right * 0.025f;
            ejectLocal = transform.InverseTransformPoint(port);
            ejectRightLocal = transform.InverseTransformDirection(gunFrame.right);
            ejectUpLocal = transform.InverseTransformDirection(gunFrame.up);
        }
        if (wantSuppressor && style != WeaponStyle.Crossbow) AttachSuppressor();
        baseLocalRotation = transform.localRotation;
        ammoInMag = magazineSize;

        if (hideGunWhenScoped && (gunRenderers == null || gunRenderers.Length == 0))
            gunRenderers = GetComponentsInChildren<Renderer>();

        // Tüfeğe göre tepme şiddeti ve renk tonu
        if (!Mathf.Approximately(recoilMultiplier, 1f))
        {
            if (cameraRecoilScript)
            {
                cameraRecoilScript.recoilUp *= recoilMultiplier;
                cameraRecoilScript.recoilSide *= recoilMultiplier;
            }
            if (fpsController)
            {
                fpsController.recoilX *= recoilMultiplier;
                fpsController.recoilKickback *= recoilMultiplier;
            }
        }
        if (weaponTint != Color.white) ModelLibrary.Tint(gameObject, weaponTint, "");

        if (!bulletCamera) bulletCamera = BulletCamera.GetOrCreate();
    }

    void OnDisable()
    {
        ReleaseFocus(true);
    }

    void Update()
    {
        if (Time.timeScale == 0f || GameTime.Paused) return;
        if (MissionManager.Instance && !MissionManager.Instance.IsPlaying) return; // görev bitti

        bool cinematic = (fpsController && fpsController.isControllingBullet) || (bulletCamera && bulletCamera.IsActive);
        float dtU = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        HandleAmmo(cinematic);
        HandleZeroing(cinematic);
        HandleMagnification(cinematic);
        HandleTagging(cinematic);

        // --- Nişan --- (şarjör değiştirirken dürbün kapanır)
        aimInput = !cinematic && !reloading && Input.GetMouseButton(1);
        aimProgress = Mathf.MoveTowards(aimProgress, aimInput ? 1f : 0f, dtU / Mathf.Max(0.01f, adsTime));
        isScoped = aimInput && aimProgress >= scopeInThreshold;
        scopedTimer = isScoped ? scopedTimer + dtU : 0f;
        CurrentSpread = ComputeSpread();
        UpdateCrosshairSpread();

        CalculateScopePosition();
        HandleGunMovement();
        HandleScopeVisuals(cinematic);
        HandleFocus(dtU);

        // --- Ateş ---
        if (!cinematic && !reloading && Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            if (ammoInMag <= 0)
            {
                Sfx.Play2D(Sfx.DryFire, 0.8f);
                nextFireTime = Time.time + 0.25f;
                TryReload();
            }
            else
            {
                nextFireTime = Time.time + fireCooldown;
                ammoInMag--;
                Fire();
                boltTimer = boltDelay;
                boltSoundPlayed = !boltAction;   // yarı otomatikte sürgü sesi yok
                if (ammoInMag == 0) autoReloadTimer = boltDelay + 0.45f;
            }
        }
    }

    // ------------------------------------------------------------------
    #region Susturucu ve işaretleme
    public bool HasSuppressor { get; private set; }

    // ---- Donanım ----
    bool loadoutApplied, wantSuppressor, boltAction = true;
    ArmoryItem weaponItem;
    WeaponAttachments.GunFrame gunFrame;
    Vector3 ejectLocal, ejectRightLocal = Vector3.right, ejectUpLocal = Vector3.up;
    static Material brassMaterial;
    bool hasGunFrame;
    WeaponStyle style = WeaponStyle.BoltAction;
    float penetration;
    /// <summary>Silah tarzı (HUD ve ses için).</summary>
    public WeaponStyle Style => style;
    float recoilMultiplier = 1f;
    Color weaponTint = Color.white;
    /// <summary>Kullanılan tüfeğin adı (HUD).</summary>
    public string WeaponName { get; private set; } = "";

    /// <summary>
    /// Cephanelikteki donanımı uygular (Start'tan ÖNCE çağrılmalı; LevelDirector sahne yüklenince çağırır).
    /// </summary>
    public void ApplyLoadout(Loadout l)
    {
        loadoutApplied = true;
        if (l.weapon != null)
        {
            WeaponName = l.weapon.name;
            bulletSpeed = l.weapon.muzzleVelocity;
            damage = l.weapon.damage;
            magazineSize = l.weapon.magazine + l.extraMagazine;
            reserveAmmo = l.weapon.reserve + l.extraReserve;
            reloadTime = l.weapon.reloadTime;
            fireCooldown = l.weapon.fireCooldown;
            boltAction = l.weapon.boltAction;
            recoilMultiplier = l.weapon.recoil;
            windEffect *= l.weapon.windEffect;
            gravity *= l.weapon.gravityScale;
            penetration = l.weapon.penetration;
            style = l.weapon.style;
            weaponItem = l.weapon;
            gunshotNoiseRadius *= l.weapon.noise;
            suppressedNoiseRadius *= l.weapon.noise;
            weaponTint = l.weapon.tint;
        }
        // Kariyer: yetenek ağacı ve silah ustalığı
        if (l.reloadMultiplier > 0f) reloadTime *= l.reloadMultiplier;
        if (l.reserveMultiplier > 0f) reserveAmmo = Mathf.RoundToInt(reserveAmmo * l.reserveMultiplier);
        if (l.recoilMultiplier > 0f) recoilMultiplier *= l.recoilMultiplier;
        if (l.damageMultiplier > 0f) damage *= l.damageMultiplier;
        if (l.noiseMultiplier > 0f)
        {
            gunshotNoiseRadius *= l.noiseMultiplier;
            suppressedNoiseRadius *= l.noiseMultiplier;
        }
        if (l.settleMultiplier > 0f)
        {
            scopeSettleTime *= l.settleMultiplier;
            quickScopeSpread *= l.settleMultiplier;
        }
        penetration += l.penetrationBonus;
        if (l.tintOverride.HasValue) weaponTint = l.tintOverride.Value;
        if (l.scope != null && l.scope.magnifications != null && l.scope.magnifications.Length > 0)
        {
            magnifications = l.scope.magnifications;
            defaultMagnification = 1;
            zoomIndex = -1;
        }
        focusDuration *= l.focusMultiplier;
        focusRecovery *= l.focusMultiplier;
        wantSuppressor = l.suppressor;
    }

    /// <summary>Boş kovan: çıkış penceresinden sağa fırlar, yere "çın" diye düşer.</summary>
    void EjectCasing()
    {
        if (style == WeaponStyle.Crossbow || !hasGunFrame) return;
        Vector3 pos = transform.TransformPoint(ejectLocal);
        Vector3 right = transform.TransformDirection(ejectRightLocal);
        Vector3 up = transform.TransformDirection(ejectUpLocal);

        // Düşüş sesi: ayak hizasında, kısa gecikmeyle
        Vector3 feet = fpsController ? fpsController.transform.position + right * 0.6f : pos;
        Sfx.Play3DDelayed(Sfx.CasingTink, feet, Random.Range(0.4f, 0.55f), 0.35f, 2f, 25f);

        // Dürbündeyken kovan görünmez (silah gizli)
        if (isScoped) return;
        var casing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        casing.name = "Casing";
        Destroy(casing.GetComponent<Collider>());
        casing.layer = gameObject.layer;   // silah kamerası çizsin (tüfekle aynı görüş açısı)
        if (!brassMaterial) brassMaterial = WorldKit.Mat(new Color(0.85f, 0.62f, 0.25f), 0.75f, 0.9f);
        var r = casing.GetComponent<Renderer>();
        r.sharedMaterial = brassMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float big = style == WeaponStyle.HeavyPenetrator && penetration >= 1f ? 1.5f : 1f;
        casing.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(up, right) * Quaternion.Euler(90f, 0f, 0f));
        casing.transform.localScale = new Vector3(0.012f, 0.032f, 0.012f) * big;
        var rb = casing.AddComponent<Rigidbody>();
        rb.mass = 0.02f;
        Vector3 inherit = fpsController ? fpsController.Velocity : Vector3.zero;
        rb.linearVelocity = inherit + right * Random.Range(1.8f, 2.8f) + up * Random.Range(1.2f, 2f);
        rb.angularVelocity = Random.insideUnitSphere * 25f;
        Destroy(casing, 0.9f);
    }

    /// <summary>Yüzüstü ateş edince namlunun önündeki yerden toz kalkar (susturucu azaltır).</summary>
    void ProneMuzzleDust()
    {
        if (!fpsController || !fpsController.IsProne || style == WeaponStyle.Crossbow || !muzzlePoint || !playerCamera) return;
        Vector3 fwd = playerCamera.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return;
        Vector3 origin = muzzlePoint.position + fwd.normalized * 0.9f + Vector3.up * 0.5f;
        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return;
        ImpactFX.GroundPuff(hit.point, hit.normal, HasSuppressor ? 0.45f : (style == WeaponStyle.HeavyPenetrator ? 1.6f : 1f));
    }

    /// <summary>Şu an bir atışın duyulma yarıçapı (susturucu ve ses maskesi dahil).</summary>
    public float CurrentNoiseRadius => (HasSuppressor ? suppressedNoiseRadius : gunshotNoiseRadius) * SoundMasking.NoiseFactor;

    void AttachSuppressor()
    {
        HasSuppressor = true;
        bulletSpeed *= suppressorVelocityFactor;
        if (!muzzlePoint) return;

        // Görsel: namlu ucuna mat siyah silindir (silah renderer'larıyla birlikte dürbünde gizlenir)
        var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        can.name = "Suppressor";
        Destroy(can.GetComponent<Collider>());
        can.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(0.08f, 0.08f, 0.09f), 0.35f, 0.4f);
        // Namlu yönü: tüfek modelinden ölçülen eksen (yoksa kameranın baktığı yön)
        Vector3 barrel = hasGunFrame ? gunFrame.forward : (playerCamera ? playerCamera.transform.forward : muzzlePoint.forward);
        float canRadius = hasGunFrame ? Mathf.Max(0.022f, gunFrame.barrelRadius * 1.8f) : 0.025f;
        can.transform.SetPositionAndRotation(muzzlePoint.position + barrel * 0.1f,
                                             Quaternion.LookRotation(barrel) * Quaternion.Euler(90f, 0f, 0f));
        can.transform.localScale = new Vector3(canRadius * 2f, 0.11f, canRadius * 2f);
        WeaponAttachments.Finish(can, transform);   // silaha bağlı + silah kamerasının katmanında
        muzzlePoint.position += barrel * 0.21f; // mermi susturucunun ucundan çıksın
    }

    /// <summary>Dürbündeyken T / orta tık: nişangâha en yakın görünür düşmanı işaretler.</summary>
    void HandleTagging(bool cinematic)
    {
        if (cinematic || !aimInput || !playerCamera) return;
        if (!Input.GetKeyDown(tagKey) && !Input.GetMouseButtonDown(2)) return;

        Transform cam = playerCamera.transform;
        float maxAngle = Mathf.Max(1.2f, playerCamera.fieldOfView * 0.08f);
        EnemyHealth best = null;
        float bestAngle = maxAngle;
        foreach (EnemyHealth e in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (e.IsDead || EnemyTag.IsTagged(e)) continue;
            Vector3 target = TagAimPoint(e);
            Vector3 to = target - cam.position;
            if (to.magnitude > tagRange) continue;
            float angle = Vector3.Angle(cam.forward, to);
            if (angle >= bestAngle || !CanSee(cam.position, target, e)) continue;
            best = e;
            bestAngle = angle;
        }

        if (best && EnemyTag.Tag(best)) Sfx.PlayUI(Sfx.TagPing, 0.7f);
        else Sfx.PlayUI(Sfx.UIHover, 0.4f);
    }

    static Vector3 TagAimPoint(EnemyHealth e)
    {
        if (e.TryGetComponent(out SoldierBrain b) && b.Head) return b.Head.position - Vector3.up * 0.4f;
        return e.transform.position + Vector3.up * 1.2f;
    }

    bool CanSee(Vector3 from, Vector3 to, EnemyHealth target)
    {
        Vector3 dir = to - from;
        int count = Physics.RaycastNonAlloc(from, dir.normalized, aimHits, dir.magnitude, hitMask & ~IgnoreRaycastLayerMask, QueryTriggerInteraction.Ignore);
        Collider[] own = fpsController ? fpsController.OwnColliders : null;
        for (int i = 0; i < count; i++)
        {
            Collider c = aimHits[i].collider;
            if (c.transform.IsChildOf(target.transform)) continue;
            if (own != null && System.Array.IndexOf(own, c) >= 0) continue;
            if (c.transform.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }
    #endregion

    // ------------------------------------------------------------------
    void HandleZeroing(bool cinematic)
    {
        if (cinematic || zeroDistances == null || zeroDistances.Length == 0) return;

        int step = 0;
        if (Input.GetKeyDown(zeroUpKey) || Input.GetKeyDown(KeyCode.PageUp)) step = 1;
        else if (Input.GetKeyDown(zeroDownKey) || Input.GetKeyDown(KeyCode.PageDown)) step = -1;

        if (step != 0)
        {
            int next = Mathf.Clamp(zeroIndex + step, 0, zeroDistances.Length - 1);
            if (next != zeroIndex)
            {
                zeroIndex = next;
                Sfx.PlayUI(Sfx.UIClick, 0.6f);
            }
        }

        // Mesafe ölçer (dürbündeyken)
        rangeTimer -= Time.unscaledDeltaTime;
        if (rangeTimer <= 0f)
        {
            rangeTimer = 0.1f;
            if (isScoped && playerCamera)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
                RangeToTarget = RaycastIgnoringPlayer(ray, range, hitMask & ~IgnoreRaycastLayerMask, out RaycastHit h) ? h.distance : -1f;
            }
            else RangeToTarget = -1f;
        }
    }

    void HandleMagnification(bool cinematic)
    {
        if (cinematic || !aimInput || magnifications == null || magnifications.Length == 0) return;
        _ = Magnification; // zoomIndex'i ilk kez ayarlar
        // Tekerlek yukarı = yakınlaştır, aşağı = uzaklaştır
        float scroll = Input.mouseScrollDelta.y;
        int step = scroll > 0.1f ? 1 : scroll < -0.1f ? -1 : 0;
        if (step == 0) return;
        int next = Mathf.Clamp(zoomIndex + step, 0, magnifications.Length - 1);
        if (next == zoomIndex) return;
        zoomIndex = next;
        Sfx.PlayUI(Sfx.UIClick, 0.5f);
    }

    void HandleAmmo(bool cinematic)
    {
        float dt = Time.deltaTime;

        if (!boltSoundPlayed)
        {
            boltTimer -= dt;
            if (boltTimer <= 0f) { Sfx.Play2D(Sfx.Bolt, 0.75f); boltSoundPlayed = true; Invoke(nameof(EjectCasing), 0.17f); }
        }

        if (autoReloadTimer > 0f)
        {
            autoReloadTimer -= dt;
            if (autoReloadTimer <= 0f) TryReload();
        }

        if (!cinematic && Input.GetKeyDown(reloadKey)) TryReload();

        if (reloading)
        {
            reloadTimer -= dt;
            float p = ReloadProgress;
            bool crossbow = style == WeaponStyle.Crossbow;
            if (!pouchSoundDone && p >= (crossbow ? 0.12f : 0.26f))
            {
                pouchSoundDone = true;
                if (crossbow) Sfx.Play2D(Sfx.CrossbowCock, 0.75f);
                else Sfx.Play2D(Sfx.Pouch, 0.3f, Random.Range(0.95f, 1.05f));
            }
            // Oturma "klak"ı klibin 0,07. saniyesinde: tam animasyondaki oturma anına denk getir
            if (!magInSoundDone && !crossbow && p >= 0.47f - 0.07f / Mathf.Max(0.1f, reloadTime))
            {
                magInSoundDone = true;
                Sfx.Play2D(Sfx.MagIn, 0.85f, Random.Range(0.97f, 1.03f));
            }
            if (!magInDone && p >= 0.47f)
            {
                magInDone = true;
                if (cameraRecoilScript) cameraRecoilScript.AddKick(new Vector3(0.9f, 0f, -0.6f));   // şarjör yerine oturdu
            }
            if (!reloadBoltDone && p >= 0.78f)
            {
                reloadBoltDone = true;
                if (!crossbow) Sfx.Play2D(Sfx.Bolt, 0.75f);
                if (cameraRecoilScript) cameraRecoilScript.AddKick(new Vector3(-0.4f, 0.4f, 0.8f)); // sürgü çekildi
            }
            if (reloadTimer <= 0f)
            {
                int need = magazineSize - ammoInMag;
                int take = infiniteReserve ? need : Mathf.Min(need, reserveAmmo);
                ammoInMag += take;
                if (!infiniteReserve) reserveAmmo -= take;
                reloading = false;
            }
        }
    }

    /// <summary>Şarjör değiştir (dolu değilse ve yedek varsa).</summary>
    public void TryReload()
    {
        if (reloading || ammoInMag >= magazineSize) return;
        if (!infiniteReserve && reserveAmmo <= 0) return;
        reloading = true;
        reloadTimer = reloadTime;
        magInDone = false;
        reloadBoltDone = false;
        pouchSoundDone = false;
        magInSoundDone = false;
        autoReloadTimer = 0f;
        if (style != WeaponStyle.Crossbow) Sfx.Play2D(Sfx.MagOut, 0.75f, Random.Range(0.97f, 1.03f));
    }

    /// <summary>Yedek mermi ekle (mermi kutusu vb.).</summary>
    public void AddReserve(int amount) => reserveAmmo += Mathf.Max(0, amount);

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

        // Şarjör değiştirme pozu (aşamalı), hızlı ama yumuşak takip
        Vector3 targetPos = Vector3.zero, targetRot = Vector3.zero;
        if (reloading) ReloadPose(ReloadProgress, out targetPos, out targetRot);
        float k = 1f - Mathf.Exp(-22f * Time.deltaTime);
        reloadPos = Vector3.Lerp(reloadPos, targetPos, k);
        reloadRot = Vector3.Lerp(reloadRot, targetRot, k);

        transform.localPosition = Vector3.Lerp(hipPosition, calculatedScopedPosition, t) + reloadPos;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(reloadRot);
    }

    /// <summary>
    /// Şarjör değiştirme hareketi (p: 0-1). Aşamalar ses efektindeki tıklarla eşleşir:
    /// yana yatır → şarjör çıkar (aşağı tık) → şarjör tak (yukarı vuruş) → sürgü geri/ileri → toparlan.
    /// </summary>
    static void ReloadPose(float p, out Vector3 pos, out Vector3 rot)
    {
        float tiltIn = Smooth(Mathf.Clamp01(p / 0.16f));
        float tiltOut = Smooth(Mathf.Clamp01((p - 0.66f) / 0.22f));
        float tilt = tiltIn * (1f - tiltOut);
        rot = new Vector3(14f, -10f, 34f) * tilt;
        pos = new Vector3(0.035f, -0.075f, -0.02f) * tilt;

        float magOut = Bump(p, 0.12f, 0.07f);           // şarjör çıkıyor
        pos.y -= 0.025f * magOut;
        rot.x += 5f * magOut;

        float magIn = Bump(p, 0.47f, 0.06f);            // şarjör yerine oturuyor
        pos.y += 0.03f * magIn;
        rot.x -= 7f * magIn;
        rot.z -= 6f * magIn;

        float boltBack = Bump(p, 0.80f, 0.07f);         // sürgü geri
        rot.z += 16f * boltBack;
        rot.y += 6f * boltBack;
        pos.z -= 0.06f * boltBack;

        float boltForward = Bump(p, 0.90f, 0.06f);      // sürgü ileri
        pos.z += 0.02f * boltForward;
        rot.x -= 3f * boltForward;
    }

    static float Smooth(float x) => x * x * (3f - 2f * x);
    static float Bump(float p, float center, float width) => Smooth(Mathf.Clamp01(1f - Mathf.Abs(p - center) / width));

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
            fpsController.SetAimState(aimInput, isScoped, ScopeFov, ScopeSensitivity);
        }
        else if (playerCamera)
        {
            // Controller yoksa FOV'u burada yönet
            float targetFOV = isScoped ? ScopeFov : 60f;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, 1f - Mathf.Exp(-zoomSpeed * Time.unscaledDeltaTime));
        }
    }

    float focusEnergy = -1f;
    bool focusLocked;
    /// <summary>Odak enerjisi 0-1 (HUD).</summary>
    public float FocusNormalized => focusEnergy < 0f ? 1f : focusEnergy / Mathf.Max(0.01f, focusDuration);
    public bool IsFocusLocked => focusLocked;
    public bool IsFocusing => focusScale < 0.98f;

    void HandleFocus(float dtU)
    {
        if (focusEnergy < 0f) focusEnergy = focusDuration;
        bool wantFocus = isScoped && Input.GetKey(slowMotionScopeKey) && !focusLocked && focusEnergy > 0f;

        // Enerji: odaklanırken gerçek zamanda azalır, bırakınca yavaşça dolar
        if (wantFocus) focusEnergy = Mathf.Max(0f, focusEnergy - dtU);
        else focusEnergy = Mathf.Min(focusDuration, focusEnergy + dtU * focusRecovery);
        if (focusEnergy <= 0f) focusLocked = true;
        else if (focusLocked && focusEnergy >= focusDuration * 0.3f) focusLocked = false;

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
        if (style == WeaponStyle.Crossbow) Sfx.Play2D(Sfx.CrossbowShot, 0.9f, Random.Range(0.95f, 1.05f));
        else if (HasSuppressor) Sfx.Play2D(Sfx.SuppressedShot, 0.9f, Random.Range(0.95f, 1.05f));
        else if (shootSfx) shootSfx.Play();
        else
        {
            AudioClip shot = style == WeaponStyle.HeavyPenetrator ? Sfx.HeavyShot
                           : style == WeaponStyle.SemiAuto ? Sfx.SemiAutoShot : Sfx.Gunshot;
            // Titan .50 daha pes ve tok
            float pitch = style == WeaponStyle.HeavyPenetrator && penetration >= 1f ? 0.88f : 1f;
            Sfx.Play2D(shot, 1f, pitch * Random.Range(0.97f, 1.03f));
        }
        if (muzzleFlash && !HasSuppressor && style != WeaponStyle.Crossbow) muzzleFlash.Play();
        if (!boltAction && style != WeaponStyle.Crossbow) EjectCasing();      // yarı otomatik: her atışta kovan
        ProneMuzzleDust();

        if (bulletPrefab != null && muzzlePoint != null && playerCamera != null)
        {
            // Gerçek dürbün gibi: mermi, SIFIRLAMA mesafesinde nişangâhın tam üstüne düşecek açıyla atılır.
            // Hedef daha uzaktaysa mermi nişangâhın altına düşer, rüzgâr da yana sürükler → oyuncu telafi eder.
            int mask = hitMask & ~IgnoreRaycastLayerMask;
            Transform cam = playerCamera.transform;
            Vector3 aimPoint = cam.position + cam.forward * ZeroDistance;
            Vector3 direction = (aimPoint - muzzlePoint.position).normalized;
            if (Vector3.Dot(direction, cam.forward) < 0.5f) direction = cam.forward; // hedef namlunun arkasındaysa
            direction = Quaternion.AngleAxis(-ZeroAngle * Mathf.Rad2Deg, cam.right) * direction;

            // İsabet sapması (no-scope, quickscope, hareket): koni içinde rastgele, merkeze yoğun
            if (CurrentSpread > 0.001f)
            {
                Vector2 r = Random.insideUnitCircle;
                r *= Mathf.Lerp(0.35f, 1f, r.magnitude);   // merkeze biraz daha yakın dağılım
                float t = Mathf.Tan(CurrentSpread * Mathf.Deg2Rad);
                direction = (direction + (cam.right * r.x + cam.up * r.y) * t).normalized;
            }

            Collider[] own = fpsController ? fpsController.OwnColliders : null;
            Physics.SyncTransforms();   // animasyonlu isabet kutuları güncel olsun
            bool didHit = Bullet.PredictImpact(muzzlePoint.position, direction * bulletSpeed, gravity, windEffect, range, mask, own,
                                               out RaycastHit hit, out float pathLength);

            GameObject go = Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(direction));
            Bullet bullet = go.GetComponent<Bullet>();
            if (!bullet) bullet = go.AddComponent<Bullet>();
            bullet.Initialize(damage, range, impactVFX, bulletHolePrefab, mask);
            bullet.gravity = gravity;
            bullet.windEffect = windEffect;
            bullet.penetration = penetration;
            bullet.isBolt = style == WeaponStyle.Crossbow;
            bullet.Launch(direction * bulletSpeed, own);

            // Bu atış görevi bitiren son öldürme mi? (öyleyse mermi kamerası her durumda açılır)
            bool finalKill = false;
            if (didHit && MissionManager.Instance)
            {
                EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy)
                {
                    float predicted = damage * (hit.collider.CompareTag("Head") ? bullet.headshotMultiplier : 1f);
                    finalKill = MissionManager.Instance.IsFinalKill(enemy, predicted);
                }
            }

            float distance = didHit ? pathLength : range;
            if (bulletCamera && bulletCamera.ShouldTrigger(didHit, hit, distance, finalKill))
                bulletCamera.Begin(bullet, fpsController, playerCamera, distance);
        }

        Vector3 shotPos = muzzlePoint ? muzzlePoint.position : transform.position;
        GameEvents.RaiseShotFired(shotPos);
        GameEvents.RaiseGunshotNoise(shotPos, CurrentNoiseRadius);

        // Geri bildirim: tepme, sarsıntı, FOV darbesi, crosshair
        if (crosshairScript) crosshairScript.FireExpand();
        if (fpsController)
        {
            fpsController.RecoilFire();
            fpsController.AddFovKick(isScoped ? fireFovKick * 0.4f : fireFovKick);
        }
        if (cameraRecoilScript)
        {
            cameraRecoilScript.FireRecoil(fpsController ? fpsController.StanceRecoilMultiplier : 1f);
            cameraRecoilScript.AddShake(fireShake);
        }
    }

    /// <summary>
    /// İsabet sapması: dürbünsüz atış geniş bir koniye dağılır (no-scope şansa kalır), dürbüne yeni girmişken
    /// küçük bir sapma kalır (quickscope cezası), dürbün oturunca mermi tam nişangâha gider.
    /// Hareket, havada olmak ve duruş (eğilme / yatma / iki ayak) sapmayı değiştirir.
    /// </summary>
    float ComputeSpread()
    {
        float spread;
        if (isScoped)
        {
            float settle = 1f - Mathf.Clamp01(scopedTimer / Mathf.Max(0.01f, scopeSettleTime));
            spread = quickScopeSpread * settle * settle;
        }
        else spread = Mathf.Lerp(hipSpread, quickScopeSpread, aimProgress);

        if (fpsController)
        {
            spread *= fpsController.StanceSpreadMultiplier;
            Vector3 v = fpsController.Velocity; v.y = 0f;
            float move = Mathf.Clamp01(v.magnitude / 4f);
            spread += move * (isScoped ? 0.5f : 2.5f);
            if (fpsController.IsSprinting) spread += 2f;
            if (!fpsController.IsGrounded) spread += 4f;
        }
        return spread;
    }

    /// <summary>Kalça nişangâhının boyutu merminin gerçek sapma konisini göstersin.</summary>
    void UpdateCrosshairSpread()
    {
        if (!crosshairScript || !playerCamera) return;
        if (!crosshairCanvas)
        {
            Canvas c = crosshairScript.GetComponentInParent<Canvas>();
            if (c) crosshairCanvas = c.rootCanvas;
        }
        float canvasHeight = crosshairCanvas ? ((RectTransform)crosshairCanvas.transform).rect.height : 1080f;
        float tanHalfFov = Mathf.Tan(playerCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        // Koni çapı (kanvas pikseli): tan(sapma) / tan(FOV/2) * yarı yükseklik * 2
        float diameter = Mathf.Tan(CurrentSpread * Mathf.Deg2Rad) / Mathf.Max(0.0001f, tanHalfFov) * canvasHeight;
        float size = Mathf.Max(36f, diameter);
        crosshairScript.restingSize = size;
        crosshairScript.maxSize = size + 80f;
        crosshairScript.speedMultiplier = 0f;   // hareket artık sapmanın içinde
        crosshairScript.jumpMultiplier = 0f;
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
