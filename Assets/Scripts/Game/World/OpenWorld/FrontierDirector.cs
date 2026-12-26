using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Açık arazi görevinin akışı: yer adlarını duyurur, mühimmat sandıklarını dağıtır, çatışma dinince
/// alarmı susturur ve az düşman kalınca yerlerini işaretler (koca haritada son askeri aratmamak için).
/// </summary>
public class FrontierDirector : MonoBehaviour
{
    const int AmmoPerCrate = 12;
    const int RevealLast = 6;
    const float CalmTime = 12f;

    FrontierPlan plan;
    Transform player;
    SniperGunNew gun;
    readonly HashSet<FrontierPlace> visited = new HashSet<FrontierPlace>();
    readonly HashSet<int> looted = new HashSet<int>();
    float timer, calm;
    bool revealed;

    public static void Create(FrontierPlan plan, Transform parent)
    {
        var go = new GameObject("FrontierDirector");
        go.transform.SetParent(parent, false);
        go.AddComponent<FrontierDirector>().plan = plan;
    }

    void Start()
    {
        FixedControllerPro c = FindAnyObjectByType<FixedControllerPro>();
        if (c) player = c.transform;
        gun = FindAnyObjectByType<SniperGunNew>();
    }

    void Update()
    {
        if (GameTime.Paused || !player || (timer -= Time.deltaTime) > 0f) return;
        const float step = 0.25f;
        timer = step;
        Vector3 pos = player.position;

        foreach (FrontierPlace p in plan.places)
        {
            if (visited.Contains(p) || FlatSqr(p.center, pos) > (p.radius + 45f) * (p.radius + 45f)) continue;
            visited.Add(p);
            MissionUI.Announce($"<color=#E8D9B0>{p.name.ToUpperInvariant()}</color>");
            break;
        }

        for (int i = 0; i < plan.ammo.Count; i++)
        {
            if (looted.Contains(i) || (plan.ammo[i] - pos).sqrMagnitude > 2.4f * 2.4f) continue;
            looted.Add(i);
            if (gun) gun.AddReserve(AmmoPerCrate);
            Sfx.PlayUI(Sfx.UIClick);
            MissionUI.Announce($"<color=#9BE36B>MÜHİMMAT SANDIĞI</color>\n<size=22>+{AmmoPerCrate} mermi</size>");
        }

        int alive = 0;
        bool fighting = false;
        foreach (SoldierBrain s in SoldierBrain.All)
        {
            if (!s.isActiveAndEnabled) continue;
            alive++;
            if (s.CurrentState == SoldierBrain.State.Combat) fighting = true;
        }
        calm = fighting ? 0f : calm + step;
        if (GameEvents.AlarmActive && calm > CalmTime) GameEvents.CalmAlarm();

        if (!revealed && alive > 0 && alive <= RevealLast)
        {
            revealed = true;
            foreach (SoldierBrain s in SoldierBrain.All)
                if (s.isActiveAndEnabled) EnemyTag.Tag(s.GetComponent<EnemyHealth>());
            MissionUI.Announce($"<color=#FFC74D>SON {alive} DÜŞMAN</color>\n<size=22>Yerleri işaretlendi</size>");
        }
    }

    static float FlatSqr(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x, z = a.z - b.z;
        return x * x + z * z;
    }
}
