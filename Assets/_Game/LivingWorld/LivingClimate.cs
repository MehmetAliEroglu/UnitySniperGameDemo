using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Operations;

// Local visual time and weather. Never write Wind.Current, AI visibility or timeScale.
public sealed class LivingClimate : MonoBehaviour
{
    public static readonly string[] Names={"Yerel","Açık","Sis","Kar","Kum fırtınası","Parçalı","Çiseleme","Kapalı","Sağanak","Fırtına","Tipi"};
    static readonly float[] Sky={0,.03f,.7f,.82f,.51f,.41f,.76f,.94f,.98f,1,1};
    static readonly float[] Mist={0,.00073f,.0038f,.002f,.004f,.0011f,.0016f,.00145f,.0022f,.0029f,.0047f};
    static readonly int[] Dry={1,4,5,1,2,7},Cold={3,10,1,5,7,2},Mild={1,2,5,6,7,8,9};
    public bool indoors,dark;
    public float wet,snow;
    public float Rain=>rainfall;
    Land w;
    Camera cam;
    Light sun;
    Material oldSky,sky;
    VolumeProfile profile;
    Vector3 waterfall;
    ParticleSystem drops,dust,flakes;
    AudioSource rain,leaves,river,insects,storm;
    AudioReverbZone room;
    float hours,next,cloud,rainfall,snowfall,dustiness,fog,thunder,flash;
    Stream64 skySeed;
    int state;
    public void Begin(Land world,Camera viewer,int tier,Vector3 fall)
    {
        w=world;cam=viewer;waterfall=fall;
        skySeed=w.Stream(StreamId.SkySeed);state=w.weather;next=Time.time+115;
        hours=new[]{6.65f,13,17.42f,23}[w.cfg.v[9]];
        sun=RenderSettings.sun;
        cam.clearFlags=CameraClearFlags.Skybox;
        if(!sun){sun=new GameObject("Valley light").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.type=LightType.Directional;}
        sun.shadows=tier==0?LightShadows.Hard:LightShadows.Soft;
        oldSky=RenderSettings.skybox;sky=new Material(Resources.Load<Shader>("Living/Horizon"));RenderSettings.skybox=sky;
        var cameraData=cam.GetUniversalAdditionalCameraData();cameraData.requiresDepthTexture=true;cameraData.renderPostProcessing=true;
        var volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=2;
        profile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var grade=profile.Add<ColorAdjustments>();
        grade.colorFilter.Override(OperationTerrain.Hex(new[]{"EFFFE9","FFF2DE","E7F2FF","FFE9CD","FFDFCA","ECEFE8","E5F6FF","FFF6DA","EDF2FB"}[w.cfg.Biome]));
        grade.saturation.Override(w.cfg.Biome==1?4:-4);
        if(tier>0){var bloom=profile.Add<Bloom>();bloom.threshold.Override(1.27f);bloom.intensity.Override(.105f);}
        flakes=Emitter(WeatherFX.Kind.Snow);dust=Emitter(WeatherFX.Kind.Dust);
        drops=Emitter(WeatherFX.Kind.Snow);
        var main=drops.main;main.startLifetime=1.37f;main.startSize=.029f;main.maxParticles=4100;
        main.startColor=new Color(.74f,.86f,1,.48f);
        var vel=drops.velocityOverLifetime;vel.y=new ParticleSystem.MinMaxCurve(-23,-18);
        var shape=drops.shape;shape.scale=new Vector3(34,1,34);
        var noise=drops.noise;noise.enabled=false;
        var rr=drops.GetComponent<ParticleSystemRenderer>();rr.renderMode=ParticleSystemRenderMode.Stretch;rr.velocityScale=.016f;
        var host=FindAnyObjectByType<AmbienceDirector>();
        GameObject audioRoot=host?host.gameObject:gameObject;
        AudioSource Bed(AudioClip clip,bool loop=true)
        {
            var s=audioRoot.AddComponent<AudioSource>();s.clip=clip;s.loop=loop;s.volume=loop?0:.73f;
            if(loop)s.Play();return s;
        }
        leaves=Bed(Resources.Load<AudioClip>("Living/Canopy"));river=Bed(Resources.Load<AudioClip>("Living/Rapids"));
        rain=Bed(Resources.Load<AudioClip>("Living/Downpour"));storm=Bed(Resources.Load<AudioClip>("Living/Thunder"),false);
        insects=Bed(AmbienceSynth.Crickets);
        room=cam.gameObject.AddComponent<AudioReverbZone>();room.reverbPreset=AudioReverbPreset.Room;
        room.minDistance=1;room.maxDistance=3;room.enabled=false;
        skySeed.Next();cloud=Sky[state];fog=Mist[state];thunder=Time.time+5;
    }
    ParticleSystem Emitter(WeatherFX.Kind k)
    {
        var fx=WeatherFX.Create(k,cam.transform);fx.transform.SetParent(transform,false);
        var p=fx.GetComponent<ParticleSystem>();Rate(p,0);return p;
    }
    static void Rate(ParticleSystem p,float value){var e=p.emission;e.rateOverTime=value;}
    static void Mix(AudioSource s,float value){if(s)s.volume=Mathf.MoveTowards(s.volume,value,Time.deltaTime*.18f);}
    void Update()
    {
        if(!cam||GameTime.Paused)return;
        float dt=Time.deltaTime;
        hours=(hours+dt/75)%24;
        if(Time.time>next)
        {
            var bank=w.cfg.Biome==2?Cold:w.cfg.Biome==3||w.cfg.Biome==4?Dry:Mild;
            state=bank[skySeed.Pick(bank.Length)];next=Time.time+90+skySeed.Pick(135);
        }
        float Blend(float a,float b)=>Mathf.MoveTowards(a,b,.043f*dt);
        cloud=Blend(cloud,Sky[state]);rainfall=Blend(rainfall,state==6?.31f:state==8||state==9?1:0);
        snowfall=Blend(snowfall,state==10?1:state==3?.48f:0);
        dustiness=Blend(dustiness,state==4?1:.024f);
        fog=Mathf.MoveTowards(fog,Mist[state],dt*.000085f);
        wet=Mathf.Clamp01(wet+dt*(rainfall*.042f-.006f));
        snow=Mathf.Clamp01(snow+dt*(snowfall*.013f-.0017f));
        float angle=(hours-6)*Mathf.PI/12;
        float altitude=Mathf.Sin(angle);
        float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.14f,.16f,altitude));
        dark=day<.5f;
        if(state==9 && Time.time>thunder)
        {
            flash=1;thunder=Time.time+13+skySeed.Pick(25);
            if(storm)storm.PlayDelayed(1.38f);
        }
        flash=Mathf.MoveTowards(flash,0,dt*3.8f);
        sun.transform.rotation=Quaternion.Euler(5+Mathf.Abs(altitude)*55,20+hours*7.5f+(dark?180:0),0);
        sun.intensity=Mathf.Lerp(.24f,1.52f,day)*(1-cloud*.52f)+flash;
        sun.color=Color.Lerp(new Color(.46f,.61f,.92f),Color.Lerp(new Color(1,.55f,.24f),Color.white,Mathf.Clamp01(altitude*2.8f)),day);
        Vector3 p=cam.transform.position,l=-sun.transform.forward;
        float scope=Mathf.Clamp(cam.fieldOfView/52,.31f,1);
        RenderSettings.fogDensity=fog*Mathf.Lerp(.52f,1,scope);
        RenderSettings.fogColor=Color.Lerp(new Color(.071f,.098f,.153f),Color.Lerp(new Color(.91f,.63f,.43f),new Color(.64f,.74f,.82f),Mathf.Clamp01(altitude*3+cloud)),day);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=RenderSettings.fogColor*.78f;
        RenderSettings.ambientEquatorColor=RenderSettings.fogColor*.52f;RenderSettings.ambientGroundColor=RenderSettings.fogColor*.29f;
        Shader.SetGlobalVector("_LWSun",new Vector4(l.x,l.y,l.z,day));
        Shader.SetGlobalVector("_LWAir",new Vector4(wet,snow,cloud,rainfall));
        Shader.SetGlobalVector("_LWEye",new Vector4(p.x,p.y,p.z,scope));
        Shader.SetGlobalVector("_LWWind",Wind.Current);
        float outside=indoors?0:1;
        Rate(drops,rainfall*2480*outside);Rate(flakes,snowfall*855*outside);Rate(dust,dustiness*380*outside);
        int x=Mathf.Clamp(Mathf.RoundToInt(p.x/w.step)+w.n/2,1,w.n-1);
        int z=Mathf.Clamp(Mathf.RoundToInt(p.z/w.step)+w.n/2,1,w.n-1);
        int cell=w.Cell(x,z);
        float water=w.cfg.v[7]==0?0:Mathf.Clamp01(1-(p.y-w.Sea(z)*.01f)/8);
        float falls=waterfall==Vector3.zero?0:Mathf.Clamp01(1-Vector3.Distance(p,waterfall)/39);
        float gain=indoors?.21f:1;
        Mix(leaves,w.cover[cell]/255f*gain*Mathf.Min(.42f,.16f+Wind.Speed*.045f));
        Mix(insects,(1-day)*gain*.13f);Mix(rain,rainfall*gain*.51f);
        Mix(river,(water*.25f+falls*.51f)*gain);room.enabled=indoors;
    }
    void OnDestroy()
    {
        if(RenderSettings.skybox==sky)RenderSettings.skybox=oldSky;
        if(sky)Destroy(sky);
        if(room)Destroy(room);
        if(profile){foreach(var c in profile.components)Destroy(c);Destroy(profile);}
        foreach(var a in new[]{rain,leaves,river,insects,storm})if(a)Destroy(a);
    }
}
