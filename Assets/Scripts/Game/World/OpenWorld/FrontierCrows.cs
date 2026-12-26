using UnityEngine;

/// <summary>
/// Harabe ve enkazlara tünemiş kargalar. Silah sesi ya da yaklaşan biri onları havalandırır, bir süre
/// daire çizip geri konarlar. Uzaktan bakan için de bir ipucudur: kargalar kalktıysa orada biri var.
/// </summary>
public class FrontierCrows : MonoBehaviour
{
    const int Count = 5;
    static Mesh wingMesh;

    class Bird { public Transform root, left, right; public Vector3 perch; public float phase, radius, height, speed; }
    readonly Bird[] birds = new Bird[Count];
    float flight;            // 0: tünemiş, 1: havada
    float airUntil;
    float checkTimer;
    Transform player;

    public static void Create(Vector3 position, Transform parent)
    {
        var go = new GameObject("Crows");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.AddComponent<FrontierCrows>();
    }

    void Start()
    {
        Material mat = WorldKit.Mat(new Color(0.05f, 0.05f, 0.06f), 0.2f);
        for (int i = 0; i < Count; i++)
        {
            var b = new Bird { root = new GameObject("Crow").transform, phase = Random.Range(0f, 6.28f), radius = Random.Range(7f, 15f), height = Random.Range(9f, 17f), speed = Random.Range(0.55f, 0.85f) };
            b.root.SetParent(transform, false);
            // Tüneyeceği yüzeyi ara; yoksa olduğu yerde kalır
            Vector3 p = transform.position + new Vector3(Random.Range(-1.6f, 1.6f), 2.5f, Random.Range(-1.6f, 1.6f));
            b.perch = Physics.Raycast(p, Vector3.down, out RaycastHit hit, 9f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point : p + Vector3.down * 2.5f;
            b.root.position = b.perch;
            b.root.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(b.root, false);
            body.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            body.transform.localScale = new Vector3(0.13f, 0.13f, 0.38f);
            body.GetComponent<Renderer>().sharedMaterial = mat;
            b.left = Wing(b.root, mat, -1f);
            b.right = Wing(b.root, mat, 1f);
            birds[i] = b;
        }
        FixedControllerPro c = FindAnyObjectByType<FixedControllerPro>();
        if (c) player = c.transform;
    }

    static Transform Wing(Transform parent, Material mat, float side)
    {
        if (!wingMesh)
        {
            wingMesh = new Mesh { name = "CrowWing" };
            wingMesh.vertices = new[] { new Vector3(0f, 0f, 0.1f), new Vector3(0.45f, 0f, 0.02f), new Vector3(0f, 0f, -0.12f) };
            wingMesh.triangles = new[] { 0, 1, 2, 2, 1, 0 };
            wingMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up };
            wingMesh.RecalculateBounds();
        }
        var go = new GameObject("Wing");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        go.transform.localScale = new Vector3(side, 1f, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = wingMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    void OnEnable() => GameEvents.GunshotNoise += OnShot;
    void OnDisable() => GameEvents.GunshotNoise -= OnShot;

    void OnShot(Vector3 position, float radius)
    {
        if ((position - transform.position).sqrMagnitude < radius * radius) Scare();
    }

    void Scare()
    {
        if (flight < 0.1f) Sfx.Play3D(AmbienceSynth.Crow, transform.position, 0.8f, 12f, 260f);
        airUntil = Time.time + Random.Range(14f, 24f);
    }

    void Update()
    {
        if (GameTime.Paused || birds[0] == null) return;
        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = 0.4f;
            if (player && (player.position - transform.position).sqrMagnitude < 13f * 13f) Scare();
        }
        bool air = Time.time < airUntil;
        if (!air && flight <= 0f) return;
        flight = Mathf.MoveTowards(flight, air ? 1f : 0f, Time.deltaTime * (air ? 0.45f : 0.22f));
        float lift = Mathf.SmoothStep(0f, 1f, flight);

        foreach (Bird b in birds)
        {
            float a = b.phase + Time.time * b.speed;
            Vector3 circle = transform.position + new Vector3(Mathf.Cos(a) * b.radius, b.height + Mathf.Sin(a * 1.7f) * 1.5f, Mathf.Sin(a) * b.radius);
            Vector3 next = Vector3.Lerp(b.perch, circle, lift);
            Vector3 dir = next - b.root.position;
            if (dir.sqrMagnitude > 1e-6f) b.root.rotation = Quaternion.Slerp(b.root.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
            b.root.position = next;
            float flap = flight > 0f ? Mathf.Sin(Time.time * 15f + b.phase * 5f) * 42f : -65f;
            b.left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            b.right.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
        if (flight <= 0f)
            foreach (Bird b in birds) b.root.rotation = Quaternion.Euler(0f, b.phase * 57f, 0f);
    }
}
