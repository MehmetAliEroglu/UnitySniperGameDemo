using UnityEngine;

public class WeaponSway : MonoBehaviour
{
    [Header("Sway Settings")]
    public float swayAmount = 0.02f;   // Fare hareketine göre sallanma miktarý
    public float smoothAmount = 6f;    // Ne kadar yumuþak geçiþ olacaðý

    [Header("Breathing Settings")]
    public float breathingAmount = 0.02f;  // Yukarý aþaðý oynama miktarý
    public float breathingSpeed = 2f;      // Nefes hýzý

    private Vector3 initialPosition;

    void Start()
    {
        initialPosition = transform.localPosition;
    }

    void Update()
    {
        // Fare inputlarýný al
        float mouseX = Input.GetAxis("Mouse X") * swayAmount;
        float mouseY = Input.GetAxis("Mouse Y") * swayAmount;

        // Sallanma pozisyonu
        Vector3 swayPos = new Vector3(-mouseX, -mouseY, 0);

        // Nefes efekti
        float breathingOffset = Mathf.Sin(Time.time * breathingSpeed) * breathingAmount;
        Vector3 breathPos = new Vector3(0, breathingOffset, 0);

        // Hedef pozisyon (baþlangýç + sallanma + nefes)
        Vector3 finalPos = initialPosition + swayPos + breathPos;

        // Yumuþak geçiþ
        transform.localPosition = Vector3.Lerp(transform.localPosition, finalPos, Time.deltaTime * smoothAmount);
    }
}
