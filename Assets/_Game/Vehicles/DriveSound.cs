using System.Collections.Generic;
using Roaming;
using UnityEngine;

/// <summary>
/// Sound of one vehicle. The engine is three loops (idle, low, high revs) that fade into each other; pitch follows revs and throttle.
/// Outside everything is 3D and fades with distance; in the cabin the same sources turn muffled and close.
/// Clips: Resources/Drive/Sounds/&lt;vehicle&gt;/ first, then Sounds/Common/, then the project's own synthesized ones in Drive/.
/// Loudness, distances and cutoffs: DriveTuning.Sound.
/// </summary>
public sealed class DriveSound
{
    readonly DriveCar car;
    readonly AudioSource idle,low,high,exhaust,tires,air,skid,brake,body,one;
    readonly AudioLowPassFilter filter;
    readonly bool layered;
    AudioSource horn;
    float inside,load,rev,popAt;
    Road ground;
    static readonly Dictionary<string,AudioClip> clips=new();
    static AnimationCurve rolloff;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){clips.Clear();rolloff=null;}

    public DriveSound(DriveCar owner)
    {
        car=owner;
        // The low pass works on every source of its object, so cabin-muffled sounds live on their own child.
        var bay=new GameObject("Engine sound");bay.transform.SetParent(car.transform,false);
        bay.transform.localPosition=car.effects.engineAt;
        filter=bay.AddComponent<AudioLowPassFilter>();filter.cutoffFrequency=DriveTuning.Sound.OutsideCutoff;
        idle=Source(bay,Find("Idle"));low=Source(bay,Find("Low"));high=Source(bay,Find("High"));
        layered=idle.clip&&low.clip&&high.clip;
        if(!layered){idle.clip=high.clip=null;low.clip=Find("Motor"+car.model);}
        exhaust=Source(bay,Find("Exhaust"));tires=Source(bay,Find("Pavement"));air=Source(bay,Find("Air"));
        skid=Source(bay,Find("Skid"));brake=Source(bay,Find("Brake"));body=Source(bay,null);
        one=Source(car.gameObject,null);
    }
    AudioClip Find(string name)
    {
        string key=car.Data.key+"/"+name;
        if(clips.TryGetValue(key,out var clip))return clip;
        clip=Resources.Load<AudioClip>("Drive/Sounds/"+key);
        if(!clip)clip=Resources.Load<AudioClip>("Drive/Sounds/Common/"+name);
        if(!clip)clip=Resources.Load<AudioClip>("Drive/"+name);
        return clips[key]=clip;
    }
    static AudioSource Source(GameObject host,AudioClip clip)
    {
        var a=host.AddComponent<AudioSource>();
        a.playOnAwake=false;a.clip=clip;a.loop=clip;a.volume=clip?0:1;
        a.spatialBlend=1;a.dopplerLevel=0;a.spread=25;             // the listener rides along: doppler would only make the pitch tremble
        a.maxDistance=DriveTuning.Sound.Far;a.rolloffMode=AudioRolloffMode.Custom;
        a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,rolloff??=Rolloff());
        return a;
    }
    /// <summary>Near/distance like in air, and really silent at Far.</summary>
    static AnimationCurve Rolloff()
    {
        float near=DriveTuning.Sound.Near/DriveTuning.Sound.Far;
        var keys=new List<Keyframe>{new(0,1)};
        for(int i=0;i<=12;i++)
        {
            float x=near*Mathf.Pow(1/near,i/12f);
            keys.Add(new Keyframe(x,i==12?0:near/x*(1-Mathf.Pow(x,3))));
        }
        var c=new AnimationCurve(keys.ToArray());
        for(int i=0;i<keys.Count;i++)c.SmoothTangents(i,0);
        return c;
    }

    // ---------------------------------------------------------------- single sounds
    public void Play(string key,float volume=1)
    {
        var clip=Find(key);if(!clip)return;
        bool ignition=key=="Start"||key=="Off";
        (ignition||key=="Exhaust"?body:one).PlayOneShot(clip,(ignition?DriveTuning.Sound.StartOff:.57f)*volume);
    }
    public void Impact(float speed)
    {
        float t=Mathf.Clamp01(speed/14);
        var clip=(t>.55f?Find("ImpactHeavy"):Find("ImpactLight"));if(!clip)clip=Find("Impact");
        if(clip)one.PlayOneShot(clip,DriveTuning.Sound.Impact*Mathf.Lerp(.35f,1,t));
    }
    /// <summary>A person was hit: dull, without sheet metal.</summary>
    public void Body(float speed)
    {
        var clip=Find("Body");if(!clip)clip=Sfx.Impact;
        one.PlayOneShot(clip,Mathf.Lerp(.3f,.8f,Mathf.Clamp01(speed/14)));
    }
    public void Horn(bool pressed)
    {
        if(!horn&&pressed)horn=Source(filter.gameObject,Find("Horn"));
        if(!horn)return;
        horn.volume=pressed?.59f:0;
        if(pressed&&!horn.isPlaying)horn.Play();
        if(!pressed&&horn.isPlaying)horn.Stop();
    }

    // ---------------------------------------------------------------- loops
    static void Layer(AudioSource a,float volume,float pitch,float k)
    {
        if(!a.clip)return;
        a.volume=Mathf.Lerp(a.volume,volume,k);a.pitch=pitch;
        if(volume>.002f&&!a.isPlaying)a.Play();
        else if(volume<=.002f&&a.volume<.004f&&a.isPlaying){a.volume=0;a.Stop();}
    }
    public void Silence()
    {
        Horn(false);
        foreach(var a in new[]{idle,low,high,exhaust,tires,air,skid,brake})if(a.isPlaying){a.volume=0;a.Stop();}
        inside=0;filter.cutoffFrequency=DriveTuning.Sound.OutsideCutoff;
    }
    /// <summary>Every rendered frame, so volume and pitch never move in audible steps.</summary>
    public void Tick(bool cockpit,float dt)
    {
        if(dt<=0)return;
        float k=1-Mathf.Exp(-dt*DriveTuning.Sound.FadeRate);
        bool open=car.Data.compact;
        // ---- where the listener is
        inside=Mathf.MoveTowards(inside,cockpit?1:0,dt*6);
        float cutoff=open?DriveTuning.Sound.CabinCutoffOpen:DriveTuning.Sound.CabinCutoff;
        filter.cutoffFrequency=DriveTuning.Sound.OutsideCutoff*Mathf.Pow(cutoff/DriveTuning.Sound.OutsideCutoff,inside);
        float blend=Mathf.Lerp(1,DriveTuning.Sound.CabinBlend,inside),master=Mathf.Lerp(1,open?1:DriveTuning.Sound.CabinVolume,inside);
        idle.spatialBlend=low.spatialBlend=high.spatialBlend=exhaust.spatialBlend=tires.spatialBlend=air.spatialBlend=
            skid.spatialBlend=brake.spatialBlend=body.spatialBlend=one.spatialBlend=blend;

        // ---- engine
        bool run=car.engine&&car.Ignition>=1;
        float was=load;
        load+=(car.Train.Load-load)*k;rev+=(EngineMix.Rev(car.RPM)-rev)*k;
        float misfire=run&&car.Health<30?1-.22f*Mathf.PerlinNoise(Time.time*9,0):1;
        float volume=run?EngineMix.Volume(rev,load)*master:0;
        if(layered)
        {
            EngineMix.Weights(rev,out float a,out float b,out float c);
            float rpm=Powertrain.Idle+rev*(Powertrain.Redline-Powertrain.Idle);
            Layer(idle,a*volume,EngineMix.Pitch(car.model,0,rpm,load)*misfire,k);
            Layer(low,b*volume,EngineMix.Pitch(car.model,1,rpm,load)*misfire,k);
            Layer(high,c*volume,EngineMix.Pitch(car.model,2,rpm,load)*misfire,k);
        }
        else Layer(low,volume,(.78f+rev*1.6f)*misfire,k);
        Layer(exhaust,run?(.05f+rev*.07f+load*.10f)*(layered?.45f:1)*master:0,.74f+rev,k);
        // Overrun crackle when the throttle closes at high revs.
        if(run&&was-load>.02f&&car.Train.Load<.1f&&load>.4f&&rev>.6f&&Time.time>popAt){Play("Exhaust",.5f);popAt=Time.time+1.1f;}

        // ---- road, wind, tyres, brakes
        if(ground!=car.Surface)
        {
            ground=car.Surface;bool play=tires.isPlaying;
            tires.clip=Find(ground==Road.Water?"Spray":ground==Road.Asphalt||ground==Road.Ice?"Pavement":"Gravel");if(play)tires.Play();
        }
        float speed=Mathf.Clamp01(car.Kph/100);
        bool hard=ground==Road.Asphalt||ground==Road.Rock;
        Layer(air,speed*speed*.26f*master,.8f+speed*.5f,k);
        Layer(tires,car.Grounded?speed*(.13f+.10f*car.Wet+.02f*(int)ground)*master:0,.67f+speed*.54f+(int)ground*.03f,k);
        Layer(skid,hard?Mathf.Clamp01((car.Skid-.24f)*1.6f)*.5f*master:0,.9f+speed*.25f,k);
        float stopping=car.braking&&car.Grounded&&(hard||ground==Road.Dirt)
            ?Mathf.InverseLerp(DriveTuning.Sound.BrakeFromKph,DriveTuning.Sound.BrakeFullKph,car.Kph):0;
        Layer(brake,Mathf.Sqrt(stopping)*DriveTuning.Sound.Brake*master,.88f+.2f*speed,k);
    }
}
