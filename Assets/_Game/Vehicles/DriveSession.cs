using System.Collections.Generic;
using UnityEngine;
using Operations;
using Roaming;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Process possession before the gun and objective input. Keep the same camera/listener,
// player transform (AI, mission, fog and streaming anchor), health and inventory.
[DefaultExecutionOrder(-140)]
public sealed class DriveSession : MonoBehaviour
{
    public static DriveSession Current{get;private set;}
    public static bool Driving=>Current && Current.car;
    public static bool Used=>Driving||Current && Current.usedFrame==Time.frameCount;
    public static int FuelSetting=>Mathf.Clamp(PlayerPrefs.GetInt("Drive.StartPercent",75),0,100);
    public static string FuelLabel=>FuelSetting==0?"YAKIT   /   KAPALI":"YAKIT   /   %"+FuelSetting;
    public readonly List<DriveCar> fleet=new();
    public readonly List<Vector3> pumps=new();
    Land w;
    FixedControllerPro player;
    Rigidbody body;
    SniperGunNew gun;
    Camera cam;
    CameraRecoil recoil;
    Canvas normalHud;
    DriveHud hud;
    DriveCar car;
    readonly List<Renderer> hidden=new();
    bool hadGun,hadRecoil,hadHud,collisions,kinematic;
    Vector3 oldPosition,seatStart,exit,originalLocal;
    Quaternion oldRotation,originalRot;
    float oldFov,near,transition,lookYaw,lookPitch,orbit;
    int mode=1,usedFrame=-1,repairs=1,cans=1;
    bool entering,leaving,reverse;
    float noticeEnd;
    string message;
    readonly RaycastHit[] hits=new RaycastHit[32];

