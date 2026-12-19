using UnityEngine;

/// <summary>Objeyi sürekli döndürür (radar, helikopter pervanesi, rüzgâr gülü).</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
