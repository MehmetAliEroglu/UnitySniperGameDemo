using UnityEngine;
using UnityEngine.Rendering;

public class WeaponBob : MonoBehaviour
{
    [Header("Bobbing ayarlarý")]            //sinus dalgasý þeklinde bob olacak
    public float walkingBobbingSpeed = 14f;
    public float bobbingAmount = 0.05f;
    public FixedControllerPro playerController;

    private float defaultPosY  = 0;
    private float timer = 0;                // Zaman sayacý (Sinüs için)


    void Start()
    {
        defaultPosY = transform.localPosition.y;
    }

    // Update is called once per frame
    void Update()
    {
        // Oyuncu hareket ediyor mu? (Yatay veya Dikey hýz 0.1'den büyükse)
        // FixedControllerPro veya CharacterController'dan hýz verisi alabilirsin.
        // Þimdilik basitçe Input kontrolü yapalým:
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        if (Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f)// Eðer tuþlara basýlýyorsa hareket vardýr
        {
            timer = Time.deltaTime * walkingBobbingSpeed;

            // MATEMATÝK BÖLÜMÜ:
            // Sinüs fonksiyonuna 'timer'ý veriyoruz. 
            // Bize -1 ile 1 arasýnda dalgalý bir sayý veriyor.
            // Bunu 'amount' ile çarpýp küçültüyoruz (yoksa silah 1 metre uçar).

            float newY = defaultPosY + Mathf.Sin(timer) * bobbingAmount;

            // Yeni pozisyonu uygula (Sadece Y eksenini deðiþtiriyoruz, X ve Z sabit)
            transform.localPosition = new Vector3(transform.localPosition.x, newY, transform.localPosition.z);
        }
        else
        {
            timer = 0; //hareket yoksa sýfýrla

            float resetY = Mathf.Lerp(transform.localPosition.y, defaultPosY, Time.deltaTime * 10f);

            transform.position = new Vector3(transform.localPosition.x, resetY, transform.localPosition.z);
        }
    }
}
