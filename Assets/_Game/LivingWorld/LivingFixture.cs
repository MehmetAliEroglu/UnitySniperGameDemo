using UnityEngine;

public sealed class LivingFixture : MonoBehaviour, IDamageable
{
    public enum Kind { Glass, Lamp, Loose }
    public Kind type;
    public bool broken;
    public void TakeDamage(float amount)
    {
        if(broken||amount<=0)return;
        broken=true;
        if(type==Kind.Glass){gameObject.SetActive(false);return;}
        if(type==Kind.Lamp)
        {
            var bulb=GetComponentInChildren<Light>();
            if(bulb)bulb.enabled=false;
            return;
        }
        var body=gameObject.AddComponent<Rigidbody>();
        body.mass=12;
        body.AddTorque(new Vector3(.76f,.2f,.52f),ForceMode.Impulse);
        Invoke(nameof(Freeze),4);
    }
    void Freeze()
    {
        if(TryGetComponent(out Rigidbody body))Destroy(body);
    }
}
