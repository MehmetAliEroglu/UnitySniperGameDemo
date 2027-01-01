using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using UnityEngine.EventSystems;


public class FullMapController : MonoBehaviour /*, IPointerClickHandler*/
{

    /*  --ÇALIÞIYOR NAV MESHE BAKILCAK--
    [Header("References")]
    public GameObject fullMapPanel;
    public Camera fullMapCamera;
    public NavMeshAgent playerAgent;

    // FPS Controller'a eriþmemiz lazým ki mouse'u açalým
    public FixedControllerPro fpsController;

    [Header("Camera World Bounds")]
    public Vector2 worldMin = new Vector2(-100, -100);
    public Vector2 worldMax = new Vector2(100, 100);

    private bool mapOpen = false;
    private GraphicRaycaster graphicRaycaster;

    void Start()
    {
        // Baþlangýçta kapalý olsun
        mapOpen = false;
        fullMapPanel.SetActive(false);

        // --- GEREKLÝ BÝLEÞEN KONTROLLERÝ ---
        // (Senin yazdýðýn kýsým doðru, aynen kalsýn)
        Canvas canvas = fullMapPanel.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            graphicRaycaster = canvas.GetComponent<GraphicRaycaster>();
            if (graphicRaycaster == null) graphicRaycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        Image panelImage = fullMapPanel.GetComponent<Image>();
        if (panelImage == null)
        {
            panelImage = fullMapPanel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMap();
        }
    }

    void ToggleMap()
    {
        mapOpen = !mapOpen;
        fullMapPanel.SetActive(mapOpen);
        Debug.Log($"Harita Durumu: {mapOpen}");

        // --- KRÝTÝK EKLENTÝ: MOUSE KÝLÝDÝNÝ AÇ/KAPA ---
        if (fpsController != null)
        {
            if (mapOpen)
            {
                // Harita açýlýnca:
                // 1. Karakter hareketini durdur
                // 2. Mouse'u serbest býrak
                // 3. Silah ateþ etmesin (Ýsteðe baðlý)
                fpsController.playerCanMove = false;
                fpsController.cameraCanMove = false;
                fpsController.lockCursor = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                // Harita kapanýnca her þeyi eski haline getir
                fpsController.playerCanMove = true;
                fpsController.cameraCanMove = true;
                fpsController.lockCursor = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    */


    
    [Header("References")]
    public GameObject fullMapPanel;
    public Camera fullMapCamera;
    public Transform playerTransform;
    public FixedControllerPro playerController;

    [Header("Camera World Bounds")]
    public Vector2 worldMin = new Vector2(-100, -100);
    public Vector2 worldMax = new Vector2(100, 100);

    private bool mapOpen = false;
    private GraphicRaycaster graphicRaycaster;

    void Start()
    {
        fullMapPanel.SetActive(mapOpen);

        // GraphicRaycaster varsa bul, yoksa ekle
        graphicRaycaster = fullMapPanel.GetComponentInParent<Canvas>().GetComponent<GraphicRaycaster>();
        if (graphicRaycaster == null)
        {
            graphicRaycaster = fullMapPanel.GetComponentInParent<Canvas>().gameObject.AddComponent<GraphicRaycaster>();
            Debug.Log("GraphicRaycaster eklendi!");
        }

        // Panel'de Image component varsa kontrol et
        Image panelImage = fullMapPanel.GetComponent<Image>();
        if (panelImage == null)
        {
            panelImage = fullMapPanel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0); // Þeffaf siyah
            Debug.Log("Image component eklendi!");
        }

        // EventTrigger ekle (alternatif yöntem)
        EventTrigger eventTrigger = fullMapPanel.GetComponent<EventTrigger>();
        if (eventTrigger == null)
        {
            eventTrigger = fullMapPanel.AddComponent<EventTrigger>();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            if (OperationSession.Active && ((!mapOpen && GameTime.Paused) || (MissionManager.Instance && !MissionManager.Instance.IsPlaying))) return;
            Debug.Log("M pressed");
            mapOpen = !mapOpen;
            fullMapPanel.SetActive(mapOpen);
            Debug.Log($"Harita durumu: {mapOpen}");
            if (mapOpen)//Harita açýlýnca palyer hareketi kamera hareketi vb. durur
            {
                GameTime.SetPaused(true); // Zamaný dondur (Düþmanlar hareket edemez)

                playerController.playerCanMove = false;
                playerController.cameraCanMove = false;
                playerController.lockCursor = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                GameTime.SetPaused(false); // Zamaný dondur (Düþmanlar hareket edemez)

                playerController.playerCanMove = true;
                playerController.cameraCanMove = true;
                playerController.lockCursor = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    
    public void OnPointerClick(PointerEventData eventData)
    {
        if (OperationSession.Active) return;
        if (!mapOpen)
        {
            Debug.Log("Harita kapalý, click iþlenmedi");
            return;
        }

        Debug.Log("Harita click algýlandý!");

        Vector2 localCursor;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            fullMapPanel.GetComponent<RectTransform>(),
            eventData.position,
            eventData.pressEventCamera,
            out localCursor
        );

        RectTransform rect = fullMapPanel.GetComponent<RectTransform>();
        float normX = Mathf.InverseLerp(rect.rect.xMin, rect.rect.xMax, localCursor.x);
        float normY = Mathf.InverseLerp(rect.rect.yMin, rect.rect.yMax, localCursor.y);

        float worldX = Mathf.Lerp(worldMin.x, worldMax.x, normX);
        float worldZ = Mathf.Lerp(worldMin.y, worldMax.y, normY);

        Vector3 targetPos = new Vector3(worldX, playerTransform.transform.position.y, worldZ);

        playerTransform.position = targetPos;
        Debug.Log($"[FullMap] Player yönlendirildi: {targetPos}");
    }
    
}