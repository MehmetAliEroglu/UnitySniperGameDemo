using UnityEngine;
using UnityEngine.UI;
using Operations;
using static FieldUI;

// Keep the scene's M-key, cursor and pause lifecycle. Only replace the map image in operations.
public sealed class OperationMap : MonoBehaviour
{
    MapMarker marker;
    RectTransform[] vehicles;
    FixedControllerPro player;
    RectTransform surface;
    Land land;
    static Vector2 UV(Land w,int i)=>new Vector2(w.X(i),w.Z(i))/w.n;

    public static void Attach(FullMapController map,Land w,FixedControllerPro user)
    {
        if(!map.fullMapPanel)return;
        var surface=map.fullMapPanel.GetComponentInChildren<RawImage>(true);
        if(!surface)return;
        var owner=surface.gameObject.AddComponent<OperationMap>();
        owner.land=w;owner.player=user;owner.surface=surface.rectTransform;
        surface.texture=NavMap.Overview(w);surface.uvRect=new Rect(0,0,1,1);
        var fit=surface.GetComponent<AspectRatioFitter>();
        if(!fit)fit=surface.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
        void Pin(int i,Color color,string caption)
        {
            var point=Mark(surface.transform,color,20);point.anchorMin=point.anchorMax=UV(w,i);
            Label(point,caption,23,-6,158,32,17,Color.white,true);
        }
        if(w.sides.Contains(Side.Explore))foreach(var t in w.towns)Pin(t.cell,Color.white,"Keşif");
        if(w.sides.Contains(Side.Cache))Pin(w.cache,Color.white,"Sandık");
        if(w.sides.Contains(Side.Paper))Pin(w.document,Color.white,"Arşiv");
        Pin(w.goal,Gold,OperationSession.Jobs[(int)w.job]);
        Pin(w.exit,Mint,"Tahliye");
        if(w.job==Job.Eliminate)foreach(var g in w.guards)Pin(g.cell,Red,"");
        MapMarker.North(surface.rectTransform,38);
        owner.marker=new MapMarker(surface.rectTransform,38);
    }
    void OnEnable()
    {
        if(!player||marker==null)return;
        var session=DriveSession.Current;
        if(session)
        {
            vehicles??=Vehicles(session);
            for(int j=0;j<vehicles.Length;j++)if(session.fleet[j])Set(vehicles[j],session.fleet[j].transform.position);
        }
        var eye=player.playerCamera;var car=DriveSession.Car;var p=player.transform.position;
        marker.Pin(new Vector2(p.x,p.z)/land.cfg.Size+Vector2.one*.5f,MapMarker.Heading(car?car.transform:eye?eye.transform:player.transform),eye);
        marker.Raise();
    }
    static RectTransform Mark(Transform parent,Color color,float size)=>MapMarker.Symbol(parent,MapMarker.Disc,color,size);
    void Set(RectTransform rt,Vector3 p){rt.anchorMin=rt.anchorMax=new Vector2(p.x,p.z)/land.cfg.Size+Vector2.one*.5f;}
    RectTransform[] Vehicles(DriveSession session)
    {
        var all=new RectTransform[session.fleet.Count];
        for(int j=0;j<all.Length;j++)
        {
            all[j]=Mark(surface,new Color(.26f,.92f,.99f),16);
            Label(all[j],session.fleet[j].Data.key,19,-2,107,19,13,Color.white,true);
        }
        foreach(var p in session.pumps){var pin=Mark(surface,Mint,18);Set(pin,p);Label(pin,"Servis",21,-2,99,23,15,Mint,true);}
        return all;
    }
}
