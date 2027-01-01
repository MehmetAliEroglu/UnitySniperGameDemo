using System.Collections.Generic;
using UnityEngine;

// Hands a user's own world over to the game: player, soldiers, objectives, sky, map. Called by LevelDirector.
public static class KitPlay
{
    public static WorldLayout Build(FixedControllerPro player,out List<EnemyHealth> vips)
    {
        vips=new List<EnemyHealth>();var world=KitWorld.Current;
        if(!world)throw new System.InvalidOperationException("Dünya sahnesi bulunamadı");
        if(KitSolver.Dirty)KitSolver.Solve();
        var own=world.gameObject.scene;
        // The builder's preview camera and the lights of the game scene would double everything.
        foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(c.gameObject.scene==own)c.gameObject.SetActive(false);
        foreach(var a in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))if(a.gameObject.scene==own)a.enabled=false;
        if(!world.gunes){world.gunes=new GameObject("Güneş").AddComponent<Light>();world.gunes.type=LightType.Directional;world.gunes.transform.SetParent(world.transform,false);}
        foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(l.type==LightType.Directional&&l!=world.gunes)l.enabled=false;

        var layout=new WorldLayout{theme=world.Theme,sightRange=world.gorusMesafesi};
        layout.style=new SoldierStyle{uniform=new Color(.34f,.37f,.24f),vest=Color.gray,helmet=Color.gray,skin=new Color(.69f,.51f,.38f),vipCoat=new Color(.2f,.23f,.2f),vipHat=Color.red,
            character=world.iklim==KitWorld.Climate.Kar?"BlueSoldier_Male":"Soldier_Male",vipCharacter="Suit_Male",headlamp=world.Night};
        KitMark start=null;
        foreach(var m in Object.FindObjectsByType<KitMark>(FindObjectsSortMode.InstanceID))
        {
            if(m.tur==KitMark.Kind.Baslangic)start??=m;
            else if(m.tur==KitMark.Kind.Kacis)layout.extraction??=m.transform.position;
            else layout.coverPoints.Add(m.transform.position);
        }
        if(start){layout.playerSpawn=start.transform.position;layout.playerYaw=start.transform.eulerAngles.y;}
        else
        {
            Debug.LogWarning("Sahnede oyuncu başlangıcı yok, dünyanın ortasında başlıyorsun. Dünya Kurucu > İşaretler > Oyuncu başlangıcı.");
            layout.playerSpawn=KitSolver.Land?KitSolver.Land.Origin:Vector3.zero;layout.playerSpawn.y=KitSolver.Height(layout.playerSpawn);
        }
        SoldierBrain.SetCoverPoints(layout.coverPoints);
        var root=new GameObject(world.RootName);
        foreach(var k in Object.FindObjectsByType<KitSoldier>(FindObjectsSortMode.InstanceID))
        {
            var spawn=k.Spawn();layout.soldiers.Add(spawn);
            var brain=SoldierFactory.Create(spawn,layout.style,root.transform,k.gorus>0?k.gorus:layout.sightRange,false,k.zirhli);
            if(!brain)continue;
            if(k.rol==KitSoldier.Role.Nisanci)brain.Prone=k.yatarak;
            if(k.Clip!=null)
            {
                // Out from under a vehicle the way the feet point.
                brain.Assign(k.Clip,k.transform.position+k.transform.forward*(k.Clip=="RepairUnder"?1.9f:0));
                var look=brain.GetComponentInChildren<KuzgunVisual>();
                var prefab=look?Resources.Load<KuzgunVisual>(KuzgunVisual.Library+look.outfit):null;
                if(prefab)KitTool.Give(prefab,look,k.Clip,brain);
            }
            if(spawn.isVip)vips.Add(brain.GetComponent<EnemyHealth>());
            k.gameObject.SetActive(false);
        }
        Garage(player,world,layout,root.transform);
        var land=KitSolver.Land;
        if(player)
        {
            player.Teleport(layout.playerSpawn+Vector3.up*.05f,layout.playerYaw);
            if(player.playerCamera)
            {
                KitSky.Begin(world,player.playerCamera);
                if(land&&land.relief!=null)KitMeadow.Begin(land,world,player.playerCamera);
            }
        }
        float half=land?land.Size*.5f:200;var mid=land?land.Origin:Vector3.zero;
        foreach(var map in Object.FindObjectsByType<FullMapController>(FindObjectsSortMode.None))
        {
            map.worldMin=new Vector2(mid.x-half,mid.z-half);map.worldMax=new Vector2(mid.x+half,mid.z+half);
            if(map.fullMapCamera)map.fullMapCamera.farClipPlane=Mathf.Max(map.fullMapCamera.farClipPlane,1400);
        }
        FullMapView.Lift=300;                       // above every mountain the kit can make
        return layout;
    }
    // Vehicles the player can get into, with fuel and repair points. A world without them gets no motor pool at all.
    static void Garage(FixedControllerPro player,KitWorld world,WorldLayout layout,Transform root)
    {
        var cars=Object.FindObjectsByType<KitCar>(FindObjectsSortMode.InstanceID);var stock=Object.FindObjectsByType<KitSupply>(FindObjectsSortMode.InstanceID);
        if(cars.Length==0&&stock.Length==0)return;
        var field=new KitField(world,layout.playerSpawn,layout.extraction);
        var pool=DriveSession.Open(root,field,player);if(!pool){field.Release();return;}
        Physics.SyncTransforms();
        foreach(var s in stock)s.Spawn(pool);
        foreach(var c in cars)c.Spawn(pool);
        pool.Ready();pool.gameObject.AddComponent<KitGarage>().field=field;
    }
}
