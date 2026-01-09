using UnityEngine;

public class EnemyMoveTest : MonoBehaviour
{
    public Transform rightArm; // Inspector’dan atayacaksýn

    void Update()
    {
        if (Input.GetKey(KeyCode.R))
        {
            // Kol yukarý kalksýn
            rightArm.localRotation = Quaternion.Euler(-60, 0, 0);
        }
        else
        {
            // Kol eski haline dönsün
            rightArm.localRotation = Quaternion.identity;
        }
    }
}
