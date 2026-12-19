using UnityEngine;

/// <summary>
/// Kamera üzerindeki "his" efektleri: ateş tepmesi, sarsıntı (shake) ve anlık darbeler (kick).
/// MainCamera üzerinde durur; bakış yönünü CameraRoot yönetir, bu script sadece üstüne ofset ekler.
/// Kare hızından bağımsızdır.
/// </summary>
public class CameraRecoil : MonoBehaviour
{
    [Header("Recoil Settings")]
    [Tooltip("Dikeyde ne kadar zıplasın (derece)?")]
    public float recoilUp = 2f;
    [Tooltip("Yanlara rastgele ne kadar kaysın (derece)?")]
    public float recoilSide = 1f;
    [Tooltip("Rastgele yatma (roll) miktarı (derece).")]
    public float recoilRoll = 1.5f;
    [Tooltip("Tepmenin ne kadarı anında uygulansın (0-1). Yüksek = daha sert, 'tok' vuruş.")]
    [Range(0f, 1f)] public float instantKick = 0.4f;

    [Header("Speed Settings")]
    [Tooltip("Tepmenin keskinliği. Yüksek = daha ani.")]
    public float snappiness = 6f;
    [Tooltip("Kameranın eski açısına dönüş hızı.")]
    public float returnSpeed = 2f;
    [Tooltip("Slow-motion'da tepme de yavaşlasın mı? (Max Payne hissi)")]
    public bool scaleWithTime = true;

    [Header("Shake")]
    [Tooltip("Sarsıntı 1'deyken maksimum açı (derece).")]
    public float maxShakeAngle = 3f;
    public float shakeFrequency = 22f;
    [Tooltip("Sarsıntının saniyede sönme hızı.")]
    public float shakeDecay = 2.5f;

    Vector3 currentRotation;
    Vector3 targetRotation;
    float trauma;
    float seed;

    void Awake()
    {
        seed = Random.value * 100f;
    }

    void LateUpdate()
    {
        float dt = scaleWithTime ? Time.deltaTime : Time.unscaledDeltaTime;
        float dtU = Time.unscaledDeltaTime;

        // 1. Hedef tepme yavaşça sıfıra döner
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, 1f - Mathf.Exp(-returnSpeed * dt));
        // 2. Mevcut açı hedefe keskin şekilde yaklaşır
        currentRotation = Vector3.Lerp(currentRotation, targetRotation, 1f - Mathf.Exp(-snappiness * dt));

        // 3. Sarsıntı (trauma² ile: küçük darbeler hafif, büyükler sert)
        trauma = Mathf.Max(0f, trauma - shakeDecay * dtU);
        Vector3 shake = Vector3.zero;
        if (trauma > 0f)
        {
            float t = Time.unscaledTime * shakeFrequency;
            float amount = trauma * trauma * maxShakeAngle;
            shake = new Vector3(
                (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(seed + 10f, t) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(seed + 20f, t) - 0.5f) * amount);
        }

        transform.localRotation = Quaternion.Euler(currentRotation + shake);
    }

    /// <summary>Ateş edilince çağır.</summary>
    public void FireRecoil() => FireRecoil(1f);

    /// <summary>Ateş edilince çağır. scale: duruş çarpanı (yüzüstü / iki ayak tepmeyi azaltır).</summary>
    public void FireRecoil(float scale)
    {
        // Negatif X kamerayı yukarı kaldırır.
        Vector3 kick = new Vector3(
            -recoilUp,
            Random.Range(-recoilSide, recoilSide),
            Random.Range(-recoilRoll, recoilRoll)) * scale;

        targetRotation += kick;
        currentRotation += kick * instantKick; // anlık "tok" vuruş
    }

    /// <summary>Kamera sarsıntısı ekle (0-1 arası, birikir).</summary>
    public void AddShake(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    /// <summary>Anlık açı darbesi (ör. iniş, patlama). Euler derece.</summary>
    public void AddKick(Vector3 euler)
    {
        targetRotation += euler;
    }
}
