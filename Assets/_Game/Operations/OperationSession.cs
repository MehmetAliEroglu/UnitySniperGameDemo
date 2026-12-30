using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Operations;
using Debrief;

public static class OperationSession
{
    public static Land World { get; private set; }
    public static LevelInfo Info { get; private set; }
    public static bool Active => World != null;
    public static bool ForcedCombat => Active && (World.job==Job.Hold || World.job==Job.Protect);
    public static float Par => Active ? (180 + World.cfg.Size*.42f + World.cfg.v[11]*6) : 300;
    public static readonly string[] Biomes = { "Temperate Forest","Autumn Forest","Snowy Mountains","Desert",
        "Rocky Canyon","Industrial Valley","Coastal Region","Rural Village","Urban Outskirts" };
    public static readonly string[] Jobs = {"Otomatik","Alanı temizle","VIP","Rehine kurtar","İstihbarat","Gizli belge",
        "Kaynağı koru","Kayıp ekipman","Bölgeye ulaş","Fotoğraf keşfi","Konvoy","Mevzi savun","Tahliye"};
    public static readonly WorldTheme[] Themes = {WorldTheme.Training,WorldTheme.Training,WorldTheme.Snow,WorldTheme.Desert,
        WorldTheme.Canyon,WorldTheme.Harbor,WorldTheme.Harbor,WorldTheme.Training,WorldTheme.Harbor};
    public static void Clear() { World=null; Info=null; }
    public static void Select(Land w)
    {
        if (w==null || w.Validate()!=null) throw new ArgumentException("Geçersiz dünya");
        World=w;
        var c=w.cfg;
        Info=new LevelInfo {
            id="op_"+w.Fingerprint().ToString("X16"),title=Jobs[(int)w.job]+"  ·  "+Biomes[c.Biome],
            theme=c.v[9]==3?WorldTheme.NightBase:Themes[c.Biome], seed=unchecked((int)c.seed),
            briefing="Operasyon  /  "+c.seed+"     •     M  harita     •     E  etkileşim"+(c.version>=2?"     •     K  kapı":"")+"\n"+
                (c.Hardcore?"Hardcore · can yenilenmez. ":"")+"İlk başarı ödüllüdür. Tekrarlar kişisel rekor içindir.",
            windDirection=w.Stream(StreamId.WeatherSeed).Pick(360),windSpeed=1+c.v[10]*1.5f,windGust=.3f
        };
    }

    public static void Finish(Report report)
    {
        var book=OperationBook.Read();
        bool grant=book.Complete(World,report);
        // Reserve before crediting. A failed write cannot permit repeated claims.
        if(grant && book.Save())
        {
            var c=World.cfg;
            float difficulty=1+.18f*c.v[10]+.009f*c.v[11]+(c.Hardcore?.35f:0);
            float performance=.5f+report.Points/2000f;
            float basePay=350+c.Size*.15f+report.required*125+report.bonuses*115+(ForcedCombat?200:0);
            report.credits=Mathf.RoundToInt(basePay*difficulty*performance);
            report.xp=report.credits/3;
            Progression.AddCredits(report.credits);
            Career.AddXp(report.xp);
        }
        else if(!grant) book.Save();
        report.xpAfter=Career.Xp;
        report.rank=Career.Level;
        report.masteryStart=report.masteryEnd=Career.MasteryLevel(Progression.EquippedWeaponId);
        report.masteryPoints=Career.MasteryPoints(Progression.EquippedWeaponId);
    }
}

[Serializable]
public sealed class OperationBook
{
    public int version=1;
    public List<Record> records=new();
    public List<string> paid=new();
    public bool damaged;
    static string FileName => Path.Combine(Application.persistentDataPath,"operations-v1.json");
    public static OperationBook Read()
    {
        try
        {
            if(!File.Exists(FileName)) return new OperationBook();
            if(new FileInfo(FileName).Length<4194304)
            {
                var b=JsonUtility.FromJson<OperationBook>(File.ReadAllText(FileName));
                if(b!=null && b.version==1 && b.records!=null && b.paid!=null && b.records.Count<=256 &&
                    b.records.TrueForAll(r=>r!=null && Config.TryCode(r.code,out _))) return b;
            }
        }
        catch(Exception e){Debug.LogWarning(e.Message);}
        return new OperationBook{damaged=true};
    }
    public bool Save()
    {
        if(damaged) return false;
        try
        {
            File.WriteAllText(FileName+".tmp",JsonUtility.ToJson(this));
            if(File.Exists(FileName)) File.Replace(FileName+".tmp",FileName,FileName+".bak");
            else File.Move(FileName+".tmp",FileName);
            return true;
        }
        catch(Exception e){Debug.LogWarning(e.Message);return false;}
    }
    public Record Get(string code)
    {
        var row=records.Find(r=>r.code==code);
        if(row==null)
        {
            row=new Record{code=code};
            records.Add(row);
        }
        return row;
    }
    public void StartRun(Land w)
    {
        var row=Get(w.cfg.Code);
        records.Remove(row); records.Insert(0,row); row.plays++;
        while(records.Count>256) records.RemoveAt(records.FindLastIndex(r=>!r.favorite));
        Save();
    }
    public bool Complete(Land w,Report r)
    {
        var row=Get(w.cfg.Code);
        if(string.IsNullOrEmpty(row.grade) || r.Points>row.best){row.grade=r.Grade;row.best=r.Points;}
        if(!r.success) return false;
        if(row.fastest==0 || row.fastest>r.seconds) row.fastest=r.seconds;
        string seed=w.cfg.seed.ToString("X16");
        if(damaged || paid.Contains(seed) || paid.Count>=100000) return false;
        paid.Add(seed);
        return true;
    }
}
