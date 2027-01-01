using UnityEngine;

/// <summary>Hava kararınca yanan lamba. Ampulü vurulursa söner.</summary>
public sealed class KitGlow : MonoBehaviour
{
    public Light isik;
    LivingFixture bulb;
    void Start()=>TryGetComponent(out bulb);
    void Update(){if(isik)isik.enabled=KitSky.Dark&&!(bulb&&bulb.broken);}
}
