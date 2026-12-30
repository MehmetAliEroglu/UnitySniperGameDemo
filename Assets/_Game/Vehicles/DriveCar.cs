using UnityEngine;
using Operations;
using Roaming;

[RequireComponent(typeof(Rigidbody))]
public sealed class DriveCar : MonoBehaviour, IDamageable, IImpactReceiver
{
    [System.Serializable] public class Corner
    {
        public WheelCollider wheel;
        public Transform visual,strut;
        public bool front,left;
        [System.NonSerialized] public bool flat;
        [System.NonSerialized] public WheelHit hit;
        [System.NonSerialized] public bool contact;
        [System.NonSerialized] public float compression;
    }
    public int model;
    public Transform cab,nose,seat,steering,door,window,shifter,speedNeedle,tach,mirror;
    public Transform[] grips,wipers;
    public Light[] beams;
    public Corner[] wheels;
    public DriveEffects effects;
    public DriveRider rider;
    public Rigidbody body;
    public LODGroup levels;
    public Spec Data=>Spec.All[model];
    public float Health{get;private set;}=100;
    public float Fuel{get;private set;}
    public float RPM{get;private set;}
    public float Kph=>body.linearVelocity.magnitude*3.6f;
    public float Forward=>Vector3.Dot(transform.forward,body.linearVelocity);
    public float Slip{get;private set;}
    public float Steer{get;private set;}
    public Road Surface{get;private set;}
    public int Gear{get;private set;}=1;
    public bool engine,headlights,handbrake,manual,active,braking;
    public float throttle,turn,doorAngle;
    public bool fuelOn;
    float change,ignition,impactCooldown,parked;
    LivingClimate climate;
    Land land;
    public void Place(Land world, LivingClimate weather,int percent)
    {
        land=world;climate=weather;
        fuelOn=percent>0;Fuel=fuelOn?percent:100;
        body.centerOfMass=new Vector3(0,Data.bike?.48f:Data.compact?.31f:.529f,0);
        body.maxAngularVelocity=4.1f;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        foreach(var a in wheels){a.wheel.ConfigureVehicleSubsteps(10,7,4);a.wheel.brakeTorque=Data.mass*2;}
        effects.Prepare(this);
    }
    public void Occupy(bool value)
    {
        active=value;turn=throttle=0;handbrake=!value;parked=0;
        body.WakeUp();body.collisionDetectionMode=value?CollisionDetectionMode.ContinuousDynamic:CollisionDetectionMode.Discrete;
        if(!value){headlights=false;Ignite(false);effects.Cockpit(false);rider.Pose(this,false,0);effects.Tick(0);}
    }
    public void Ignite(bool on)
    {
        if(on&&(Fuel<=0||Health<=0))return;
        if(engine!=on)effects.Play(on?"Start":"Off");
        engine=on;ignition=on?.47f:0;
    }
    public void Service(bool fix,bool fill)
    {
        if(fix)
        {
            Health=100;
            foreach(var a in wheels){a.flat=false;a.wheel.radius=Data.radius;}
            effects.Repair();
        }
        if(fill)Fuel=100;
    }
    public void ChangeGear(int g)
    {
        if(change>0||g==Gear||g>6||g==0||g< -1||g<0&&Forward>1||g>0&&Forward< -1)return;
        Gear=g;change=.19f;effects.Play("Shift");
    }
    void FixedUpdate()
    {
        if(GameTime.Paused)return;
        float dt=Time.fixedDeltaTime;
        if(!active)
        {
            if(body.IsSleeping())return;
            if(Kph<.3f && body.angularVelocity.sqrMagnitude<.025f)parked+=dt;else parked=0;
            if(parked>1.6f){body.Sleep();return;}
        }
        var spec=Data;
        change-=dt;ignition-=dt;
        float f=Forward,speed=Mathf.Abs(f)*3.6f;
        float desired=active?throttle:0;
        if(!manual && speed<2.3f && Mathf.Abs(desired)>.09f)ChangeGear(desired<0?-1:1);
        float gas=Mathf.Max(0,desired*Mathf.Sign(Gear));
        float brake=active?Mathf.Max(0,-desired*Mathf.Sign(Gear)):1;
        if(desired*f<-.2f){brake=Mathf.Abs(desired);gas=0;}
        braking=brake>.05f||handbrake;
        bool powered=engine&&ignition<=0;
        float raw=spec.Rev(speed,Gear);
        RPM=Mathf.MoveTowards(RPM,engine?Mathf.Clamp(raw+gas*380,870+gas*940,6600):0,dt*6100);
        if(powered&&!manual&&Gear>0 && change<=0)
        {
            if(raw>5280 && Gear<6)ChangeGear(Gear+1);
            else if(raw<2150 && Gear>1)ChangeGear(Gear-1);
        }
        if(powered&&fuelOn)
        {
            Fuel=Mathf.Max(0,Fuel-dt*(.00029f+gas*(.0012f+RPM*.00000051f))*100/spec.capacity);
            if(Fuel<=0)Ignite(false);
        }
        if(!powered||change>0||speed>=(Gear<0?33:spec.max)||raw>6480)gas=0;
        float target=turn*spec.steer/(1+speed*speed*(spec.bike?.0012f:.00054f));
        Steer=Mathf.MoveTowards(Steer,target,dt*(spec.compact?129:96));
        int grounded=0;float total=0;Vector3 normal=Vector3.zero;Slip=0;
        foreach(var a in wheels)
        {
            a.contact=a.wheel.GetGroundHit(out a.hit);
            if(!a.contact){a.compression=0;continue;}
            grounded++;normal+=a.hit.normal;
            a.compression=1-Mathf.Clamp01((-a.wheel.transform.InverseTransformPoint(a.hit.point).y-a.wheel.radius)/spec.travel);
            Slip=Mathf.Max(Slip,Mathf.Max(Mathf.Abs(a.hit.sidewaysSlip),Mathf.Abs(a.hit.forwardSlip)));
            total+=Share(a);
        }
        if(grounded>0)normal.Normalize();
        float torque=spec.motor*Spec.Curve(RPM)*spec.Ratio(Gear)*gas*Mathf.Sign(Gear)*.89f*Mathf.Lerp(.31f,1,Mathf.Clamp01(Health/65));
        float wet=climate?climate.wet:0,snow=climate?climate.snow:0;
        foreach(var a in wheels)
        {
            var wc=a.wheel;
            Vector3 q=a.contact?a.hit.point:wc.transform.position;
            Road type=Spec.Ground(land,q.x,q.z,wet,snow);
            if(a.front)Surface=type;
            float mu=Spec.Friction[(int)type]*(a.flat?.38f:1)*(1-.14f*wet);
            float slip=a.contact?Mathf.Abs(a.hit.forwardSlip):0;
            float abs=speed>9?Mathf.Lerp(1,.17f,Mathf.InverseLerp(.25f,.67f,slip)):1;
            float tcs=Mathf.Lerp(1,.24f,Mathf.InverseLerp(.21f,.86f,slip));
            float share=a.contact && total>.01f ? Share(a)/total:0;
            wc.motorTorque=torque*share*tcs*Spec.Drive[(int)type];
            float drag=brake*abs*1.87f+(gas==0&&powered?.046f:.009f);
            if(speed>spec.max)drag+=Mathf.Min(.65f,.09f*(speed-spec.max));
            if(handbrake&&!a.front||!active||speed<.56f&&Mathf.Abs(desired)<.06f)drag=2.1f;
            wc.brakeTorque=drag*spec.mass*(spec.bike?1.5f:1);
            wc.steerAngle=a.front?Steer*(1+(a.left?-1:1)*Steer*.0033f):0;
            var along=wc.forwardFriction;along.stiffness=mu;wc.forwardFriction=along;
            var side=wc.sidewaysFriction;side.stiffness=mu*(handbrake&&!a.front?.5f:1.17f);wc.sidewaysFriction=side;
        }
        if(grounded>0)
        {
            if(spec.bike)Balance(normal,f);
            else{Roll(wheels[0],wheels[1]);Roll(wheels[2],wheels[3]);}
            body.AddForce(-normal*(body.linearVelocity.sqrMagnitude*.004f),ForceMode.Acceleration);
            if(Surface==Road.Water)body.AddForce(-body.linearVelocity*.69f,ForceMode.Acceleration);
        }
        else body.AddTorque(-body.angularVelocity*1.28f,ForceMode.Acceleration);
    }
    float Share(Corner a)
    {
        if(Data.bike&&a.front)return 0;
        float load=a.hit.force/(Data.mass*9.81f/wheels.Length);
        return Mathf.Clamp(load,.48f,1.34f)/(1+Mathf.Abs(a.hit.forwardSlip));
    }
    void Roll(Corner a,Corner b)
    {
        float force=(a.compression-b.compression)*Data.mass*2.15f;
        if(a.contact)body.AddForceAtPosition(transform.up*force,a.wheel.transform.position);
        if(b.contact)body.AddForceAtPosition(-transform.up*force,b.wheel.transform.position);
    }
    void Balance(Vector3 up,float speed)
    {
        float lean=-Mathf.Clamp(turn*speed*2.1f,-32,32)*Mathf.Clamp01(Mathf.Abs(speed)*.46f);
        var axis=transform.forward;
        var goal=Quaternion.AngleAxis(lean,axis)*up;
        float error=Vector3.SignedAngle(transform.up,goal,axis)*Mathf.Deg2Rad;
        body.AddTorque(axis*(error*88-Vector3.Dot(axis,body.angularVelocity)*15),ForceMode.Acceleration);
    }
    void LateUpdate()
    {
        if(!active&&body.IsSleeping())return;
        foreach(var a in wheels)
        {
            a.wheel.GetWorldPose(out Vector3 p,out Quaternion q);
            a.visual.SetPositionAndRotation(p,q);
            if(a.strut)a.strut.position=p;
        }
        steering.localRotation=Data.compact?Quaternion.Euler(0,Steer,0):Quaternion.Euler(0,0,-Steer*2.38f);
        if(door)door.localRotation=Quaternion.Euler(0,doorAngle,0);
        if(window)window.localRotation=door.localRotation;
        if(shifter)shifter.localRotation=Quaternion.Euler(Gear<0?-23:change>0?18:3,0,0);
        speedNeedle.localRotation=Quaternion.Euler(0,0,135-Kph*1.35f);
        tach.localRotation=Quaternion.Euler(0,0,135-RPM*.027f);
        foreach(var a in wipers)a.localRotation=Quaternion.Euler(0,0,engine&&climate&&climate.Rain>.05f?(44-44*Mathf.Cos(Time.time*5)):0);
        effects.Tick(climate?climate.Rain:0);
    }
    public void TakeDamage(float damage)
    {
        Health=Mathf.Clamp(Health-Mathf.Max(0,damage)*.14f,0,100);
        if(Health==0)Ignite(false);
        effects.Condition();
    }
    public void OnBulletHit(RaycastHit hit,Vector3 direction,float traveled)
    {
        var q=transform.InverseTransformPoint(hit.point);
        if(q.y>1.23f||q.z>1.92f||q.y<.69f)effects.BreakAt(q,q.y<.69f?12:9);
    }
    void OnCollisionEnter(Collision collision)
    {
        if(collision.contactCount==0||impactCooldown>Time.time)return;
        var point=collision.GetContact(0);
        float v=Mathf.Abs(Vector3.Dot(collision.relativeVelocity,point.normal));
        if(v<4)return;
        impactCooldown=Time.time+.32f;
        effects.Play("Impact");
        TakeDamage((v-4)*13);
        if(v>7)effects.BreakAt(transform.InverseTransformPoint(point.point),v);
    }
}
