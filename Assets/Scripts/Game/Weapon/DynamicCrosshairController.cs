using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))] // Otomatik ekler
public class CrosshairController : MonoBehaviour
{
    [Header("References")]
    public RectTransform crosshairRect;
    public Rigidbody playerRb;
    private CanvasGroup crosshairAlpha; // Görünürlük için

    [Header("Settings")]
    public float restingSize = 50f;
    public float maxSize = 150f;
    public float speedMultiplier = 5f;  // Hýzýn etkisi
    public float jumpMultiplier = 20f;  // Zýplamanýn etkisi (Ekstra ceza)
    public float smoothSpeed = 10f;

    [Header("Shooting Expansion")]
    public float shootExpansion = 30f;
    public float returnSpeed = 5f;

    private float currentSize;
    private float targetSize;
    private float shootingAddon;

    void Start()
    {
        currentSize = restingSize;
        if (crosshairRect == null) crosshairRect = GetComponent<RectTransform>();
        crosshairAlpha = GetComponent<CanvasGroup>(); // Canvas Group'u al
    }

    void Update()
    {
        if (playerRb == null) return;

        // --- 1. HIZ VE ZIPLAMA HESABI (YENÝLENDÝ) ---

        // Sadece yatay hýz (Koþma/Yürüme)
        Vector3 horizontalVelocity = new Vector3(playerRb.linearVelocity.x, 0, playerRb.linearVelocity.z);
        float moveSpeed = horizontalVelocity.magnitude;

        // Dikey hýz (Zýplama/Düþme) - Mutlak deðerini alýyoruz
        float verticalSpeed = Mathf.Abs(playerRb.linearVelocity.y);

        // Hedef Boyut Formülü:
        // Baz Boyut + (Koþma Hýzý * Çarpan) + (Zýplama Hýzý * Zýplama Çarpaný)
        // Zýplarken verticalSpeed arttýðý için crosshair kocaman olur.
        targetSize = restingSize + (moveSpeed * speedMultiplier) + (verticalSpeed * jumpMultiplier);

        // --- HESAPLAMA BÝTÝÞ ---

        targetSize = Mathf.Clamp(targetSize, restingSize, maxSize);
        shootingAddon = Mathf.Lerp(shootingAddon, 0f, returnSpeed * Time.deltaTime);

        float finalSize = Mathf.Lerp(currentSize, targetSize + shootingAddon, smoothSpeed * Time.deltaTime);
        currentSize = finalSize;

        crosshairRect.sizeDelta = new Vector2(currentSize, currentSize);
    }

    // ATEÞ ETME EFEKTÝ
    public void FireExpand()
    {
        shootingAddon += shootExpansion;
        shootingAddon = Mathf.Clamp(shootingAddon, 0f, maxSize);
    }

    // --- YENÝ EKLENEN: GÝZLEME FONKSÝYONU ---
    public void SetVisibility(bool isVisible)
    {
        if (crosshairAlpha != null)
        {
            // Görünürse Alpha 1, deðilse 0 olsun
            crosshairAlpha.alpha = isVisible ? 1f : 0f;
        }
    }
}