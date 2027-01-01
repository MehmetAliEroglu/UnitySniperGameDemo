using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Kit;
using Object=UnityEngine.Object;

/// <summary>Modellerden ve hazır sahnelerden sürükle-bırak parçaları üretir: Assets/_Game/WorldKit/Prefabs.</summary>
public static class KitWorkshop
{
    const int Revision=2;                         // raise when a prefab changes: the pool rebuilds itself
    public const string Home="Assets/_Game/WorldKit/",Stock=Home+"Prefabs/",Look=Home+"Resources/Kit/Look/";
    const string Stamp=Stock+"surum.txt";
    public static readonly string[] Folders={"Yol ve hat","Arazi şekilleri","Binalar","Cephe","Nişancı yuvaları","Araçlar","Eşya ve tabela","Doğa","Askerler","İşaretler","Hazır sahneler"};
    static readonly Dictionary<string,string> paths=new();
    static StringBuilder report;
    static int problems;

    // folder | model | title
    const string Table=@"
2|House|Ev
2|Farm|Çiftlik evi
2|Flats|Apartman
2|Market|Dükkân
2|Chapel|Kilise
2|Station|İstasyon
2|Archive|Arşiv binası
2|Mill|Değirmen
2|Power|Santral
2|Depot|Depo
2|Hangar|Hangar
2|Barn|Ahır
2|Pump|Pompa evi
2|Cabin0|Dağ evi 1
2|Cabin1|Dağ evi 2
2|Cabin2|Dağ evi 3
2|Cabin3|Dağ evi 4
2|Lodge|Dağ oteli
2|Hut0|Kulübe 1
2|Hut1|Kulübe 2
2|Ruin|Yıkık ev
2|RuinA|Yıkık duvar
2|RuinB|Yıkık köşe
2|RuinC|Alçak yıkık duvar
2|Arch|Kaya kemeri
2|Cave|Mağara
2|Booth|Nöbetçi kulübesi
0|Bridge|Ahşap yaya köprüsü
3|Sandbags|Kum torbası
3|BagCorner|Kum torbası köşesi
3|Nest|Makineli tüfek mevzisi
3|MachineGun|Makineli tüfek
3|Pillbox|Beton tahkimat
3|Wire|Dikenli tel
3|Hedgehog|Çelik tank engeli
3|Teeth|Beton tank engeli
3|Jersey|Beton bariyer
3|Hesco|Toprak dolu kafes
3|Boom|Yol bariyeri
3|CamoNet|Kamuflaj ağı
3|AmmoBox|Cephane kutusu
3|Ammo|Cephane yığını
3|Mortar|Havan
3|MortarPit|Havan çukuru
3|Howitzer|Çekili top
3|Dugout|Siper çatısı
3|Ladder|Siper merdiveni
3|CraterRim|Krater toprağı
3|Searchlight|Projektör
3|Antenna|Telsiz direği
3|Tent|Çadır
3|MapTable|Harita masası
3|Rubble|Moloz
3|Grave|Mezar
3|FlagPole|Bayrak direği
3|SignMine|Mayın tabelası
3|SandWall|Kar torbası duvarı
3|Mast|Telsiz kulesi
3|Tower|Su kulesi
4|NestHide|Çalı gizleneği (yatarak)
4|NestNet|Ağ örtülü kaya yuvası (çömelerek)
4|NestTower|Nişancı kulesi (kat 6 m)
4|NestStand|Alçak platform (kat 3 m)
4|NestRoof|Çatı yuvası
4|NestRubble|Enkaz yuvası
4|NestTrench|Siper mazgalı
4|NestMat|Atış matı
5|Truck|Askerî kamyon
5|TruckBroken|Arızalı kamyon
5|TruckBurnt|Yanmış kamyon
5|Tank|Yanmış tank
5|Wreck|Hurda araba
5|Cart|At arabası
5|Sled|Kızak
5|WheelFlat|Yatan teker
5|WheelLean|Dayalı teker
5|Toolbox|Takım çantası
5|Jack|Kriko
5|Jerrycan|Benzin bidonu
5|Skid|Fren izi
5|Oil|Yağ lekesi
5|Debris|Kaza döküntüsü
5|RailBroken|Kırık bariyer
6|Triangle|Uyarı üçgeni
6|Cone|Koni
6|SignStop|Dur tabelası
6|SignSpeed|Hız tabelası
6|SignWarn|Dikkat tabelası
6|SignTown|Yer adı tabelası
6|Sign|Yön tabelası
6|Bollard|Yol kenarı direği
6|Lamp|Sokak lambası
6|Pole|Ahşap direk
6|Bench|Bank
6|Bin|Çöp kutusu
6|Barrel|Varil
6|Mail|Posta kutusu
6|Pallet|Palet
6|Tyres|Lastik yığını
6|Drain|Rögar
6|Flag|Bayrak
6|SnowCrate|Karlı sandık
6|Timber|Kereste yığını
6|Campfire|Kamp ateşi odunu
6|Pen|Karlı çit
6|Guide|Kar direği
6|Plankway|Tahta geçit
6|Culvert|Menfez ağzı";
    // Shells stand on level ground.
    static readonly Dictionary<string,string[]> Interiors=new()
    {
        ["House"]=new[]{"GLounge","Attic","Cellar"},["Farm"]=new[]{"GFarm","UBedrooms","Cellar"},["Flats"]=new[]{"GLounge","UBedrooms","UBath","Cellar"},["Market"]=new[]{"GShop","UStore","Cellar"},
        ["Chapel"]=new[]{"GNave"},["Archive"]=new[]{"GOffice","UOffice","Bunker"},["Station"]=new[]{"GOffice","UStore"},["Mill"]=new[]{"GWork","UStore"},["Power"]=new[]{"GPower","UOffice"},
        ["Depot"]=new[]{"GWork"},["Hangar"]=new[]{"GBarracks"},["Barn"]=new[]{"GWork"},["Pump"]=new[]{"GShop"}
    };
    const float Sill=.14f,Storey=3.1f;

