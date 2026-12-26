using System;
using UnityEngine;

/// <summary>Bir öldürmenin ayrıntıları (puan ve bildirimler için).</summary>
public struct KillInfo
{
    public EnemyHealth enemy;
    public Vector3 position;
    public bool headshot;
    public float distance;
    public bool isVip;
    /// <summary>Aynı merminin kaçıncı öldürmesi (2+ = delip geçerek çoklu öldürme).</summary>
    public int multiKill;
}

/// <summary>
/// Oyun genelindeki olaylar. Sistemler birbirini tanımadan haberleşir:
/// örn. EnemyHealth "düşman öldü" der, MissionManager ve görevler bunu dinler.
/// Yeni bir sistem sadece ilgili Raise metodunu çağırır.
/// </summary>
public static class GameEvents
{
    /// <summary>Düşman öldü. bool: kafadan vuruşla mı.</summary>
    public static event Action<EnemyHealth, bool> EnemyKilled;
    /// <summary>Oyuncunun mermisiyle öldürme (mesafe, kafadan vuruş vb. ayrıntılarla).</summary>
    public static event Action<KillInfo> KillConfirmed;
    /// <summary>Oyuncu ateş etti. Vector3: atış konumu (yakındaki düşmanlar duyar).</summary>
    public static event Action<Vector3> ShotFired;
    /// <summary>Silah sesi yayıldı: konum ve duyulma yarıçapı (susturucu ve ses maskesi yarıçapı küçültür).</summary>
    public static event Action<Vector3, float> GunshotNoise;
    /// <summary>Mermi bir şeye çarptı. bool: düşmana mı (isabet istatistiği ve hitmarker için).</summary>
    public static event Action<bool> ShotHit;
    /// <summary>Mermi bir yere çarptı (yakındaki düşmanlar irkilir).</summary>
    public static event Action<Vector3> BulletImpact;
    /// <summary>Bir asker ceset buldu. Vector3: cesedin konumu.</summary>
    public static event Action<Vector3> BodyFound;
    /// <summary>Alarm çaldı. Vector3: alarmın kaynağı.</summary>
    public static event Action<Vector3> AlarmRaised;
    /// <summary>Oyuncu hasar aldı. float: hasar, Vector3: saldırganın konumu.</summary>
    public static event Action<float, Vector3> PlayerDamaged;
    /// <summary>Oyuncu öldü.</summary>
    public static event Action PlayerDied;

    /// <summary>Bu sahnede alarm çaldı mı?</summary>
    public static bool AlarmActive { get; private set; }
    /// <summary>Bu görevde alarm hiç çaldı mı? (Düşman sakinleşip alarm sönse de true kalır: gizlilik bonusları için.)</summary>
    public static bool AlarmEverRaised { get; private set; }

    /// <summary>Düşman teması kaybedip devriyeye döndü: alarm söner, yeniden çalabilir.</summary>
    public static void CalmAlarm() => AlarmActive = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        EnemyKilled = null;
        KillConfirmed = null;
        ShotFired = null;
        ShotHit = null;
        BulletImpact = null;
        GunshotNoise = null;
        BodyFound = null;
        AlarmRaised = null;
        PlayerDamaged = null;
        PlayerDied = null;
        AlarmActive = AlarmEverRaised = false;
        AlarmRadius = float.PositiveInfinity;
    }

    /// <summary>Yeni sahne/level başlarken çağrılır.</summary>
    public static void ResetLevelState()
    {
        AlarmActive = AlarmEverRaised = false;
        AlarmRadius = float.PositiveInfinity;
    }

    /// <summary>Alarmı duyan mesafe. Sonsuz: bütün harita (küçük bölümler). Açık arazide sadece yakındakiler duyar.</summary>
    public static float AlarmRadius = float.PositiveInfinity;
    /// <summary>Alarm bölgesel mi (bir yerde çalması başka yerde yeniden çalmasını engellemez)?</summary>
    public static bool RegionalAlarm => !float.IsPositiveInfinity(AlarmRadius);

    public static void RaiseEnemyKilled(EnemyHealth enemy, bool headshot) => EnemyKilled?.Invoke(enemy, headshot);
    public static void RaiseKillConfirmed(KillInfo info) => KillConfirmed?.Invoke(info);
    public static void RaiseShotFired(Vector3 position) => ShotFired?.Invoke(position);
    public static void RaiseShotHit(bool hitEnemy) => ShotHit?.Invoke(hitEnemy);
    public static void RaiseBulletImpact(Vector3 point) => BulletImpact?.Invoke(point);
    public static void RaiseGunshotNoise(Vector3 position, float radius) => GunshotNoise?.Invoke(position, radius);
    public static void RaiseBodyFound(Vector3 position) => BodyFound?.Invoke(position);
    public static void RaisePlayerDamaged(float amount, Vector3 from) => PlayerDamaged?.Invoke(amount, from);
    public static void RaisePlayerDied() => PlayerDied?.Invoke();

    /// <summary>Alarmı çalar (alarm sürerken tekrar yayınlanmaz; bölgesel alarmda her bölge ayrı).</summary>
    public static void RaiseAlarm(Vector3 source)
    {
        if (AlarmActive && !RegionalAlarm) return;
        AlarmActive = AlarmEverRaised = true;
        AlarmRaised?.Invoke(source);
    }
}
