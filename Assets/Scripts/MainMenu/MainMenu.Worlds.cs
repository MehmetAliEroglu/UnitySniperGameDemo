using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ana menü: Dünya Kurucu ile yapılan dünyaların listesi.</summary>
public partial class MainMenu
{
    CanvasGroup worldView;

    void OpenOwnWorlds()
    {
        var worlds = KitWorlds.All;
        if (worlds.Count == 1) LevelSession.PlayOwnWorld(worlds[0].path);
        else ShowView(worldView);
    }

    CanvasGroup BuildWorldView(Transform root)
    {
        CanvasGroup view = View(root, "WorldView");
        RectTransform panel = UIKit.Rect("Worlds", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -60f), new Vector2(760f, 0f));
        panel.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(panel.gameObject, 30, 12f);
        layout.padding = new RectOffset(36, 36, 28, 30);
        UIKit.Layout(UIKit.Text(panel, "KENDİ DÜNYALARIM", 36f, UIKit.Gold, TextAlignmentOptions.MidlineLeft, true), 50f);

        var worlds = KitWorlds.All;
        if (worlds.Count == 0)
            UIKit.Layout(UIKit.Text(panel, "Henüz dünya eklenmedi.\nUnity'de: Tools > Sniper Game > Dünya Kurucu > Pencereyi aç. Dünyanı kur, sonra \"Ana menüye ekle\" düğmesine bas.", 20f, UIKit.TextDim), 110f);
        // Ekrana on tane sığar; daha fazlası Unity içinden oynanır.
        for (int i = 0; i < worlds.Count && i < 10; i++)
        {
            string path = worlds[i].path;
            UIKit.Button(panel, worlds[i].title.ToUpperInvariant(), () => LevelSession.PlayOwnWorld(path), new Vector2(680f, 58f), 20f);
        }
        UIKit.Button(panel, "GERİ", () => ShowView(mainView), new Vector2(220f, 56f));
        return view;
    }
}