    public static bool Ready=>File.Exists(Stamp)&&File.ReadAllText(Stamp).Trim()==Revision.ToString();
    [InitializeOnLoadMethod]
    static void Automatic()
    {
        EditorApplication.delayCall+=()=>
        {
            if(Application.isBatchMode||SessionState.GetBool("Kit.Setup",false)||EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool("Kit.Setup",true);if(!Ready)Setup();
        };
    }
    [MenuItem("Tools/Sniper Game/Dünya Kurucu/Parça havuzunu yeniden üret")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Dünya Kurucu: önce Play Mode'dan çık.");return;}
        report=new StringBuilder();problems=0;int made=0;KitSolver.Suspended=true;KitShelf.Forget();
        try
        {
            EditorUtility.DisplayProgressBar("Dünya Kurucu","Malzemeler",0);
            if(!KitLook.Ready())throw new InvalidOperationException("Yaşayan dünya dokuları henüz içe aktarılmamış. İçe aktarma bitince Tools > Sniper Game > Dünya Kurucu > Parça havuzunu yeniden üret.");
            Folder(Look);foreach(var f in Folders)Folder(Stock+f);
            foreach(KitLook.Cloth c in Enum.GetValues(typeof(KitLook.Cloth)))
            {
                var fresh=KitLook.Make(c);if(!fresh)throw new InvalidOperationException("Gölgelendirici eksik: "+c);
                string path=Look+c+".mat";var old=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(old){EditorUtility.CopySerialized(fresh,old);old.name=c.ToString();EditorUtility.SetDirty(old);Object.DestroyImmediate(fresh);}
                else AssetDatabase.CreateAsset(fresh,path);
            }
            AssetDatabase.SaveAssets();KitLook.Forget();KitLook.Climate(0);paths.Clear();
            var jobs=new List<(string name,Action run)>();
            foreach(string line in Table.Split('\n'))
            {
                var p=line.Trim().Split('|');if(p.Length!=3)continue;
                int f=int.Parse(p[0]);string id=p[1],title=p[2];jobs.Add((title,()=>Save(id,Folders[f],title,Piece(id))));
            }
            Nature(jobs);Lines(jobs);Forms(jobs);Men(jobs);Marks(jobs);
            // Scenes last: they are put together from the prefabs above.
            foreach(var s in Scene.All()){var scene=s;jobs.Add((scene.title,()=>{var root=new GameObject(scene.title);Assemble(scene,root.transform);Save("Scene:"+scene.title,Folders[10],scene.title,root);}));}
            for(int i=0;i<jobs.Count;i++)
            {
                EditorUtility.DisplayProgressBar("Dünya Kurucu",jobs[i].name,(i+.5f)/jobs.Count);
                try{jobs[i].run();made++;}catch(Exception ex){Problem(jobs[i].name,ex.Message);Debug.LogException(ex);}
            }
            if(problems==0)File.WriteAllText(Stamp,Revision.ToString());
        }
        catch(Exception ex){Problem("Kurulum",ex.Message);}
        finally{EditorUtility.ClearProgressBar();KitSolver.Suspended=false;KitSolver.Touch();}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        string text=$"Dünya Kurucu: {made} parça hazır, {problems} sorun. Pencere: Tools > Sniper Game > Dünya Kurucu.\n{report}";
        if(problems>0)Debug.LogWarning(text);else Debug.Log(text);
    }
    static void Problem(string who,string what){problems++;report.AppendLine("  ! "+who+": "+what);}
    public static void Folder(string path)
    {
        path=path.TrimEnd('/');if(AssetDatabase.IsValidFolder(path))return;
        string up=Path.GetDirectoryName(path).Replace('\\','/');Folder(up);AssetDatabase.CreateFolder(up,Path.GetFileName(path));
    }
    static void Save(string id,string folder,string title,GameObject root)
    {
        root.name=title;string path=Stock+folder+"/"+title+".prefab";
        try{if(!PrefabUtility.SaveAsPrefabAsset(root,path))throw new InvalidOperationException("kaydedilemedi");paths[id]=path;}
        finally{Object.DestroyImmediate(root);}
    }

    // ------------------------------------------------------------------ models
    static void Box(GameObject g,Vector3 c,Vector3 s){var b=g.AddComponent<BoxCollider>();b.center=c;b.size=s;}
    static GameObject Model(string id,KitShelf.Solid solid=KitShelf.Solid.Model)
    {
        var go=KitShelf.Build(id,null,solid);if(!go)throw new InvalidOperationException("model yok: "+id);return go;
    }
    static Light Bulb(Transform parent,Vector3 at,float range,Color c)
    {
        var l=new GameObject("Işık").AddComponent<Light>();l.transform.SetParent(parent,false);l.transform.localPosition=at;l.color=c;l.range=range;l.intensity=3;l.shadows=LightShadows.None;l.enabled=false;return l;
    }
    static readonly Color Amber=new(1,.58f,.26f);
    static GameObject Piece(string id)
    {
        GameObject go;
        switch(id)
        {
            case "Skid": case "Oil": case "Debris": case "CraterRim":
                if(KitShelf.Find(id)==null)throw new InvalidOperationException("model yok: "+id);
                go=new GameObject(id);go.AddComponent<KitPiece>().serilen=id;return go;
            case "Barrel": case "Bin":
                go=Model(id,KitShelf.Solid.None);Box(go,Vector3.up*.5f,new Vector3(.7f,1,.7f));go.AddComponent<LivingFixture>().type=LivingFixture.Kind.Loose;break;
            case "Lamp":
                go=Model(id,KitShelf.Solid.None);Box(go,new Vector3(0,2.2f,0),new Vector3(.19f,4.4f,.19f));Box(go,new Vector3(0,4.6f,.72f),new Vector3(.73f,.45f,.72f));
                go.AddComponent<LivingFixture>().type=LivingFixture.Kind.Lamp;go.AddComponent<KitGlow>().isik=Bulb(go.transform,new Vector3(0,4.23f,.72f),10,Amber);break;
            case "Searchlight":
                go=Model(id);var beam=Bulb(go.transform,new Vector3(0,1.37f,.25f),90,new Color(1,.95f,.84f));beam.type=LightType.Spot;beam.spotAngle=26;beam.innerSpotAngle=12;beam.intensity=60;beam.transform.localRotation=Quaternion.Euler(3,0,0);
                go.AddComponent<LivingFixture>().type=LivingFixture.Kind.Lamp;go.AddComponent<KitGlow>().isik=beam;break;
            case "Triangle": case "Cone": case "Jerrycan": case "Bollard": case "SignMine": case "Ladder":
                go=Model(id,KitShelf.Solid.None);var b=KitShelf.Find(id).box;Box(go,b.center,b.size);break;
            default: go=Model(id);break;
        }
        var piece=go.AddComponent<KitPiece>();
        if(LivingPlans.All.TryGetValue(id,out var plan)&&Interiors.ContainsKey(id))House(go,piece,id,plan);
        else if(LivingPlans.Alpine.TryGetValue(id,out var cabin))Cabin(go,piece,id,cabin);
        else if(id=="Truck"||id=="TruckBroken"||id=="TruckBurnt"||id=="Tank"||id=="Wreck"||id=="Cart"||id=="Howitzer"||id=="NestHide"||id=="NestNet"||id=="NestMat"||id=="Campfire"||id=="Sled")piece.yamacaYat=1;
        else if(id=="Bridge")piece.zemineOtur=false;                                                   // its legs go down into the stream
        else if(id=="Pillbox"||id=="Booth"||id=="Tent"||id=="NestRubble"||id=="MortarPit"||id=="Ruin"){piece.zeminiDuzle=true;var s=KitShelf.Find(id).box.size;piece.taban=new Vector2(s.x,s.z);}
        return go;
    }
    static void Room(Transform home,string id,float y,float[] reach)
    {
        var m=KitShelf.Find(id);if(m==null)throw new InvalidOperationException("oda yok: "+id);
        var g=new GameObject("Oda "+id);g.transform.SetParent(home,false);g.transform.localPosition=Vector3.up*y;
        KitShelf.Levels(g,m,reach);KitShelf.Collide(g,m);
    }
    static void Windows(Transform home,LivingPlans.Opening[] openings)
    {
        foreach(var o in openings)
        {
            var glass=new GameObject("Cam");glass.transform.SetParent(home,false);glass.transform.localPosition=o.p;glass.transform.localRotation=Quaternion.Euler(0,o.yaw,0);
            Box(glass,Vector3.zero,new Vector3(o.w,o.h,.034f));glass.AddComponent<LivingFixture>().type=LivingFixture.Kind.Glass;
            var pane=KitShelf.Find("Pane");var sheet=new GameObject("Görüntü");sheet.transform.SetParent(glass.transform,false);sheet.transform.localScale=new Vector3(o.w,o.h,1);KitShelf.Levels(sheet,pane,new[]{40f,80,120,160});
            if(!o.cloth)continue;
            var turn=Quaternion.Euler(0,o.yaw,0);Vector3 inward=turn*Vector3.forward,across=turn*Vector3.right;if(Vector3.Dot(inward,o.p-Vector3.up*o.p.y)>0)inward=-inward;
            float wide=o.w*.30f;
            foreach(int side in new[]{-1,1})
            {
                var c=new GameObject("Perde");c.transform.SetParent(home,false);c.transform.localPosition=o.p+inward*.23f+across*(side*o.w*.40f-wide*.5f)-Vector3.up*(o.h*.5f+.10f);
                c.transform.localRotation=turn;c.transform.localScale=new Vector3(wide/1.1f,(o.h+.2f)/1.52f,1);KitShelf.Levels(c,KitShelf.Find("Curtain"),new[]{15f,42,80,154});
            }
        }
    }
    static void Door(Transform home,string id,Vector3 at,float width,Vector3 centre,Vector3 size)
    {
        var d=Model(id,KitShelf.Solid.None);d.name="Kapı";d.transform.SetParent(home,false);d.transform.localPosition=at;Box(d,centre,size);d.AddComponent<KitDoor>().genislik=width;
    }
    static void House(GameObject go,KitPiece piece,string id,LivingPlans.Plan plan)
    {
        piece.zeminiDuzle=true;piece.taban=new Vector2(8,7.6f);piece.bodrum=plan.cellar;var t=go.transform;int up=0;
        foreach(string room in Interiors[id])
        {
            bool below=room=="Cellar"||room=="Bunker";
            Room(t,room,Sill+Storey*(below?-1:up++),below?new[]{8f,14,24,26}:new[]{15f,42,150,160});
        }
        if(plan.door)Door(t,"Door",new Vector3(-.94f,Sill,-3.51f),1.88f,new Vector3(.94f,1.31f,0),new Vector3(1.88f,2.38f,.14f));
        Windows(t,plan.openings);
        var h=go.AddComponent<KitHome>();h.alt=plan.cellar?-3.2f:-.3f;h.ust=Storey*(plan.storeys+(plan.attic?1:0))+.4f;h.lamba=Bulb(t,new Vector3(1.15f,2.52f,.1f),5.8f,Amber);
    }
    static void Cabin(GameObject go,KitPiece piece,string id,LivingPlans.Cabin plan)
    {
        piece.zeminiDuzle=true;piece.taban=new Vector2(plan.w,plan.d);var t=go.transform;
        Room(t,"In"+id,Sill,new[]{15f,42,150,160});
        Door(t,"CabinDoor",new Vector3(-.505f,Sill,-plan.d*.5f+.12f),1.01f,new Vector3(.505f,1.02f,0),new Vector3(1.01f,2.04f,.09f));
        Windows(t,plan.openings);
        var h=go.AddComponent<KitHome>();h.yarim=new Vector3(plan.w*.5f-.15f,0,plan.d*.5f-.15f);h.alt=-.3f;h.ust=plan.h+2;h.lamba=Bulb(t,new Vector3(0,2.25f,.1f),5.8f,Amber);
    }

    // ------------------------------------------------------------------ everything else
    static void Nature(List<(string,Action)> jobs)
    {
        string f=Folders[7];
        foreach(KitGrove.Kind k in Enum.GetValues(typeof(KitGrove.Kind)))
        {
            var kind=k;string title=KitGrove.Title(k)+" (alan)";
            jobs.Add((title,()=>{var go=new GameObject(title);go.AddComponent<KitGrove>().tur=kind;Save("Grove:"+kind,f,title,go);}));
        }
        void Row(string id,int count,string title,float sink,float tilt)
        {
            for(int i=0;i<count;i++)
            {
                string key=id+i,name=title+" "+(i+1);
                jobs.Add((name,()=>{var go=Model(key,id=="Shrub"||id=="Log"&&KitShelf.Find(key)?.solid==null&&KitShelf.Find(key)?.box.size.y<.25f?KitShelf.Solid.None:KitShelf.Solid.Model);var p=go.AddComponent<KitPiece>();p.yukseklik=-sink;p.yamacaYat=tilt;Save(key,f,name,go);}));
            }
        }
        Row("Tree",10,"Ağaç",.13f,0);
        for(int i=10;i<15;i++){string key="Tree"+i,name="Çam "+(i-9);jobs.Add((name,()=>{var go=Model(key);go.AddComponent<KitPiece>().yukseklik=-.13f;Save(key,f,name,go);}));}
        Row("Fir",6,"Karlı çam",.13f,0);Row("Shrub",12,"Çalı",.05f,1);Row("Rock",20,"Kaya",.3f,1);Row("Crag",6,"Sarp kaya",.4f,1);Row("Log",8,"Devrik kütük",.03f,1);Row("Stump",8,"Ağaç kökü",.03f,1);
    }
    static void Lines(List<(string,Action)> jobs)
    {
        foreach(LineKind k in Enum.GetValues(typeof(LineKind)))
        {
            var kind=k;string title=KitLine.Title(k);
            jobs.Add((title,()=>
            {
                var go=new GameObject(title);var l=go.AddComponent<KitLine>();l.tur=kind;float half=kind==LineKind.PowerLine?48:kind==LineKind.River?40:20;
                l.noktalar=new List<KitLine.Point>{new(0,-half),new(0,0),new(0,half)};Save("Line:"+kind,Folders[0],title,go);
            }));
        }
    }
    static void Forms(List<(string,Action)> jobs)
    {
        void One(string title,Form kind,float a,float b,float h,float rough,int seed,bool plain=false)=>jobs.Add((title,()=>
        {
            var go=new GameObject(title);var q=go.AddComponent<KitForm>();q.tur=kind;q.genislik=a;q.uzunluk=b;q.yukseklik=h;q.sertlik=rough;q.tohum=seed;Save(plain?"Form:"+kind:"Form+"+title,Folders[1],title,go);
        }));
        One("Dağ",Form.Mountain,110,100,75,.65f,5,true);One("Yüksek dağ",Form.Mountain,170,150,130,.75f,9);One("Sıradağ",Form.Ridge,70,190,55,.6f,8,true);One("Tepe",Form.Hill,55,45,16,.35f,4,true);One("Geniş tepe",Form.Hill,110,90,28,.4f,6);
        One("Yayla",Form.Plateau,80,65,24,.6f,3,true);One("Vadi",Form.Valley,45,150,22,.45f,2,true);One("Çanak (göl yatağı)",Form.Basin,55,45,8,.3f,2,true);One("Top çukuru",Form.Crater,4,4,1.7f,.5f,2,true);One("Büyük krater",Form.Crater,12,12,4.5f,.5f,3);
        One("Ova (düzlük)",Form.Plain,80,80,0,0,1,true);One("Uçurum",Form.Cliff,80,50,30,.7f,4,true);One("Kumullar",Form.Dunes,110,110,9,.4f,5,true);
    }
    static void Men(List<(string,Action)> jobs)
    {
        void One(string title,KitSoldier.Role role,KitSoldier.Job job,Action<KitSoldier> more=null)=>jobs.Add((title,()=>
        {
            var go=new GameObject(title);var s=go.AddComponent<KitSoldier>();s.rol=role;s.gorev=job;more?.Invoke(s);Save(role==KitSoldier.Role.Gorevli?"Man:"+job:"Man+"+title,Folders[8],title,go);
        }));
        One("Nöbetçi",KitSoldier.Role.Nobetci,0);One("Ağır zırhlı nöbetçi",KitSoldier.Role.Nobetci,0,s=>s.zirhli=true);One("Devriye",KitSoldier.Role.Devriye,0,s=>s.rota=new List<Vector3>{new(0,0,15),new(12,0,15),new(12,0,0)});
        One("Keskin nişancı",KitSoldier.Role.Nisanci,0);One("Keskin nişancı (yatan)",KitSoldier.Role.Nisanci,0,s=>s.yatarak=true);One("Komutan",KitSoldier.Role.Komutan,0,s=>s.rota=new List<Vector3>{new(0,0,8)});
        foreach(KitSoldier.Job j in Enum.GetValues(typeof(KitSoldier.Job)))One(KitSoldier.Title(j),KitSoldier.Role.Gorevli,j);
    }
    static void Marks(List<(string,Action)> jobs)
    {
        foreach(KitMark.Kind k in Enum.GetValues(typeof(KitMark.Kind)))
        {
            var kind=k;string title=KitMark.Title(k);jobs.Add((title,()=>{var go=new GameObject(title);go.AddComponent<KitMark>().tur=kind;Save("Mark:"+kind,Folders[9],title,go);}));
        }
        void Fire(string title,bool flame,float size,float dark)=>jobs.Add((title,()=>{var go=new GameObject(title);go.AddComponent<KitPiece>();var f=go.AddComponent<KitFire>();f.alev=flame;f.boyut=size;f.karalik=dark;Save("Fire:"+title,Folders[9],title,go);}));
        foreach(KitCar.Model m in Enum.GetValues(typeof(KitCar.Model)))
        {
            var kind=m;string title=Drivable(m);jobs.Add((title,()=>{var go=new GameObject(title);go.AddComponent<KitCar>().tur=kind;Save("Car:"+kind,Folders[5],title,go);}));
        }
        foreach(KitSupply.Kind k in Enum.GetValues(typeof(KitSupply.Kind)))
        {
            var kind=k;string title=KitSupply.Title(k);jobs.Add((title,()=>{var go=new GameObject(title);go.AddComponent<KitSupply>().tur=kind;Save("Supply:"+kind,Folders[5],title,go);}));
        }
        Fire("Ateş",true,.7f,.2f);Fire("Yangın",true,1.7f,.95f);Fire("Duman",false,1.2f,.7f);
    }

    static string Drivable(KitCar.Model m)=>"Sürülebilir "+m;
    /// What a piece looks like. Vehicles are only linked by name, because their prefabs are built on this machine.
    public static GameObject Face(GameObject piece)
    {
        if(piece.TryGetComponent(out KitCar c)){var car=DriveSession.Model((int)c.tur);return car?car.gameObject:piece;}
        if(piece.TryGetComponent(out KitSupply s)){var item=KitSupply.Model(s.tur);return item?item:piece;}
        return piece;
    }

    // ------------------------------------------------------------------ scenes
    static GameObject Load(string id)
    {
        if(paths.TryGetValue(id,out var p))return AssetDatabase.LoadAssetAtPath<GameObject>(p);
        // After a restart the table is rebuilt from the files.
        foreach(string line in Table.Split('\n')){var q=line.Trim().Split('|');if(q.Length==3)paths[q[1]]=Stock+Folders[int.Parse(q[0])]+"/"+q[2]+".prefab";}
        for(int i=0;i<20;i++)paths["Rock"+i]=Stock+Folders[7]+"/Kaya "+(i+1)+".prefab";
        foreach(LineKind k in Enum.GetValues(typeof(LineKind)))paths["Line:"+k]=Stock+Folders[0]+"/"+KitLine.Title(k)+".prefab";
        foreach(KitGrove.Kind k in Enum.GetValues(typeof(KitGrove.Kind)))paths["Grove:"+k]=Stock+Folders[7]+"/"+KitGrove.Title(k)+" (alan).prefab";
        foreach(KitMark.Kind k in Enum.GetValues(typeof(KitMark.Kind)))paths["Mark:"+k]=Stock+Folders[9]+"/"+KitMark.Title(k)+".prefab";
        foreach(KitCar.Model k in Enum.GetValues(typeof(KitCar.Model)))paths["Car:"+k]=Stock+Folders[5]+"/"+Drivable(k)+".prefab";
        foreach(KitSupply.Kind k in Enum.GetValues(typeof(KitSupply.Kind)))paths["Supply:"+k]=Stock+Folders[5]+"/"+KitSupply.Title(k)+".prefab";
        foreach(Form k in Enum.GetValues(typeof(Form)))paths["Form:"+k]=Stock+Folders[1]+"/"+(k==Form.Basin?"Çanak (göl yatağı)":k==Form.Crater?"Top çukuru":k==Form.Plain?"Ova (düzlük)":KitForm.Title(k))+".prefab";
        foreach(KitSoldier.Job j in Enum.GetValues(typeof(KitSoldier.Job)))paths["Man:"+j]=Stock+Folders[8]+"/"+KitSoldier.Title(j)+".prefab";
        foreach(string t in new[]{"Nöbetçi","Devriye","Keskin nişancı","Komutan"})paths["Man+"+t]=Stock+Folders[8]+"/"+t+".prefab";
        foreach(string t in new[]{"Ateş","Yangın","Duman"})paths["Fire:"+t]=Stock+Folders[9]+"/"+t+".prefab";
        return paths.TryGetValue(id,out p)?AssetDatabase.LoadAssetAtPath<GameObject>(p):null;
    }
    static T Spawn<T>(string id,Transform parent,float x,float z,float yaw) where T:Component
    {
        var prefab=Load(id);if(!prefab)throw new InvalidOperationException("parça yok: "+id);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.transform.localPosition=new Vector3(x,0,z);go.transform.localRotation=Quaternion.Euler(0,yaw,0);return go.GetComponent<T>();
    }
    public static GameObject Mark(KitMark.Kind kind,Transform parent,float x,float z,float yaw)=>Spawn<KitMark>("Mark:"+kind,parent,x,z,yaw).gameObject;
    /// Puts a scene from Kit.Scene together out of linked prefabs, so that a change to a prefab reaches every place it stands.
    public static void Assemble(Scene s,Transform root)
    {
        Transform Group(string name,int count){if(count==0)return root;var g=new GameObject(name).transform;g.SetParent(root,false);return g;}
        var host=Group("Arazi",s.forms.Count);
        foreach(var f in s.forms){var q=Spawn<KitForm>("Form:"+f.kind,host,f.x,f.z,f.yaw);q.tur=f.kind;q.genislik=f.a;q.uzunluk=f.b;q.yukseklik=f.h;q.sertlik=f.rough;q.tohum=f.seed;}
        host=Group("Yollar ve hatlar",s.ways.Count);
        foreach(var w in s.ways)
        {
            var mid=System.Numerics.Vector2.Zero;foreach(var p in w.p)mid+=p/w.p.Count;
            var l=Spawn<KitLine>("Line:"+w.kind,host,mid.X,mid.Y,0);l.kapali=w.closed;l.noktalar=w.p.Select(p=>new KitLine.Point(p.X-mid.X,p.Y-mid.Y)).ToList();
        }
        host=Group("Doğa",s.woods.Count);
        foreach(var w in s.woods){var g=Spawn<KitGrove>("Grove:"+w.kind,host,w.x,w.z,w.yaw);g.genislik=w.a;g.uzunluk=w.b;g.siklik=w.dense;g.tohum=w.seed;}
        host=Group("Parçalar",s.props.Count+s.fires.Count);
        foreach(var p in s.props)
        {
            var q=Spawn<KitPiece>(p.key,host,p.x,p.z,p.yaw);if(p.lift!=0)q.yukseklik=p.lift;if(p.tilt)q.yamacaYat=1;if(p.size!=1)q.transform.localScale=Vector3.one*p.size;
        }
        foreach(var f in s.fires)
        {
            var q=Spawn<KitFire>(f.flame?f.size>1?"Fire:Yangın":"Fire:Ateş":"Fire:Duman",host,f.x,f.z,0);q.alev=f.flame;q.boyut=f.size;q.karalik=f.dark;q.GetComponent<KitPiece>().yukseklik=f.lift;
        }
        host=Group("Sürülebilir araçlar",s.cars.Count+s.pumps.Count);
        foreach(var c in s.cars)Spawn<KitCar>("Car:"+(KitCar.Model)c.model,host,c.x,c.z,c.yaw);
        foreach(var p in s.pumps)Spawn<KitSupply>("Supply:"+KitSupply.Kind.Istasyon,host,p.X,p.Y,p.Z);
        host=Group("Askerler",s.men.Count);
        foreach(var m in s.men)
        {
            string id=m.role=="Gorevli"?"Man:"+m.job:"Man+"+(m.role=="Nobetci"?"Nöbetçi":m.role=="Devriye"?"Devriye":m.role=="Nisanci"?"Keskin nişancı":"Komutan");
            var q=Spawn<KitSoldier>(id,host,m.x,m.z,m.yaw);q.zirhli=m.heavy;q.yatarak=m.prone;q.yukseklik=m.lift;
            if(m.route.Length==0){if(q.rota.Count>0)q.rota=new List<Vector3>();continue;}
            // Route points are kept relative to the soldier.
            var way=new List<Vector3>();for(int i=0;i+1<m.route.Length;i+=2){var d=Scene.Turn(m.route[i]-m.x,m.route[i+1]-m.z,-m.yaw);way.Add(new Vector3(d.X,0,d.Y));}
            q.rota=way;
        }
    }
    /// A group of the user's own objects as a new piece of the pool. Computed meshes stay out of the file.
    public static GameObject Keep(GameObject group,string path)
    {
        KitSolver.Suspended=true;
        try
        {
            foreach(var t in group.GetComponentsInChildren<Transform>(true).Where(t=>t&&t.name.StartsWith("~")).ToArray())if(t)KitGen.Drop(t.gameObject);
            return PrefabUtility.SaveAsPrefabAssetAndConnect(group,path,InteractionMode.UserAction);
        }
        finally
        {
            KitSolver.Suspended=false;
            // Wakes the components, which then draw themselves again.
            foreach(var b in group.GetComponentsInChildren<MonoBehaviour>())if(b is KitLine||b is KitGrove||b is KitSoldier||b is KitPiece||b is KitCar||b is KitSupply){b.enabled=false;b.enabled=true;}
            KitSolver.Touch();
        }
    }
}
