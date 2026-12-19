using UnityEngine;

/// <summary>Hareketli hedef: çelik hedefi bir ray boyunca ileri geri taşır (dönüşlerde yavaşlar).</summary>
public class MovingTarget : MonoBehaviour
{
    /// <summary>Tüm hareketli hedeflerin hızı (m/s), ayar panelinden değişir.</summary>
    public static float Speed = 3f;

    Vector3 a, b;
    float phase;

    public void Setup(Vector3 from, Vector3 to)
    {
        a = from;
        b = to;
        phase = UnityEngine.Random.value;
    }

    void Update()
    {
        float length = Vector3.Distance(a, b);
        if (length < 0.1f || GameTime.Paused) return;
        phase += Time.deltaTime * Speed / length;
        float t = Mathf.PingPong(phase, 1f);
        t = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(a, b, t);
    }
}
