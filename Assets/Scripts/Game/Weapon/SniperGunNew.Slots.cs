using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Silah yuvaları: 1 = tüfek, 2 = tabanca, 3 = boş el (en hızlı koşu). Tekerlek de sırayla geçer
/// (nişan alırken tekerlek dürbünü yakınlaştırır). Eldekinin ağırlığı yürüme ve koşma hızını belirler.
/// </summary>
public partial class SniperGunNew
{
    [SerializeField] KeyCode handsKey = KeyCode.Alpha3;

    const float SidearmWeight = 1f;
    bool handsWanted;                  // boş el seçildi
    float handsBlend;                  // 0 = silah elde, 1 = silah tamamen indirildi
    float nextScrollSwitch, switchedAt = -99f;

    bool RifleReady => !handsWanted && handsBlend <= 0f && !sidearmWanted && switchBlend <= 0f;

    /// <summary>Taşınan tüfeğin kimliği.</summary>
    public string RifleId => weaponItem != null ? weaponItem.id : "rifle_m40";
    /// <summary>Etkin yuva: 1 tüfek, 2 tabanca, 3 boş el.</summary>
    public int ActiveSlot => handsWanted ? 3 : sidearmWanted ? 2 : 1;
    /// <summary>Elde silah yok mu?</summary>
    public bool HandsFree => handsWanted;
    /// <summary>Az önce silah değiştirildi mi (HUD yuvaları gösterir)?</summary>
    public bool JustSwitched => Time.unscaledTime - switchedAt < 2f;

    /// <summary>Yuvadaki silahın adı; boşsa null.</summary>
    public string SlotName(int slot) => slot == 1 ? WeaponName : slot == 2 ? (sidearm ? SidearmTitle : null) : "Boş el";

    /// <summary>Eldeki yükün hız çarpanları oyuncuya bildirilir.</summary>
    void ApplyLoad()
    {
        if (!fpsController) return;
        if (handsWanted) fpsController.SetLoad(1.12f, 1.25f);
        else
        {
            float kg = sidearmWanted ? SidearmWeight : weaponItem != null ? weaponItem.weight : Armory.ReferenceWeight;
            fpsController.SetLoad(Armory.WalkFactor(kg), Armory.SprintFactor(kg));
        }
    }

    /// <summary>Tüfeğe göre tepme şiddeti (bölüm başında bir kez).</summary>
    void ApplyRecoil()
    {
        if (cameraRecoilScript)
        {
            cameraRecoilScript.recoilUp *= recoilMultiplier;
            cameraRecoilScript.recoilSide *= recoilMultiplier;
            cameraRecoilScript.recoilRoll *= recoilMultiplier;
        }
        if (fpsController)
        {
            fpsController.recoilX *= recoilMultiplier;
            fpsController.recoilKickback *= recoilMultiplier;
        }
    }

    /// <summary>Seçili tüfeğin (weaponItem) modelini, ellerini, sürgüsünü ve alevini kurar.</summary>
    void BuildRifle()
    {
        // Her silahın kendi modeli var; bulunamazsa sahnedeki eski M40 + ekler
        model = WeaponModels.Attach(transform, RifleId);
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
        if (wantSuppressor && style != WeaponStyle.Crossbow && !IntegralSuppressor) AttachSuppressor();
        ammoInMag = magazineSize;

        if (model != null && model.Rig) bolt = WeaponBolt.CreateStraight(transform, model.Rig);
        else if (hasGunFrame && style != WeaponStyle.Crossbow) bolt = WeaponBolt.Create(transform, gunFrame);

        var shown = new List<Renderer>(GetComponentsInChildren<Renderer>(true));
        BuildMuzzleFlash();   // listeden sonra: alevi dürbün gizleme döngüsü açıp kapatmasın

        // Yeni modellerin rengi kendi dokusunda: ustalık kaplaması ya da silahın kendi boya alanları boyanır
        if (model != null)
        {
            string[] paint = weaponItem != null ? weaponItem.paint : null;
            if (paint != null) ModelLibrary.Tint(model.Root.gameObject, weaponTint, paint);
            else if (hasCamo) ModelLibrary.Tint(model.Root.gameObject, weaponTint * CamoBoost, "");

            // Silahı tutan eller (ustalık kaplamasından sonra eklenir, boyanmasın)
            hands = WeaponHands.Attach(model.Root, transform.parent, RifleId, SleeveColor, model.Rig);
            if (hands != null)
            {
                if (bolt) hands.SetBolt(model.Root.InverseTransformPoint(bolt.Knob), bolt.Straight);
                shown.AddRange(hands.Renderers);
            }
        }
        else if (weaponTint != Color.white) ModelLibrary.Tint(gameObject, weaponTint, "");

        gunRenderers = shown.ToArray();
    }

