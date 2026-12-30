using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Operations;
using static FieldUI;

public sealed class DriveHud : MonoBehaviour
{
    RectTransform panel,strip,map,where,target,fuel,health;
    public Texture2D Raster=>raster;
    RectTransform[] pins;
    TextMeshProUGUI prompt,status,speed,detail,task;
    Texture2D raster;
    DriveSession owner;
    Land w;
    float refresh;
    public static DriveHud Create(DriveSession session,Land w)
    {
        var root=new GameObject("Navigation",typeof(RectTransform));
        UIKit.CreateCanvas(root,52);
        var h=root.AddComponent<DriveHud>();h.owner=session;h.w=w;
        h.prompt=Label(root.transform,"",0,0,852,44,22,Gold,true,TextAlignmentOptions.Center);
        var p=h.prompt.rectTransform;p.pivot=p.anchorMax=p.anchorMin=new Vector2(.5f,0);p.anchoredPosition=new Vector2(0,79);
        h.panel=UIKit.Rect("Drive",root.transform);UIKit.Stretch(h.panel);
        var plate=Box(h.panel,0,0,421,238,new Color(.03f,.051f,.058f,.94f));
        plate.anchorMin=plate.anchorMax=plate.pivot=Vector2.right;plate.anchoredPosition=new Vector2(-39,39);
        h.detail=Label(plate,"",21,8,375,28,18,Mint,true);
        h.speed=Label(plate,"",19,26,386,81,60,Color.white,true);
        Box(plate,24,116,370,6,Border);h.strip=Box(plate,24,116,370,6,Gold);
        h.status=Label(plate,"",23,129,382,52,17,Color.white);
        Label(plate,"YAKIT",23,184,70,20,14,Mint,true);Box(plate,94,190,300,7,Border);h.fuel=Box(plate,94,190,300,7,Mint);
        Label(plate,"GÖVDE",23,206,70,20,14,Mint,true);Box(plate,94,212,300,7,Border);h.health=Box(plate,94,212,300,7,Mint);
        h.map=Box(h.panel,0,0,220,220,Panel);
        h.map.anchorMin=h.map.anchorMax=h.map.pivot=Vector2.zero;h.map.anchoredPosition=new Vector2(39,39);
        h.raster=OperationMap.Raster(w);
        var image=UIKit.Rect("Terrain",h.map).gameObject.AddComponent<RawImage>();
        UIKit.Stretch(image.rectTransform);image.texture=h.raster;
        h.pins=Pins(h.map,session,w);
        h.where=Pin(h.map,Blue,15);h.target=Pin(h.map,Gold,12);
        h.task=Label(h.map,"",0,-43,601,39,22,Gold,true);
        h.panel.gameObject.SetActive(false);
        return h;
    }
    static RectTransform Pin(Transform parent,Color c,float size)
    {
        var pin=Box(parent,0,0,size,size,c);
        pin.pivot=Vector2.one*.5f;pin.localRotation=Quaternion.Euler(0,0,45);
        return pin;
    }
    static void Set(RectTransform rt,Vector3 p,Land w)
    {
        rt.anchorMin=rt.anchorMax=new Vector2(p.x,p.z)/w.cfg.Size+Vector2.one*.5f;
        rt.anchoredPosition=Vector2.zero;
    }
    public static RectTransform[] Pins(Transform parent,DriveSession owner,Land w,bool full=false)
    {
        var all=new RectTransform[owner.fleet.Count];
        for(int j=0;j<all.Length;j++)
        {
            all[j]=Pin(parent,new Color(.26f,.92f,.99f),full?11:6);
            if(full)Label(all[j],owner.fleet[j].Data.key,10,0,107,19,13,Color.white,true).rectTransform.localRotation=Quaternion.Euler(0,0,-45);
        }
        foreach(var p in owner.pumps)
        {
            var pin=Pin(parent,Mint,full?15:8);Set(pin,p,w);
            if(full)Label(pin,"Servis",12,-3,99,23,15,Mint,true).rectTransform.localRotation=Quaternion.Euler(0,0,-45);
        }
        return all;
    }
    public static void Move(RectTransform[] pins,DriveSession owner,Land w)
    {
        for(int j=0;j<pins.Length;j++)if(owner.fleet[j])Set(pins[j],owner.fleet[j].transform.position,w);
    }
    public void Show(DriveCar v,DriveCar nearby,string notice,int kits,int cans,bool station)
    {
        if(panel.gameObject.activeSelf!=(bool)v){panel.gameObject.SetActive(v);refresh=0;}
        if(Time.unscaledTime<refresh)return;
        refresh=Time.unscaledTime+.095f;
        prompt.text=notice??(v?(station?"SERVİS     G  Yakıt   ·   T  Tamir":"E  İn     V  Kamera     J  Şanzıman     G  Yakıt     T  Tamir"):nearby?"E   /   "+nearby.Data.title+"    •    Bin     G  Yakıt     T  Tamir":"");
        if(!v)return;
        speed.text=$"{v.Kph:000} <size=19>KM/H</size>     <size=39>{(v.manual?"M":"D")} {(v.Gear<0?"R":v.Gear.ToString())}</size>";
        detail.text=$"{v.Data.title}     /     {Ground[(int)v.Surface]}     /     {v.RPM:0} RPM";
        fuel.localScale=new Vector3(v.fuelOn?v.Fuel*.01f:1,1,1);Tint(fuel,v.fuelOn&&v.Fuel<15,Mint);
        health.localScale=new Vector3(v.Health*.01f,1,1);Tint(health,v.Health<35,Mint);
        Tint(strip,v.RPM>5900,Gold);
        strip.localScale=new Vector3(Mathf.Clamp01(v.RPM/6500),1,1);
        status.text=$"{(v.engine?"MOTOR AÇIK":"<color=#8c979d>MOTOR KAPALI · I</color>")}   {(v.headlights?"<color=#7fd8ff>FAR</color>":"")}   {(v.handbrake?"<color=#ff7a5c>EL FRENİ</color>":"")}\nKit {kits}   ·   Bidon {cans}{(v.fuelOn?"":"   ·   Yakıt kapalı")}";
        if(v.Upturned&&notice==null)prompt.text="U   /   Aracı düzelt";
        Move(pins,owner,w);
        var pos=v.transform.position;Set(where,pos,w);
        Vector3 goal=OperationTerrain.Point(w,w.goal);
        if(MissionManager.Instance)foreach(var o in MissionManager.Instance.Objectives)
        {
            if(o.optional||o.State!=Objective.Status.Active||o.IsLocked)continue;
            if(o is OperationObjective op)goal=op.DriveTarget;
            else if(o is ReachZoneObjective)goal=OperationTerrain.Point(w,w.exit);
            else if(o is EliminateTargetsObjective kills)
            {
                float d=float.MaxValue;
                foreach(var a in kills.targets)if(a&&!a.IsDead && Vector3.Distance(pos,a.transform.position)<d){goal=a.transform.position;d=Vector3.Distance(pos,goal);}
            }
            else continue;
            break;
        }
        Set(target,goal,w);
        task.text=$"HEDEF     /     {Vector3.Distance(goal,pos):0} m";
    }
    static readonly string[] Ground={"Asfalt","Toprak","Çimen","Kum","Çamur","Kar","Buz","Kaya","Su"};
    static void Tint(RectTransform bar,bool warn,Color normal)
    {
        if(bar.TryGetComponent(out Image image))image.color=warn?Red:normal;
    }
    void OnDestroy(){if(raster)Destroy(raster);}
}
