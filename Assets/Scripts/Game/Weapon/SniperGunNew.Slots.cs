using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Silah yuvaları: 1 = tüfek, 2 = tabanca, 3 = ikinci tüfek (cephanelikten). Tekerlek de sırayla geçer
/// (nişan alırken tekerlek dürbünü yakınlaştırır). İki tüfeğin modeli bölüm başında kurulur, geçişte
/// yalnızca biri açılır; her birinin mermisi ve yakınlaştırması kendinde kalır.
/// </summary>
public partial class SniperGunNew
{
    [SerializeField] KeyCode secondRifleKey = KeyCode.Alpha3;

    /// <summary>Kurulmuş bir tüfek: görünen her şeyi ve o anki mermisi.</summary>
    class Rifle
    {
        public Loadout loadout;
        public Transform holder;
        public WeaponModels model;
        public WeaponHands hands;
        public WeaponBolt bolt;
        public MuzzleFlash flash;
        public Renderer[] renderers;
        public WeaponAttachments.GunFrame frame;
        public bool suppressor;
        public Vector3 muzzle, sight;      // tüfek nesnesinin uzayında
        public int ammo, reserve, zoom;
    }

    /// <summary>Donanım uygulanmadan önceki değerler: tüfek değişince buradan yeniden hesaplanır.</summary>
    struct BaseStats
    {
        public float bulletSpeed, windEffect, gravity, gunshotNoise, suppressedNoise, settleTime, quickSpread;
        public float focusDuration, focusRecovery, recoilUp, recoilSide, recoilRoll, recoilX, recoilKickback;
    }

    readonly Rifle[] rifles = new Rifle[2];
    int rifleIndex, rifleWanted;
    float rifleSwap;                   // 0 = elde, 1 = tamamen indirildi (tüfekten tüfeğe geçerken)
    float nextScrollSwitch, switchedAt = -99f;
    BaseStats? baseStats;
    Vector3 baseMuzzle, baseSight;

    bool RifleReady => !sidearmWanted && switchBlend <= 0f && rifleSwap <= 0f && rifleWanted == rifleIndex;

    /// <summary>Elde olan (tabanca çekiliyse en son kullanılan) tüfeğin kimliği.</summary>
    public string RifleId => weaponItem != null ? weaponItem.id : "rifle_m40";
    /// <summary>Etkin yuva: 1 tüfek, 2 tabanca, 3 ikinci tüfek.</summary>
    public int ActiveSlot => sidearmWanted ? 2 : rifleWanted == 1 ? 3 : 1;
    public bool HasSecondRifle => rifles[1] != null;
    /// <summary>Az önce silah değiştirildi mi (HUD yuvaları gösterir)?</summary>
    public bool JustSwitched => Time.unscaledTime - switchedAt < 2f;

    /// <summary>Yuvadaki silahın adı; boşsa null.</summary>
    public string SlotName(int slot)
    {
        if (slot == 2) return sidearm ? SidearmTitle : null;
        Rifle r = rifles[slot == 3 ? 1 : 0];
        return r != null && r.loadout.weapon != null ? r.loadout.weapon.name : null;
    }

    void RestoreBaseStats()
    {
        if (baseStats == null)
        {
            var b = new BaseStats
            {
                bulletSpeed = bulletSpeed, windEffect = windEffect, gravity = gravity,
                gunshotNoise = gunshotNoiseRadius, suppressedNoise = suppressedNoiseRadius,
                settleTime = scopeSettleTime, quickSpread = quickScopeSpread,
                focusDuration = focusDuration, focusRecovery = focusRecovery
            };
            if (cameraRecoilScript) { b.recoilUp = cameraRecoilScript.recoilUp; b.recoilSide = cameraRecoilScript.recoilSide; b.recoilRoll = cameraRecoilScript.recoilRoll; }
            if (fpsController) { b.recoilX = fpsController.recoilX; b.recoilKickback = fpsController.recoilKickback; }
            baseStats = b;
            return;
        }
        BaseStats s = baseStats.Value;
        bulletSpeed = s.bulletSpeed;
        windEffect = s.windEffect;
        gravity = s.gravity;
        gunshotNoiseRadius = s.gunshotNoise;
        suppressedNoiseRadius = s.suppressedNoise;
        scopeSettleTime = s.settleTime;
        quickScopeSpread = s.quickSpread;
        focusDuration = s.focusDuration;
        focusRecovery = s.focusRecovery;
        recoilMultiplier = 1f;
        penetration = 0f;
        weaponTint = Color.white;
        HasSuppressor = false;
    }

