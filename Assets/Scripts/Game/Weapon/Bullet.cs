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
    [Tooltip("Ekstra yerçekimi düşüşü (m/s²). 0 = dümdüz uçar (nişan birebir tutar).")]
    public float gravity = 0f;
    [Tooltip("Çarpışma yarıçapı (metre).")]
    public float radius = 0.015f;
    public float lifeTime = 5f;
    public float headshotMultiplier = 2f;
    [Tooltip("Vurulan rigidbody'lere uygulanan itme.")]
    public float impactForce = 15f;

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

    float damage = 100f;
    float range = 1000f;
    GameObject impactVFX;
    GameObject bulletHolePrefab;
    int hitMask = ~0;

    Vector3 velocity;
    float traveled, age;
    bool launched, finished;
    Collider[] ignored = Array.Empty<Collider>();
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
        ignored = ignore ?? Array.Empty<Collider>();
        launched = true;
        if (velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(velocity);
    }

    void Update()
    {
        if (!launched || finished) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        age += dt;

        velocity += Vector3.down * gravity * dt;
        Vector3 step = velocity * dt;
        float distance = step.magnitude;

        if (distance > 0f)
        {
            Vector3 dir = step / distance;
            if (Sweep(transform.position, dir, distance, out RaycastHit hit))
            {
                traveled += hit.distance;
                transform.position = hit.point;
                HandleHit(hit, dir);
                return;
            }

            transform.position += step;
            transform.rotation = Quaternion.LookRotation(dir);
            traveled += distance;
        }

        if (traveled >= range || age >= lifeTime) Expire();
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
        for (int i = 0; i < ignored.Length; i++) if (ignored[i] == c) return true;
        return false;
    }

    void HandleHit(RaycastHit hit, Vector3 dir)
    {
        finished = true;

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
        if (enemy != null)
        {
            impact.isEnemy = true;
            bool wasAlive = !enemy.IsDead;
            enemy.TakeDamage(finalDamage, hit.point, dir);
            impact.killed = wasAlive && enemy.IsDead;
            Debug.Log(impact.headshot ? "Kafadan vuruş! (Headshot)" : "Vücut vuruşu");
        }
        else
        {
            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(finalDamage);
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

        LastImpact = impact;
        Impacted?.Invoke(this, impact);
        FinishVisuals();
    }

    void Expire()
    {
        finished = true;
        Expired?.Invoke(this);
        FinishVisuals();
    }

    void FinishVisuals()
    {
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
