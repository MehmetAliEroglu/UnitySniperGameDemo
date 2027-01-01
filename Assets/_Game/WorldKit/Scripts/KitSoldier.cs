using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyun başlayınca askere dönüşen işaret. Düzenlerken duruşuyla birlikte görünür.
/// Görevli askerler (tamir, gözetim, dürbün...) seni fark edene kadar işlerini yapar, sonra silaha sarılır.
/// </summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Asker")]
public sealed class KitSoldier : MonoBehaviour
{
    public enum Role { Nobetci, Devriye, Nisanci, Komutan, Gorevli }
    public enum Job { TekerTamiri, MotorTamiri, AracAltiTamiri, Gozetim, Isaret, Durbun, Oturma, Sohbet }
    public Role rol;
    [Tooltip("Yalnızca rol Görevli iken")] public Job gorev;
    [Tooltip("Devriye noktaları (bu askere göre yer). İlk durak askerin kendi yeridir.")] public List<Vector3> rota=new();
    [Tooltip("Ağır zırhlı asker")] public bool zirhli;
    [Tooltip("Nişancı yüzükoyun yatar")] public bool yatarak;
    [Tooltip("Görüş mesafesi (m). 0: dünyanın ayarı")] public float gorus;
    [Tooltip("Kendiliğinden araziye otursun. Evin içinde, çatıda kapat.")] public bool zemineOtur=true;
    [Tooltip("Zeminden yükseklik (m). Nişancı kulesinin katı 6, alçak platformunki 3.")] public float yukseklik;
    public static string Title(Role r)=>r switch{Role.Nobetci=>"Nöbetçi",Role.Devriye=>"Devriye",Role.Nisanci=>"Keskin nişancı",Role.Komutan=>"Komutan (hedef)",_=>"Görevli"};
    public static string Title(Job j)=>j switch{Job.TekerTamiri=>"Teker tamiri",Job.MotorTamiri=>"Motor tamiri",Job.AracAltiTamiri=>"Araç altında tamir",Job.Gozetim=>"Başında duran",Job.Isaret=>"İşaret veren",Job.Durbun=>"Dürbünle bakan",Job.Oturma=>"Oturan",_=>"Konuşan"};
    static readonly string[] Clips={"RepairWheel","RepairEngine","RepairUnder","Supervise","Signal","Binoculars","SitRest","Talk"};
    public string Clip=>rol==Role.Gorevli?Clips[(int)gorev]:null;

    public SoldierSpawn Spawn()
    {
        var s=new SoldierSpawn{position=transform.position,yaw=transform.eulerAngles.y,isVip=rol==Role.Komutan,sniper=rol==Role.Nisanci};
        if((rol==Role.Devriye||rol==Role.Komutan)&&rota.Count>0)
        {
            var way=new List<Vector3>{transform.position};foreach(var p in rota)way.Add(Stop(p));
            s.route=way.ToArray();
        }
        s.stationary=s.route==null;return s;
    }
    public Vector3 Stop(Vector3 local)
    {
        var w=transform.position+Quaternion.Euler(0,transform.eulerAngles.y,0)*new Vector3(local.x,0,local.z);
        w.y=zemineOtur?KitSolver.Height(w):transform.position.y+local.y;return w;
    }
    public void Settle()
    {
        if(zemineOtur&&KitSolver.Ground(transform.position,out float y,out _)&&Mathf.Abs(transform.position.y-y-yukseklik)>.002f)
        {
            var p=transform.position;p.y=y+yukseklik;transform.position=p;
        }
        if(!Application.isPlaying)Preview();
    }
    // ------------------------------------------------------------------ how the soldier looks while the world is being built
    string shown="";
    void Preview()
    {
        var world=FindAnyObjectByType<KitWorld>();int climate=world?world.Outfit:0;
        string outfit=KuzgunVisual.Select(Spawn(),climate,zirhli),clip=Clip??(rol==Role.Nisanci?yatarak?"SniperProne":"SniperIdle":rol==Role.Devriye?"RifleWalk":rol==Role.Komutan?"RelaxedIdle":"RifleIdle");
        string key=outfit+climate+clip;if(key==shown)return;
        KitGen.Clear(transform);shown=key;
        var prefab=Resources.Load<KuzgunVisual>(KuzgunVisual.Library+outfit);if(!prefab||!prefab.animator)return;       // the gizmo stands in until the characters are set up
        var look=Instantiate(prefab,transform,false);look.name="~asker";look.transform.localPosition=Vector3.zero;look.transform.localRotation=Quaternion.identity;
        look.Dress(climate);
        var take=Find(prefab,clip);if(take)take.SampleAnimation(look.animator.gameObject,take.length*.3f);
        KitTool.Give(prefab,look,Clip);
        KitGen.Mark(look.gameObject);
    }
    static AnimationClip[] tasks;
    public static AnimationClip[] Tasks{get{if(tasks==null||tasks.Length==0||!tasks[0])tasks=Array.FindAll(Resources.LoadAll<AnimationClip>("Kit/Tasks"),c=>!c.name.StartsWith("__preview"));return tasks;}}
    static AnimationClip Find(KuzgunVisual look,string key)
    {
        foreach(var c in look.clips)if(c&&KuzgunMixer.Key(c)==key)return c;
        foreach(var c in Tasks)if(c&&KuzgunMixer.Key(c)==key)return c;
        return null;
    }
    void OnEnable(){shown="";KitSolver.Touch();}
    void OnValidate()=>KitSolver.Touch();
    void OnDrawGizmos()
    {
        var p=transform.position;Gizmos.color=rol==Role.Komutan?new Color(1,.3f,.25f):rol==Role.Nisanci?new Color(.8f,.45f,1):rol==Role.Gorevli?new Color(.4f,.8f,1):new Color(1,.65f,.2f);
        Gizmos.DrawLine(p+Vector3.up*2.05f,p+Vector3.up*2.5f);Gizmos.DrawWireSphere(p+Vector3.up*2.6f,.1f);
        if(transform.childCount==0)Gizmos.DrawWireCube(p+Vector3.up*.9f,new Vector3(.5f,1.8f,.4f));
        if(rol!=Role.Devriye&&rol!=Role.Komutan)return;
        var last=p;foreach(var r in rota){var q=Stop(r);Gizmos.DrawLine(last+Vector3.up*.3f,q+Vector3.up*.3f);last=q;}
        if(rota.Count>1)Gizmos.DrawLine(last+Vector3.up*.3f,p+Vector3.up*.3f);
    }
}
