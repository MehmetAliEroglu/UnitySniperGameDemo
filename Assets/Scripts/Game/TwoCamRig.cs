using UnityEngine;

public class TwoCamRig : MonoBehaviour
{
    [Header("Cameras")]
    public Camera worldCam;   // Base
    public Camera weaponCam;  // Overlay (Depth > world)

    [Header("FOV")]
    public float hipFOV = 60f;
    public float adsFOV = 35f;
    public float fovLerp = 12f;
    public float weaponFOV = 45f;

    [Header("Weapon Holder")]
    public Transform weaponHolder;
    public Transform adsPivot;
    public Transform holderIdlePose;
    public KeyCode adsKey = KeyCode.Mouse1;
    public float adsLerp = 16f;

    public bool IsAiming { get; private set; }

    void Start()
    {
        if (worldCam) worldCam.fieldOfView = hipFOV;
        if (weaponCam)
        {
            weaponCam.fieldOfView = weaponFOV;

            // BUILT-IN render pipeline için:
            weaponCam.clearFlags = CameraClearFlags.Depth;
            weaponCam.depth = (worldCam ? worldCam.depth + 1 : 1);
        }
    }

    void Update()
    {
        IsAiming = Input.GetKey(adsKey);

        // Sadece dünya FOV'u deðiþir
        if (worldCam)
        {
            float target = IsAiming ? adsFOV : hipFOV;
            worldCam.fieldOfView = Mathf.Lerp(worldCam.fieldOfView, target, Time.deltaTime * fovLerp);
        }

        // Silah holder’ý ADS noktasýna taþýr
        if (weaponHolder && adsPivot && holderIdlePose)
        {
            Transform t = IsAiming ? adsPivot : holderIdlePose;
            weaponHolder.position = Vector3.Lerp(weaponHolder.position, t.position, Time.deltaTime * adsLerp);
            weaponHolder.rotation = Quaternion.Slerp(weaponHolder.rotation, t.rotation, Time.deltaTime * adsLerp);
        }
    }
}
