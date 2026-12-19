using UnityEngine;

/// <summary>
/// Oyuncu canı. Hasar alınca ekran kızarır ve kamera sarsılır; bir süre hasar almazsan can yenilenir.
/// Ölünce görev başarısız olur. Mermi kamerası sinematiği sırasında hasar alınmaz (adil olsun diye).
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    [Tooltip("Son hasardan kaç saniye sonra can yenilenmeye başlasın.")]
    public float regenDelay = 4.5f;
    [Tooltip("Saniyede yenilenen can.")]
    public float regenRate = 22f;

    public float Current { get; private set; }
    /// <summary>Hasar almaz (atış poligonu ayarı).</summary>
    [System.NonSerialized] public bool invulnerable;
    public float Normalized => Current / Mathf.Max(1f, maxHealth);
    public bool IsDead { get; private set; }

    float lastDamageTime = -100f;
    FixedControllerPro controller;
    CameraRecoil cameraEffects;

    void Awake()
    {
        Current = maxHealth;
        controller = GetComponent<FixedControllerPro>();
    }

    void Start()
    {
        if (controller && controller.playerCamera) cameraEffects = controller.playerCamera.GetComponent<CameraRecoil>();
        // Yüksekten düşme hasarı da cana işlesin
        if (controller) controller.onFallDamage += amount => TakeDamage(amount, transform.position);
    }

    void Update()
    {
        if (IsDead || GameTime.Paused) return;
        if (Time.time - lastDamageTime > regenDelay && Current < maxHealth)
            Current = Mathf.Min(maxHealth, Current + regenRate * Time.deltaTime);
    }

    /// <summary>Azami canı değiştirir ve canı doldurur (zırhlı yelek).</summary>
    public void SetMaxHealth(float value)
    {
        maxHealth = Mathf.Max(1f, value);
        Current = maxHealth;
    }

    public void TakeDamage(float amount) => TakeDamage(amount, transform.position + transform.forward);

    public void TakeDamage(float amount, Vector3 from)
    {
        if (IsDead || amount <= 0f || invulnerable) return;
        if (controller && controller.isControllingBullet) return;
        if (MissionManager.Instance && !MissionManager.Instance.IsPlaying) return;

        Current -= amount;
        lastDamageTime = Time.time;
        GameEvents.RaisePlayerDamaged(amount, from);
        Sfx.Play2D(Sfx.Hurt, 0.8f);

        if (cameraEffects)
        {
            cameraEffects.AddShake(0.45f);
            cameraEffects.AddKick(new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), Random.Range(-3f, 3f)));
        }

        if (Current <= 0f) Die();
    }

    void Die()
    {
        IsDead = true;
        Current = 0f;
        if (controller)
        {
            controller.playerCanMove = false;
            controller.cameraCanMove = false;
        }
        if (cameraEffects) cameraEffects.AddKick(new Vector3(-8f, 0f, 25f)); // yere yığılma hissi
        GameEvents.RaisePlayerDied();
    }
}
