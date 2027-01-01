using UnityEngine;

// Lives on the motor pool of a user's own world and gives back the map picture with it.
public sealed class KitGarage : MonoBehaviour
{
    public KitField field;
    void OnDestroy()=>field?.Release();
}
