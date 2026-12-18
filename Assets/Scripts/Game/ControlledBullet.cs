using UnityEngine;

/// <summary>
/// Mermi kamerası sırasında mermiyi mouse ile hafifçe yönlendirme (isteğe bağlı).
/// Kendi başına hiçbir şey yapmaz; BulletCamera'da "Allow Steering" açıksa
/// kamera her kare Steer() çağırır. Böylece normal atışlar etkilenmez.
/// </summary>
[RequireComponent(typeof(Bullet))]
public class ControlledBullet : MonoBehaviour
{
    [Tooltip("Mouse hareketinin saniyede kaç dereceye dönüştüğü.")]
    public float steerSpeed = 3f;
    [Tooltip("İlk yönden en fazla kaç derece sapabilir.")]
    public float maxSteerAngle = 12f;

    Bullet bullet;
    Vector3 initialDirection;
    bool initialized;

    void Awake()
    {
        bullet = GetComponent<Bullet>();
    }

    /// <summary>Mouse delta'sına göre merminin yönünü değiştirir (gerçek zamanlı dt ile).</summary>
    public void Steer(Vector2 mouseDelta, float realDeltaTime)
    {
        if (!bullet || bullet.HasFinished) return;

        Vector3 velocity = bullet.Velocity;
        float speed = velocity.magnitude;
        if (speed < 0.01f) return;

        Vector3 dir = velocity / speed;
        if (!initialized)
        {
            initialDirection = dir;
            initialized = true;
        }

        Quaternion look = Quaternion.LookRotation(dir);
        Quaternion turn = Quaternion.Euler(-mouseDelta.y * steerSpeed, mouseDelta.x * steerSpeed, 0f);
        Vector3 newDir = look * turn * Vector3.forward;

        // Maksimum sapma açısını aşma
        float angle = Vector3.Angle(initialDirection, newDir);
        if (angle > maxSteerAngle)
            newDir = Vector3.RotateTowards(initialDirection, newDir, maxSteerAngle * Mathf.Deg2Rad, 0f);

        bullet.Velocity = newDir.normalized * speed;
    }
}
