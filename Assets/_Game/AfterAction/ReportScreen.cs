using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Debrief;
using static FieldUI;

public sealed class ReportScreen : MonoBehaviour
{
    public static bool Visible=>active;
    static ReportScreen active;
    MissionManager mission;
    MissionRecord log;
    Report r;
    RectTransform root,page,frame,timeline,progress;
    TextMeshProUGUI details,stamp,toggle,speedLabel,angle;
    Flight shot;
    ReplayStage stage;
    TacticalPlot plot;
    Archive archive;
    int tab,index,hitIndex;
    bool cinema,scrub;
    float elapsed,hold;
    CanvasGroup fade;
    readonly List<(TextMeshProUGUI text,RectTransform fill,float value,float max,string suffix)> counters=new();
    readonly List<RectTransform> reveal=new();
    readonly List<Image> tabs=new();
    static readonly string[] Names={"OVERVIEW","STATISTICS","TACTICAL MAP","SHOT REPLAY","REWARDS"};

    public static void Open(MissionManager m)
    {
        var panel=Create();panel.mission=m;panel.log=m.Record;panel.r=m.Record.data;
        panel.shot=m.Record.reel.Best;
        if(panel.shot==null && m.Record.reel.shots.Count>0)panel.shot=m.Record.reel.shots[0];
        panel.cinema=m.Record.reel.Best!=null;
        panel.Build();
    }
    public static void History()
    {
        if(active)return;
        var panel=Create();
        panel.archive=Journal.Load(Journal.PathName);
        panel.Build();
    }
    static ReportScreen Create()
    {
        var go=new GameObject("After action report",typeof(RectTransform));
        active=go.AddComponent<ReportScreen>();return active;
    }

    void Build()
    {
        root=Root(gameObject);
        Label(root,"AFTER ACTION    /    "+(mission?"MISSION REPORT":"ARCHIVE"),62,25,1100,55,32,Gold,true);
        Box(root,62,90,1796,2,Border);
        if(!mission)
        {
            Btn(root,"GERİ",1620,25,230,55,Close);
            HistoryPage(0);
            return;
        }
        Label(root,r.title+"     /     "+(r.survival?"DALGA "+r.waves:r.success?"BAŞARILI":"BAŞARISIZ"),
            800,25,1040,54,24,r.success||r.survival?Mint:Red,true,TextAlignmentOptions.MidlineRight);
        for(int i=0;i<Names.Length;i++)
        {
            int k=i;
            var b=Btn(root,Names[i],62+i*362,112,348,56,()=>{cinema=false;Show(k);},19);
            tabs.Add(b.GetComponent<Image>());
        }
        Box(root,62,957,1796,2,Border);
        Label(root,log.Saved?$"{r.date}     /     {r.id.Substring(0,8).ToUpperInvariant()}    ·    {r.weapon}":"Geçmiş kaydedilemedi",62,975,880,58,19,Muted);
        Btn(root,"KLASİK",847,978,168,58,Close,16);
        Btn(root,"ANA MENÜ",1032,978,252,58,()=>{Close();mission.LoadMainMenu();});
        Btn(root,"TEKRAR OYNA",1302,978,252,58,()=>{Close();mission.RestartLevel();});
        if(mission.HasNextLevel)Btn(root,"SONRAKİ GÖREV",1572,978,280,58,()=>{Close();mission.LoadNextLevel();});
        Show(cinema?3:0);
    }
    void ClearPage()
    {
        if(page){page.gameObject.SetActive(false);Destroy(page.gameObject);}
        if(stage){stage.gameObject.SetActive(false);Destroy(stage.gameObject);stage=null;}
        counters.Clear();reveal.Clear();elapsed=0;hold=0;scrub=false;
        page=Fit(UIKit.Rect("Content",root),62,194,1796,740);
        fade=page.gameObject.AddComponent<CanvasGroup>();fade.alpha=0;
    }
    void HistoryPage(int at)
    {
        ClearPage();
        Label(page,$"KİŞİSEL REKORLAR     /     {archive.bestScore} PUAN      ·      {archive.bestDistance:0} m      ·      %{archive.bestAccuracy*100:0.0} İSABET      ·      {archive.bestWave} DALGA",
            0,-86,1770,56,22,Mint,true);
        if(archive.recent.Count==0){Label(page,"Henüz kayıtlı görev yok.",0,140,1600,80,34,Muted);return;}
        index=(at+archive.recent.Count)%archive.recent.Count;r=archive.recent[index];
        Btn(page,"<",0,0,80,64,()=>HistoryPage(index-1));
        Btn(page,">",1716,0,80,64,()=>HistoryPage(index+1));
        Label(page,$"{index+1:00}  /  {archive.recent.Count:00}      {r.date}    ·    {r.title}    ·    {r.Grade}   {r.Points} / 1000    ·    {(r.success?"BAŞARILI":r.reason)}",100,0,1580,64,24,Gold,true,TextAlignmentOptions.Center);
        Stats(88);
        var sb=new StringBuilder();
        for(int i=0;i<Awards.All.Length;i++)if((r.medals&(1<<i))!=0)sb.Append(Awards.All[i].name+"    ");
        Label(page,sb.ToString(),0,752,1790,80,19,Gold);
    }

