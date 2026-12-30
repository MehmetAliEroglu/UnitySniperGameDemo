using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Asker yapay zekâsı.
/// Devriye → Şüphe ("?") → Tetikte (siper alır) → Çatışma ("!", alarm, ateş).
/// - Görüş: görüş mesafesi ve açısı içinde, arada engel yoksa oyuncuyu fark etmeye başlar.
///   Uzaktaysan, eğiliyorsan ya da hareketsizsen daha geç fark eder.
/// - Yakınına mermi düşerse ya da yanındaki arkadaşı vurulursa tetikte olur, siper alır.
/// - Arkadaşının vurulduğunu GÖRÜRSE kısa süre sonra alarm verir (önce onu vurursan alarm çalmaz).
/// - Silah sesini yakından duyarsa (veya alarm çalarsa) doğrudan çatışmaya girer ve ateş eder.
/// </summary>
public partial class SoldierBrain : MonoBehaviour
{
    public enum State { Patrol, Suspicious, Alert, Combat }

    public static readonly List<SoldierBrain> All = new List<SoldierBrain>();

    // Kariyer yetenekleri (Gölge dalı): LevelDirector her görevde ayarlar
    public static float PlayerDetectionMultiplier = 1f;
    public static float AlarmDelayMultiplier = 1f;
    public static float ProneDetectionMultiplier = 1f;

    /// <summary>
    /// Açık arazi kuralları: askerler ağaçların etrafından dolanır, izini kaybedince bir süre sonra
    /// günlük işine döner. Küçük bölümlerde kapalıdır (davranış değişmez).
    /// </summary>
    public static bool OpenWorld;

    /// <summary>Pasif (atış poligonu hedefi): devriye gezer ama görmez, duymaz, karşılık vermez.</summary>
    [System.NonSerialized] public bool Passive;

    [Header("Hareket")]
    public float walkSpeed = 1.5f;
    public float runSpeed = 4.2f;
    public float turnSpeed = 220f;

    [Header("Algı")]
    public float sightRange = 100f;
    public float fieldOfView = 120f;
    [Tooltip("En yakın mesafede tam fark etme süresi (sn).")]
    public float fastDetectTime = 2f;
    [Tooltip("Görüş mesafesinin sonunda tam fark etme süresi (sn).")]
    public float slowDetectTime = 14f;
    public float hearingRange = 25f;
    [Tooltip("Seni tam fark eden askerin telsizle alarm vermesi için geçen süre. Bu sürede vurursan alarm çalmaz.")]
    public float alarmDelay = 3.5f;

    [Header("Çatışma")]
    public float shootRange = 160f;
    public float damage = 16f;
    public float baseAccuracy = 0.45f;
    public Vector2 fireInterval = new Vector2(1.6f, 3.2f);

    public State CurrentState => state;
    public float Awareness => awareness;
    public bool IsVip { get; private set; }
    /// <summary>Karşı keskin nişancı mı?</summary>
    public bool IsSniper { get; private set; }
    /// <summary>Nişancı şu an oyuncuya nişan alıyor (HUD uyarısı).</summary>
    public bool IsAimingAtPlayer { get; private set; }
    /// <summary>Herhangi bir nişancı oyuncuyu hedefliyor mu? (0-1 nişan ilerlemesi, yoksa -1)</summary>
    public static float SniperAimProgress
    {
        get
        {
            float best = -1f;
            foreach (SoldierBrain s in All)
                if (s.IsAimingAtPlayer) best = Mathf.Max(best, s.sniperAim / SniperAimTime);
            return best;
        }
    }
    public Transform Head => head;
    /// <summary>Arkadaşının vurulduğunu gördü, alarm vermek üzere.</summary>
    public float WitnessProgress
    {
        get
        {
            float w = witnessTimer > 0f ? 1f - witnessTimer / WitnessDelay : 0f;
            float a = alarmTimer > 0f ? 1f - alarmTimer / Mathf.Max(0.01f, alarmDelay) : 0f;
            return Mathf.Max(w, a);
        }
    }
    /// <summary>Alarm vermek üzere (telsiz geri sayımı sürüyor).</summary>
    public bool IsCallingAlarm => alarmTimer > 0f;

    const float WitnessDelay = 3.5f;
    static readonly List<Vector3> coverPoints = new List<Vector3>();
    static readonly HashSet<int> takenCover = new HashSet<int>();

