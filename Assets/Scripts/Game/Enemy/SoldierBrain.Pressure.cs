using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Asker yapay zekâsının baskı ve toparlanma kısmı:
/// - İlerleme (push): PressureDirector seçilen askerleri oyuncuya doğru siperden sipere yürütür.
/// - Yaralanma: bacağından vurulan topallar, kolundan vurulanın isabeti düşer.
/// - Temas kaybı: arama sonuçsuz kalırsa geldiği yoldan devriyesine döner.
/// </summary>
public partial class SoldierBrain
{
    // ---- Zorluk (level verir) ----
    float accuracyScale = 1f;
    int warningShots;

    /// <summary>Çit ve duvarlardaki geçitler (level verir).</summary>
    static readonly List<Vector3> gates = new List<Vector3>();
    public static void SetGates(IEnumerable<Vector3> points)
    {
        gates.Clear();
        if (points != null) gates.AddRange(points);
    }

    // ---- Yaralar ----
    public bool LegWounded { get; private set; }
    public bool ArmWounded { get; private set; }

    // ---- İlerleme ----
    float pushTimer;
    /// <summary>İlerleyen asker oyuncuya en fazla bu kadar yaklaşır (m).</summary>
    const float PushStandoff = 18f;
    /// <summary>Şu an oyuncuya doğru ilerliyor mu (baskı ya da hücum)?</summary>
    public bool IsPushing => pushTimer > 0f || assault;
    public bool IsMobile => !stationary && !IsSniper && !Passive;
    public bool HasRecentContact => Time.time - Mathf.Max(lastSeenTime, threatTime) < 15f;
    public float DistanceToPlayer => player ? Vector3.Distance(transform.position, player.transform.position) : float.MaxValue;

    /// <summary>Hayatta kalma: henüz çatışma menzilinde değil; durup siper almadan koşarak yaklaşır.</summary>
    bool IsApproaching => assault && FlatDistance(transform.position, assaultTarget) > 130f;
    /// <summary>Uzaktan yaklaşan ve ilerleyen asker daha hızlı koşar.</summary>
    float RunSpeedNow => LegWounded ? runSpeed : runSpeed * (IsApproaching ? 1.5f : IsPushing ? 1.12f : 1f);

    /// <summary>Verilen süre boyunca oyuncuya doğru siperden sipere ilerle.</summary>
    public void StartPush(float duration)
    {
        if (!IsMobile || IsVip || assault || LegWounded || state != State.Combat) return;
        pushTimer = duration;
        assaultTarget = threatPos;
        roleAssigned = true;
        role = Role.Flanker;
        maxPeeksHere = 1;
        // Siperde bekliyorsa beklemeyi kısa kes
        if (tactic == Tactic.Hide) tacticTimer = Mathf.Min(tacticTimer, Random.Range(0.1f, 0.7f));
        wantNewSpot = true;
        if (tactic == Tactic.Hide && suppression < 0.5f) tactic = Tactic.None;
    }

    /// <summary>İlerleyenleri korumak için ateş desteği: saklanmayı kısalt, daha çok ateş et.</summary>
    public void CoverPush()
    {
        if (state != State.Combat || IsSniper || IsPushing) return;
        if (tactic == Tactic.Hide && suppression < 0.5f) tacticTimer = Mathf.Min(tacticTimer, Random.Range(0.2f, 0.9f));
    }

    void UpdatePush(float dt)
    {
        if (pushTimer <= 0f) return;
        pushTimer -= dt;
        assaultTarget = threatPos;
        if (pushTimer <= 0f || LegWounded)
        {
            pushTimer = 0f;
            maxPeeksHere = Random.Range(2, 4);
            // Atılım açıkta bittiyse orada kalma: yakındaki en iyi sipere geç
            if (!hasTacCover && !LegWounded)
            {
                wantNewSpot = true;
                if (tactic == Tactic.Hide) tactic = Tactic.None;
            }
        }
    }

    // =====================================================================
    #region Yaralanma
    void OnWounded(BodyPart part, Vector3 direction)
    {
        if (preview || Passive) return;
        if (part == BodyPart.Leg && !LegWounded)
        {
            LegWounded = true;
            walkSpeed *= 0.55f;
            runSpeed *= 0.42f;
        }
        else if (part == BodyPart.Arm) ArmWounded = true;

        if (anim) anim.TriggerHit();
        if (!player) return;
        AddSuppression(0.7f);
        ReportThreat(player.transform.position, playerEye.position, 6f, false);
        EnterCombat(false);
    }
    #endregion

