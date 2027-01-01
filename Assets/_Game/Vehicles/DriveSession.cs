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
    /// <summary>The vehicle the player sits in, or null.</summary>
    public static DriveCar Car=>Current?Current.car:null;
    public static bool MapShown=>Driving&&Current.hud&&Current.hud.MapShown;
    public static bool Used=>Driving||Current && Current.usedFrame==Time.frameCount;
    public static int FuelSetting=>Mathf.Clamp(PlayerPrefs.GetInt("Drive.StartPercent",75),0,100);
    public static string FuelLabel=>FuelSetting==0?"YAKIT   /   KAPALI":"YAKIT   /   %"+FuelSetting;
    public readonly List<DriveCar> fleet=new();
    public readonly List<Vector3> pumps=new();
    DriveField field;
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
    bool entering,leaving,reverse,doorShut;
    float noticeEnd,scan,shake,shot;
    string message;
    Vector3 head,headSpeed,lastVelocity,trackPoint,smoothAim,lastAnchor;
    Vector2 lookLeft;                   // mouse movement not yet shown
    float chaseLag,cabinLag,lastYaw,lookIdle,boom;
    readonly List<Transform> supplies=new();
    int shotIndex;
    const float FarDistance=130;
    readonly RaycastHit[] hits=new RaycastHit[32];

    public static void Create(Transform host,Land land,FixedControllerPro controller)
    {
        if(land.cfg.version<2)return;
        var session=Open(host,new OperationField(land,FindAnyObjectByType<LivingClimate>()),controller);if(!session)return;
        session.Spawn(land);session.Ready();
    }
    /// <summary>A motor pool without vehicles. The caller adds them with Add, Pump and Item and then calls Ready.</summary>
    public static DriveSession Open(Transform host,DriveField ground,FixedControllerPro controller)
    {
        if(!controller||!controller.playerCamera)return null;
        var root=new GameObject("Motor pool");
        root.transform.SetParent(host,false);
        var session=root.AddComponent<DriveSession>();Current=session;
        session.field=ground;session.player=controller;session.cam=controller.playerCamera;
        session.body=controller.GetComponent<Rigidbody>();
        session.recoil=session.cam.GetComponent<CameraRecoil>();
        return session;
    }
    public void Ready(){hud=DriveHud.Create(this,field);}
    public static DriveCar Model(int model)=>Resources.Load<DriveCar>("Drive/Built/"+Spec.All[model].key);
    public DriveCar Add(int model,Vector3 ground,Quaternion turn,int fuel,float health=100)
    {
        var prefab=Model(model);
        if(!prefab){Debug.LogWarning("Tools > Sniper Game > Setup Vehicles / "+Spec.All[model].key);return null;}
        var v=Instantiate(prefab,ground+Vector3.up*.049f,turn,transform);
        v.Place(field,fuel,health);fleet.Add(v);return v;
    }
    /// <summary>Fuel and repair point.</summary>
    public void Pump(Vector3 at,Quaternion turn)
    {
        var service=Resources.Load<GameObject>("Drive/Built/Service");
        if(service)Instantiate(service,at,turn,transform);
        pumps.Add(at);
    }
    public void Item(Vector3 at,Quaternion turn,bool can)
    {
        var prefab=Resources.Load<GameObject>("Drive/Built/"+(can?"Can":"Kit"));if(!prefab)return;
        var item=Instantiate(prefab,at,turn,transform);item.name=can?"Can":"Kit";supplies.Add(item.transform);
    }
    void Spawn(Land w)
    {
        var plans=Parking.Plan(w);
        Physics.SyncTransforms();
        foreach(var slot in plans)
        {
            var spec=Spec.All[slot.model];
            Vector3 pos=new Vector3(slot.x,w.Surface(slot.x,slot.z),slot.z);
            var rot=Quaternion.Euler(0,slot.heading,0);
            if(!Physics.Raycast(pos+Vector3.up*2.4f,Vector3.down,out var ground,3,~0,QueryTriggerInteraction.Ignore)
                || Mathf.Abs(ground.point.y-pos.y)>.22f||ground.normal.y<.94f)continue;
            if(Physics.CheckBox(pos+Vector3.up*1.33f,spec.compact?new Vector3(.66f,.92f,1.25f):new Vector3(1.22f,.99f,2.66f),rot,~0,QueryTriggerInteraction.Ignore))continue;
            Add(slot.model,ground.point,rot,FuelSetting);
        }
        foreach(var plot in w.buildings)if(w.House(plot)=="Pump")pumps.Add(OperationTerrain.Point(w,plot.cell)-Vector3.forward*5);
        // Portable cans and repair kits wait at supply points; both are also carried from the start.
        Supplies();
        // Guarantee a supply stop even if the seed has no filling station.
        if(pumps.Count==0)
        {
            var point=OperationTerrain.Point(w,w.towns[0].cell)+new Vector3(-4.7f,0,4.7f);
            point.y=w.Surface(point.x,point.z);
            if(Resources.Load<GameObject>("Drive/Built/Service") && !Physics.CheckBox(point+Vector3.up*1.16f,new Vector3(.53f,.96f,.53f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {Pump(point,Quaternion.identity);Supplies();}
        }
    }
    void Supplies()
    {
        for(int j=0;j<pumps.Count&&supplies.Count<6;j++)for(int k=0;k<2;k++)
        {
            var p=pumps[j]+new Vector3(k==0?1.15f:1.65f,0,.35f);
            if(!Physics.Raycast(p+Vector3.up*1.2f,Vector3.down,out var hit,2.4f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.9f||hit.rigidbody)continue;
            Item(hit.point,Quaternion.Euler(0,k*37+j*50,0),k==0);
        }
    }
    /// <summary>Camera impulse in metres per second.</summary>
    public void Shake(float amount){shake=Mathf.Clamp01(shake+amount*.5f);headSpeed+=Random.insideUnitSphere*Mathf.Min(1.1f,amount);}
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
        entering=true;transition=0;lookYaw=lookPitch=orbit=0;doorShut=false;
        head=headSpeed=Vector3.zero;shake=0;lastVelocity=Vector3.zero;shot=0;
        lookLeft=Vector2.zero;chaseLag=cabinLag=lookIdle=boom=0;lastYaw=target.transform.eulerAngles.y;lastAnchor=smoothAim=target.seat.position;
        car.Occupy(true);car.handbrake=true;
        car.rig.Door(true);if(!car.Data.compact)car.effects.Play("Door",.7f);
    }
    void Conceal(Transform root)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            if(!r.forceRenderingOff){hidden.Add(r);r.forceRenderingOff=true;}
    }
    void Restore(bool teleport)
    {
        if(!car)return;
        car.rig.Door(false);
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
            var off=q-field.Centre;if(Mathf.Max(Mathf.Abs(off.x),Mathf.Abs(off.z))>field.Size*.5f-.8f)continue;
            if(!Physics.Raycast(q+Vector3.up*1.48f,Vector3.down,out var hit,2.89f,~0,QueryTriggerInteraction.Ignore)||
              hit.normal.y<.77f||hit.rigidbody||Mathf.Abs(hit.point.y-field.Height(hit.point))>.29f||field.Ground(hit.point,0,0)==Road.Water)continue;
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
    public void Notice(string text){message=text;noticeEnd=Time.time+2.2f;}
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
        if(Time.time>scan)
        {
            scan=Time.time+.5f;
            foreach(var v in fleet)
            {
                float gap=(v.transform.position-player.transform.position).sqrMagnitude;
                // Hysteresis prevents a vehicle at the border from switching every scan.
                if(gap>FarDistance*FarDistance)v.SetFar(true);
                else if(gap<FarDistance*FarDistance*.81f)v.SetFar(false);
            }
        }
        if(!car)
        {
            for(int j=supplies.Count-1;j>=0;j--)if((supplies[j].position-player.transform.position).sqrMagnitude<2.9f)
            {
                bool can=supplies[j].name=="Can";if(can)cans++;else repairs++;
                Notice(can?"Yakıt bidonu alındı":"Tamir kiti alındı");Destroy(supplies[j].gameObject);supplies.RemoveAt(j);
            }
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
            // Cars: door opens, the driver gets in, the door closes, the engine is started. ATV and motorcycle: a leg over the saddle.
            transition=Mathf.Min(1,transition+Time.deltaTime/(car.Data.compact?.95f:1.55f));
            if(!doorShut&&transition>(leaving?.86f:.66f))
            {
                doorShut=true;car.rig.Door(false);
                if(!car.Data.compact)car.effects.Play("Door");
            }
            if(transition>=1)
            {
                if(leaving)
                {
                    if(ExitPoint(out exit)){Restore(true);return;}
                    Notice("Çıkış kapandı");leaving=false;car.rig.Door(false);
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
                leaving=true;doorShut=false;car.rig.Door(true);if(!car.Data.compact)car.effects.Play("Door",.7f);
                car.throttle=car.turn=0;car.handbrake=true;if(car.engine)car.Ignite(false);
                transition=0;oldPosition=cam.transform.position;oldRotation=cam.transform.rotation;
            }
        }
        if(!entering&&!leaving)
        {
            bool view=Input.GetKeyDown(KeyCode.V),lights=Input.GetKeyDown(KeyCode.F),ignition=Input.GetKeyDown(KeyCode.I);
            bool horn=Input.GetKey(KeyCode.H),manual=Input.GetKeyDown(KeyCode.J);
            bool up=Input.GetKeyDown(KeyCode.R),down=Input.GetKeyDown(KeyCode.Q);
            bool pushUpright=false;
            reverse=Input.GetKey(KeyCode.C);car.handbrake=Input.GetKey(KeyCode.Space);
            float steer=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float gas=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            // Own sensitivity; the setting on foot and through the scope is not touched. Mouse movement is a distance, so no deltaTime.
            float sense=GameSettings.VehicleSensitivity,flip=GameSettings.InvertY?1:-1;
            Vector2 look=new Vector2(Input.GetAxisRaw("Mouse X"),flip*Input.GetAxisRaw("Mouse Y"))*sense;
#if ENABLE_INPUT_SYSTEM
            if(pad!=null)
            {
                if(steer==0)steer=pad.leftStick.x.ReadValue();
                if(gas==0)gas=pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue();
                look+=Vector2.Scale(pad.rightStick.ReadValue(),new Vector2(1,flip))*(Time.deltaTime*DriveTuning.View.PadRate*sense);
                car.handbrake|=pad.buttonSouth.isPressed;view|=pad.buttonNorth.wasPressedThisFrame;
                ignition|=pad.buttonEast.wasPressedThisFrame;lights|=pad.dpad.up.wasPressedThisFrame;
                reverse|=pad.rightStickButton.isPressed;horn|=pad.leftStickButton.isPressed;
                pushUpright=pad.startButton.wasPressedThisFrame;
                manual|=pad.dpad.down.wasPressedThisFrame;up|=pad.rightShoulder.wasPressedThisFrame;down|=pad.leftShoulder.wasPressedThisFrame;
            }
#endif
            if(view){mode=(mode+1)%4;lookYaw=lookPitch=orbit=shot=boom=0;lookLeft=Vector2.zero;}
            if(ignition)
            {
                if(!car.engine&&car.Health<=0)Notice("Motor çalışmıyor: tamir gerekli");
                else if(!car.engine&&car.Fuel<=0)Notice("Yakıt bitti: bidon kullan (G)");
                car.Ignite(!car.engine);
            }
            if(lights)car.headlights=!car.headlights;
            if(manual)car.manual=!car.manual;
            if(car.manual&&up)car.ChangeGear(car.Gear<0?1:car.Gear+1);
            if(car.manual&&down)car.ChangeGear(car.Gear==1?-1:car.Gear-1);
            car.effects.Horn(horn);car.throttle=gas;car.turn=steer;
            if(car.Upturned&&Input.GetKeyDown(KeyCode.U)||pushUpright&&car.Upturned){car.Upright();Notice("Araç düzeltildi");}
            Service(car,fix,fill);
            lookIdle=look.sqrMagnitude>1e-6f?0:lookIdle+Time.deltaTime;
            lookLeft+=look;
            var shown=lookLeft*(1-Mathf.Exp(-DriveTuning.View.MouseSmooth*Time.deltaTime));lookLeft-=shown;
            lookYaw+=shown.x;lookPitch=Mathf.Clamp(lookPitch+shown.y,-33,51);
            if(mode==0)lookYaw=Mathf.Clamp(lookYaw,-105,105);
        }
        hud.Show(car,null,Time.time<noticeEnd?message:null,repairs,cans,Station(car.transform.position));
    }
    void LateUpdate()
    {
        if(!car||!cam||GameTime.Paused||MissionManager.Instance&&!MissionManager.Instance.IsPlaying)return;
        float dt=Mathf.Max(.0001f,Time.deltaTime),f=Mathf.SmoothStep(0,1,transition);
        // The body moves between the open door (after .22) and the seat (before .66); compact vehicles use the whole time.
        float sit=car.Data.compact?f:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.72f,transition));
        Vector3 anchor=car.seat.position;
        player.transform.position=entering?Vector3.Lerp(seatStart,anchor,f):leaving?Vector3.Lerp(anchor,exit+Vector3.up,f):anchor;
        bool moving=entering||leaving,first=mode==0&&!reverse;
        car.effects.Cockpit(first&&!moving);
        car.rider.Pose(car,(!first||moving)&&(mode!=2||moving||reverse),entering?sit:leaving?1-sit:1);
        var tr=car.transform;
        float speed=Mathf.Clamp01(car.Kph/car.Data.max);

        // ---- the driver's head: a spring that lags behind braking, cornering, bumps and impacts
        var velocity=car.body.linearVelocity;
        var push=Vector3.ClampMagnitude((velocity-lastVelocity)/dt,26);lastVelocity=velocity;
        if(moving)push=Vector3.zero;
        // Exact solution over the frame: the same sway at 30 and 144 frames per second.
        var sway=-tr.InverseTransformDirection(push)*.17f;
        for(int i=0;i<3;i++){float x=head[i],v=headSpeed[i];Smooth.Spring(ref x,ref v,sway[i],150,16,dt);head[i]=x;headSpeed[i]=v;}
        head=Vector3.ClampMagnitude(head,.055f);
        // The view turns with the car, but softly: it trails by a few degrees and never more than the limit.
        float heading=tr.eulerAngles.y;
        chaseLag=Smooth.Trail(chaseLag,lastYaw,heading,DriveTuning.View.ChaseFollow,DriveTuning.View.ChaseMaxLag,dt);
        cabinLag=Smooth.Trail(cabinLag,lastYaw,heading,DriveTuning.View.CabinFollow,DriveTuning.View.CabinMaxLag,dt);
        lastYaw=heading;if(moving)chaseLag=cabinLag=0;
        shake=Mathf.MoveTowards(shake,0,dt*1.8f);
        float rough=(car.Surface==Road.Asphalt?.12f:car.Surface==Road.Rock?1:.55f)*speed+(car.engine&&speed<.01f?.05f:0);
        float noise=Time.time*17;
        var jitter=new Vector3(Mathf.PerlinNoise(noise,1)-.5f,Mathf.PerlinNoise(2,noise)-.5f,0)*(rough*.009f+shake*.05f);

        Vector3 pos;Quaternion rot;float fov;
        if((first||mode==2)&&!reverse)
        {
            smoothAim=anchor+Vector3.up*.22f;boom=0;
            pos=(first?car.cab:car.nose).position+tr.TransformDirection(head*(first?1:.35f)+jitter+(first?car.rig.ViewShift:Vector3.zero));
            // On two wheels the horizon stays calmer than the machine.
            var level=car.Data.bike?Quaternion.Slerp(tr.rotation,Quaternion.LookRotation(tr.forward,Vector3.up),.45f):tr.rotation;
            rot=level*Quaternion.Euler(lookPitch+(first?car.rig.ViewPitch:2)-head.z*42,lookYaw-cabinLag,-head.x*36);
            fov=(first?72:64)+speed*10;
        }
        else
        {
            bool cinema=mode==3&&!reverse&&!moving;
            float size=car.Data.compact?.69f:1;
            // Only the height is softened: bumps disappear, while the car never runs away from the camera.
            float top=anchor.y+.22f;
            smoothAim=new Vector3(anchor.x,moving?top:Smooth.Follow(smoothAim.y,lastAnchor.y+.22f,top,DriveTuning.View.AimFollow,dt),anchor.z);
            var aim=smoothAim;
            fov=60+speed*13;
            if(cinema)
            {
                shot-=dt;
                bool far=(trackPoint-aim).sqrMagnitude>70*70;
                if(shot<=0||shotIndex==1&&far)
                {
                    shotIndex=shot<=0?(shotIndex+1)%3:0;shot=shotIndex==1?9:7.5f;
                    // Roadside tripod: ahead of the vehicle, beside its path, always above the terrain.
                    var ahead=tr.position+Vector3.ProjectOnPlane(tr.forward,Vector3.up).normalized*(9+car.Kph*.35f)+tr.right*(shotIndex%2==0?-4.5f:4.5f);
                    trackPoint=ahead;trackPoint.y=field.Height(ahead)+1.1f;
                    if(Blocked(aim,trackPoint,.25f,out _))shotIndex=0;
                }
                orbit+=dt*16;
                if(shotIndex==1){pos=trackPoint;fov=Mathf.Clamp(520/Mathf.Max(8,(trackPoint-aim).magnitude),16,52);}
                else if(shotIndex==2){pos=tr.TransformPoint(new Vector3(1.75f*size,.55f,2.9f*size));aim=tr.TransformPoint(new Vector3(0,.8f,-.6f));fov=48;}
                else pos=aim+Quaternion.Euler(11+7*Mathf.Sin(Time.time*.21f),tr.eulerAngles.y+orbit+lookYaw,0)*Vector3.back*(7.4f*size);
            }
            else
            {
                float yaw=heading-chaseLag+lookYaw+(reverse?180:0);
                // Mouse look is free; the camera returns behind the vehicle only while driving and not looking around.
                if(!moving&&car.Kph>DriveTuning.View.ReturnKph&&lookIdle>DriveTuning.View.IdleBeforeReturn)
                    lookYaw=Mathf.DeltaAngle(0,lookYaw)*Mathf.Exp(-dt*DriveTuning.View.ReturnRate*Mathf.Clamp01(.3f+speed*2));
                var back=Quaternion.Euler(Mathf.Clamp(13+lookPitch,-5,66),yaw,0)*Vector3.back;
                float length=6.2f*size+speed*1.9f;
                // Shortens at once in front of a wall and grows back gently.
                boom=boom<=0||moving?length:Mathf.Min(length,boom+(length-boom)*(1-Mathf.Exp(-dt*DriveTuning.View.BoomOut)));
                pos=aim+back*boom;
            }
            if(Blocked(aim,pos,.236f,out float safe)){pos=aim+(pos-aim).normalized*safe;if(!cinema)boom=Mathf.Max(.1f,safe);}
            float floor=field.Height(pos)+.3f;if(pos.y<floor)pos.y=floor;
            pos+=cam.transform.TransformDirection(jitter)*1.5f;
            var sight=aim-pos;rot=Quaternion.LookRotation(sight.sqrMagnitude>.001f?sight.normalized:tr.forward,Vector3.up);
        }
        if(moving)
        {
            var from=oldPosition;var target=leaving?exit+Vector3.up*1.66f:pos;
            if(leaving&&mode!=0)from=pos;
            float k=mode==0||leaving?sit:f;
            pos=Vector3.Lerp(from,target,k);
            // Through the door opening rather than through the pillar.
            if(!car.Data.compact&&mode==0)pos+=-tr.right*(.28f*Mathf.Sin(k*Mathf.PI))-tr.up*(.10f*Mathf.Sin(k*Mathf.PI));
            rot=Quaternion.Slerp(oldRotation,leaving?Quaternion.Euler(0,tr.eulerAngles.y,0):rot,k);
            if(Blocked(anchor,pos,.12f,out float free))pos=anchor+(pos-anchor).normalized*free;
            fov=Mathf.Lerp(cam.fieldOfView,leaving?oldFov:fov,k);
        }
        lastAnchor=anchor;
        cam.transform.SetPositionAndRotation(pos,rot);
        cam.nearClipPlane=first||moving?.045f:Mathf.Min(near,.15f);
        cam.fieldOfView=mode==3&&!moving?Mathf.Lerp(cam.fieldOfView,fov,1-Mathf.Exp(-dt*9)):Mathf.Lerp(cam.fieldOfView,fov,1-Mathf.Exp(-dt*6));
        hud.Track(car,cam);
    }
    void OnDisable()
    {
        if(car && player && cam)Restore(false);
        if(Current==this)Current=null;
        if(hud)Destroy(hud.gameObject);
    }
}
