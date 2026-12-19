using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ana menü: KARİYER ekranı (rütbe, yetenek ağacı, silah ustalığı, meydan okumalar, kayıtlar).</summary>
public partial class MainMenu
{
    enum CareerTab { Skills, Mastery, Challenges, Records }

    CanvasGroup careerView;
    CareerTab careerTab = CareerTab.Skills;
    RectTransform careerContent;
    RectTransform careerXpFill;
    TextMeshProUGUI careerHeaderRank, careerHeaderXp, mainRank;
    readonly List<(Image bg, CareerTab tab)> careerTabs = new List<(Image, CareerTab)>();

    const string Gold = "#FFC74D";
    const string Grey = "#9A9A9A";
    const string Green = "#8BE38F";

    CanvasGroup BuildCareerView(Transform root)
    {
        CanvasGroup view = View(root, "CareerView");
        RectTransform panel = UIKit.Rect("Career", view.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -60f), new Vector2(1180f, 0f));
        panel.gameObject.AddComponent<Image>().color = UIKit.PanelDark;
        var layout = UIKit.VerticalLayout(panel.gameObject, 30, 12f);
        layout.padding = new RectOffset(36, 36, 28, 30);

        // Başlık: rütbe + XP
        RectTransform header = UIKit.Rect("Header", panel);
        UIKit.Layout(header, 50f);
        var title = UIKit.Text(header, "KARİYER", 36f, UIKit.Gold, TextAlignmentOptions.MidlineLeft, true);
        UIKit.Stretch(title.rectTransform);
        careerHeaderRank = UIKit.Text(header, "", 28f, Color.white, TextAlignmentOptions.MidlineRight, true);
        UIKit.Stretch(careerHeaderRank.rectTransform);

