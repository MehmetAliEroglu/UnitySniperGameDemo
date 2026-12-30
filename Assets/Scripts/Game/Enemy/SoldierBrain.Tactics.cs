using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Asker yapay zekâsının taktik (savaş) kısmı:
/// - Tehdit tahmini: oyuncuyu görmese de silah sesinden, yakına düşen mermiden ve arkadaşlarının
///   telsiz bildiriminden nerede olduğunu kabaca bilir.
/// - Ateş altında önce eğilir, sonra tehdide göre KORUYAN bir siper bulup zikzakla oraya koşar.
/// - Siperden peek döngüsü: bekle → kalk / yana çık → nişan al → 1-3 atış → geri çekil. Birkaç peek
///   sonra yer değiştirir.
/// - Bastırılma: yakına düşen mermiler başını kaldırmasını engeller, isabetini düşürür.
/// - Roller: tüfekçi, destek (göremese de tahmini yere bastırma ateşi), kuşatıcı (siperden sipere ilerler).
/// </summary>
public partial class SoldierBrain
{
    enum Tactic { None, Relocate, Hide, Peek, Search }
    enum Role { Rifleman, Support, Flanker }

    // ---- Tehdit bilgisi ----
    Vector3 threatPos;              // oyuncunun tahmini yeri (zemin)
    Vector3 threatEye;              // tahmini nişan noktası (göz hizası)
    float threatTime = -999f;
    float lastSeenTime = -999f;
    bool hasThreat;
    float lastShareTime = -999f;
    bool intelPending;
    Vector3 intelPos, intelEye;
    float intelAt;

    /// <summary>0-1: yakına düşen mermiler; yüksekken başını kaldıramaz.</summary>
    float suppression;
    public float Suppression => suppression;

    // ---- Taktik durum ----
    Tactic tactic;
    Role role;
    bool roleAssigned;
    float tacticTimer;
    Vector3 tacCover;
    bool hasTacCover;
    Vector3 peekPos;
    bool sidePeek;
    int peeksHere, maxPeeksHere;
    int burstLeft;
    float burstTimer, aimTimer;
    Vector3 waypoint;
    bool hasWaypoint;
    float relocateTimeout;
    bool returningFromPeek;
    bool wantNewSpot;
    Vector3 failedCover = new Vector3(99999f, 0f, 99999f);
    int searchHops;
    float lastRelocateTime = -999f;
    float decideTimer = -1f;
    bool assault;
    Vector3 assaultTarget;

    /// <summary>Siperin arkasında saklanıyor (animasyon seçimi için).</summary>
    public bool IsInCoverPose => tactic == Tactic.Hide;
    /// <summary>Siperden çıkıp nişan alıyor / ateş ediyor (animasyon seçimi için).</summary>
    public bool IsPeeking => tactic == Tactic.Peek;
    /// <summary>Hücum eden asker mi (hayatta kalma)?</summary>
    public bool IsAssaulting => assault;

    /// <summary>
    /// Hücum: hedefe (tepe mevzisi) doğru siperden sipere ilerler; siper yoksa zikzakla ileri atılır.
    /// Oyuncunun kabaca yerini bilir, hemen çatışmaya girer.
    /// </summary>
    public void BeginAssault(Vector3 objective, Vector3 playerPos)
    {
        assault = true;
        assaultTarget = objective;
        stationary = false;
        roleAssigned = true;
        role = Role.Flanker;
        maxPeeksHere = Random.Range(1, 3);
        awareness = 1f;
        ReportThreat(playerPos, playerPos + Vector3.up * 1.6f, 15f, false);
        SetState(State.Combat);
        reactionTimer = Random.Range(0.3f, 1f);
    }
    static readonly Collider[] nearbyColliders = new Collider[64];

    static readonly Dictionary<SoldierBrain, Vector3> claims = new Dictionary<SoldierBrain, Vector3>();
    static readonly List<(Vector3 p, float score)> candidateBuffer = new List<(Vector3, float)>(96);

    const int ObstacleMask = ~(1 << 2);
    /// <summary>Eğilmiş askerin miğfer hizası (modelde ölçüldü: başın tepesi 1,6 m).</summary>
    const float CrouchHeadHeight = 1.5f;

