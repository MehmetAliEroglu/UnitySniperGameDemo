using UnityEngine;

/// <summary>Kamp ateşi, yanan araç enkazı ya da yalnızca duman. Oyun başlayınca görünür.</summary>
[AddComponentMenu("Dünya Kurucu/Ateş ve duman")]
public sealed class KitFire : MonoBehaviour
{
    public bool alev=true,duman=true;
    [Range(.3f,5)] public float boyut=1;
    [Range(0,1),Tooltip("0 açık gri, 1 kara duman")] public float karalik=.3f;
    static Material puff;
    Light glow;
    void Start()
    {
        if(!puff)
        {
            // The same soft sprite that the weather already uses.
            var probe=WeatherFX.Create(WeatherFX.Kind.Dust,transform);puff=probe.GetComponentInChildren<ParticleSystemRenderer>().sharedMaterial;Destroy(probe.gameObject);
        }
        float k=Mathf.Lerp(.5f,.07f,karalik);
        if(duman)
        {
            var p=Make("Duman",Vector3.up*.7f*boyut,.5f*boyut,3.4f+boyut,4+boyut*2,new Color(k,k,k*1.03f,Mathf.Lerp(.22f,.42f,karalik)),.08f*boyut);
            var main=p.main;main.startSpeed=.7f+.5f*boyut;
        }
        if(!alev)return;
        var f=Make("Alev",Vector3.up*.16f*boyut,.34f*boyut,.55f,26,new Color(1,.46f,.10f,.75f),.22f*boyut);
        var size=f.sizeOverLifetime;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.8f),new Keyframe(1,.15f)));
        glow=new GameObject("Işık").AddComponent<Light>();glow.transform.SetParent(transform,false);glow.transform.localPosition=Vector3.up*.8f*boyut;
        glow.color=new Color(1,.55f,.22f);glow.range=7*boyut;glow.shadows=LightShadows.None;
    }
    void Update(){if(glow)glow.intensity=(KitSky.Dark?3.4f:1.1f)*(.8f+.35f*Mathf.PerlinNoise(Time.time*7,boyut*9));}
    ParticleSystem Make(string id,Vector3 at,float size,float life,float rate,Color tint,float radius)
    {
        var go=new GameObject(id);go.transform.SetParent(transform,false);go.transform.localPosition=at;
        var p=go.AddComponent<ParticleSystem>();
        var main=p.main;main.startLifetime=life;main.startSpeed=.9f;main.startSize=new ParticleSystem.MinMaxCurve(size*.7f,size*1.3f);
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);main.maxParticles=90;main.startColor=tint;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=p.emission;e.rateOverTime=rate;
        var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=7;shape.radius=Mathf.Max(.02f,radius);shape.rotation=new Vector3(-90,0,0);
        var grow=p.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.45f),new Keyframe(1,2.6f)));
        var drift=p.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;
        var wind=Vector3.ClampMagnitude(Wind.Current,4)*.4f;
        drift.x=new ParticleSystem.MinMaxCurve(wind.x);drift.y=new ParticleSystem.MinMaxCurve(.25f);drift.z=new ParticleSystem.MinMaxCurve(wind.z);
        var fade=p.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
        fade.color=g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial=puff;return p;
    }
    void OnDrawGizmos(){Gizmos.color=alev?new Color(1,.5f,.1f):Color.gray;Gizmos.DrawWireSphere(transform.position+Vector3.up*.4f*boyut,.35f*boyut);}
}
