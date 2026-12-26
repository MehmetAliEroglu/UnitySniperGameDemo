using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Düşman el bombası: kavisle uçar, seker, fünyesi bitince patlar. Yakınındaysan HUD yönünü ve uzaklığını
/// gösterir; siper almak ya da birkaç adım kaçmak kurtarır. Amaç öldürmek değil, yerinden etmek.
/// </summary>
public class Grenade : MonoBehaviour
{
    public static readonly List<Grenade> All = new List<Grenade>();

    const float FuseAfterLanding = 1.7f;
    const float Radius = 6.5f;
    const float MaxDamage = 55f;

    /// <summary>Patlamaya kalan süre (sn).</summary>
    public float Remaining { get; private set; }
    Transform thrower;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public static void Throw(Vector3 from, Vector3 target, Transform thrower)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Grenade";
        go.transform.position = from;
        go.transform.localScale = Vector3.one * 0.13f;
        go.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(0.16f, 0.2f, 0.12f), 0.4f, 0.4f);
        go.layer = 2;   // mermi ve görüş ışınlarını kesmesin

        float flat = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(target.x, 0f, target.z));
        float t = Mathf.Clamp(0.7f + flat / 22f, 1.1f, 2.6f);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.4f;
        rb.angularDamping = 1.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = (target - from) / t - 0.5f * Physics.gravity * t;
        rb.angularVelocity = Random.insideUnitSphere * 12f;
        var mat = new PhysicsMaterial { bounciness = 0.15f, dynamicFriction = 0.9f, staticFriction = 0.9f, bounceCombine = PhysicsMaterialCombine.Minimum };
        go.GetComponent<Collider>().material = mat;
        if (thrower) foreach (Collider c in thrower.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(go.GetComponent<Collider>(), c);

        var g = go.AddComponent<Grenade>();
        g.thrower = thrower;
        g.Remaining = t + FuseAfterLanding;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        Remaining -= Time.deltaTime;
        if (Remaining <= 0f) Explode();
    }

    void Explode()
    {
        Vector3 p = transform.position;
        ImpactFX.Explosion(p);
        Sfx.Play3D(Sfx.Explosion, p, 1f, 12f, 260f);

        FixedControllerPro player = FindAnyObjectByType<FixedControllerPro>();
        if (player && player.playerCamera)
        {
            Vector3 eye = player.playerCamera.transform.position;
            Vector3 feet = player.transform.position - Vector3.up * player.EyeAboveFeet;
            // Gövde çizgisine uzaklık: yatarken de doğru
            Vector3 body = new Vector3(eye.x, Mathf.Clamp(p.y, feet.y, eye.y), eye.z);
            float d = Vector3.Distance(p, body);
            if (d < Radius && player.TryGetComponent(out PlayerHealth health))
            {
                float amount = Mathf.Lerp(MaxDamage, 6f, d / Radius);
                if (Shielded(p + Vector3.up * 0.25f, eye, player) && Shielded(p + Vector3.up * 0.25f, body + Vector3.up * 0.2f, player)) amount *= 0.2f;
                health.TakeDamage(amount, p);
            }
            if (d < 30f && player.playerCamera.TryGetComponent(out CameraRecoil shake)) shake.AddShake(Mathf.Lerp(0.9f, 0.1f, d / 30f));
        }
        GameEvents.RaiseBulletImpact(p);
        Destroy(gameObject);
    }

    static bool Shielded(Vector3 from, Vector3 to, FixedControllerPro player)
    {
        Vector3 d = to - from;
        foreach (RaycastHit h in Physics.RaycastAll(from, d.normalized, d.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            if (System.Array.IndexOf(player.OwnColliders, h.collider) >= 0 || h.collider.GetComponentInParent<EnemyHealth>()) continue;
            return true;
        }
        return false;
    }
}