    // =====================================================================
    #region Tehdit bilgisi
    /// <summary>Oyuncunun yeri hakkında yeni bilgi (hata payıyla). share: telsizle yakındakilere bildir.</summary>
    void ReportThreat(Vector3 pos, Vector3 eye, float error, bool share)
    {
        Vector2 r = Random.insideUnitCircle * error;
        Vector3 offset = new Vector3(r.x, 0f, r.y);
        threatPos = pos + offset;
        threatEye = eye + offset;
        threatTime = Time.time;
        hasThreat = true;
        lastKnownPlayerPos = threatPos;
        if (share && Time.time - lastShareTime > 2.5f)
        {
            lastShareTime = Time.time;
            foreach (SoldierBrain ally in All)
            {
                if (ally == this || !ally.isActiveAndEnabled || ally.preview) continue;
                if ((ally.transform.position - transform.position).sqrMagnitude > 75f * 75f) continue;
                ally.ReceiveIntel(threatPos, threatEye, Random.Range(0.8f, 2f));
            }
        }
    }

    /// <summary>Telsiz: arkadaşı oyuncuyu gördü, kısa gecikmeyle (ve biraz hatayla) haber verir.</summary>
    void ReceiveIntel(Vector3 pos, Vector3 eye, float delay)
    {
        if (Passive) return;
        if (intelPending && intelAt <= Time.time + delay) return;
        intelPending = true;
        intelPos = pos;
        intelEye = eye;
        intelAt = Time.time + delay;
    }

    void ProcessIntel()
    {
        if (!intelPending || Time.time < intelAt) return;
        intelPending = false;
        if (Time.time - lastSeenTime < 2f) return;   // kendisi zaten görüyor
        ReportThreat(intelPos, intelEye, 6f, false);
        if (state == State.Patrol || state == State.Suspicious) Alert(threatPos);
    }

    void AddSuppression(float amount)
    {
        if (amount <= 0f) return;
        suppression = Mathf.Min(1f, suppression + amount);
        // Başını kaldırmışken mermi yakına düşerse hemen eğilir
        if (tactic == Tactic.Peek && suppression > 0.45f) EndPeek(true);
        else if (tactic == Tactic.None || (tactic == Tactic.Hide && tacticTimer < 0.6f)) crouched = true;
    }

    /// <summary>Yakına düşen mermi: bastırılma + mermi sesinden atıcının yönünü kabaca kestirme.</summary>
    void OnNearMiss(Vector3 impact)
    {
        float d = Vector3.Distance(impact, transform.position);
        if (d > 10f || !player) return;
        AddSuppression((1f - d / 10f) * 0.75f);
        float playerDist = Vector3.Distance(player.transform.position, transform.position);
        ReportThreat(player.transform.position, playerEye.position, playerDist * 0.12f, false);
    }
    #endregion

    // =====================================================================
    #region Rol ve karar
    void AssignRole()
    {
        if (roleAssigned) return;
        roleAssigned = true;
        if (stationary || IsVip) { role = Role.Support; maxPeeksHere = 99; return; }

        int combatants = 0, flankers = 0;
        foreach (SoldierBrain s in All)
        {
            if (s == this || !s.isActiveAndEnabled || s.stationary) continue;
            if (s.state == State.Combat || s.state == State.Alert) combatants++;
            if (s.roleAssigned && s.role == Role.Flanker) flankers++;
        }
        float dist = hasThreat ? FlatDistance(transform.position, threatPos) : 0f;
        if (dist > 45f && flankers < Mathf.Max(1, (combatants + 1) / 3) && Random.value < 0.65f) role = Role.Flanker;
        else role = Random.value < 0.35f ? Role.Support : Role.Rifleman;
        maxPeeksHere = role == Role.Flanker ? 1 : role == Role.Support ? Random.Range(3, 5) : Random.Range(2, 4);
    }

