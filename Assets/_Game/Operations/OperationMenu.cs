using System;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Operations;
using static FieldUI;

public sealed class OperationMenu : MonoBehaviour
{
    readonly string[] captions={"Harita boyutu","Biyom","Engebelilik","Dağ yoğunluğu","Orman","Yapı sıklığı","Yol ağı","Su","Hava","Günün saati","Zorluk","Düşman","Görev","Yan görev","Hardcore"};
    readonly string[] tips={"Kenar uzunluğu","İklim ve yapılar","Yükseklik genliği","Sırtların gücü","Bitki sıklığı","Parsel ve kasaba","Ek patikalar","Nehir genişliği","Yerel atmosfer","Güneş açısı","Görüş ve zırh","Muhafız sayısı","Ana görev türü","İsteğe bağlı","Can yenilenmez"};
    readonly string[] weather={"Yerel","Açık","Sis","Kar","Toz","Köz"}, hours={"Şafak","Öğle","Akşam","Gece"}, challenge={"Kolay","Normal","Zor","Uzman"};
    Config cfg=new Config();
    readonly TextMeshProUGUI[] fields=new TextMeshProUGUI[15];
    TextMeshProUGUI status,entry;
    TMP_InputField input;
    RectTransform bar,frame;
    Button launch,generate;
    Land world;
    Task<Land> pending;
    volatile int percent;
    string requested;
    OperationBook book;
    GameObject stage;
    Camera lens;
    RenderTexture rt;
    float yaw=22,zoom=1;
    int recent=-1;
    bool favorites;
    public static void Open()
    {
        if(FindAnyObjectByType<OperationMenu>())return;
        new GameObject("PROCEDURAL OPERATIONS",typeof(RectTransform)).AddComponent<OperationMenu>().Build();
    }

