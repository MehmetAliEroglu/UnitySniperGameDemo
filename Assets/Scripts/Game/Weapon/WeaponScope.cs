using UnityEngine;

public class WeaponScope : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform weaponHolder;   // Silah modeli
    [SerializeField] Transform hipPoint;       // Normal duruþ boþ objesi
    [SerializeField] Transform aimPoint;       // Scope boþ objesi
    [SerializeField] Camera playerCamera;

    [Header("ADS Settings")]
    [SerializeField] float adsSpeed = 8f;
    [SerializeField] float zoomFOV = 30f;
    float normalFOV;

    bool isAiming;

    void Start()
    {
        if (playerCamera)
            normalFOV = playerCamera.fieldOfView;
    }

    void Update()
    {
        isAiming = Input.GetMouseButton(1); // sað týk

        // Pozisyon geçiþi
        Transform targetPoint = isAiming ? aimPoint : hipPoint;
        weaponHolder.localPosition = Vector3.Lerp(
            weaponHolder.localPosition,
            targetPoint.localPosition,
            Time.deltaTime * adsSpeed
        );

        // Rotasyon geçiþi (istersen ekle, daha gerçekçi olur)
        weaponHolder.localRotation = Quaternion.Lerp(
            weaponHolder.localRotation,
            targetPoint.localRotation,
            Time.deltaTime * adsSpeed
        );

        // Kamera zoom
        float targetFOV = isAiming ? zoomFOV : normalFOV;
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            Time.deltaTime * adsSpeed
        );
    }
}
