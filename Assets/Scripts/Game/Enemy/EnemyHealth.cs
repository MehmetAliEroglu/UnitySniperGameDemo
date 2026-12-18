using UnityEngine;
using UnityEngine.AI;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;

    [Header("Ölüm")]
    [Tooltip("Ölünce fizikle devrilsin (kill-cam'de anında yok olmak yerine).")]
    public bool physicsDeath = true;
    [Tooltip("Ölümden kaç saniye sonra yok edilsin.")]
    public float destroyDelay = 6f;
    [Tooltip("Ölüm anında merminin uyguladığı itme çarpanı.")]
    public float deathImpulse = 6f;

    private float currentHealth;
    private bool isDead;

    public bool IsDead => isDead;
    public float CurrentHealth => currentHealth;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, transform.position, Vector3.zero);
    }

    /// <summary>Vuruş noktası ve yönüyle hasar (ölüm animasyonu için).</summary>
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isDead) return;

        currentHealth -= amount;
        Debug.Log($"Düşman vuruldu! Kalan can: {currentHealth}");

        if (currentHealth <= 0f) Die(hitPoint, hitDirection);
    }

    void Die(Vector3 hitPoint, Vector3 hitDirection)
    {
        isDead = true;
        Debug.Log("Düşman öldü!");

        if (!physicsDeath)
        {
            Destroy(gameObject);
            return;
        }

        // Yapay zekâyı ve yön bulmayı kapat, gövdeyi fiziğe bırak.
        // AI scriptleri bu objede ya da bir üst objede olabilir; hangi isimde olursa olsun
        // (EnemyAI, navmeshagent, ileride eklenecekler) bu script dışındaki tüm davranışları durdur.
        foreach (var mb in GetComponentsInChildren<MonoBehaviour>()) if (mb != this) mb.enabled = false;
        foreach (var mb in GetComponentsInParent<MonoBehaviour>()) if (mb != this) mb.enabled = false;
        foreach (var agent in GetComponentsInChildren<NavMeshAgent>()) agent.enabled = false;
        foreach (var agent in GetComponentsInParent<NavMeshAgent>()) agent.enabled = false;
        foreach (var anim in GetComponentsInChildren<Animator>()) anim.enabled = false;

        Rigidbody body = GetComponent<Rigidbody>();
        if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = false;
        body.useGravity = true;
        body.mass = 70f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (hitDirection.sqrMagnitude > 0.0001f)
            body.AddForceAtPosition(hitDirection.normalized * deathImpulse * body.mass, hitPoint, ForceMode.Impulse);

        Destroy(gameObject, destroyDelay);
    }
}
