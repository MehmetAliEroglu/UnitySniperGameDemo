using System;
using UnityEngine;

/// <summary>Merminin çarpma bilgisi (mermi kamerası ve efektler için).</summary>
public struct BulletImpact
{
    public Vector3 point;
    public Vector3 normal;
    public Vector3 direction;
    public Collider collider;
    public bool isEnemy;
    public bool killed;
    public bool headshot;
}

/// <summary>
/// Raycast tabanlı mermi. Fizik motoruna güvenmez: her karede önceki konumdan yeni konuma
/// SphereCast atar. Böylece 200+ m/s hızda ve çok yavaş slow-motion'da bile duvardan geçmez,
/// hareketi tamamen akıcıdır (mermi kamerası titremeden takip edebilir).
/// </summary>
public class Bullet : MonoBehaviour
{
    [Header("Balistik")]
    [Tooltip("Yerçekimi (m/s²). Silah ateşlerken kendi değerini verir; 0 = dümdüz uçar.")]
    public float gravity = 0f;
    [Tooltip("Rüzgârın mermiyi sürükleme oranı: rüzgâr hızı (m/s) başına yanal ivme (m/s²).")]
    public float windEffect = 0f;
    [Tooltip("Çarpışma yarıçapı (metre).")]
    public float radius = 0.015f;
    public float lifeTime = 5f;
    public float headshotMultiplier = 2f;
    [Tooltip("Vurulan rigidbody'lere uygulanan itme.")]
    public float impactForce = 15f;
    [Tooltip("Delme gücü (metre): ince siperlerden/düşmanlardan geçebilir. 0 = delmez. Silah ateşlerken verir.")]
    public float penetration = 0f;
    [Tooltip("Arbalet oku: ok görünümünde uçar, çarptığı yere saplanır.")]
    public bool isBolt;

    [Header("İz (Tracer)")]
    public bool addTracer = true;
    public Material tracerMaterial;
    public float tracerWidth = 0.015f;
    public float tracerTime = 0.15f;
    public Color tracerColor = new Color(1f, 0.9f, 0.7f, 0.7f);

    /// <summary>Bir şeye çarpınca tetiklenir.</summary>
    public event Action<Bullet, BulletImpact> Impacted;
    /// <summary>Hiçbir şeye çarpmadan menzil/ömür bitince tetiklenir.</summary>
    public event Action<Bullet> Expired;

    public Vector3 Velocity { get => velocity; set => velocity = value; }
    public float Traveled => traveled;
    public bool HasFinished => finished;
    public int HitMask => hitMask;
    public BulletImpact LastImpact { get; private set; }

    MissionRecord log;
    Debrief.Flight flight;
    public void Record(MissionRecord recorder, Debrief.Flight track) { log = recorder; flight = track; }
    void OnDestroy() => log?.End(flight);

    float damage = 100f;
    float range = 1000f;
    GameObject impactVFX;
    GameObject bulletHolePrefab;
    int hitMask = ~0;

    Vector3 velocity;
    float traveled, age;
    bool launched, finished;
    readonly System.Collections.Generic.List<Collider> ignored = new System.Collections.Generic.List<Collider>();
    float penetrationLeft;
    int killsThisShot;
    bool impactReported;
    static int lastSyncFrame = -1;
    readonly RaycastHit[] hits = new RaycastHit[16];
    TrailRenderer tracer;

    const int IgnoreRaycastLayerMask = 1 << 2;
    static Material sharedTracerMaterial;

    void Awake()
    {
        // Prefabdaki fizik bileşenleri artık sadece görsel; hareketi bu script yönetir.
        if (TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
            rb.interpolation = RigidbodyInterpolation.None;
        }
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        // Prefab içinde kamera kalmışsa kapat: her mermi fazladan bir render maliyeti çıkarmasın.
        // (Sinematik kamera artık BulletCamera tarafından yönetiliyor.)
        foreach (Camera cam in GetComponentsInChildren<Camera>(true)) cam.enabled = false;
        foreach (AudioListener al in GetComponentsInChildren<AudioListener>(true)) al.enabled = false;

        if (addTracer) SetupTracer();
    }

    /// <summary>Eski API ile uyumlu: hasar ve efekt ayarları.</summary>
    public void Initialize(float _damage, float _range, GameObject _impactVFX, GameObject _holePrefab, LayerMask _mask)
    {
        damage = _damage;
        range = _range;
        impactVFX = _impactVFX;
        bulletHolePrefab = _holePrefab;
        hitMask = _mask & ~IgnoreRaycastLayerMask;
    }

