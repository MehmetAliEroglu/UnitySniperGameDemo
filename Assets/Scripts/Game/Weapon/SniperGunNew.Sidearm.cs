using UnityEngine;

/// <summary>
/// Tabanca (2. yuva). Düşman yaklaşınca tüfeğin yavaş sürgüsüne takılmadan
/// kendini savunmak için: hızlı ateş, düşük hasar, kısa menzil. Sağ tık gezle nişan aldırır.
/// </summary>
public partial class SniperGunNew
{
    [Header("Tabanca")]
    [SerializeField] KeyCode rifleKey = KeyCode.Alpha1;
    [SerializeField] KeyCode sidearmKey = KeyCode.Alpha2;
    [SerializeField] float sidearmDamage = 40f;
    [SerializeField] float sidearmHeadMultiplier = 2.5f;
    [SerializeField] float sidearmVelocity = 340f;
    [SerializeField] float sidearmCooldown = 0.16f;
    [SerializeField] float sidearmReloadTime = 1.5f;
    [SerializeField] int sidearmMagazine = 12;
    [SerializeField] int sidearmReserve = 36;
    [SerializeField] float sidearmNoiseRadius = 110f;

    const string SidearmModel = "Weapons/weapon_pistol";
    const float SlideTravel = 0.035f, SlideTime = 0.09f;
    const string SidearmTitle = "Muhafız 9 mm";
    const float SwitchTime = 0.32f;
    static readonly Vector3 SidearmHip = new Vector3(0.16f, -0.115f, 0.6f);

    Transform sidearm, sidearmHolder;
    Renderer[] sidearmRenderers;
    MuzzleFlash sidearmFlash;
    bool sidearmWanted, sidearmAiming;
    float switchBlend;                 // 0 = tüfek elde, 1 = tabanca elde
    int sidearmAmmo;
    float sidearmSight;                // arpacığın namlu ekseninden yüksekliği (nişanda ekran ortasına gelir)
    float sidearmNextFire, sidearmReload, sidearmKick, sidearmAimBlend;
    bool sidearmMagIn;

    /// <summary>Tabanca elde mi (ya da ele alınıyor mu)?</summary>
    public bool SidearmDrawn => sidearmWanted && !handsWanted;
    /// <summary>Tüfek tamamen indirildi: çizilmez.</summary>
    bool RifleStowed => switchBlend >= 0.5f;

    // ---- HUD: eldeki silahın değerleri ----
    public string ActiveName => handsWanted ? "Boş el" : sidearmWanted ? SidearmTitle : WeaponName;
    public int ActiveAmmo => sidearmWanted ? sidearmAmmo : AmmoInMagazine;
    public int ActiveReserve => infiniteReserve ? 999 : sidearmWanted ? sidearmReserve : ReserveAmmo;
    public bool ActiveReloading => sidearmWanted ? sidearmReload > 0f : IsReloading;
    public float ActiveReloadProgress => sidearmWanted ? 1f - sidearmReload / Mathf.Max(0.01f, sidearmReloadTime) : ReloadProgress;

    void BuildSidearm()
    {
        if (!playerCamera || !transform.parent) return;
        GameObject prefab = ModelLibrary.Load(SidearmModel);
        if (!prefab) return;
        // Kök namlu ağzında; +Z namlunun baktığı yön
        sidearm = new GameObject("Sidearm").transform;
        Transform body = Instantiate(prefab, sidearm).transform;
        body.localPosition -= GunModels.Measure(sidearm).tip;
        foreach (Transform t in sidearm.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = gameObject.layer;
            if (t.name == "slide") { slide = t; slideRest = sidearm.InverseTransformPoint(t.position); }
            else if (t.name == "mag") { mag = t; magRest = sidearm.InverseTransformPoint(t.position); }
        }
        // Silah tutucusunun ölçeği eksenlere göre farklı: araya ölçeği sıfırlayan nesne girer
        sidearmHolder = new GameObject("SidearmHolder").transform;
        sidearmHolder.SetParent(transform.parent, false);
        Vector3 s = transform.parent.lossyScale;
        sidearmHolder.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        sidearm.SetParent(sidearmHolder, false);
        sidearmSight = GunModels.TopAt(sidearm, -0.04f, 0f);   // eller ve alevden önce: ölçüye girmesinler
        sidearmHands = WeaponHands.Attach(sidearm, transform.parent, WeaponHands.Sidearm, SleeveColor);
        sidearmRenderers = sidearm.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in sidearmRenderers)
        {
            r.enabled = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        sidearmFlash = MuzzleFlash.Create(sidearm, sidearm.position, sidearm.forward, sidearm.up);
        sidearmAmmo = sidearmMagazine;
        PoseSidearm(0f);
        if (fpsController) fpsController.WeaponPosed += PoseSidearmLate;
    }

