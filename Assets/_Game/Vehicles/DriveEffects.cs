using System;
using System.Collections.Generic;
using Roaming;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Lamps, sound, particles, tread marks, dirt, glass and body damage. Allocates only for vehicles that have been used.</summary>
public sealed class DriveEffects : MonoBehaviour
{
    [Serializable] public class Pane
    {
        public string id;
        public Renderer[] renderers;
        public Vector3 centre;          // vehicle space, at rest
        [NonSerialized] public bool broken;
    }
    public Pane[] glass;
    public Renderer[] shell,wheelPaint,head,day,tail,stop,reverse,indicator,dials,mirror;
    public MeshFilter[] bendable;       // LOD0 and LOD1 body panels
    public Vector3 exhaustAt,engineAt;
    public Material mirrorMaterial;
    DriveCar car;
    bool cockpit,used,dented;
    int lampSide;                       // bit 0: left lamp broken, bit 1: right
    readonly Dictionary<string,AudioClip> samples=new();
    readonly Dictionary<MeshFilter,Mesh> originals=new();
    AudioSource motor,horn,air,tires,skid,one,exhaust;
    ParticleSystem smoke,dust,fumes,sparks,shards;
    TrailRenderer[] tracks;
    MaterialPropertyBlock block;
    float mud,snowed,updateAt,suspension,nextJolt,blink,brakeGlow,lastLoad,popAt;
    Road last;
    Camera rearView;
    RenderTexture feed;
    static readonly int Emission=Shader.PropertyToID("_EmissionColor"),Tint=Shader.PropertyToID("_BaseColor"),
        Gloss=Shader.PropertyToID("_Smoothness"),Map=Shader.PropertyToID("_BaseMap");

    public void Prepare(DriveCar v)
    {
        car=v;block=new MaterialPropertyBlock();
        Lights();
        // No emitters, mirrors or render textures are allocated on untouched parked cars.
    }

    // ---------------------------------------------------------------- sound
    AudioClip Sample(string key)
    {
        if(!samples.TryGetValue(key,out var clip))samples[key]=clip=Resources.Load<AudioClip>("Drive/"+key);
        return clip;
    }
    public void Play(string key,float volume=1)
    {
        if(!one)one=Source(null);
        var a=Sample(key);if(a)one.PlayOneShot(a,.57f*volume);
    }
    AudioSource Source(string k)
    {
        var a=gameObject.AddComponent<AudioSource>();a.spatialBlend=.84f;a.minDistance=3;a.maxDistance=110;
        a.playOnAwake=false;a.dopplerLevel=.15f;
        if(k!=null){a.clip=Sample(k);a.loop=true;a.volume=0;}
        return a;
    }
    void Layer(AudioSource src,float volume,float pitch=1)
    {
        if(!src)return;
        src.volume=Mathf.MoveTowards(src.volume,volume,.09f);src.pitch=pitch;
        if(src.volume>.005f&&!src.isPlaying)src.Play();
        if(src.volume<=.005f&&src.isPlaying)src.Stop();
    }
    public void Horn(bool pressed)
    {
        if(!horn&&pressed)horn=Source("Horn");
        if(!horn)return;
        horn.volume=pressed?.59f:0;
        if(pressed&&!horn.isPlaying)horn.Play();
        if(!pressed&&horn.isPlaying)horn.Stop();
    }