    void Show(int id)
    {
        ClearPage();tab=id;
        for(int i=0;i<tabs.Count;i++)tabs[i].color=i==id?new Color(.25f,.34f,.27f):Panel;
        switch(tab)
        {
            case 0: Overview();break;
            case 1: Stats(0);break;
            case 2: Map();break;
            case 3: Replay();break;
            case 4: Rewards();break;
        }
    }
    void Counter(Transform parent,string name,float value,float max,string unit,float x,float y,float width)
    {
        Label(parent,name,x,y,width*.69f,44,19,Muted);
        var number=Label(parent,"",x+width*.64f,y,width*.36f,44,22,Color.white,true,TextAlignmentOptions.MidlineRight);
        Box(parent,x,y+49,width,4,Border);
        var line=Box(parent,x,y+49,width,4,Gold);
        counters.Add((number,line,value,Mathf.Max(1,max),unit));
    }
    static string Clock(float t)=>$"{(int)t/60:00}:{(int)t%60:00}";
    void Overview()
    {
        var a=Box(page,0,0,520,740,Panel);
        Label(a,r.survival?"SON MEVZİ":r.success?"GÖREV TAMAMLANDI":"GÖREV BAŞARISIZ",32,23,460,55,26,Muted,true);
        Label(a,r.Grade,28,82,460,247,205,Gold,true,TextAlignmentOptions.Center);
        Counter(a,"DERECE",r.Points,1000," / 1000",38,350,442);
        Label(a,$"YILDIZ   {r.stars} / 3    ·    PUAN   {r.score:N0}\n{r.reason}",38,435,445,90,23,Color.white,true);
        Label(a,$"+{r.credits:N0} KREDİ     +{r.xp:N0} XP",38,541,445,54,26,Mint,true);
        Label(a,r.rank>0?Career.RankName(r.rank)+"    /    "+r.xpAfter+" XP":"",38,605,440,50,20,Muted);
        if(mission.IsNewBest)Label(a,"YENİ YILDIZ REKORU",38,670,440,40,17,Gold,true);
        var b=Box(page,540,0,612,740,Panel);
        Label(b,"DEĞERLENDİRME",30,26,540,50,24,Gold,true);
        Counter(b,"Görev hedefleri",r.objectives,350," / 350",30,108,550);
        Counter(b,"İsabet",r.accuracyPoints,200," / 200",30,201,550);
        Counter(b,r.openCombat?"Savunma":"Gizlilik",r.stealth,200," / 200",30,294,550);
        Counter(b,"Süre",r.timing,100," / 100",30,387,550);
        Counter(b,"Hasar kontrolü",r.health,100," / 100",30,480,550);
        Counter(b,"Ek başarılar",r.extra,50," / 50",30,573,550);
        Label(b,r.survival?$"{r.waves} dalga":$"{Clock(r.seconds)}     /     Referans {Clock(r.par)}",30,653,550,50,20,Muted);
        var c=Box(page,1172,0,624,740,Panel);
        Label(c,"GÖREV GÜNLÜĞÜ",30,26,559,50,24,Gold,true);
        var sb=new StringBuilder();
        foreach(var o in mission.Objectives)
            sb.Append(o.State==Objective.Status.Completed?"<color=#9FDEAE>+ ":"<color=#EA9F87>- ").Append(o.Description).Append("</color>\n\n");
        Label(c,sb.ToString(),30,97,564,347,21,Color.white,false,TextAlignmentOptions.TopLeft);
        var best=log.reel.Best;
        Label(c,best==null?"Başarılı atış kaydı yok":$"BEST SHOT     /    #{best.number:000}\n{best.weapon}    ·    {best.farthest:0.0} m    ·    {best.hits} isabet",30,465,550,110,24,Gold,true);
        if(best!=null)Btn(c,"TEKRAR İZLE",30,603,550,64,()=>{shot=best;Show(3);});
        Label(c,$"Kayıtlı tekrarlar    {log.reel.shots.Count} / {r.shots}",30,680,550,37,16,Muted);
    }

