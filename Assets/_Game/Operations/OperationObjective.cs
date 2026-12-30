using System.Collections.Generic;
using UnityEngine;
using Operations;

public sealed class OperationObjective : Objective
{
    Land w;
    FixedControllerPro player;
    Side? side;
    Vector3 point;
    float timer;
    readonly HashSet<int> visited=new();
    OperationCivilian source;
    bool rescued;
    static readonly string[] Names={"Alarm yok","Süre","Hasar alma","Arşiv belgesini al","Tüm yerleşimleri keşfet","Dürbünle en az bir atış yap","Sivili hayatta tut","Koleksiyon sandığını bul"};
    public override bool IsConstraint => side==Side.Unhurt || side==Side.Civilian;
    public override string DefaultDescription => side.HasValue?Names[(int)side.Value]:w==null?"Operasyon":w.job switch
    {
        Job.Hold=>"Mevziden 24 m ayrılmadan savun",
        Job.Protect=>"Kaynağa yaklaş ve 45 sn koru",
        Job.Rescue=>rescued?"Siville tahliye noktasına git":"Rehineye yaklaş ve E tuşuna bas",
        Job.Photo=>"İşareti dürbünde ortala ve E ile fotoğraf çek",
        Job.Documents=>"Arşiv binasına gir ve E ile belgeyi al",
        _=>OperationSession.Jobs[(int)w.job]
    };
    public override string Progress
    {
        get
        {
            if(!player||IsConstraint||side==Side.Equipment)return "";
            if(side==Side.Explore)return visited.Count+"/"+w.towns.Count;
            if(timer>0)return Mathf.CeilToInt(timer)+" sn";
            return Mathf.RoundToInt(Vector3.Distance(player.transform.position,point))+" m";
        }
    }

    public void Configure(Land world,FixedControllerPro user,Side? extra,OperationObjective main)
    {
        w=world;player=user;side=extra;
        int i=side==Side.Cache?w.cache:side==Side.Paper?w.document:w.goal;
        point=OperationTerrain.Point(w,i);
        if(IsConstraint || side==Side.Equipment || side==Side.Explore)
        {
            if(main)source=main.source;
            return;
        }
        if(!side.HasValue && (w.job==Job.Rescue||w.job==Job.Protect))
        {
            var go=new GameObject("Civilian");
            go.transform.position=point;
            source=go.AddComponent<OperationCivilian>();
            var model=ModelLibrary.Spawn("Characters/Suit_Male",point,180,1.8f,ModelLibrary.Fit.Height,go.transform,false);
            if(model)source.Animate(model);
            var collider=go.AddComponent<CapsuleCollider>();
            collider.radius=.33f;collider.height=1.8f;collider.center=Vector3.up*.9f;
        }
        if(i==w.cache || !side.HasValue && w.job==Job.Intel)
            new WorldKit(transform,(int)w.cfg.seed).Crate(point,1,OperationTerrain.Hex("947447"));
        if(i!=w.document)
        {
            var signal=new GameObject("Signal").AddComponent<TextMesh>();
            signal.transform.position=point+Vector3.up*3;
            signal.text=DefaultDescription; signal.anchor=TextAnchor.MiddleCenter;
            signal.fontSize=52;signal.characterSize=.065f;signal.color=optional?Color.white:UIKit.Gold;
            marker=signal;
        }
        if(!side.HasValue && w.job==Job.Hold)timer=60+w.cfg.v[10]*15;
    }
    public Vector3 DriveTarget=>point;
    public bool WantsInteraction(Vector3 p)=>State==Status.Active && !IsConstraint && Vector3.Distance(p,point)<3 &&
        (side==Side.Paper || side==Side.Cache || !side.HasValue &&
        (w.job==Job.Rescue&&!rescued||w.job==Job.Intel||w.job==Job.Recover||w.job==Job.Documents));
    TextMesh marker;
    public void Mark(List<(Vector3 point,float radius,string name)> zones)
    {
        if(side==Side.Explore)foreach(var t in w.towns)zones.Add((OperationTerrain.Point(w,t.cell),12,"KEŞİF"));
        else if(!IsConstraint && side!=Side.Equipment)zones.Add((point,5,DefaultDescription));
    }
    public override void Begin(MissionManager m)
    {
        base.Begin(m);
        if(side==Side.Unhurt)GameEvents.PlayerDamaged+=Damaged;
        if(side==Side.Equipment)GameEvents.ShotFired+=Shot;
    }
    void OnDestroy(){GameEvents.PlayerDamaged-=Damaged;GameEvents.ShotFired-=Shot;}
    void Damaged(float amount,Vector3 from){if(amount>0)Fail();}
    void Shot(Vector3 at){if(player && player.IsScoped)Complete();}
    public override void Tick(float dt)
    {
        if(State!=Status.Active || !player)return;
        if(source && source.dead){Fail();return;}
        if(IsConstraint||side==Side.Equipment)return;
        Vector3 pos=player.transform.position;
        float d=Vector3.Distance(pos,point);
        if(marker && player.playerCamera)
        {
            marker.transform.rotation=player.playerCamera.transform.rotation;
            marker.characterSize=Mathf.Clamp(d*.001f,.04f,.36f);
        }
        if(side==Side.Explore)
        {
            foreach(var t in w.towns) if(Vector3.Distance(pos,OperationTerrain.Point(w,t.cell))<12) visited.Add(t.cell);
            if(visited.Count==w.towns.Count)Complete();
            return;
        }
        bool use=!DriveSession.Used && d<3 && Input.GetKeyDown(KeyCode.E);
        if(side.HasValue) {if(use){Complete();if(marker)marker.gameObject.SetActive(false);}return;}
        switch(w.job)
        {
            case Job.Hold:
                if(d<24)timer-=dt;else timer=60+w.cfg.v[10]*15;
                if(timer<=0)Complete();
                break;
            case Job.Protect:
                if(d<10 && timer<=0)
                {
                    timer=45;
                    foreach(var brain in SoldierBrain.All) if(brain)brain.BeginAssault(point,pos);
                }
                if(timer>0)
                {
                    foreach(var brain in SoldierBrain.All)
                        if(brain && Vector3.Distance(brain.transform.position,point)<5)source.TakeDamage(dt*18);
                    if(source.dead)Fail();else if((timer-=dt)<=0)Complete();
                }
                break;
            case Job.Rescue:
                if(use && !rescued)
                {
                    rescued=true;source.Follow(player.transform,point);point=OperationTerrain.Point(w,w.exit);
                    if(marker){marker.text="Sivili tahliyeye götür";marker.transform.position=point+Vector3.up*3;}
                }
                if(rescued && d<5 && Vector3.Distance(source.transform.position,point)<8)Complete();
                break;
            case Job.Photo:
                var cam=player.playerCamera;
                if(cam && player.IsScoped && Input.GetKeyDown(KeyCode.E))
                {
                    var dir=point+Vector3.up-cam.transform.position;
                    if(Vector3.Angle(cam.transform.forward,dir)<cam.fieldOfView*.35f &&
                        !Physics.Raycast(cam.transform.position,dir.normalized,dir.magnitude-.5f,~(1<<2),QueryTriggerInteraction.Ignore))Complete();
                }
                break;
            case Job.Reach: if(d<5)Complete();break;
            default: if(use && (w.job!=Job.Documents || d<2.6f))Complete();break;
        }
        if(marker && State==Status.Completed)marker.gameObject.SetActive(false);
    }
}
