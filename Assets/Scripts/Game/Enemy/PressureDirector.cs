using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Çatışmanın temposu. Düşman oyuncunun yerini bildiği sürece dalga dalga ilerler: birkaç asker siperden
/// sipere yaklaşırken diğerleri ateşle korur. Yaklaşınca el bombası atarlar. Aynı yerde uzun süre kalıp
/// ateş etmek giderek riskli olur. Herkes teması kaybedince alarm söner.
/// </summary>
public class PressureDirector : MonoBehaviour
{
    public static PressureDirector Instance { get; private set; }

    /// <summary>İlerleyen en yakın düşmanın uzaklığı (m); yoksa -1.</summary>
    public float NearestPusher { get; private set; } = -1f;
    public Vector3 NearestPusherPosition { get; private set; }
    /// <summary>0-1: düşman ne kadar yakın ve kalabalık (HUD ve kalp atışı).</summary>
    public float Tension { get; private set; }

    float intensity = 1f;
    float pushCooldown = 8f, grenadeCooldown = 12f, tick, calmTimer;
    bool allowGrenades = true;
    readonly List<SoldierBrain> mobile = new List<SoldierBrain>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    /// <summary>intensity: 0,5 = sakin (ilk level), 1 = normal.</summary>
    public static PressureDirector Create(float intensity, bool grenades)
    {
        foreach (PressureDirector old in FindObjectsByType<PressureDirector>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        var d = new GameObject("PressureDirector").AddComponent<PressureDirector>();
        d.intensity = Mathf.Clamp(intensity, 0.2f, 2f);
        d.allowGrenades = grenades;
        Instance = d;
        return d;
    }

    void Update()
    {
        if (GameTime.Paused || (MissionManager.Instance && !MissionManager.Instance.IsPlaying)) return;
        float dt = Time.deltaTime;
        pushCooldown -= dt;
        grenadeCooldown -= dt;
        tick -= dt;
        if (tick > 0f) return;
        tick = 0.4f;
        Evaluate(0.4f);
    }

    void Evaluate(float dt)
    {
        mobile.Clear();
        bool anyHunting = false, contact = false;
        int combat = 0, pushing = 0;
        float nearest = float.MaxValue;
        foreach (SoldierBrain s in SoldierBrain.All)
        {
            if (!s || !s.isActiveAndEnabled || s.Passive) continue;
            if (s.CurrentState == SoldierBrain.State.Combat || s.CurrentState == SoldierBrain.State.Alert) anyHunting = true;
            if (s.CurrentState != SoldierBrain.State.Combat) continue;
            combat++;
            if (s.HasRecentContact) contact = true;
            if (s.IsPushing)
            {
                pushing++;
                float d = s.DistanceToPlayer;
                if (d < nearest) { nearest = d; NearestPusherPosition = s.transform.position; }
            }
            if (s.IsMobile && !s.IsVip && !s.LegWounded) mobile.Add(s);
        }
        NearestPusher = nearest < float.MaxValue ? nearest : -1f;
        float near = NearestPusher < 0f ? 0f : Mathf.InverseLerp(70f, 18f, NearestPusher);
        Tension = Mathf.MoveTowards(Tension, near, dt * 0.6f);

        // Herkes teması kaybedip devriyeye döndüyse alarm söner
        calmTimer = anyHunting ? 0f : calmTimer + dt;
        if (GameEvents.AlarmActive && calmTimer > 4f && !SurvivalDirector.Instance) GameEvents.CalmAlarm();

        if (!contact || mobile.Count == 0) return;
        if (pushCooldown <= 0f) LaunchPush(pushing);
        if (allowGrenades && grenadeCooldown <= 0f) TryGrenade();
    }

    void LaunchPush(int alreadyPushing)
    {
        int want = Mathf.Clamp(Mathf.CeilToInt(mobile.Count * 0.45f * intensity), 1, 4) - alreadyPushing;
        pushCooldown = Random.Range(13f, 19f) / intensity;
        if (want <= 0) return;

        mobile.Sort((a, b) => a.DistanceToPlayer.CompareTo(b.DistanceToPlayer));
        int sent = 0;
        foreach (SoldierBrain s in mobile)
        {
            if (sent >= want) break;
            if (s.IsPushing || !s.HasRecentContact) continue;
            s.StartPush(Random.Range(20f, 30f));
            if (s.IsPushing) sent++;
        }
        if (sent == 0) return;
        foreach (SoldierBrain s in SoldierBrain.All) if (s && !s.IsPushing) s.CoverPush();
    }

    void TryGrenade()
    {
        foreach (SoldierBrain s in mobile)
        {
            if (!s.CanThrowGrenade(13f, 38f)) continue;
            s.ThrowGrenade();
            grenadeCooldown = Random.Range(12f, 18f) / intensity;
            return;
        }
        grenadeCooldown = 1f;
    }
}
