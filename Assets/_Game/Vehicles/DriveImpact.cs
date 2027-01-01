using System.Collections.Generic;
using Roaming;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// The vehicle against people. Living soldiers carry kinematic hit boxes, which the physics solver treats as immovable walls;
/// so people and vehicles do not collide in the solver at all. This class tests the overlap itself in every physics step,
/// hurts or throws the person by the relative speed, keeps them out of the car's volume and never hurts the car.
/// Thresholds: DriveTuning.Hit.
/// </summary>
public sealed class DriveImpact
{
    /// <summary>People near a vehicle and the vehicle itself; the two layers ignore each other, including the wheels.</summary>
    public const int PeopleLayer=28,CarLayer=29;
    const int Solid=~(1<<2|1<<PeopleLayer|1<<CarLayer);

    sealed class Person
    {
        public Transform root;
        public EnemyHealth health;
        public SoldierBrain brain;
        public OperationCivilian civilian;
        public Ragdoll ragdoll;
        public NavMeshAgent agent;
        public ContactGate gate;
        public Vector3 slide;          // what is left of the last push
        public float thrown=-100;
    }
    readonly DriveCar car;
    readonly Dictionary<Transform,Person> near=new();
    readonly List<Transform> gone=new();
    static readonly RaycastHit[] hits=new RaycastHit[16];
    Bounds hull;
    Vector3 speedBefore,spinBefore;
    float scan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Layers()=>Physics.IgnoreLayerCollision(PeopleLayer,CarLayer,true);

    public DriveImpact(DriveCar owner)
    {
        car=owner;
        bool any=false;
        foreach(var box in car.GetComponents<BoxCollider>())
        {
            var b=new Bounds(box.center,box.size);
            if(any)hull.Encapsulate(b);else{hull=b;any=true;}
        }
        if(!any)hull=new Bounds(new Vector3(0,.9f,0),new Vector3(1.8f,1.4f,4.2f));
        // The bumper reaches lower than the lowest box; feet on the road must still count.
        foreach(var c in car.GetComponentsInChildren<Collider>(true))c.gameObject.layer=CarLayer;
    }

    /// <summary>True when the collider belongs to a person, dead or alive.</summary>
    public static bool IsPerson(Collider c)=>c&&(c.GetComponentInParent<EnemyHealth>()||c.GetComponentInParent<OperationCivilian>());

    // ---------------------------------------------------------------- people around the car
    void Add(Transform root)
    {
        if(!root||near.ContainsKey(root))return;
        // Crew on a truck belongs to the truck until it gets down.
        if(root.GetComponentInParent<ConvoyVehicle>())return;
        var p=new Person{root=root,health=root.GetComponent<EnemyHealth>(),brain=root.GetComponent<SoldierBrain>(),
            civilian=root.GetComponent<OperationCivilian>(),ragdoll=root.GetComponent<Ragdoll>(),agent=root.GetComponent<NavMeshAgent>()};
        foreach(var c in root.GetComponentsInChildren<Collider>(true))c.gameObject.layer=PeopleLayer;
        near.Add(root,p);
    }
    public void Meet(Collider c)
    {
        var h=c.GetComponentInParent<EnemyHealth>();
        if(h){Add(h.transform);return;}
        var o=c.GetComponentInParent<OperationCivilian>();if(o)Add(o.transform);
    }
    void Scan()
    {
        scan=Time.time+.1f;
        float reach=hull.extents.magnitude+4+car.Kph*.12f;reach*=reach;
        var at=car.transform.position;
        foreach(var s in SoldierBrain.All)if(s&&(s.transform.position-at).sqrMagnitude<reach)Add(s.transform);
        foreach(var c in Corpse.All)if(c&&(c.Position-at).sqrMagnitude<reach)Add(c.transform);
        foreach(var c in OperationCivilian.All)if(c&&(c.transform.position-at).sqrMagnitude<reach)Add(c.transform);
        gone.Clear();
        foreach(var e in near)
            if(!e.Key||(e.Key.position-at).sqrMagnitude>reach*2.5f&&Time.time-e.Value.thrown>4)gone.Add(e.Key);
        foreach(var k in gone)near.Remove(k);
    }

