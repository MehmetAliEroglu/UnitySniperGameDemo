using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Her tüfeğin kendi 3D modeli (Resources/Models/Weapons). Sahnedeki "M40A3 Rifle (2)" boş bir taşıyıcıdır
/// (eski hazır model projeden çıkarıldı); seçilen silahın modeli aynı yere konur, namlu ucu / nişan noktası / kovan ağzı modele göre ayarlanır.
/// Model bulunamazsa null döner.
/// Modeller ArtSource/Weapons/build_weapons.py ile üretilir; aşağıdaki noktalar oradaki tasarımla aynıdır.
/// </summary>
public class WeaponModels
{
    /// <summary>Model uzayında noktalar (metre; x sağ, y yukarı, z ileri).</summary>
    class Spec
    {
        public string model;
        public Vector3 muzzle, sight, port;
        public float canZ;          // susturucunun takıldığı yer (varsa fren sökülür)
        public float canWidth = 1f; // susturucu kalınlığı
        public string pack;         // Models/Guns paketinden (bu durumda boyu length'e getirilir)
        public float length;
    }

    static readonly Dictionary<string, Spec> specs = new Dictionary<string, Spec>
    {
        ["rifle_m40"] = new Spec { model = "weapon_m40", muzzle = new Vector3(0f, 0.025f, 0.571f), sight = new Vector3(0f, 0.086f, -0.296f), port = new Vector3(0.020f, 0.031f, -0.105f), canZ = 0.571f },
        ["rifle_dmr"] = new Spec { model = "weapon_dmr", muzzle = new Vector3(0f, 0.028f, 0.582f), sight = new Vector3(0f, 0.100f, -0.304f), port = new Vector3(0.020f, 0.030f, -0.043f), canZ = 0.527f },
        ["rifle_338"] = new Spec { model = "weapon_338", muzzle = new Vector3(0f, 0.026f, 0.648f), sight = new Vector3(0f, 0.100f, -0.318f), port = new Vector3(0.023f, 0.032f, -0.092f), canZ = 0.545f, canWidth = 1.1f },
        ["rifle_50"] = new Spec { model = "weapon_50", muzzle = new Vector3(0f, 0.030f, 0.772f), sight = new Vector3(0f, 0.128f, -0.322f), port = new Vector3(0.032f, 0.034f, -0.077f), canZ = 0.655f, canWidth = 1.4f },
        ["rifle_crossbow"] = new Spec { model = "weapon_crossbow", muzzle = new Vector3(0f, 0.036f, 0.372f), sight = new Vector3(0f, 0.100f, -0.276f) },
        ["rifle_scout"] = new Spec { pack = "SniperRifle_6", length = 1.05f, muzzle = new Vector3(0f, 0.025f, 0.52f), sight = new Vector3(0f, 0.090f, -0.27f), port = new Vector3(0.020f, 0.031f, -0.11f), canZ = 0.52f },
        ["rifle_300"] = new Spec { pack = "SniperRifle_2", length = 1.24f, muzzle = new Vector3(0f, 0.025f, 0.70f), sight = new Vector3(0f, 0.100f, -0.27f), port = new Vector3(0.022f, 0.031f, -0.06f), canZ = 0.70f },
    };

    const float SuppressorLength = 0.2f;

    public Transform Root { get; private set; }
    /// <summary>Hareketli parçalı yeni model (Arsenal); öteki silahlarda null.</summary>
    public ArsenalRig Rig { get; private set; }
    /// <summary>Dürbünde gizlenecek çizimler (kapalı parçalar dahil; eski M40 dahil değil).</summary>
    public Renderer[] Renderers => Root.GetComponentsInChildren<Renderer>(true);
    public Vector3 Muzzle => Root.TransformPoint(muzzleLocal);
    public Vector3 Sight => Root.TransformPoint(spec.sight);
    public Vector3 Port => Root.TransformPoint(spec.port);

    Spec spec;
    Vector3 muzzleLocal;
    GameObject cocked, rest, brake;

