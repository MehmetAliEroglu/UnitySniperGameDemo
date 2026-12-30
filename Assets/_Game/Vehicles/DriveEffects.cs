using System.Collections.Generic;
using Roaming;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class DriveEffects : MonoBehaviour
{
    public Transform glass,bonnet;
    public Material screenMaterial;
    public Renderer[] shell,front,rear,backing;
    DriveCar car;
    bool cockpit,broken;
    readonly Dictionary<string,AudioClip> samples=new();
    AudioSource motor,horn,air,tires,skid,one,exhaust;
    ParticleSystem smoke,dust,fumes;
    TrailRenderer[] tracks;
    MaterialPropertyBlock block;
    float buildup,updateAt,suspension,nextJolt;
    Vector3 original;
    Road last;
    Camera rearView;
    RenderTexture feed;
    TextMesh cluster;
    GameObject panel;
    public void Prepare(DriveCar v)
    {
        car=v;block=new MaterialPropertyBlock();
        if(bonnet)original=bonnet.localPosition;
        foreach(var g in car.grips)g.gameObject.SetActive(false);
        Lights();
        // No emitters, mirrors or render textures allocated on untouched parked cars.
    }
    AudioClip Sample(string key)
    {
        if(!samples.TryGetValue(key,out var clip))samples[key]=clip=Resources.Load<AudioClip>("Drive/"+key);
        return clip;
    }
    public void Play(string key)
    {
        if(!one)one=Source(null);
        var a=Sample(key);if(a)one.PlayOneShot(a,.57f);
    }
    AudioSource Source(string k)
    {
        var a=gameObject.AddComponent<AudioSource>();a.spatialBlend=.84f;a.minDistance=3;a.maxDistance=92;
        a.playOnAwake=false;a.dopplerLevel=.15f;
        if(k!=null){a.clip=Sample(k);a.loop=true;a.volume=0;}
        return a;
    }
    void Layer(AudioSource src,float volume,float pitch=1)
    {
        src.volume=volume;src.pitch=pitch;
        if(volume>.005f&&!src.isPlaying)src.Play();
        if(volume<=.005f&&src.isPlaying)src.Stop();
    }
    public void Horn(bool pressed)
    {
        if(!horn&&pressed)horn=Source("Horn");
        if(horn)Layer(horn,pressed?.59f:0);
    }
    ParticleSystem Plume(string name,Vector3 p)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=p;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=140;
        main.startSpeed=.52f;main.startSize=.37f;main.startLifetime=.93f;main.startColor=new Color(.25f,.235f,.213f,.42f);
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.22f;
        var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.y=.83f;
        var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=WeatherFX.GetMaterial();r.shadowCastingMode=ShadowCastingMode.Off;
        Rate(ps,0);ps.Play();return ps;
    }
    static void Rate(ParticleSystem p,float value){var e=p.emission;e.rateOverTime=value;}
    void Init()
    {
        motor=Source("Motor"+car.model);tires=Source("Pavement");air=Source("Air");skid=Source("Skid");exhaust=Source("Exhaust");
        fumes=Plume("Exhaust",new Vector3(.25f,.36f,car.Data.compact?-1:-2.51f));
        dust=Plume("Contact",Vector3.zero);tracks=new TrailRenderer[car.wheels.Length];
        for(int i=0;i<tracks.Length;i++)
        {
            var obj=new GameObject("Tread");obj.transform.SetParent(transform,false);
            var t=tracks[i]=obj.AddComponent<TrailRenderer>();t.emitting=false;t.time=5;t.minVertexDistance=.28f;
            t.alignment=LineAlignment.TransformZ;t.startWidth=t.endWidth=car.Data.bike?.11f:.206f;
            t.sharedMaterial=WorldKit.Mat(new Color(.084f,.071f,.051f));t.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
    void Glow(Renderer[] renderers,Color color)
    {
        block.Clear();block.SetColor("_EmissionColor",color);
        foreach(var r in renderers)r.SetPropertyBlock(block);
    }
    void Lights()
    {
        for(int j=0;j<car.beams.Length;j++)car.beams[j].enabled=car.headlights&&car.Health>0&&car.beams[j].gameObject.activeSelf;
        Glow(front,car.headlights&&car.Health>0?new Color(5,4.81f,4):Color.black);
        Glow(rear,car.active&&car.braking?Color.red*4:car.headlights?Color.red*.51f:Color.black);
        Glow(backing,car.engine&&car.Gear<0?Color.white*2:Color.black);
    }
    public void BreakAt(Vector3 local,float v)
    {
        if(v>8 && glass && !broken){glass.gameObject.SetActive(false);broken=true;Play("Glass");}
        if(local.z>.21f)
        {
            int i=local.x>0?car.beams.Length-1:0;
            car.beams[i].gameObject.SetActive(false);
            foreach(var f in front)if(f.transform.parent.name.EndsWith(i==0?"L":"R")||car.beams.Length==1)f.transform.parent.gameObject.SetActive(false);
        }
        if(v>11)foreach(var a in car.wheels)
            if((local.x<0==a.left||car.Data.bike)&&local.z>0==a.front){a.flat=true;a.wheel.radius=car.Data.radius*.76f;}
    }
    public void Repair()
    {
        if(glass)glass.gameObject.SetActive(true);broken=false;
        foreach(var l in car.beams)l.gameObject.SetActive(true);
        foreach(var r in front)r.transform.parent.gameObject.SetActive(true);
        buildup=0;Condition();Lights();
    }
    public void Condition()
    {
        if(car.Health<42 && !smoke)smoke=Plume("Radiator",new Vector3(0,1,car.Data.compact?.36f:1.53f));
        if(smoke)Rate(smoke,Mathf.Max(0,(42-car.Health)*.69f));
        float severity=1-car.Health*.01f;
        if(bonnet)
        {
            bonnet.localPosition=original+new Vector3(.069f,-.077f,-.137f)*severity;
            bonnet.localRotation=Quaternion.Euler(severity*9,0,severity*5);
        }
        block.Clear();block.SetColor("_BaseColor",Color.Lerp(Color.white,new Color(.41f,.297f,.211f),Mathf.Clamp01(buildup+severity*.44f)));
        foreach(var r in shell)r.SetPropertyBlock(block);
    }
    void Screen()
    {
        var g=new GameObject("Gear and fuel");g.transform.SetParent(transform,false);
        g.transform.localPosition=car.Data.compact?new Vector3(0,car.Data.bike?1.055f:.932f,.353f):new Vector3(-.46f,1.062f,.333f);
        cluster=g.AddComponent<TextMesh>();cluster.anchor=TextAnchor.MiddleCenter;cluster.alignment=TextAlignment.Center;
        cluster.characterSize=.00173f;cluster.fontSize=32;cluster.color=new Color(.5f,1,.84f);
        if(car.mirror && LivingRegion.Quality>0)
        {
            int width=LivingRegion.Quality==1?160:LivingRegion.Quality==2?320:512;
            feed=new RenderTexture(width,width/3,16);
            g=new GameObject("Rear lens");g.transform.SetParent(transform,false);
            rearView=g.AddComponent<Camera>();rearView.enabled=false;rearView.targetTexture=feed;rearView.fieldOfView=42;
            rearView.farClipPlane=LivingRegion.Quality*70;rearView.cullingMask=~(1<<EnemyTag.MinimapLayer);
            g.transform.localPosition=new Vector3(0,1.65f,-2.81f);g.transform.localRotation=Quaternion.Euler(7,180,0);
            panel=Display("Mirror glass",new Vector3(0,1.783f,.445f),.251f,.073f,feed,true);
        }
    }
    public GameObject Display(string label,Vector3 p,float x,float y,Texture texture,bool flip)
    {
        var go=new GameObject(label);go.transform.SetParent(transform,false);go.transform.localPosition=p;
        var mesh=new Mesh{name=label};
        mesh.vertices=new[]{new Vector3(-x,-y,0)*.5f,new Vector3(-x,y,0)*.5f,new Vector3(x,y,0)*.5f,new Vector3(x,-y,0)*.5f};
        mesh.triangles=new[]{0,1,2,0,2,3};
        mesh.uv=flip?new[]{Vector2.right,Vector2.one,Vector2.up,Vector2.zero}:new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterial=screenMaterial;rr.shadowCastingMode=ShadowCastingMode.Off;
        block.Clear();block.SetTexture("_BaseMap",texture);rr.SetPropertyBlock(block);
        return go;
    }
    public void Cockpit(bool state)
    {
        if(cockpit==state)return;
        cockpit=state;
        if(state&&!cluster)Screen();
        if(cluster)cluster.gameObject.SetActive(state);
        if(panel)panel.SetActive(state);
        if(rearView)rearView.enabled=false;
        foreach(var g in car.grips)g.gameObject.SetActive(state);
        car.levels.ForceLOD(state?0:-1);
    }
    public void Tick(float rain)
    {
        if(!car.active&&!motor)return;
        if(!motor)Init();
        if(!car.active)
        {
            foreach(var t in tracks)t.emitting=false;
            Rate(fumes,0);Rate(dust,0);Horn(false);
            Layer(motor,0);Layer(tires,0);Layer(air,0);Layer(skid,0);Layer(exhaust,0);Lights();return;
        }
        if(rearView)rearView.enabled=cockpit&&Time.frameCount%(LivingRegion.Quality==3?2:5)==0;
        float speed=Mathf.Clamp01(car.Kph/100);
        float rpm=car.RPM/6300;
        float compression=0;
        for(int i=0;i<tracks.Length;i++)
        {
            var a=car.wheels[i];var t=tracks[i];compression+=a.compression;
            t.emitting=a.contact&&car.Kph>3&&(car.Slip>.34f||car.Surface==Road.Mud||car.Surface==Road.Snow||car.handbrake);
            if(a.contact)t.transform.SetPositionAndRotation(a.hit.point+a.hit.normal*.017f,Quaternion.LookRotation(a.hit.normal,transform.forward));
        }
        if(Mathf.Abs(compression-suspension)>.68f&&speed>.1f&&Time.time>nextJolt){Play("Spring");nextJolt=Time.time+.31f;}
        suspension=compression;
        if(Time.time<updateAt)return;
        updateAt=Time.time+.07f;
        if(cockpit)cluster.text=car.engine?(car.Gear<0?"R":car.Gear.ToString())+"    "+(car.fuelOn?car.Fuel.ToString("0")+"%":"∞"):"OFF";
        Lights();
        if(last!=car.Surface)
        {
            last=car.Surface;tires.Stop();tires.clip=Sample(last==Road.Water?"Spray":last==Road.Asphalt||last==Road.Ice?"Pavement":"Gravel");
        }
        Layer(motor,car.engine?.33f+.16f*rpm:0,.53f+rpm*1.88f);
        Layer(exhaust,car.engine?.071f+rpm*.096f:0,.74f+rpm);
        Layer(air,speed*.19f);Layer(skid,Mathf.Clamp01(car.Slip-.21f)*speed*.64f);
        Layer(tires,speed*(.12f+.08f*rain+.019f*(int)last),.67f+speed*.54f+(int)last*.037f);
        Rate(fumes,car.engine?4+rpm*11:0);
        bool spray=last==Road.Water||rain>.5f;
        var main=dust.main;main.startColor=spray?new Color(.5f,.72f,.81f,.56f):last==Road.Snow?Color.white:new Color(.49f,.33f,.171f,.45f);
        var rearWheel=car.wheels[car.wheels.Length-1];if(rearWheel.contact)dust.transform.position=rearWheel.hit.point;
        Rate(dust,!rearWheel.contact||!spray&&last==Road.Asphalt?0:speed*(spray?120:51));
        if(last==Road.Mud||spray){buildup=Mathf.Clamp01(buildup+speed*(last==Road.Mud?.004f:-.002f));Condition();}
    }
    void OnDestroy()
    {
        if(rearView)rearView.targetTexture=null;
        if(feed){feed.Release();Destroy(feed);}
        if(panel)Destroy(panel.GetComponent<MeshFilter>().sharedMesh);
    }
}
