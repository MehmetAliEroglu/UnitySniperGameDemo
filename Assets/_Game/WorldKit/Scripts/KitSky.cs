using UnityEngine;
using UnityEngine.Rendering;

// Light, fog, sky and weather of a user's own world. Look() also serves the Scene view; the rest exists only while playing.
public sealed class KitSky : MonoBehaviour
{
    public static bool Dark{get;private set;}
    static Material sky;
    KitWorld world;
    Camera cam;
    ParticleSystem drops,flakes,dust;
    AudioSource rain,thunder;
    float hour,next,flash;

    public static void Look(KitWorld w,float hour,Vector3 eye,float scope=1,float flash=0)
    {
        if(!w)return;
        float altitude=Mathf.Sin((hour-6)*Mathf.PI/12),day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.14f,.16f,altitude));Dark=day<.5f;
        var sun=w.gunes;Vector3 l=Vector3.up;
        if(sun)
        {
            sun.transform.rotation=Quaternion.Euler(5+Mathf.Abs(altitude)*55,20+hour*7.5f+(Dark?180:0),0);
            sun.intensity=Mathf.Lerp(.24f,1.52f,day)*(1-w.bulut*.52f)+flash;
            sun.color=Color.Lerp(new Color(.46f,.61f,.92f),Color.Lerp(new Color(1,.55f,.24f),Color.white,Mathf.Clamp01(altitude*2.8f)),day);
            l=-sun.transform.forward;RenderSettings.sun=sun;
        }
        if(!sky){var s=Resources.Load<Shader>("Living/Horizon");if(s)sky=new Material(s){name="KitSky",hideFlags=HideFlags.HideAndDontSave};}
        if(sky&&RenderSettings.skybox!=sky)RenderSettings.skybox=sky;
        bool arid=w.iklim==KitWorld.Climate.Col||w.iklim==KitWorld.Climate.Kanyon;
        var air=arid?new Color(.80f,.72f,.60f):w.iklim==KitWorld.Climate.Kar?new Color(.74f,.80f,.88f):new Color(.64f,.74f,.82f);
        if(arid)air=Color.Lerp(air,new Color(.78f,.62f,.42f),w.toz);
        var fog=Color.Lerp(new Color(.071f,.098f,.153f),Color.Lerp(new Color(.91f,.63f,.43f),air,Mathf.Clamp01(altitude*3+w.bulut)),day);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=fog;
        RenderSettings.fogDensity=Mathf.Lerp(.0006f,.0062f,w.sis*w.sis)*Mathf.Lerp(.52f,1,scope);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=fog*.78f;RenderSettings.ambientEquatorColor=fog*.52f;RenderSettings.ambientGroundColor=fog*.29f;
        Shader.SetGlobalVector("_LWSun",new Vector4(l.x,l.y,l.z,day));
        Shader.SetGlobalVector("_LWAir",new Vector4(Mathf.Max(w.yagmur,w.iklim==KitWorld.Climate.Kar?0:w.karOrtusu*.2f),w.karOrtusu,w.bulut,w.yagmur));
        Shader.SetGlobalVector("_LWEye",new Vector4(eye.x,eye.y,eye.z,scope));
        Shader.SetGlobalVector("_LWWind",Application.isPlaying?Wind.Current:Quaternion.Euler(0,w.ruzgarYonu,0)*Vector3.forward*w.ruzgar);
    }
    public static void Begin(KitWorld w,Camera viewer)
    {
        var s=w.gameObject.AddComponent<KitSky>();s.world=w;s.cam=viewer;s.hour=w.saat;s.next=Time.time+9;
        viewer.clearFlags=CameraClearFlags.Skybox;
        if(w.gunes)w.gunes.shadows=LivingRegion.Quality==0?LightShadows.Hard:LightShadows.Soft;
        if(w.karYagisi>0)s.flakes=s.Emitter(WeatherFX.Kind.Snow,w.karYagisi*900);
        if(w.toz>0)s.dust=s.Emitter(WeatherFX.Kind.Dust,w.toz*420);
        if(w.yagmur>0)
        {
            s.drops=s.Emitter(WeatherFX.Kind.Snow,w.yagmur*2480);
            var main=s.drops.main;main.startLifetime=1.37f;main.startSize=.029f;main.maxParticles=4100;main.startColor=new Color(.74f,.86f,1,.48f);
            var vel=s.drops.velocityOverLifetime;vel.y=new ParticleSystem.MinMaxCurve(-23,-18);
            var shape=s.drops.shape;shape.scale=new Vector3(34,1,34);var noise=s.drops.noise;noise.enabled=false;
            var r=s.drops.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.016f;
            s.rain=s.Bed("Downpour",true);if(w.yagmur>.75f)s.thunder=s.Bed("Thunder",false);
        }
        Look(w,s.hour,viewer.transform.position);DynamicGI.UpdateEnvironment();
    }
    AudioSource Bed(string clip,bool loop)
    {
        var host=FindAnyObjectByType<AmbienceDirector>();var a=(host?host.gameObject:gameObject).AddComponent<AudioSource>();
        a.clip=Resources.Load<AudioClip>("Living/"+clip);a.loop=loop;a.volume=loop?0:.73f;if(loop)a.Play();return a;
    }
    ParticleSystem Emitter(WeatherFX.Kind kind,float rate)
    {
        var fx=WeatherFX.Create(kind,cam.transform);fx.transform.SetParent(transform,true);
        var p=fx.GetComponent<ParticleSystem>();rates[p]=rate;return p;
    }
    readonly System.Collections.Generic.Dictionary<ParticleSystem,float> rates=new();
    void LateUpdate()
    {
        if(!cam||GameTime.Paused)return;
        if(world.saatSuresi>0)hour=(hour+Time.deltaTime/world.saatSuresi)%24;
        if(thunder&&Time.time>next){flash=1;next=Time.time+Random.Range(14f,40f);thunder.PlayDelayed(1.4f);}
        flash=Mathf.MoveTowards(flash,0,Time.deltaTime*3.8f);
        Vector3 p=cam.transform.position;bool inside=KitHome.Indoors(p);
        Look(world,hour,p,Mathf.Clamp(cam.fieldOfView/52,.31f,1),flash);
        foreach(var r in rates)if(r.Key){var e=r.Key.emission;e.rateOverTime=inside?0:r.Value;}
        if(rain)rain.volume=Mathf.MoveTowards(rain.volume,world.yagmur*(inside?.12f:.5f),Time.deltaTime*.3f);
    }
}
