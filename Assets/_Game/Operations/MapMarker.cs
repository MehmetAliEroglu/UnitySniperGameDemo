using UnityEngine;
using UnityEngine.UI;
using Operations;

/// <summary>"You are here" on every map: an arrow for the body or vehicle and a translucent cone for the camera.</summary>
public sealed class MapMarker
{
    static Sprite arrow,cone,disc;
    readonly RectTransform root,body,view;

    static Sprite Make(ref Sprite sprite,string name,int n,System.Func<int,byte[]> draw)
    {
        if(sprite)return sprite;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        t.SetPixelData(draw(n),0);t.Apply(true,true);
        return sprite=Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    public static Sprite Disc=>Make(ref disc,"Map disc",64,MapSymbols.Disc);
    public static RectTransform Symbol(Transform parent,Sprite sprite,Color color,float size)
    {
        var image=UIKit.Image(parent,color,sprite.name);image.sprite=sprite;
        var rt=image.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;rt.sizeDelta=Vector2.one*size;
        return rt;
    }
    public MapMarker(RectTransform parent,float size)
    {
        root=UIKit.Rect("Player",parent,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);
        view=Symbol(root,Make(ref cone,"Map view",128,MapSymbols.Cone),Color.white,size*4.4f);
        body=Symbol(root,Make(ref arrow,"Map arrow",128,MapSymbols.Arrow),Color.white,size);
    }
    /// <summary>Bearing in clockwise degrees from north, from the direction a transform looks in.</summary>
    public static float Heading(Transform t)
    {
        Vector3 f=t.forward,r=t.right;return Bearings.View(f.x,f.z,r.x,r.z);
    }
    /// <summary>For a map of a whole area: 0..1 from its south-west corner, kept inside the frame.</summary>
    public void Pin(Vector2 place,float heading,Camera eye)
    {
        root.anchorMin=root.anchorMax=new Vector2(Mathf.Clamp(place.x,.018f,.982f),Mathf.Clamp(place.y,.018f,.982f));
        Turn(heading,eye);
    }
    /// <summary>For a map that follows the player, whose marker never leaves the middle.</summary>
    public void Turn(float heading,Camera eye)
    {
        body.localRotation=Quaternion.Euler(0,0,Bearings.Turn(heading));
        if(!eye)return;
        view.localRotation=Quaternion.Euler(0,0,Bearings.Turn(Heading(eye.transform)));
        // The picture opens 45 degrees to each side. Through a scope the cone gets narrow but never disappears.
        float open=Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad)*eye.aspect;
        view.localScale=new Vector3(Mathf.Clamp(open,.16f,1.2f),1,1);
    }
    /// <summary>Keeps the marker above every other symbol. Call it after adding symbols to the same map.</summary>
    public void Raise()=>root.SetAsLastSibling();

    /// <summary>The small north mark at the upper edge. North is always up.</summary>
    public static void North(RectTransform parent,float size)
    {
        var plate=Symbol(parent,Disc,new Color(.09f,.13f,.15f,.92f),size);
        plate.anchorMin=plate.anchorMax=new Vector2(.5f,1);plate.pivot=new Vector2(.5f,1);plate.anchoredPosition=new Vector2(0,-size*.14f);
        var k=UIKit.Text(plate,"K",size*.62f,Color.white,TMPro.TextAlignmentOptions.Center,true);
        UIKit.Stretch(k.rectTransform);
    }
}
