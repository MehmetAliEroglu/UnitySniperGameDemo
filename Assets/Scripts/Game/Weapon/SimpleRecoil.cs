using UnityEngine;

public class SimpleRecoil : MonoBehaviour
{
    public float recoilAmount = 2f;
    public float recoilRecovery = 5f;

    private Vector3 targetRotation;
    private Vector3 currentRotation;

    void Update()
    {
        // Ateş → recoil uygula
        if (Input.GetMouseButtonDown(0))
        {
            targetRotation += new Vector3(-recoilAmount, Random.Range(-1f, 1f), 0);
        }

        // Yumuşat
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, Time.deltaTime * recoilRecovery);
        currentRotation = Vector3.Slerp(currentRotation, targetRotation, Time.deltaTime * recoilRecovery);

        transform.localRotation = Quaternion.Euler(currentRotation);
    }
}