        RectTransform bar = UIKit.Rect("XpBar", panel);
        UIKit.Layout(bar, 12f);
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.1f);
        careerXpFill = UIKit.Rect("Fill", bar);
        careerXpFill.anchorMin = Vector2.zero;
        careerXpFill.anchorMax = new Vector2(0f, 1f);
        careerXpFill.offsetMin = careerXpFill.offsetMax = Vector2.zero;
        careerXpFill.gameObject.AddComponent<Image>().color = UIKit.Gold;
        careerHeaderXp = UIKit.Text(panel, "", 17f, UIKit.TextDim, TextAlignmentOptions.Right);

        // Sekmeler
        RectTransform tabs = UIKit.Rect("Tabs", panel);
        var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 10f;
        tabLayout.childControlWidth = tabLayout.childControlHeight = false;
        UIKit.Layout(tabs, 52f);
        foreach (var (tab, label) in new[] { (CareerTab.Skills, "YETENEK AĞACI"), (CareerTab.Mastery, "SİLAH USTALIĞI"),
                                             (CareerTab.Challenges, "MEYDAN OKUMALAR"), (CareerTab.Records, "KAYITLAR") })
        {
            CareerTab t = tab;
            Button b = UIKit.Button(tabs, label, () => { careerTab = t; RefreshCareer(); }, new Vector2(260f, 48f), 18f);
            careerTabs.Add((b.GetComponent<Image>(), tab));
        }

        careerContent = UIKit.Rect("Content", panel);
        UIKit.Layout(careerContent, 560f);

        RectTransform footer = UIKit.Rect("Footer", panel);
        var footerLayout = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        footerLayout.childControlWidth = footerLayout.childControlHeight = false;
        UIKit.Layout(footer, 64f);
        UIKit.Button(footer, "GERİ", () => ShowView(mainView), new Vector2(220f, 56f));
        return view;
    }

    void RefreshCareer()
    {
        if (!careerContent) return;
        int xp = Career.Xp, level = Career.Level;
        careerHeaderRank.text = $"{Career.RankName(level)}  <size=18><color={Grey}>seviye {level}/{Career.MaxLevel}</color></size>";
        careerXpFill.anchorMax = new Vector2(Career.LevelProgress(xp), 1f);
        careerHeaderXp.text = level >= Career.MaxLevel
            ? $"{xp:N0} XP  ·  en yüksek rütbe"
            : $"{xp - Career.XpForLevel(level):N0} / {Career.XpForLevel(level + 1) - Career.XpForLevel(level):N0} XP  →  {Career.RankName(level + 1)}";
        foreach (var (bg, tab) in careerTabs)
            bg.color = tab == careerTab ? new Color(1f, 0.78f, 0.3f, 0.35f) : new Color(1f, 1f, 1f, 0.08f);

        for (int i = careerContent.childCount - 1; i >= 0; i--) Destroy(careerContent.GetChild(i).gameObject);
        switch (careerTab)
        {
            case CareerTab.Skills: BuildSkillTree(); break;
            case CareerTab.Mastery: BuildMastery(); break;
            case CareerTab.Challenges: BuildChallenges(); break;
            default: BuildRecords(); break;
        }
        UpdateMainRank();
    }

    void UpdateMainRank()
    {
        if (!mainRank) return;
        int points = Career.SkillPoints;
        mainRank.text = $"{Career.RankName(Career.Level)}" + (points > 0 ? $"  <color={Gold}>· {points} yetenek puanı</color>" : "");
    }

    // ---------------------------------------------------------------------
    void BuildSkillTree()
    {
        var info = UIKit.Text(careerContent, $"Yetenek puanı: <color={Gold}><b>{Career.SkillPoints}</b></color>   <color={Grey}>· her rütbe 1 puan verir · bir daldaki yetenek, öncekini gerektirir · puanlar hepsine yetmez, seç!</color>",
                              18f, Color.white, TextAlignmentOptions.TopLeft);
        info.rectTransform.anchorMin = new Vector2(0f, 1f);
        info.rectTransform.anchorMax = new Vector2(1f, 1f);
        info.rectTransform.pivot = new Vector2(0.5f, 1f);
        info.rectTransform.sizeDelta = new Vector2(0f, 30f);

        RectTransform cols = UIKit.Rect("Columns", careerContent);
        cols.anchorMin = Vector2.zero;
        cols.anchorMax = Vector2.one;
        cols.offsetMin = Vector2.zero;
        cols.offsetMax = new Vector2(0f, -40f);
        var h = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 14f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = true;

        foreach (SkillBranch branch in new[] { SkillBranch.Marksman, SkillBranch.Shadow, SkillBranch.Tactician })
        {
            RectTransform col = UIKit.Rect(branch.ToString(), cols);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8f;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var head = UIKit.Text(col, Career.BranchName(branch), 20f, UIKit.Gold, TextAlignmentOptions.Center, true);
            head.characterSpacing = 6f;
            UIKit.Layout(head, 30f);
            foreach (SkillDef s in Career.Skills)
                if (s.branch == branch) BuildSkillCard(col, s);
        }
    }

    void BuildSkillCard(Transform parent, SkillDef s)
    {
        bool owned = Career.HasSkill(s.id);
        bool available = Career.IsSkillAvailable(s);
        bool affordable = Career.SkillPoints >= s.cost;

        RectTransform card = UIKit.Rect(s.id, parent);
        UIKit.Layout(card, 112f);
        card.gameObject.AddComponent<Image>().color = owned ? new Color(1f, 0.78f, 0.3f, 0.18f)
                                                     : available ? new Color(1f, 1f, 1f, 0.06f) : new Color(1f, 1f, 1f, 0.025f);

        string costText = s.cost > 1 ? $"  <size=14><color={Grey}>{s.cost} puan</color></size>" : "";
        var name = UIKit.Text(card, $"{s.tier}. {s.name}{costText}", 20f, owned || available ? Color.white : new Color(1f, 1f, 1f, 0.4f), TextAlignmentOptions.TopLeft, true);
        name.rectTransform.anchorMin = Vector2.zero;
        name.rectTransform.anchorMax = Vector2.one;
        name.rectTransform.offsetMin = new Vector2(14f, 8f);
        name.rectTransform.offsetMax = new Vector2(-14f, -8f);

        var desc = UIKit.Text(card, s.description, 15f, UIKit.TextDim, TextAlignmentOptions.TopLeft);
        desc.rectTransform.anchorMin = Vector2.zero;
        desc.rectTransform.anchorMax = Vector2.one;
        desc.rectTransform.offsetMin = new Vector2(14f, 44f);
        desc.rectTransform.offsetMax = new Vector2(-14f, -34f);

        string label;
        bool interactable = false;
        if (owned) label = "AÇIK";
        else if (!available) label = "Öncekini aç";
        else if (!affordable) label = $"{s.cost} puan gerekli";
        else { label = "AÇ"; interactable = true; }

        Button b = UIKit.Button(card, label, () =>
        {
            if (Career.UnlockSkill(s.id)) Sfx.PlayUI(Sfx.Star, 0.7f);
            RefreshCareer();
        }, new Vector2(170f, 34f), 15f);
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-10f, 8f);
        b.interactable = interactable;
    }

    // ---------------------------------------------------------------------
    void BuildMastery()
    {
        RectTransform list = UIKit.Rect("List", careerContent);
        UIKit.Stretch(list);
        UIKit.VerticalLayout(list.gameObject, 0, 8f, TextAnchor.UpperLeft, false);

        var info = UIKit.Text(list, $"<color={Grey}>Ustalık puanı: öldürme 1 · kafadan vuruş +1 · 200 m üstü +1. Seviyeler kaplama ve kalıcı bonus açar.</color>", 17f, Color.white);
        UIKit.Layout(info, 28f);

        foreach (ArmoryItem w in Armory.InCategory(ArmoryCategory.Weapon))
        {
            int points = Career.MasteryPoints(w.id);
            int level = Career.MasteryLevel(points);
            bool owned = Progression.Owns(w.id);

            RectTransform card = UIKit.Rect(w.id, list);
            UIKit.Layout(card, 92f);
            card.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, owned ? 0.06f : 0.025f);

            string progress = level >= Career.MasteryThresholds.Length ? "en yüksek seviye"
                            : $"{points}/{Career.MasteryThresholds[level]} puan";
            var name = UIKit.Text(card, $"{w.name}  <size=16><color={Gold}>USTALIK {level}</color>  <color={Grey}>{progress}</color></size>",
                                  22f, owned ? Color.white : new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.TopLeft, true);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(18f, 8f);
            name.rectTransform.offsetMax = new Vector2(-300f, -10f);

            var rewards = new System.Text.StringBuilder();
            for (int i = 0; i < Career.MasteryRewards.Length; i++)
            {
                if (i > 0) rewards.Append("   ");
                rewards.Append(i < level ? $"<color={Green}>■ {Career.MasteryRewards[i]}</color>" : $"<color={Grey}>□ {Career.MasteryRewards[i]}</color>");
            }
            var rew = UIKit.Text(card, rewards.ToString(), 15f, Color.white, TextAlignmentOptions.BottomLeft);
            rew.rectTransform.anchorMin = Vector2.zero;
            rew.rectTransform.anchorMax = Vector2.one;
            rew.rectTransform.offsetMin = new Vector2(18f, 10f);
            rew.rectTransform.offsetMax = new Vector2(-300f, -40f);

            if (!owned) continue;
            string camo = Career.CamoNames[Career.SelectedCamo(w.id)];
            Button b = UIKit.Button(card, $"KAPLAMA: {camo.ToUpperInvariant()}  →", () => { Career.CycleCamo(w.id); RefreshCareer(); }, new Vector2(270f, 46f), 15f);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-16f, 0f);
            b.interactable = level >= 1;
        }
    }

    // ---------------------------------------------------------------------
    void BuildChallenges()
    {
        RectTransform grid = UIKit.Rect("Grid", careerContent);
        UIKit.Stretch(grid);
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(546f, 72f);
        g.spacing = new Vector2(12f, 6f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 2;

        foreach (ChallengeDef c in Career.Challenges)
        {
            bool done = Career.IsChallengeDone(c.id);
            int value = Mathf.Min(Career.Counter(c.counter), c.goal);

            RectTransform card = UIKit.Rect(c.id, grid);
            card.gameObject.AddComponent<Image>().color = done ? new Color(0.55f, 0.9f, 0.56f, 0.12f) : new Color(1f, 1f, 1f, 0.05f);

            string mark = done ? $"<color={Green}>■</color>" : $"<color={Grey}>□</color>";
            string progress = done ? $"<color={Green}>TAMAMLANDI</color>" : (c.goal > 1 ? $"{value}/{c.goal}" : "");
            var t = UIKit.Text(card, $"{mark} <b>{c.name}</b>   <size=15>{progress}</size>\n<size=15><color={Grey}>{c.description}</color></size>",
                               19f, Color.white, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(14f, 4f);
            t.rectTransform.offsetMax = new Vector2(-150f, -4f);

            string reward = $"+{c.rewardXp} XP" + (c.rewardCredits > 0 ? $"\n+{c.rewardCredits:N0} kr" : "");
            var r = UIKit.Text(card, reward, 15f, UIKit.Gold, TextAlignmentOptions.MidlineRight, true);
            r.rectTransform.anchorMin = Vector2.zero;
            r.rectTransform.anchorMax = Vector2.one;
            r.rectTransform.offsetMin = new Vector2(14f, 4f);
            r.rectTransform.offsetMax = new Vector2(-14f, -4f);
        }
    }

    // ---------------------------------------------------------------------
    void BuildRecords()
    {
        int shots = Career.Counter("shots"), hits = Career.Counter("hits");
        int played = Career.Counter("missions_played"), won = Career.Counter("missions_won");
        string acc = shots > 0 ? $"%{Mathf.RoundToInt(hits * 100f / shots)}" : "-";
        string M(float v) => v > 0f ? $"{Mathf.RoundToInt(v)} m" : "-";

        var t = UIKit.Text(careerContent,
            $"Rütbe<pos=45%><b>{Career.RankName(Career.Level)}</b>  <color={Grey}>({Career.Xp:N0} XP)</color>\n" +
            $"Görevler<pos=45%><b>{won}</b> <color={Grey}>başarılı / {played} oynanan</color>\n" +
            $"Etkisiz hale getirilen<pos=45%><b>{Career.Counter("kills")}</b>\n" +
            $"Kafadan vuruş<pos=45%><b>{Career.Counter("headshots")}</b>\n" +
            $"İsabet<pos=45%><b>{acc}</b>  <color={Grey}>({hits}/{shots})</color>\n" +
            $"En uzun öldürme<pos=45%><b><color={Gold}>{M(Career.Record("longest_kill"))}</color></b>\n" +
            $"En uzun kafadan vuruş<pos=45%><b><color={Gold}>{M(Career.Record("longest_headshot"))}</color></b>\n" +
            $"En uzun kafadan vuruş serisi<pos=45%><b>{Mathf.RoundToInt(Career.Record("best_streak"))}</b>\n" +
            $"En yüksek puan<pos=45%><b>{Mathf.RoundToInt(Career.Record("best_score")):N0}</b>\n" +
            $"Arbaletle / yüzüstü / dürbünsüz<pos=45%><b>{Career.Counter("crossbow_kills")} / {Career.Counter("prone_kills")} / {Career.Counter("noscope_kills")}</b>\n" +
            $"Durdurulan araç<pos=45%><b>{Career.Counter("vehicles")}</b>\n" +
            $"Hayatta kalma rekoru<pos=45%><b><color={Gold}>{Mathf.RoundToInt(Career.Record("best_wave"))}. dalga</color></b>\n" +
            $"Poligonda en uzun isabet<pos=45%><b>{Mathf.RoundToInt(Career.Record("longest_steel"))} m</b>\n" +
            $"Meydan okumalar<pos=45%><b>{Career.ChallengesDone} / {Career.Challenges.Count}</b>",
            22f, Color.white, TextAlignmentOptions.TopLeft);
        t.lineSpacing = 12f;
        UIKit.Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(20f, 0f);
    }
}
