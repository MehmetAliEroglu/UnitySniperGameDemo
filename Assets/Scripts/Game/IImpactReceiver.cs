using UnityEngine;

/// <summary>Mermi çarptığında isabet noktasını ve yönünü öğrenmek isteyen objeler (çelik hedef vb.).</summary>
public interface IImpactReceiver
{
    void OnBulletHit(RaycastHit hit, Vector3 direction, float traveled);
}
