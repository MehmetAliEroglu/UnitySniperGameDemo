using System.Collections.Generic;
using UnityEngine;

/// <summary>Ölüm anında kendi fiziğini yöneten bileşenler (EnemyHealth varsayılan devrilmeyi uygulamaz).</summary>
public interface IDeathReaction
{
    void OnDeath(Vector3 hitPoint, Vector3 hitDirection, bool headshot);
}

/// <summary>
/// Karakter iskeletinden otomatik ragdoll kurar (kalça, gövde, kafa, kollar, bacaklar).
/// Canlıyken parçalar kinematiktir ve animasyonu takip eder (aynı zamanda isabet kutularıdır:
/// kafa, gövde, kol, bacak ayrı ayrı vurulabilir). Ölünce animasyon durur, parçalar fiziğe geçer;
/// vücut merminin yönüne doğru, eklemleri sınırlı şekilde gerçekçi biçimde yığılır.
/// Tüfek elden düşer, vücut yere çarpınca ses çıkar.
/// </summary>
public class Ragdoll : MonoBehaviour, IDeathReaction
{
    class Part
    {
        public Transform bone;
        public Rigidbody body;
        public Collider collider;
    }

    readonly List<Part> parts = new List<Part>();
    readonly Dictionary<Transform, Part> byBone = new Dictionary<Transform, Part>();
    Animator animator;
    SoldierAnimator soldierAnimator;
    Transform weapon;
    Vector3 lastPos, velocity;
    bool active;

    public bool IsBuilt => parts.Count >= 6;
    public Transform HeadBone { get; private set; }
    /// <summary>Yaşarken yürüme hızı (m/sn).</summary>
    public Vector3 Velocity => active ? Vector3.zero : velocity;
    public Rigidbody Hips => parts.Count > 0 ? parts[0].body : null;

    // =====================================================================
    #region Kurulum
    /// <summary>Quaternius tipi iskelet için ragdoll kurar. Başarısızsa null döner.</summary>
    public static Ragdoll Build(GameObject owner, Transform modelRoot, Animator animator, Transform weapon)
    {
        Transform Bone(string n) => FindDeep(modelRoot, n);
        Transform hips = Bone("Hips"), torso = Bone("Torso"), head = Bone("Head");
        if (!hips || !torso || !head) return null;

        var rag = owner.AddComponent<Ragdoll>();
        rag.animator = animator;
        rag.weapon = weapon;
        rag.HeadBone = head;

        float s = Mathf.Max(0.0001f, hips.lossyScale.x); // dünya → kemik yerel ölçeği

        // Gövde parçaları
        rag.AddBox(hips, Bone("Abdomen") ?? torso, 15f, 0.32f / s, 0.22f / s, null);
        rag.AddBox(torso, Bone("Neck") ?? head, 16f, 0.34f / s, 0.24f / s, hips);
        rag.AddHead(modelRoot, head, Bone("Head_end"), 5f, 0.13f / s, torso);

        // Kollar
        foreach (string side in new[] { "L", "R" })
        {
            Transform upper = Bone("UpperArm." + side), lower = Bone("LowerArm." + side), fist = Bone("Fist." + side);
            if (upper && lower) rag.AddLimb(upper, lower, 2.5f, 0.18f, torso, 40f, 70f, 50f);
            if (lower && fist) rag.AddLimb(lower, fist, 2f, 0.16f, upper, 10f, 70f, 8f);
        }

        // Bacaklar
        foreach (string side in new[] { "L", "R" })
        {
            Transform upper = Bone("UpperLeg." + side), lower = Bone("LowerLeg." + side), foot = Bone("Foot." + side);
            if (upper && lower) rag.AddLimb(upper, lower, 7f, 0.2f, hips, 15f, 55f, 25f);
            if (lower && foot) rag.AddLimb(lower, foot, 4f, 0.17f, upper, 5f, 65f, 6f);
        }

        if (!rag.IsBuilt)
        {
            rag.Teardown();
            Destroy(rag);
            return null;
        }

        // Parçalar birbirine çarpıp titremesin
        for (int i = 0; i < rag.parts.Count; i++)
            for (int j = i + 1; j < rag.parts.Count; j++)
                Physics.IgnoreCollision(rag.parts[i].collider, rag.parts[j].collider);

        rag.lastPos = owner.transform.position;
        return rag;
    }

