using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zaman ölçeğini (slow-motion, duraklatma) tek merkezden yönetir.
/// Birden fazla sistem aynı anda yavaşlatma isteyebilir (dürbün odaklanması, mermi kamerası...);
/// en yavaş istek kazanır, istek bırakılınca otomatik olarak normale döner.
/// Böylece sistemler birbirinin Time.timeScale değerini ezmez.
/// </summary>
public static class GameTime
{
    static readonly Dictionary<object, float> requests = new Dictionary<object, float>();
    static float baseFixedDeltaTime = -1f;
    static bool paused;

    /// <summary>Oyun duraklatıldı mı (harita, menü vb.)</summary>
    public static bool Paused => paused;

    /// <summary>Duraklatma hariç aktif yavaşlatma çarpanı (1 = normal).</summary>
    public static float Scale { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        requests.Clear();
        paused = false;
        baseFixedDeltaTime = -1f;
        Scale = 1f;
    }

    /// <summary>Bir sistemin yavaşlatma isteğini ekler/günceller. scale: 0.01 - 1</summary>
    public static void Request(object owner, float scale)
    {
        if (owner == null) return;
        requests[owner] = Mathf.Clamp(scale, 0.01f, 1f);
        Apply();
    }

    /// <summary>Sistemin yavaşlatma isteğini kaldırır.</summary>
    public static void Release(object owner)
    {
        if (owner != null && requests.Remove(owner)) Apply();
    }

    public static void SetPaused(bool value)
    {
        paused = value;
        Apply();
    }

    static void Apply()
    {
        if (baseFixedDeltaTime <= 0f) baseFixedDeltaTime = Time.fixedDeltaTime;

        float scale = 1f;
        foreach (float s in requests.Values) scale = Mathf.Min(scale, s);
        Scale = scale;

        Time.timeScale = paused ? 0f : scale;
        // Fizik adımını da ölçekliyoruz ki slow-motion'da rigidbody'ler takılarak değil akıcı hareket etsin.
        Time.fixedDeltaTime = baseFixedDeltaTime * scale;
    }
}