    void Stats(int top)
    {
        string[] labels={"Görev süresi","Atış","Başarılı atış","Kaçan atış","İsabet oranı","Hedef isabeti","Kafa isabeti","Kafa oranı","En uzun isabet","Ortalama mesafe","Verilen hasar","Yürünen mesafe","Tespit","Alarm","Alınan hasar","Tamamlanan hedef","Kredi","Kazanılan XP","Silah ustalığı","Etkisiz hedef","Çoklu atış"};
        float[] vals={r.seconds,r.shots,r.successful,r.Misses,100*r.Accuracy,r.hits,r.heads,100*r.HeadRatio,r.longest,r.Average,r.damage,r.walked,r.detections,r.alarms,r.taken,r.done,r.credits,r.xp,r.masteryPoints,r.kills,r.multi};
        float[] max={r.par,r.shots,r.shots,r.shots,100,Mathf.Max(r.hits,r.shots),r.hits,100,1000,r.longest,2500,2000,5,1,100,r.goals,4000,2500,60,r.hits,r.shots};
        for(int i=0;i<labels.Length;i++)
        {
            int x=(i/7)*604,y=top+(i%7)*(top==0?96:86);
            var tile=Box(page,x,y,585,top==0?86:77,Panel);
            string unit=i==0?"time":i==4||i==7?"%":i==8||i==9||i==11?" m":i==15?" / "+r.goals:"";
            Counter(tile,labels[i],vals[i],max[i],unit,24,11,537);
        }
        Label(page,$"{r.weapon}   /    Ustalık {r.masteryStart} → {r.masteryEnd}     ·     {r.masteryPoints} puan      /      {r.xpAfter} toplam XP",0,top+(top==0?680:606),1770,52,21,Gold,true);
    }

    void Rewards()
    {
        for(int i=0;i<Awards.All.Length;i++)
        {
            bool earned=(r.medals&(1<<i))!=0, fresh=(r.unlocked&(1<<i))!=0;
            var a=Awards.All[i];
            var tile=Box(page,i%4*453,i/4*247,435,229,Panel);
            var tint=earned?Gold:Muted;
            Box(tile,0,0,435,3,earned?Gold:Border);
            var icon=UIKit.Rect("Medal",tile).gameObject.AddComponent<RawImage>();
            Fit(icon.rectTransform,18,24,92,92);icon.color=tint;icon.texture=Resources.Load<Texture2D>("AAR/Medal"+i);
            icon.rectTransform.pivot=Vector2.one*.5f;icon.rectTransform.anchoredPosition=new Vector2(64,-70);
            if(earned)reveal.Add(icon.rectTransform);
            Label(tile,a.name,128,31,290,49,23,tint,true);
            Label(tile,fresh?"YENİ MADALYA":earned?"KAZANILDI":"BU GÖREVDE YOK",128,83,285,28,15,earned?Mint:Muted);
            Label(tile,a.description,25,125,385,83,20,Color.white);
        }
    }

