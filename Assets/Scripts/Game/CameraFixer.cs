using UnityEngine;

public class CameraFixer : MonoBehaviour
{
    void Start()
    {
        FixSkybox();
    }

    void FixSkybox()
    {
        // Camera ayarlarýný düzelt
        Camera.main.clearFlags = CameraClearFlags.Skybox;

        // Lighting ayarlarýný refresh et
        RenderSettings.skybox = Resources.Load<Material>("SkyboxDeneme");
        DynamicGI.UpdateEnvironment();

        Debug.Log("Skybox settings applied");
    }

    void OnValidate()
    {
        // Editor modunda deðiþiklikleri anýnda uygula
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            FixSkybox();
        }
#endif
    }
}