    void ResetTactics()
    {
        tactic = Tactic.None;
        decideTimer = -1f;
        ReleaseTacticalCover();
        peeksHere = 0;
        sidePeek = false;
        returningFromPeek = false;
        hasWaypoint = false;
        searchHops = 0;
        roleAssigned = false;
    }

    void ReleaseTacticalCover()
    {
        claims.Remove(this);
        hasTacCover = false;
    }

    /// <summary>Savaş (combat=true) ya da tetikte (false) her kare: taktik durum makinesi.</summary>
    void UpdateTactics(float dt, bool combat)
    {
        if (preview || !player) { moving = false; return; }
        if (combat) engagedTime += dt;
        suppression = Mathf.Max(0f, suppression - dt * 0.22f);
        ProcessIntel();

        if (canSeePlayer)
        {
            lastSeenTime = Time.time;
            ReportThreat(player.transform.position, playerEye.position, 0f, combat);
        }
        if (!hasThreat)
        {
            threatPos = lastKnownPlayerPos;
            threatEye = lastKnownPlayerPos + Vector3.up * 1.5f;
            hasThreat = true;
        }
        AssignRole();

        if (!moving) lookYaw = YawTo(threatPos);

        // Bulunduğu siper artık korumuyor mu (oyuncu yer değiştirdi / yandan görüyor)? Yenisini bul.
        if (!stationary && hasTacCover && tactic == Tactic.Hide && canSeePlayer && crouched && Time.time - lastRelocateTime > 5f)
        {
            wantNewSpot = true;
            tactic = Tactic.None;
        }

        switch (tactic)
        {
            case Tactic.None:
                // Refleks: önce hemen eğilir, kısa bir an sonra nereye gideceğine karar verir
                // (herkes aynı karede koşmaya başlamaz; hem doğal görünür hem de işlem yükü dağılır)
                if (decideTimer < 0f) decideTimer = Random.Range(0.15f, 0.55f);
                decideTimer -= dt;
                crouched = true;
                moving = false;
                if (decideTimer <= 0f)
                {
                    decideTimer = -1f;
                    Decide(combat);
                }
                break;
            case Tactic.Relocate: UpdateRelocate(dt); break;
            case Tactic.Hide: UpdateHide(dt, combat); break;
            case Tactic.Peek: UpdatePeek(dt, combat); break;
        }
    }

