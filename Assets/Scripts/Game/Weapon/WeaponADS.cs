using UnityEngine;

public class WeaponADS : MonoBehaviour
{
    [Header("References")]
    public Transform weapon;       // Silah modeli
    public Camera playerCamera;    // Oyuncu kamerasý

    [Header("ADS Settings")]
    public Vector3 hipFirePos = new Vector3(0.5f, -0.5f, 1f); // normal poz
    public Vector3 adsPos = new Vector3(0f, -0.2f, 0.5f);     // scope poz
    public float adsSpeed = 10f;

    [Header("FOV Settings")]
    public float normalFOV = 60f;
    public float adsFOV = 20f;
    public float fovSpeed = 10f;

    void Update()
    {
        bool aiming = Input.GetMouseButton(1);

        // Silah pozisyonunu yumuþak geçiþle deðiþtir
        Vector3 targetPos = aiming ? adsPos : hipFirePos;
        weapon.localPosition = Vector3.Lerp(weapon.localPosition, targetPos, Time.deltaTime * adsSpeed);

        // Kamera FOV geçiþi
        float targetFOV = aiming ? adsFOV : normalFOV;
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * fovSpeed);
    }
}
