using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ana menüdeki "KENDİ DÜNYAM" listesi. Dünya Kurucu penceresi doldurur.</summary>
public sealed class KitWorlds : ScriptableObject
{
    [Serializable] public struct Entry { public string title,path; }
    public List<Entry> dunyalar=new();
    public const string Key="Kit/Worlds";
    public static List<Entry> All{get{var w=Resources.Load<KitWorlds>(Key);return w?w.dunyalar:new List<Entry>();}}
}
