using UnityEngine;

/// <summary>
/// Hayatta kalma: asker taşıyan baskın kamyonu. Uzaktan tepeye doğru gelir, indirme noktasında durup
/// askerlerini bırakır. Yolda motoru vurulup durdurulursa askerler orada (daha uzakta) iner.
/// Kamyon olduğu yerde kalır ve sonraki dalgalarda siper olur.
/// </summary>
public class RaidTruck : MonoBehaviour, IKeepAliveOnDeath
{
    public int crew = 4;
    public bool CrewDeployed { get; private set; }
    public int WaveSpawned { get; private set; }

    ConvoyVehicle vehicle;
    SurvivalDirector director;
    Vector3 from, to;
    float traveled, length;
    const float CruiseSpeed = 12f;

    public static RaidTruck Create(Vector3 from, Vector3 to, Transform root, int crew, SurvivalDirector director)
    {
        ConvoyVehicle v = ConvoyVehicle.Create("Cars/truck", 7.2f, 300f, root, "RaidTruck", 0.95f);
        if (MissionManager.Instance) MissionManager.Instance.Record?.TrackVehicle(v);
        var truck = v.gameObject.AddComponent<RaidTruck>();
        truck.vehicle = v;
        truck.director = director;
        truck.from = from;
        truck.to = to;
        truck.crew = crew;
        truck.length = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
        truck.WaveSpawned = director ? director.Wave : 0;
        v.VehicleDisabled += _ => truck.Deploy();
        truck.Place();
        MissionUI.Announce("<color=#FFC74D>ASKER KAMYONU YAKLAŞIYOR</color>\n<size=22>Motorunu vurursan askerler uzakta iner</size>");
        return truck;
    }

    void Update()
    {
        if (GameTime.Paused || CrewDeployed || vehicle.Disabled) return;
        MissionManager m = MissionManager.Instance;
        if (m && !m.IsPlaying) return;

        float dt = Time.deltaTime;
        float remaining = length - traveled;
        // İndirme noktasına yumuşakça yanaşır
        float target = Mathf.Min(CruiseSpeed, Mathf.Sqrt(2f * 4f * Mathf.Max(0f, remaining)));
        vehicle.speed = Mathf.MoveTowards(vehicle.speed, target, (target > vehicle.speed ? 3f : 6f) * dt);
        traveled = Mathf.Min(length, traveled + vehicle.speed * dt);
        Place();

        if (remaining <= 0.5f && vehicle.speed < 0.3f) Deploy();
    }

    void Place()
    {
        Vector3 dir = to - from; dir.y = 0f;
        Vector3 p = from + dir.normalized * traveled;
        if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, ~(1 << 2), QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
            p.y = hit.point.y;
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized, Vector3.up));
    }

    /// <summary>Askerler kamyondan iner ve tepeye hücum eder.</summary>
    void Deploy()
    {
        if (CrewDeployed) return;
        CrewDeployed = true;
        vehicle.speed = 0f;
        if (!director) return;
        for (int i = 0; i < crew; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 p = transform.position + transform.right * side * 2.4f - transform.forward * (1f + (i / 2) * 1.5f);
            director.SpawnAssaulter(p, Random.value < 0.3f);
        }
    }

    public void OnOwnerDied() { }
}
