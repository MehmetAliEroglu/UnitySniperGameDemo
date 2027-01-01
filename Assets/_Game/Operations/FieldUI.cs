using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public static class FieldUI
{
    public static readonly Color Ink=new Color32(13,18,20,255),Panel=new Color32(23,31,33,255),
        Border=new Color32(47,61,60,255),Muted=new Color32(163,184,177,255),Gold=new Color32(237,190,100,255),
        Mint=new Color32(143,212,160,255),Blue=new Color32(102,183,248,255),Red=new Color32(245,111,94,255);
    public static RectTransform Root(GameObject go)
    {
        UIKit.CreateCanvas(go,530);
        go.GetComponent<CanvasScaler>().screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var bg=go.AddComponent<Image>();bg.color=Ink;
        var rt=UIKit.Rect("Safe frame",go.transform,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(1920,1080));
        for(int i=0;i<31;i++)Box(rt,i*64,0,1,1080,new Color(1,1,1,.023f));
        for(int i=0;i<17;i++)Box(rt,0,i*64,1920,1,new Color(1,1,1,.023f));
        return rt;
    }
    public static RectTransform Fit(RectTransform rt,float x,float y,float w,float h)
    {
        rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.up;
        rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);
        return rt;
    }
    public static RectTransform Box(Transform parent,float x,float y,float w,float h,Color color)
    {
        return Fit(UIKit.Image(parent,color,"Panel").rectTransform,x,y,w,h);
    }
    public static TextMeshProUGUI Label(Transform parent,string s,float x,float y,float w,float h,float size,Color c,bool bold=false,TextAlignmentOptions alignment=TextAlignmentOptions.MidlineLeft)
    {
        var t=UIKit.Text(parent,s,size,c,alignment,bold);
        Fit(t.rectTransform,x,y,w,h);t.enableAutoSizing=true;t.fontSizeMin=size*.67f;t.fontSizeMax=size;
        return t;
    }
    public static Button Btn(Transform p,string name,float x,float y,float w,float h,UnityAction action,float size=18)
    {
        var b=UIKit.Button(p,name,action,new Vector2(w,h),size);
        Fit((RectTransform)b.transform,x,y,w,h);
        b.targetGraphic=b.GetComponent<Image>();
        var colors=b.colors;
        colors.highlightedColor=new Color(1,.85f,.6f,1); colors.colorMultiplier=1; b.colors=colors;
        var label=b.GetComponentInChildren<TextMeshProUGUI>();label.enableAutoSizing=true;label.fontSizeMin=size*.72f;label.fontSizeMax=size;
        return b;
    }
    public static bool Over(RectTransform rt)=>RectTransformUtility.RectangleContainsScreenPoint(rt,Input.mousePosition);
    public static Vector2 Mouse(RectTransform rt)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,Input.mousePosition,null,out var local);
        return local-rt.rect.center;
    }
}