    // ---------------------------------------------------------------- particles
    ParticleSystem Plume(string name,Vector3 p,int capacity=140)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=p;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=capacity;
        main.startSpeed=.52f;main.startSize=.37f;main.startLifetime=.93f;main.startColor=new Color(.25f,.235f,.213f,.42f);
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.22f;
        var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
        vel.x=new ParticleSystem.MinMaxCurve(0,0);vel.y=new ParticleSystem.MinMaxCurve(.6f,1);vel.z=new ParticleSystem.MinMaxCurve(0,0);
        var grow=ps.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.45f,1,2.1f));
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.14f),new GradientAlphaKey(0,1)});
        fade.color=g;
        var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=WeatherFX.GetMaterial();r.shadowCastingMode=ShadowCastingMode.Off;
        Rate(ps,0);ps.Play();return ps;
    }
    ParticleSystem Debris(string name,Color color,float size)
    {
        var ps=Plume(name,Vector3.zero,80);
        var main=ps.main;main.startSpeed=new ParticleSystem.MinMaxCurve(1.5f,6);main.startSize=size;main.startLifetime=.7f;
        main.gravityModifier=1.4f;main.startColor=color;
        var vel=ps.velocityOverLifetime;vel.enabled=false;
        var grow=ps.sizeOverLifetime;grow.enabled=false;
        return ps;
    }
    static void Rate(ParticleSystem p,float value){if(!p)return;var e=p.emission;e.rateOverTime=value;}
    void Init()
    {
        used=true;
        motor=Source("Motor"+car.model);tires=Source("Pavement");air=Source("Air");skid=Source("Skid");exhaust=Source("Exhaust");
        fumes=Plume("Exhaust",exhaustAt,70);dust=Plume("Contact",Vector3.zero,220);
        sparks=Debris("Sparks",new Color(3,1.9f,.6f),.035f);shards=Debris("Glass shards",new Color(.75f,.9f,.92f,.8f),.045f);
        tracks=new TrailRenderer[car.wheels.Length];
        for(int i=0;i<tracks.Length;i++)
        {
            var obj=new GameObject("Tread");obj.transform.SetParent(transform,false);
            var t=tracks[i]=obj.AddComponent<TrailRenderer>();t.emitting=false;t.time=14;t.minVertexDistance=.28f;
            t.alignment=LineAlignment.TransformZ;t.startWidth=t.endWidth=car.Data.bike?.11f:car.Data.compact?.2f:.25f;
            t.sharedMaterial=WorldKit.Mat(new Color(.084f,.071f,.051f));t.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    // ---------------------------------------------------------------- lamps
    void Glow(Renderer[] list,Color color)
    {
        block.Clear();block.SetColor(Emission,color);
        foreach(var r in list)if(r)r.SetPropertyBlock(block);
    }
    void Lights()
    {
        bool alive=car.Health>0,beam=car.headlights&&alive;
        for(int j=0;j<car.beams.Length;j++)
        {
            bool dead=car.beams.Length==1?lampSide!=0:(lampSide&1<<j)!=0;
            car.beams[j].enabled=beam&&!dead;
        }
        bool allDead=car.beams.Length==1?lampSide!=0:lampSide==3;
        Glow(head,beam&&!allDead?new Color(9,8.6f,7.4f):Color.black);
        Glow(day,car.engine&&alive&&!allDead?new Color(2.4f,2.5f,2.7f):Color.black);
        brakeGlow=car.active&&car.braking?1:0;
        Glow(tail,beam||brakeGlow>0?new Color(1.3f+3.4f*brakeGlow,.05f,.03f):Color.black);
        Glow(stop,brakeGlow>0?new Color(5,.12f,.07f):Color.black);
        Glow(reverse,car.engine&&car.Gear<0?Color.white*3:Color.black);
        // Hazard lights: heavy damage, or parked in the road with the handbrake on and the engine running.
        bool hazard=car.engine&&(car.Health<30||car.handbrake&&car.Kph<1&&car.headlights);
        bool on=hazard&&Mathf.Repeat(Time.time,.82f)<.41f;
        Glow(indicator,on?new Color(4.2f,1.5f,.08f):Color.black);
        Glow(dials,car.active?Color.white*(car.headlights?1.55f:.85f):Color.white*.06f);
    }

    // ---------------------------------------------------------------- damage
    public void Bullet(Vector3 local,Vector3 direction)
    {
        Pane best=null;float d=.62f;
        foreach(var g in glass)
        {
            if(g.broken)continue;
            // Distance from the bullet's line, so a shot through a side window also reaches the pane behind it.
            var to=g.centre-local;float t=Mathf.Clamp(Vector3.Dot(to,direction),0,.5f);
            float q=(to-direction*t).magnitude;
            if(q<d){best=g;d=q;}
        }
        if(best!=null&&local.y>best.centre.y-.42f)Shatter(best);
        foreach(var a in car.wheels)
            if(!a.flat&&(car.transform.InverseTransformPoint(a.visual.position)-local).magnitude<car.Data.radius+.1f){Puncture(a);break;}
        Lamp(local,.34f);
    }
    void Shatter(Pane g)
    {
        if(g.broken)return;
        g.broken=true;foreach(var r in g.renderers)if(r)r.enabled=false;
        if(!used)Init();
        shards.transform.localPosition=g.centre;shards.Emit(34);Play("Glass");
    }
    void Puncture(DriveCar.Corner a)
    {
        if(a.flat)return;
        a.flat=true;a.wheel.radius=car.Data.radius*.80f;Play("Exhaust",.8f);
    }
    void Lamp(Vector3 local,float reach)
    {
        for(int j=0;j<car.beams.Length;j++)
            if((lampSide&1<<j)==0&&(car.beams[j].transform.localPosition-local).magnitude<reach){lampSide|=1<<j;Play("Glass",.6f);}
        Lights();
    }
    /// <summary>Crash at a point in vehicle space; normal points out of the obstacle, speed in m/s along it.</summary>
    public void Crash(Vector3 local,Vector3 normal,float speed)
    {
        if(!used)Init();
        sparks.transform.localPosition=local;sparks.Emit(Mathf.Clamp((int)(speed*3),4,40));
        float severity=Mathf.Clamp01((speed-3.6f)/13);
        Dent(local,normal,.05f+.17f*severity,.45f+.6f*severity);
        if(speed>5)Lamp(local,.45f+severity*.7f);
        if(speed>7)foreach(var g in glass)
            if((g.centre-local).magnitude<.75f+severity*1.5f)Shatter(g);
        if(speed>11)foreach(var a in car.wheels)
            if((car.transform.InverseTransformPoint(a.visual.position)-local).magnitude<.95f)Puncture(a);
        if(local.z>.5f&&severity>.3f)car.rig.Sag(severity,Mathf.Sign(local.x));
        Condition();
    }
    /// <summary>Pushes nearby vertices of the body panels inwards. Meshes are copied once, only for a damaged vehicle.</summary>
    void Dent(Vector3 local,Vector3 normal,float depth,float radius)
    {
        var world=transform.TransformPoint(local);
        foreach(var f in bendable)
        {
            if(!f)continue;
            var reach=f.GetComponent<Renderer>().bounds;
            if(reach.SqrDistance(world)>radius*radius)continue;
            if(!originals.ContainsKey(f))
            {
                if(!f.sharedMesh.isReadable)continue;
                originals[f]=f.sharedMesh;var copy=Instantiate(f.sharedMesh);copy.MarkDynamic();f.sharedMesh=copy;
            }
            dented=true;
            var mesh=f.sharedMesh;var rest=originals[f].vertices;var v=mesh.vertices;
            var c=f.transform.InverseTransformPoint(world);var n=f.transform.InverseTransformDirection(transform.TransformDirection(normal)).normalized;
            for(int i=0;i<v.Length;i++)
            {
                float q=(rest[i]-c).sqrMagnitude/(radius*radius);
                if(q>=1)continue;
                float w=(1-q)*(1-q);
                // Crumple: a coherent wave on top of the push keeps panels from looking merely scaled.
                float wave=.72f+.28f*Mathf.Sin(rest[i].x*23+rest[i].y*31+rest[i].z*19);
                var moved=v[i]+n*(depth*w*wave);
                var offset=moved-rest[i];
                v[i]=rest[i]+Vector3.ClampMagnitude(offset,.26f);
            }
            mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
    }
    public void Repair()
    {
        foreach(var g in glass){g.broken=false;foreach(var r in g.renderers)if(r)r.enabled=true;}
        if(dented)foreach(var p in originals)if(p.Key){Destroy(p.Key.sharedMesh);p.Key.sharedMesh=p.Value;}
        originals.Clear();dented=false;lampSide=0;mud=snowed=0;car.rig.Sag(0,0);
        Condition();Paint();Lights();
    }
    public void Condition()
    {
        if(car.Health<42&&!smoke)smoke=Plume("Radiator",engineAt);
        if(!smoke)return;
        Rate(smoke,Mathf.Max(0,(42-car.Health)*.69f));
        var main=smoke.main;float k=Mathf.Clamp01(car.Health/42);
        main.startColor=Color.Lerp(new Color(.05f,.045f,.04f,.72f),new Color(.72f,.72f,.72f,.4f),k);
    }
    void Paint()
    {
        float wear=1-car.Health*.01f;
        Color dirt=Color.Lerp(Color.white,new Color(.46f,.35f,.25f),mud*.85f);
        dirt=Color.Lerp(dirt,new Color(.55f,.52f,.49f),wear*.35f);
        dirt=Color.Lerp(dirt,new Color(1.7f,1.75f,1.85f),snowed*.5f);
        block.Clear();block.SetColor(Tint,dirt);block.SetFloat(Gloss,Mathf.Clamp01(1-.55f*mud-.25f*wear+.12f*car.Wet*(1-mud)));
        foreach(var r in shell)if(r)r.SetPropertyBlock(block);
        block.SetColor(Tint,Color.Lerp(Color.white,new Color(.62f,.44f,.29f),Mathf.Clamp01(mud*1.5f)));
        foreach(var r in wheelPaint)if(r)r.SetPropertyBlock(block);
    }

    // ---------------------------------------------------------------- cockpit
    void BuildMirror()
    {
        int q=LivingRegion.Quality;
        if(mirror.Length==0||q==0||rearView)return;
        int width=q==1?160:q==2?320:512;
        feed=new RenderTexture(width,width/4,16){name="Rear view"};
        var g=new GameObject("Rear lens");g.transform.SetParent(transform,false);
        rearView=g.AddComponent<Camera>();rearView.enabled=false;rearView.targetTexture=feed;rearView.fieldOfView=17;
        rearView.farClipPlane=q*90;rearView.nearClipPlane=.2f;rearView.cullingMask=~(1<<EnemyTag.MinimapLayer);
        g.transform.localPosition=new Vector3(0,1.62f,-(car.wheelbase*.5f+1.05f));g.transform.localRotation=Quaternion.Euler(4,180,0);
        block.Clear();block.SetTexture(Map,feed);
        foreach(var r in mirror){r.sharedMaterial=mirrorMaterial;r.SetPropertyBlock(block);}
    }
    public void Cockpit(bool state)
    {
        if(cockpit==state)return;
        cockpit=state;car.rig.Cockpit(state);
        if(state)BuildMirror();
        if(rearView&&!state)rearView.enabled=false;
        car.levels.ForceLOD(state?0:-1);
    }

    // ---------------------------------------------------------------- per frame
    public void Tick(float rain)
    {
        if(!car.active&&!used)return;
        if(!used)Init();
        else if(!motor){Init();}
        if(!car.active)
        {
            foreach(var t in tracks)t.emitting=false;
            Rate(fumes,0);Rate(dust,0);Horn(false);
            foreach(var s in new[]{motor,tires,air,skid,exhaust})if(s){s.volume=0;s.Stop();}
            Lights();return;
        }
        if(rearView)rearView.enabled=cockpit&&Time.frameCount%(LivingRegion.Quality==3?2:4)==0;
        float speed=Mathf.Clamp01(car.Kph/100),compression=0;
        for(int i=0;i<tracks.Length;i++)
        {
            var a=car.wheels[i];var t=tracks[i];compression+=a.compression;
            bool soft=a.road==Road.Mud||a.road==Road.Snow||a.road==Road.Sand||a.road==Road.Dirt&&car.Wet>.3f;
            t.emitting=a.contact&&car.Kph>3&&a.road!=Road.Water&&(soft||car.Skid>.34f||car.handbrake);
            if(a.contact)t.transform.SetPositionAndRotation(a.hit.point+a.hit.normal*.017f,Quaternion.LookRotation(a.hit.normal,transform.forward));
        }
        if(Mathf.Abs(compression-suspension)>.68f&&speed>.1f&&Time.time>nextJolt){Play("Spring",.8f);nextJolt=Time.time+.31f;}
        suspension=compression;
        if(Time.time<updateAt)return;
        updateAt=Time.time+.05f;
        Lights();
        var ground=car.Surface;
        if(last!=ground)
        {
            last=ground;bool play=tires.isPlaying;
            tires.clip=Sample(last==Road.Water?"Spray":last==Road.Asphalt||last==Road.Ice?"Pavement":"Gravel");if(play)tires.Play();
        }
        float rpm=Mathf.Clamp01(car.RPM/6300),load=car.Train.Load;
        bool run=car.engine&&car.Ignition>=1;
        float misfire=run&&car.Health<30?1-.22f*Mathf.PerlinNoise(Time.time*9,0):1;
        Layer(motor,run?.25f+.15f*rpm+.14f*load:0,(.53f+rpm*1.88f)*misfire);
        Layer(exhaust,run?.05f+rpm*.07f+load*.10f:0,.74f+rpm);
        // Overrun crackle when the throttle closes at high revs.
        if(run&&lastLoad>.7f&&load<.1f&&rpm>.62f&&Time.time>popAt){Play("Exhaust",.5f);popAt=Time.time+1.1f;}
        lastLoad=load;
        Layer(air,speed*speed*.26f*(cockpit&&!car.Data.compact?.55f:1),.8f+speed*.5f);
        bool hard=last==Road.Asphalt||last==Road.Rock;
        Layer(skid,hard?Mathf.Clamp01((car.Skid-.24f)*1.6f)*.5f:0,.9f+speed*.25f);
        Layer(tires,speed*(.13f+.10f*car.Wet+.02f*(int)last),.67f+speed*.54f+(int)last*.03f);
        Rate(fumes,run?3+load*22:0);
        var smokeMain=fumes.main;smokeMain.startColor=car.Health<30?new Color(.08f,.075f,.07f,.5f):new Color(.55f,.55f,.56f,car.Snow>.2f?.4f:.16f);
        bool wet=last==Road.Water||car.Wet>.45f&&last!=Road.Snow;
        var main=dust.main;
        main.startColor=wet?new Color(.62f,.72f,.78f,.5f):last==Road.Snow||last==Road.Ice?new Color(1,1,1,.7f):
            last==Road.Sand?new Color(.78f,.64f,.42f,.5f):last==Road.Mud?new Color(.24f,.17f,.10f,.75f):new Color(.49f,.38f,.26f,.42f);
        main.startSize=wet?.5f:.55f+speed*.9f;main.startSpeed=.5f+speed*2.4f;
        var contact=car.wheels[(Time.frameCount/3)%car.wheels.Length];
        if(!contact.contact||contact.front&&!car.Data.bike)contact=car.wheels[car.wheels.Length-1-Time.frameCount/3%2*(car.Data.bike?0:1)];
        if(contact.contact)dust.transform.position=contact.hit.point+Vector3.up*.08f;
        float loose=last==Road.Asphalt&&!wet?car.Skid>.45f?26:0:speed*(wet?120:62)+Mathf.Clamp01(car.Skid-.3f)*70;
        Rate(dust,contact.contact?loose:0);
        float before=mud+snowed;
        if(last==Road.Mud)mud=Mathf.Min(1,mud+speed*.0045f);
        else if(last==Road.Dirt||last==Road.Sand)mud=Mathf.Min(.55f,Mathf.Max(mud,mud+speed*.0009f));
        if(last==Road.Water)mud=Mathf.Max(0,mud-speed*.02f);
        if(rain>.35f)mud=Mathf.Max(0,mud-.0012f*rain);
        snowed=Mathf.MoveTowards(snowed,car.Snow>.35f?1:0,.0025f);
        if(Mathf.Abs(before-mud-snowed)>.0001f)Paint();
    }
    void OnDestroy()
    {
        if(rearView)rearView.targetTexture=null;
        if(feed){feed.Release();Destroy(feed);}
        foreach(var p in originals)if(p.Key&&p.Key.sharedMesh!=p.Value)Destroy(p.Key.sharedMesh);
    }
}
