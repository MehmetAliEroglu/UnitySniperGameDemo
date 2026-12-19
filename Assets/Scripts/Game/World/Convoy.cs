using System.Collections.Generic;
using UnityEngine;

/// <summary>Konvoyun güzergâhı ve zamanlaması (WorldBuilder doldurur).</summary>
public class ConvoyPlan
{
    /// <summary>Yolun kontrol noktaları (sırayla).</summary>
    public readonly List<Vector3> path = new List<Vector3>();
    /// <summary>Konvoyun kısa süre durduğu kontrol noktası.</summary>
    public Vector3 checkpoint;
    public float stopTime = 9f;
    /// <summary>Görev başladıktan kaç saniye sonra yola çıkar.</summary>
    public float startDelay = 20f;
    public float cruiseSpeed = 9f;
    public float escapeSpeed = 16f;
}

/// <summary>
/// Hareketli hedef görevi: yoldan geçen araç konvoyu. Komutan ortadaki açık kasalı kamyonda.
/// - Görev başladıktan bir süre sonra yola çıkar, kontrol noktasında kısa süre durur.
/// - Alarm çalarsa hızlanıp kaçar. Komutanlı araç yolun sonuna ulaşırsa hedef kaçmış olur.
/// - Araçlar vurulabilir: motoru parçalanan araç durur, arkasındakiler sıkışır, içindekiler iner ve savaşır.
/// </summary>
public class Convoy : MonoBehaviour, IKeepAliveOnDeath
{
    public enum Phase { Waiting, Moving, Stopped, Fleeing, Escaped }

    public static Convoy Instance { get; private set; }

    public Phase State { get; private set; } = Phase.Waiting;
    public bool Escaped => State == Phase.Escaped;
    public EnemyHealth Vip { get; private set; }
    public ConvoyVehicle VipVehicle { get; private set; }
    /// <summary>Komutan araçtan indi mi (araç durdu / sıkıştı)? İndiyse artık kaçamaz.</summary>
    public bool VipOnFoot { get; private set; }
    public float StartsIn => Mathf.Max(0f, plan.startDelay - Elapsed);
    public float VipRemainingDistance => VipVehicle ? Mathf.Max(0f, path.Length - VipVehicle.distance) : 0f;
    public IReadOnlyList<ConvoyVehicle> Vehicles => vehicles;

    const float Spacing = 17f;
    const float Accel = 2.6f, Brake = 6f;

    ConvoyPlan plan;
    ConvoyPath path;
    readonly List<ConvoyVehicle> vehicles = new List<ConvoyVehicle>();
    SoldierStyle style;
    float sightRange;
    Transform levelRoot;
    float stopDistance;
    float stopTimer;
    bool stopDone;
    float localElapsed;

    float Elapsed => MissionManager.Instance ? MissionManager.Instance.ElapsedTime : localElapsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    public static Convoy Create(ConvoyPlan plan, SoldierStyle style, Transform levelRoot, float sightRange)
    {
        var go = new GameObject("Convoy");
        go.transform.SetParent(levelRoot, false);
        var convoy = go.AddComponent<Convoy>();
        convoy.Init(plan, style, levelRoot, sightRange);
        return convoy;
    }

    void Init(ConvoyPlan p, SoldierStyle s, Transform root, float sight)
    {
        Instance = this;
        plan = p;
        style = s;
        levelRoot = root;
        sightRange = sight;
        path = new ConvoyPath(p.path, 1f);
        stopDistance = path.ClosestDistance(p.checkpoint);

        // Öncü cip - komutanın açık kasalı kamyonu - arka kamyon
        ConvoyVehicle lead = AddVehicle("Cars/suv", 5.2f, 260f, "Convoy_Lead", Spacing * 2f, 1.3f);
        lead.hiddenCrew = 2;

        ConvoyVehicle vipTruck = AddVehicle("Cars/truck-flat", 7f, 320f, "Convoy_Commander", Spacing, 1f);
        vipTruck.hiddenCrew = 1;
        VipVehicle = vipTruck;
        SoldierBrain vip = AddRider(vipTruck, new Vector3(0f, 0f, -1.2f), 0f, true);
        AddRider(vipTruck, new Vector3(0.55f, 0f, -2.6f), 90f, false);
        Vip = vip ? vip.GetComponent<EnemyHealth>() : null;

        ConvoyVehicle rear = AddVehicle("Cars/truck", 7.2f, 360f, "Convoy_Rear", 0f, 0.9f);
        rear.hiddenCrew = 3;

        foreach (ConvoyVehicle v in vehicles) v.VehicleDisabled += OnVehicleDisabled;
    }

