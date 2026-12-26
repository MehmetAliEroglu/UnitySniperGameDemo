using UnityEngine;

/// <summary>Merminin vurduğu bölge.</summary>
public enum BodyPart { Torso, Head, Arm, Leg }

/// <summary>İsabet kutusunun hangi vücut bölgesine ait olduğunu söyler (Ragdoll kurarken ekler).</summary>
public class BodyPartTag : MonoBehaviour
{
    public BodyPart part;

    /// <summary>Kol ve bacak isabetinin hasar çarpanı.</summary>
    public const float LimbMultiplier = 0.6f;

    public static BodyPart Of(Collider c)
    {
        if (!c) return BodyPart.Torso;
        if (c.CompareTag("Head")) return BodyPart.Head;
        return c.TryGetComponent(out BodyPartTag t) ? t.part : BodyPart.Torso;
    }

    /// <summary>
    /// Tek hasar formülü: hem mermi hem de "bu atış öldürür mü" tahmini (son öldürme kamerası) bunu kullanır.
    /// Kafa ve gövde 1x (silahın kafa çarpanı olabilir), kol/bacak 0,6x; zırh yalnızca gövdeyi korur.
    /// </summary>
    public static float Damage(float damage, BodyPart part, EnemyHealth enemy, float headMultiplier)
    {
        switch (part)
        {
            case BodyPart.Head: return damage * headMultiplier;
            case BodyPart.Arm:
            case BodyPart.Leg: return damage * LimbMultiplier;
            default: return damage * (enemy ? enemy.torsoArmor : 1f);
        }
    }
}