    void Decide(bool combat)
    {
        if (stationary)
        {
            // Kule / araç / çatı: yerinden ayrılmaz, eğilip kalkarak savaşır
            StartHide(Random.Range(0.4f, 1.2f));
            return;
        }

        // Kuşatıcı yalnızca çatışmada ilerler; sadece tetikteyken yerini korur
        bool advance = IsPushing || (combat && role == Role.Flanker) || tactic == Tactic.Search;
        bool found = FindCover(advance, wantNewSpot, out Vector3 cover, out Vector3 peek, out bool side);
        // İlerlerken önünde yaklaştıran siper yoksa köydeki siperler arasında dolanmasın: açıkta kısa atılım yapar
        if (IsPushing && (!found || FlatDistance(cover, threatPos) > FlatDistance(transform.position, threatPos) - 4f)
            && TryAssaultBound())
        {
            hasTacCover = false;
            wantNewSpot = false;
            return;
        }
        if (found)
        {
            ReleaseTacticalCover();
            claims[this] = cover;
            tacCover = cover;
            peekPos = peek;
            sidePeek = side;
            hasTacCover = true;
            wantNewSpot = false;
            StartRelocate(cover, true);
            return;
        }

        // Yakında siper yok: açıkta, eğilerek savaşır; ara ara yana kayar (sabit hedef olmamak için)
        hasTacCover = false;
        wantNewSpot = false;
        if (Random.value < 0.5f)
        {
            Vector3 toThreat = threatPos - transform.position; toThreat.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, toThreat.normalized);
            Vector3 p = transform.position + right * (Random.value < 0.5f ? -1f : 1f) * Random.Range(2.5f, 5f);
            if (IsPathClear(transform.position, p) && !IsInsideGeometry(p))
            {
                tacCover = p;
                peekPos = p;
                sidePeek = false;
                StartRelocate(p, false);
                return;
            }
        }
        StartHide(Random.Range(0.6f, 1.4f));
    }
    #endregion

    bool TryAssaultBound()
    {
        Vector3 pos = transform.position;
        Vector3 dir = assaultTarget - pos; dir.y = 0f;
        if (dir.sqrMagnitude < 1f) return false;
        // Baskı yapan asker oyuncunun dibine girmez, bu mesafeden çatışır (hayatta kalmada mevziye giren hariç)
        float room = assault ? float.MaxValue : dir.magnitude - PushStandoff;
        if (room < 3f) return false;
        dir.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, dir);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            float side = attempt < 2 ? Random.Range(-3f, 3f) : (attempt == 2 ? 6f : -6f);
            Vector3 p = pos + dir * Mathf.Min(room, Random.Range(8f, 14f)) + right * side;
            if (!SnapToGround(ref p, pos.y)) continue;
            if (IsInsideGeometry(p) || !IsPathClear(pos, p)) continue;
            tacCover = p;
            peekPos = p;
            sidePeek = false;
            StartRelocate(p, true);
            return true;
        }
        return TryGateBound(pos);
    }

    /// <summary>Önü çit ya da duvarla kapalıysa en uygun kapıya yönelir.</summary>
    bool TryGateBound(Vector3 pos)
    {
        float best = float.MaxValue;
        Vector3 gate = default;
        foreach (Vector3 g in gates)
        {
            float toGate = FlatDistance(pos, g);
            if (toGate < 2.5f) continue;
            float total = toGate + FlatDistance(g, assaultTarget);
            if (total < best) { best = total; gate = g; }
        }
        if (best == float.MaxValue) return false;

        Vector3 dir = gate - pos; dir.y = 0f;
        float dist = dir.magnitude;
        dir /= dist;
        Vector3 right = Vector3.Cross(Vector3.up, dir);
        foreach (float side in new[] { 0f, 4f, -4f, 8f, -8f })
        {
            Vector3 p = dist < 14f && side == 0f ? gate : pos + dir * Mathf.Min(dist, 11f) + right * side;
            if (!SnapToGround(ref p, pos.y) || IsInsideGeometry(p) || !IsPathClear(pos, p)) continue;
            tacCover = peekPos = p;
            sidePeek = false;
            StartRelocate(p, false);
            return true;
        }
        return false;
    }

    // =====================================================================
    #region Hareket, saklanma, peek
    void StartRelocate(Vector3 target, bool zigzag)
    {
        DropBreadcrumb();
        tactic = Tactic.Relocate;
        lastRelocateTime = Time.time;
        returningFromPeek = false;
        crouched = false;
        peeksHere = 0;
        hasWaypoint = false;
        float dist = FlatDistance(transform.position, target);
        if (zigzag && dist > 9f)
        {
            Vector3 dir = target - transform.position; dir.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);
            Vector3 mid = Vector3.Lerp(transform.position, target, Random.Range(0.4f, 0.6f)) + right * Random.Range(-3.5f, 3.5f);
            if (IsPathClear(transform.position, mid) && IsPathClear(mid, target) && !IsInsideGeometry(mid))
            {
                waypoint = mid;
                hasWaypoint = true;
            }
        }
        relocateTimeout = dist / Mathf.Max(0.5f, runSpeed) * 2f + 3f;
    }

    void UpdateRelocate(float dt)
    {
        Vector3 target = hasWaypoint ? waypoint : (returningFromPeek ? tacCover : tacCover);
        moveTarget = target;
        moving = true;
        running = !returningFromPeek;
        crouched = false;
        relocateTimeout -= dt;

        if (FlatDistance(transform.position, target) < 0.45f)
        {
            if (hasWaypoint) { hasWaypoint = false; return; }
            moving = false;
            running = false;
            bool fromPeek = returningFromPeek;
            returningFromPeek = false;
            StartHide(IsPushing ? Random.Range(0.25f, 0.8f) : fromPeek ? Random.Range(1.2f, 3f) : Random.Range(0.4f, 1f));
            return;
        }
        if (relocateTimeout <= 0f)
        {
            // Takıldı: burayı bir daha seçme
            failedCover = tacCover;
            moving = false;
            ReleaseTacticalCover();
            tactic = Tactic.None;
        }
    }

    void StartHide(float time)
    {
        tactic = Tactic.Hide;
        tacticTimer = time * (1f + suppression * 1.5f);
        crouched = true;
        moving = false;
        running = false;
    }

    void UpdateHide(float dt, bool combat)
    {
        crouched = true;
        moving = false;
        tacticTimer -= dt;
        if (tacticTimer > 0f) return;

        if (suppression > 0.6f) { tacticTimer = 0.7f; return; }   // başını kaldıramıyor

        if (IsApproaching)
        {
            // Uzakta durup ateş etmek yerine hemen bir sonraki noktaya
            tactic = Tactic.None;
            wantNewSpot = true;
            return;
        }

        // Uzun süredir bilgi yoksa: bulunduğu yerden çıkıp tahmini yere doğru ilerler (arama)
        if (combat && ContactLost && !stationary && role != Role.Support && searchHops < 4)
        {
            searchHops++;
            tactic = Tactic.Search;
            wantNewSpot = true;
            Decide(true);
            if (tactic == Tactic.Search) tactic = Tactic.None;
            return;
        }

        StartPeek();
    }

    void StartPeek()
    {
        tactic = Tactic.Peek;
        crouched = false;
        aimTimer = Random.Range(0.55f, 1.05f) * (1f + suppression) * (ArmWounded ? 1.6f : 1f) + reactionTimer;   // ilk görüşte tepki süresi
        reactionTimer = 0f;
        burstLeft = role == Role.Support ? Random.Range(2, 5) : Random.Range(1, 4);
        burstTimer = 0f;
        tacticTimer = Random.Range(3f, 4.5f);     // en fazla bu kadar açıkta kalır
    }

    void UpdatePeek(float dt, bool combat)
    {
        crouched = false;
        // Siper yüksekse yana çık
        if (sidePeek && hasTacCover && FlatDistance(transform.position, peekPos) > 0.25f)
        {
            moveTarget = peekPos;
            moving = true;
            running = false;
            return;
        }
        moving = false;
        tacticTimer -= dt;

        bool recent = Time.time - lastSeenTime < 10f;
        if (canSeePlayer && playerDistance <= shootRange)
        {
            lookYaw = YawTo(player.transform.position);
            aimTimer -= dt;
            if (aimTimer <= 0f) FireBurst(dt, true);
        }
        else if (combat && recent && role != Role.Flanker && FlatDistance(transform.position, threatPos) < shootRange * 1.3f
                 && (role == Role.Support || burstLeft > 1))
        {
            // Göremiyor ama nerede olduğunu biliyor: o bölgeye bastırma ateşi
            lookYaw = YawTo(threatPos);
            aimTimer -= dt;
            if (aimTimer <= 0f) FireBurst(dt, false);
        }
        else
        {
            // Tarama: tahmini yere doğru sağa sola bakar
            lookYaw = YawTo(threatPos) + Mathf.Sin(Time.time * 0.9f + GetInstanceID()) * 30f;
            if (tacticTimer > 1.6f) tacticTimer = 1.6f;
        }

        if ((burstLeft <= 0 && burstTimer <= -0.25f) || tacticTimer <= 0f) EndPeek(false);
    }

    void FireBurst(float dt, bool atPlayer)
    {
        burstTimer -= dt;
        if (burstTimer > 0f) return;
        if (burstLeft > 0)
        {
            if (atPlayer) Fire();
            else FireBlind(threatEye);
            burstLeft--;
            burstTimer = Random.Range(0.3f, 0.6f);
        }
    }

    /// <summary>Peek bitti: geri çekilir; yeterince peek yaptıysa ya da bastırıldıysa yer değiştirir.</summary>
    void EndPeek(bool ducked)
    {
        peeksHere++;
        burstLeft = 0;
        bool relocate = !stationary && hasTacCover && (peeksHere >= maxPeeksHere || (ducked && Random.value < 0.4f));
        if (!stationary && !hasTacCover) relocate = Random.value < 0.6f;   // açıktaysa sürekli yer değiştir

        if (relocate)
        {
            wantNewSpot = true;
            tactic = Tactic.None;
            crouched = true;
            return;
        }
        if (sidePeek && hasTacCover && FlatDistance(transform.position, tacCover) > 0.3f)
        {
            tactic = Tactic.Relocate;
            returningFromPeek = true;
            hasWaypoint = false;
            relocateTimeout = 3f;
            return;
        }
        StartHide(ducked ? Random.Range(1.5f, 3f) : IsPushing ? Random.Range(0.5f, 1.3f) : Random.Range(1.2f, 3.2f));
    }
    #endregion

    // =====================================================================
    #region Siper arama
    /// <summary>
    /// Tehdide göre siper arar: önceden belirlenmiş siper noktaları + çevredeki halkalar.
    /// Bir nokta, eğilmiş gövde hizasında (0,9 m) tehditle arasında engel varsa siperdir.
    /// Ayağa kalkınca ya da yana çıkınca ateş edebiliyorsa (peek) daha değerlidir.
    /// </summary>
    bool FindCover(bool advance, bool needNew, out Vector3 best, out Vector3 bestPeek, out bool bestSide)
    {
        best = bestPeek = transform.position;
        bestSide = false;
        Vector3 origin = transform.position;
        float curThreatDist = FlatDistance(origin, threatPos);

        candidateBuffer.Clear();
        foreach (Vector3 c in coverPoints)
            if (FlatDistance(origin, c) < 45f) Consider(c, origin, curThreatDist, advance, needNew);

        // Çevredeki gerçek engellerin (duvar, kasa, araç, kaya, ev...) tehdide göre arka tarafı ve köşeleri
        AddObstacleCandidates(origin, curThreatDist, advance, needNew);

        // Ek olarak çevredeki halkalar (doğal örtü: arazi, ağaç grupları)
        float angle0 = Random.Range(0f, 360f);
        foreach (float r in new[] { 4f, 9f, 15f, 22f })
        {
            int count = 10;
            for (int i = 0; i < count; i++)
            {
                float a = (angle0 + i * 360f / count + r * 7f) * Mathf.Deg2Rad;
                Consider(origin + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r, origin, curThreatDist, advance, needNew);
            }
        }
        if (candidateBuffer.Count == 0) return false;

        candidateBuffer.Sort((x, y) => y.score.CompareTo(x.score));
        int checks = 0;
        foreach (var (p, _) in candidateBuffer)
        {
            if (++checks > 6) break;
            if (!IsPathClear(origin, p)) continue;
            best = p;
            EvaluatePeek(p, out bestPeek, out bestSide);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Yakındaki engelleri tarar; her birinin tehdide göre arkasını (ve geniş engellerde iki köşesini) aday yapar.
    /// Adaylar yine Consider ile doğrulanır (gerçekten koruyor mu, girilebilir mi).
    /// </summary>
    void AddObstacleCandidates(Vector3 origin, float curThreatDist, bool advance, bool needNew)
    {
        int n = Physics.OverlapSphereNonAlloc(origin + Vector3.up, 32f, nearbyColliders, ObstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = nearbyColliders[i];
            if (!c || c.transform.IsChildOf(transform) || IsPlayerCollider(c) || c.GetComponentInParent<SoldierBrain>()) continue;
            Bounds b = c.bounds;
            if (b.size.x > 60f || b.size.z > 60f) continue;          // zemin / dev arazi parçası
            if (b.max.y < origin.y + 0.85f) continue;                 // eğilmiş gövdeyi örtmeyecek kadar alçak
            if (b.min.y > origin.y + 1.2f) continue;                  // havada (çatı, kule kabini)

            Vector3 center = b.center;
            center.y = origin.y;
            Vector3 away = center - threatPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) continue;
            away.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, away);
            // Kutunun bu yönlerdeki yarı genişliği
            float depth = Mathf.Abs(b.extents.x * away.x) + Mathf.Abs(b.extents.z * away.z);
            float width = Mathf.Abs(b.extents.x * right.x) + Mathf.Abs(b.extents.z * right.z);

            Vector3 behind = center + away * (depth + 0.7f);
            Consider(behind, origin, curThreatDist, advance, needNew);
            if (width > 1.3f)
            {
                Consider(behind + right * (width - 0.6f), origin, curThreatDist, advance, needNew);
                Consider(behind - right * (width - 0.6f), origin, curThreatDist, advance, needNew);
            }
        }
    }

    void Consider(Vector3 p, Vector3 origin, float curThreatDist, bool advance, bool needNew)
    {
        if (!SnapToGround(ref p, origin.y)) return;
        if (needNew && FlatDistance(p, origin) < 3f) return;
        if (FlatDistance(p, failedCover) < 2f) return;
        if (IsClaimed(p)) return;

        float threatDist = FlatDistance(p, threatPos);
        if (threatDist < 12f) return;                                   // oyuncunun dibine gitme
        if (!Blocked(p + Vector3.up * 0.9f, threatEye, out float blockDist)) return;   // korumuyor
        if (IsInsideGeometry(p)) return;

        float score = blockDist < 3.5f ? 3f : 1.2f;                     // siperin dibi > uzaktaki örtü
        // Tam siper: eğilmiş hâlde başı da örtülü ve iki omuzdan da görünmüyor
        Vector3 toThreat = threatPos - p; toThreat.y = 0f;
        Vector3 shoulder = Vector3.Cross(Vector3.up, toThreat.normalized) * 0.28f;
        bool headHidden = Blocked(p + Vector3.up * CrouchHeadHeight, threatEye, out _);
        bool sidesHidden = Blocked(p + shoulder + Vector3.up * 0.8f, threatEye, out _) && Blocked(p - shoulder + Vector3.up * 0.8f, threatEye, out _);
        score += headHidden ? 1.8f : -1.5f;
        score += sidesHidden ? 1f : -0.8f;
        bool standClear = !Blocked(p + Vector3.up * 1.65f, threatEye, out _);
        if (standClear) score += 2f;
        else if (SidePeekPoint(p, out _)) score += 1.6f;
        else score -= 0.8f;                                             // sadece saklanma yeri

        float travel = FlatDistance(origin, p);
        score -= travel * 0.07f;
        // Açıkta koşmayı sevmez: yolun ortası oyuncuya görünüyorsa ve yol uzunsa ceza
        if (travel > 7f && !Blocked(Vector3.Lerp(origin, p, 0.5f) + Vector3.up * 1.2f, threatEye, out _)) score -= advance ? 0.3f : 0.9f;
        if (advance) score += (curThreatDist - threatDist) * 0.09f;     // kuşatıcı: yaklaşan siperler
        else score -= Mathf.Max(0f, curThreatDist - threatDist - 5f) * 0.03f;
        candidateBuffer.Add((p, score));
    }

    void EvaluatePeek(Vector3 p, out Vector3 peek, out bool side)
    {
        peek = p;
        side = false;
        if (!Blocked(p + Vector3.up * 1.65f, threatEye, out _)) return;   // ayağa kalkınca görüyor
        if (SidePeekPoint(p, out Vector3 q)) { peek = q; side = true; }
    }

    bool SidePeekPoint(Vector3 p, out Vector3 q)
    {
        Vector3 toThreat = threatPos - p; toThreat.y = 0f;
        Vector3 right = Vector3.Cross(Vector3.up, toThreat.normalized);
        foreach (float s in new[] { 1f, -1f })
        {
            q = p + right * s * 1.1f;
            if (IsInsideGeometry(q)) continue;
            if (!Blocked(q + Vector3.up * 1.45f, threatEye, out _)) return true;
        }
        q = p;
        return false;
    }

    /// <summary>'from' ile tehdit arasında (asker/oyuncu dışında) engel var mı? dist: engele uzaklık.</summary>
    bool Blocked(Vector3 from, Vector3 to, out float dist)
    {
        dist = 0f;
        Vector3 d = to - from;
        float len = d.magnitude - 1.5f;   // oyuncunun kendi siperini sayma
        if (len <= 0.5f) return false;
        int count = Physics.RaycastNonAlloc(from, d / d.magnitude, rayHits, len, ObstacleMask, QueryTriggerInteraction.Ignore);
        float bestD = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider c = rayHits[i].collider;
            if (c.transform.IsChildOf(transform) || IsPlayerCollider(c) || c.GetComponentInParent<SoldierBrain>()) continue;
            if (rayHits[i].distance < bestD) bestD = rayHits[i].distance;
        }
        if (bestD == float.MaxValue) return false;
        dist = bestD;
        return true;
    }

    bool SnapToGround(ref Vector3 p, float referenceY)
    {
        int count = Physics.RaycastNonAlloc(new Vector3(p.x, referenceY + 4f, p.z), Vector3.down, groundHits, 9f, ObstacleMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        float y = 0f;
        for (int i = 0; i < count; i++)
        {
            Collider c = groundHits[i].collider;
            if (c.transform.IsChildOf(transform) || IsPlayerCollider(c) || c.GetComponentInParent<SoldierBrain>()) continue;
            if (groundHits[i].distance < best) { best = groundHits[i].distance; y = groundHits[i].point.y; }
        }
        if (best == float.MaxValue) return false;
        if (Mathf.Abs(y - referenceY) > 1.6f) return false;   // çatı / uçurum
        p.y = y;
        return true;
    }

    bool IsClaimed(Vector3 p)
    {
        foreach (var kv in claims)
        {
            if (kv.Key == this || !kv.Key) continue;
            if (FlatDistance(kv.Value, p) < 2.5f) return true;
        }
        return false;
    }
    #endregion

    // =====================================================================
    /// <summary>
    /// Iskalayan düşman mermisi: atış hattı boyunca (hedef noktasının biraz ötesine kadar) ilk çarptığı yüzeyde
    /// toz / kıvılcım çıkar; oyuncunun yakınındaysa ara sıra sekip vızıldar.
    /// </summary>
    void ShowMissImpact(Vector3 from, Vector3 target)
    {
        Vector3 d = target - from;
        float len = d.magnitude;
        if (len < 0.1f) return;
        Vector3 dir = d / len;
        int count = Physics.RaycastNonAlloc(from + dir * 0.5f, dir, rayHits, len + 40f, ObstacleMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        RaycastHit impact = default;
        for (int i = 0; i < count; i++)
        {
            Collider c = rayHits[i].collider;
            if (c.transform.IsChildOf(transform) || IsPlayerCollider(c) || c.GetComponentInParent<SoldierBrain>()) continue;
            if (rayHits[i].distance < best) { best = rayHits[i].distance; impact = rayHits[i]; }
        }
        if (best == float.MaxValue) return;

        ImpactFX.Play(impact, dir, false, 70f);
        if (tracer) tracer.SetPosition(1, impact.point);
        if (playerEye && Vector3.Distance(impact.point, playerEye.position) < 22f && Random.value < 0.35f)
            Sfx.Play3D(Sfx.Ricochet, impact.point, 0.75f, 4f, 60f);
    }

    /// <summary>Göremediği tahmini konuma bastırma ateşi: hasar vermez, ama yakından geçerse vızıldar.</summary>
    void FireBlind(Vector3 aimPoint)
    {
        Vector3 from = muzzle ? muzzle.position : EyePos;
        Vector3 dir = (aimPoint - from).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        Vector3 target = aimPoint + side * Random.Range(-3f, 3f) + Vector3.up * Random.Range(-1f, 2f);

        Sfx.Play3D(Sfx.EnemyShot, from, 1f, 8f, 320f);
        if (anim) anim.TriggerShoot();
        ShowTracer(from, target);
        ShowMissImpact(from, target);

        if (playerEye)
        {
            // Mermi hattı oyuncunun başına yakın geçtiyse
            Vector3 seg = target - from;
            float t = Mathf.Clamp01(Vector3.Dot(playerEye.position - from, seg) / seg.sqrMagnitude);
            if (Vector3.Distance(from + seg * t, playerEye.position) < 4f)
                Sfx.Play2D(Sfx.Whizz, 0.45f, Random.Range(0.9f, 1.1f));
        }
    }
}