    void Map()
    {
        var area=Box(page,0,0,1272,638,Panel);
        area.gameObject.AddComponent<RectMask2D>();
        plot=UIKit.Rect("Plot",area).gameObject.AddComponent<TacticalPlot>();
        UIKit.Stretch(plot.rectTransform);plot.log=log;plot.selected=shot;plot.pick=f=>{shot=f;hitIndex=0;Detail();};
        Canvas.ForceUpdateCanvases();plot.FitAll();
        string[] titles={"TÜMÜ","İSABET","ISKA","ÖZEL","ROTA","HEDEF","+","-","SIĞDIR"};
        for(int i=0;i<titles.Length;i++)
        {
            int k=i;
            var b=Btn(page,titles[i],i*141,662,132,57,()=>{
                if(k<4)plot.filter=k;else if(k==4)plot.showRoute=!plot.showRoute;
                else if(k==5)plot.showGoals=!plot.showGoals;
                else if(k==8)plot.FitAll();else plot.Zoom(k==6?1.4f:.714f,Vector2.zero);
                plot.SetVerticesDirty();
            },16);
            b.GetComponentInChildren<TextMeshProUGUI>().color=i==1?Mint:i==2?Red:i==3?Gold:i==4?Blue:Color.white;
        }
        SideBar();
        if(shot!=null)Btn(page,"TEKRAR İZLE",1324,650,438,58,()=>Show(3));
        Label(page,"N   ↑      Mavi kare giriş   ·   Yeşil kare tahliye   ·   Beyaz görev alanları",20,8,1100,30,16,Color.white);
    }
    void SideBar()
    {
        var card=Box(page,1292,0,504,740,Panel);
        Label(card,cinema?"BEST SHOT":"ATIŞ KAYDI",30,20,439,57,28,Gold,true);
        details=Label(card,"",30,88,449,400,22,Color.white,false,TextAlignmentOptions.TopLeft);
        Btn(card,"< ATIŞ",30,513,211,50,()=>Choose(-1));
        Btn(card,"ATIŞ >",256,513,211,50,()=>Choose(1));
        Btn(card,"SONRAKİ TEMAS",30,576,437,43,()=>{hitIndex++;Detail();},16);
        Detail();
    }
    void Choose(int delta)
    {
        if(shot==null)return;
        var list=log.reel.shots;
        shot=list[(list.IndexOf(shot)+delta+list.Count)%list.Count];hitIndex=0;
        if(tab==2){plot.selected=shot;plot.SetVerticesDirty();Detail();}
        else if(cinema){cinema=false;Show(3);}
        else {stage.Open(shot);Detail();RefreshContacts();}
    }
    void Detail()
    {
        if(shot==null){details.text="Atış kaydı yok.";return;}
        string s=$"#{shot.number:000}    /    {shot.weapon}\n{Clock(shot.fired)}    ·    {shot.distance:0.0} m    ·    {shot.Duration:0.000} sn\n\n{shot.hits} hedef   /   {shot.kills} ölüm\n{shot.damage:0.#} hasar     ·    {(shot.hits>0?"İSABET":"ISKA")}\nÇıkış   {shot.Origin:F1}\n";
        if(shot.contacts.Count>0)
        {
            hitIndex%=shot.contacts.Count;
            var c=shot.contacts[hitIndex];
            s+=$"\nTEMAS    {hitIndex+1} / {shot.contacts.Count}     {c.label}\n{c.point:F1}\n{c.distance:0.0} m    /    {c.damage:0.#} hasar\n{(c.head?"KAFA   ":"")}{(c.moving?"HAREKETLİ   ":"")}{(c.key?"GÖREV":"")}";
        }
        else s+="\nSon konum   "+shot.path.Last.position.ToString("F1");
        details.text=s;
    }

