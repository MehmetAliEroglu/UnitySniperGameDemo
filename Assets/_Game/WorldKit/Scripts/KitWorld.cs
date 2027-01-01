using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Kendi dünyanın ayarları: adı, görevi, iklimi, saati, havası. Sahnede bir tane olur.
/// Play'e basınca oyunun kendisi (oyuncu, silah, arayüz) bu dünyanın üstüne yüklenir.
/// </summary>
[DefaultExecutionOrder(-1000),DisallowMultipleComponent,AddComponentMenu("Dünya Kurucu/Dünya")]
public sealed class KitWorld : MonoBehaviour
{
    public enum Climate { Orman, Bozkir, Kar, Col, Kanyon }
    public static KitWorld Current{get;private set;}
    /// The editor puts its own way of loading a scene that is not in the build list here.
    public static System.Func<string,bool> Loader;

    [Header("Görev")]
    public string ad="Yeni Dünya";
    [TextArea(2,5)] public string aciklama="Bölgeyi gözetle, düşmanı etkisiz hale getir.";
    [Tooltip("Zorunlu: bütün askerler")] public bool hepsiniTemizle=true;
    [Tooltip("Zorunlu: komutan rolündeki askerler")] public bool komutaniVur=true;
    [Tooltip("Zorunlu: işler bitince kaçış noktasına git (sahnede kaçış işareti varsa)")] public bool kacis=true;
    [Tooltip("Bonus yıldız: alarm çalmasın")] public bool sessizlikBonusu=true;
    [Tooltip("Bonus yıldız: kafadan vuruş sayısı (0: yok)")] public int kafadanVurus;
    [Tooltip("Bonus yıldız: süre (saniye, 0: yok)")] public float sure;
    [Range(40,300),Tooltip("Askerlerin görüş mesafesi (m)")] public float gorusMesafesi=110;

    [Header("İklim ve hava")]
    public Climate iklim;
    [Range(0,24)] public float saat=10;
    [Tooltip("Bir oyun saatinin kaç saniye süreceği (0: saat ilerlemez)")] public float saatSuresi;
    [Range(0,1)] public float bulut=.35f;
    [Range(0,1)] public float sis=.15f;
    [Range(0,1),Tooltip("Yerdeki kar")] public float karOrtusu;
    [Range(0,1)] public float karYagisi;
    [Range(0,1)] public float yagmur;
    [Range(0,1),Tooltip("Uçuşan toz")] public float toz;
    [Range(0,12),Tooltip("Rüzgâr (m/s)")] public float ruzgar=2;
    [Range(0,360),Tooltip("Rüzgârın estiği yön")] public float ruzgarYonu=90;
    [Range(0,1),Tooltip("Hamleler")] public float hamle=.3f;
    public Light gunes;

    public bool Night=>saat<6.2f||saat>18.9f;
    static readonly int[] Outfits={0,5,2,1,7};
    public int Outfit=>Night?4:Outfits[(int)iklim];
    public WorldTheme Theme=>Night?WorldTheme.NightBase:iklim switch{Climate.Kar=>WorldTheme.Snow,Climate.Col=>WorldTheme.Desert,Climate.Orman=>WorldTheme.Training,_=>WorldTheme.Canyon};
    /// Name of the object that holds the soldiers; the uniforms are chosen from it (KuzgunVisual.Climate).
    public string RootName=>"World_"+(Night?"NightBase":iklim switch{Climate.Kar=>"Snow",Climate.Col=>"Desert",Climate.Kanyon=>"Canyon",Climate.Bozkir=>"SilentValley",_=>"Training"});
    public LevelInfo Info(bool vip,bool exit,int soldiers)=>new LevelInfo
    {
        id="own_"+gameObject.scene.name,title=string.IsNullOrWhiteSpace(ad)?"Kendi dünyam":ad,worldName="Kendi dünyam",tagline="",briefing=aciklama,theme=Theme,
        windSpeed=ruzgar,windGust=hamle,windDirection=ruzgarYonu,
        eliminateAll=hepsiniTemizle&&soldiers>0,vipTargets=komutaniVur&&vip?1:0,extraction=kacis&&exit,
        bonusNoAlarm=sessizlikBonusu&&soldiers>0,bonusHeadshots=Mathf.Min(kafadanVurus,soldiers),bonusTimeLimit=Mathf.Max(0,sure)
    };
    void Awake()
    {
        if(Current&&Current!=this){Debug.LogWarning("Sahnede birden fazla KitWorld var, yalnızca ilki kullanılıyor.",this);enabled=false;return;}
        Current=this;
        KitSolver.Solve();
        int men=0;bool vip=false,exit=false;
        foreach(var s in FindObjectsByType<KitSoldier>(FindObjectsSortMode.None)){men++;vip|=s.rol==KitSoldier.Role.Komutan;}
        foreach(var m in FindObjectsByType<KitMark>(FindObjectsSortMode.None))exit|=m.tur==KitMark.Kind.Kacis;
        LevelSession.EnterOwnWorld(Info(vip,exit,men),gameObject.scene.path);
        if(SceneManager.GetSceneByName(LevelSession.GameSceneName).isLoaded)
        {
            Debug.LogError("GameScene ile dünya sahnesi aynı anda açık. Hierarchy'den GameScene'i kaldırıp yeniden Play'e bas; oyun onu kendisi yükler.");return;
        }
        // LevelDirector continues as soon as the game scene has arrived.
        SceneManager.LoadScene(LevelSession.GameSceneName,LoadSceneMode.Additive);
    }
    void OnValidate()=>KitSolver.Touch();
    void OnDestroy(){if(Current==this)Current=null;}
}
