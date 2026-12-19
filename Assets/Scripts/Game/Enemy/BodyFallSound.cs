using UnityEngine;

/// <summary>
/// Ragdoll'un kalça parçasına eklenir; vücut yere ilk sert çarptığında bir kez boğuk düşme sesi çalar.
/// </summary>
public class BodyFallSound : MonoBehaviour
{
    Transform owner;
    bool played;

    public static void Attach(Rigidbody hips, Transform ownerRoot)
    {
        if (!hips) return;
        var s = hips.gameObject.AddComponent<BodyFallSound>();
        s.owner = ownerRoot;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (played) return;
        if (owner && collision.transform.IsChildOf(owner)) return;      // kendi uzvu
        if (collision.relativeVelocity.magnitude < 1.2f) return;

        played = true;
        Sfx.Play3D(Sfx.Impact, transform.position, Mathf.Clamp01(collision.relativeVelocity.magnitude / 5f), 3f, 60f);
        Destroy(this);
    }
}
