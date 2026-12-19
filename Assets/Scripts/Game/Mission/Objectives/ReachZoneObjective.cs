using UnityEngine;

/// <summary>
/// Bir bölgeye ulaş (atış noktası, kaçış noktası...). Bu bileşeni dünyada konumlandırılmış ayrı bir objeye koy
/// (MissionManager'ın alt objesi olmalı). Objede Collider varsa onun sınırları kullanılır, yoksa yarıçap.
/// </summary>
public class ReachZoneObjective : Objective
{
    [Tooltip("Collider yoksa kullanılacak bölge yarıçapı (metre).")]
    public float radius = 3f;
    [Tooltip("Açıksa diğer zorunlu hedefler bitmeden bu bölge sayılmaz (kaçış noktası gibi).")]
    public bool waitForOtherGoals = true;

    Collider zone;
    Transform player;
    float distance;

    public override string DefaultDescription => waitForOtherGoals ? "Kaçış noktasına ulaş" : "Hedef noktaya ulaş";
    public override bool IsLocked => waitForOtherGoals && Mission && !Mission.AreOtherRequiredGoalsComplete(this);
    public override string Progress => IsLocked || !player ? "" : $"{Mathf.RoundToInt(distance)} m";

    public override void Begin(MissionManager mission)
    {
        base.Begin(mission);
        zone = GetComponent<Collider>();
        if (zone) zone.isTrigger = true;
        FixedControllerPro controller = FindAnyObjectByType<FixedControllerPro>();
        if (controller) player = controller.transform;
    }

    public override void Tick(float deltaTime)
    {
        if (State != Status.Active || !player) return;

        Vector3 p = player.position;
        distance = zone ? Vector3.Distance(zone.ClosestPoint(p), p) : Mathf.Max(0f, Vector3.Distance(transform.position, p) - radius);

        if (!IsLocked && distance <= 0.01f) Complete();
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (GetComponent<Collider>()) return;
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endif
}