    /// <summary>Tüfeğe göre tepme şiddeti (taban değerden hesaplanır, üst üste binmez).</summary>
    void ApplyRecoil()
    {
        if (baseStats == null) return;
        BaseStats s = baseStats.Value;
        if (cameraRecoilScript)
        {
            cameraRecoilScript.recoilUp = s.recoilUp * recoilMultiplier;
            cameraRecoilScript.recoilSide = s.recoilSide * recoilMultiplier;
            cameraRecoilScript.recoilRoll = s.recoilRoll * recoilMultiplier;
        }
        if (fpsController)
        {
            fpsController.recoilX = s.recoilX * recoilMultiplier;
            fpsController.recoilKickback = s.recoilKickback * recoilMultiplier;
        }
    }

    void BuildRifles(Loadout primary)
    {
        if (muzzlePoint) baseMuzzle = transform.InverseTransformPoint(muzzlePoint.position);
        if (sightPoint) baseSight = transform.InverseTransformPoint(sightPoint.position);

        string second = Progression.SecondWeaponId;
        if (second != null && (primary.weapon == null || second != primary.weapon.id))
        {
            Loadout l = Progression.Current(second);
            ApplyLoadout(l);
            rifles[1] = BuildRifle(l);
            if (rifles[1] != null) { Store(rifles[1]); rifles[1].holder.gameObject.SetActive(false); }
            ApplyLoadout(primary);
        }
        rifles[0] = BuildRifle(primary);
        rifleIndex = rifleWanted = 0;
    }

    /// <summary>Uygulanmış donanımın (weaponItem) modelini, ellerini, sürgüsünü ve alevini kurar.</summary>
    Rifle BuildRifle(Loadout l)
    {
        var r = new Rifle { loadout = l };
        r.holder = new GameObject("Rifle_" + RifleId) { layer = gameObject.layer }.transform;
        r.holder.SetParent(transform, false);
        if (muzzlePoint) muzzlePoint.position = transform.TransformPoint(baseMuzzle);
        if (sightPoint) sightPoint.position = transform.TransformPoint(baseSight);
        hasGunFrame = hasPort = false;
        bolt = null;
        hands = null;

        // Her silahın kendi modeli var; bulunamazsa sahnedeki eski M40 + ekler
        model = WeaponModels.Attach(r.holder, RifleId);
        Transform body = r.holder;
        if (model != null)
        {
            foreach (Renderer old in GetComponents<Renderer>()) old.enabled = false;
            if (muzzlePoint) muzzlePoint.position = model.Muzzle;
            if (sightPoint) sightPoint.position = model.Sight;
            gunFrame = model.Frame;
            hasGunFrame = true;
        }
        else if (muzzlePoint && playerCamera)
        {
            body = transform;
            Transform cam = playerCamera.transform;
            // Yerleşim tüfek modelinin kendisinden ölçülür (namlu ekseni + ucu), kamera yönünden değil.
            if (!WeaponAttachments.Measure(transform, cam.forward, cam.up, out gunFrame))
                gunFrame = WeaponAttachments.Fallback(muzzlePoint.position, cam.forward, cam.up);
            hasGunFrame = true;
            if (style != WeaponStyle.BoltAction || wantSuppressor)
            {
                float shift = WeaponAttachments.Build(transform, gunFrame, weaponItem);
                if (gunFrame.measured || shift > 0f) muzzlePoint.position = gunFrame.tip + gunFrame.forward * shift;
            }
        }
        SetupEjectionPort();
        if (wantSuppressor && style != WeaponStyle.Crossbow) AttachSuppressor();
        ammoInMag = magazineSize;

        if (hasGunFrame && style != WeaponStyle.Crossbow) bolt = WeaponBolt.Create(body, gunFrame);

        var shown = new List<Renderer>(body.GetComponentsInChildren<Renderer>(true));
        BuildMuzzleFlash(body);   // listeden sonra: alevi dürbün gizleme döngüsü açıp kapatmasın

        // Yeni modellerin rengi kendi dokusunda: ustalık kaplaması ya da silahın kendi boya alanları boyanır
        if (model != null)
        {
            string[] paint = weaponItem != null ? weaponItem.paint : null;
            if (paint != null) ModelLibrary.Tint(model.Root.gameObject, weaponTint, paint);
            else if (hasCamo) ModelLibrary.Tint(model.Root.gameObject, weaponTint * CamoBoost, "");

            // Silahı tutan eller (ustalık kaplamasından sonra eklenir, boyanmasın)
            hands = WeaponHands.Attach(model.Root, transform.parent, RifleId, SleeveColor);
            if (hands != null)
            {
                if (bolt) hands.SetBolt(model.Root.InverseTransformPoint(bolt.Knob));
                shown.AddRange(hands.Renderers);
            }
        }
        else if (weaponTint != Color.white) ModelLibrary.Tint(gameObject, weaponTint, "");

        gunRenderers = shown.ToArray();
        r.model = model;
        r.hands = hands;
        r.bolt = bolt;
        r.flash = flash;
        r.renderers = gunRenderers;
        r.frame = gunFrame;
        r.suppressor = HasSuppressor;
        if (muzzlePoint) r.muzzle = transform.InverseTransformPoint(muzzlePoint.position);
        if (sightPoint) r.sight = transform.InverseTransformPoint(sightPoint.position);
        r.zoom = -1;
        return r;
    }

