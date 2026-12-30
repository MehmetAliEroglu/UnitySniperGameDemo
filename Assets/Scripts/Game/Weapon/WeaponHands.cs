using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Silahı tutan eller: dikişli taktik eldiven + kıvrımlı üniforma kolu (Resources/Models/Hands/hands).
/// Eller silah modeline bağlıdır; geri tepme, sallanma ve nişan alma kendiliğinden gelir. Kollar her karede
/// bilekten, ekranın altında kalan dirseğe doğru çevrilir. Şarjör değiştirirken sol el şarjöre, sürgü çekerken
/// sağ el sürgü koluna gider. Model bulunamazsa eller çizilmez, başka hiçbir şey değişmez.
/// Tutuş noktaları ArtSource/Weapons/designs.py ile aynı koordinattadır (metre; x sağ, y yukarı, z ileri).
/// </summary>
public class WeaponHands
{
    class Grip
    {
        public Vector3 right, left;         // kabza ve el kundağı
        public Quaternion leftRot = Quaternion.Euler(0f, -30f, 12f);     // bilek geride, aşağıda: önkol dirseğe doğal iner
        public float curl = 1f;             // parmakların kıvrımı (modeldeki = 1; küçük = daha açık)
        public float half = 0.028f;         // kavranan parçanın yarı kalınlığı: parmaklar ve başparmak ona yaslanır
        public Vector3 leftElbow = new Vector3(-0.30f, -0.52f, 0.12f);   // kamera uzayı, ekran dışı
        public float rightPitch = -17f;     // kabza eğimi
        public Vector3 magazine;            // sol elin şarjör değiştirirken gittiği yer
        public Vector3 bolt;                // sağ elin sürgü kolunda durduğu yer
        public float travel = 0.07f;        // sürgü ne kadar geri gider
        public bool sidearm;
    }

    static readonly Dictionary<string, Grip> grips = new Dictionary<string, Grip>
    {
        ["rifle_m40"] = new Grip { right = V(0f, -32f, -262f), rightPitch = -38f, left = V(0f, -3f, 85f), curl = 0.75f, half = 0.024f, magazine = V(0f, -40f, -95f), bolt = V(44f, 2f, -250f) },
        ["rifle_dmr"] = new Grip { right = V(0f, -66f, -140f), left = V(0f, 23f, 150f), curl = 0.75f, half = 0.025f, magazine = V(0f, -105f, 47f), bolt = V(22f, 40f, -200f) },
        ["rifle_338"] = new Grip { right = V(0f, -74f, -270f), left = V(0f, -8f, 120f), curl = 0.7f, half = 0.021f, magazine = V(0f, -78f, 5f), bolt = V(52f, 2f, -262f), travel = 0.08f },
        ["rifle_50"] = new Grip { right = V(0f, -78f, -176f), left = V(0f, 14f, 160f), curl = 0.5f, half = 0.035f, magazine = V(0f, -112f, 32f), bolt = V(64f, 8f, -308f), travel = 0.08f },
        // Arbalet: sol el kirişi geri çeker
        ["rifle_crossbow"] = new Grip { right = V(0f, -62f, -154f), left = V(0f, -34f, 130f), curl = 0.8f, half = 0.026f, magazine = V(0f, 62f, 90f), bolt = V(0f, -62f, -154f), travel = 0f },
        ["rifle_scout"] = new Grip { right = V(0f, -32f, -262f), rightPitch = -38f, left = V(0f, 5f, 80f), curl = 1f, half = 0.010f, magazine = V(0f, -40f, -95f), bolt = V(44f, 2f, -250f) },
        ["rifle_300"] = new Grip { right = V(0f, -32f, -262f), rightPitch = -38f, left = V(0f, 0f, 110f), curl = 0.92f, half = 0.012f, magazine = V(0f, -40f, -95f), bolt = V(44f, 2f, -250f) },
        // Tabanca: kök namlu ağzında; nişan alırken sol el, sağ elin parmaklarını soldan ve önden sarar
        [Sidearm] = new Grip { right = V(0f, -72f, -165f), left = V(-4f, -88f, -146f), leftRot = Quaternion.LookRotation(new Vector3(0f, 1f, -0.3f), new Vector3(0.82f, 0f, -0.57f)), curl = 0.7f, half = 0.036f, magazine = V(0f, -130f, -165f), bolt = V(0f, -72f, -165f), travel = 0f, sidearm = true },
    };
    // Arsenal modelleri aynı gövdeyi paylaşır; kabza eğimi ve el kundağının boyu değişir
    static readonly Dictionary<string, (float pitch, float gripZ, float leftZ, float leftY)> rigGrips = new Dictionary<string, (float, float, float, float)>
    {
        ["Viper"] = (-22f, -224f, 120f, 15f), ["Phantom"] = (-28f, -226f, 85f, 14f), ["Raven"] = (-34f, -230f, 75f, 15f),
        ["Glacier"] = (-12f, -218f, 130f, 11f), ["Behemoth"] = (-10f, -216f, 140f, 6f), ["Eclipse"] = (-14f, -220f, 130f, 12f),
        ["Karakulak"] = (-22f, -224f, 130f, 14f),
    };