    /// <summary>Mermiyi verilen hızla fırlatır. ignore: atıcının kendi collider'ları.</summary>
    public void Launch(Vector3 initialVelocity, Collider[] ignore = null)
    {
        velocity = initialVelocity;
        ignored.Clear();
        if (ignore != null) ignored.AddRange(ignore);
        penetrationLeft = penetration;
        launched = true;
        if (velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(velocity);
        if (isBolt) MakeBoltVisual();
    }

    void Update()
    {
        if (!launched || finished) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        age += dt;

        // Animasyonla hareket eden isabet kutularını (kafa, gövde...) fizik motoruna aktar:
        // aksi hâlde yürüyen düşmanın kafa kutusu birkaç santim geride kalır ve kenar atışları boşa gider.
        if (lastSyncFrame != Time.frameCount)
        {
            lastSyncFrame = Time.frameCount;
            Physics.SyncTransforms();
        }

        velocity += (Vector3.down * gravity + Wind.Current * windEffect) * dt;
        Vector3 step = velocity * dt;
        float distance = step.magnitude;

        if (distance > 0f)
        {
            Vector3 dir = step / distance;
            if (Sweep(transform.position, dir, distance, out RaycastHit hit))
            {
                traveled += hit.distance;
                transform.position = hit.point;
                flight?.Advance(age - dt * (1f - Mathf.Clamp01(hit.distance / distance)), hit.point, true);
                HandleHit(hit, dir);   // delip geçerse mermi çıkış noktasına taşınır, sonraki karede devam eder
                return;
            }

            transform.position += step;
            transform.rotation = Quaternion.LookRotation(dir);
            traveled += distance;
            flight?.Advance(age, transform.position, false);
        }

        if (traveled >= range || age >= lifeTime) Expire();
    }

    /// <summary>
    /// Merminin yörüngesini (yerçekimi + rüzgâr) adım adım izleyip nereye çarpacağını tahmin eder.
    /// Silahın mermi kamerası ve "son öldürme" kararları için kullanılır.
    /// </summary>
    public static bool PredictImpact(Vector3 origin, Vector3 velocity, float gravity, float windEffect, float maxDistance,
                                     int mask, Collider[] ignore, out RaycastHit hit, out float pathLength)
    {
        hit = default;
        pathLength = 0f;
        const float step = 0.02f;
        Vector3 pos = origin;
        Vector3 accel = Vector3.down * gravity + Wind.Current * windEffect;
        var buffer = new RaycastHit[16];

        for (int i = 0; i < 1000 && pathLength < maxDistance; i++)
        {
            velocity += accel * step;
            Vector3 delta = velocity * step;
            float d = delta.magnitude;
            if (d <= 0f) break;
            Vector3 dir = delta / d;

            int count = Physics.RaycastNonAlloc(pos, dir, buffer, d, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int k = 0; k < count; k++)
            {
                if (ignore != null && System.Array.IndexOf(ignore, buffer[k].collider) >= 0) continue;
                if (buffer[k].distance < best) { best = buffer[k].distance; hit = buffer[k]; found = true; }
            }
            if (found)
            {
                pathLength += hit.distance;
                return true;
            }
            pos += delta;
            pathLength += d;
        }
        return false;
    }

    bool Sweep(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
    {
        best = default;
        int count = Physics.SphereCastNonAlloc(origin, radius, dir, hits, distance, hitMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hits[i];
            if (IsIgnored(h.collider)) continue;

            // Başlangıçta zaten iç içeyse SphereCast noktayı vermez; mermi konumunu kullan.
            if (h.distance <= 0f)
            {
                h.point = origin;
                h.normal = -dir;
            }

            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h;
                found = true;
            }
        }
        return found;
    }

    bool IsIgnored(Collider c)
    {
        for (int i = 0; i < ignored.Count; i++) if (ignored[i] == c) return true;
        return false;
    }

    /// <summary>Çarpmayı işler. Mermi delip geçtiyse true (uçmaya devam eder).</summary>
    bool HandleHit(RaycastHit hit, Vector3 dir)
    {

        var impact = new BulletImpact
        {
            point = hit.point,
            normal = hit.normal,
            direction = dir,
            collider = hit.collider
        };

        float finalDamage = damage;
        if (hit.collider.CompareTag("Head"))
        {
            finalDamage *= headshotMultiplier;
            impact.headshot = true;
        }

        EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
        var vehicle = enemy ? null : hit.collider.GetComponentInParent<ConvoyVehicle>();
        var plate = enemy || vehicle ? null : hit.collider.GetComponentInParent<SteelTarget>();
        Transform actor = enemy ? enemy.transform : vehicle ? vehicle.transform : plate ? plate.transform : null;
        float before = enemy ? enemy.CurrentHealth : vehicle ? vehicle.Health : 0;
        var contact = new Debrief.Contact {
            point = hit.point, head = impact.headshot && enemy,
            label = actor ? actor.name : hit.collider.name,
            key = enemy && ((enemy.TryGetComponent(out SoldierBrain sb) && sb.IsVip) ||
                (MissionManager.Instance && MissionManager.Instance.IsFinalKill(enemy, finalDamage))),
            moving = flight != null && actor && log.Capture(flight, actor)
        };
        if (enemy != null)
        {
            impact.isEnemy = true;
            bool wasAlive = !enemy.IsDead;
            enemy.TakeDamage(finalDamage, hit.point, dir, impact.headshot);
            impact.killed = wasAlive && enemy.IsDead;
            Debug.Log(impact.headshot ? "Kafadan vuruş! (Headshot)" : "Vücut vuruşu");
        }
        else
        {
            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(finalDamage);
            IImpactReceiver receiver = hit.collider.GetComponentInParent<IImpactReceiver>();
            if (receiver != null) receiver.OnBulletHit(hit, dir, traveled);
        }

        // Fiziksel objeleri it (ölen düşman zaten kendi itmesini aldı)
        Rigidbody body = hit.rigidbody;
        if (body && !body.isKinematic && enemy == null)
            body.AddForceAtPosition(dir * impactForce, hit.point, ForceMode.Impulse);

        if (!impact.isEnemy && bulletHolePrefab != null)
        {
            GameObject hole = Instantiate(bulletHolePrefab, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(hit.normal));
            hole.transform.SetParent(hit.collider.transform, true);
            Destroy(hole, 10f);
        }

        if (impactVFX != null)
            Destroy(Instantiate(impactVFX, hit.point, Quaternion.LookRotation(hit.normal)), 5f);

        if (flight != null)
        {
            float after = enemy ? enemy.CurrentHealth : vehicle ? vehicle.Health : 0;
            contact.damage = Mathf.Max(0, before - Mathf.Max(0, after));
            contact.killed = impact.killed;
            contact.target = contact.damage > 0 || plate;
            log.Impact(flight, contact, enemy);
        }
        LastImpact = impact;
        GameEvents.RaiseShotHit(impact.isEnemy);
        GameEvents.RaiseBulletImpact(hit.point);
        if (impact.killed)
        {
            killsThisShot++;
            GameEvents.RaiseKillConfirmed(new KillInfo
            {
                enemy = enemy,
                position = hit.point,
                headshot = impact.headshot,
                distance = traveled,
                isVip = enemy.TryGetComponent(out SoldierBrain brain) && brain.IsVip,
                multiKill = killsThisShot
            });
        }

        // Mermi kamerası ilk çarpmayı gösterir
        if (!impactReported)
        {
            impactReported = true;
            Impacted?.Invoke(this, impact);
        }

        if (TryPenetrate(hit, dir, enemy))
        {
            flight?.Advance(age, transform.position, true);
            return true;
        }

        finished = true;
        if (isBolt) StickBolt(hit, dir);
        FinishVisuals();
        return false;
    }

    /// <summary>
    /// Delme: düşmandan ya da ince bir engelden geçebiliyorsa mermiyi çıkış noktasına taşır.
    /// Engel kalınlığı, engelin arkasından geriye atılan ışınla ölçülür.
    /// </summary>
    bool TryPenetrate(RaycastHit hit, Vector3 dir, EnemyHealth enemy)
    {
        if (penetrationLeft <= 0f) return false;
        if (hit.collider.GetComponentInParent<SteelTarget>()) return false;   // çelik plaka mermiyi durdurur

        Vector3 exit;
        float cost;
        if (enemy)
        {
            cost = 0.25f;
            exit = hit.point + dir * 0.05f;
            foreach (Collider c in enemy.GetComponentsInChildren<Collider>()) ignored.Add(c);   // aynı düşmana tekrar çarpma
        }
        else
        {
            float probe = penetrationLeft + 0.05f;
            var back = new Ray(hit.point + dir * probe, -dir);
            if (!hit.collider.Raycast(back, out RaycastHit exitHit, probe)) return false;   // daha kalın
            cost = probe - exitHit.distance;
            exit = exitHit.point + dir * 0.02f;
            if (bulletHolePrefab)
            {
                GameObject hole = Instantiate(bulletHolePrefab, exitHit.point + exitHit.normal * 0.01f, Quaternion.LookRotation(exitHit.normal));
                hole.transform.SetParent(hit.collider.transform, true);
                Destroy(hole, 10f);
            }
        }

        if (cost > penetrationLeft) return false;
        penetrationLeft -= cost;
        damage *= 0.7f;
        ignored.Add(hit.collider);
        transform.position = exit;
        return true;
    }

    // ------------------------------------------------------------------
    #region Arbalet oku
    void MakeBoltVisual()
    {
        // Mermi modelini gizle, ok gövdesi + tüyler ekle
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            if (!(r is TrailRenderer)) r.enabled = false;
        BuildBolt(transform, Vector3.zero);
        if (tracer)
        {
            tracer.time = tracerTime * 0.6f;
            tracer.widthMultiplier = 0.5f;
        }
    }

    /// <summary>Ok görseli: gövde ucu 'origin'de, ileri yöne uzanır.</summary>
    static GameObject BuildBolt(Transform parent, Vector3 localOffset)
    {
        var root = new GameObject("Bolt");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localOffset;
        Vector3 s = parent.lossyScale;
        root.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));