    Part NewPart(Transform bone, float mass, Transform parentBone)
    {
        var rb = bone.gameObject.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.isKinematic = true;
        rb.useGravity = true;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.9f;
        rb.maxAngularVelocity = 15f;
        rb.solverIterations = 12;
        rb.solverVelocityIterations = 4;
        rb.interpolation = RigidbodyInterpolation.None; // canlıyken animasyon sürer; ölünce açılır
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var part = new Part { bone = bone, body = rb };
        parts.Add(part);
        byBone[bone] = part;
        return part;
    }

    void Connect(Part part, Transform parentBone, Vector3 twistAxis, float twist, float swing1, float swing2)
    {
        if (!parentBone || !byBone.TryGetValue(parentBone, out Part parent)) return;

        var joint = part.bone.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = parent.body;
        joint.axis = twistAxis;
        joint.swingAxis = Perpendicular(twistAxis);
        joint.lowTwistLimit = new SoftJointLimit { limit = -twist };
        joint.highTwistLimit = new SoftJointLimit { limit = twist };
        joint.swing1Limit = new SoftJointLimit { limit = swing1 };
        joint.swing2Limit = new SoftJointLimit { limit = swing2 };
        joint.enableProjection = true;
        joint.projectionDistance = 0.05f;
        joint.projectionAngle = 15f;
        joint.enablePreprocessing = false;
    }

    void AddBox(Transform bone, Transform toward, float mass, float width, float depth, Transform parentBone)
    {
        Part part = NewPart(bone, mass, parentBone);
        Vector3 local = toward ? bone.InverseTransformPoint(toward.position) : Vector3.up * (0.25f / Mathf.Max(0.0001f, bone.lossyScale.x));
        int axis = MajorAxis(local);
        float length = Mathf.Max(Mathf.Abs(local[axis]), width * 0.5f);

        var box = bone.gameObject.AddComponent<BoxCollider>();
        Vector3 size = new Vector3(width, width, width);
        size[axis] = length;
        int other = (axis + 1) % 3;
        size[other] = depth;
        box.size = size;
        box.center = local * 0.5f;
        part.collider = box;
        Connect(part, parentBone, AxisVector(axis), 15f, 20f, 20f);
    }

    void AddHead(Transform modelRoot, Transform bone, Transform end, float mass, float radius, Transform parentBone)
    {
        Part part = NewPart(bone, mass, parentBone);
        var sphere = bone.gameObject.AddComponent<SphereCollider>();
        Vector3 up;
        // Do not fit the sphere to camouflage, lenses or helmets.
        if (!modelRoot.GetComponent<KuzgunVisual>() && TryFitBoneVolume(modelRoot, bone, out Vector3 center, out float fitted))
        {
            // Modelin gerçek kafası (kask dahil): stilize büyük kafalar da tam kaplanır
            sphere.center = center;
            sphere.radius = fitted;
            up = center;
        }
        else
        {
            up = end ? bone.InverseTransformPoint(end.position) * 0.5f : bone.InverseTransformDirection(Vector3.up) * radius;
            sphere.center = up;
            // Kafa boyu biliniyorsa ona göre, yoksa cömert varsayılan
            float headSize = end ? bone.InverseTransformPoint(end.position).magnitude : 0f;
            sphere.radius = Mathf.Max(radius * 1.15f, headSize * 0.55f);
        }
        part.collider = sphere;
        bone.gameObject.tag = "Head";   // kafadan vuruş
        Connect(part, parentBone, AxisVector(MajorAxis(up)), 30f, 30f, 30f);
    }