    static Grip RigGrip(string model, ArsenalRig rig)
    {
        if (!rig || model == null || !rigGrips.TryGetValue(model, out var g)) return null;
        Bounds mag = rig.PartBounds(rig.magazine);
        return new Grip
        {
            right = V(0f, -70f, g.gripZ), rightPitch = g.pitch, left = V(0f, g.leftY, g.leftZ), curl = 0.7f, half = 0.027f,
            magazine = new Vector3(0f, Mathf.Min(mag.min.y + 0.05f, -0.045f), mag.center.z), bolt = V(34f, 34f, -210f), travel = 0.045f
        };
    }
    public const string Sidearm = "sidearm";
    const float AxisHeight = 0.027f;    // sürgünün döndüğü eksen (namlu yüksekliği)
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * 0.001f;

    // Bileğin el merkezine göre yeri (build_hands.py çıktısı) ve ekran dışında kalan dirsekler (kamera uzayı)
    static readonly Vector3 rightWrist = V(30f, -1f, -88f), leftWrist = V(-88f, -36f, -1f);
    static readonly Vector3 rightElbow = new Vector3(0.42f, -0.42f, 0.20f);

    public Renderer[] Renderers { get; private set; }

    readonly Grip grip;
    readonly Transform root, eye;
    readonly bool crossbow;
    Transform rightHand, leftHand, rightArm, leftArm;

    WeaponHands(Grip grip, Transform root, Transform eye, bool crossbow) { this.grip = grip; this.root = root; this.eye = eye; this.crossbow = crossbow; }

