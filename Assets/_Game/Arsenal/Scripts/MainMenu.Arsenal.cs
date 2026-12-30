using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class MainMenu
{
    RectTransform studio;
    RawImage photo;
    TextMeshProUGUI readout;
    RenderTexture buffer;
    GameObject stage, turntable;
    Camera lens;
    ArmoryItem shown;
    float yaw, pitch;
    const int PreviewLayer = 30;

    static RectTransform ScrollList(Transform parent, float height)
    {
        RectTransform mask = UIKit.Rect("Viewport",parent);
        if (height > 0) UIKit.Layout(mask,height);
        else UIKit.Stretch(mask);
        mask.gameObject.AddComponent<Image>().color = new Color(0,0,0,.03f);
        mask.gameObject.AddComponent<RectMask2D>();
        var scroll = mask.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.scrollSensitivity = 55;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = mask;
        var list = scroll.content = UIKit.Rect("Content",mask);
        list.anchorMin = new Vector2(0,1); list.anchorMax = Vector2.one;
        list.pivot = new Vector2(.5f,1); list.sizeDelta = Vector2.zero;
        UIKit.VerticalLayout(list.gameObject,0,8);
        return list;
    }

    void CreateStudio(Transform view)
    {
        studio = UIKit.Rect("Workshop",view);
        studio.anchorMin = new Vector2(.634f,.5f);
        studio.anchorMax = new Vector2(.982f,.5f);
        studio.sizeDelta = new Vector2(0,750);
        studio.anchoredPosition = new Vector2(0,-60);
        studio.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var rt = UIKit.Rect("Turntable",studio);
        rt.anchorMin = new Vector2(0,.54f);rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(16,0);rt.offsetMax = new Vector2(-16,-16);
        photo = rt.gameObject.AddComponent<RawImage>();
        readout = UIKit.Text(studio,"",18,Color.white);
        rt = readout.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1,.54f);
        rt.offsetMin = new Vector2(24,8);rt.offsetMax = new Vector2(-16,-12);
    }

    void ShowWeapon(ArmoryItem item)
    {
        shown = item;
        var other = Armory.Get(Progression.EquippedWeaponId);
        string Row(string title,float v,float old,string unit="",bool low=false)
        {
            float delta = v-old;
            string color = Mathf.Approximately(delta,0) ? Grey : ((delta > 0) != low ? Green : "#F38171");
            return $"{title}  <b>{v:0.##}{unit}</b>   <color={color}>{delta:+0.##;-0.##;=}</color>\n";
        }
        string gate = Progression.Owns(item.id) ? "Koleksiyonda" : $"{item.cost:N0} kredi";
        if (item.legendary && !Progression.Owns(item.id))
        {
            int done = 0;
            foreach (var level in LevelCatalog.Levels) if (LevelProgress.IsCompleted(level.id)) done++;
            gate += $"   ·   Rütbe {Career.Level}/{Career.MaxLevel}   ·   Hikâye {done}/{LevelCatalog.Count}";
        }
        readout.text = $"<size=15><color={Gold}>SÜRÜKLE    /    TEKERLEKLE YAKINLAŞTIR</color></size>\n\n"+
            $"<size=26><b>{item.name}</b></size>   ·   Ustalık {Career.MasteryLevel(item.id)}/4\n{gate}\n\n"+
            $"<color={Grey}>Seçili silaha göre   /   {other.name}</color>\n"+
            Row("Hasar",item.damage,other.damage)+Row("Hız",item.muzzleVelocity,other.muzzleVelocity," m/s")+
            Row("Şarjör",item.magazine,other.magazine)+Row("Atış aralığı",item.fireCooldown,other.fireCooldown," sn",true)+
            Row("Doldurma",item.reloadTime,other.reloadTime," sn",true)+Row("Nişan",item.ads*1000,other.ads*1000," ms",true)+
            Row("Hareket",item.mobility*100,other.mobility*100,"%")+Row("Denge",item.stability*100,other.stability*100,"%");
        if (!stage)
        {
            stage = new GameObject("Armory Studio");
            stage.transform.position = Vector3.up*4096;
            lens = new GameObject("Product").AddComponent<Camera>();
            lens.transform.SetParent(stage.transform,false);
            lens.transform.localPosition = Vector3.back*2;
            lens.orthographic = true; lens.nearClipPlane=.02f; lens.farClipPlane=5;
            lens.cullingMask=1<<PreviewLayer;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(.102f,.123f,.143f);
            photo.texture=lens.targetTexture=buffer=new RenderTexture(1024,512,24);
            foreach(int side in new[]{-1,1})
            {
                var l=new GameObject("Softbox").AddComponent<Light>();
                l.transform.SetParent(stage.transform,false);
                l.transform.localPosition=new Vector3(side,.6f,-.9f);
                l.type=LightType.Point;l.range=3;l.intensity=3;
                l.color=side==1 ? new Color(1,.81f,.6f) : new Color(.6f,.76f,1);
                l.cullingMask=1<<PreviewLayer;
            }
        }
        stage.SetActive(true);
        if (turntable) { turntable.SetActive(false); Destroy(turntable); }
        turntable = new GameObject("Pivot");
        turntable.transform.SetParent(stage.transform,false);
        GameObject original=Resources.Load<GameObject>("Arsenal/"+(item.model??"Legacy"));
        if (!original) { readout.text+="\nTools > Arsenal > Kurulum"; return; }
        var display=Instantiate(original,turntable.transform,false);
        if (display.TryGetComponent(out ArsenalRig rig)) rig.levels.ForceLOD(0);
        else
        {
            var bounds=ModelLibrary.LocalBounds(display);
            if (bounds.size.x>bounds.size.z) display.transform.localRotation=Quaternion.Euler(0,90,0);
            display.transform.localScale*=1.08f/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z));
            if (!WeaponAttachments.Measure(display.transform,Vector3.forward,Vector3.up,out var frame))
                frame=WeaponAttachments.Fallback(stage.transform.position+Vector3.forward*.54f,Vector3.forward,Vector3.up);
            WeaponAttachments.Build(display.transform,frame,item);
            ModelLibrary.Tint(display,item.tint,"");
        }
        foreach(Transform t in display.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=PreviewLayer;
        Bounds b=ModelLibrary.LocalBounds(turntable);
        display.transform.localPosition-=b.center;
        yaw=-70;pitch=9;
        lens.orthographicSize=Mathf.Clamp(b.size.z*.32f,.36f,.68f);
    }

    void RotateWeapon()
    {
        if (!stage || !stage.activeSelf || !turntable) return;
        if (RectTransformUtility.RectangleContainsScreenPoint(photo.rectTransform,Input.mousePosition))
        {
            if (Input.GetMouseButton(0))
            {
                yaw-=Input.GetAxisRaw("Mouse X")*4;
                pitch=Mathf.Clamp(pitch+Input.GetAxisRaw("Mouse Y")*3,-80,80);
            }
            lens.orthographicSize=Mathf.Clamp(lens.orthographicSize-Input.mouseScrollDelta.y*.04f,.11f,.85f);
        }
        turntable.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    void LegendaryUnlock(ArmoryItem item)
    {
        var modal=UIKit.Rect("Legendary",armoryView.transform);
        UIKit.Stretch(modal);
        modal.gameObject.AddComponent<Image>().color=new Color(.028f,.037f,.048f,.97f);
        var t=UIKit.Text(modal,"<size=22>KOLEKSİYONA EKLENDİ     /     LEGENDARY</size>\n\nECLIPSE X1\n<size=23>0007-A    ·    TİTANYUM  /  KARBON</size>",62,UIKit.Gold,TextAlignmentOptions.Center,true);
        UIKit.Stretch(t.rectTransform);
        var b=UIKit.Button(modal,"İNCELE",()=>{Destroy(modal.gameObject);ShowWeapon(item);},new Vector2(260,60));
        ((RectTransform)b.transform).anchoredPosition=Vector2.down*190;
    }

    void OnDestroy()
    {
        if (stage) Destroy(stage);
        if (buffer) { buffer.Release(); Destroy(buffer); }
    }
}
