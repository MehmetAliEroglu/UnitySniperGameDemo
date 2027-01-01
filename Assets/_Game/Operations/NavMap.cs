using System;
using System.Threading.Tasks;
using UnityEngine;
using Operations;

/// <summary>
/// The painted map of the running operation. One picture of the whole area is made once, off the main thread, and shared by
/// the vehicle screens, the M map and the after-action plot.
/// </summary>
public static class NavMap
{
    const int Pixels=2048;
    static Land land;
    static Task<byte[][]> work;
    static Texture2D picture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){if(picture)UnityEngine.Object.Destroy(picture);picture=null;work=null;land=null;}

    /// <summary>Starts painting, so that the picture is ready long before a map is opened.</summary>
    public static void Prepare(Land w)
    {
        if(land==w&&(work!=null||picture))return;
        Clear();land=w;
        work=Run(()=>new Cartography(w,Pixels).Paint(-w.cfg.Size*.5f,-w.cfg.Size*.5f,w.cfg.Size/(float)Pixels));
    }
    /// <summary>The whole area, north up. Owned by this class: callers must not destroy it.</summary>
    public static Texture2D Overview(Land w)
    {
        Prepare(w);
        if(!picture&&work!=null){picture=Blank("Operation map",Pixels);Upload(picture,work,true);work=null;}
        return picture;
    }
    public static Task<byte[][]> Run(Func<byte[][]> paint)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return Task.FromResult(paint());
#else
        return Task.Run(paint);
#endif
    }
    public static Texture2D Blank(string name,int pixels)=>new Texture2D(pixels,pixels,TextureFormat.RGBA32,true)
        {name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
    public static bool Upload(Texture2D target,Task<byte[][]> source,bool final)
    {
        try
        {
            var levels=source.Result;
            for(int i=0;i<levels.Length;i++)target.SetPixelData(levels[i],i);
            target.Apply(false,final);return true;
        }
        catch(Exception e){Debug.LogException(e);return false;}
    }
}

/// <summary>
/// A finer sheet around the vehicle for areas that are too large for one sharp picture. It is repainted in the background
/// when the vehicle nears its edge; until then the overview stays visible below it.
/// </summary>
public sealed class NavSheet
{
    const int Pixels=1024;
    const float Metres=.625f,Reach=Pixels*Metres*.5f,Slack=110;
    readonly Cartography painter;
    Task<byte[][]> work;
    float nextX,nextZ;
    public Texture2D Picture{get;private set;}
    public bool Ready{get;private set;}
    public float West{get;private set;}
    public float South{get;private set;}
    public static float Size=>Reach*2;

    NavSheet(Land w){painter=new Cartography(w,Pixels);Picture=NavMap.Blank("Vehicle map sheet",Pixels);}
    /// <summary>Null for small areas, whose overview is already finer than this sheet.</summary>
    public static NavSheet For(Land w)=>w.cfg.Size>1000?new NavSheet(w):null;
    public void Follow(Vector3 p)
    {
        if(work!=null)
        {
            if(!work.IsCompleted)return;
            if(NavMap.Upload(Picture,work,false)){West=nextX-Reach;South=nextZ-Reach;Ready=true;}
            work=null;return;
        }
        if(Ready&&Mathf.Abs(p.x-West-Reach)<Slack&&Mathf.Abs(p.z-South-Reach)<Slack)return;
        nextX=p.x;nextZ=p.z;
        work=NavMap.Run(()=>painter.Paint(nextX-Reach,nextZ-Reach,Metres));
    }
    public void Release(){if(Picture)UnityEngine.Object.Destroy(Picture);}
}
