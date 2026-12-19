using UnityEngine;

/// <summary>Kamp ateşi / meşale gibi titreyen ışık.</summary>
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    public float baseIntensity = 2f;
    public float amount = 0.6f;
    public float speed = 8f;

    Light lightSource;
    float seed;

    void Awake()
    {
        lightSource = GetComponent<Light>();
        seed = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed);
        lightSource.intensity = baseIntensity + (n - 0.5f) * 2f * amount;
    }
}