    /// <summary>
    /// Skinned mesh'te ağırlıklı olarak bu kemiğe bağlı köşe noktalarından kemik uzayında küre çıkarır
    /// (kafa isabet kutusunun görsel kafaya birebir oturması için). Mesh okunamazsa false.
    /// </summary>
    public static bool TryFitBoneVolume(Transform modelRoot, Transform bone, out Vector3 center, out float radius)
    {
        center = Vector3.zero;
        radius = 0f;
        bool any = false;
        Bounds b = new Bounds();
        foreach (SkinnedMeshRenderer smr in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = smr.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            Transform[] bones = smr.bones;
            int index = System.Array.IndexOf(bones, bone);
            if (index < 0) continue;

            Matrix4x4 bind = mesh.bindposes[index];
            Vector3[] verts = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            if (weights.Length != verts.Length) continue;
            for (int i = 0; i < verts.Length; i++)
            {
                BoneWeight w = weights[i];
                float wHead = (w.boneIndex0 == index ? w.weight0 : 0f) + (w.boneIndex1 == index ? w.weight1 : 0f)
                            + (w.boneIndex2 == index ? w.weight2 : 0f) + (w.boneIndex3 == index ? w.weight3 : 0f);
                if (wHead < 0.5f) continue;
                Vector3 p = bind.MultiplyPoint3x4(verts[i]);   // kemik uzayı (bağlama pozu)
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
        if (!any || b.size.sqrMagnitude < 1e-8f) return false;

        center = b.center;
        Vector3 e = b.extents;
        // Ortalama yarıçap + küçük pay: köşelere atılan atışlar da sayılsın
        radius = (e.x + e.y + e.z) / 3f * 1.12f;
        return true;
    }

    void AddLimb(Transform bone, Transform end, float mass, float radiusRatio, Transform parentBone, float twist, float swing1, float swing2)
    {
        Part part = NewPart(bone, mass, parentBone);
        Vector3 local = bone.InverseTransformPoint(end.position);
        int axis = MajorAxis(local);
        float length = Mathf.Abs(local[axis]);

        var capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = axis;
        capsule.radius = Mathf.Max(0.0001f, length * radiusRatio);
        capsule.height = length + capsule.radius;
        capsule.center = local * 0.5f;
        part.collider = capsule;
        Connect(part, parentBone, AxisVector(axis), twist, swing1, swing2);
    }

    void Teardown()
    {
        foreach (Part p in parts)
        {
            if (p.bone.TryGetComponent(out CharacterJoint j)) Destroy(j);
            if (p.collider) Destroy(p.collider);
            if (p.body) Destroy(p.body);
        }
        parts.Clear();
    }
    #endregion

    // =====================================================================
    void LateUpdate()
    {
        if (active) return;
        // Ölüm anında vücut, yürüdüğü hızla devrilmeye devam etsin diye hızı takip et
        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            velocity = (transform.position - lastPos) / dt;
            lastPos = transform.position;
        }
    }

    public void OnDeath(Vector3 hitPoint, Vector3 hitDirection, bool headshot)
    {
        if (active) return;
        active = true;

        if (!soldierAnimator) soldierAnimator = GetComponent<SoldierAnimator>();
        if (soldierAnimator) soldierAnimator.StopForRagdoll();
        if (animator) animator.enabled = false;

        // Kök gövde collider'ı varsa (eski kurulum) ragdoll'u engellemesin
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;

        Vector3 dir = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : -transform.forward;
        Vector3 inherited = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), 5f);

        Part hitPart = null;
        float best = float.MaxValue;
        foreach (Part p in parts)
        {
            p.body.isKinematic = false;
            p.body.interpolation = RigidbodyInterpolation.Interpolate;
            p.body.linearVelocity = inherited;
            p.body.angularVelocity = Vector3.zero;
            float d = (p.collider.ClosestPoint(hitPoint) - hitPoint).sqrMagnitude;
            if (d < best) { best = d; hitPart = p; }
        }