    public static WeaponModels Attach(Transform gun, string weaponId)
    {
        if (weaponId == null) return null;
        ArsenalRig rig = null;
        GameObject prefab = null;
        Transform packed = null;
        if (specs.TryGetValue(weaponId, out Spec spec))
        {
            if (spec.pack == null) prefab = ModelLibrary.Load("Weapons/" + spec.model);
            else packed = GunModels.Create(spec.pack, spec.length, gun.gameObject.layer);   // kökü namlu ucunda
        }
        else if (rig = ArsenalRig.Load(Armory.Get(weaponId), null))
        {
            Vector3 muzzle = rig.exit.localPosition, port = rig.PartBounds(rig.bolt).center;
            spec = new Spec { muzzle = muzzle, sight = rig.eye.localPosition, port = port + new Vector3(0.028f, 0f, 0.06f), canZ = muzzle.z - 0.05f, canWidth = 1.25f };
        }
        if (!prefab && !packed && !rig) return null;

        foreach (Renderer r in gun.GetComponentsInChildren<Renderer>()) r.enabled = false;   // taşıyıcıda çizim varsa kapat

        var w = new WeaponModels { spec = spec, muzzleLocal = spec.muzzle, Rig = rig };
        w.Root = new GameObject("Model_" + weaponId).transform;
        w.Root.SetParent(gun, false);
        w.Root.localPosition = new Vector3(-0.009f, 0f, 0f);   // M40'ın namlu ekseni
        // Sahnedeki tüfek (1,4 kat geniş) ve oyuncu kamerası (2 kat yüksek) ölçekli: modeller gerçek oranında dursun
        Vector3 s = gun.lossyScale;
        w.Root.localScale = new Vector3(1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));

        if (rig) rig.transform.SetParent(w.Root, false);
        Transform m = rig ? rig.transform : packed ? packed : Object.Instantiate(prefab, w.Root).transform;
        if (packed)
        {
            packed.SetParent(w.Root, false);
            packed.localPosition = spec.muzzle;
        }
        foreach (Transform t in m.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "cocked") w.cocked = t.gameObject;
            else if (t.name == "rest") w.rest = t.gameObject;
            else if (t.name == "brake") w.brake = t.gameObject;
        }
        w.Prepare(gun.gameObject.layer);
        w.SetCocked(true);
        return w;
    }

    /// <summary>Namlu ekseni ve boy: alev, sürgü ve kovan bununla yerleşir. (Susturucu takılmadan önce okunmalı.)</summary>
    public WeaponAttachments.GunFrame Frame
    {
        get
        {
            float back = 0f;
            foreach (MeshFilter mf in Root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    back = Mathf.Min(back, Root.InverseTransformPoint(mf.transform.TransformPoint(c)).z);
                }
            }
            return new WeaponAttachments.GunFrame
            {
                tip = Muzzle, forward = Root.forward, up = Root.up, right = Root.right,
                barrelRadius = 0.011f, length = spec.muzzle.z - back, measured = true
            };
        }
    }

    /// <summary>Arbalet: kurulu (kiriş geride, ok yatakta) ya da boş (kiriş önde).</summary>
    public void SetCocked(bool value)
    {
        if (cocked && cocked.activeSelf != value) cocked.SetActive(value);
        if (rest && rest.activeSelf == value) rest.SetActive(!value);
    }

    /// <summary>Susturucuyu takar; namlu freni varsa sökülüp yerine geçer. Model yoksa false.</summary>
    public bool AttachSuppressor()
    {
        GameObject prefab = ModelLibrary.Load("Weapons/weapon_suppressor");
        if (!prefab) return false;
        if (brake) brake.SetActive(false);

        Transform can = Object.Instantiate(prefab, Root).transform;
        can.localPosition = new Vector3(0f, spec.muzzle.y, spec.canZ);
        can.localScale = new Vector3(spec.canWidth, spec.canWidth, 1f);
        muzzleLocal = new Vector3(0f, spec.muzzle.y, spec.canZ + SuppressorLength);
        Prepare(Root.parent.gameObject.layer);
        return true;
    }

    /// <summary>Silah kamerasının katmanı, gölge yok (eski tüfekle aynı).</summary>
    void Prepare(int layer)
    {
        foreach (Transform t in Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        foreach (Renderer r in Renderers)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
