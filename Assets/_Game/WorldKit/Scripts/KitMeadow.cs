using System;
using System.Collections.Generic;
using UnityEngine;
using Operations;

// Woods and grass of a user's own world while playing: instanced, streamed around the camera.
public sealed class KitMeadow : LivingScenery
{
    sealed class Patch { public Bounds box; public bool any; public float reach=3; public readonly List<Item> items=new(); }
    readonly Dictionary<int,Patch> woods=new();
    readonly Dictionary<int,Patch> lawn=new();
    KitLand land;
    KitWorld world;
    const float Tile=24;
    public static void Begin(KitLand land,KitWorld world,Camera viewer)
    {
        var go=new GameObject("Orman ve çimen");var s=go.AddComponent<KitMeadow>();
        s.land=land;s.world=world;s.cam=viewer;s.eye=viewer.transform;s.tier=LivingRegion.Quality;
        try
        {
            Material flora=KitLook.Get(KitLook.Cloth.Flora),frost=KitLook.Get(KitLook.Cloth.Frost);
            s.Read("Floor",id=>flora);s.Read("Grove",id=>flora);s.Read("Alpine",id=>id.StartsWith("Fir")?frost:null);s.Complete();
        }
        catch(Exception ex){Debug.LogException(ex);s.enabled=false;return;}
        foreach(var g in FindObjectsByType<KitGrove>(FindObjectsSortMode.None))foreach(var q in g.plants)
            s.Plant(s.woods,q.p,48,new Item(s.models[q.key],new Piece(q.key,q.p.x,q.p.y,q.p.z,q.yaw,q.size)),9*Mathf.Max(1,q.size));
    }
    static int Key(float x,float z,float size)=>(Mathf.FloorToInt(x/size)+4000)*8192+Mathf.FloorToInt(z/size)+4000;
    void Plant(Dictionary<int,Patch> map,Vector3 p,float size,Item i,float reach)
    {
        int k=Key(p.x,p.z,size);if(!map.TryGetValue(k,out var patch))map[k]=patch=new Patch();
        Add(patch,i,reach);
    }
    static void Add(Patch patch,Item i,float reach)
    {
        if(patch.any)patch.box.Encapsulate(i.p);else{patch.box=new Bounds(i.p,Vector3.zero);patch.any=true;}
        patch.items.Add(i);patch.reach=Mathf.Max(patch.reach,reach);
    }
    Patch Sow(int tx,int tz)
    {
        var patch=new Patch();var r=land.relief;float gap=new[]{2.9f,2.1f,1.55f,1.2f}[tier];int n=Mathf.CeilToInt(Tile/gap);
        bool arid=world.iklim==KitWorld.Climate.Col||world.iklim==KitWorld.Climate.Kanyon,snow=world.iklim==KitWorld.Climate.Kar||world.karOrtusu>.5f;
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            int a=tx*64+i,b=tz*64+j;float U(int k)=>Kit.Maths.Unit(a*5+k,b*9+k,land.tohum+k*17);
            float x=tx*Tile+(i+U(1))*gap-land.Origin.x,z=tz*Tile+(j+U(2))*gap-land.Origin.z;if(!r.Contains(x,z))continue;
            int at=Mathf.Clamp(Mathf.RoundToInt((x+r.size*.5f)/r.cell),0,r.n)+Mathf.Clamp(Mathf.RoundToInt((z+r.size*.5f)/r.cell),0,r.n)*r.wide;
            if(r.busy[at]||r.road[at]>.2f||r.field[at]>.4f)continue;
            float green=r.cover[at],up=r.Normal(at).Y;if(up<.8f)continue;
            float clump=Kit.Maths.Noise(x*.09f,z*.09f,land.tohum+5)*.5f+.5f;
            float keep=arid?.08f+.10f*clump:snow?.14f+.25f*clump:.30f+.55f*green+.25f*clump;
            if(U(3)>keep)continue;
            float roll=U(4);int pick=(int)(U(5)*997);string key;
            if(roll>.965f&&green>.35f&&!snow)key="Shrub"+pick%12;
            else if(roll>.93f)key="Pebble";
            else if(roll>.86f&&!arid&&!snow)key="Flower"+pick%10;
            else if(roll>.80f&&green>.5f)key=pick%3==0?"Litter":pick%3==1?"Moss":"Twig";
            else key="Grass"+pick%15;
            var p=new Vector3(x,r.Height(x,z)-.03f,z)+land.Origin;
            Add(patch,new Item(models[key],new Piece(key,p.x,p.y,p.z,U(6)*360,.65f+U(7)*.55f)),2);
        }
        return patch;
    }
    void LateUpdate()
    {
        if(!cam||!land||land.relief==null)return;
        float zoom=Look(out Vector3 pos),near=new[]{30,50,80,115}[tier],far=new[]{420,650,1000,1500}[tier]*zoom;
        // Grass exists only around the viewer; the nearest missing tile is sown first, a few per frame.
        int cx=Mathf.FloorToInt(pos.x/Tile),cz=Mathf.FloorToInt(pos.z/Tile),ring=Mathf.CeilToInt(near/Tile),made=0;
        for(int d=0;d<=ring&&made<3;d++)for(int j=-d;j<=d&&made<3;j++)for(int i=-d;i<=d&&made<3;i++)
        {
            if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=d)continue;
            int k=(cx+i+4000)*8192+cz+j+4000;if(lawn.ContainsKey(k))continue;
            lawn[k]=Sow(cx+i,cz+j);made++;
        }
        if(lawn.Count>700)lawn.Clear();
        Draw(woods,pos,far,zoom,false);Draw(lawn,pos,near*Mathf.Min(zoom,3),zoom,true);
        foreach(var b in batches)b.Flush();
    }
    void Draw(Dictionary<int,Patch> map,Vector3 pos,float limit,float zoom,bool floor)
    {
        foreach(var patch in map.Values)
        {
            if(!patch.any)continue;
            var box=patch.box;box.Expand(new Vector3(patch.reach,patch.reach*3,patch.reach));
            if(box.SqrDistance(pos)>limit*limit||!GeometryUtility.TestPlanesAABB(planes,box))continue;
            foreach(var a in patch.items)
            {
                float d=Vector3.Distance(a.p,pos);if(d<limit)a.e.lod[DetailLevel(d,zoom,floor)].Add(a.matrix);
            }
        }
    }
    void OnDestroy()=>Dispose();
}