    void Store(Rifle r)
    {
        r.ammo = ammoInMag;
        r.reserve = reserveAmmo;
        r.zoom = zoomIndex;
    }

    /// <summary>Kurulu tüfeği ele alır: değerleri, modeli ve kaldığı mermi sayısı.</summary>
    void ActivateRifle(int index)
    {
        if (index == rifleIndex || rifles[index] == null) return;
        Rifle old = rifles[rifleIndex], r = rifles[index];
        Store(old);
        CancelInvoke(nameof(EjectCasing));
        old.holder.gameObject.SetActive(false);
        r.holder.gameObject.SetActive(true);
        rifleIndex = index;

        ApplyLoadout(r.loadout);
        HasSuppressor = r.suppressor;
        if (r.suppressor) bulletSpeed *= suppressorVelocityFactor;
        ApplyRecoil();
        if (fpsController) fpsController.BipodAvailable = style == WeaponStyle.HeavyPenetrator;
        model = r.model;
        hands = r.hands;
        bolt = r.bolt;
        flash = r.flash;
        gunRenderers = r.renderers;
        gunFrame = r.frame;
        if (muzzlePoint) muzzlePoint.position = transform.TransformPoint(r.muzzle);
        if (sightPoint) sightPoint.position = transform.TransformPoint(r.sight);
        hasPort = false;
        SetupEjectionPort();
        ammoInMag = r.ammo;
        reserveAmmo = r.reserve;
        zoomIndex = r.zoom;

        // Eski tüfeğin yarım kalan işleri yenisine geçmesin
        reloading = false;
        autoReloadTimer = 0f;
        boltSoundPlayed = true;
        handClock = 99f;
        aimProgress = 0f;
        reloadPos = reloadRot = Vector3.zero;
        nextFireTime = Time.time + 0.1f;
        if (ammoInMag == 0) autoReloadTimer = SwitchTime + 0.1f;
    }

    /// <summary>Yuvaya geç: 1 tüfek, 2 tabanca, 3 ikinci tüfek. Boş yuvada bir şey olmaz.</summary>
    public void SelectSlot(int slot)
    {
        if (slot == ActiveSlot) return;
        if (slot == 3 && !HasSecondRifle)
        {
            Sfx.PlayUI(Sfx.DryFire, 0.4f);
            MissionUI.Announce("<size=24>3. yuva boş: cephanelikten ikinci bir tüfek al</size>");
            return;
        }
        if (slot == 2 && !sidearm) return;
        switchedAt = Time.unscaledTime;
        if (slot == 2) { DrawSidearm(true); return; }

        rifleWanted = slot == 3 ? 1 : 0;
        reloading = false;
        autoReloadTimer = 0f;
        if (sidearmWanted) DrawSidearm(false);
        else Sfx.Play2D(Sfx.Pouch, 0.5f, 0.95f);
    }

    /// <summary>Tuşlar ve tekerlek (yalnızca nişan almıyorken).</summary>
    void HandleSlots(bool cinematic, float dtU)
    {
        if (!cinematic)
        {
            if (Input.GetKeyDown(rifleKey)) SelectSlot(1);
            else if (Input.GetKeyDown(sidearmKey)) SelectSlot(2);
            else if (Input.GetKeyDown(secondRifleKey)) SelectSlot(3);
            else if (!Input.GetMouseButton(1) && !isScoped) ScrollSlots(Input.mouseScrollDelta.y);
        }

        if (rifleWanted == rifleIndex) rifleSwap = Mathf.MoveTowards(rifleSwap, 0f, dtU / (SwitchTime * 0.6f));
        else if (RifleStowed) ActivateRifle(rifleWanted);      // tabanca eldeyken tüfek zaten görünmüyor
        else
        {
            rifleSwap = Mathf.MoveTowards(rifleSwap, 1f, dtU / (SwitchTime * 0.6f));
            if (rifleSwap >= 1f) ActivateRifle(rifleWanted);
        }
    }

    /// <summary>Tekerlek aşağı: sonraki silah, yukarı: önceki. Hızlı tekerlek yuva atlamasın diye kısa bekleme.</summary>
    void ScrollSlots(float scroll)
    {
        if (Mathf.Abs(scroll) < 0.1f || Time.unscaledTime < nextScrollSwitch) return;
        nextScrollSwitch = Time.unscaledTime + 0.18f;
        int count = HasSecondRifle ? 3 : 2;
        SelectSlot((ActiveSlot - 1 + (scroll < 0f ? 1 : count - 1)) % count + 1);
    }
}