    ConvoyVehicle AddVehicle(string model, float size, float health, string name, float startDistance, float enginePitch)
    {
        ConvoyVehicle v = ConvoyVehicle.Create(model, size, health, transform, name, enginePitch);
        v.distance = startDistance;
        Place(v);
        vehicles.Add(v);
        return v;
    }

    SoldierBrain AddRider(ConvoyVehicle vehicle, Vector3 local, float localYaw, bool vip)
    {
        Vector3 seat = vehicle.SurfacePoint(local);
        var spawn = new SoldierSpawn
        {
            position = seat,
            yaw = vehicle.transform.eulerAngles.y + localYaw,
            stationary = true,
            isVip = vip
        };
        SoldierBrain brain = SoldierFactory.Create(spawn, style, vehicle.transform, sightRange, false);
        if (brain) vehicle.riders.Add(brain);
        return brain;
    }

    void OnEnable()
    {
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.AlarmRaised += OnAlarm;
    }

    void OnDisable()
    {
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.AlarmRaised -= OnAlarm;
        if (Instance == this) Instance = null;
    }

    // Araçta ölen asker araçtan ayrılır (yoksa ölüm, aracın bileşenlerini de kapatır ve ceset araçla gider)
    void OnEnemyKilled(EnemyHealth enemy, bool headshot)
    {
        if (!enemy) return;
        foreach (ConvoyVehicle v in vehicles)
        {
            if (!enemy.transform.IsChildOf(v.transform)) continue;
            enemy.transform.SetParent(levelRoot, true);
            v.riders.RemoveAll(r => !r || r.transform == enemy.transform);
            break;
        }
    }

    void OnAlarm(Vector3 position)
    {
        if (State == Phase.Escaped || State == Phase.Fleeing) return;
        bool wasWaiting = State == Phase.Waiting;
        State = Phase.Fleeing;
        if (wasWaiting) TagVip();
        MissionUI.Announce("<color=#FF5A4D>ALARM! KONVOY HIZLANIYOR</color>\n<size=22>Komutan bölgeden kaçmaya çalışıyor</size>");
    }

    void OnVehicleDisabled(ConvoyVehicle v)
    {
        MissionUI.Announce(v == VipVehicle
            ? "<color=#FFC74D>KOMUTANIN ARACI DURDU</color>\n<size=22>Hedef araçtan iniyor</size>"
            : "<color=#FFC74D>ARAÇ DURDURULDU</color>\n<size=22>Konvoy yolda sıkıştı</size>");
        Dismount(v);
    }

    void TagVip()
    {
        if (Vip && !Vip.IsDead) EnemyTag.Tag(Vip);
    }

