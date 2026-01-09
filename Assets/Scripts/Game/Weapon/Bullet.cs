using UnityEngine;

public class Bullet : MonoBehaviour
{
    private float damage;
    private float range;
    private GameObject impactVFX;
    private GameObject bulletHolePrefab;
    private LayerMask hitMask;

    public void Initialize(float _damage, float _range, GameObject _impactVFX, GameObject _holePrefab, LayerMask _mask)
    {
        damage = _damage;
        range = _range;
        impactVFX = _impactVFX;
        bulletHolePrefab = _holePrefab;
        hitMask = _mask;

        Destroy(gameObject, 5f);
    }
    private void OnCollisionEnter(Collision collision)
    {
        // Vurulan noktanýn detaylarý
        ContactPoint contact = collision.contacts[0];

        // --- HASAR MANTIÐI ---

        // 1. Çarptýðýmýz objenin (veya babasýnýn) caný var mý?
        // (EnemyHealth veya senin kullandýðýn AI scripti neyse onu yaz)
        EnemyHealth enemy = collision.gameObject.GetComponentInParent<EnemyHealth>();

        if (enemy != null)
        {
            float finalDamage = damage;

            // 2. KONTROL: Çarptýðýmýz parçanýn etiketi "Head" mi?
            if (collision.collider.CompareTag("Head"))
            {
                finalDamage = damage * 2; // Kafa ise 2 kat hasar!
                Debug.Log("Kafadan Vuruþ! (Headshot)");
            }
            else
            {
                Debug.Log("Vücut Vuruþu");
            }

            // Hasarý ver ve mermiyi yok et
            enemy.TakeDamage(finalDamage);
            Destroy(gameObject);
            return; // ?? DUR! Aþaðýdaki mermi izi kodunu çalýþtýrma.
        }

        // --- DUVAR / ZEMÝN MANTIÐI ---

        if (bulletHolePrefab != null)
        {
            GameObject hole = Instantiate(bulletHolePrefab, contact.point + (contact.normal * 0.01f), Quaternion.LookRotation(contact.normal));
            hole.transform.SetParent(collision.transform);
            Destroy(hole, 10f);
        }

        if (impactVFX != null)
        {
            Instantiate(impactVFX, contact.point, Quaternion.LookRotation(contact.normal));
        }

        Destroy(gameObject);
    }
    /*
    private void OnCollisionEnter(Collision collision)
    {
        ContactPoint contact = collision.contacts[0];

        // --- 1. ÖNCE: Çarptýðýmýz þey bir Düþman mý? ---
        // Çarptýðýmýz objede (veya babasýnda) EnemyHealth scripti var mý diye bakýyoruz.
        EnemyHealth enemy = collision.gameObject.GetComponent<EnemyHealth>();
        if (enemy == null) enemy = collision.gameObject.GetComponentInParent<EnemyHealth>(); // Bazen collider çocuðundadýr

        if (enemy != null)
        {
            // A) DÜÞMAN ÝSE:
            enemy.TakeDamage(damage); // Canýný azalt

            // Kan efekti eklenebilir (Elinde varsa):
            // Instantiate(bloodEffect, contact.point, Quaternion.LookRotation(contact.normal));

            Destroy(gameObject); // Mermiyi yok et
            return; // ?? BURADA DUR! Aþaðýdaki bullet hole kodunu çalýþtýrma.
        }

        // --- 2. DEÐÝLSE: Duvardýr (Mermi Ýzi Yap) ---

        if (bulletHolePrefab != null)
        {
            GameObject hole = Instantiate(bulletHolePrefab, contact.point + (contact.normal * 0.01f), Quaternion.LookRotation(contact.normal));
            hole.transform.SetParent(collision.transform);
            Destroy(hole, 10f);
        }

        if (impactVFX != null)
        {
            Instantiate(impactVFX, contact.point, Quaternion.LookRotation(contact.normal));
        }

        Destroy(gameObject);
    }
    */
}
/*
void OnCollisionEnter(Collision col)
{
    float finalDamage = damage;

    if (col.collider.CompareTag("Head"))
    {
        finalDamage *= 2f;
        Debug.Log("Headshot!");
    }

    if (col.collider.TryGetComponent<IDamageable>(out var dmg))
    {
        dmg.TakeDamage(finalDamage);
    }
    else
    {
        var parentDmg = col.collider.GetComponentInParent<IDamageable>();
        if (parentDmg != null) parentDmg.TakeDamage(finalDamage);
    }

    if (impactVFX)
    {
        var fx = Instantiate(impactVFX, col.contacts[0].point, Quaternion.LookRotation(col.contacts[0].normal));
        Destroy(fx, 2f);
    }

    Destroy(gameObject);
}
*/