    /// <param name="root">Silah modelinin kökü (WeaponModels.Root)</param>
    /// <param name="eye">Silahın bağlı olduğu kamera uzayı (silahın üst objesi)</param>
    public static WeaponHands Attach(Transform root, Transform eye, string weaponId, Color sleeve, ArsenalRig rig = null)
    {
        if (!root || !eye || weaponId == null) return null;
        Grip grip = rig ? RigGrip(Armory.Get(weaponId)?.model, rig) : grips.TryGetValue(weaponId, out Grip known) ? known : null;
        if (grip == null) return null;
        GameObject prefab = ModelLibrary.Load("Hands/hands");
        if (!prefab) return null;

        var h = new WeaponHands(grip, root, eye, weaponId == "rifle_crossbow");
        GameObject model = Object.Instantiate(prefab, root);
        h.rightHand = h.Pivot(model, "r_hand");
        h.leftHand = h.Pivot(model, "l_hand");
        h.rightArm = h.Pivot(model, "r_arm");
        h.leftArm = h.Pivot(model, "l_arm");
        if (!h.rightHand || !h.leftHand || !h.rightArm || !h.leftArm)
        {
            foreach (Transform t in new[] { h.rightHand, h.leftHand, h.rightArm, h.leftArm }) if (t) Object.Destroy(t.gameObject);
            Object.Destroy(model);
            return null;
        }
        Object.Destroy(model);      // geriye yalnızca boş kök kaldı
        Wrap(h.leftHand, grip);

        var renderers = new List<Renderer>();
        foreach (Transform t in new[] { h.rightHand, h.leftHand, h.rightArm, h.leftArm })
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MaterialFor(mats[i] ? mats[i].name : "", sleeve);
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.gameObject.layer = root.gameObject.layer;
                renderers.Add(r);
            }
        h.Renderers = renderers.ToArray();
        h.Tick(false, 0f, float.NaN, 0f);
        return h;
    }

    /// <summary>
    /// Sol eli kavradığı parçaya uydurur (modelde parmak kemiği yok, köşeler bükülür): parmaklar avuçtan uca
    /// bir yay olarak açılır ya da kapanır, sonra başparmakla birlikte kundağın iki yanına yaslanır.
    /// El uzayı: avuç -y'de, parmaklar +x'ten sarar, başparmak -x'te, kavranan parça z boyunca uzanır.
    /// </summary>
    static void Wrap(Transform hand, Grip grip)
    {
        const float R = 0.039f, Start = -Mathf.PI / 4f, Open = 0.028f;     // parmak yayı ve modeldeki yarı açıklık
        // Bilek geriye çevrilince kundak elin içinden çapraz geçer: parmaklar da o doğruya dizilir
        Vector3 axis = Quaternion.Inverse(grip.leftRot) * (grip.sidearm ? Vector3.up : Vector3.forward);
        float slant = Mathf.Abs(axis.z) > 0.3f ? axis.x / axis.z : 0f;
        foreach (MeshFilter mf in hand.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            Mesh mesh = Object.Instantiate(mf.sharedMesh);
            Matrix4x4 to = hand.worldToLocalMatrix * mf.transform.localToWorldMatrix, back = to.inverse;
            Vector3[] v = mesh.vertices, n = mesh.normals;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 q = to.MultiplyPoint3x4(v[i]);
                bool finger = q.x > -0.010f;
                float angle = Mathf.Atan2(q.y, q.x) - Start;
                if (finger && angle > 0f && angle < Mathf.PI && q.y > -0.045f)
                {
                    float r = R / grip.curl, end = Start + angle * grip.curl, off = new Vector2(q.x, q.y).magnitude - R;
                    q.x = (R - r) * Mathf.Cos(Start) + (r + off) * Mathf.Cos(end);
                    q.y = (R - r) * Mathf.Sin(Start) + (r + off) * Mathf.Sin(end);
                    if (n.Length == v.Length)
                        n[i] = back.MultiplyVector(Quaternion.Euler(0f, 0f, angle * (grip.curl - 1f) * Mathf.Rad2Deg) * to.MultiplyVector(n[i])).normalized;
                }
                float w = Ease((q.y + 0.025f) / 0.03f);
                q.x += w * (q.z * slant + (finger ? -1f : 1f) * (Open - grip.half));
                v[i] = back.MultiplyPoint3x4(q);
            }
            mesh.vertices = v;
            mesh.normals = n;
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }
    }

    static Material tinted;
    static Color tintedColor;

    static Material MaterialFor(string name, Color sleeve)
    {
        // Dokulu materyaller modelin yanında hazır durur; kolun rengi üniformaya göre boyanır
        bool cloth = name.StartsWith("hand_sleeve");
        sleeve.a = 1f;
        var source = Resources.Load<Material>("Models/Hands/" + (cloth ? "hand_sleeve" : "hand_glove"));
        if (!source) return WorldKit.Mat(cloth ? sleeve : new Color(0.40f, 0.33f, 0.24f), 0.08f);
        if (!cloth) return source;
        if (!tinted || tintedColor != sleeve)
        {
            tinted = new Material(source) { name = "hand_sleeve" };
            tinted.SetColor("_BaseColor", sleeve);
            tintedColor = sleeve;
        }
        return tinted;
    }

    /// <summary>Modeldeki parçayı kendi ekseninden döndürülebilen bir taşıyıcıya alır.</summary>
    Transform Pivot(GameObject model, string name)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != name) continue;
            Transform p = new GameObject("Hands_" + name).transform;
            p.SetParent(root, false);
            t.SetParent(p, false);
            return p;
        }
        return null;
    }

    /// <summary>Silah yerine konduktan sonra, her karede.</summary>
    /// <summary>Modelin gerçek sürgü kolunun ucu (kök uzayında).</summary>
    /// <param name="straight">Kol kalkmadan düz geri çekiliyor</param>
    public void SetBolt(Vector3 knob, bool straight) { boltKnob = knob; straightBolt = straight; }
    Vector3? boltKnob;
    bool straightBolt;

    /// <param name="boltTime">Sürgü çevriminin zamanı (WeaponBolt.Clock; eksi = başlamasına kalan, NaN = yok)</param>
    /// <param name="boltTravel">Modelde ayrı duran sürgü kolunun yolu; 0 ise kol hareket etmiyor</param>
    /// <param name="offHand">Sol el silahta mı (1) yoksa indirilmiş mi (0)</param>
    public void Tick(bool reloading, float p, float boltTime, float boltTravel, float offHand = 1f)
    {
        Vector3 right = grip.right, left = grip.left;
        Vector3 rightRot = new Vector3(grip.rightPitch, 0f, 0f);
        Quaternion leftRot = grip.leftRot;

        // Sürgü: atıştan sonra ya da şarjör değişiminin sonunda, görünen sürgü koluyla (ve sesle) aynı anda
        if (!crossbow && !grip.sidearm && !float.IsNaN(boltTime))
        {
            float reach = Ease((boltTime + 0.17f) / 0.17f) * (1f - Ease((boltTime - 0.47f) / 0.13f));
            float pull = WeaponBolt.OpennessAt(boltTime);
            Vector3 knob = boltKnob ?? grip.bolt;
            if (boltTravel > 0f && !straightBolt)
            {
                // Kol namlu ekseni etrafında kalkar: el de onunla
                var axis = new Vector3(0f, AxisHeight, 0f);
                knob = axis + Quaternion.AngleAxis(WeaponBolt.LiftAngle * WeaponBolt.LiftAt(boltTime), Vector3.forward) * (knob - axis);
            }
            right = Vector3.Lerp(right, knob + new Vector3(0.012f, 0f, -(boltTravel > 0f ? boltTravel : grip.travel) * pull), reach);
            right.x += 0.03f * Mathf.Sin(reach * Mathf.PI);             // kabzanın içinden değil dışından geç
            rightRot = Vector3.Lerp(rightRot, new Vector3(-30f, -12f, -34f), reach);
        }

        // Şarjör: sol el alır, aşağıda yenisiyle değiştirir, p = 0,47'de yerine oturtur
        if (reloading)
        {
            float reach = Ease(p / 0.08f) * (1f - Ease((p - 0.54f) / 0.13f));
            left = Vector3.Lerp(left, grip.magazine, reach);
            if (crossbow)
            {
                float pull = Ease((p - 0.10f) / 0.2f);
                left.z -= 0.14f * pull * reach;
                left.y += 0.02f * Mathf.Sin(Mathf.Clamp01(p / 0.5f) * Mathf.PI);
            }
            else
            {
                float away = MagazineAway(p);
                left += new Vector3(-0.07f, -0.24f, -0.12f) * away;     // çanta: ekranın altı
                leftRot = Quaternion.Slerp(leftRot, Quaternion.Euler(0f, 0f, -18f), reach);
            }
        }

        rightHand.localPosition = right;
        rightHand.localRotation = Quaternion.Euler(rightRot);
        leftHand.localPosition = left;
        leftHand.localRotation = leftRot;
        // Tabanca tek elle: sol el ekranın altında bekler, nişanda ve şarjörde gelir
        if (offHand < 1f) leftHand.position -= eye.rotation * new Vector3(0.12f, 0.38f, 0.1f) * (1f - offHand);
        Aim(rightArm, rightHand.TransformPoint(rightWrist), Elbow(rightElbow));
        Aim(leftArm, leftHand.TransformPoint(leftWrist), Elbow(grip.leftElbow));
    }

    /// <summary>Şarjör değişiminin p anında sol el (ve tabancada şarjör) ne kadar aşağıda (0-1).</summary>
    public static float MagazineAway(float p) => Ease((p - 0.11f) / 0.12f) * (1f - Ease((p - 0.32f) / 0.14f));

    // Kamera nesnesi dikeyde 2 kat ölçekli: TransformPoint dirseği iki kat aşağı atar
    Vector3 Elbow(Vector3 local) => eye.position + eye.rotation * local;

    void Aim(Transform arm, Vector3 wrist, Vector3 elbow)
    {
        Vector3 d = wrist - elbow;
        arm.SetPositionAndRotation(wrist, d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, eye.up) : eye.rotation);
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
}
