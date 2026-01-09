using UnityEngine;

public class Health : MonoBehaviour
{
    
    [SerializeField] float maxHealth = 100f;
    [SerializeField] GameObject deathVFX; // opsiyonel

    float current;

    void Awake()
    {
        current = maxHealth;
    } 

    public void TakeDamage(float amount)
    {
        current -= amount;
        if (current <= 0f) Die();
    }

    void Die()
    {
        if (deathVFX) Instantiate(deathVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