    State state = State.Patrol;
    float awareness;
    Vector3[] route;
    int routeIndex;
    float waitTimer;
    bool stationary, preview;
    float waitMin, waitMax, restMin, restMax;
    int restIndex;
    int detourSide = 1;
    float baseYaw, lookYaw, lookTimer;
    float stateTimer;
    Vector3 lastKnownPlayerPos;
    bool hasCover;
    int coverIndex = -1;
    Vector3 moveTarget;
    bool moving, running, crouched;
    float crouchBlend;
    float witnessTimer;
    float engagedTime, reactionTimer;
    float alarmTimer;
    float blockedTimer;
    readonly RaycastHit[] castHits = new RaycastHit[8];
    readonly Collider[] overlapHits = new Collider[8];
    float perceptionTimer;
    bool canSeePlayer;
    float playerDistance;
    float walkPhase;

    Transform visual, legL, legR, muzzle, head;
    SoldierAnimator anim;
    CapsuleCollider body;
    FixedControllerPro player;
    PlayerHealth playerHealth;
    Transform playerEye;
    Collider[] playerColliders;
    LineRenderer tracer;
    float tracerTimer;
    Light flash;
    static Material tracerMaterial;

    // =====================================================================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        All.Clear();
        coverPoints.Clear();
        takenCover.Clear();
        claims.Clear();
        OpenWorld = false;
    }

    /// <summary>Seviyenin siper noktaları (WorldBuilder belirler).</summary>
    public static void SetCoverPoints(IEnumerable<Vector3> points)
    {
        coverPoints.Clear();
        takenCover.Clear();
        coverPoints.AddRange(points);
    }

    public void Setup(SoldierSpawn spawn, Transform visualRoot, Transform leftLeg, Transform rightLeg, Transform muzzlePoint,
                      Transform headTransform, float sight, bool isPreview)
    {
        visual = visualRoot;
        legL = leftLeg;
        legR = rightLeg;
        muzzle = muzzlePoint;
        head = headTransform;
        sightRange = sight;
        preview = isPreview;
        IsVip = spawn.isVip;
        stationary = spawn.stationary || spawn.route == null || spawn.route.Length < 2;
        route = spawn.route;
        baseYaw = lookYaw = guardYaw = spawn.yaw;
        accuracyScale = spawn.accuracy;
        warningShots = spawn.warningShots;
        if (TryGetComponent(out EnemyHealth ownHealth)) ownHealth.Wounded += OnWounded;
        waitMin = spawn.waitMin; waitMax = spawn.waitMax;
        restMin = spawn.restMin; restMax = spawn.restMax; restIndex = spawn.restIndex;
        if (IsVip) { walkSpeed *= 0.8f; damage *= 0.6f; }
        if (spawn.sniper) MakeSniper();

        body = GetComponent<CapsuleCollider>();
        var rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;   // hareketli collider: fizik motoru için doğru yöntem

        waitTimer = Random.Range(0f, 2f);
    }

    /// <summary>Hazır karakter modeli kullanılıyorsa animasyonları bu bileşen oynatır.</summary>
    public void SetAnimator(SoldierAnimator animator) => anim = animator;

    void OnEnable()
    {
        All.Add(this);
        GameEvents.BulletImpact += OnBulletImpact;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.GunshotNoise += OnGunshot;
        GameEvents.AlarmRaised += OnAlarm;
    }

    void OnDisable()
    {
        All.Remove(this);
        GameEvents.BulletImpact -= OnBulletImpact;
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.GunshotNoise -= OnGunshot;
        GameEvents.AlarmRaised -= OnAlarm;
        ReleaseCover();
        if (tracer) tracer.enabled = false;
        if (flash) flash.enabled = false;
    }

    // =====================================================================
    void Update()
    {
        if (GameTime.Paused) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        FindPlayer();
        if (Passive)
        {
            UpdatePatrol(dt);
            Move(dt);
            Animate(dt);
            return;
        }
        Perceive(dt);

        switch (state)
        {
            case State.Patrol: UpdatePatrol(dt); break;
            case State.Suspicious: UpdateSuspicious(dt); break;
            case State.Alert: UpdateAlert(dt); break;
            case State.Combat: UpdateCombat(dt); break;
        }

        if (witnessTimer > 0f)
        {
            witnessTimer -= dt;
            if (witnessTimer <= 0f) EnterCombat(true);
        }

        // Fark eden asker telsize uzanır: geri sayım bitmeden vurulursa alarm çalmaz
        if (alarmTimer > 0f)
        {
            alarmTimer -= dt;
            if (alarmTimer <= 0f && !preview) GameEvents.RaiseAlarm(transform.position);
        }

        Move(dt);
        Animate(dt);
        UpdateEffects(dt);
        if (IsSniper) UpdateGlint();
    }

    void FindPlayer()
    {
        if (preview || player) return;
        player = FindAnyObjectByType<FixedControllerPro>();
        if (!player) return;
        playerHealth = player.GetComponent<PlayerHealth>();
        playerEye = player.playerCamera ? player.playerCamera.transform : player.transform;
        playerColliders = player.OwnColliders;
    }

    // =====================================================================
    #region Algı
    Vector3 EyePos => head ? head.position : transform.position + Vector3.up * 1.65f;

    void Perceive(float dt)
    {
        if (!player) return;

        perceptionTimer -= dt;
        if (perceptionTimer <= 0f)
        {
            perceptionTimer = 0.1f;
            canSeePlayer = CheckLineOfSight(out playerDistance);
        }

        if (state == State.Combat)
        {
            if (canSeePlayer) lastKnownPlayerPos = player.transform.position;
            return;
        }

        corpseTimer -= dt;
        if (corpseTimer <= 0f)
        {
            corpseTimer = 0.3f;
            CheckCorpses();
        }

        if (canSeePlayer)
        {
            float t = Mathf.Clamp01(playerDistance / sightRange);
            float detectTime = Mathf.Lerp(fastDetectTime, slowDetectTime, t * t);
            float mult = 1f;
            mult *= PlayerDetectionMultiplier;
            if (player.IsProne) mult *= 0.2f * ProneDetectionMultiplier;   // yüzüstü: çok zor fark edilir
            else if (player.IsCrouched) mult *= 0.35f;
            if (player.Velocity.sqrMagnitude > 9f) mult *= 1.5f;
            else if (player.Velocity.sqrMagnitude < 0.25f) mult *= 0.6f;
            if (state == State.Alert) mult *= 1.6f;

            awareness += dt / detectTime * mult;
            lastKnownPlayerPos = player.transform.position;

            if (awareness >= 1f) EnterCombat(false);
            else if (awareness >= 0.35f && state == State.Patrol) SetState(State.Suspicious);
        }
        else
        {
            awareness = Mathf.Max(0f, awareness - dt * (state == State.Alert ? 0.08f : 0.2f));
        }
    }

    bool CheckLineOfSight(out float distance)
    {
        Vector3 eye = EyePos;
        Vector3 target = playerEye.position;
        Vector3 to = target - eye;
        distance = to.magnitude;

        float range = state == State.Combat ? sightRange * 1.6f : state == State.Alert ? sightRange * 1.25f : sightRange;
        if (distance > range) return false;

        if (distance > 5f && state != State.Combat)
        {
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float angle = Vector3.Angle(transform.forward, flat);
            float fov = state == State.Alert ? fieldOfView * 1.5f : fieldOfView;
            if (angle > fov * 0.5f) return false;
        }

        // Görüş hattı: oyuncuya ait olmayan ilk engel görüşü keser
        Vector3 dir = to / distance;
        int count = Physics.RaycastNonAlloc(eye + dir * 0.2f, dir, rayHits, distance - 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = rayHits[i].collider;
            if (c.transform.IsChildOf(transform)) continue;
            if (IsPlayerCollider(c)) continue;
            return false;
        }
        return true;
    }

    // Uzun ışınlar kalabalık haritada çok nesneye değer; küçük tampon en yakın engeli kaçırabilir
    readonly RaycastHit[] rayHits = new RaycastHit[32];

    bool IsPlayerCollider(Collider c)
    {
        if (playerColliders == null) return false;
        for (int i = 0; i < playerColliders.Length; i++) if (playerColliders[i] == c) return true;
        return false;
    }
    #endregion

    // =====================================================================
    #region Durumlar
    void SetState(State s)
    {
        state = s;
        stateTimer = 0f;
        if (s == State.Patrol || s == State.Suspicious) ResetTactics();
    }

    void UpdatePatrol(float dt)
    {
        crouched = false;
        running = false;

        if (stationary)
        {
            moving = false;
            LookAround(dt, 70f);
            return;
        }

        if (FollowReturnPath()) return;   // çatışmadan sonra geldiği yoldan devriyesine döner

        if (waitTimer > 0f)
        {
            waitTimer -= dt;
            moving = false;
            LookAround(dt, 50f);
            return;
        }

        Vector3 target = route[routeIndex];
        if (FlatDistance(transform.position, target) < 0.3f)
        {
            bool rest = restMax > 0f && (routeIndex == 0 || routeIndex == restIndex);
            routeIndex = (routeIndex + 1) % route.Length;
            waitTimer = rest ? Random.Range(restMin, restMax) : waitMax > 0f ? Random.Range(waitMin, waitMax) : Random.Range(1f, 3.5f);
            baseYaw = transform.eulerAngles.y;
            return;
        }
        moveTarget = target;
        moving = true;
        lookYaw = YawTo(target);
    }

    void UpdateSuspicious(float dt)
    {
        stateTimer += dt;
        moving = false;
        crouched = false;
        lookYaw = YawTo(lastKnownPlayerPos);
        if (awareness <= 0.05f && stateTimer > 2f)
        {
            baseYaw = transform.eulerAngles.y;
            SetState(State.Patrol);
        }
    }

    void UpdateAlert(float dt)
    {
        stateTimer += dt;
        UpdateTactics(dt, false);   // tehdide göre siper al, peek ile tara
        if (stateTimer > 30f && awareness < 0.2f) ReturnToPatrol();
    }

    void UpdateCombat(float dt)
    {
        if (canSeePlayer) lastSeenTime = Time.time;
        if (UpdateLostContact(dt)) return;
        if (IsSniper) { UpdateSniperCombat(dt); return; }
        UpdatePush(dt);
        // Siper - peek - ateş - yer değiştir; destek bastırır, kuşatıcı ilerler (SoldierBrain.Tactics.cs)
        UpdateTactics(dt, true);
    }

    // =====================================================================
    #region Keskin nişancı
    const float SniperAimTime = 2f;
    float sniperAim;
    Renderer glint;
    Light glintLight;

    void MakeSniper()
    {
        IsSniper = true;
        stationary = true;
        sightRange = Mathf.Max(sightRange * 2.2f, 220f);
        fieldOfView = 70f;
        fastDetectTime = 2f;
        slowDetectTime = 10f;
        shootRange = 320f;
        damage = 55f;
        baseAccuracy = 0.8f;
        fireInterval = new Vector2(1.5f, 3f);

        // Dürbün parlaması: nişancı sana doğru bakınca beyaz bir parıltı (onu bulmanın yolu)
        Transform anchor = head ? head : transform;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "ScopeGlint";
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(anchor, false);
        g.transform.position = anchor.position + transform.forward * 0.35f;
        Vector3 ls = anchor.lossyScale;
        g.transform.localScale = new Vector3(0.3f / Mathf.Max(0.0001f, ls.x), 0.3f / Mathf.Max(0.0001f, ls.y), 0.3f / Mathf.Max(0.0001f, ls.z));
        glint = g.GetComponent<Renderer>();
        glint.sharedMaterial = WorldKit.Mat(Color.white, 1f, 0f, new Color(12f, 12f, 11f));
        glint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        glintLight = g.AddComponent<Light>();
        glintLight.type = LightType.Point;
        glintLight.range = 1.2f;    // askeri değil, yalnızca dürbünün çevresini aydınlatsın
        glintLight.color = new Color(1f, 0.97f, 0.9f);
        glint.enabled = false;
        glintLight.enabled = false;
    }

    void UpdateSniperCombat(float dt)
    {
        moving = false;
        crouched = false;
        lookYaw = YawTo(lastKnownPlayerPos);
        if (preview || !player) return;

        if (canSeePlayer && playerDistance <= shootRange)
        {
            // Nişan al (oyuncuya uyarı süresi), sonra tek güçlü atış
            sniperAim += dt;
            IsAimingAtPlayer = sniperAim > 0f;
            if (sniperAim >= SniperAimTime)
            {
                Fire();
                sniperAim = -Random.Range(fireInterval.x, fireInterval.y);
                IsAimingAtPlayer = false;
            }
        }
        else
        {
            sniperAim = Mathf.Min(sniperAim, 0f);
            IsAimingAtPlayer = false;
        }
    }

    void UpdateGlint()
    {
        if (!glint) return;
        bool show = false;
        float strength = 0f;
        if (playerEye)
        {
            Vector3 to = playerEye.position - EyePos;
            float angle = Vector3.Angle(new Vector3(transform.forward.x, 0f, transform.forward.z), new Vector3(to.x, 0f, to.z));
            show = angle < 30f;
            strength = Mathf.Clamp01(1f - angle / 30f);
        }
        else
        {
            show = true;           // menü önizlemesi
            strength = 0.5f;
        }
        if (IsAimingAtPlayer) strength = 1f;
        float pulse = IsAimingAtPlayer ? 0.7f + 0.3f * Mathf.Sin(Time.time * 18f) : 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);

        if (glint.enabled != show) glint.enabled = show;
        if (glintLight.enabled != show) glintLight.enabled = show;
        if (!show) return;
        glintLight.intensity = 0.05f + 0.2f * strength * pulse;
        float s = (0.6f + 0.8f * strength) * pulse;
        glint.transform.position = (head ? head.position : EyePos) + transform.forward * 0.35f;
        glint.transform.localScale = BaseGlintScale() * s;
    }

    Vector3 BaseGlintScale()
    {
        Vector3 ls = glint.transform.parent ? glint.transform.parent.lossyScale : Vector3.one;
        return new Vector3(0.3f / Mathf.Max(0.0001f, ls.x), 0.3f / Mathf.Max(0.0001f, ls.y), 0.3f / Mathf.Max(0.0001f, ls.z));
    }
    #endregion

    // =====================================================================
    #region Ceset
    float corpseTimer;
    const float BodySightRange = 30f;

    /// <summary>Görüş alanındaki bulunmamış cesetleri arar; bulursa alarm geri sayımı başlar.</summary>
    void CheckCorpses()
    {
        if (preview || !player || Corpse.All.Count == 0) return;
        Vector3 eye = EyePos;
        foreach (Corpse c in Corpse.All)
        {
            if (!c || c.Discovered || c.transform == transform) continue;
            Vector3 p = c.Position;
            Vector3 to = p - eye;
            float d = to.magnitude;
            if (d > BodySightRange) continue;
            if (d > 4f && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) > fieldOfView * 0.5f) continue;
            if (!LineClear(eye, p, c.transform)) continue;

            c.MarkDiscovered();
            GameEvents.RaiseBodyFound(p);
            Alert(player.transform.position + Vector3.ProjectOnPlane(Random.insideUnitSphere, Vector3.up) * 25f);
            if (witnessTimer <= 0f && !GameEvents.AlarmActive) witnessTimer = WitnessDelay;
            break;
        }
    }

    bool LineClear(Vector3 from, Vector3 to, Transform ignore)
    {
        Vector3 dir = to - from;
        int count = Physics.RaycastNonAlloc(from, dir.normalized, rayHits, dir.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform t = rayHits[i].collider.transform;
            if (t.IsChildOf(transform) || t.IsChildOf(ignore)) continue;
            if (IsPlayerCollider(rayHits[i].collider)) continue;
            return false;
        }
        return true;
    }
    #endregion

    void LookAround(float dt, float range)
    {
        lookTimer -= dt;
        if (lookTimer <= 0f)
        {
            lookTimer = Random.Range(2f, 5f);
            lookYaw = baseYaw + Random.Range(-range, range);
        }
    }

    public void Alert(Vector3 suspectedPosition)
    {
        if (state == State.Combat) return;
        lastKnownPlayerPos = suspectedPosition;
        awareness = Mathf.Max(awareness, 0.4f);
        if (state != State.Alert) SetState(State.Alert);
    }

    /// <summary>
    /// Araçtan iner: verilen zemin noktasına geçer, artık yerinde sabit durmaz (siper arar), tetikte bekler.
    /// Ebeveyni (araç) değiştirmek çağıranın işidir.
    /// </summary>
    public void Dismount(Vector3 groundPosition, Vector3 threat)
    {
        transform.position = groundPosition;
        stationary = false;
        route = new[] { groundPosition };
        routeIndex = 0;
        moving = false;
        Alert(threat);
    }

    /// <summary>raiseAlarmNow: hemen alarm; değilse telsiz geri sayımı başlar (bu sürede vurulursa alarm çalmaz).</summary>
    void EnterCombat(bool raiseAlarmNow)
    {
        if (state == State.Combat) return;
        witnessTimer = 0f;
        awareness = 1f;
        if (player) lastKnownPlayerPos = player.transform.position;
        SetState(State.Combat);
        reactionTimer = 0.8f;
        if (preview || (GameEvents.AlarmActive && !GameEvents.RegionalAlarm)) return;
        if (raiseAlarmNow) GameEvents.RaiseAlarm(transform.position);
        else alarmTimer = alarmDelay * AlarmDelayMultiplier;
    }
    #endregion

    // =====================================================================
    #region Olaylar
    void OnBulletImpact(Vector3 point)
    {
        if (preview || !player || Passive) return;
        if (anim && (point - transform.position).sqrMagnitude < 4f * 4f) anim.TriggerHit(); // irkilme
        OnNearMiss(point);   // bastırılma + atıcının yönünü kestirme
        if ((point - transform.position).sqrMagnitude < 8f * 8f)
            Alert(threatPos);
    }

    void OnEnemyKilled(EnemyHealth dead, bool headshot)
    {
        if (preview || !player || Passive || !dead || dead.gameObject == gameObject) return;
        Vector3 deadPos = dead.transform.position;
        float d = Vector3.Distance(deadPos, transform.position);
        if (d > 25f) return;

        AddSuppression(0.6f * (1f - d / 25f));      // yanındaki arkadaşı vuruldu: başını eğer
        ReportThreat(player.transform.position, playerEye.position, Vector3.Distance(player.transform.position, transform.position) * 0.15f, false);
        Alert(threatPos);

        // Arkadaşının düştüğünü gördüyse alarm vermek üzere
        Vector3 to = deadPos - transform.position; to.y = 0f;
        bool sees = d < 15f && Vector3.Angle(transform.forward, to) < fieldOfView * 0.6f;
        if (sees && witnessTimer <= 0f && state != State.Combat) witnessTimer = WitnessDelay;
    }

    /// <summary>
    /// Silah sesi. radius: duyulma yarıçapı (susturucu ve ses maskesi küçültür).
    /// Yakından duyan çatışmaya girer; uzaktan duyan sesin geldiği yöne tetikte olur ve siper alır.
    /// </summary>
    void OnGunshot(Vector3 position, float radius)
    {
        if (preview || !player || Passive) return;
        float d = Vector3.Distance(position, transform.position);
        if (d > radius) return;

        // Sesin kabaca nereden geldiğini tahmin eder (uzaklaştıkça hata büyür)
        ReportThreat(position, position + Vector3.up * 1.2f, d * 0.12f, false);
        if (d < Mathf.Min(radius * 0.3f, Mathf.Max(hearingRange, 35f)))
        {
            EnterCombat(false);
            return;
        }
        Alert(threatPos);
        awareness = Mathf.Max(awareness, 0.5f);
    }

    void OnAlarm(Vector3 source)
    {
        if (preview || !player || Passive) return;
        if ((source - transform.position).sqrMagnitude > GameEvents.AlarmRadius * GameEvents.AlarmRadius) return;
        if (state != State.Combat)
        {
            // Alarm çalınca herkes oyuncunun kabaca yerini öğrenir
            awareness = 1f;
            ReportThreat(player.transform.position, playerEye.position, 12f, false);
            SetState(State.Combat);
            reactionTimer = Random.Range(0.5f, 2f);
        }
        alarmTimer = 0f;
    }
    #endregion

    // =====================================================================
    #region Siper ve hareket
    void GoToCoverOrHold()
    {
        if (!hasCover && coverIndex < 0 && !stationary) TryTakeCover();

        if (hasCover && coverIndex >= 0)
        {
            Vector3 c = coverPoints[coverIndex];
            if (FlatDistance(transform.position, c) > 0.4f)
            {
                moveTarget = c;
                moving = true;
                running = true;
                crouched = false;
                return;
            }
        }
        moving = false;
        running = false;
        if (state == State.Alert) crouched = hasCover || stationary;
    }

    void TryTakeCover()
    {
        coverIndex = -2; // denendi, bir daha arama
        // Yakından uzağa: yolu açık ve kendisi bir objenin içinde olmayan ilk siper
        var candidates = new List<int>();
        for (int i = 0; i < coverPoints.Count; i++)
            if (!takenCover.Contains(i) && FlatDistance(transform.position, coverPoints[i]) < 35f) candidates.Add(i);
        candidates.Sort((a, b) => FlatDistance(transform.position, coverPoints[a]).CompareTo(FlatDistance(transform.position, coverPoints[b])));

        int bestIndex = -1;
        foreach (int i in candidates)
        {
            if (IsInsideGeometry(coverPoints[i])) continue;
            if (!IsPathClear(transform.position, coverPoints[i])) continue;
            bestIndex = i;
            break;
        }
        if (bestIndex < 0) return;
        coverIndex = bestIndex;
        takenCover.Add(bestIndex);
        hasCover = true;
    }

    void ReleaseCover()
    {
        ReleaseTacticalCover();
        if (coverIndex >= 0) takenCover.Remove(coverIndex);
        coverIndex = -1;
        hasCover = false;
    }

    void Move(float dt)
    {
        // Dönüş
        float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, lookYaw, turnSpeed * dt);

        Vector3 pos = transform.position;
        if (moving)
        {
            Vector3 to = moveTarget - pos; to.y = 0f;
            float speed = running ? RunSpeedNow : walkSpeed;
            float step = Mathf.Min(speed * dt, to.magnitude);
            if (OpenWorld && to.sqrMagnitude > 1f) to = Detour(pos, to, step + 0.6f);
            if (to.sqrMagnitude > 0.0001f && !IsPathClear(pos, pos + to.normalized * (step + 0.35f)))
            {
                // Önünde engel var: duvarın içinden geçme
                blockedTimer += dt;
                if (blockedTimer > 0.8f) OnPathBlocked();
                step = 0f;
            }
            else blockedTimer = 0f;

            if (to.sqrMagnitude > 0.0001f && step > 0f)
            {
                pos += to.normalized * step;
                yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, turnSpeed * 1.5f * dt);
                if (!running && state == State.Patrol) lookYaw = yaw;
            }

        }

        // Zemine yapış. Boşta kaldıysa (bastığı şey yıkıldı, itildi...) havada durmaz, düşer
        groundTimer -= dt;
        if (moving || fallSpeed > 0f || (groundTimer <= 0f && !(transform.parent && transform.parent.GetComponentInParent<ConvoyVehicle>())))
        {
            groundTimer = 0.4f;
            if (GroundBelow(pos, out float groundY))
            {
                if (pos.y - groundY < 0.5f) fallSpeed = 0f;
                else fallSpeed += 9.81f * dt;
                pos.y = fallSpeed > 0f ? Mathf.Max(groundY, pos.y - fallSpeed * dt) : groundY;
            }
        }

        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
    }

    /// <summary>Önü kapalıysa (ağaç, kaya) hedefe en yakın açık yöne sapar. Bir kez seçtiği taraftan dolanır, titremez.</summary>
    Vector3 Detour(Vector3 pos, Vector3 to, float reach)
    {
        Vector3 dir = to.normalized;
        if (IsPathClear(pos, pos + dir * reach)) return to;
        for (int pass = 0; pass < 2; pass++)
        {
            for (float a = 30f; a <= 90f; a += 30f)
            {
                Vector3 d = Quaternion.Euler(0f, a * detourSide, 0f) * dir;
                if (IsPathClear(pos, pos + d * reach)) return d * to.magnitude;
            }
            detourSide = -detourSide;
        }
        return to;
    }

    void Animate(float dt)
    {
        float speed = moving ? (running ? RunSpeedNow : walkSpeed) : 0f;
        crouchBlend = Mathf.MoveTowards(crouchBlend, crouched ? 1f : 0f, dt * 3.5f);

        if (anim)
        {
            // Hazır model: animasyonlar SoldierAnimator'da, burada sadece collider boyu
            anim.SetLocomotion(speed, crouched);
            if (body)
            {
                float hh = Mathf.Lerp(1.56f, 1.0f, crouchBlend);
                body.height = hh;
                body.center = new Vector3(0f, hh * 0.5f, 0f);
            }
            return;
        }

        walkPhase += dt * speed * 4.2f;
        float swing = moving ? Mathf.Sin(walkPhase) * (running ? 38f : 26f) : 0f;
        if (legL) legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(swing, 0f, 0f), 1f - Mathf.Exp(-14f * dt));
        if (legR) legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(-swing, 0f, 0f), 1f - Mathf.Exp(-14f * dt));

        if (visual)
        {
            float bob = moving ? Mathf.Abs(Mathf.Cos(walkPhase)) * 0.04f : 0f;
            visual.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.68f, crouchBlend), 1f);
            visual.localPosition = new Vector3(0f, bob, 0f);
        }
        if (body)
        {
            float h = Mathf.Lerp(1.56f, 1.06f, crouchBlend);
            body.height = h;
            body.center = new Vector3(0f, h * 0.5f, 0f);
        }
    }

    /// <summary>İki nokta arasında gövde boyunda engel var mı? (zemin ve rampalar sayılmaz)</summary>
    bool IsPathClear(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from; delta.y = 0f;
        float dist = delta.magnitude;
        if (dist < 0.01f) return true;
        Vector3 dir = delta / dist;
        Vector3 p1 = from + Vector3.up * 0.55f, p2 = from + Vector3.up * 1.45f;
        int count = Physics.CapsuleCastNonAlloc(p1, p2, 0.25f, dir, castHits, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = castHits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (IsPlayerCollider(h.collider)) continue;
            if (h.collider.GetComponentInParent<SoldierBrain>()) continue;   // arkadaşları engel sayma
            if (h.normal.y > 0.6f) continue;                                   // zemin / rampa
            if (h.distance <= 0f && h.point == Vector3.zero) continue;
            return false;
        }
        return true;
    }

    /// <summary>Nokta bir objenin (konteyner, bina...) içinde mi?</summary>
    bool IsInsideGeometry(Vector3 point)
    {
        int count = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * 0.55f, point + Vector3.up * 1.45f, 0.22f, overlapHits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = overlapHits[i];
            if (c.transform.IsChildOf(transform) || c.GetComponentInParent<SoldierBrain>() || IsPlayerCollider(c)) continue;
            return true;
        }
        return false;
    }

    void OnPathBlocked()
    {
        blockedTimer = 0f;
        if (tactic == Tactic.Relocate)
        {
            // Siper yolu kapalı: burayı bir daha seçme, yeni karar ver
            failedCover = tacCover;
            ReleaseTacticalCover();
            tactic = Tactic.None;
            moving = false;
            return;
        }
        if (hasCover)
        {
            // Siper yolu kapalı: siperi bırak, olduğu yerde kal
            ReleaseCover();
            coverIndex = -2;
            moving = false;
        }
        else if (state == State.Patrol && route != null && route.Length > 1)
        {
            // Devriye yolu tıkalı: sıradaki noktaya geç
            routeIndex = (routeIndex + 1) % route.Length;
            waitTimer = Random.Range(0.5f, 1.5f);
        }
    }

    float groundTimer, fallSpeed;

    /// <summary>
    /// Altındaki zemini bulur. Askerler, cesetler ve yere düşen silahlar zemin sayılmaz: yoksa yan yana gelen
    /// iki asker birbirinin üstüne basa basa havaya yükselir.
    /// </summary>
    bool GroundBelow(Vector3 pos, out float y)
    {
        y = pos.y;
        int count = Physics.RaycastNonAlloc(pos + Vector3.up * 1.2f, Vector3.down, groundHits, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            if (groundHits[i].rigidbody) continue;
            if (groundHits[i].distance < best) { best = groundHits[i].distance; y = groundHits[i].point.y; found = true; }
        }
        return found;
    }

    readonly RaycastHit[] groundHits = new RaycastHit[24];

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    float YawTo(Vector3 p)
    {
        Vector3 to = p - transform.position;
        if (to.sqrMagnitude < 0.01f) return transform.eulerAngles.y;
        return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
    }
    #endregion

    // =====================================================================
    #region Ateş
    void Fire()
    {
        if (!playerEye) return;

        Vector3 from = muzzle ? muzzle.position : EyePos;
        float d = playerDistance;

        float accuracy;
        if (IsSniper)
        {
            // Nişancı: mesafeden az etkilenir; eğilmek ve hareket etmek kurtarır
            accuracy = baseAccuracy;
            if (player.IsProne) accuracy *= 0.45f;
            else if (player.IsCrouched) accuracy *= 0.5f;
            if (player.Velocity.sqrMagnitude > 4f) accuracy *= 0.6f;
            accuracy = Mathf.Clamp(accuracy, 0.1f, 0.9f);
        }
        else
        {
            accuracy = baseAccuracy * Mathf.Clamp01(1.15f - d / shootRange);
            accuracy *= 1f + Mathf.Min(engagedTime * 0.03f, 0.5f);           // zamanla isabet artar
            if (player.IsProne) accuracy *= 0.4f;
            else if (player.IsCrouched) accuracy *= 0.55f;
            accuracy *= 1f - suppression * 0.6f;                              // bastırılmışken isabetsiz
            if (ArmWounded) accuracy *= 0.45f;                                // kolundan yaralı
            accuracy *= accuracyScale;
            if (player.Velocity.sqrMagnitude > 9f) accuracy *= 0.7f;
            accuracy = Mathf.Clamp(accuracy, 0.03f, 0.65f);
        }

        bool warning = warningShots > 0;
        if (warning) warningShots--;
        bool hit = !warning && Random.value < accuracy;
        Vector3 target = playerEye.position + Vector3.down * 0.4f;
        if (!hit)
        {
            Vector3 side = Vector3.Cross(Vector3.up, (target - from).normalized);
            target += side * Random.Range(-2.5f, 2.5f) + Vector3.up * Random.Range(-1.2f, 1.5f);
            // Uyarı atışı: yakınından geçer ama asla değmez
            if (warning) target = playerEye.position + side * (Random.value < 0.5f ? -1f : 1f) * Random.Range(1f, 1.8f) + Vector3.up * Random.Range(-0.2f, 0.5f);
        }

        if (IsSniper) Sfx.Play3D(Sfx.Gunshot, from, 1f, 25f, 600f);
        else Sfx.Play3D(Sfx.EnemyShot, from, 1f, 8f, 320f);
        if (anim) anim.TriggerShoot();
        ShowTracer(from, target);

        if (hit)
        {
            if (playerHealth) playerHealth.TakeDamage(damage, from);
        }
        else
        {
            if (Vector3.Distance(target, playerEye.position) < 3.5f) Sfx.Play2D(Sfx.Whizz, 0.55f, Random.Range(0.9f, 1.1f));
            ShowMissImpact(from, target);   // ıskalayan mermi yanına çarpar: toz, sekme
        }
    }

    void ShowTracer(Vector3 from, Vector3 to)
    {
        if (!tracer)
        {
            tracer = gameObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.widthMultiplier = 0.035f;
            tracer.numCapVertices = 2;
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.receiveShadows = false;
            if (!tracerMaterial)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s) tracerMaterial = new Material(s);
            }
            tracer.sharedMaterial = tracerMaterial;
            tracer.startColor = new Color(1f, 0.85f, 0.5f, 0.9f);
            tracer.endColor = new Color(1f, 0.85f, 0.5f, 0.1f);

            var lightGo = new GameObject("MuzzleFlash");
            lightGo.transform.SetParent(muzzle ? muzzle : transform, false);
            flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.7f, 0.35f);
            flash.range = 6f;
            flash.intensity = 4f;
        }
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        flash.enabled = true;
        tracerTimer = 0.07f;
    }

    void UpdateEffects(float dt)
    {
        if (tracerTimer <= 0f) return;
        tracerTimer -= dt;
        if (tracerTimer <= 0f)
        {
            if (tracer) tracer.enabled = false;
            if (flash) flash.enabled = false;
        }
    }
    #endregion
}