    /// <summary>Silah değiştir. drawn: tabanca ele alınsın.</summary>
    public void DrawSidearm(bool drawn)
    {
        if (!sidearm || (sidearmWanted == drawn && !handsWanted)) return;
        sidearmWanted = drawn;
        handsWanted = false;
        if (drawn)
        {
            // Yarım kalan şarjör değişimi iptal olur (tüfeğe dönünce baştan)
            reloading = false;
            autoReloadTimer = 0f;
        }
        else
        {
            sidearmReload = 0f;
            WakeRifle();
        }
        Sfx.Play2D(Sfx.Pouch, 0.5f, drawn ? 1.15f : 0.95f);
    }

    /// <summary>Her karede: silah değiştirme, tabancanın ateşi, şarjörü ve duruşu.</summary>
    void UpdateSidearm(bool cinematic, float dtU)
    {
        if (!sidearm) return;
        switchBlend = Mathf.MoveTowards(switchBlend, sidearmWanted ? 1f : 0f, dtU / SwitchTime);
        bool shown = RifleStowed && handsBlend < 1f && !cinematic;
        foreach (Renderer r in sidearmRenderers) if (r.enabled != shown) r.enabled = shown;

        bool ready = SidearmDrawn && handsBlend <= 0f && switchBlend >= 1f && !cinematic;
        sidearmAiming = ready && sidearmReload <= 0f && (Input.GetMouseButton(1) || Pad.Aim);

        if (sidearmReload > 0f)
        {
            sidearmReload -= Time.deltaTime;
            if (!sidearmMagIn && ActiveReloadProgress > 0.46f)
            {
                sidearmMagIn = true;
                Sfx.Play2D(Sfx.MagIn, 0.7f, 1.2f);
            }
            if (sidearmReload <= 0f)
            {
                int need = sidearmMagazine - sidearmAmmo;
                int take = infiniteReserve ? need : Mathf.Min(need, sidearmReserve);
                sidearmAmmo += take;
                if (!infiniteReserve) sidearmReserve -= take;
            }
        }
        else if (ready)
        {
            if (Input.GetKeyDown(reloadKey) || Pad.Reload) ReloadSidearm();
            else if ((Input.GetMouseButtonDown(0) || Pad.Fire) && Time.time >= sidearmNextFire)
            {
                sidearmNextFire = Time.time + sidearmCooldown;
                if (sidearmAmmo > 0) FireSidearm();
                else
                {
                    Sfx.Play2D(Sfx.DryFire, 0.7f, 1.15f);
                    ReloadSidearm();
                }
            }
        }
        if (!fpsController) PoseSidearm(dtU);
    }

