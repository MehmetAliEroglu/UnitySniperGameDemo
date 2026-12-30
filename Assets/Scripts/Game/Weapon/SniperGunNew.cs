using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keskin nişancı tüfeği:
/// - Sağ tık: silah göze gelir (ADS), sonra dürbün açılır (klasik sniper geçişi)
/// - Sol tık: ateş (mermi kamerası açıksa sinematik başlar)
/// - Dürbündeyken F (slowMotionScopeKey): odaklanma / zaman yavaşlar
/// FOV ve hassasiyet artık FixedControllerPro'ya bildiriliyor; iki script birbirini ezmiyor.
/// </summary>
public partial class SniperGunNew : MonoBehaviour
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
    [SerializeField] float fireCooldown = 1f;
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
    CanvasGroup crosshairGroup;
    float crosshairAlpha = 0.9f;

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
    [SerializeField] float boltDelay = 0.34f;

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
        baseLocalRotation = transform.localRotation;
        BuildRifle();
        ApplyRecoil();
        // Ağır tüfeklerin iki ayağı var: yüzüstü yatınca açılır
        if (fpsController) fpsController.BipodAvailable = style == WeaponStyle.HeavyPenetrator;
        BuildSidearm();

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
        HandleSlots(cinematic, dtU);
        UpdateSidearm(cinematic, dtU);
        aimInput = !cinematic && !reloading && RifleReady && (Input.GetMouseButton(1) || Pad.Aim);
        aimProgress = Mathf.MoveTowards(aimProgress, aimInput ? 1f : 0f, dtU / Mathf.Max(0.01f, adsTime));
        isScoped = aimInput && aimProgress >= scopeInThreshold;
        scopedTimer = isScoped ? scopedTimer + dtU : 0f;
        burst = Mathf.MoveTowards(burst, 0f, Time.deltaTime * BurstRecovery);
        CurrentSpread = SidearmDrawn ? SidearmSpread() : ComputeSpread() + burst;
        UpdateCrosshairSpread();

        if (model != null) model.SetCocked(ammoInMag > 0);   // arbalet: kiriş kurulu mu
        CalculateScopePosition();
        HandleInspect(cinematic);
        HandleGunMovement();
        if (model != null && model.Rig) model.Rig.Tick(reloading ? WeaponHands.MagazineAway(ReloadProgress) : 0f, ammoInMag);
        if (hands != null) hands.Tick(reloading, ReloadProgress, HandBoltTime, bolt ? bolt.Travel : 0f);
        HandleScopeVisuals(cinematic);
        HandleFocus(dtU);
        HandleAimAssist(dtU);

        // --- Ateş ---
        if (!cinematic && !reloading && RifleReady && (Input.GetMouseButtonDown(0) || Pad.Fire) && Time.time >= nextFireTime)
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
                if (weaponItem != null) burst = Mathf.Min(1.5f, burst + weaponItem.burstSpread);
                boltTimer = boltDelay / BoltRate;
                boltSoundPlayed = !boltAction;   // yarı otomatikte sürgü sesi yok
                if (!boltAction && bolt) bolt.Blowback();
                if (ammoInMag == 0) autoReloadTimer = boltDelay / BoltRate + (boltAction ? BoltLength : 0.45f);
            }
        }
    }

    // ------------------------------------------------------------------
    #region Susturucu ve işaretleme
    public bool HasSuppressor { get; private set; }

    // ---- Donanım ----
    bool loadoutApplied, wantSuppressor, boltAction = true;
    float burst;                          // peş peşe atışla biriken sapma (derece)
    const float BurstRecovery = 0.69f;    // saniyede geri kazanılan
    /// <summary>Susturucusu namluya gömülü silah (ayrıca susturucu takılmaz).</summary>
    bool IntegralSuppressor => weaponItem != null && weaponItem.integralSuppressor;
    bool Silenced => HasSuppressor || IntegralSuppressor;
    ArmoryItem weaponItem;
    WeaponModels model;          // silahın kendi 3D modeli (null: eski M40 + ekler)
    bool hasCamo;
    const float CamoBoost = 1.6f; // dokular koyu: kaplama rengi seçilsin
    WeaponAttachments.GunFrame gunFrame;
    bool hasGunFrame;
    WeaponStyle style = WeaponStyle.BoltAction;
    float penetration;
    string ammo = "rifle_308";   // kalibre (uçan merminin modeli)
    /// <summary>Silah tarzı (HUD ve ses için).</summary>
    public WeaponStyle Style => style;
    float recoilMultiplier = 1f;
    Color weaponTint = Color.white;
    /// <summary>Kullanılan tüfeğin adı (HUD).</summary>
    WeaponHands hands;
    /// <summary>Kol rengi: LevelDirector o bölümün askerlerinin üniformasını verir.</summary>
    public Color SleeveColor { get; set; } = new Color(0.40f, 0.38f, 0.29f);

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
            ammo = l.weapon.ammo;
            if (style != WeaponStyle.Crossbow) ModelLibrary.Load("Ammo/" + ammo + "_bullet");   // ilk atışta takılma olmasın
            if (style != WeaponStyle.Crossbow) ModelLibrary.Load("Ammo/" + ammo + "_casing");
            weaponItem = l.weapon;
            adsTime = l.weapon.ads;
            scopeSettleTime /= l.weapon.stability;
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
        hasCamo = l.tintOverride.HasValue;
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

    /// <summary>Yüzüstü ateş edince namlunun önündeki yerden toz kalkar (susturucu azaltır).</summary>
    void ProneMuzzleDust()
    {
        if (!fpsController || !fpsController.IsProne || style == WeaponStyle.Crossbow || !muzzlePoint || !playerCamera) return;
        Vector3 fwd = playerCamera.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return;
        Vector3 origin = muzzlePoint.position + fwd.normalized * 0.9f + Vector3.up * 0.5f;
        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return;
        ImpactFX.GroundPuff(hit.point, hit.normal, Silenced ? 0.45f : (style == WeaponStyle.HeavyPenetrator ? 1.6f : 1f));
    }

    /// <summary>Şu an bir atışın duyulma yarıçapı (susturucu ve ses maskesi dahil).</summary>
    public float CurrentNoiseRadius => (HasSuppressor ? suppressedNoiseRadius : gunshotNoiseRadius) * SoundMasking.NoiseFactor;

    MuzzleFlash flash;
    WeaponBolt bolt;
    /// <summary>.50'nin sürgüsü daha ağır ve yavaş.</summary>
    float BoltRate => weaponItem != null ? weaponItem.boltRate : 1f;
    /// <summary>Sürgü çevriminde neredeyiz (sn, ses hızıyla). Eksi: başlamasına kalan süre; NaN: sürgü hareketi yok. El bunu izler.</summary>
    float HandBoltTime
    {
        get
        {
            if (!bolt && handClock < 0.65f) return handClock;
            if (bolt && bolt.IsCycling) return boltAction || reloading ? bolt.Clock : float.NaN;
            if (reloading)
            {
                if (style == WeaponStyle.Crossbow || reloadBoltDone) return float.NaN;
                float start = Mathf.Min(0.78f, 1f - BoltLength / Mathf.Max(0.1f, reloadTime));
                return (ReloadProgress - start) * reloadTime * BoltRate;
            }
            return boltSoundPlayed ? float.NaN : -boltTimer * BoltRate;
        }
    }
    float handClock = 99f;   // modelde ayrı sürgü kolu yoksa elin kendi saati
    float BoltLength => WeaponBolt.CycleTime / BoltRate + 0.03f;

    void BuildMuzzleFlash()
    {
        flash = null;
        if (!muzzlePoint || style == WeaponStyle.Crossbow) return;
        Vector3 forward = hasGunFrame ? gunFrame.forward : muzzlePoint.forward;
        Vector3 up = hasGunFrame ? gunFrame.up : muzzlePoint.up;
        // Eklentisiz tüfekte muzzlePoint namlunun önünde kalabilir: alev modelin ölçülen ucunda çıksın
        bool stock = hasGunFrame && model == null && gunFrame.measured && !HasSuppressor && (weaponItem == null || weaponItem.style == WeaponStyle.BoltAction);
        flash = MuzzleFlash.Create(transform, stock ? gunFrame.tip : muzzlePoint.position, forward, up);
    }

    float FlashPower => style == WeaponStyle.SemiAuto ? 0.8f
                      : style == WeaponStyle.HeavyPenetrator ? (penetration >= 1f ? 1.7f : 1.35f) : 1f;

    void AttachSuppressor()
    {
        HasSuppressor = true;
        bulletSpeed *= suppressorVelocityFactor;
        if (!muzzlePoint) return;
        if (model != null && model.AttachSuppressor())
        {
            muzzlePoint.position = model.Muzzle;   // mermi susturucunun ucundan çıksın
            return;
        }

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
        if (!Input.GetKeyDown(tagKey) && !Input.GetMouseButtonDown(2) && !Pad.Tag) return;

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

    float assistTimer, assistTarget = 1f;

    /// <summary>Kol için nişan yardımı: görünen bir düşmanın üstünden geçerken dönüş yavaşlar. Nişangâhı kendisi çekmez.</summary>
    void HandleAimAssist(float dtU)
    {
        bool on = Pad.Active && GameSettings.AimAssist && (isScoped || sidearmAiming) && playerCamera;
        assistTimer -= dtU;
        if (!on) assistTarget = 1f;
        else if (assistTimer <= 0f)
        {
            assistTimer = 0.07f;
            assistTarget = 1f;
            Transform cam = playerCamera.transform;
            float reach = Mathf.Max(0.3f, playerCamera.fieldOfView * 0.05f);
            foreach (SoldierBrain b in SoldierBrain.All)
            {
                if (!b || !b.Head || !b.TryGetComponent(out EnemyHealth e) || e.IsDead) continue;
                Vector3 head = b.Head.position, chest = head - Vector3.up * 0.45f;
                float angle = Mathf.Min(Vector3.Angle(cam.forward, head - cam.position), Vector3.Angle(cam.forward, chest - cam.position));
                if (angle > reach || !CanSee(cam.position, head, e)) continue;
                assistTarget = 0.5f;
                break;
            }
        }
        Pad.AimFriction = Mathf.MoveTowards(Pad.AimFriction, assistTarget, dtU * 5f);
    }
    #endregion

    // ------------------------------------------------------------------
    void HandleZeroing(bool cinematic)
    {
        if (cinematic || zeroDistances == null || zeroDistances.Length == 0) return;

        int step = 0;
        if (Input.GetKeyDown(zeroUpKey) || Input.GetKeyDown(KeyCode.PageUp) || (aimInput && Pad.Right)) step = 1;
        else if (Input.GetKeyDown(zeroDownKey) || Input.GetKeyDown(KeyCode.PageDown) || (aimInput && Pad.Left)) step = -1;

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
        int step = scroll > 0.1f || Pad.Up ? 1 : scroll < -0.1f || Pad.DownArrow ? -1 : 0;
        if (step == 0) return;
        int next = Mathf.Clamp(zoomIndex + step, 0, magnifications.Length - 1);
        if (next == zoomIndex) return;
        zoomIndex = next;
        Sfx.PlayUI(Sfx.UIClick, 0.5f);
    }

    void HandleAmmo(bool cinematic)
    {
        float dt = Time.deltaTime;
        handClock += dt * BoltRate;

        if (!boltSoundPlayed)
        {
            boltTimer -= dt;
            if (boltTimer <= 0f)
            {
                boltSoundPlayed = true;
                Sfx.Play2D(Sfx.Bolt, 0.75f, BoltRate);
                if (bolt) bolt.Cycle(BoltRate, EjectCasing);   // sürgü geri gelince kovan çıkar
                else { Invoke(nameof(EjectCasing), 0.17f); handClock = 0f; }
            }
        }

        if (autoReloadTimer > 0f)
        {
            autoReloadTimer -= dt;
            if (autoReloadTimer <= 0f) TryReload();
        }

        if (!cinematic && RifleReady && (Input.GetKeyDown(reloadKey) || Pad.Reload)) TryReload();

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
            // Sürgü, şarjör değişimi biterken kilitlensin
            if (!reloadBoltDone && (p >= 0.78f || (!crossbow && reloadTimer <= BoltLength)))
            {
                reloadBoltDone = true;
                if (!crossbow)
                {
                    Sfx.Play2D(Sfx.Bolt, 0.75f, BoltRate);
                    if (bolt) bolt.Cycle(BoltRate, null); else handClock = 0f;
                }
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
        if (boltAction && (!boltSoundPlayed || (bolt && bolt.IsCycling)))
        {
            autoReloadTimer = 0.05f;   // önce sürgü hareketi bitsin
            return;
        }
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
    public void AddReserve(int amount)
    {
        reserveAmmo += Mathf.Max(0, amount);
        if (amount > 0) sidearmReserve += sidearmMagazine;   // tabancaya da bir şarjör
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

        // Şarjör değiştirme pozu (aşamalı), hızlı ama yumuşak takip
        Vector3 targetPos = Vector3.zero, targetRot = Vector3.zero;
        if (reloading) ReloadPose(ReloadProgress, out targetPos, out targetRot);
        else if (bolt && bolt.IsCycling && boltAction)
        {
            // Sürgü çekilirken tüfek hafifçe yatar ve geri gelir (dürbünde görüntü oynamasın)
            targetRot = new Vector3(-1.5f * bolt.Openness, -2f * bolt.Openness, 7f * bolt.Lift) * (1f - t);
            targetPos = new Vector3(-0.012f * bolt.Lift, -0.012f * bolt.Lift, -0.02f * bolt.Openness) * (1f - t);
        }
        else InspectPose(out targetPos, out targetRot);
        float k = 1f - Mathf.Exp(-22f * Time.deltaTime);
        reloadPos = Vector3.Lerp(reloadPos, targetPos, k);
        reloadRot = Vector3.Lerp(reloadRot, targetRot, k);

        transform.localPosition = Vector3.Lerp(hipPosition, calculatedScopedPosition, t) + reloadPos;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(reloadRot);
        float stow = Mathf.Max(switchBlend * 2f, handsBlend);
        if (stow > 0f)
        {
            // Tüfek indiriliyor / kaldırılıyor
            float low = Smooth(Mathf.Clamp01(stow));
            transform.localPosition += new Vector3(0f, -0.35f * low, -0.05f * low);
            transform.localRotation *= Quaternion.Euler(18f * low, 0f, 0f);
        }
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
        if (crosshairScript) crosshairScript.SetVisibility(!aimInput && !sidearmAiming && !cinematic && !handsWanted);
        FadeCrosshair();

        if (hideGunWhenScoped && gunRenderers != null)
        {
            bool hidden = isScoped || RifleStowed || handsBlend >= 1f;
            foreach (Renderer r in gunRenderers)
                if (r && r.enabled == hidden) r.enabled = !hidden;
        }

        if (fpsController)
        {
            fpsController.SetAimState(aimInput || sidearmAiming, isScoped, ScopeFov, ScopeSensitivity);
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
        bool wantFocus = isScoped && (Input.GetKey(slowMotionScopeKey) || Pad.Focus) && !focusLocked && focusEnergy > 0f;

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
    // ------------------------------------------------------------------
    #region Boş kovan
    bool hasPort;
    Vector3 portLocal, portForward, portRight, portUp;   // silahın yerel uzayında
    float casingScale = 1f;
    Camera weaponCamera;

    /// <summary>Kovan atma ağzını tüfek modelinden ölçer (namlu ucundan boyun %54'ü geride, sağ yüzde).</summary>
    void SetupEjectionPort()
    {
        if (style == WeaponStyle.Crossbow || !muzzlePoint || !playerCamera) return;
        if (model != null)
        {
            portLocal = transform.InverseTransformPoint(model.Port);
            portForward = transform.InverseTransformDirection(model.Root.forward);
            portRight = transform.InverseTransformDirection(model.Root.right);
            portUp = transform.InverseTransformDirection(model.Root.up);
            hasPort = true;
            FindWeaponCamera();
            return;
        }

        Transform cam = playerCamera.transform;
        WeaponAttachments.GunFrame f = gunFrame;
        if (!hasGunFrame && !WeaponAttachments.Measure(transform, cam.forward, cam.up, out f))
            f = WeaponAttachments.Fallback(muzzlePoint.position, cam.forward, cam.up);

        portLocal = transform.InverseTransformPoint(f.tip - f.forward * (0.54f * f.length) + f.right * 0.018f);
        portForward = transform.InverseTransformDirection(f.forward);
        portRight = transform.InverseTransformDirection(f.right);
        portUp = transform.InverseTransformDirection(f.up);
        if (f.measured) casingScale = Mathf.Clamp(f.length / 1.14f, 0.5f, 2f);   // model gerçek boyda değilse kovan da uysun
        hasPort = true;
        FindWeaponCamera();
    }

    void FindWeaponCamera()
    {
        // Tüfeği yalnızca kendi katmanını çizen ayrı bir kamera gösteriyor
        foreach (Camera c in Camera.allCameras)
            if (c != playerCamera && c.cullingMask == 1 << gameObject.layer) { weaponCamera = c; break; }
    }

    /// <summary>Boş kovanı sağa-yukarı fırlatır.</summary>
    void EjectCasing()
    {
        if (!hasPort) return;
        Vector3 forward = transform.TransformDirection(portForward);
        Vector3 right = transform.TransformDirection(portRight);
        Vector3 up = transform.TransformDirection(portUp);
        Vector3 port = transform.TransformPoint(portLocal);
        Collider[] own = fpsController ? fpsController.OwnColliders : null;
        Vector3 eye = playerCamera.transform.position;

        // Silah kamerasının görüş açısı farklı: kovan ekranda tam ağızdan çıksın diye noktayı ana kameraya çevir.
        // (Dürbündeyken tüfek çizilmez, gerçek konum kullanılır; kovan dürbün görüntüsüne girmez.)
        bool cinematic = (fpsController && fpsController.isControllingBullet) || (bulletCamera && bulletCamera.IsActive);
        if (weaponCamera && !isScoped && !cinematic)
        {
            Vector3 v = weaponCamera.WorldToViewportPoint(port);
            if (v.z > 0f) port = playerCamera.ViewportToWorldPoint(new Vector3(v.x, v.y, Mathf.Max(v.z, playerCamera.nearClipPlane + 0.05f)));
        }

        // Duvara dayalıyken kovan duvarın içinde başlamasın
        Vector3 toPort = port - eye;
        float reach = toPort.magnitude;
        if (reach > 0.001f && ShellCasing.Cast(eye, toPort / reach, reach, own, out RaycastHit wall))
            port = wall.point - toPort / reach * 0.03f;

        Vector3 velocity = right * Random.Range(1.9f, 2.6f) + up * Random.Range(1.3f, 1.9f) - forward * Random.Range(0.2f, 0.6f);
        if (fpsController) velocity += fpsController.Velocity;
        ShellCasing.Eject(ammo, port, Quaternion.LookRotation(forward, up), velocity, casingScale, own);
    }
    #endregion

    void Fire()
    {
        if (style == WeaponStyle.Crossbow) Pad.Rumble(0.15f, 0.4f, 0.12f);
        else Pad.Rumble(style == WeaponStyle.HeavyPenetrator ? 1f : 0.7f, 0.7f, style == WeaponStyle.HeavyPenetrator ? 0.34f : 0.22f);
        if (style == WeaponStyle.Crossbow) Sfx.Play2D(Sfx.CrossbowShot, 0.9f, Random.Range(0.95f, 1.05f));
        else if (Silenced) Sfx.Play2D(Sfx.SuppressedShot, 0.9f, Random.Range(0.95f, 1.05f));
        else if (shootSfx) shootSfx.Play();
        else
        {
            AudioClip shot = style == WeaponStyle.HeavyPenetrator ? Sfx.HeavyShot
                           : style == WeaponStyle.SemiAuto ? Sfx.SemiAutoShot : Sfx.Gunshot;
            // Titan .50 daha pes ve tok
            float pitch = style == WeaponStyle.HeavyPenetrator && penetration >= 1f ? 0.88f : 1f;
            Sfx.Play2D(shot, 1f, pitch * Random.Range(0.97f, 1.03f));
        }
        if (model != null && model.Rig)
        {
            // Gerçek kayıtların altına silahın kendi tınısı
            Sfx.Play2D(Silenced ? model.Rig.quiet : model.Rig.fire, 0.3f, Random.Range(0.97f, 1.03f));
            model.Rig.PullTrigger();
        }
        if (muzzleFlash && !Silenced && style != WeaponStyle.Crossbow) muzzleFlash.Play();
        if (flash) flash.Play(FlashPower, !(hideGunWhenScoped && isScoped), Silenced);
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
            // Göz ile namlu ucu arasındaki engel (duvara yaslanmışken ince siper) de sayılır
            if (Bullet.BarrelBlocked(cam.position, muzzlePoint.position, mask, own, out RaycastHit near))
            {
                didHit = true;
                hit = near;
                pathLength = near.distance;
            }

            GameObject go = Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(direction));
            Bullet bullet = go.GetComponent<Bullet>();
            if (!bullet) bullet = go.AddComponent<Bullet>();
            bullet.Initialize(damage, range, impactVFX, bulletHolePrefab, mask);
            bullet.gravity = gravity;
            bullet.windEffect = windEffect;
            bullet.penetration = penetration;
            bullet.headshotMultiplier = weaponItem != null ? weaponItem.headMultiplier : 1f;
            bullet.isBolt = style == WeaponStyle.Crossbow;
            bullet.ammo = ammo;
            bullet.Launch(direction * bulletSpeed, own);
            bullet.SweepFrom(cam.position);

            // Bu atış görevi bitiren son öldürme mi? (öyleyse mermi kamerası her durumda açılır)
            bool finalKill = false;
            if (didHit && MissionManager.Instance)
            {
                EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy)
                {
                    float predicted = BodyPartTag.Damage(damage, BodyPartTag.Of(hit.collider), enemy, bullet.headshotMultiplier);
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
            fpsController.AddFovKick(isScoped ? ScopeFov * 0.05f : fireFovKick);
        }
        if (cameraRecoilScript)
        {
            // Dürbünde tepme ve sarsıntı zooma göre küçülür: hedef görüntüden çıkmaz
            cameraRecoilScript.FireRecoil(fpsController ? fpsController.StanceRecoilMultiplier : 1f, isScoped ? ScopeFov : 0f);
            float baseFov = fpsController ? fpsController.fov : 60f;
            cameraRecoilScript.AddShake(isScoped ? fireShake * Mathf.Sqrt(ScopeFov / Mathf.Max(1f, baseFov)) : fireShake);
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

    const float CrosshairMin = 24f, CrosshairMax = 40f;

    /// <summary>
    /// Kalça nişangâhı küçük kalır (24-40 px): sapma arttıkça hafifçe açılır ama ekranı kaplamaz.
    /// Koşarken silah zaten nişanda değildir; nişangâh solar.
    /// </summary>
    void UpdateCrosshairSpread()
    {
        if (!crosshairScript) return;
        float size = Mathf.Lerp(CrosshairMin, CrosshairMax, Mathf.InverseLerp(2f, 9f, CurrentSpread));
        crosshairScript.restingSize = size;
        crosshairScript.maxSize = CrosshairMax + 10f;
        crosshairScript.shootExpansion = 10f;
        crosshairScript.speedMultiplier = 0f;   // hareket artık sapmanın içinde
        crosshairScript.jumpMultiplier = 0f;
    }

    void FadeCrosshair()
    {
        if (!crosshairGroup && crosshairScript) crosshairScript.TryGetComponent(out crosshairGroup);
        if (!crosshairGroup) return;
        float target = fpsController && fpsController.IsSprinting ? 0.15f : 0.9f;
        crosshairAlpha = Mathf.MoveTowards(crosshairAlpha, target, Time.unscaledDeltaTime * 5f);
        crosshairGroup.alpha = Mathf.Min(crosshairGroup.alpha, crosshairAlpha);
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