    public static void Create(Transform host,Land land,FixedControllerPro controller)
    {
        if(!controller||!controller.playerCamera||land.cfg.version<2)return;
        var root=new GameObject("Motor pool");
        root.transform.SetParent(host,false);
        var session=root.AddComponent<DriveSession>();Current=session;
        session.w=land;session.player=controller;session.cam=controller.playerCamera;
        session.body=controller.GetComponent<Rigidbody>();
        session.recoil=session.cam.GetComponent<CameraRecoil>();
        session.Spawn();
        session.hud=DriveHud.Create(session,land);
    }
    void Spawn()
    {
        var climate=FindAnyObjectByType<LivingClimate>();
        var plans=Parking.Plan(w);
        Physics.SyncTransforms();
        foreach(var slot in plans)
        {
            var spec=Spec.All[slot.model];
            var prefab=Resources.Load<DriveCar>("Drive/Built/"+spec.key);
            if(!prefab){Debug.LogWarning("Tools > Sniper Game > Setup Vehicles / "+spec.key);continue;}
            Vector3 pos=new Vector3(slot.x,w.Surface(slot.x,slot.z),slot.z);
            var rot=Quaternion.Euler(0,slot.heading,0);
            if(!Physics.Raycast(pos+Vector3.up*2.4f,Vector3.down,out var ground,3,~0,QueryTriggerInteraction.Ignore)
                || Mathf.Abs(ground.point.y-pos.y)>.22f||ground.normal.y<.94f)continue;
            if(Physics.CheckBox(pos+Vector3.up*1.33f,spec.compact?new Vector3(.66f,.92f,1.25f):new Vector3(1.22f,.99f,2.66f),rot,~0,QueryTriggerInteraction.Ignore))continue;
            var v=Instantiate(prefab,ground.point+Vector3.up*.049f,rot,transform);
            v.Place(w,climate,FuelSetting);fleet.Add(v);
        }
        foreach(var plot in w.buildings)if(w.House(plot)=="Pump")pumps.Add(OperationTerrain.Point(w,plot.cell)-Vector3.forward*5);
        // Guarantee a supply stop even if the seed has no filling station.
        if(pumps.Count==0)
        {
            var point=OperationTerrain.Point(w,w.towns[0].cell)+new Vector3(-4.7f,0,4.7f);
            point.y=w.Surface(point.x,point.z);
            var service=Resources.Load<GameObject>("Drive/Built/Service");
            if(service && !Physics.CheckBox(point+Vector3.up*1.16f,new Vector3(.53f,.96f,.53f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {Instantiate(service,point,Quaternion.identity,transform);pumps.Add(point);}
        }
    }
    void Start()
    {
        gun=FindAnyObjectByType<SniperGunNew>();
    }
    bool CanUse(Vector3 p)
    {
        if(player.IsScoped||player.IsAiming||player.isControllingBullet||gun&&gun.IsReloading||BulletCamera.Instance&&BulletCamera.Instance.IsActive)return false;
        if(MissionManager.Instance)
            foreach(var o in MissionManager.Instance.Objectives)
                if(o is OperationObjective op && op.WantsInteraction(p))return false;
        return true;
    }
    void Enter(DriveCar target)
    {
        car=target;usedFrame=Time.frameCount;
        if(!gun)gun=FindAnyObjectByType<SniperGunNew>();
        hadGun=gun&&gun.enabled;hadRecoil=recoil&&recoil.enabled;
        if(!normalHud){var h=FindAnyObjectByType<GameHUD>();if(h)normalHud=h.GetComponent<Canvas>();}
        hadHud=normalHud&&normalHud.enabled;
        if(hadHud)normalHud.enabled=false;
        oldFov=cam.fieldOfView;near=cam.nearClipPlane;
        oldPosition=cam.transform.position;oldRotation=cam.transform.rotation;
        originalLocal=cam.transform.localPosition;originalRot=cam.transform.localRotation;
        seatStart=player.transform.position;
        if(hadGun)
        {
            gun.enabled=false;
            if(gun.crosshairScript)gun.crosshairScript.SetVisibility(false);
            Conceal(gun.transform);
        }
        if(player.weapon)Conceal(player.weapon);
        foreach(var rig in FindObjectsByType<ArsenalRig>(FindObjectsSortMode.None))Conceal(rig.transform);
        if(hadRecoil)recoil.enabled=false;
        player.enabled=false;collisions=body.detectCollisions;kinematic=body.isKinematic;
        body.detectCollisions=false;body.isKinematic=true;
        entering=true;transition=0;lookYaw=lookPitch=orbit=0;
        car.Occupy(true);car.handbrake=true;car.effects.Play("Door");
    }
    void Conceal(Transform root)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            if(!r.forceRenderingOff){hidden.Add(r);r.forceRenderingOff=true;}
    }
    void Restore(bool teleport)
    {
        if(!car)return;
        car.doorAngle=0;
        if(car.door)car.door.localRotation=Quaternion.identity;
        if(car.window)car.window.localRotation=Quaternion.identity;
        car.Occupy(false);
        if(body){body.isKinematic=kinematic;body.detectCollisions=collisions;}
        if(cam)
        {
            cam.nearClipPlane=near;cam.fieldOfView=oldFov;
            if(cam.transform!=player.cameraRoot)cam.transform.SetLocalPositionAndRotation(originalLocal,originalRot);
        }
        if(player){if(teleport)player.Teleport(exit,car.transform.eulerAngles.y);player.enabled=true;}
        if(hadGun&&gun){gun.enabled=true;if(gun.crosshairScript)gun.crosshairScript.SetVisibility(true);}
        if(hadRecoil&&recoil)recoil.enabled=true;
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        hidden.Clear();
        if(hadHud&&normalHud)normalHud.enabled=true;
        car=null;entering=leaving=false;usedFrame=Time.frameCount;
    }
    bool ExitPoint(out Vector3 point)
    {
        var c=player.GetComponent<CapsuleCollider>();var scale=player.transform.lossyScale;
        float radius=Mathf.Max(.32f,c.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z)))+.048f;
        float height=Mathf.Max(1.9f,c.height*Mathf.Abs(scale.y))+.1f;
        var yaw=Quaternion.Euler(0,car.transform.eulerAngles.y,0);
        Vector3 center=car.transform.position;
        for(int test=0;test<8;test++)
        {
            float side=test%2==0?-1:1;
            var offset=new Vector3((car.Data.compact?1.38f:2.09f)*side,0,test<2?0:test<4?1.21f:test<6?-1.24f:0);
            if(test>=6)offset=Vector3.forward*side*(car.Data.compact?2.09f:3.52f);
            Vector3 q=center+yaw*offset;
            if(Mathf.Max(Mathf.Abs(q.x),Mathf.Abs(q.z))>w.cfg.Size*.5f-.8f)continue;
            if(!Physics.Raycast(q+Vector3.up*1.48f,Vector3.down,out var hit,2.89f,~0,QueryTriggerInteraction.Ignore)||
              hit.normal.y<.77f||hit.rigidbody||Mathf.Abs(hit.point.y-w.Surface(q.x,q.z))>.29f||Spec.Ground(w,q.x,q.z,0,0)==Road.Water)continue;
            var foot=hit.point+Vector3.up*.103f;
            if(Physics.CheckCapsule(foot+Vector3.up*radius,foot+Vector3.up*(height-radius),radius,~0,QueryTriggerInteraction.Ignore))continue;
            if(Blocked(center+Vector3.up*1.14f,foot+Vector3.up,.27f,out _))continue;
            point=foot;return true;
        }
        point=default;return false;
    }
    bool Blocked(Vector3 origin,Vector3 target,float radius,out float allowed)
    {
        Vector3 dir=target-origin;allowed=dir.magnitude;if(allowed<.01f)return false;
        int n=Physics.SphereCastNonAlloc(origin,radius,dir.normalized,hits,allowed,~0,QueryTriggerInteraction.Ignore);
        bool result=false;
        for(int i=0;i<n;i++)if(hits[i].rigidbody!=car.body && hits[i].rigidbody!=body)
        {result=true;allowed=Mathf.Min(allowed,Mathf.Max(.02f,hits[i].distance-.084f));}
        return result;
    }
    void Notice(string text){message=text;noticeEnd=Time.time+2.2f;}
    bool Station(Vector3 p)
    {
        foreach(var s in pumps)if((s-p).sqrMagnitude<81)return true;
        return false;
    }
    void Service(DriveCar v,bool fix,bool fill)
    {
        if(!fix&&!fill)return;
        if(v.Kph>1){Notice("Önce dur");return;}
        bool stop=Station(v.transform.position);
        if(fill&&(!v.fuelOn||v.Fuel>=99.99f)){Notice("Yakıt gerekmiyor");return;}
        if(!stop && (fix?repairs:cans)==0){Notice("Servis noktasına git");return;}
        if(!stop){if(fix)repairs--;else cans--;}
        v.Service(fix,fill);Notice(fix?"Tamir tamamlandı":"Depo doldu");
    }
    void Update()
    {
        if(!player||!cam)return;
        bool paused=GameTime.Paused||Time.timeScale==0||MissionManager.Instance&&!MissionManager.Instance.IsPlaying;
        hud.gameObject.SetActive(!paused);
        if(paused)return;
        bool use=Input.GetKeyDown(KeyCode.E),fix=Input.GetKeyDown(KeyCode.T),fill=Input.GetKeyDown(KeyCode.G);
#if ENABLE_INPUT_SYSTEM
        var pad=Gamepad.current;
        if(pad!=null){use|=pad.buttonWest.wasPressedThisFrame;fix|=pad.dpad.left.wasPressedThisFrame;fill|=pad.dpad.right.wasPressedThisFrame;}
#endif
        if(!car)
        {
            DriveCar best=null;float d=3.2f;
            foreach(var v in fleet)
            {
                float gap=Vector3.Distance(v.seat.position,player.transform.position);
                if(gap<d){best=v;d=gap;}
            }
            if(!CanUse(player.transform.position))best=null;
            if(best && Physics.Linecast(cam.transform.position,best.seat.position,out var hit,~0,QueryTriggerInteraction.Ignore)&&hit.rigidbody!=best.body && hit.rigidbody!=body)best=null;
            hud.Show(null,best,Time.time<noticeEnd?message:null,repairs,cans,false);
            if(best)
            {
                Service(best,fix,fill);
                if(use)Enter(best);
            }
            return;
        }
        if(entering||leaving)
        {
            transition=Mathf.Min(1,transition+Time.deltaTime/.94f);
            car.doorAngle=Mathf.Sin(transition*Mathf.PI)*73;
            if(transition>=1)
            {
                car.effects.Play("Door");
                if(leaving)
                {
                    if(ExitPoint(out exit)){Restore(true);return;}
                    Notice("Çıkış kapandı");leaving=false;
                }
                else{entering=false;car.Ignite(true);}
            }
        }
        else if(use)
        {
            if(car.Kph>1.25f){Notice("İnmek için dur");}
            else if(!ExitPoint(out exit))Notice("Güvenli çıkış yok");
            else
            {
                leaving=true;car.effects.Play("Door");car.throttle=car.turn=0;car.handbrake=true;
                transition=0;oldPosition=cam.transform.position;oldRotation=cam.transform.rotation;
            }
        }
        if(!entering&&!leaving)
        {
            bool view=Input.GetKeyDown(KeyCode.V),lights=Input.GetKeyDown(KeyCode.F),ignition=Input.GetKeyDown(KeyCode.I);
            bool horn=Input.GetKey(KeyCode.H),manual=Input.GetKeyDown(KeyCode.J);
            bool up=Input.GetKeyDown(KeyCode.R),down=Input.GetKeyDown(KeyCode.Q);
            reverse=Input.GetKey(KeyCode.C);car.handbrake=Input.GetKey(KeyCode.Space);
            float steer=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float gas=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            Vector2 look=new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"))*2.6f;
#if ENABLE_INPUT_SYSTEM
            if(pad!=null)
            {
                if(steer==0)steer=pad.leftStick.x.ReadValue();
                if(gas==0)gas=pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue();
                look+=Vector2.Scale(pad.rightStick.ReadValue(),new Vector2(1,-1))*Time.deltaTime*122;
                car.handbrake|=pad.buttonSouth.isPressed;view|=pad.buttonNorth.wasPressedThisFrame;
                ignition|=pad.buttonEast.wasPressedThisFrame;lights|=pad.dpad.up.wasPressedThisFrame;
                reverse|=pad.rightStickButton.isPressed;horn|=pad.leftStickButton.isPressed;
                manual|=pad.dpad.down.wasPressedThisFrame;up|=pad.rightShoulder.wasPressedThisFrame;down|=pad.leftShoulder.wasPressedThisFrame;
            }
#endif
            if(view){mode=(mode+1)%4;lookYaw=lookPitch=orbit=0;}
            if(ignition)car.Ignite(!car.engine);
            if(lights)car.headlights=!car.headlights;
            if(manual)car.manual=!car.manual;
            if(car.manual&&up)car.ChangeGear(car.Gear<0?1:car.Gear+1);
            if(car.manual&&down)car.ChangeGear(car.Gear==1?-1:car.Gear-1);
            car.effects.Horn(horn);car.throttle=gas;car.turn=steer;
            Service(car,fix,fill);
            lookYaw+=look.x;lookPitch=Mathf.Clamp(lookPitch+look.y,-33,51);
            if(mode==0)lookYaw=Mathf.Clamp(lookYaw,-105,105);
        }
        hud.Show(car,null,Time.time<noticeEnd?message:null,repairs,cans,Station(car.transform.position));
    }
    void LateUpdate()
    {
        if(!car||!cam||GameTime.Paused||MissionManager.Instance&&!MissionManager.Instance.IsPlaying)return;
        float f=Mathf.SmoothStep(0,1,transition);
        Vector3 anchor=car.seat.position;
        player.transform.position=entering?Vector3.Lerp(seatStart,anchor,f):leaving?Vector3.Lerp(anchor,exit+Vector3.up,f):anchor;
        bool first=mode==0&&!reverse;
        car.effects.Cockpit(first&&!entering&&!leaving);
        car.rider.Pose(car,(!first||entering||leaving)&&mode!=2,entering?f:leaving?1-f:1);
        var tr=car.transform;
        float speed=car.Kph/car.Data.max;
        Vector3 pos;Quaternion rot;
        if((first||mode==2)&&!reverse)
        {
            float bounce=.008f*Mathf.Sin(Time.time*14)*speed;
            pos=(first?car.cab:car.nose).position+tr.up*bounce;
            rot=tr.rotation*Quaternion.Euler(lookPitch+(car.braking?2:-car.throttle*.84f),lookYaw,-car.Steer*.029f);
        }
        else
        {
            if(mode==3)orbit+=Time.deltaTime*19;
            float yaw=tr.eulerAngles.y+lookYaw+orbit+(reverse?180:0);
            var aim=anchor+Vector3.up*.12f;
            var back=Quaternion.Euler(Mathf.Clamp(14+lookPitch,-5,66),yaw,0)*Vector3.back;
            float length=(car.Data.compact?4.36f:6.31f)+(mode==3?2.69f:0)+speed*2;
            pos=Vector3.Lerp(cam.transform.position,aim+back*length,1-Mathf.Exp(-Time.deltaTime*9));
            if(entering)pos=aim+back*length;
            if(Blocked(aim,pos,.236f,out float safe))pos=aim+(pos-aim).normalized*safe;
            rot=Quaternion.LookRotation((aim-pos).normalized,Vector3.up);
        }
        if(entering||leaving)
        {
            pos=Vector3.Lerp(oldPosition,leaving?exit+Vector3.up*1.66f:pos,f);
            rot=Quaternion.Slerp(oldRotation,leaving?Quaternion.Euler(0,tr.eulerAngles.y,0):rot,f);
            if(Blocked(anchor,pos,.12f,out float free))pos=anchor+(pos-anchor).normalized*free;
        }
        cam.transform.SetPositionAndRotation(pos,rot);
        cam.nearClipPlane=.048f;cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,(first?75:62)+speed*11,Time.deltaTime*6);
    }
    void OnDisable()
    {
        if(car && player && cam)Restore(false);
        if(Current==this)Current=null;
        if(hud)Destroy(hud.gameObject);
    }
}