    // Tabancanın yeri kamera ve silah tutucusu yerine konduktan SONRA hesaplanır. Önce hesaplanınca A/D'ye
    // basıldığı karede eski duruşa göre çiziliyor, bir an yana sıçrıyordu.
    void PoseSidearmLate()
    {
        if (sidearm && sidearmHolder) PoseSidearm(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
    }

    void OnDestroy()
    {
        if (fpsController) fpsController.WeaponPosed -= PoseSidearmLate;
    }

    void ReloadSidearm()
    {
        if (!SidearmDrawn || sidearmReload > 0f || sidearmAmmo >= sidearmMagazine || (!infiniteReserve && sidearmReserve <= 0)) return;
        sidearmReload = sidearmReloadTime;
        sidearmMagIn = false;
        Sfx.Play2D(Sfx.MagOut, 0.65f, 1.2f);
    }

    float SidearmSpread()
    {
        float spread = Mathf.Lerp(1.6f, 0.5f, sidearmAimBlend) + sidearmKick * 1.2f;
        if (fpsController)
        {
            spread *= fpsController.StanceSpreadMultiplier;
            Vector3 v = fpsController.Velocity; v.y = 0f;
            spread += Mathf.Clamp01(v.magnitude / 6f) * 1.2f;
            if (!fpsController.IsGrounded) spread += 2f;
        }
        return spread;
    }

    void FireSidearm()
    {
        Pad.Rumble(0.25f, 0.5f, 0.1f);
        sidearmAmmo--;
        slideClock = 0f;
        Sfx.Play2D(Sfx.SemiAutoShot, 0.8f, Random.Range(1.28f, 1.36f));
        if (sidearmFlash) sidearmFlash.Play(0.55f, true, false);

        Transform cam = playerCamera.transform;
        Vector3 muzzle = sidearm.position;
        Collider[] own = fpsController ? fpsController.OwnColliders : null;
        int mask = hitMask & ~IgnoreRaycastLayerMask;
        // Yakın mesafe silahı: 25 m'ye sıfırlı
        Vector3 direction = (cam.position + cam.forward * 25f - muzzle).normalized;
        direction = Quaternion.AngleAxis(-Mathf.Atan(0.5f * gravity * 25f / (sidearmVelocity * sidearmVelocity)) * Mathf.Rad2Deg, cam.right) * direction;
        Vector2 r = Random.insideUnitCircle * Mathf.Tan(SidearmSpread() * Mathf.Deg2Rad);
        direction = (direction + cam.right * r.x + cam.up * r.y).normalized;

        if (bulletPrefab)
        {
            Physics.SyncTransforms();
            GameObject go = Instantiate(bulletPrefab, muzzle, Quaternion.LookRotation(direction));
            Bullet bullet = go.GetComponent<Bullet>();
            if (!bullet) bullet = go.AddComponent<Bullet>();
            bullet.Initialize(sidearmDamage, 250f, impactVFX, bulletHolePrefab, mask);
            bullet.ammo = "pistol";
            bullet.gravity = gravity;
            bullet.windEffect = windEffect;
            bullet.headshotMultiplier = sidearmHeadMultiplier;
            bullet.Launch(direction * sidearmVelocity, own);
            bullet.SweepFrom(cam.position);
        }
        GameEvents.RaiseShotFired(muzzle);
        GameEvents.RaiseGunshotNoise(muzzle, sidearmNoiseRadius * SoundMasking.NoiseFactor);

        sidearmKick = Mathf.Min(1.5f, sidearmKick + 0.6f);
        if (crosshairScript) crosshairScript.FireExpand();
        if (cameraRecoilScript)
        {
            cameraRecoilScript.FireRecoil(0.3f / Mathf.Max(0.1f, recoilMultiplier));
            cameraRecoilScript.AddShake(0.12f);
        }
        if (sidearmAmmo == 0) Invoke(nameof(ReloadSidearm), 0.25f);
    }

    void PoseSidearm(float dtU)
    {
        sidearmKick = Mathf.MoveTowards(sidearmKick, 0f, dtU * 4.5f);
        sidearmAimBlend = Mathf.MoveTowards(sidearmAimBlend, sidearmAiming ? 1f : 0f, dtU / 0.14f);
        float aim = Smooth(sidearmAimBlend);
        float lowered = Mathf.Max(1f - Smooth(Mathf.Clamp01(switchBlend * 2f - 1f)), Smooth(handsBlend));
        float p = sidearmReload > 0f ? ActiveReloadProgress : 0f;
        float tilt = sidearmReload > 0f ? Smooth(Mathf.Clamp01(p / 0.2f)) * (1f - Smooth(Mathf.Clamp01((p - 0.72f) / 0.28f))) : 0f;

        Vector3 pos = Vector3.Lerp(SidearmHip, new Vector3(0f, -sidearmSight, 0.56f), aim);
        pos += new Vector3(-0.03f * tilt, -0.4f * lowered + 0.075f * tilt, -0.05f * sidearmKick);   // şarjör değişirken silah göz önünde
        pos.y += 0.02f * Bump(p, 0.55f, 0.08f);
        Quaternion rot = Quaternion.Euler(-9f * sidearmKick * Mathf.Lerp(1f, 0.55f, aim) + 40f * lowered - 12f * tilt, 0f, 32f * tilt);

        // Konum kamera eksenlerinde, metre olarak (kameranın ölçeği 1 değil: TransformPoint kullanma); silah tutucunun salınımı (yürüme, nefes, tepme) ortalamasına göre eklenir
        Transform cam = playerCamera.transform;
        Vector3 holder = Quaternion.Inverse(cam.rotation) * (sidearmHolder.position - cam.position);
        sidearmRest = sidearmRestSet ? Vector3.Lerp(sidearmRest, holder, 1f - Mathf.Exp(-1.5f * dtU)) : holder;
        sidearmRestSet = true;
        Vector3 sway = Vector3.ClampMagnitude(holder - sidearmRest, 0.05f) * Mathf.Lerp(0.6f, 0.12f, aim);
        sidearm.SetPositionAndRotation(cam.position + cam.rotation * (pos + sway), cam.rotation * rot);
        PoseSidearmParts(dtU);
    }

    Transform slide, mag;
    Vector3 slideRest, magRest;
    float slideClock = 99f;
    WeaponHands sidearmHands;

    /// <summary>Kızak atışta geri teper, şarjör boşsa açık kalır; şarjör sol elle birlikte iner ve takılır.</summary>
    void PoseSidearmParts(float dtU)
    {
        slideClock += dtU * Mathf.Max(0.05f, Time.timeScale);
        float p = sidearmReload > 0f ? ActiveReloadProgress : 0f;
        if (slide)
        {
            float back = Mathf.Sin(Mathf.Clamp01(slideClock / SlideTime) * Mathf.PI);
            if (sidearmAmmo == 0 && slideClock > SlideTime * 0.5f && p < 0.72f) back = 1f;
            slide.position = sidearm.TransformPoint(slideRest + Vector3.back * (SlideTravel * back));
        }
        if (mag) mag.position = sidearm.TransformPoint(magRest + new Vector3(-0.07f, -0.24f, -0.12f) * WeaponHands.MagazineAway(p));
        if (sidearmHands != null)
        {
            // Kalçadan tek el; nişan alırken ve şarjör değiştirirken iki el
            float reload = Smooth(Mathf.Clamp01(p / 0.1f)) * (1f - Smooth(Mathf.Clamp01((p - 0.72f) / 0.2f)));
            sidearmHands.Tick(sidearmReload > 0f, p, float.NaN, 0f, Mathf.Max(Smooth(sidearmAimBlend), reload));
        }
    }

    bool sidearmRestSet;
    Vector3 sidearmRest;
}
