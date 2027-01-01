using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Operations;
using static FieldUI;

/// <summary>
/// A navigation display that follows one vehicle, north up. The driving HUD and the dashboard screen of every car use this same
/// class; only the surface differs. The ground is a finished picture, so a frame only moves it and the symbols.
/// </summary>
public sealed class NavPanel : MonoBehaviour
{
    sealed class Spot{public RectTransform mark;public Transform body;public Vector3 place;public bool moving;}
    RectTransform area;
    RawImage wide,near;
    NavSheet sheet;
    MapMarker marker;
    RectTransform goal;
    TextMeshProUGUI distance;
    readonly List<Spot> spots=new();
    float world,west,south,metres;
    int shownDistance=-1;

    /// <param name="metres">Width of the visible ground.</param>
    /// <param name="unit">Size of the vehicle arrow; all other symbols follow it.</param>
    public static NavPanel Create(RectTransform host,DriveSession session,DriveField field,NavSheet sheet,float metres,float unit,bool caption)
    {
        var p=host.gameObject.AddComponent<NavPanel>();
        p.area=host;p.sheet=sheet;p.metres=metres;p.world=field.Size;p.west=field.Centre.x-p.world*.5f;p.south=field.Centre.z-p.world*.5f;
        var back=UIKit.Image(host,new Color32(0x11,0x18,0x1A,255),"Ground");UIKit.Stretch(back.rectTransform);
        p.wide=Ground(host,"Area",field.Map);
        p.near=Ground(host,"Surroundings",sheet?.Picture);
        foreach(var stop in session.pumps)p.spots.Add(new Spot{mark=MapMarker.Symbol(host,MapMarker.Disc,Mint,unit*.5f),place=stop});
        foreach(var v in session.fleet)p.spots.Add(new Spot{mark=MapMarker.Symbol(host,MapMarker.Disc,new Color(.26f,.92f,.99f),unit*.42f),body=v.transform,moving=true});
        p.goal=MapMarker.Symbol(host,MapMarker.Disc,Gold,unit*.72f);
        MapMarker.North(host,unit*.86f);
        if(caption)
        {
            var plate=UIKit.Image(host,new Color(.04f,.06f,.07f,.86f),"Distance").rectTransform;
            plate.anchorMin=plate.anchorMax=plate.pivot=Vector2.zero;plate.anchoredPosition=Vector2.one*(unit*.3f);plate.sizeDelta=new Vector2(unit*3.3f,unit*.95f);
            p.distance=UIKit.Text(plate,"",unit*.62f,Gold,TextAlignmentOptions.Center,true);UIKit.Stretch(p.distance.rectTransform);
        }
        p.marker=new MapMarker(host,unit);
        return p;
    }
    static RawImage Ground(Transform host,string name,Texture picture)
    {
        var rt=UIKit.Rect(name,host);rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;
        var image=rt.gameObject.AddComponent<RawImage>();image.texture=picture;image.raycastTarget=false;image.enabled=picture;
        return image;
    }
    public void Show(Transform vehicle,Camera eye,Vector3 target)
    {
        var size=area.rect.size;var c=vehicle.position;
        var view=new MapWindow{x=c.x,z=c.z,scale=size.x/metres,halfW=size.x*.5f,halfH=size.y*.5f};
        Lay(wide,view,west,south,world);
        if(sheet!=null)
        {
            near.enabled=sheet.Ready;
            if(sheet.Ready)Lay(near,view,sheet.West,sheet.South,NavSheet.Size);
        }
        foreach(var s in spots)
        {
            bool on=!s.moving||s.body&&s.body!=vehicle;
            if(on)
            {
                var p=s.moving?s.body.position:s.place;
                view.Project(p.x,p.z,out float u,out float v);
                on=view.Fit(ref u,ref v,0);s.mark.anchoredPosition=new Vector2(u,v);
            }
            if(s.mark.gameObject.activeSelf!=on)s.mark.gameObject.SetActive(on);
        }
        view.Project(target.x,target.z,out float a,out float b);
        view.Fit(ref a,ref b,goal.sizeDelta.x*.6f);goal.anchoredPosition=new Vector2(a,b);      // beyond the frame: shows the direction
        if(distance)
        {
            int m=Mathf.RoundToInt(Vector3.Distance(target,c));
            if(m!=shownDistance){shownDistance=m;distance.text=m<1000?m+" m":(m*.001f).ToString("0.0")+" km";}
        }
        marker.Turn(MapMarker.Heading(vehicle),eye);
    }
    // Shows the part of a square sheet that lies inside the window, so nothing has to be masked.
    static void Lay(RawImage image,MapWindow view,float west,float south,float size)
    {
        float hw=view.halfW/view.scale,hh=view.halfH/view.scale;
        float a=Mathf.Max(west,view.x-hw),b=Mathf.Min(west+size,view.x+hw),c=Mathf.Max(south,view.z-hh),d=Mathf.Min(south+size,view.z+hh);
        if(b<=a||d<=c){image.rectTransform.sizeDelta=Vector2.zero;return;}
        image.uvRect=new Rect((a-west)/size,(c-south)/size,(b-a)/size,(d-c)/size);
        image.rectTransform.anchoredPosition=new Vector2((a+b)*.5f-view.x,(c+d)*.5f-view.z)*view.scale;
        image.rectTransform.sizeDelta=new Vector2(b-a,d-c)*view.scale;
    }
}