    void Replay()
    {
        if(shot==null){Label(page,"Bu görevde atış yapılmadı.",20,150,1600,100,40,Muted);return;}
        hitIndex=0;SideBar();
        if(cinema)Btn(page,"ATLA   /   ESC",1322,650,437,56,Skip);
        else Label(page,"Serbest kamera   /   Sağ fare + WASD, Q, E",1322,650,437,60,17,Muted);
        stage=new GameObject("Replay stage").AddComponent<ReplayStage>();stage.Open(shot);
        stage.transport.speed=cinema?0:1;
        var film=UIKit.Rect("Replay",page).gameObject.AddComponent<RawImage>();
        frame=Fit(film.rectTransform,0,0,1272,592);film.texture=stage.texture;
        Box(page,0,0,1272,38,new Color(0,0,0,.82f));
        angle=Label(page,"",18,1,790,36,17,Gold,true);
        stamp=Label(page,"",880,1,370,36,17,Color.white,false,TextAlignmentOptions.MidlineRight);
        timeline=Box(page,0,604,1272,26,Border);
        progress=Box(timeline,0,0,1,26,Gold);
        RefreshContacts();
        Btn(page,"-0.1",0,655,102,58,()=>Seek(-.1f));
        toggle=Btn(page,"PAUSE",112,655,132,58,()=>stage.transport.Toggle()).GetComponentInChildren<TextMeshProUGUI>();
        Btn(page,"+0.1",254,655,102,58,()=>Seek(.1f));
        speedLabel=Btn(page,"0.25x",366,655,114,58,()=>stage.transport.speed=(stage.transport.speed+1)%5).GetComponentInChildren<TextMeshProUGUI>();
        for(int i=0;i<4;i++){int k=i;Btn(page,ReplayStage.Views[i],510+i*192,655,183,58,()=>stage.View(k));}
    }
    void RefreshContacts()
    {
        for(int i=timeline.childCount-1;i>=1;i--)Destroy(timeline.GetChild(i).gameObject);
        foreach(var c in shot.contacts)Box(timeline,Mathf.Clamp(c.time/Mathf.Max(.001f,shot.Duration)*1272,0,1268),0,4,26,Color.white);
    }
    void Seek(float offset){var play=stage.transport;play.playing=false;play.Seek(play.time+offset);}
    void Skip(){cinema=false;Show(0);}
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(!mission){Close();return;}
            if(tab!=0){Skip();return;}
        }
        float dt=Time.unscaledDeltaTime;elapsed+=dt;
        if(elapsed<2.5f || elapsed-dt<2.5f)
        {
            fade.alpha=Mathf.Clamp01(elapsed*6);
            float pct=1-Mathf.Pow(1-Mathf.Clamp01(elapsed*1.1f),3);
            if(elapsed-dt<1)
                foreach(var c in counters)
                {
                    c.fill.localScale=new Vector3(Mathf.Clamp01(pct*c.value/c.max),1,1);
                    c.text.text=c.suffix=="time"?Clock(c.value*pct):Mathf.RoundToInt(c.value*pct).ToString("N0")+c.suffix;
                }
            for(int i=0;i<reveal.Count;i++)
            {
                float x=Mathf.Clamp01((elapsed-.11f*i)*3);
                reveal[i].localScale=Vector3.one*(x+.25f*Mathf.Sin(x*Mathf.PI));
            }
        }
        if(!stage)return;
        var t=stage.transport;
        if(Input.GetKeyDown(KeyCode.Space))t.Toggle();
        if(Input.GetMouseButtonDown(0)&&Over(timeline))scrub=true;
        if(!Input.GetMouseButton(0))scrub=false;
        if(scrub){t.playing=false;t.Seek(t.length*(Mouse(timeline).x/1272+.5f));}
        // A short flight gets a short establishing hold. Playback itself stays on the chosen rate.
        stage.Step(cinema && elapsed<.35f ? 0 : dt,Over(frame));
        progress.sizeDelta=new Vector2(1272*t.time/Mathf.Max(.001f,t.length),26);
        stamp.SetText("{0:3}  /  {1:3}   s",t.time,t.length);
        toggle.text=t.playing?"PAUSE":"PLAY";
        speedLabel.SetText("{0:2}x",Playback.Speeds[t.speed]);
        angle.text=ReplayStage.Views[stage.mode];
        if(cinema && t.time>=t.length && (hold+=dt)>1.35f)Skip();
    }
    void Close(){gameObject.SetActive(false);Destroy(gameObject);}
    void OnDestroy(){if(active==this)active=null;if(stage)Destroy(stage.gameObject);}
}
