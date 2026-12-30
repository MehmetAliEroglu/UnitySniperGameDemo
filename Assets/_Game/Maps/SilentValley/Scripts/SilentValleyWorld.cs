using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class SilentValleyWorld : MonoBehaviour
{
    Material water;
    Mesh surface;

    public static void Populate(WorldKit kit, WorldLayout layout, bool preview)
    {
        layout.focus=new Vector3(-244,25,0);
        var stream=SilentValleyStream.Build(kit.root,preview,layout.focus);
        var world=kit.root.gameObject.AddComponent<SilentValleyWorld>();
        world.River();
        layout.playerSpawn=stream.Ground(-541,347);
        layout.playerYaw=139.4f;
        layout.extraction=stream.Ground(387,-332);
        layout.sightRange=148;
        layout.style=WorldBuilder.DesertStyle();
        layout.style.uniform=new Color(.33f,.36f,.24f);
        layout.style.helmet=new Color(.23f,.26f,.21f);
        layout.style.vest=new Color(.22f,.19f,.15f);
        layout.style.vipCoat=new Color(.35f,.19f,.13f);

        void Guard(int x,int z,float yaw,bool vip=false,int dx=0,int dz=0,bool sniper=false)
        {
            var p=stream.Ground(x,z);
            bool still=dx==0 && dz==0;
            layout.soldiers.Add(new SoldierSpawn{
                position=p, yaw=yaw, stationary=still, isVip=vip, sniper=sniper,
                route=still?null:new[]{p,stream.Ground(x+dx,z+dz)}
            });
        }
        Guard(-244,0,95,true);
        Guard(-280,-4,90,dx:68);
        Guard(-240,39,180,dz:-66);
        Guard(-200,4,270,dx:-25);
        if(preview)return;
        Guard(-309,198,165,sniper:true);
        Guard(-694,530,0,dz:28);
        Guard(-426,-577,270,dx:35);
        Guard(324,404,225,true);
        Guard(305,398,90,dx:48);
        Guard(327,354,0,dz:85);
        Guard(288,406,90,dx:21);
        Guard(341,433,210,sniper:true);
        Guard(604,96,90,dx:63);
        Guard(421,-350,0,dz:24);
        Guard(383,-324,270,dx:-33);
        foreach(var p in new[]{new Vector2(-266,5),new Vector2(311,416),new Vector2(308,389),
                              new Vector2(621,100),new Vector2(380,-347),new Vector2(-399,-581)})
            layout.coverPoints.Add(stream.Ground(p.x,p.y));
        for (int i=0;i<5;i++)
        {
            var lantern=new GameObject("Ocak lambası").AddComponent<Light>();
            lantern.transform.SetParent(kit.root,false);
            lantern.transform.localPosition=new Vector3(-672,56.96f,-172+i*16);
            lantern.type=LightType.Point;
            lantern.color=new Color(1,.6f,.29f);
            lantern.range=10;
            lantern.intensity=3.8f;
            lantern.shadows=LightShadows.None;
        }
        world.Configure(layout);
    }

    void Configure(WorldLayout layout)
    {
        var camera=Camera.main;
        if(camera)
        {
            camera.farClipPlane=2250;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        }
        var volume=gameObject.AddComponent<Volume>();
        volume.priority=12;
        volume.isGlobal=true;
        volume.profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom=volume.profile.Add<Bloom>();
        bloom.intensity.Override(.115f);
        bloom.threshold.Override(1.32f);
        var grade=volume.profile.Add<ColorAdjustments>();
        grade.saturation.Override(-5f);
        grade.contrast.Override(4f);
        // Kendi harita ekranımız: paketin topoğrafya çizimi, hedef bölgeleri işaretli
        var map=FindAnyObjectByType<FullMapController>();
        if(!map) return;
        var targets=new System.Collections.Generic.List<Vector3>();
        foreach(var guard in layout.soldiers) if(guard.isVip) targets.Add(guard.position);
        map.UseSurvey(Resources.Load<Texture2D>("SilentValley/Survey"),2000,2560,targets);
    }

    void River()
    {
        var go=new GameObject("Voda",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(transform,false);
        surface=new Mesh { name="Voda",
            vertices=new[]{new Vector3(-108,7,-1088),new Vector3(-108,7,1088),
                           new Vector3(108,7,1088),new Vector3(108,7,-1088)},
            triangles=new[]{0,1,2,0,2,3} };
        go.GetComponent<MeshFilter>().sharedMesh=surface;
        water=new Material(Resources.Load<Shader>("SilentValley/Current"));
        water.SetTexture("_BumpMap",Resources.Load<Material>("SilentValley/Grain").GetTexture("_BumpMap"));
        var r=go.GetComponent<MeshRenderer>();
        r.sharedMaterial=water;
        r.shadowCastingMode=ShadowCastingMode.Off;
    }

    void OnDestroy()
    {
        if(surface) Destroy(surface);
        if(water) Destroy(water);
    }
}
