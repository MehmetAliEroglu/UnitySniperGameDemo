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
    /// <summary>Oyuncu araçla çarptı: atış istatistikleri (mesafe, seri, silah ustalığı) sayılmaz.</summary>
    public bool vehicle;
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
    public static event Action PlayerDetected;
    public static void RaiseDetection() => PlayerDetected?.Invoke();

    /// <summary>Bu sahnede alarm çaldı mı?</summary>
    public static bool AlarmActive { get; private set; }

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
        PlayerDetected = null;
        PlayerDied = null;
        AlarmActive = false;
    }

    /// <summary>Yeni sahne/level başlarken çağrılır.</summary>
    public static void ResetLevelState() => AlarmActive = false;

    public static void RaiseEnemyKilled(EnemyHealth enemy, bool headshot) => EnemyKilled?.Invoke(enemy, headshot);
    public static void RaiseKillConfirmed(KillInfo info) => KillConfirmed?.Invoke(info);
    public static void RaiseShotFired(Vector3 position) => ShotFired?.Invoke(position);
    public static void RaiseShotHit(bool hitEnemy) => ShotHit?.Invoke(hitEnemy);
    public static void RaiseBulletImpact(Vector3 point) => BulletImpact?.Invoke(point);
    public static void RaiseGunshotNoise(Vector3 position, float radius) => GunshotNoise?.Invoke(position, radius);
    public static void RaiseBodyFound(Vector3 position) => BodyFound?.Invoke(position);
    public static void RaisePlayerDamaged(float amount, Vector3 from) => PlayerDamaged?.Invoke(amount, from);
    public static void RaisePlayerDied() => PlayerDied?.Invoke();

    /// <summary>Alarmı çalar (sahne başına bir kez yayınlanır).</summary>
    public static void RaiseAlarm(Vector3 source)
    {
        if (AlarmActive) return;
        AlarmActive = true;
        AlarmRaised?.Invoke(source);
    }
}
