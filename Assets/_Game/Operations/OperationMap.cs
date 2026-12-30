using UnityEngine;
using UnityEngine.UI;
using Operations;
using static FieldUI;

// Keep the scene's M-key, cursor and pause lifecycle. Only replace the map image in operations.
public sealed class OperationMap : MonoBehaviour
{
    Texture2D texture;
    RectTransform marker;
    RectTransform[] vehicles;
    Transform player;
    Land land;
    static Vector2 UV(Land w,int i)=>new Vector2(w.X(i),w.Z(i))/w.n;

    public static Texture2D Raster(Land w)
    {
        var tex=new Texture2D(w.stride,w.stride,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[w.length];
        Color baseColor=OperationTerrain.Hex(OperationTerrain.Palette[w.cfg.Biome]);
        for(int i=0;i<w.length;i++)
        {
            Color c=baseColor*(.52f+.2f*w.cover[i]/255f+.18f*Mathf.Clamp01(w.height[i]/4500f));
            if(w.water[i])c=new Color32(27,72,92,255);
            if(w.road[i]>0)c=Color.Lerp(c,new Color(.92f,.82f,.58f),w.road[i]*.25f);
            if(w.lot[i])c=Ink;
            c.a=1;pixels[i]=c;
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
    }

    public static void Attach(FullMapController map,Land w,FixedControllerPro user)
    {
        if(!map.fullMapPanel)return;
        var surface=map.fullMapPanel.GetComponentInChildren<RawImage>(true);
        if(!surface)return;
        var owner=surface.gameObject.AddComponent<OperationMap>();
        owner.land=w;owner.player=user?user.transform:null;owner.texture=Raster(w);
        surface.texture=owner.texture;surface.uvRect=new Rect(0,0,1,1);
        var fit=surface.GetComponent<AspectRatioFitter>();
        if(!fit)fit=surface.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
        void Pin(int i,Color color,string caption)
        {
            var point=Box(surface.transform,0,0,14,14,color);
            point.anchorMin=point.anchorMax=UV(w,i);point.pivot=Vector2.one*.5f;
            Label(point,caption,18,-9,158,32,17,Color.white,true);
        }
        if(w.sides.Contains(Side.Explore))foreach(var t in w.towns)Pin(t.cell,Color.white,"Keşif");
        if(w.sides.Contains(Side.Cache))Pin(w.cache,Color.white,"Sandık");
        if(w.sides.Contains(Side.Paper))Pin(w.document,Color.white,"Arşiv");
        Pin(w.goal,Gold,OperationSession.Jobs[(int)w.job]);
        Pin(w.exit,Mint,"Tahliye");
        if(w.job==Job.Eliminate)foreach(var g in w.guards)Pin(g.cell,Red,"");
        owner.marker=Box(surface.transform,0,0,19,19,Blue);
        owner.marker.pivot=Vector2.one*.5f;
    }
    void OnEnable()
    {
        if(!player||!marker)return;
        var session=DriveSession.Current;
        if(session)
        {
            vehicles??=DriveHud.Pins(transform,session,land,true);
            DriveHud.Move(vehicles,session,land);
        }
        var p=player.position;
        marker.anchorMin=marker.anchorMax=new Vector2(p.x,p.z)/land.cfg.Size+Vector2.one*.5f;
        marker.anchoredPosition=Vector2.zero;
    }
    void OnDestroy(){if(texture)Destroy(texture);}
}