        Material shaft = WorldKit.Mat(new Color(0.18f, 0.18f, 0.2f), 0.4f, 0.3f);
        Material vane = WorldKit.Mat(new Color(0.85f, 0.25f, 0.15f), 0.2f);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0f, -0.25f);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        body.transform.localScale = new Vector3(0.012f, 0.25f, 0.012f);
        body.GetComponent<Renderer>().sharedMaterial = shaft;
        for (int i = 0; i < 3; i++)
        {
            var fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fin.GetComponent<Collider>());
            fin.transform.SetParent(root.transform, false);
            fin.transform.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
            fin.transform.localPosition = fin.transform.localRotation * new Vector3(0f, 0.012f, 0f) + new Vector3(0f, 0f, -0.45f);
            fin.transform.localScale = new Vector3(0.002f, 0.022f, 0.07f);
            fin.GetComponent<Renderer>().sharedMaterial = vane;
        }
        return root;
    }

    /// <summary>Ok çarptığı yere (düşmansa uzvuna) saplanır.</summary>
    void StickBolt(RaycastHit hit, Vector3 dir)
    {
        var anchor = new GameObject("StuckBolt").transform;
        anchor.SetPositionAndRotation(hit.point + dir * 0.06f, Quaternion.LookRotation(dir));
        anchor.SetParent(hit.collider.transform, true);
        BuildBolt(anchor, Vector3.zero);
        Destroy(anchor.gameObject, 40f);
    }
    #endregion

    void Expire()
    {
        finished = true;
        Expired?.Invoke(this);
        FinishVisuals();
    }

    void FinishVisuals()
    {
        log?.End(flight);
        // Modeli gizle, iz sönerek kaybolsun.
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            if (!(r is TrailRenderer)) r.enabled = false;
        if (tracer) tracer.emitting = false;
        Destroy(gameObject, tracer ? tracerTime + 0.1f : 0f);
    }

    void SetupTracer()
    {
        tracer = GetComponentInChildren<TrailRenderer>();
        if (tracer) return;

        Material mat = tracerMaterial ? tracerMaterial : GetDefaultTracerMaterial();
        if (!mat) return;

        tracer = gameObject.AddComponent<TrailRenderer>();
        tracer.sharedMaterial = mat;
        tracer.time = tracerTime;
        tracer.minVertexDistance = 0.05f;
        tracer.widthCurve = new AnimationCurve(new Keyframe(0f, tracerWidth), new Keyframe(1f, 0f));
        tracer.startColor = tracerColor;
        tracer.endColor = new Color(tracerColor.r, tracerColor.g, tracerColor.b, 0f);
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.receiveShadows = false;
    }

    static Material GetDefaultTracerMaterial()
    {
        if (sharedTracerMaterial) return sharedTracerMaterial;
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader) return null;
        sharedTracerMaterial = new Material(shader) { name = "BulletTracer (runtime)" };
        return sharedTracerMaterial;
    }
}