        // Mermi: vurulan parça geriye savrulur, gövde hafifçe itilir. Asıl düşüşü yerçekimi yapar.
        if (hitPart != null) hitPart.body.AddForce(dir * (headshot ? 3.5f : 4.5f), ForceMode.VelocityChange);
        if (parts.Count > 0) parts[0].body.AddForce(dir * 1.6f, ForceMode.VelocityChange);

        DropWeapon(dir);
        BodyFallSound.Attach(parts[0].body, transform);
    }

    /// <summary>
    /// Araç çarpması: ölümden hemen sonra bütün vücuda aracın yönünde hız verir. Tampon bacaklara vurur, gövde kaputa doğru
    /// geriden gelir. limit: hiçbir uzuv bundan hızlı gidemez (m/sn).
    /// </summary>
    public void Throw(Vector3 forward, float up, float limit, Vector3 point)
    {
        if (!active) return;
        Vector3 spin = Vector3.Cross(Vector3.up, forward);
        float speed = forward.magnitude;
        float low = float.MaxValue, high = float.MinValue;
        foreach (Part p in parts)
        {
            low = Mathf.Min(low, p.body.worldCenterOfMass.y);
            high = Mathf.Max(high, p.body.worldCenterOfMass.y);
        }
        foreach (Part p in parts)
        {
            float height = Mathf.InverseLerp(low, high, p.body.worldCenterOfMass.y);   // 0 ayak, 1 baş
            p.body.maxLinearVelocity = limit;
            p.body.linearVelocity = forward * Mathf.Lerp(1.08f, 0.86f, height) + Vector3.up * (up * Mathf.Lerp(1.15f, 0.9f, height));
            p.body.angularVelocity = spin.normalized * -Mathf.Min(5f, speed * 0.3f) + Random.insideUnitSphere * Mathf.Min(1.5f, speed * 0.12f);
        }
    }

    /// <summary>Araç hâlâ vücuda değiyorsa onu en az bu hızla önünde götürür (araç etkilenmez).</summary>
    public void Carry(Vector3 direction, float speed, float up)
    {
        if (!active) return;
        foreach (Part p in parts)
        {
            Vector3 v = p.body.linearVelocity;
            float along = Vector3.Dot(v, direction);
            if (along < speed) v += direction * (speed - along);
            if (v.y < up) v.y = up;
            p.body.linearVelocity = v;
        }
    }

    void DropWeapon(Vector3 dir)
    {
        if (!weapon) return;
        var visual = weapon.GetComponentInParent<KuzgunVisual>();
        if (visual) visual.ReleaseWeapon();
        weapon.SetParent(transform.parent, true);
        var col = weapon.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(0.08f, 0.12f, 0.9f);
        var rb = weapon.gameObject.AddComponent<Rigidbody>();
        rb.mass = 4f;
        rb.angularDamping = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.linearVelocity = velocity * 0.5f + dir * 1.2f + Vector3.up * 0.8f;
        rb.angularVelocity = Random.insideUnitSphere * 3f;
        foreach (Part p in parts) Physics.IgnoreCollision(col, p.collider);
        Destroy(weapon.gameObject, 20f);
    }

    // =====================================================================
    static Transform FindDeep(Transform t, string n)
    {
        if (t.name == n) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = FindDeep(t.GetChild(i), n);
            if (r) return r;
        }
        return null;
    }

    static int MajorAxis(Vector3 v)
    {
        Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        return a.x >= a.y && a.x >= a.z ? 0 : (a.y >= a.z ? 1 : 2);
    }

    static Vector3 AxisVector(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
    static Vector3 Perpendicular(Vector3 axis) => Mathf.Abs(axis.x) > 0.5f ? Vector3.up : Vector3.right;
}