    /// <summary>Yuvaya geç: 1 tüfek, 2 tabanca, 3 boş el.</summary>
    public void SelectSlot(int slot)
    {
        if (slot == ActiveSlot || slot < 1 || slot > 3 || (slot == 2 && !sidearm)) return;
        switchedAt = Time.unscaledTime;
        bool fromHands = handsWanted;
        handsWanted = slot == 3;
        if (handsWanted)
        {
            // Yarım kalan şarjör değişimi iptal olur
            reloading = false;
            autoReloadTimer = sidearmReload = 0f;
        }
        else if (sidearmWanted != (slot == 2)) { DrawSidearm(slot == 2); return; }
        else if (fromHands && slot == 1) WakeRifle();
        Sfx.Play2D(Sfx.Pouch, 0.5f, handsWanted ? 0.85f : 0.95f);
    }

    /// <summary>Tüfek yeniden ele alınıyor: hemen ateşlenmesin; şarjörü boşsa kendiliğinden doldurulsun.</summary>
    void WakeRifle()
    {
        nextFireTime = Mathf.Max(nextFireTime, Time.time + SwitchTime);
        if (ammoInMag == 0) autoReloadTimer = SwitchTime + 0.1f;
        if (model != null && model.Rig) Sfx.Play2D(model.Rig.equip, 0.45f);
    }

    /// <summary>Tuşlar ve tekerlek (yalnızca nişan almıyorken).</summary>
    void HandleSlots(bool cinematic, float dtU)
    {
        if (!cinematic)
        {
            if (Input.GetKeyDown(rifleKey)) SelectSlot(1);
            else if (Input.GetKeyDown(sidearmKey)) SelectSlot(2);
            else if (Input.GetKeyDown(handsKey)) SelectSlot(3);
            else if (Pad.SwitchWeapon) SelectSlot(ActiveSlot == 1 && sidearm ? 2 : 1);
            else if (Pad.Holster) SelectSlot(ActiveSlot == 3 ? 1 : 3);
            else if (!Input.GetMouseButton(1) && !isScoped) ScrollSlots(Input.mouseScrollDelta.y);
        }
        if (handsBlend >= 1f) switchBlend = sidearmWanted ? 1f : 0f;     // ikisi de görünmüyor: doğrudan istenen silah kalkar
        handsBlend = Mathf.MoveTowards(handsBlend, handsWanted ? 1f : 0f, dtU / (SwitchTime * 0.7f));
        ApplyLoad();
    }

    /// <summary>Tekerlek aşağı: sonraki silah, yukarı: önceki. Hızlı tekerlek yuva atlamasın diye kısa bekleme.</summary>
    void ScrollSlots(float scroll)
    {
        if (Mathf.Abs(scroll) < 0.1f || Time.unscaledTime < nextScrollSwitch) return;
        nextScrollSwitch = Time.unscaledTime + 0.18f;
        int step = scroll < 0f ? 1 : 2, slot = (ActiveSlot - 1 + step) % 3 + 1;
        if (slot == 2 && !sidearm) slot = (slot - 1 + step) % 3 + 1;
        SelectSlot(slot);
    }
}