    // =====================================================================
    #region Temas kaybı ve devriyeye dönüş
    /// <summary>Son görgüden bu kadar sonra (ve yeni ihbar yoksa) temas kaybedilmiş sayılır.</summary>
    const float LostSightAfter = 18f, LostInfoAfter = 10f;
    const float SearchTime = 22f, HoldTime = 10f;
    float lostTimer;
    readonly List<Vector3> trail = new List<Vector3>();       // devriyeden ayrıldığından beri geçtiği yerler
    readonly List<Vector3> returnPath = new List<Vector3>();
    float guardYaw;

    bool ContactLost => !canSeePlayer && Time.time - lastSeenTime > LostSightAfter && Time.time - threatTime > LostInfoAfter;

    /// <summary>Temas kopukken süreyi sayar; arama bitince devriyeye döndürür. Döndüyse true.</summary>
    bool UpdateLostContact(float dt)
    {
        if (assault || !ContactLost) { lostTimer = 0f; return false; }
        lostTimer += dt;
        bool searcher = !stationary && !IsSniper && role != Role.Support;
        if (lostTimer < (searcher ? SearchTime : HoldTime)) return false;
        ReturnToPatrol();
        return true;
    }

    void ReturnToPatrol()
    {
        ReleaseCover();
        returnPath.Clear();
        if (!stationary)
        {
            // Geldiği noktaları tersten izler: duvarların içinden kestirme aramaz
            returnPath.AddRange(trail);
            trail.Clear();
        }
        lostTimer = 0f;
        pushTimer = 0f;
        hasThreat = false;
        lastSeenTime = threatTime = -999f;
        suppression = 0f;
        engagedTime = 0f;
        crouched = false;
        moving = false;
        sniperAim = 0f;
        IsAimingAtPlayer = false;
        waitTimer = Random.Range(0.5f, 2f);
        baseYaw = stationary ? guardYaw : transform.eulerAngles.y;
        SetState(State.Patrol);
        awareness = 0.25f;
    }

    /// <summary>Devriyeden ayrılırken geçtiği yerleri kaydeder.</summary>
    void DropBreadcrumb()
    {
        if (stationary || assault) return;
        Vector3 p = transform.position;
        if (trail.Count > 0 && FlatDistance(trail[trail.Count - 1], p) < 2f) return;
        // Daha önce geçtiği bir yere döndüyse aradaki turu unut
        int back = trail.FindIndex(t => FlatDistance(t, p) < 2.5f);
        if (back >= 0) trail.RemoveRange(back + 1, trail.Count - back - 1);
        else trail.Add(p);
    }

    /// <summary>Dönüş yolunda yürür. Yol bittiyse false (normal devriye).</summary>
    bool FollowReturnPath()
    {
        while (returnPath.Count > 0 && FlatDistance(transform.position, returnPath[returnPath.Count - 1]) < 0.6f)
            returnPath.RemoveAt(returnPath.Count - 1);
        if (returnPath.Count == 0) return false;
        moveTarget = returnPath[returnPath.Count - 1];
        moving = true;
        lookYaw = YawTo(moveTarget);
        return true;
    }
    #endregion

    // =====================================================================
    #region El bombası
    float grenadeReadyAt;
    int grenades = 1;

    public bool CanThrowGrenade(float minRange, float maxRange)
    {
        if (grenades <= 0 || !IsMobile || IsVip || ArmWounded || state != State.Combat || !player) return false;
        if (Time.time < grenadeReadyAt || !HasRecentContact || suppression > 0.5f) return false;
        float d = FlatDistance(transform.position, player.transform.position);
        return d >= minRange && d <= maxRange;
    }

    public void ThrowGrenade()
    {
        grenades--;
        grenadeReadyAt = Time.time + 20f;
        Vector3 feet = player.transform.position - Vector3.up * player.EyeAboveFeet;
        Vector2 miss = Random.insideUnitCircle * 2.2f;
        Vector3 hand = transform.position + Vector3.up * 1.7f + transform.forward * 0.4f;
        Grenade.Throw(hand, feet + new Vector3(miss.x, 0.1f, miss.y), transform);
        if (anim) anim.TriggerShoot();
    }
    #endregion
}
