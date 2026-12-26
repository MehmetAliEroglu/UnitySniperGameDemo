using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir askerin doğacağı yer ve devriye rotası.</summary>
public class SoldierSpawn
{
    public Vector3 position;
    public float yaw;
    /// <summary>Devriye noktaları (boşsa yerinde durur ve etrafa bakar).</summary>
    public Vector3[] route;
    public bool isVip;
    /// <summary>Gözcü: yerinden ayrılmaz (kule, çatı, konteyner üstü).</summary>
    public bool stationary;
    /// <summary>Karşı keskin nişancı: çok uzağı görür, dürbünü parlar, nişan alıp tek güçlü atış yapar.</summary>
    public bool sniper;
    /// <summary>İsabet çarpanı (ilk level düşük).</summary>
    public float accuracy = 1f;
    /// <summary>Oyuncuyu uyarmak için bilerek ıskalanan ilk atış sayısı.</summary>
    public int warningShots;
    /// <summary>Devriye noktasında bekleme süresi (sn). 0 ise varsayılan 1-3,5.</summary>
    public float waitMin, waitMax;
    /// <summary>Rotanın iki ucunda (0 ve restIndex) verilen uzun mola (sn). 0 ise yok.</summary>
    public float restMin, restMax;
    public int restIndex;
}

/// <summary>Askerlerin görünümü (dünyaya göre üniforma).</summary>
public struct SoldierStyle
{
    public Color uniform, vest, helmet, skin, vipCoat, vipHat;
    public bool headlamp;
    /// <summary>Hazır karakter modeli (Resources/Models/Characters). Boşsa Soldier_Male / Suit_Male.</summary>
    public string character, vipCharacter;
}

/// <summary>WorldBuilder'ın kurduğu dünyanın oyun açısından önemli noktaları.</summary>
public class WorldLayout
{
    public WorldTheme theme;
    public Vector3 playerSpawn;
    public float playerYaw;
    public readonly List<SoldierSpawn> soldiers = new List<SoldierSpawn>();
    public readonly List<Vector3> coverPoints = new List<Vector3>();
    /// <summary>Çit / duvar geçitleri: ilerleyen asker önü kapalıysa buraya yönelir.</summary>
    public readonly List<Vector3> gates = new List<Vector3>();
    public Vector3? extraction;
    /// <summary>Düşman bölgesinin merkezi (menüde kamera buraya bakar).</summary>
    public Vector3 focus;
    public float sightRange = 100f;
    public SoldierStyle style;
    public WeatherFX.Kind weather = WeatherFX.Kind.None;
    /// <summary>Hareketli hedef görevi: konvoy güzergâhı (yoksa null).</summary>
    public ConvoyPlan convoy;
    /// <summary>Hayatta kalma modu: savunulan tepe, doğma noktaları (yoksa null).</summary>
    public SurvivalPlan survival;
    /// <summary>Atış poligonu (yoksa null).</summary>
    public RangePlan range;
}
