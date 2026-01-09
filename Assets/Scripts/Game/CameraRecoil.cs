using UnityEngine;

public class CameraRecoil : MonoBehaviour
{
    [Header("Recoil Settings")]
    [Tooltip("How much will it kick up vertically?")]
    public float recoilUp = 2f;
    [Tooltip("How much will it randomly kick to the sides?")]
    public float recoilSide = 1f;

    [Header("Speed Settings")]
    [Tooltip("How 'snappy' the recoil is. Higher value = sharper kick.")]
    public float snappiness = 6f;
    [Tooltip("How fast the camera returns to its original position.")]
    public float returnSpeed = 2f;

    // Internal calculation variables
    private Vector3 currentRotation;
    private Vector3 targetRotation;

    void LateUpdate()
    {
        // 1. Slowly return target rotation to zero (original state)
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, returnSpeed * Time.deltaTime);

        // 2. Move current rotation towards target snappily
        currentRotation = Vector3.Slerp(currentRotation, targetRotation, snappiness * Time.fixedDeltaTime);

        // 3. Add this calculated instant rotation to the camera's current angle
        // Important: Your mouse look script shouldn't override this rotation. 
        // Usually, running this script after the mouse look script or attaching it directly to the camera works.
        transform.localRotation = Quaternion.Euler(currentRotation);
    }

    // CALL THIS FUNCTION FROM YOUR SHOOTING SCRIPT
    public void FireRecoil()
    {
        // Determine a random left/right value
        float randomSide = Random.Range(-recoilSide, recoilSide);

        // Add an instant "kick" to the target rotation
        // X axis controls looking up, Y axis controls left/right, Z axis controls tilt.
        // In FPS games, usually X (up) and a bit of Y (side) are sufficient.
        // Negative X value rotates the camera upward.
        targetRotation += new Vector3(-recoilUp, randomSide, 0f);
    }
}