    // ---------------------------------------------------------------- physics step
    public void Step(float dt)
    {
        speedBefore=car.body.linearVelocity;spinBefore=car.body.angularVelocity;
        bool drives=speedBefore.sqrMagnitude>.04f;
        if(!car.active&&!drives)return;
        if(Time.time>=scan)Scan();
        foreach(var p in near.Values)
        {
            if(!p.root)continue;
            if(p.health&&p.health.IsDead){if(Time.time-p.thrown<1.3f)Carry(p);continue;}
            if(p.civilian&&p.civilian.dead)continue;
            Living(p,dt,drives);
        }
    }
    /// <summary>A contact with a person slipped into the solver: the car gets its motion back and the person is handled here.</summary>
    public void Restore(Collider c)
    {
        Meet(c);
        car.body.linearVelocity=speedBefore;car.body.angularVelocity=spinBefore;
    }

    void Living(Person p,float dt,bool drives)
    {
        var tr=car.transform;
        var feet=p.root.position;
        if(p.slide.sqrMagnitude>.01f)
        {
            Move(p,p.slide*dt);
            p.slide*=Mathf.Exp(-3.2f*dt);feet=p.root.position;
        }
        var local=tr.InverseTransformPoint(feet);
        if(local.y+DriveTuning.Hit.PersonHeight<hull.min.y||local.y>hull.max.y-.15f)return;
        var middle=feet+Vector3.up*.9f;
        Vector3 own=p.ragdoll?p.ragdoll.Velocity:p.agent&&p.agent.enabled?p.agent.velocity:Vector3.zero;
        var push=car.body.GetPointVelocity(middle);
        var rel=tr.InverseTransformDirection(own-push);
        // One step ahead, so a fast car reacts before it is inside the person.
        var touch=Collide.Test(local.x-hull.center.x+rel.x*dt,local.z-hull.center.z+rel.z*dt,rel.x,rel.z,hull.extents.x,hull.extents.z);
        if(!touch.overlap)return;
        bool fresh=p.gate.Enter(Time.time);
        var away=Flat(tr.TransformDirection(new Vector3(touch.nx,0,touch.nz)));
        float speed=Collide.Effective(touch.speed,car.Data.mass);
        if(fresh&&drives&&!p.civilian&&p.health)
        {
            var level=Collide.Judge(speed);
            if(level>=Collide.Level.Stagger)
            {
                p.gate.Hurt(Time.time);
                var velocity=Flat(push,false);
                var point=feet+Vector3.up*.8f-away*DriveTuning.Hit.PersonRadius;
                float damage=level==Collide.Level.Kill?p.health.CurrentHealth+p.health.maxHealth:Collide.Damage(speed);
                bool dies=damage>=p.health.CurrentHealth;
                var direction=velocity.sqrMagnitude>.25f?velocity.normalized:away;
                p.health.TakeDamage(damage,point,direction);
                car.effects.Body(speed);
                car.Struck(speed);
                car.body.linearVelocity*=Collide.Keep(car.Data.mass);
                if(dies){Throw(p,direction,speed,point);return;}
                if(p.brain){p.brain.Stagger(DriveTuning.Hit.StaggerTime);p.brain.Alert(car.transform.position);}
                p.slide=away*Mathf.Min(speed,5)*.55f;
            }
            else if(level==Collide.Level.Nudge&&p.brain)p.brain.Alert(car.transform.position);
        }
        // Out of the car's volume; people in front are also moved aside, otherwise they would ride on the bumper.
        var shift=away*(touch.depth+.01f);
        if(touch.nz!=0&&drives)
        {
            float side=local.x-hull.center.x>=0?1:-1;
            shift+=Flat(tr.right)*(side*Mathf.Max(DriveTuning.Hit.AsideMin,Mathf.Abs(rel.z)*DriveTuning.Hit.Aside)*dt);
        }
        if(Move(p,shift))return;
        var across=Flat(tr.right)*Mathf.Max(.03f,shift.magnitude);
        if(Move(p,across)||Move(p,-across))return;
        // Pinned against a wall: the car stops at the person instead of driving through.
        float into=Vector3.Dot(car.body.linearVelocity,away);
        if(into>0)car.body.linearVelocity-=away*into;
    }

