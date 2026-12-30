using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level dünyalarını koddan inşa eder. Her tema: zemin, uzak dağlar, oyuncunun atış noktası
/// (merdivenli kayalık/çatı/tepe), düşman bölgesi, askerlerin rotaları, siper noktaları ve atmosfer (ışık, sis, gökyüzü).
/// Oyuncu kuzeye (+Z) bakarak başlar; düşman bölgesi 90-170 m ileridedir.
/// </summary>
public static class WorldBuilder
{
    public static WorldLayout Build(WorldTheme theme, int seed, Transform root, bool preview)
    {
        var kit = new WorldKit(root, seed);
        var layout = new WorldLayout { theme = theme };

        switch (theme)
        {
            case WorldTheme.Desert: Desert(kit, layout); break;
            case WorldTheme.Snow: Snow(kit, layout); break;
            case WorldTheme.Harbor: Harbor(kit, layout); break;
            case WorldTheme.NightBase: NightBase(kit, layout); break;
            case WorldTheme.Canyon: Canyon(kit, layout, preview); break;
            case WorldTheme.Survival: SurvivalArena(kit, layout, preview); break;
            case WorldTheme.Range: ShootingRange(kit, layout, preview); break;
            case WorldTheme.Frontier: FrontierBuilder.Build(seed, kit, layout); break;
            case WorldTheme.SilentValley:
                SilentValleyWorld.Populate(kit, layout, preview);
                if (!preview) Boundaries(kit, -1000f, 1000f, -1000f, 1000f, 550f);
                break;
            default: Training(kit, layout); break;
        }

        kit.Finish();
        return layout;
    }

    // =====================================================================
    #region Ortak
    static void Ground(WorldKit k, Color color, float smooth = 0.1f)
    {
        k.Box(new Vector3(0f, -1f, 80f), new Vector3(1000f, 2f, 1000f), color, 0f, true, null, true, smooth);
    }

    static void Boundaries(WorldKit k, float minX, float maxX, float minZ, float maxZ, float height = 40f)
    {
        float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
        float w = maxX - minX, d = maxZ - minZ;
        k.InvisibleWall(new Vector3(minX, height * 0.5f, cz), new Vector3(1f, height, d));
        k.InvisibleWall(new Vector3(maxX, height * 0.5f, cz), new Vector3(1f, height, d));
        k.InvisibleWall(new Vector3(cx, height * 0.5f, minZ), new Vector3(w, height, 1f));
        k.InvisibleWall(new Vector3(cx, height * 0.5f, maxZ), new Vector3(w, height, 1f));
    }