    // =====================================================================
    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || GameTime.Paused) return;
        localElapsed += dt;
        if (MissionManager.Instance && !MissionManager.Instance.IsPlaying && State != Phase.Waiting) return;

        switch (State)
        {
            case Phase.Waiting:
                if (MissionManager.Instance && !MissionManager.Instance.IsPlaying) return;
                if (Elapsed >= plan.startDelay)
                {
                    State = Phase.Moving;
                    TagVip();
                    MissionUI.Announce("<color=#FFC74D>KONVOY YOLA ÇIKTI</color>\n<size=22>Komutan ortadaki açık kasalı kamyonda — hedefi işaretledik</size>");
                }
                return;
            case Phase.Escaped:
                return;
        }

        Drive(dt);
    }

    void Drive(float dt)
    {
        float maxSpeed = State == Phase.Fleeing ? plan.escapeSpeed : plan.cruiseSpeed;

        // Öncü aracın hedef hızı: kontrol noktasına yumuşakça yanaşıp durur
        ConvoyVehicle lead = vehicles[0];
        float leadTarget = maxSpeed;
        if (State == Phase.Stopped)
        {
            leadTarget = 0f;
            stopTimer -= dt;
            if (stopTimer <= 0f)
            {
                stopDone = true;
                State = Phase.Moving;
                MissionUI.Announce("<color=#FFC74D>KONVOY TEKRAR HAREKETE GEÇTİ</color>");
            }
        }
        else if (State == Phase.Moving && !stopDone && !lead.Disabled)
        {
            float remaining = stopDistance - lead.distance;
            if (remaining < -6f) stopDone = true;          // noktayı çoktan geçmiş (ör. oradan başladı)
            else if (remaining <= 0.8f)
            {
                leadTarget = 0f;                           // fren: tam durunca bekleme başlar
                if (lead.speed < 0.3f)
                {
                    State = Phase.Stopped;
                    stopTimer = plan.stopTime;
                    MissionUI.Announce($"<color=#9BE36B>KONVOY KONTROL NOKTASINDA DURDU</color>\n<size=22>~{plan.stopTime:0} saniyelik fırsat</size>");
                }
            }
            else leadTarget = Mathf.Min(maxSpeed, Mathf.Sqrt(2f * Brake * 0.6f * remaining));
        }

        for (int i = 0; i < vehicles.Count; i++)
        {
            ConvoyVehicle v = vehicles[i];
            float target;
            if (v.Disabled) target = 0f;
            else if (i == 0) target = leadTarget;
            else
            {
                // Öndekini izle: aradaki boşluğu koru (öndeki durduysa arkasında dur)
                ConvoyVehicle ahead = vehicles[i - 1];
                float gap = ahead.distance - v.distance - Spacing;
                target = Mathf.Clamp(ahead.speed + gap * 0.8f, 0f, maxSpeed * 1.15f);
                if (gap < 0f) target = 0f;
            }
            if (v.distance >= path.Length - 0.5f) target = 0f;

            float rate = target > v.speed ? Accel : (v.Disabled ? Brake * 1.4f : Brake);
            v.speed = Mathf.MoveTowards(v.speed, target, rate * dt);
            v.distance = Mathf.Min(path.Length, v.distance + v.speed * dt);
            Place(v);

            // Önü kapandığı için takılan araçtakiler (kaçarken ya da bir araç vurulmuşken) iner
            bool blocked = State != Phase.Stopped && v.speed < 0.2f && !v.Disabled && AnyDisabledAhead(i);
            v.stuckTime = blocked ? v.stuckTime + dt : 0f;
            if (v.stuckTime > 2.5f && !v.crewDismounted) Dismount(v);
        }

        // Komutan araçtayken yolun sonuna vardıysa: kaçtı
        if (VipVehicle && !VipOnFoot && Vip && !Vip.IsDead && VipVehicle.distance >= path.Length - 1f)
        {
            State = Phase.Escaped;
            MissionUI.Announce("<color=#FF5A4D>KONVOY BÖLGEDEN ÇIKTI</color>\n<size=22>Hedef kaçtı</size>");
        }
    }

    bool AnyDisabledAhead(int index)
    {
        for (int k = 0; k < index; k++) if (vehicles[k].Disabled) return true;
        return false;
    }

    void Place(ConvoyVehicle v)
    {
        Vector3 p = path.PointAt(v.distance);
        Vector3 dir = path.DirectionAt(v.distance);
        v.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir, Vector3.up));
    }

    /// <summary>Araçtakileri indirir: kasadakiler yere atlar, kabindekiler kapıdan çıkar; hepsi tetikte.</summary>
    void Dismount(ConvoyVehicle v)
    {
        if (v.crewDismounted) return;
        v.crewDismounted = true;

        Vector3 threat = GuessThreat();
        int index = 0;
        foreach (SoldierBrain rider in v.riders.ToArray())
        {
            if (!rider) continue;
            EnemyHealth h = rider.GetComponent<EnemyHealth>();
            if (h && h.IsDead) continue;
            rider.transform.SetParent(levelRoot, true);
            rider.Dismount(SidePoint(v, index++), threat);
            if (h == Vip) VipOnFoot = true;
        }
        if (v == VipVehicle) VipOnFoot = true;

        for (int c = 0; c < v.hiddenCrew; c++)
        {
            var spawn = new SoldierSpawn { position = SidePoint(v, index++), yaw = v.transform.eulerAngles.y + 90f, stationary = false };
            spawn.route = new[] { spawn.position };
            SoldierBrain crew = SoldierFactory.Create(spawn, style, levelRoot, sightRange, false);
            if (crew) crew.Dismount(spawn.position, threat);
        }
        v.hiddenCrew = 0;
        v.riders.Clear();
    }

    /// <summary>Aracın yanında, zeminde bir iniş noktası (sırayla sağ/sol, önden arkaya).</summary>
    Vector3 SidePoint(ConvoyVehicle v, int index)
    {
        float side = index % 2 == 0 ? 1f : -1f;
        float along = 1.5f - (index / 2) * 1.6f;
        Vector3 p = v.transform.position + v.transform.right * side * 2.2f + v.transform.forward * along;
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
            p.y = hit.point.y;
        return p;
    }

    /// <summary>Atışın kabaca nereden geldiği (oyuncunun çevresi): askerler oraya doğru tetikte durur.</summary>
    static Vector3 GuessThreat()
    {
        FixedControllerPro player = FindAnyObjectByType<FixedControllerPro>();
        Vector3 p = player ? player.transform.position : Vector3.zero;
        Vector2 r = Random.insideUnitCircle * 25f;
        return p + new Vector3(r.x, 0f, r.y);
    }

    public void OnOwnerDied() { }
}