    void Throw(Person p,Vector3 direction,float speed,Vector3 point)
    {
        p.thrown=Time.time;
        Collide.Throw(speed,out float forward,out float up);
        if(p.ragdoll&&p.ragdoll.IsBuilt)p.ragdoll.Throw(direction*forward,up,DriveTuning.Hit.PartMax,point);
        else if(p.root.TryGetComponent(out Rigidbody body)&&!body.isKinematic)
        {
            body.maxLinearVelocity=DriveTuning.Hit.PartMax;
            body.linearVelocity=direction*forward+Vector3.up*up;
            body.angularVelocity=Vector3.Cross(Vector3.up,direction)*Mathf.Min(4,1+speed*.2f);
        }
        // Colliders added at death (none today) would otherwise meet the car again.
        foreach(var c in p.root.GetComponentsInChildren<Collider>(true))c.gameObject.layer=PeopleLayer;
        if(!car.active)return;
        // The kill belongs to the driver. Distance stays 0: this is no long shot.
        GameEvents.RaiseKillConfirmed(new KillInfo
        {
            enemy=p.health,position=point,multiKill=1,vehicle=true,isVip=p.brain&&p.brain.IsVip
        });
        if(DriveSession.Current)DriveSession.Current.Notice("Düşman araçla etkisiz hale getirildi");
    }
    /// <summary>One-way contact right after the throw: the car pushes the body ahead or lifts it over the bonnet.</summary>
    void Carry(Person p)
    {
        if(!p.ragdoll||!p.ragdoll.Hips)return;
        var tr=car.transform;
        var local=tr.InverseTransformPoint(p.ragdoll.Hips.position);
        var d=local-hull.center;
        if(Mathf.Abs(d.x)>hull.extents.x+.2f||Mathf.Abs(d.z)>hull.extents.z+.25f||local.y>hull.max.y+.15f)return;
        var velocity=Flat(car.body.linearVelocity,false);float v=velocity.magnitude;
        // A body that already lies on the road is simply passed over.
        if(v<1||local.y<.35f)return;
        float floor=Mathf.Min(DriveTuning.Hit.ThrowMax,v*DriveTuning.Hit.ThrowGain);
        float rise=0;
        if(v>DriveTuning.Hit.ThrowMax)Collide.Throw(v,out _,out rise);
        p.ragdoll.Carry(velocity/v,floor,rise);
    }

    // ---------------------------------------------------------------- moving a living person
    static Vector3 Flat(Vector3 v,bool unit=true){v.y=0;return unit?v.normalized:v;}
    /// <summary>Moves a person on foot unless a wall is in the way. Returns false when blocked.</summary>
    static bool Move(Person p,Vector3 delta)
    {
        delta.y=0;float length=delta.magnitude;if(length<.0005f)return true;
        var from=p.root.position;var dir=delta/length;
        int n=Physics.CapsuleCastNonAlloc(from+Vector3.up*.6f,from+Vector3.up*1.4f,.22f,dir,hits,length+.06f,Solid,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(h.normal.y>.6f||h.distance<=0&&h.point==Vector3.zero)continue;
            if(h.rigidbody&&!h.rigidbody.isKinematic)continue;
            return false;
        }
        var to=from+delta;
        float best=float.MaxValue;
        n=Physics.RaycastNonAlloc(to+Vector3.up*1.1f,Vector3.down,hits,2.6f,Solid,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(hits[i].distance<best){best=hits[i].distance;to.y=hits[i].point.y;}
        if(p.agent&&p.agent.enabled&&p.agent.isOnNavMesh)p.agent.Move(delta);
        else p.root.position=to;
        return true;
    }
}
