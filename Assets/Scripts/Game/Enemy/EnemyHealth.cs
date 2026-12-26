using UnityEngine;
using UnityEngine.AI;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;

    [Header("Ölüm")]
    [Tooltip("Ölünce fizikle devrilsin (kill-cam'de anında yok olmak yerine).")]
    public bool physicsDeath = true;
    [Tooltip("Ölümden kaç saniye sonra yok edilsin (cesetler devriyeler tarafından bulunabilir).")]
    public float destroyDelay = 180f;
    [Tooltip("Ölüm anında merminin uyguladığı itme çarpanı.")]
    public float deathImpulse = 6f;

    [Tooltip("Gövdeye gelen hasarın geçen oranı. 1 = zırhsız, 0,55 = ağır yelek. Kafa ve uzuvları korumaz.")]
    [Range(0.1f, 1f)] public float torsoArmor = 1f;
    public bool IsArmored => torsoArmor < 0.99f;

    /// <summary>Ölmeden yaralandı (bölge, merminin yönü).</summary>
    public event System.Action<BodyPart, Vector3> Wounded;

    private float currentHealth;
    private bool isDead;

    public bool IsDead => isDead;
    public float CurrentHealth => currentHealth;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    /// <summary>Azami canı değiştirir ve canı doldurur (zırhlı düşmanlar).</summary>
    public void SetMaxHealth(float value)
    {
        maxHealth = Mathf.Max(1f, value);
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, transform.position, Vector3.zero);
    }

    /// <summary>Vuruş noktası ve yönüyle hasar (ölüm animasyonu için).</summary>
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        TakeDamage(amount, hitPoint, hitDirection, false);
    }

    /// <summary>Bölgesi belli mermi isabeti (hasar, bölge çarpanı uygulanmış olarak gelir).</summary>
    public void TakeHit(float amount, BodyPart part, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isDead) return;
        TakeDamage(amount, hitPoint, hitDirection, part == BodyPart.Head);
        if (!isDead) Wounded?.Invoke(part, hitDirection);
    }

    /// <summary>Vuruş noktası, yönü ve kafadan vuruş bilgisiyle hasar.</summary>
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, bool headshot)
    {
        if (isDead) return;

        currentHealth -= amount;
        Debug.Log($"Düşman vuruldu! Kalan can: {currentHealth}");

        if (currentHealth <= 0f) Die(hitPoint, hitDirection, headshot);
    }

    void Die(Vector3 hitPoint, Vector3 hitDirection, bool headshot)
    {
        isDead = true;
        Debug.Log("Düşman öldü!");
        GameEvents.RaiseEnemyKilled(this, headshot);

        if (!physicsDeath)
        {
            Destroy(gameObject);
            return;
        }

        // Yapay zekâyı ve yön bulmayı kapat, gövdeyi fiziğe bırak.
        // AI scriptleri bu objede ya da bir üst objede olabilir; hangi isimde olursa olsun
        // (EnemyAI, navmeshagent, ileride eklenecekler) bu script dışındaki tüm davranışları durdur.
        foreach (var mb in GetComponentsInChildren<MonoBehaviour>())
        {
            if (mb == this) continue;
            if (mb is IKeepAliveOnDeath keep) { keep.OnOwnerDied(); continue; }
            mb.enabled = false;
        }
        foreach (var mb in GetComponentsInParent<MonoBehaviour>()) if (mb != this && !(mb is IKeepAliveOnDeath)) mb.enabled = false;
        foreach (var agent in GetComponentsInChildren<NavMeshAgent>()) agent.enabled = false;
        foreach (var agent in GetComponentsInParent<NavMeshAgent>()) agent.enabled = false;
        // Playables ile sürülen modeller (SoldierAnimator) vurulma pozunda kendileri donar
        if (GetComponent<IKeepAliveOnDeath>() == null)
            foreach (var anim in GetComponentsInChildren<Animator>()) anim.enabled = false;

        // Ragdoll gibi kendi ölüm fiziğini yöneten bir bileşen varsa ona bırak
        IDeathReaction reaction = GetComponent<IDeathReaction>();
        if (reaction != null)
        {
            reaction.OnDeath(hitPoint, hitDirection, headshot);
            gameObject.AddComponent<Corpse>();   // devriyeler bulabilir
            Destroy(gameObject, destroyDelay);
            return;
        }

        // Basit devrilme (ragdoll'u olmayan düşmanlar): merminin yönüne doğru, dönmeden yığılır
        Rigidbody body = GetComponent<Rigidbody>();
        if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = false;
        body.useGravity = true;
        body.mass = 70f;
        body.linearDamping = 0.1f;
        body.angularDamping = 2.5f;
        body.maxAngularVelocity = 5f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Vector3 dir = hitDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = -transform.forward;
        dir.Normalize();
        float push = Mathf.Clamp(deathImpulse * 0.4f, 0.5f, 3f);
        // Kütle merkezine hafif itiş + vücudu merminin gittiği yöne doğru deviren kontrollü dönüş
        body.AddForce(dir * push, ForceMode.VelocityChange);
        body.AddTorque(Vector3.Cross(Vector3.up, dir) * push * 0.9f, ForceMode.VelocityChange);
        gameObject.AddComponent<Corpse>();

        Destroy(gameObject, destroyDelay);
    }
}