    void Build()
    {
        var root=Root(gameObject);
        book=OperationBook.Read();
        LivingRegion.Prefetch();
        Label(root,"OPERATIONS    /    LIVING WORLD     V2",62,35,920,54,34,Gold,true);
        Btn(root,DriveSession.FuelLabel,907,38,261,54,()=>{
            int next=(DriveSession.FuelSetting+25)%125;
            PlayerPrefs.SetInt("Drive.StartPercent",next);PlayerPrefs.Save();
            foreach(var t in root.GetComponentsInChildren<TextMeshProUGUI>())
                if(t.text.StartsWith("YAKIT"))t.text=DriveSession.FuelLabel;
        });
        Btn(root,"GERİ",1650,38,190,54,Close);
        Btn(root,"ÇEVRE   /   "+LivingRegion.Profile,1185,38,420,54,()=>{
            LivingRegion.Advance();
            foreach(var t in root.GetComponentsInChildren<TextMeshProUGUI>())
                if(t.text.StartsWith("ÇEVRE"))t.text="ÇEVRE   /   "+LivingRegion.Profile;
        });
        var box=Box(root,60,118,820,864,Panel);
        Label(box,"SEED     /     SAYI, METİN VEYA PAYLAŞIM KODU",26,12,780,40,17,Muted);
        var bg=Box(box,26,59,554,54,Ink);bg.GetComponent<Image>().raycastTarget=true;
        var text=Label(bg,"",12,0,530,54,19,Color.white);
        text.textWrappingMode=TextWrappingModes.NoWrap;text.richText=false;
        input=bg.gameObject.AddComponent<TMP_InputField>();input.textViewport=bg;input.textComponent=text;
        input.targetGraphic=bg.GetComponent<Image>();input.characterLimit=90;input.text=cfg.seed.ToString();
        input.onEndEdit.AddListener(Parse);
        Btn(box,"YAPIŞTIR",589,59,108,54,()=>Parse(GUIUtility.systemCopyBuffer),16);
        Btn(box,"KOPYALA",705,59,90,54,()=>GUIUtility.systemCopyBuffer=cfg.seed.ToString(),15);
        for(int i=0;i<15;i++)
        {
            int k=i;float x=26+390*(i/8), y=136+i%8*78;
            Label(box,captions[i],x,y,157,32,19,Color.white,true);
            Label(box,tips[i],x,y+30,163,22,15,Muted);
            Btn(box,"-",x+164,y,34,49,()=>Change(k,-1));
            fields[i]=Label(box,"",x+201,y,133,49,17,Gold,true,TextAlignmentOptions.Center);
            Btn(box,"+",x+337,y,34,49,()=>Change(k,1));
        }
        Btn(box,"RANDOMIZE ALL",416,682,370,49,Randomize);
        generate=Btn(box,"GENERATE PREVIEW",26,762,370,64,Generate);
        Btn(box,"YENİ SEED",416,762,370,64,()=>Parse(NewSeed().ToString()));
        var right=Box(root,904,118,950,864,Panel);
        frame=Box(right,20,20,910,498,Ink);
        rt=new RenderTexture(1200,660,24);
        var view=UIKit.Rect("Map",frame).gameObject.AddComponent<RawImage>();
        UIKit.Stretch(view.rectTransform);view.texture=rt;
        lens=new GameObject("Operations preview").AddComponent<Camera>();
        lens.enabled=false;lens.aspect=1200f/660f;lens.targetTexture=rt;lens.orthographic=true;lens.farClipPlane=420;
        lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Ink;
        bar=Box(right,20,518,1,5,Gold);
        status=Label(right,"",24,532,907,64,20,Color.white);
        Btn(right,"KODU KOPYALA",20,610,216,52,()=>{GUIUtility.systemCopyBuffer=cfg.Code;status.text=cfg.Code;});
        Btn(right,"FAVORİ  +/-",246,610,202,52,Favorite);
        Btn(right,"SONRAKİ FAVORİ",458,610,226,52,()=>Browse(true));
        Btn(right,"SON OYNANAN",694,610,236,52,()=>Browse(false));
        entry=Label(right,"",22,674,900,62,18,Muted);
        launch=Btn(right,"OPERASYONA BAŞLA",20,762,910,64,()=>{if(world!=null && world.cfg.Code==cfg.Code)LevelSession.PlayOperation(world);});
        Refresh();Generate();
    }
    string Value(int i)
    {
        int v=cfg.v[i];
        switch(i)
        {
            case 0:return cfg.Size+" m";
            case 1:return OperationSession.Biomes[v];
            case 8:return cfg.version==1?weather[v]:LivingClimate.Names[v];
            case 9:return hours[v];
            case 10:return challenge[v];
            case 12:return OperationSession.Jobs[v];
            case 14:return cfg.Hardcore?"Açık":"Kapalı";
            default:return v.ToString();
        }
    }
    void Change(int i,int d)
    {
        int k=cfg.v[i]+d;
        if(i==8 && cfg.version==1){cfg.v[i]=(k+6)%6;Refresh();return;}
        cfg.v[i]=k<Config.Min[i]?Config.Max[i]:k>Config.Max[i]?Config.Min[i]:k;
        Refresh();
    }
    static ulong NewSeed()=>BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0);
    void Randomize()
    {
        cfg.version=Config.Version;cfg.seed=NewSeed(); var r=new Stream64(cfg.seed,StreamId.BiomeSeed);
        for(int i=0;i<15;i++)cfg.v[i]=Config.Min[i]+r.Pick(Config.Max[i]-Config.Min[i]+1);
        Refresh();
    }
    void Parse(string s)
    {
        s=s.Trim();
        if(s.StartsWith("OP-",StringComparison.OrdinalIgnoreCase))
        {
            if(!Config.TryCode(s,out var decoded)){status.text="Kod veya sürüm geçersiz.";launch.interactable=false;return;}
            cfg=decoded;
        }
        else {cfg.version=Config.Version;cfg.seed=Config.ParseSeed(s);}
        Refresh();
    }
    void Refresh()
    {
        input.SetTextWithoutNotify(cfg.seed.ToString());
        for(int i=0;i<15;i++)fields[i].text=Value(i);
        launch.interactable=world!=null && world.cfg.Code==cfg.Code && pending==null;
        if(!launch.interactable)status.text="Ayarlar değişti. Önizlemeyi üret.";
        var row=book.records.Find(r=>r.code==cfg.Code);
        entry.text="V"+cfg.version+"   /   "+(book.damaged?"Kayıt bozuk. Ödül yazılmayacak.":row==null?"Yeni operasyon":$"{(row.favorite?"FAVORİ   /   ":"")}{row.plays} deneme    ·    {row.grade}  {row.best} puan    ·    en iyi süre {row.fastest:0.0} sn");
    }
    void Favorite()
    {
        if(book.records.Count>=256 && !book.records.Exists(row=>row.code==cfg.Code))book.records.RemoveAt(book.records.FindLastIndex(row=>!row.favorite));
        var r=book.Get(cfg.Code);
        if(!r.favorite && book.records.Count(x=>x.favorite)>=48){status.text="Favori sınırı 48.";return;}
        r.favorite=!r.favorite;book.Save();Refresh();
    }
    void Browse(bool fav)
    {
        var rows=book.records.Where(r=>fav?r.favorite:r.plays>0).ToList();
        if(rows.Count==0){entry.text="Henüz kayıt yok.";return;}
        if(favorites!=fav)recent=-1;
        favorites=fav;recent=(recent+1)%rows.Count;
        Parse(rows[recent].code);Generate();
    }
    void Generate()
    {
        if(pending!=null)return;
        var frozen=cfg.Copy();requested=frozen.Code;percent=0;
        generate.interactable=launch.interactable=false;
        status.text="Arazi ve erişim hesaplanıyor...";
        pending=Task.Run(()=>Land.Build(frozen,x=>percent=x));
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape) && !input.isFocused){Close();return;}
        if(pending!=null)
        {
            bar.sizeDelta=new Vector2(910*percent/100f,5);
            if(pending.IsCompleted)
            {
                var task=pending;pending=null;generate.interactable=true;
                if(task.IsFaulted)
                {
                    Debug.LogWarning(task.Exception.GetBaseException().Message);
                    cfg=new Config();Refresh();status.text="Üretim başarısız. Güvenli 1 km ayarları yüklendi. Yeniden üret.";return;
                }
                if(cfg.Code!=requested)return;
                world=task.Result;
                if(stage)Destroy(stage);
                stage=new GameObject("Layout preview");
                OperationTerrain.Create(stage.transform,world,true,null);
                stage.transform.position=Vector3.up*8000;
                stage.transform.localScale=Vector3.one*(100f/cfg.Size);
                lens.enabled=true; Refresh();
                status.text=$"{OperationSession.Jobs[(int)world.job]}    /    {world.towns.Count} bölge    /    {world.guards.Count} muhafız    /    {world.warning}\nSürükle · tekerlek     Mavi giriş    Altın hedef    Yeşil tahliye";
            }
        }
        if(!stage)return;
        if(Over(frame))
        {
            if(Input.GetMouseButton(0))yaw+=Input.GetAxisRaw("Mouse X")*4;
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.1f,.35f,1.6f);
        }
        lens.orthographicSize=55*zoom;
        var q=Quaternion.Euler(49,yaw,0);
        lens.transform.SetPositionAndRotation(stage.transform.position-q*Vector3.forward*165,q);
    }
    void Close()=>Destroy(gameObject);
    void OnDestroy()
    {
        if(stage)Destroy(stage);
        if(lens){lens.targetTexture=null;Destroy(lens.gameObject);}
        if(rt){rt.Release();Destroy(rt);}
    }
}