    /// <summary>Ufuktaki dağ/kaya silüetleri (çarpışmasız).</summary>
    static void DistantMountains(WorldKit k, Color color, int count, float minH, float maxH, bool rounded)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i / (float)count) * Mathf.PI * 2f + k.Range(-0.1f, 0.1f);
            float r = k.Range(360f, 480f);
            Vector3 p = new Vector3(Mathf.Sin(a) * r, 0f, 80f + Mathf.Cos(a) * r);
            float h = k.Range(minH, maxH);
            float w = k.Range(60f, 140f);
            if (rounded) k.Sphere(p, new Vector3(w * 1.6f, h * 2f, w * 1.3f), k.Vary(color, 0.04f), false);
            else k.Box(p + Vector3.up * h * 0.5f, new Vector3(w, h, w * k.Range(0.6f, 1.2f)), k.Vary(color, 0.04f), k.Range(0f, 90f), false);
        }
    }

    static bool InAny(Vector3 p, List<Rect> zones)
    {
        foreach (Rect r in zones) if (r.Contains(new Vector2(p.x, p.z))) return true;
        return false;
    }

    /// <summary>Yasak bölgelerin dışında rastgele nokta.</summary>
    static Vector3 RandomPoint(WorldKit k, Rect area, List<Rect> avoid)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            var p = new Vector3(k.Range(area.xMin, area.xMax), 0f, k.Range(area.yMin, area.yMax));
            if (!InAny(p, avoid)) return p;
        }
        return new Vector3(area.xMin, 0f, area.yMin);
    }

    static void Wall(WorldKit k, Vector3 a, Vector3 b, float height, float thickness, Color color)
    {
        Vector3 dir = b - a;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        k.BoxOnGround((a + b) * 0.5f, new Vector3(thickness, height, dir.magnitude + thickness), color, yaw);
    }

    /// <summary>Oyuncunun kayalık atış noktası: merdivenli yüksek blok + ön siper + çevre kayalar.</summary>
    static void SniperRock(WorldKit k, WorldLayout L, float height, Vector3 size, Color rock, Color bags, float zCenter)
    {
        k.Box(new Vector3(0f, height * 0.5f, zCenter), new Vector3(size.x, height, size.z), rock);
        // yanlara düzensiz kaya parçaları
        for (int i = 0; i < 8; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 p = new Vector3(side * (size.x * 0.5f + k.Range(-1f, 2f)), 0f, zCenter + k.Range(-size.z * 0.5f, size.z * 0.5f));
            k.Rock(p, k.Range(3f, height * 0.7f), rock * 0.92f);
        }
        float back = zCenter - size.z * 0.5f;
        float run = Mathf.Ceil(height / 0.4f) * 0.5f;
        k.Stairs(new Vector3(-size.x * 0.25f, 0f, back - run), 0f, height, 3f, rock * 0.85f);

        float front = zCenter + size.z * 0.5f;
        k.FiringPort(new Vector3(-5f, height, front - 0.7f), new Vector3(5f, height, front - 0.7f), 1.2f, Vector3.forward, bags);
        k.Crate(new Vector3(size.x * 0.3f, height, zCenter), 1f, new Color(0.35f, 0.38f, 0.25f), 15f);

        L.playerSpawn = new Vector3(0f, height, front - 1.7f);   // mazgalın hemen arkası: yatınca da görür
        L.playerYaw = 0f;
    }

    /// <summary>İlk leveldeki askerlerin üniforması.</summary>
    public static SoldierStyle TrainingStyle()
    {
        SoldierStyle s = DesertStyle();
        s.uniform = new Color(0.32f, 0.38f, 0.26f);
        s.vest = new Color(0.22f, 0.26f, 0.18f);
        s.helmet = new Color(0.3f, 0.35f, 0.24f);
        return s;
    }

    static SoldierSpawn Patrol(WorldLayout L, params Vector3[] route)
    {
        var s = new SoldierSpawn { position = route[0], route = route, yaw = 180f };
        L.soldiers.Add(s);
        return s;
    }

    static SoldierSpawn Guard(WorldLayout L, Vector3 pos, float yaw)
    {
        var s = new SoldierSpawn { position = pos, yaw = yaw, stationary = true };
        L.soldiers.Add(s);
        return s;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    #endregion

    // =====================================================================
    #region Eğitim (sadece menü önizlemesi; oyunda elle yapılmış GameScene kullanılır)
    static void Training(WorldKit k, WorldLayout L)
    {
        Color grass = new Color(0.36f, 0.46f, 0.27f), pine = new Color(0.18f, 0.32f, 0.2f), trunk = new Color(0.32f, 0.23f, 0.15f);
        Color wood = new Color(0.5f, 0.36f, 0.22f), bags = new Color(0.55f, 0.5f, 0.38f), cloth = new Color(0.35f, 0.4f, 0.28f);
        Ground(k, grass);
        DistantMountains(k, new Color(0.4f, 0.48f, 0.45f), 16, 40f, 110f, true);

        var avoid = new List<Rect> { new Rect(-40f, -20f, 80f, 120f) };
        for (int i = 0; i < 90; i++)
        {
            Vector3 p = RandomPoint(k, new Rect(-140f, -40f, 280f, 260f), avoid);
            if (k.Chance(0.4f)) k.LeafyTree(p, k.Range(6f, 10f));
            else k.Pine(p, k.Range(1.3f, 2.2f), pine, trunk);
        }
        for (int i = 0; i < 40; i++) k.Bush(RandomPoint(k, new Rect(-100f, -30f, 200f, 200f), avoid));

        k.Watchtower(V(-18f, 0f, 30f), 6f, wood, cloth);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = V(-20f + i * 8f, 0f, 70f);
            k.BoxOnGround(p, V(0.15f, 1.6f, 0.15f), wood, 0f, false);
            k.Box(p + Vector3.up * 1.9f, V(1.1f, 1.1f, 0.08f), new Color(0.9f, 0.9f, 0.85f), 0f, false);
            k.Box(p + Vector3.up * 1.9f + Vector3.back * 0.05f, V(0.5f, 0.5f, 0.06f), new Color(0.75f, 0.15f, 0.12f), 0f, false);
        }
        k.Sandbags(V(-10f, 0f, 45f), V(10f, 0f, 45f), 1.1f, bags);
        k.Tent(V(20f, 0f, 30f), 20f, cloth);
        k.Tent(V(25f, 0f, 38f), -15f, cloth);
        k.CrateStack(V(12f, 0f, 50f), wood);

        L.style = TrainingStyle();
        Patrol(L, V(-15f, 0f, 55f), V(15f, 0f, 55f));
        Patrol(L, V(18f, 0f, 75f), V(-18f, 0f, 80f));
        Guard(L, V(-18f, 6.1f, 30f), 180f);

        L.playerSpawn = V(0f, 0f, -10f);
        L.focus = V(0f, 3f, 55f);
    }
    #endregion

    // =====================================================================
    #region Çöl Karakolu
    internal static SoldierStyle DesertStyle() => new SoldierStyle
    {
        uniform = new Color(0.62f, 0.54f, 0.4f),
        vest = new Color(0.45f, 0.4f, 0.3f),
        helmet = new Color(0.52f, 0.46f, 0.33f),
        skin = new Color(0.72f, 0.55f, 0.42f),
        vipCoat = new Color(0.25f, 0.3f, 0.22f),
        vipHat = new Color(0.62f, 0.1f, 0.1f)
    };

    static void Desert(WorldKit k, WorldLayout L)
    {
        Color sand = new Color(0.86f, 0.73f, 0.5f), rock = new Color(0.64f, 0.46f, 0.32f);
        Color adobe = new Color(0.82f, 0.66f, 0.46f), adobeDark = new Color(0.66f, 0.52f, 0.37f);
        Color wood = new Color(0.45f, 0.32f, 0.2f), cloth = new Color(0.62f, 0.55f, 0.4f), metal = new Color(0.5f, 0.44f, 0.34f);

        Ground(k, sand);
        Boundaries(k, -170f, 170f, -60f, 260f);
        DistantMountains(k, new Color(0.7f, 0.52f, 0.38f), 18, 30f, 90f, false);

        var avoid = new List<Rect> { new Rect(-25f, -40f, 50f, 60f), new Rect(-50f, 80f, 100f, 80f), new Rect(-30f, 15f, 60f, 70f) };
        for (int i = 0; i < 28; i++)
        {
            Vector3 p = RandomPoint(k, new Rect(-160f, -50f, 320f, 300f), avoid);
            float w = k.Range(25f, 60f), duneH = k.Range(3f, 8f);
            k.Sphere(p + Vector3.down * duneH * 0.2f, V(w, duneH, w * k.Range(0.7f, 1.3f)), k.Vary(sand, 0.03f), true, true);
        }
        for (int i = 0; i < 35; i++) k.Rock(RandomPoint(k, new Rect(-150f, -50f, 300f, 300f), avoid), k.Range(0.8f, 3.5f), rock);
        for (int i = 0; i < 40; i++) k.Cactus(RandomPoint(k, new Rect(-150f, -50f, 300f, 300f), avoid));
        for (int i = 0; i < 10; i++) k.TallRock(RandomPoint(k, new Rect(-150f, 0f, 300f, 250f), avoid), k.Range(6f, 14f));
        // vaha: batı duvarının dışında palmiyeler
        k.Cylinder(V(-56f, -0.05f, 120f), 7f, 0.1f, new Color(0.2f, 0.42f, 0.48f), false, null, true, 0.9f);
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f;
            k.Palm(V(-56f + Mathf.Cos(a) * k.Range(8f, 11f), 0f, 120f + Mathf.Sin(a) * k.Range(8f, 11f)));
        }

        // Oyuncunun kayalığı
        SniperRock(k, L, 9f, V(26f, 9f, 16f), rock, new Color(0.7f, 0.62f, 0.45f), -2f);
        // gölgelik
        foreach (var c in new[] { V(-3.5f, 0f, -1f), V(3.5f, 0f, -1f), V(-3.5f, 0f, 4f), V(3.5f, 0f, 4f) })
            k.BoxOnGround(c + Vector3.up * 9f, V(0.12f, 4.8f, 0.12f), wood, 0f, false);
        k.Box(V(0f, 13.85f, 1.5f), V(8f, 0.05f, 6.5f), cloth, 0f, false);

        // Karakol duvarları (güneyde kapı)
        float h = 2.6f, t = 0.7f;
        Wall(k, V(-35f, 0f, 92f), V(-5f, 0f, 92f), h, t, adobe);
        Wall(k, V(5f, 0f, 92f), V(35f, 0f, 92f), h, t, adobe);
        Wall(k, V(-35f, 0f, 148f), V(35f, 0f, 148f), h, t, adobe);
        Wall(k, V(-35f, 0f, 92f), V(-35f, 0f, 124f), h, t, adobe);
        Wall(k, V(-35f, 0f, 132f), V(-35f, 0f, 148f), h, t, adobe);
        Wall(k, V(35f, 0f, 92f), V(35f, 0f, 148f), h, t, adobe);

        k.House(V(-22f, 0f, 132f), V(10f, 4.5f, 8f), 0f, adobe, adobeDark, false);
        k.House(V(19f, 0f, 136f), V(12f, 5f, 9f), 0f, adobe, adobeDark, false);
        k.House(V(-4f, 0f, 140f), V(9f, 4f, 7f), 0f, adobe, adobeDark, false);
        k.House(V(23f, 0f, 108f), V(7f, 3.5f, 6f), 90f, adobe, adobeDark, false);
        k.House(V(-24f, 0f, 106f), V(8f, 3.5f, 7f), 0f, adobe, adobeDark, false);

        float towerTop1 = k.Watchtower(V(-31f, 0f, 96f), 7f, wood, cloth);
        float towerTop2 = k.Watchtower(V(31f, 0f, 144f), 7f, wood, cloth);

        k.Tent(V(5f, 0f, 104f), 20f, cloth);
        k.Tent(V(11f, 0f, 101f), -10f, cloth);
        k.Truck(V(-12f, 0f, 104f), 75f, metal);
        foreach (var p in new[] { V(4f, 0f, 120f), V(14f, 0f, 124f), V(-14f, 0f, 121f), V(-2f, 0f, 97f), V(27f, 0f, 125f) })
            k.CrateStack(p, wood, k.Range(0f, 90f));
        foreach (var p in new[] { V(10f, 0f, 130f), V(-28f, 0f, 141f), V(-18f, 0f, 98f) })
            k.BarrelGroup(p, new Color(0.45f, 0.35f, 0.2f));
        k.Sandbags(V(-8f, 0f, 97f), V(-3f, 0f, 97f), 1.1f, new Color(0.7f, 0.62f, 0.45f));
        k.Campfire(V(-3f, 0f, 121f));
        Light campfire = k.AddLight(V(-3f, 1f, 121f), new Color(1f, 0.6f, 0.3f), 2f, 10f);
        campfire.gameObject.AddComponent<LightFlicker>().baseIntensity = 2f;
        k.Van(V(-20f, 0f, 84f), 80f);
        k.Sandbags(V(4f, 0f, 98f), V(9f, 0f, 98f), 1.1f, new Color(0.7f, 0.62f, 0.45f));
        // su kulesi
        foreach (var c in new[] { V(4f, 0f, 132f), V(6f, 0f, 132f), V(4f, 0f, 134f), V(6f, 0f, 134f) })
            k.BoxOnGround(c, V(0.2f, 6f, 0.2f), wood);
        k.Cylinder(V(5f, 6f, 133f), 1.7f, 2.4f, metal);

        L.style = DesertStyle();
        L.sightRange = 115f;
        L.weather = WeatherFX.Kind.Dust;
        L.focus = V(0f, 4f, 120f);

        Guard(L, V(-31f, towerTop1, 96f), 190f);
        Guard(L, V(31f, towerTop2, 144f), 200f);
        Guard(L, V(19f, 5.1f, 134f), 180f).sniper = true;     // çatıda karşı keskin nişancı
        Patrol(L, V(-8f, 0f, 88f), V(8f, 0f, 88f));
        Patrol(L, V(-14f, 0f, 114f), V(10f, 0f, 116f), V(12f, 0f, 127f), V(-10f, 0f, 126f));
        Patrol(L, V(-12f, 0f, 145f), V(8f, 0f, 145f));
        Patrol(L, V(40f, 0f, 98f), V(40f, 0f, 142f));

        L.coverPoints.AddRange(new[]
        {
            V(-5f, 0f, 99f), V(6f, 0f, 100f), V(-14f, 0f, 119f), V(14f, 0f, 122f), V(4f, 0f, 118f),
            V(-9f, 0f, 111f), V(26f, 0f, 123f), V(-28f, 0f, 103f), V(19f, 0f, 103f), V(-20f, 0f, 137f), V(12f, 0f, 141f)
        });
    }
    #endregion

    // =====================================================================
    #region Kar Vadisi
    static void Snow(WorldKit k, WorldLayout L)
    {
        Color snow = new Color(0.93f, 0.95f, 0.98f), snowShade = new Color(0.84f, 0.88f, 0.94f);
        Color rock = new Color(0.45f, 0.47f, 0.52f), wood = new Color(0.38f, 0.27f, 0.18f);
        Color pine = new Color(0.14f, 0.27f, 0.2f), trunk = new Color(0.3f, 0.22f, 0.15f);

        Ground(k, snow, 0.3f);
        Boundaries(k, -160f, 160f, -110f, 260f);
        DistantMountains(k, new Color(0.75f, 0.8f, 0.88f), 20, 60f, 150f, true);

        // Oyuncunun tepesi (yumuşak eğimli, yürünebilir)
        k.Sphere(V(0f, -6f, -2f), V(72f, 24f, 62f), snowShade, true, true);
        k.FiringPort(V(-4f, 5.6f, 4f), V(4f, 5.6f, 4f), 1.1f, Vector3.forward, new Color(0.75f, 0.76f, 0.72f));
        k.Rock(V(6f, 5.2f, 1f), 2.5f, rock);
        k.Rock(V(-7f, 5f, -2f), 3f, rock);
        L.playerSpawn = V(0f, 5.95f, 2.9f);
        L.playerYaw = 0f;

        // Tepe ile köy arasındaki açık arazide alçak kayalar: ilerleyen düşmanın ara siperleri
        foreach (Vector3 p in new[] { V(-14f, 0f, 98f), V(9f, 0f, 94f), V(-4f, 0f, 82f), V(18f, 0f, 78f), V(-20f, 0f, 74f),
                                      V(6f, 0f, 66f), V(-11f, 0f, 59f), V(16f, 0f, 55f), V(-1f, 0f, 47f) })
            k.Rock(p, 2.6f, rock);

        // Köy
        k.House(V(-18f, 0f, 128f), V(7f, 3.2f, 6f), 10f, wood, snow, true);
        k.House(V(16f, 0f, 126f), V(8f, 3.2f, 6f), -8f, wood, snow, true);
        k.House(V(-14f, 0f, 150f), V(9f, 3.4f, 7f), 0f, wood, snow, true);
        k.House(V(15f, 0f, 151f), V(7f, 3.2f, 6f), 5f, wood, snow, true);
        k.House(V(0f, 0f, 162f), V(11f, 3.8f, 8f), 0f, wood * 0.85f, snow, true);
        k.House(V(-29f, 0f, 139f), V(6f, 3f, 5f), 80f, wood, snow, true);
        k.House(V(29f, 0f, 138f), V(6f, 3f, 5f), -80f, wood, snow, true);

        k.Fence(V(-38f, 0f, 112f), V(-10f, 0f, 112f), 1.4f, wood);
        k.Fence(V(10f, 0f, 112f), V(38f, 0f, 112f), 1.4f, wood);

        // kamp ateşi
        if (!k.Model("Nature/campfire_logs", V(0f, 0f, 139f), 0f, 1.4f, ModelLibrary.Fit.Largest, false))
            for (int i = 0; i < 3; i++)
                k.LyingCylinder(V(0f, 0.15f, 139f), 0.12f, 1.4f, wood * 0.6f, i * 60f, false);
        k.LogStack(V(-23f, 0f, 124f), 10f);
        k.LogStack(V(21f, 0f, 120f), -8f);
        k.LogStack(V(-9f, 0f, 156f), 0f);
        Light fire = k.AddLight(V(0f, 1f, 139f), new Color(1f, 0.55f, 0.25f), 3f, 14f);
        fire.gameObject.AddComponent<LightFlicker>().baseIntensity = 3f;
        k.Sphere(V(0f, 0.35f, 139f), V(0.6f, 0.5f, 0.6f), new Color(1f, 0.5f, 0.15f), false, false, null, true, new Color(3f, 1.2f, 0.3f));

        // telsiz kulesi
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                k.BoxOnGround(V(32f + x * 1.2f, 0f, 165f + z * 1.2f), V(0.15f, 18f, 0.15f), rock, 0f);
        for (int i = 1; i < 6; i++) k.Box(V(32f, i * 3f, 165f), V(2.6f, 0.1f, 2.6f), rock, 0f, false);
        Light beacon = k.AddLight(V(32f, 18.4f, 165f), new Color(1f, 0.15f, 0.1f), 3f, 12f);
        var blink = beacon.gameObject.AddComponent<LightFlicker>();
        blink.baseIntensity = 2f; blink.amount = 2f; blink.speed = 1.2f;
        k.Sphere(V(32f, 18.2f, 165f), V(0.4f, 0.4f, 0.4f), Color.red, false, false, null, true, new Color(3f, 0.2f, 0.1f));

        foreach (var p in new[] { V(-8f, 0f, 120f), V(11f, 0f, 140f), V(-22f, 0f, 142f), V(22f, 0f, 145f) })
            k.CrateStack(p, wood * 0.9f, k.Range(0f, 90f));

        // Çam ormanı (görüş koridoru açık bırakılır)
        var avoid = new List<Rect>
        {
            new Rect(-46f, 104f, 92f, 68f),   // köy ve devriye yolları
            new Rect(-22f, -40f, 44f, 150f),  // tepe ve görüş koridoru
            new Rect(-40f, -75f, 25f, 30f),   // kaçış noktası
        };
        for (int i = 0; i < 170; i++)
            k.Pine(RandomPoint(k, new Rect(-150f, -100f, 300f, 340f), avoid), k.Range(1.4f, 2.6f), pine, trunk, snow);
        for (int i = 0; i < 20; i++) k.Rock(RandomPoint(k, new Rect(-120f, -90f, 240f, 300f), avoid), k.Range(1f, 3f), rock);
        for (int i = 0; i < 25; i++) k.Stone(RandomPoint(k, new Rect(-120f, -90f, 240f, 300f), avoid), k.Range(0.6f, 1.6f));

        L.style = new SoldierStyle
        {
            uniform = new Color(0.8f, 0.82f, 0.85f),
            vest = new Color(0.52f, 0.55f, 0.58f),
            helmet = new Color(0.86f, 0.87f, 0.9f),
            skin = new Color(0.85f, 0.68f, 0.56f),
            vipCoat = new Color(0.12f, 0.12f, 0.14f),
            vipHat = new Color(0.75f, 0.08f, 0.08f)
        };
        L.sightRange = 95f;
        L.weather = WeatherFX.Kind.Snow;
        L.focus = V(0f, 3f, 140f);
        L.extraction = V(-28f, 0f, -62f);

        var vip = Patrol(L, V(-5f, 0f, 134f), V(6f, 0f, 136f), V(5f, 0f, 145f), V(-6f, 0f, 143f));
        vip.isVip = true;
        Patrol(L, V(-9f, 0f, 131f), V(8f, 0f, 132f));
        Patrol(L, V(8f, 0f, 147f), V(-8f, 0f, 147f));
        Patrol(L, V(-8f, 0f, 108f), V(8f, 0f, 108f));
        Patrol(L, V(42f, 0f, 118f), V(42f, 0f, 158f));
        Patrol(L, V(-42f, 0f, 156f), V(-42f, 0f, 118f));
        Guard(L, V(0f, 0f, 156f), 180f);

        L.coverPoints.AddRange(new[]
        {
            V(-14f, 0f, 124f), V(13f, 0f, 122f), V(-10f, 0f, 145f), V(11f, 0f, 146f), V(-8f, 0f, 117f),
            V(9f, 0f, 129f), V(-22f, 0f, 137f), V(21f, 0f, 140f), V(4f, 0f, 156f), V(-5f, 0f, 156f)
        });
    }
    #endregion

    // =====================================================================
    #region Liman
    static void Harbor(WorldKit k, WorldLayout L)
    {
        Color concrete = new Color(0.48f, 0.48f, 0.5f), asphalt = new Color(0.24f, 0.24f, 0.26f);
        Color water = new Color(0.08f, 0.2f, 0.28f), warehouse = new Color(0.55f, 0.5f, 0.45f);
        Color crane = new Color(0.85f, 0.65f, 0.12f), rust = new Color(0.45f, 0.18f, 0.12f);
        Color[] palette =
        {
            new Color(0.7f, 0.2f, 0.15f), new Color(0.15f, 0.35f, 0.6f), new Color(0.82f, 0.45f, 0.1f),
            new Color(0.2f, 0.48f, 0.3f), new Color(0.55f, 0.55f, 0.58f), new Color(0.42f, 0.2f, 0.38f)
        };

        k.Box(V(0f, -3f, 80f), V(1000f, 2f, 1000f), water, 0f, true, null, true, 0.85f);
        k.Box(V(0f, -1f, 90f), V(200f, 2f, 260f), concrete);
        Boundaries(k, -99f, 99f, -40f, 219f, 8f);
        DistantMountains(k, new Color(0.35f, 0.28f, 0.32f), 14, 30f, 80f, true);

        // şeritler
        foreach (float x in new[] { -27f, 0f, 27f }) k.Box(V(x, 0.01f, 118f), V(7f, 0.02f, 120f), asphalt, 0f, false);
        k.Box(V(0f, 0.01f, 116f), V(120f, 0.02f, 7f), asphalt, 0f, false);

        // Oyuncunun deposu (çatıdan atış)
        k.BoxOnGround(V(0f, 0f, -12f), V(32f, 12f, 22f), warehouse);
        for (int i = -6; i <= 6; i++) k.Box(V(i * 2.5f, 6f, -0.95f), V(0.25f, 12f, 0.12f), warehouse * 0.85f, 0f, false);
        k.Box(V(-8f, 2.5f, -0.9f), V(6f, 5f, 0.1f), new Color(0.2f, 0.22f, 0.24f), 0f, false);
        k.Box(V(8f, 2.5f, -0.9f), V(6f, 5f, 0.1f), new Color(0.2f, 0.22f, 0.24f), 0f, false);
        foreach (var e in new[] { (V(0f, 12.4f, -22.8f), V(32f, 0.8f, 0.4f)), (V(-15.8f, 12.4f, -12f), V(0.4f, 0.8f, 22f)), (V(15.8f, 12.4f, -12f), V(0.4f, 0.8f, 22f)) })
            k.Box(e.Item1, e.Item2, warehouse * 0.8f);
        k.Stairs(V(10f, 0f, -38f), 0f, 12f, 3f, new Color(0.4f, 0.4f, 0.42f));
        k.FiringPort(V(-7f, 12f, -1.7f), V(7f, 12f, -1.7f), 1.1f, Vector3.forward, new Color(0.45f, 0.43f, 0.35f));
        k.Box(V(-10f, 13f, -10f), V(3f, 2f, 3f), new Color(0.6f, 0.6f, 0.62f));   // klima ünitesi
        L.playerSpawn = V(0f, 12f, -2.7f);
        L.playerYaw = 0f;

        // Konteyner sahası
        var forced = new Dictionary<Vector2Int, int> { { new Vector2Int(-187, 732), 2 }, { new Vector2Int(53, 1312), 3 } };
        var blocks = new[]
        {
            new Rect(-58f, 70f, 24f, 35f), new Rect(-58f, 128f, 24f, 42f),
            new Rect(-20f, 70f, 16f, 35f), new Rect(-20f, 128f, 16f, 42f),
            new Rect(4f, 70f, 16f, 35f), new Rect(4f, 128f, 16f, 42f),
            new Rect(34f, 70f, 24f, 35f), new Rect(34f, 128f, 24f, 42f),
        };
        foreach (Rect b in blocks)
        {
            for (float x = b.xMin + 1.3f; x < b.xMax; x += 2.6f)
                for (float z = b.yMin + 3.2f; z < b.yMax; z += 6.4f)
                {
                    var key = new Vector2Int(Mathf.RoundToInt(x * 10f), Mathf.RoundToInt(z * 10f));
                    int stack = forced.TryGetValue(key, out int f) ? f : (k.Chance(0.15f) ? 0 : k.Range(1, 4));
                    for (int s = 0; s < stack; s++) k.Container(V(x, s * 2.6f, z), 0f, k.Pick(palette));
                }
        }

        // Liman vinçleri
        foreach (var c in new[] { V(-27f, 0f, 88f), V(27f, 0f, 150f) })
        {
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    k.BoxOnGround(c + V(x * 6f, 0f, z * 4f), V(1f, 24f, 1f), crane);
            k.Box(c + V(0f, 24.5f, -4f), V(13f, 1f, 1f), crane);
            k.Box(c + V(0f, 24.5f, 4f), V(13f, 1f, 1f), crane);
            k.Box(c + V(-10f, 26f, 0f), V(40f, 1.2f, 1.6f), crane);
            k.Box(c + V(4f, 22.5f, 0f), V(3f, 3f, 3f), new Color(0.2f, 0.2f, 0.22f));
        }

        // Gemi (pier dışında)
        k.Box(V(-125f, 2f, 110f), V(22f, 10f, 110f), rust, 0f, false);
        k.Box(V(-125f, 11f, 70f), V(16f, 10f, 18f), new Color(0.85f, 0.85f, 0.82f), 0f, false);
        k.Cylinder(V(-125f, 16f, 80f), 2f, 8f, new Color(0.15f, 0.15f, 0.17f), false);

        foreach (float x in new[] { -27f, 0f, 27f })
            foreach (float z in new[] { 62f, 145f, 172f })
                k.LampPost(V(x + 3.6f, 0f, z), new Color(1f, 0.72f, 0.42f), 2.2f, 18f, 7f);
        foreach (var p in new[] { V(-40f, 0f, 60f), V(45f, 0f, 62f), V(-8f, 0f, 112f), V(10f, 0f, 120f), V(-30f, 0f, 175f) })
            k.BarrelGroup(p, new Color(0.25f, 0.35f, 0.45f));
        k.Truck(V(15f, 0f, 55f), 100f, new Color(0.2f, 0.25f, 0.35f));
        k.Van(V(-40f, 0f, 48f), 15f);
        // ufuk çizgisi: pier kenarlarında endüstriyel binalar ve tanklar
        foreach (float z in new[] { 30f, 190f, 210f })
        {
            k.IndustrialBuilding(V(-84f, 0f, z), 90f, k.Range(12f, 18f));
            k.IndustrialBuilding(V(84f, 0f, z), -90f, k.Range(12f, 18f));
        }
        k.Tank(V(72f, 0f, 45f), 9f);
        k.Tank(V(82f, 0f, 58f), 11f);
        k.Tank(V(-78f, 0f, 62f), 8f);
        k.WaterTower(V(-80f, 0f, 150f), 16f);
        k.Chimney(V(-12f, 12f, -20f), 6f);
        k.Chimney(V(12f, 12f, -20f), 5f);

        L.style = new SoldierStyle
        {
            uniform = new Color(0.18f, 0.2f, 0.26f),
            vest = new Color(0.12f, 0.13f, 0.15f),
            helmet = new Color(0.14f, 0.15f, 0.18f),
            skin = new Color(0.75f, 0.58f, 0.46f),
            vipCoat = new Color(0.3f, 0.25f, 0.2f),
            vipHat = new Color(0.7f, 0.1f, 0.1f),
            character = "BlueSoldier_Male"
        };
        L.sightRange = 100f;
        L.focus = V(0f, 4f, 118f);

        Guard(L, V(-18.7f, 5.2f, 73.2f), 180f);
        Guard(L, V(5.3f, 7.8f, 131.2f), 190f).sniper = true;  // konteyner tepesinde karşı keskin nişancı
        Patrol(L, V(-27f, 0f, 68f), V(-27f, 0f, 168f));
        Patrol(L, V(0f, 0f, 172f), V(0f, 0f, 66f));
        Patrol(L, V(27f, 0f, 68f), V(27f, 0f, 168f));
        Patrol(L, V(-48f, 0f, 116f), V(48f, 0f, 116f));
        Patrol(L, V(-15f, 0f, 45f), V(15f, 0f, 45f));
        Guard(L, V(-30.5f, 0f, 95f), 180f);
        Guard(L, V(46f, 0f, 175f), 210f);

        L.coverPoints.AddRange(new[]
        {
            V(-30f, 0f, 74f), V(-3f, 0f, 74f), V(23f, 0f, 74f), V(31f, 0f, 104f), V(-31f, 0f, 104f),
            V(-3f, 0f, 104f), V(3f, 0f, 130f), V(-23f, 0f, 130f), V(23f, 0f, 130f), V(-9f, 0f, 116f), V(12f, 0f, 116f)
        });
    }
    #endregion

    // =====================================================================
    #region Gece Dağ Üssü
    static void NightBase(WorldKit k, WorldLayout L)
    {
        Color ground = new Color(0.2f, 0.21f, 0.22f), rock = new Color(0.27f, 0.27f, 0.3f);
        Color concrete = new Color(0.38f, 0.38f, 0.4f), bunker = new Color(0.32f, 0.34f, 0.29f);
        Color metal = new Color(0.25f, 0.27f, 0.25f), fence = new Color(0.45f, 0.45f, 0.47f);
        Color wood = new Color(0.3f, 0.24f, 0.18f), olive = new Color(0.22f, 0.25f, 0.18f);

        Ground(k, ground);
        Boundaries(k, -160f, 160f, -80f, 250f);
        DistantMountains(k, new Color(0.12f, 0.13f, 0.17f), 22, 80f, 180f, false);

        var avoid = new List<Rect> { new Rect(-25f, -45f, 50f, 65f), new Rect(-55f, 82f, 110f, 90f), new Rect(-25f, 20f, 50f, 65f), new Rect(30f, -60f, 30f, 40f) };
        for (int i = 0; i < 45; i++) k.Rock(RandomPoint(k, new Rect(-150f, -70f, 300f, 300f), avoid), k.Range(1.5f, 6f), rock);

        SniperRock(k, L, 14f, V(22f, 14f, 16f), rock, new Color(0.35f, 0.34f, 0.28f), -4f);

        // Tel örgü çit (güneyde kapı)
        float fh = 3f;
        k.Fence(V(-45f, 0f, 90f), V(-6f, 0f, 90f), fh, fence);
        k.Fence(V(6f, 0f, 90f), V(45f, 0f, 90f), fh, fence);
        k.Fence(V(-45f, 0f, 160f), V(45f, 0f, 160f), fh, fence);
        L.gates.Add(V(0f, 0f, 88.5f));
        // Kapı ile oyuncu arasında alçak kayalar: dışarı çıkan düşmanın ara siperleri
        foreach (Vector3 p in new[] { V(-9f, 0f, 78f), V(8f, 0f, 73f), V(-3f, 0f, 63f), V(13f, 0f, 57f), V(-14f, 0f, 54f), V(3f, 0f, 45f), V(-9f, 0f, 37f) })
            k.Rock(p, 2.6f, rock);
        k.Fence(V(-45f, 0f, 90f), V(-45f, 0f, 160f), fh, fence);
        k.Fence(V(45f, 0f, 90f), V(45f, 0f, 160f), fh, fence);

        // Sığınaklar ve kışla
        k.BoxOnGround(V(-25f, 0f, 105f), V(10f, 3f, 8f), bunker);
        k.Sandbags(V(-29f, 0f, 100.2f), V(-21f, 0f, 100.2f), 1.2f, olive);
        k.BoxOnGround(V(25f, 0f, 108f), V(9f, 3f, 7f), bunker);
        k.BoxOnGround(V(0f, 0f, 150f), V(14f, 4f, 10f), bunker * 0.9f);
        k.Cylinder(V(4f, 4f, 152f), 0.08f, 8f, metal, false);
        k.House(V(-28f, 0f, 140f), V(16f, 4f, 7f), 0f, metal, new Color(0.3f, 0.32f, 0.3f), true);
        k.House(V(28f, 0f, 142f), V(16f, 4f, 7f), 0f, metal, new Color(0.3f, 0.32f, 0.3f), true);

        // Helipad ve helikopter
        k.Cylinder(V(18f, 0f, 124f), 7f, 0.1f, concrete);
        k.Box(V(16.2f, 0.12f, 124f), V(0.6f, 0.02f, 5f), new Color(0.9f, 0.9f, 0.8f), 0f, false);
        k.Box(V(19.8f, 0.12f, 124f), V(0.6f, 0.02f, 5f), new Color(0.9f, 0.9f, 0.8f), 0f, false);
        k.Box(V(18f, 0.12f, 124f), V(3f, 0.02f, 0.6f), new Color(0.9f, 0.9f, 0.8f), 0f, false);
        k.Helicopter(V(18f, 0.1f, 124f), olive, metal);

        // Radar
        k.Cylinder(V(-12f, 0f, 112f), 1f, 4f, concrete);
        var dish = new GameObject("Radar").transform;
        dish.SetParent(k.dynamicRoot, false);
        dish.position = V(-12f, 4.6f, 112f);
        GameObject plate = k.Box(dish.position + V(0f, 0.8f, 0f), V(5f, 2f, 0.2f), new Color(0.6f, 0.62f, 0.65f), 0f, false, dish, false);
        plate.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        dish.gameObject.AddComponent<Spinner>().degreesPerSecond = 40f;

        k.Truck(V(-27f, 0f, 121f), 20f, olive);
        k.Truck(V(32f, 0f, 125f), -90f, olive);
        foreach (var p in new[] { V(-35f, 0f, 120f), V(10f, 0f, 140f), V(-15f, 0f, 155f), V(36f, 0f, 155f) })
            k.CrateStack(p, olive, k.Range(0f, 90f));
        k.Tank(V(12f, 0f, 156f), 5f);
        k.Tank(V(16f, 0f, 157f), 4f);
        k.MetalShed(V(-33f, 0f, 115f), 90f, 4.5f);
        k.Van(V(-18f, 0f, 84f), 75f);
        for (int i = 0; i < 12; i++) k.TallRock(RandomPoint(k, new Rect(-150f, -70f, 300f, 300f), avoid), k.Range(8f, 18f));
        foreach (var p in new[] { V(-41f, 0f, 106f), V(41f, 0f, 106f), V(8f, 0f, 104f) })
            k.BarrelGroup(p, new Color(0.35f, 0.15f, 0.12f));

        // Projektör ışıkları
        Color cold = new Color(0.85f, 0.9f, 1f);
        foreach (var p in new[] { V(-30f, 0f, 96f), V(30f, 0f, 96f), V(-10f, 0f, 126f), V(10f, 0f, 134f), V(-30f, 0f, 154f), V(30f, 0f, 154f), V(0f, 0f, 104f) })
            k.LampPost(p, cold, 3f, 24f, 8f);

        // Projektörlü gözcü kuleleri
        float[] baseYaws = { 175f, 185f, 180f };
        Vector3[] towers = { V(-42f, 0f, 93f), V(42f, 0f, 93f), V(0f, 0f, 165f) };
        float topY = 8.1f;
        for (int i = 0; i < towers.Length; i++)
        {
            topY = k.Watchtower(towers[i], 8f, wood, metal);
            var pivot = new GameObject("Searchlight").transform;
            pivot.SetParent(k.dynamicRoot, false);
            pivot.position = towers[i] + Vector3.up * (topY + 1.6f) + Vector3.back * 1.2f;
            k.Cylinder(pivot.position + Vector3.down * 0.4f, 0.35f, 0.7f, metal, false, pivot, false);
            k.Box(pivot.position + Vector3.forward * 0.1f, V(0.6f, 0.6f, 0.05f), cold, 0f, false, pivot, false, 0.5f, cold * 4f);
            Light spot = k.AddLight(pivot.position, cold, 9f, 110f, LightType.Spot);
            spot.transform.SetParent(pivot, true);
            spot.transform.localRotation = Quaternion.identity;
            spot.spotAngle = 20f;
            var sl = pivot.gameObject.AddComponent<Searchlight>();
            sl.Setup(spot, baseYaws[i]);
            sl.range = 115f;
        }

        L.style = new SoldierStyle
        {
            uniform = new Color(0.13f, 0.14f, 0.13f),
            vest = new Color(0.08f, 0.09f, 0.08f),
            helmet = new Color(0.1f, 0.11f, 0.1f),
            skin = new Color(0.72f, 0.56f, 0.45f),
            vipCoat = new Color(0.27f, 0.3f, 0.2f),
            vipHat = new Color(0.7f, 0.1f, 0.1f),
            headlamp = true
        };
        L.sightRange = 80f;
        L.focus = V(0f, 4f, 125f);
        L.extraction = V(45f, 0f, -40f);

        Patrol(L, V(-20f, 0f, 150f), V(-10f, 0f, 144f), V(-10f, 0f, 136f)).isVip = true;
        Patrol(L, V(20f, 0f, 136f), V(26f, 0f, 118f), V(9f, 0f, 117f)).isVip = true;
        Guard(L, V(-8f, 0f, 87f), 180f);
        Guard(L, V(8f, 0f, 87f), 180f);
        Guard(L, V(-42f, topY, 93f), 170f);
        Guard(L, V(42f, topY, 93f), 190f).sniper = true;      // doğu kulesinde karşı keskin nişancı
        Patrol(L, V(-38f, 0f, 98f), V(-38f, 0f, 152f), V(38f, 0f, 152f), V(38f, 0f, 98f));
        Patrol(L, V(-20f, 0f, 120f), V(0f, 0f, 128f), V(12f, 0f, 112f));
        Patrol(L, V(-36f, 0f, 132f), V(-18f, 0f, 132f));

        L.coverPoints.AddRange(new[]
        {
            V(-25f, 0f, 99f), V(-30f, 0f, 107f), V(25f, 0f, 103f), V(-8f, 0f, 116f), V(32f, 0f, 120f),
            V(-35f, 0f, 116f), V(10f, 0f, 136f), V(-15f, 0f, 151f), V(0f, 0f, 143f), V(-12f, 0f, 108f)
        });
    }
    #endregion

    // =====================================================================
    #region Kanyon Geçidi (konvoy)
    static void Canyon(WorldKit k, WorldLayout L, bool preview)
    {
        Color dirt = new Color(0.74f, 0.53f, 0.37f), rock = new Color(0.66f, 0.4f, 0.27f), rockDark = new Color(0.52f, 0.31f, 0.22f);
        Color asphalt = new Color(0.3f, 0.27f, 0.25f), shoulder = new Color(0.6f, 0.46f, 0.34f), line = new Color(0.85f, 0.78f, 0.55f);
        Color wood = new Color(0.45f, 0.32f, 0.2f), cloth = new Color(0.55f, 0.5f, 0.38f), metal = new Color(0.45f, 0.42f, 0.36f);
        Color bags = new Color(0.68f, 0.6f, 0.44f);

        Ground(k, dirt);
        Boundaries(k, -350f, 350f, -60f, 470f);
        DistantMountains(k, rock * 0.95f, 20, 60f, 140f, false);

        // ---- Konvoy yolu: batıdan girer, kontrol noktasından geçer, kuzeydoğudan kanyona çıkar ----
        var plan = new ConvoyPlan { checkpoint = V(0f, 0f, 148f), startDelay = 20f, stopTime = 9f, cruiseSpeed = 9f, escapeSpeed = 16f };
        plan.path.AddRange(new[]
        {
            V(-335f, 0f, 252f), V(-235f, 0f, 216f), V(-145f, 0f, 177f), V(-62f, 0f, 153f), V(0f, 0f, 148f),
            V(68f, 0f, 158f), V(138f, 0f, 192f), V(203f, 0f, 248f), V(248f, 0f, 318f), V(272f, 0f, 400f), V(282f, 0f, 462f)
        });
        var road = new ConvoyPath(plan.path, 7f);
        for (int i = 1; i < road.Points.Count; i++)
        {
            Vector3 a = road.Points[i - 1], b = road.Points[i];
            Vector3 d = b - a;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Vector3 mid = (a + b) * 0.5f;
            k.Box(mid + Vector3.up * 0.01f, V(10f, 0.02f, d.magnitude + 0.6f), shoulder, yaw, false);
            k.Box(mid + Vector3.up * 0.03f, V(7f, 0.02f, d.magnitude + 0.6f), asphalt, yaw, false);
            if (i % 2 == 0) k.Box(mid + Vector3.up * 0.045f, V(0.18f, 0.01f, d.magnitude * 0.5f), line, yaw, false);
        }

        // ---- Kanyon duvarları: yolun kuzeyinde (oyuncudan bakınca yolun arkasında) yüksek kaya kütleleri ----
        for (int i = 0; i * 34f < road.Length; i++)
        {
            float s = i * 34f + k.Range(-6f, 6f);
            Vector3 p = road.PointAt(s);
            Vector3 dir = road.DirectionAt(s);
            Vector3 left = new Vector3(-dir.z, 0f, dir.x);
            float off = k.Range(48f, 85f);
            Vector3 c = p + left * off;
            float h = k.Range(22f, 55f), w = k.Range(26f, 44f);
            k.BoxOnGround(c, V(w, h, k.Range(24f, 40f)), k.Vary(i % 3 == 0 ? rockDark : rock, 0.05f), k.Range(-25f, 25f) + Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            k.BoxOnGround(c + left * k.Range(-4f, 4f) + Vector3.up * (h - 0.5f), V(w * 0.6f, k.Range(6f, 14f), w * 0.5f), k.Vary(rock, 0.05f), k.Range(0f, 90f), false);
            if (k.Chance(0.6f)) k.TallRock(c - left * (w * 0.5f + k.Range(2f, 6f)), k.Range(8f, 16f));
        }

        // ---- Oyuncu tarafı: alçak kayalar, kaktüsler (görüşü kesmeyen) ----
        var avoid = new List<Rect> { new Rect(-30f, -40f, 60f, 70f), new Rect(-40f, 125f, 80f, 50f) };
        for (int i = 0; i < 70; i++)
        {
            Vector3 p = RandomPoint(k, new Rect(-330f, -50f, 660f, 260f), avoid);
            if (road.DistanceToPath(p) < 14f) continue;
            if (k.Chance(0.55f)) k.Rock(p, k.Range(0.7f, 2.6f), k.Vary(rock, 0.05f));
            else k.Cactus(p);
        }
        for (int i = 0; i < 14; i++)
        {
            Vector3 p = RandomPoint(k, new Rect(-340f, -60f, 680f, 120f), avoid);
            if (Mathf.Abs(p.x) < 60f) continue;   // oyuncunun önünü kapatma
            k.TallRock(p, k.Range(6f, 14f));
        }
        // yol kenarında siper alınabilecek kaya grupları
        var cover = new List<Vector3>();
        for (float s = 60f; s < road.Length - 40f; s += 55f)
        {
            Vector3 p = road.PointAt(s);
            Vector3 dir = road.DirectionAt(s);
            Vector3 left = new Vector3(-dir.z, 0f, dir.x);
            Vector3 rp = p + left * k.Range(10f, 14f);
            k.Rock(rp, k.Range(1.4f, 2.2f), k.Vary(rockDark, 0.05f));
            cover.Add(rp - left * 1.8f);
        }

        // ---- Oyuncunun kayalığı ----
        SniperRock(k, L, 12f, V(24f, 12f, 16f), rock, bags, -2f);

        // ---- Kontrol noktası ----
        foreach (float z in new[] { 141.5f, 154.5f })
        {
            k.BoxOnGround(V(-3f, 0f, z), V(0.35f, 1.2f, 0.35f), new Color(0.75f, 0.2f, 0.15f));
            k.BoxOnGround(V(-3f, 1.2f, z), V(0.12f, 3.6f, 0.12f), new Color(0.9f, 0.88f, 0.85f), 0f, false);   // kaldırılmış bariyer kolu
        }
        k.House(V(7f, 0f, 159f), V(4f, 3f, 4f), 0f, new Color(0.78f, 0.7f, 0.56f), new Color(0.5f, 0.42f, 0.32f), false);
        k.Sandbags(V(11f, 0f, 156f), V(17f, 0f, 156f), 1.1f, bags);
        k.Sandbags(V(-14f, 0f, 140f), V(-9f, 0f, 139f), 1.1f, bags);
        float towerTop = k.Watchtower(V(-20f, 0f, 162f), 7f, wood, cloth);
        k.Tent(V(22f, 0f, 166f), 15f, cloth);
        k.CrateStack(V(14f, 0f, 163f), wood, 20f);
        k.BarrelGroup(V(-10f, 0f, 160f), new Color(0.45f, 0.35f, 0.2f));
        k.LampPost(V(4f, 0f, 156f), new Color(1f, 0.85f, 0.6f), 1.2f, 14f);

        if (preview)
        {
            // Menü önizlemesi: kontrol noktasında bekleyen araçlar
            k.Truck(V(-14f, 0f, 150f), 80f, metal);
            k.Van(V(-30f, 0f, 155f), 75f);
        }
        else L.convoy = plan;

        L.style = DesertStyle();
        L.style.uniform = new Color(0.55f, 0.47f, 0.36f);
        L.sightRange = 140f;
        L.weather = WeatherFX.Kind.Dust;
        L.focus = V(0f, 4f, 150f);

        Guard(L, V(-20f, towerTop, 162f), 200f);
        Guard(L, V(4f, 0f, 153f), 190f);
        Guard(L, V(-7f, 0f, 143f), 150f);
        Patrol(L, V(14f, 0f, 168f), V(34f, 0f, 172f));
        Patrol(L, V(-34f, 0f, 168f), V(-12f, 0f, 170f));

        L.coverPoints.AddRange(new[]
        {
            V(8f, 0f, 162f), V(-8f, 0f, 162f), V(14f, 0f, 159f), V(-12f, 0f, 142f), V(20f, 0f, 170f),
            V(-26f, 0f, 166f), V(30f, 0f, 160f), V(0f, 0f, 166f)
        });
        L.coverPoints.AddRange(cover);
    }
    #endregion

    // =====================================================================
    #region Hayatta kalma: Son Mevzi
    static void SurvivalArena(WorldKit k, WorldLayout L, bool preview)
    {
        Color grass = new Color(0.55f, 0.52f, 0.36f), rock = new Color(0.52f, 0.46f, 0.38f), rockDark = new Color(0.4f, 0.36f, 0.3f);
        Color bags = new Color(0.62f, 0.56f, 0.42f), wall = new Color(0.6f, 0.55f, 0.46f), wood = new Color(0.42f, 0.3f, 0.2f);
        Color metal = new Color(0.32f, 0.33f, 0.3f);

        Ground(k, grass);
        Boundaries(k, -360f, 360f, -360f, 360f);
        DistantMountains(k, new Color(0.45f, 0.42f, 0.36f), 22, 50f, 120f, true);

        // ---- Tepe mevzi (ortada): her yöne kum torbası ----
        float h = 10f;
        k.Box(new Vector3(0f, h * 0.5f, 0f), V(30f, h, 30f), rock);
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            k.Rock(V(Mathf.Sin(a) * 17f, 0f, Mathf.Cos(a) * 17f), k.Range(3f, 6f), rock * 0.92f);
        }
        k.Stairs(V(-7.5f, 0f, -15f - Mathf.Ceil(h / 0.4f) * 0.5f), 0f, h, 3f, rock * 0.85f);
        k.FiringPort(V(-9f, h, 14.3f), V(9f, h, 14.3f), 1.15f, Vector3.forward, bags);
        k.FiringPort(V(-3f, h, -14.3f), V(9f, h, -14.3f), 1.15f, Vector3.back, bags);   // sol arka köşe açık: merdiven
        k.FiringPort(V(14.3f, h, -9f), V(14.3f, h, 9f), 1.15f, Vector3.right, bags);
        k.FiringPort(V(-14.3f, h, -9f), V(-14.3f, h, 9f), 1.15f, Vector3.left, bags);
        k.CrateStack(V(4f, h, 2f), wood, 10f);
        k.Crate(V(-4f, h, -4f), 1f, new Color(0.35f, 0.38f, 0.25f), 30f);
        k.Tent(V(-3f, h, 5f), 0f, new Color(0.45f, 0.48f, 0.35f));
        // bayrak direği
        k.BoxOnGround(V(0f, h, -6f), V(0.12f, 6f, 0.12f), metal, 0f, false);
        k.Box(V(0.6f, h + 5.4f, -6f), V(1.2f, 0.7f, 0.04f), new Color(0.75f, 0.15f, 0.12f), 0f, false);
        L.playerSpawn = V(0f, h, 13.2f);
        L.playerYaw = 0f;

        var plan = new SurvivalPlan { center = Vector3.zero, breachRadius = 24f };

        // Kamyon güzergâhları (açık bırakılır: araç siperlerin içinden geçmesin)
        float[] raidAngles = { 30f, 150f, 260f };
        bool OnRaidRoute(Vector3 p)
        {
            foreach (float deg in raidAngles)
            {
                Vector3 dir = V(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));
                float along = Vector3.Dot(p, dir);
                if (along > 80f && Vector3.Cross(dir, p).magnitude < 11f) return true;
            }
            return false;
        }

        // ---- Yaklaşım alanı: halkalar hâlinde siper (kayalar, yıkık duvarlar, enkazlar, kum torbaları) ----
        foreach (float ring in new[] { 55f, 85f, 118f, 155f, 195f, 240f })
        {
            int count = Mathf.RoundToInt(ring / 9f);
            for (int i = 0; i < count; i++)
            {
                float a = (i + k.Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                float r = ring + k.Range(-10f, 10f);
                Vector3 p = V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                if (OnRaidRoute(p)) continue;
                float yaw = a * Mathf.Rad2Deg + 90f + k.Range(-25f, 25f);   // çoğunlukla tepeye dik
                float roll = k.Range(0f, 1f);
                if (roll < 0.35f) k.Rock(p, k.Range(1.5f, 3.2f), k.Vary(rock, 0.06f));
                else if (roll < 0.55f) Wall(k, p - WorldKit.Rot(yaw, V(0f, 0f, 3f)), p + WorldKit.Rot(yaw, V(0f, 0f, 3f)), k.Range(1.3f, 2.4f), 0.6f, k.Vary(wall, 0.05f));
                else if (roll < 0.7f) k.Sandbags(p - WorldKit.Rot(yaw, V(0f, 0f, 2.5f)), p + WorldKit.Rot(yaw, V(0f, 0f, 2.5f)), 1.1f, bags);
                else if (roll < 0.8f) k.Truck(p, yaw, metal);
                else if (roll < 0.88f) k.Van(p, yaw);
                else if (roll < 0.94f) k.CrateStack(p, wood, yaw);
                else k.BarrelGroup(p, new Color(0.38f, 0.32f, 0.22f));
                if (ring >= 118f && k.Chance(0.25f)) k.Bush(p + V(k.Range(-6f, 6f), 0f, k.Range(-6f, 6f)));
            }
        }
        // birkaç yıkık ev (ara mesafede güçlü siper)
        for (int i = 0; i < 6; i++)
        {
            float a = (i + 0.5f) / 6f * Mathf.PI * 2f;
            float r = k.Range(130f, 175f);
            if (OnRaidRoute(V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r))) continue;
            k.House(V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), V(k.Range(7f, 10f), k.Range(3f, 4f), k.Range(6f, 8f)), k.Range(0f, 90f),
                    k.Vary(wall, 0.05f), new Color(0.4f, 0.32f, 0.26f), false);
        }

        // ---- Doğma noktaları (8 yön), keskin nişancı kayalıkları, kamyon güzergâhları ----
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            plan.spawns.Add(V(Mathf.Sin(a) * 290f, 0f, Mathf.Cos(a) * 290f));
        }
        for (int i = 0; i < 5; i++)
        {
            float a = (i + 0.3f) / 5f * Mathf.PI * 2f;
            Vector3 p = V(Mathf.Sin(a) * 225f, 0f, Mathf.Cos(a) * 225f);
            float th = k.Range(9f, 13f);
            k.Box(p + Vector3.up * th * 0.5f, V(9f, th, 9f), k.Vary(rockDark, 0.05f), k.Range(0f, 90f));
            k.Rock(p + V(6f, 0f, 2f), 4f, rockDark);
            plan.perches.Add(p + Vector3.up * th);
        }
        foreach (float deg in raidAngles)
        {
            float a = deg * Mathf.Deg2Rad;
            Vector3 dir = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            plan.raidRoutes.Add((dir * 330f, dir * 92f));
            // kamyon yolu: toprak iz (sipersiz, açık alan)
            for (float d = 100f; d < 330f; d += 14f)
                k.Box(dir * d + Vector3.up * 0.02f, V(5f, 0.02f, 14.5f), new Color(0.48f, 0.4f, 0.3f), deg, false);
        }

        if (!preview) L.survival = plan;
        L.style = DesertStyle();
        L.style.uniform = new Color(0.42f, 0.45f, 0.36f);
        L.style.vest = new Color(0.3f, 0.32f, 0.26f);
        L.style.helmet = new Color(0.36f, 0.38f, 0.3f);
        L.sightRange = 170f;
        L.focus = V(0f, 6f, 60f);

        if (preview)
        {
            Patrol(L, V(-20f, 0f, 70f), V(20f, 0f, 75f));
            Guard(L, V(0f, h, 8f), 0f);
        }
    }
    #endregion

    // =====================================================================
    #region Atış poligonu
    static void ShootingRange(WorldKit k, WorldLayout L, bool preview)
    {
        Color dirt = new Color(0.55f, 0.45f, 0.33f), concrete = new Color(0.62f, 0.61f, 0.58f);
        Color wood = new Color(0.45f, 0.33f, 0.22f), bags = new Color(0.6f, 0.55f, 0.42f);

        // Arazi, orman ve tepeler hazır yerleşimden gelir
        HighlandsStream art = HighlandsStream.Build(k.root, preview, V(0f, 4f, 200f));
        Boundaries(k, -120f, 420f, -40f, 1160f);
        // Eski uzak tepelerin tükettiği rastgele sayılar: sağdaki siperlerin yerleri değişmesin
        for (int i = 0; i < 26 * 6 + 18 * 5; i++) k.Range(0f, 1f);

        // ---- Atış hattı: yükseltilmiş beton platform, gölgelik, masalar ----
        float ph = 2.2f;
        k.Box(V(0f, ph * 0.5f, 0f), V(28f, ph, 9f), concrete);
        k.Stairs(V(-9f, 0f, -4.5f - Mathf.Ceil(ph / 0.4f) * 0.5f), 0f, ph, 3f, concrete * 0.9f);
        art.Place("Platform", Vector3.zero);
        art.Place("Canopy", Vector3.up * ph);
        for (int i = -2; i <= 2; i++)
        {
            k.BoxOnGround(V(i * 5f, ph, 3.2f), V(1.6f, 0.9f, 0.9f), wood);           // atış masası (çarpışma)
            art.Place("Desk", V(i * 5f, ph, 3.2f));
        }
        foreach (float x in new[] { -7.2f, -2.5f, 2.5f, 7.2f })   // yatma minderleri masaların ARASINDA: önleri açık
            art.Place("Mat", V(x, ph, 3.1f));
        k.Sandbags(V(-13f, ph, 4.3f), V(-8f, ph, 4.3f), 0.9f, bags);
        k.Sandbags(V(8f, ph, 4.3f), V(13f, ph, 4.3f), 0.9f, bags);
        // Kutuların çarpışması kalır, görünen kısmı yeni modeller çizer (basamaklar hariç)
        foreach (Renderer r in k.staticRoot.GetComponentsInChildren<Renderer>())
            if (!r.name.StartsWith("Step")) r.enabled = false;
        foreach (float x in new[] { -10.5f, 10.5f }) art.Place("Bags", V(x, ph, 4.3f));
        L.playerSpawn = V(2.5f, ph, 2.6f);
        L.playerYaw = 0f;
        Vector3 shooter = V(0f, ph + 1.5f, 3f);

        // ---- Çelik hedefler: 100-1000 m yelpaze ----
        float[] distances = { 100f, 200f, 300f, 400f, 500f, 600f, 700f, 800f, 1000f };
        for (int i = 0; i < distances.Length; i++)
        {
            float d = distances[i];
            float angle = Mathf.Lerp(-14f, 14f, i / (float)(distances.Length - 1)) * Mathf.Deg2Rad;
            Vector3 p = V(Mathf.Sin(angle) * d, 0f, Mathf.Cos(angle) * d);
            float scale = Mathf.Lerp(1f, 2.3f, (d - 100f) / 900f);
            SteelTarget.Build(k.propRoot, p, p - shooter, scale, d);
        }

        // ---- Hareketli hedefler (ray) ----
        foreach (float d in new[] { 300f, 550f })
        {
            Vector3 c = V(-90f, 0f, d);
            Vector3 a = c + V(-22f, 0f, 0f), b = c + V(22f, 0f, 0f);
            art.Place("Traverse", c);   // ray
            k.BoxOnGround(c + V(0f, 0f, 4f), V(54f, 2.6f, 1.6f), dirt);                                                     // arka set
            float scale = d > 400f ? 1.8f : 1.3f;
            SteelTarget t = SteelTarget.Build(k.propRoot, a, c - shooter, scale, d, false);
            t.gameObject.AddComponent<MovingTarget>().Setup(a, b);
        }

        // ---- Serbest operasyon alanı (sağ): siperler, yıkık evler ----
        Vector3 enemyDir = V(Mathf.Sin(34f * Mathf.Deg2Rad), 0f, Mathf.Cos(34f * Mathf.Deg2Rad));
        Vector3 enemyRight = Vector3.Cross(Vector3.up, enemyDir);
        for (float d = 120f; d <= 780f; d += 45f)
        {
            for (int j = 0; j < 3; j++)
            {
                Vector3 p = enemyDir * (d + k.Range(-15f, 15f)) + enemyRight * k.Range(-45f, 45f);
                float roll = k.Range(0f, 1f);
                if (roll < 0.35f) k.Rock(p, k.Range(1.4f, 2.8f), k.Vary(new Color(0.5f, 0.48f, 0.42f), 0.05f));
                else if (roll < 0.6f)
                {
                    int first = k.staticRoot.childCount;
                    k.Sandbags(p - enemyRight * 2.5f, p + enemyRight * 2.5f, 1.1f, bags);
                    for (int n = first; n < k.staticRoot.childCount; n++)
                        if (k.staticRoot.GetChild(n).TryGetComponent(out Renderer r)) r.enabled = false;
                    art.Place("Bags", p, 34f, V(1f, 1.22f, 1f));
                }
                else if (roll < 0.75f) k.CrateStack(p, wood, k.Range(0f, 90f));
                else if (roll < 0.88f) k.Truck(p, k.Range(0f, 360f), new Color(0.32f, 0.34f, 0.3f));
                else
                {
                    float width = k.Range(6f, 9f), depth = k.Range(6f, 8f), yaw = k.Range(0f, 90f);
                    k.Range(0f, 1f);   // eski duvar rengi
                    art.Place("Cottage", p, yaw, V(width / 8f, 1f, depth / 7f), true);   // içine girilebilir
                }
            }
        }

        if (!preview) L.range = new RangePlan { firingLine = V(0f, ph, 2f), enemyDirection = enemyDir };
        L.style = DesertStyle();
        L.style.uniform = new Color(0.36f, 0.42f, 0.3f);
        L.style.vest = new Color(0.26f, 0.3f, 0.22f);
        L.style.helmet = new Color(0.3f, 0.35f, 0.25f);
        L.sightRange = 200f;
        L.focus = V(0f, 4f, 200f);
    }
    #endregion

    // =====================================================================
    #region Atmosfer
    struct Atmosphere
    {
        public Color sunColor; public float sunIntensity; public Vector3 sunEuler;
        public Color fog; public float fogDensity;
        public Color sky, equator, groundAmbient;
        public Color skyTint, skyGround; public float thickness, exposure;
    }

    static Atmosphere GetAtmosphere(WorldTheme theme)
    {
        switch (theme)
        {
            case WorldTheme.Frontier:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.86f, 0.68f), sunIntensity = 1.15f, sunEuler = V(31f, 128f, 0f),
                    fog = new Color(0.69f, 0.70f, 0.68f), fogDensity = 0.0014f,
                    sky = new Color(0.60f, 0.64f, 0.68f), equator = new Color(0.50f, 0.50f, 0.46f), groundAmbient = new Color(0.27f, 0.25f, 0.20f),
                    skyTint = new Color(0.52f, 0.52f, 0.50f), skyGround = new Color(0.52f, 0.50f, 0.45f), thickness = 1.15f, exposure = 1.0f
                };
            case WorldTheme.SilentValley:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.79f, 0.54f), sunIntensity = 1.54f, sunEuler = V(22f, -57f, 0f),
                    fog = new Color(0.73f, 0.76f, 0.81f), fogDensity = 0.00057f,
                    sky = new Color(0.67f, 0.73f, 0.84f), equator = new Color(0.64f, 0.57f, 0.46f), groundAmbient = new Color(0.32f, 0.29f, 0.24f),
                    skyTint = new Color(0.50f, 0.47f, 0.50f), skyGround = new Color(0.54f, 0.47f, 0.39f), thickness = 0.95f, exposure = 1.12f
                };
            case WorldTheme.Desert:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.9f, 0.75f), sunIntensity = 1.45f, sunEuler = V(42f, -40f, 0f),
                    fog = new Color(0.86f, 0.76f, 0.6f), fogDensity = 0.0026f,
                    sky = new Color(0.8f, 0.75f, 0.66f), equator = new Color(0.7f, 0.6f, 0.48f), groundAmbient = new Color(0.5f, 0.4f, 0.3f),
                    skyTint = new Color(0.62f, 0.52f, 0.42f), skyGround = new Color(0.7f, 0.6f, 0.45f), thickness = 1.6f, exposure = 1.3f
                };
            case WorldTheme.Snow:
                return new Atmosphere
                {
                    sunColor = new Color(0.85f, 0.9f, 1f), sunIntensity = 0.75f, sunEuler = V(22f, 150f, 0f),
                    fog = new Color(0.8f, 0.84f, 0.9f), fogDensity = 0.0055f,
                    sky = new Color(0.72f, 0.78f, 0.86f), equator = new Color(0.68f, 0.72f, 0.78f), groundAmbient = new Color(0.6f, 0.62f, 0.66f),
                    skyTint = new Color(0.55f, 0.6f, 0.7f), skyGround = new Color(0.8f, 0.82f, 0.86f), thickness = 0.9f, exposure = 0.9f
                };
            case WorldTheme.Harbor:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.55f, 0.3f), sunIntensity = 1.1f, sunEuler = V(7f, 160f, 0f),
                    fog = new Color(0.6f, 0.45f, 0.45f), fogDensity = 0.0035f,
                    sky = new Color(0.65f, 0.48f, 0.5f), equator = new Color(0.55f, 0.38f, 0.32f), groundAmbient = new Color(0.2f, 0.18f, 0.2f),
                    skyTint = new Color(0.72f, 0.45f, 0.35f), skyGround = new Color(0.3f, 0.22f, 0.25f), thickness = 2.4f, exposure = 1.15f
                };
            case WorldTheme.Range:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.93f, 0.81f), sunIntensity = 1.36f, sunEuler = V(38f, -38f, 0f),
                    fog = new Color(0.74f, 0.8f, 0.86f), fogDensity = 0.0007f,
                    sky = new Color(0.62f, 0.72f, 0.86f), equator = new Color(0.55f, 0.6f, 0.58f), groundAmbient = new Color(0.32f, 0.34f, 0.28f),
                    skyTint = new Color(0.5f, 0.52f, 0.55f), skyGround = new Color(0.4f, 0.38f, 0.34f), thickness = 0.9f, exposure = 1.3f
                };
            case WorldTheme.Survival:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.62f, 0.38f), sunIntensity = 1.15f, sunEuler = V(12f, 200f, 0f),
                    fog = new Color(0.62f, 0.5f, 0.42f), fogDensity = 0.0022f,
                    sky = new Color(0.62f, 0.5f, 0.46f), equator = new Color(0.5f, 0.4f, 0.32f), groundAmbient = new Color(0.28f, 0.24f, 0.2f),
                    skyTint = new Color(0.7f, 0.45f, 0.35f), skyGround = new Color(0.35f, 0.28f, 0.24f), thickness = 2.1f, exposure = 1.1f
                };
            case WorldTheme.Canyon:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.82f, 0.62f), sunIntensity = 1.35f, sunEuler = V(26f, -65f, 0f),
                    fog = new Color(0.84f, 0.68f, 0.52f), fogDensity = 0.0018f,
                    sky = new Color(0.78f, 0.68f, 0.6f), equator = new Color(0.7f, 0.55f, 0.42f), groundAmbient = new Color(0.45f, 0.33f, 0.24f),
                    skyTint = new Color(0.6f, 0.48f, 0.4f), skyGround = new Color(0.65f, 0.5f, 0.38f), thickness = 1.8f, exposure = 1.25f
                };
            case WorldTheme.NightBase:
                return new Atmosphere
                {
                    sunColor = new Color(0.55f, 0.65f, 0.95f), sunIntensity = 0.28f, sunEuler = V(35f, 20f, 0f),
                    fog = new Color(0.04f, 0.05f, 0.08f), fogDensity = 0.0035f,
                    sky = new Color(0.1f, 0.12f, 0.2f), equator = new Color(0.07f, 0.08f, 0.12f), groundAmbient = new Color(0.03f, 0.03f, 0.04f),
                    skyTint = new Color(0.1f, 0.12f, 0.22f), skyGround = new Color(0.03f, 0.03f, 0.05f), thickness = 0.6f, exposure = 0.12f
                };
            default:
                return new Atmosphere
                {
                    sunColor = new Color(1f, 0.96f, 0.9f), sunIntensity = 1.2f, sunEuler = V(50f, -30f, 0f),
                    fog = new Color(0.72f, 0.8f, 0.88f), fogDensity = 0.0018f,
                    sky = new Color(0.6f, 0.7f, 0.85f), equator = new Color(0.5f, 0.55f, 0.55f), groundAmbient = new Color(0.3f, 0.32f, 0.28f),
                    skyTint = new Color(0.5f, 0.5f, 0.5f), skyGround = new Color(0.37f, 0.35f, 0.32f), thickness = 1f, exposure = 1.3f
                };
        }
    }

    /// <summary>Işık, sis, ortam ışığı ve gökyüzünü temaya göre ayarlar.</summary>
    public static void ApplyAtmosphere(WorldTheme theme)
    {
        Atmosphere a = GetAtmosphere(theme);

        // Sadece aktif sahnedeki güneşi kullan (sahne geçişinde eski sahnenin ışığı bulunmasın)
        var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Light sun = RenderSettings.sun && RenderSettings.sun.gameObject.scene == activeScene ? RenderSettings.sun : null;
        if (!sun)
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.gameObject.scene == activeScene) { sun = l; break; }
        if (!sun)
        {
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.color = a.sunColor;
        sun.intensity = a.sunIntensity;
        sun.transform.rotation = Quaternion.Euler(a.sunEuler);
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = a.fog;
        RenderSettings.fogDensity = a.fogDensity;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = a.sky;
        RenderSettings.ambientEquatorColor = a.equator;
        RenderSettings.ambientGroundColor = a.groundAmbient;

        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader)
        {
            var sky = new Material(skyShader) { name = "Sky_" + theme };
            // Güneş diski: anahtar açıkça verilmezse derlenmiş oyunda (exe) güneş görünmüyor
            sky.SetFloat("_SunDisk", 2f);
            sky.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            sky.SetColor("_SkyTint", a.skyTint);
            sky.SetColor("_GroundColor", a.skyGround);
            sky.SetFloat("_AtmosphereThickness", a.thickness);
            sky.SetFloat("_Exposure", a.exposure);
            sky.SetFloat("_SunSize", 0.04f);
            RenderSettings.skybox = sky;
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (cam.clearFlags == CameraClearFlags.SolidColor && cam.targetTexture == null) cam.clearFlags = CameraClearFlags.Skybox;
        }
        DynamicGI.UpdateEnvironment();
    }
    #endregion
}
