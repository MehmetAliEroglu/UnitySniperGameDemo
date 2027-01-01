using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dönen projektör. Işık konisinde ve görüş hattında kalan oyuncuyu fark eder;
/// fark etme dolarsa alarm çalar. Kulelerin üstüne yerleştirilir.
/// </summary>
public class Searchlight : MonoBehaviour
{
    public static readonly List<Searchlight> All = new List<Searchlight>();

    [Tooltip("Ortadan sağa/sola tarama açısı.")]
    public float sweepAngle = 55f;
    public float sweepSpeed = 0.25f;
    public float range = 90f;
    public float spotAngle = 18f;
    [Tooltip("Oyuncuyu ışıkta kaç saniye görünce alarm çalsın.")]
    public float detectTime = 2.2f;

    public float Awareness { get; private set; }
    public bool SeesPlayer { get; private set; }

    Light spot;
    float baseYaw, phase;
    Transform player;
    Camera playerCam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Setup(Light light, float yaw)
    {
        spot = light;
        baseYaw = yaw;
        phase = Random.value * 10f;
    }

    void Update()
    {
        if (GameTime.Paused) return;
        phase += Time.deltaTime * sweepSpeed;
        // Eğim de değişir: bazen üssün içini, bazen uzaktaki tepeleri tarar (siperin arkasında eğil!)
        float pitch = Mathf.Lerp(-3f, 20f, 0.5f + 0.5f * Mathf.Sin(phase * 0.63f + 1.3f));
        transform.rotation = Quaternion.Euler(pitch, baseYaw + Mathf.Sin(phase) * sweepAngle, 0f);

        if (!player)
        {
            var c = FindAnyObjectByType<FixedControllerPro>();
            if (!c) return;
            player = c.transform;
            playerCam = c.playerCamera;
        }

        Vector3 target = playerCam ? playerCam.transform.position : player.position;
        Vector3 to = target - transform.position;
        float d = to.magnitude;
        SeesPlayer = d < range && Vector3.Angle(transform.forward, to) < spotAngle * 0.6f
                     && !Physics.Raycast(transform.position + to.normalized * 0.5f, to.normalized, d - 1.5f, ~(1 << 2), QueryTriggerInteraction.Ignore);

        if (SeesPlayer && !GameEvents.AlarmActive)
        {
            Awareness += Time.deltaTime / detectTime;
            if (Awareness >= 1f) { GameEvents.RaiseDetection(); GameEvents.RaiseAlarm(transform.position); }
        }
        else Awareness = Mathf.Max(0f, Awareness - Time.deltaTime * 0.5f);

        if (spot) spot.color = Color.Lerp(new Color(1f, 0.97f, 0.85f), new Color(1f, 0.35f, 0.25f), GameEvents.AlarmActive ? 1f : Awareness);
    }
}
