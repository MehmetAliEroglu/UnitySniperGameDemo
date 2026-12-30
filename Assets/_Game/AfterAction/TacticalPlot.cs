using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Debrief;
using static FieldUI;

public sealed class TacticalPlot : MaskableGraphic, IScrollHandler, IDragHandler, IPointerClickHandler
{
    public MissionRecord log;
    public Flight selected;
    public System.Action<Flight> pick;
    public int filter;
    public bool showRoute=true,showGoals=true;
    Vector2 origin,pan;
    RectTransform ground;
    Texture2D texture;
    void SyncGround()
    {
        if(!OperationSession.Active)return;
        var world=OperationSession.World;
        if(!ground)
        {
            var view=UIKit.Rect("Terrain",transform.parent).gameObject.AddComponent<RawImage>();
            ground=view.rectTransform;ground.SetAsFirstSibling();
            texture=OperationMap.Raster(world);
            view.texture=texture;view.color=new Color(1,1,1,.62f);view.raycastTarget=false;
        }
        ground.sizeDelta=Vector2.one*(world.cfg.Size*scale*zoom);
        ground.anchoredPosition=pan-origin*(scale*zoom);
    }
    protected override void OnDestroy(){if(texture)Destroy(texture);base.OnDestroy();}
    float scale,zoom=1;
    static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
    Vector2 Project(Vector3 p)=>(Flat(p)-origin)*(scale*zoom)+pan+rectTransform.rect.center;
    public void FitAll()
    {
        var bounds=new Bounds(log.route[0],Vector3.zero);
        foreach(var p in log.route)bounds.Encapsulate(p);
        foreach(var z in log.zones)bounds.Encapsulate(z.point);
        foreach(var f in log.reel.shots){bounds.Encapsulate(f.Origin);bounds.Encapsulate(f.path.Last.position);}
        origin=Flat(bounds.center);pan=Vector2.zero;zoom=1;
        scale=Mathf.Min(rectTransform.rect.width/Mathf.Max(20,bounds.size.x),rectTransform.rect.height/Mathf.Max(20,bounds.size.z))*.83f;
        SyncGround();SetVerticesDirty();
    }
    public void Zoom(float factor,Vector2 pivot)
    {
        float old=zoom;zoom=Mathf.Clamp(zoom*factor,.5f,30);
        pan=pivot-(pivot-pan)*(zoom/old);SyncGround();SetVerticesDirty();
    }
    public void OnScroll(PointerEventData e)=>Zoom(Mathf.Pow(1.2f,e.scrollDelta.y),Mouse(rectTransform));
    public void OnDrag(PointerEventData e){pan+=e.delta/canvas.scaleFactor;SyncGround();SetVerticesDirty();}
    bool Show(Flight f)=>filter==0 || (filter==1 && f.hits>0)||(filter==2 && f.hits==0)||(filter==3 && (f.Special||f==log.reel.Best));
    public void OnPointerClick(PointerEventData e)
    {
        if(e.dragging)return;
        var p=Mouse(rectTransform)+rectTransform.rect.center;
        Flight chosen=null; float best=13;
        foreach(var f in log.reel.shots)
        {
            if(!Show(f))continue;
            var a=Project(f.Origin);
            foreach(var frame in f.path.frames)
            {
                var b=Project(frame.position);var d=b-a;
                float dist=Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));
                if(dist<best){best=dist;chosen=f;}
                a=b;
            }
        }
        if(chosen!=null){selected=chosen;pick(chosen);SetVerticesDirty();}
    }

    static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c)
    {
        if(vh.currentVertCount>64000)return;
        Vector2 side=Vector2.Perpendicular((b-a).normalized)*width*.5f;
        int i=vh.currentVertCount;
        vh.AddVert(a+side,c,Vector2.zero);vh.AddVert(b+side,c,Vector2.zero);
        vh.AddVert(b-side,c,Vector2.zero);vh.AddVert(a-side,c,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }
    static void Dot(VertexHelper vh,Vector2 p,float r,Color c)=>Line(vh,p-Vector2.up*r,p+Vector2.up*r,r*2,c);
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(log==null)return;
        var r=rectTransform.rect;
        var corner=Project(Vector3.zero);
        float grid=Mathf.Clamp(scale*zoom*50,36,220);
        for(float x=r.xMin+Mathf.Repeat(corner.x-r.xMin,grid);x<r.xMax;x+=grid)Line(vh,new Vector2(x,r.yMin),new Vector2(x,r.yMax),1,Border);
        for(float y=r.yMin+Mathf.Repeat(corner.y-r.yMin,grid);y<r.yMax;y+=grid)Line(vh,new Vector2(r.xMin,y),new Vector2(r.xMax,y),1,Border);
        if(showGoals)foreach(var z in log.zones)
        {
            var p=Project(z.point);float radius=Mathf.Max(9,z.radius*scale*zoom);
            Vector2 prev=p+Vector2.right*radius;
            for(int j=1;j<=24;j++){
                float a=j*Mathf.PI/12;
                var b=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                Line(vh,prev,b,1.5f,Color.white);prev=b;
            }
            Dot(vh,p,z.name=="TAHLİYE"?7:3,z.name=="TAHLİYE"?Mint:Color.white);
        }
        if(showRoute)for(int i=1;i<log.route.Count;i++) Line(vh,Project(log.route[i-1]),Project(log.route[i]),4,Blue);
        Dot(vh,Project(log.route[0]),8,Blue);
        foreach(var f in log.reel.shots)
        {
            if(!Show(f))continue;
            Color c=f.hits==0?Red:f.Special||f==log.reel.Best?Gold:Mint;
            var a=Project(f.Origin);
            Dot(vh,a,4,c);
            var path=f.path.frames;
            for(int i=1;i<path.Count;i++)
            {
                if(i%3!=0 && !path[i].anchor && i!=path.Count-1)continue;
                var b=Project(path[i].position);
                Line(vh,a,b,selected==f?5:2,c);a=b;
            }
            foreach(var hit in f.contacts)Dot(vh,Project(hit.point),5,c);
            Dot(vh,a,4,c);
        }
    }
}
