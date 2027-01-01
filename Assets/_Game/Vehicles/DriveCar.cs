using System;
using UnityEngine;
using Operations;
using Roaming;

/// <summary>State and physics of one drivable vehicle. Visible motion lives in DriveRig, sound and damage in DriveEffects.</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class DriveCar : MonoBehaviour, IDamageable, IImpactReceiver
{
    [Serializable] public class Corner
    {
        public WheelCollider wheel;
        public Transform visual;
        public bool front,left;
        [NonSerialized] public bool flat;
        [NonSerialized] public WheelHit hit;
        [NonSerialized] public bool contact;
        [NonSerialized] public float compression,tcs=1,abs=1;
        [NonSerialized] public Road road;
    }
    public int model;
    [HideInInspector] public int revision;
    public Transform cab,nose,seat;
    public Light[] beams;
    public Corner[] wheels;
    public DriveRig rig;
    public DriveEffects effects;
    public DriveRider rider;
    public Rigidbody body;
    public LODGroup levels;
    public Vector3 centreOfMass;
    public float wheelbase=2.8f;

    public Spec Data=>Spec.All[model];
    public Powertrain Train=>train??=new Powertrain(Data);
    public float Health{get;private set;}=100;
    public float Fuel{get;private set;}
    public float RPM=>Train.RPM;
    public int Gear=>Train.Gear;
    public bool Shifting=>Train.Change>0;
    public float Kph=>body.linearVelocity.magnitude*3.6f;
    public float Forward=>Vector3.Dot(transform.forward,body.linearVelocity);
    public float Slip{get;private set;}
    public float Skid{get;private set;}
    public float Steer{get;private set;}
    public float Lean{get;private set;}
    public Road Surface{get;private set;}
    public bool Grounded{get;private set;}
    public bool Upturned=>transform.up.y<.42f&&Kph<6;
    public float Wet=>field!=null?field.Wet:0;
    public float Snow=>field!=null?field.Snow:0;
    public float Rain=>field!=null?field.Rain:0;
    public bool Far{get;private set;}
    [NonSerialized] public bool engine,headlights,handbrake,active,braking;
    [NonSerialized] public float throttle,turn;
    [NonSerialized] public bool fuelOn;
    public bool manual{get=>Train.Manual;set=>Train.Manual=value;}
    /// <summary>0..1 while the starter is turning, 1 when the engine runs.</summary>
    public float Ignition=>engine?1-Mathf.Clamp01(ignition/StartTime):0;

    const float StartTime=.85f;
    Powertrain train;
    float ignition,impactCooldown,parked,steerInput;
    DriveField field;
    DriveImpact people;

    /// <param name="percent">Fuel; 0 or less means that this vehicle never runs dry.</param>
    public void Place(DriveField ground,int percent,float health=100)
    {
        field=ground;Health=Mathf.Clamp(health,0,100);
        fuelOn=percent>0;Fuel=fuelOn?percent:100;
        body.centerOfMass=centreOfMass;
        body.maxAngularVelocity=5.5f;
        body.linearDamping=Grip.Damping(Data);
        body.interpolation=RigidbodyInterpolation.Interpolate;
        people=new DriveImpact(this);
        foreach(var a in wheels){a.wheel.ConfigureVehicleSubsteps(8,12,5);a.wheel.brakeTorque=Data.mass*4;}
        effects.Prepare(this);rig.Prepare(this);if(Health<100)effects.Condition();
    }
    /// <summary>Distant untouched vehicles cost nothing: no wheel raycasts and no rigidbody solve.</summary>
    public void SetFar(bool far)
    {
        if(Far==far||active)return;
        if(far&&Kph>.5f)return;
        Far=far;
        foreach(var a in wheels)a.wheel.enabled=!far;
        if(far)body.Sleep();
        body.isKinematic=far;
        if(!far){body.WakeUp();parked=0;}
    }
    public void Occupy(bool value)
    {
        if(value)SetFar(false);
        active=value;turn=throttle=0;handbrake=!value;parked=0;
        body.WakeUp();body.collisionDetectionMode=value?CollisionDetectionMode.ContinuousDynamic:CollisionDetectionMode.Discrete;
        if(!value){headlights=false;Ignite(false);effects.Cockpit(false);rider.Pose(this,false,0);effects.Tick(0);}
    }
    public void Ignite(bool on)
    {
        if(on&&(Fuel<=0||Health<=0)){effects.Play("Off");return;}
        if(engine!=on)effects.Play(on?"Start":"Off");
        engine=on;ignition=on?StartTime:0;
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
    public bool ChangeGear(int g)
    {
        if(!Train.Shift(g,Forward))return false;
        effects.Play("Shift");return true;
    }
    /// <summary>Puts an overturned vehicle back on its wheels at the same place.</summary>
    public void Upright()
    {
        float yaw=transform.eulerAngles.y;
        body.linearVelocity=body.angularVelocity=Vector3.zero;
        body.position+=Vector3.up*.9f;
        body.rotation=Quaternion.Euler(0,yaw,0);
        Physics.SyncTransforms();
    }

    void FixedUpdate()
    {
        if(GameTime.Paused||Far||body.isKinematic)return;
        float dt=Time.fixedDeltaTime;
        if(!active)
        {
            if(body.IsSleeping())return;
            if(Kph<.3f&&body.angularVelocity.sqrMagnitude<.025f)parked+=dt;else parked=0;
            if(parked>1.6f){body.Sleep();return;}
        }
        var spec=Data;
        ignition=Mathf.Max(0,ignition-dt);
        float f=Forward,speed=Mathf.Abs(f)*3.6f;

        // ---- contacts
        int grounded=0;float total=0,slip=0,wheelSpeed=0;Vector3 normal=Vector3.zero;Skid=0;
        foreach(var a in wheels)
        {
            a.contact=a.wheel.GetGroundHit(out a.hit);
            wheelSpeed+=Mathf.Abs(a.wheel.rpm)/wheels.Length;
            Vector3 q=a.contact?a.hit.point:a.wheel.transform.position;
            a.road=field!=null?field.Ground(q,Wet,Snow):Road.Asphalt;
            if(!a.contact){a.compression=Mathf.MoveTowards(a.compression,0,dt*6);continue;}
            grounded++;normal+=a.hit.normal;
            a.compression=1-Mathf.Clamp01((-a.wheel.transform.InverseTransformPoint(a.hit.point).y-a.wheel.radius)/spec.travel);
            float s=Mathf.Max(Mathf.Abs(a.hit.sidewaysSlip)*1.3f,Mathf.Abs(a.hit.forwardSlip));
            slip=Mathf.Max(slip,s);if(speed>7)Skid=Mathf.Max(Skid,s);
            total+=Share(a);
        }
        Slip=slip;Grounded=grounded>0;Surface=wheels[0].contact||grounded==0?wheels[0].road:wheels[wheels.Length-1].road;
        if(Grounded)normal.Normalize();

        // ---- engine, clutch and gearbox
        bool powered=engine&&ignition<=0;
        var step=Train.Step(new Powertrain.Input{dt=dt,forward=f,throttle=throttle,health=Health,powered=powered,active=active,
            wheelRpm=wheelSpeed*Mathf.Abs(spec.Ratio(Gear))});
        if(Train.Shifted)effects.Play("Shift");
        braking=active&&(step.brake>.05f||handbrake);
        if(powered&&fuelOn)
        {
            // Roughly 25 minutes of mixed driving on a full tank.
            Fuel=Mathf.Max(0,Fuel-dt*(.0035f+Train.Load*(.030f+RPM*.0000125f))*(75f/spec.capacity)*Consumption(spec));
            if(Fuel<=0)Ignite(false);
        }

        // ---- steering
        float grip=Grip.Mu(Surface,Wet,false);
        steerInput=Smooth.Steer(steerInput,turn,speed,dt);
        if(spec.bike)
        {
            float want=Grip.Lean(steerInput,f,grip);
            Lean=Mathf.MoveTowards(Lean,want,dt*(48+Mathf.Abs(want-Lean)*3.4f));
            Steer=Mathf.MoveTowards(Steer,Grip.BikeSteer(spec,steerInput,Lean,f,wheelbase),dt*DriveTuning.Steering.WheelRateCompact);
        }
        else Steer=Mathf.MoveTowards(Steer,Grip.Steer(spec,steerInput,speed),dt*(spec.compact?DriveTuning.Steering.WheelRateCompact:DriveTuning.Steering.WheelRate));

        // ---- wheels
        bool still=speed<.7f&&Mathf.Abs(throttle)<.06f;
        float pedal=spec.mass*9.81f*1.35f*spec.radius;
        bool light=spec.bike&&f>3&&!wheels[0].contact;                       // wheelie
        foreach(var a in wheels)
        {
            var wc=a.wheel;
            float fs=a.contact?a.hit.forwardSlip:0;
            a.tcs=Grip.Follow(a.tcs,Grip.Tcs(fs),dt);a.abs=Grip.Follow(a.abs,Grip.Abs(fs,speed),dt);
            float share=a.contact&&total>.01f?Share(a)/total:0;
            float mu=Grip.Mu(a.road,Wet,a.flat);
            float drive=Grip.Carry(step.torque*share,a.contact?a.hit.force:0,mu,spec.radius)*a.tcs*Spec.Drive[(int)a.road];
            if(light)drive*=.55f;
            wc.motorTorque=drive;
            float bias=(a.front?.62f:.38f)/(wheels.Length*.5f);
            if(spec.bike&&a.front&&wheels[1].contact==false&&f>3)bias*=.4f;     // stoppie
            float drag=step.brake*pedal*bias*a.abs+step.engineBrake/wheels.Length;
            if(handbrake&&!a.front)drag=Mathf.Max(drag,pedal*.55f);
            if(!active||still)drag=pedal;                                     // holds on a slope without creeping
            wc.brakeTorque=drag;
            float ackermann=a.front?Steer*(1+(a.left?-1:1)*Steer*.0033f):0;
            wc.steerAngle=spec.bike&&a.front?Steer:ackermann;
            var along=wc.forwardFriction;along.stiffness=mu;wc.forwardFriction=along;
            var side=wc.sidewaysFriction;
            side.stiffness=mu*(handbrake&&!a.front?.46f:a.front?1.14f:1.20f)*(spec.bike?1.25f:1);
            wc.sidewaysFriction=side;
        }

        // ---- body forces
        var velocity=body.linearVelocity;
        if(velocity.sqrMagnitude>.01f)body.AddForce(-velocity.normalized*Grip.Air(spec,velocity.magnitude));
        if(Grounded)
        {
            if(spec.bike)Balance(normal);
            else{Roll(wheels[0],wheels[1]);Roll(wheels[2],wheels[3]);}
            body.AddForce(-normal*(velocity.sqrMagnitude*.0032f),ForceMode.Acceleration);
            if(Surface==Road.Water)body.AddForce(-velocity*.69f,ForceMode.Acceleration);
            if(Surface==Road.Mud||Surface==Road.Sand)body.AddForce(-Vector3.ProjectOnPlane(velocity,normal)*.12f,ForceMode.Acceleration);
            if(still&&grounded==wheels.Length&&velocity.sqrMagnitude<.09f&&active)
            {
                // Removes the last millimetres of solver creep that would shake the cockpit camera.
                body.linearVelocity=Vector3.MoveTowards(velocity,Vector3.Project(velocity,normal),dt*2.4f);
                body.angularVelocity=Vector3.MoveTowards(body.angularVelocity,Vector3.zero,dt*1.6f);
            }
        }
        else Fly();
        people.Step(dt);
    }
    /// <summary>A person was hit hard: the driver feels it, the car is not damaged.</summary>
    public void Struck(float speed){if(active&&DriveSession.Current)DriveSession.Current.Shake(Mathf.Min(.5f,.12f+speed*.02f));}
    static float Consumption(Spec s)=>s.compact?.62f:1+(s.mass-1890)*.00022f;
    float Share(Corner a)
    {
        if(Data.bike&&a.front)return 0;
        float load=a.hit.force/(Data.mass*9.81f/wheels.Length);
        return Mathf.Clamp(load,.48f,1.34f)/(1+Mathf.Abs(a.hit.forwardSlip));
    }
    void Roll(Corner a,Corner b)
    {
        float force=(a.compression-b.compression)*Data.mass*(Data.compact?1.5f:2.6f);
        if(a.contact)body.AddForceAtPosition(transform.up*force,a.wheel.transform.position);
        if(b.contact)body.AddForceAtPosition(-transform.up*force,b.wheel.transform.position);
    }
    /// <summary>Holds the motorcycle at the lean that balances its turn; upright when it stands still.</summary>
    void Balance(Vector3 up)
    {
        var axis=transform.forward;
        var level=Vector3.Slerp(Vector3.up,up,.35f);
        var goal=Quaternion.AngleAxis(-Lean,axis)*Vector3.ProjectOnPlane(level,axis).normalized;
        float error=Vector3.SignedAngle(transform.up,goal,axis)*Mathf.Deg2Rad;
        body.AddTorque(axis*(error*112-Vector3.Dot(axis,body.angularVelocity)*18),ForceMode.Acceleration);
        // Coordinated yaw keeps the leaned contact patch from scrubbing.
        float v=Forward;
        if(Mathf.Abs(v)>2.5f)
        {
            float yaw=v*Mathf.Tan(Steer*Mathf.Deg2Rad)/wheelbase;
            body.AddTorque(Vector3.up*((yaw-body.angularVelocity.y)*3.2f),ForceMode.Acceleration);
        }
    }
    /// <summary>Airborne: damps spin and gently aligns with the direction of flight, so jumps land on the wheels.</summary>
    void Fly()
    {
        body.AddTorque(-body.angularVelocity*1.35f,ForceMode.Acceleration);
        if(transform.up.y<.25f)return;
        var axis=Vector3.Cross(transform.up,Vector3.up);
        body.AddTorque(axis*(Data.bike?7.5f:3.4f),ForceMode.Acceleration);
        if(active&&Data.compact)body.AddTorque(transform.right*(throttle*1.3f)+transform.up*(turn*.9f),ForceMode.Acceleration);
    }

    void LateUpdate()
    {
        if(Far||!active&&body.IsSleeping()&&!rig.Moving)return;
        rig.Tick(Time.deltaTime);
        effects.Tick(Rain);
    }

    // ---------------------------------------------------------------- damage
    public void TakeDamage(float damage)
    {
        float before=Health;
        Health=Mathf.Clamp(Health-Mathf.Max(0,damage)*.14f*(1890f/Mathf.Max(900,Data.mass)),0,100);
        if(Health<=0&&before>0)Ignite(false);
        effects.Condition();
    }
    public void OnBulletHit(RaycastHit hit,Vector3 direction,float traveled)
        =>effects.Bullet(transform.InverseTransformPoint(hit.point),transform.InverseTransformDirection(direction));
    void OnCollisionEnter(Collision collision)
    {
        if(Far||collision.contactCount==0)return;
        // People never damage the car; DriveImpact decides what happens to them.
        if(people!=null&&DriveImpact.IsPerson(collision.collider)){people.Restore(collision.collider);return;}
        var other=collision.rigidbody;
        if(other&&!other.isKinematic&&other.mass<DriveTuning.Hit.LightObject)return;
        if(impactCooldown>Time.time)return;
        var point=collision.GetContact(0);
        float v=Mathf.Abs(Vector3.Dot(collision.relativeVelocity,point.normal));
        // Landing on the belly after a jump is a scrape, not a crash.
        if(point.normal.y>.75f)v*=.45f;
        if(v<DriveTuning.Crash.MinSpeed)return;
        impactCooldown=Time.time+DriveTuning.Crash.Cooldown;
        effects.Impact(v);
        TakeDamage((v-DriveTuning.Crash.MinSpeed)*DriveTuning.Crash.Damage);
        effects.Crash(transform.InverseTransformPoint(point.point),transform.InverseTransformDirection(point.normal),v);
        if(active&&DriveSession.Current)DriveSession.Current.Shake(v*.05f);
    }
}
