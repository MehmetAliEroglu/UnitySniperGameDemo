using UnityEngine;

/// <summary>
/// Kamera üzerindeki "his" efektleri: ateş tepmesi, sarsıntı (shake) ve anlık darbeler (kick).
/// MainCamera üzerinde durur; bakış yönünü CameraRoot yönetir, bu script sadece üstüne ofset ekler.
/// Kare hızından bağımsızdır.
/// </summary>
public class CameraRecoil : MonoBehaviour
{
    [Header("Silah tepmesi (tepe değerleri, derece)")]
    [Tooltip("Dürbünsüz atışta kameranın kalkacağı EN YÜKSEK açı. Silah çarpanı bunun üstüne uygulanır.")]
    public float recoilUp = 4.04f;
    [Tooltip("Yanlara rastgele en fazla kayma.")]
    public float recoilSide = 1.35f;
    [Tooltip("Rastgele en fazla yatma (roll).")]
    public float recoilRoll = 1f;
    [Tooltip("Tepe noktasına ulaşma süresi (sn). Dönüş de buna bağlıdır: 0,085 ile 0,5 sn'de %95'ten fazlası geri döner.")]
    [Range(0.03f, 0.2f)] public float recoilPeakTime = 0.085f;
    [Tooltip("Dürbünde tepme: dürbünsüz tepenin her derecesi, ekranın yarı yüksekliğinin bu oranı kadar kaldırır. Zoom arttıkça açı kendiliğinden küçülür.")]
    public float scopedKickPerDegree = 0.055f;
    [Tooltip("Dürbünde tepme ekranın yarı yüksekliğinin bu oranını hiçbir zoomda geçemez.")]
    [Range(0.05f, 0.4f)] public float scopedKickLimit = 0.37f;

    [Header("Diğer darbeler (iniş, şarjör, hasar) — silah tepmesinden bağımsız")]
    [Tooltip("Darbenin keskinliği. Yüksek = daha ani.")]
    public float snappiness = 6f;
    [Tooltip("Darbeden sonra eski açıya dönüş hızı. Silah tepmesini etkilemez.")]
    public float returnSpeed = 2f;
    [Tooltip("Slow-motion'da tepme de yavaşlasın mı? (Max Payne hissi)")]
    public bool scaleWithTime = true;

    [Header("Shake")]
    [Tooltip("Sarsıntı 1'deyken maksimum açı (derece).")]
    public float maxShakeAngle = 3f;
    public float shakeFrequency = 22f;
    [Tooltip("Sarsıntının saniyede sönme hızı.")]
    public float shakeDecay = 2.5f;

    // Diğer darbeler
    Vector3 currentRotation;
    Vector3 targetRotation;
    // Silah tepmesi: kritik sönümlü yay (konum + hız)
    Vector3 gunRecoil, gunRecoilVelocity;
    float trauma;
    float seed;
    Camera cam;

    /// <summary>Silah tepmesinin şu anki kamera ofseti (derece; negatif x = yukarı).</summary>
    public Vector3 GunRecoil => gunRecoil;

    void Awake()
    {
        seed = Random.value * 100f;
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        float dt = scaleWithTime ? Time.deltaTime : Time.unscaledDeltaTime;
        float dtU = Time.unscaledDeltaTime;

        StepGunRecoil(dt);

        // 1. Hedef darbe yavaşça sıfıra döner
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

        // Bakış yönü (fare) CameraRoot'ta tutulur; tepme yalnızca bu ofsettir. Bu yüzden dönüş,
        // oyuncunun o sırada yaptığı fare hareketine dokunmaz.
        transform.localRotation = Quaternion.Euler(ClampToView(gunRecoil) + currentRotation + shake);
    }

    /// <summary>
    /// Kritik sönümlü yayın kesin çözümü: kare hızından bağımsız, salınımsız.
    /// Bir darbe recoilPeakTime'da tepeye çıkar, sonra üstel olarak sıfıra döner.
    /// </summary>
    void StepGunRecoil(float dt)
    {
        if (dt <= 0f) return;
        float w = 1f / Mathf.Max(0.01f, recoilPeakTime);
        float decay = Mathf.Exp(-w * dt);
        Vector3 b = gunRecoilVelocity + gunRecoil * w;
        Vector3 x = (gunRecoil + b * dt) * decay;
        gunRecoilVelocity = b * decay - x * w;
        gunRecoil = x;
    }

    /// <summary>Üst üste atışlarda ya da zoom değişirken bile hedef görüntüden çıkmasın.</summary>
    Vector3 ClampToView(Vector3 r)
    {
        if (!cam) return r;
        float limit = cam.fieldOfView * 0.5f * scopedKickLimit;
        float size = new Vector2(r.x, r.y).magnitude;
        return size > limit ? r * (limit / size) : r;
    }

    /// <summary>Dürbünde (scopeFov: dikey görüş açısı) ya da dürbünsüz (0) tek atışın tepe açısı.</summary>
    public float PeakAngle(float scale, float scopeFov)
    {
        float hip = Mathf.Abs(recoilUp) * scale;
        if (scopeFov <= 0f) return hip;
        float half = scopeFov * 0.5f;
        return Mathf.Min(hip, half * Mathf.Min(scopedKickLimit, hip * scopedKickPerDegree));
    }

    /// <summary>
    /// Ateş edilince çağır. scale: duruş çarpanı (yüzüstü / iki ayak tepmeyi azaltır).
    /// scopeFov: dürbündeyken dikey görüş açısı, değilse 0.
    /// </summary>
    public void FireRecoil(float scale = 1f, float scopeFov = 0f)
    {
        float hip = Mathf.Abs(recoilUp) * scale;
        if (hip < 0.0001f) return;
        float ratio = PeakAngle(scale, scopeFov) / hip;
        // Negatif X kamerayı yukarı kaldırır.
        Vector3 peak = new Vector3(
            -recoilUp,
            Random.Range(-recoilSide, recoilSide),
            Random.Range(-recoilRoll, recoilRoll)) * (scale * ratio);
        // Tepe açısı tam "peak" olacak hız darbesi: x_tepe = v / (w·e)
        gunRecoilVelocity += peak * (Mathf.Exp(1f) / Mathf.Max(0.01f, recoilPeakTime));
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
