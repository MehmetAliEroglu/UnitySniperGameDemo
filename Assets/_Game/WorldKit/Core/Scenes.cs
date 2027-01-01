using System;
using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    /// Ready-made situations as plain data. The editor turns them into prefabs, Tools/WorldKit checks and draws them.
    /// Positions in metres: x right, z forward; yaw in degrees, clockwise. Models look along +z.
    public sealed class Scene
    {
        public struct Prop { public string key; public float x, z, yaw, lift, size; public bool tilt; }
        public struct Man { public string role, job; public float x, z, yaw, lift; public bool heavy, prone; public float[] route; }   // route: x, z pairs in scene space
        public struct Fire { public float x, z, lift, size, dark; public bool flame; }
        public struct Car { public int model; public float x, z, yaw; }               // drivable: Ranger, Titan, Nomad, Vortex, Falcon
        public struct Wood { public string kind; public float x, z, a, b, dense, yaw; public int seed; }
        public sealed class Way { public LineKind kind; public List<Vector2> p = new List<Vector2>(); public bool own; public bool closed; }
        public string title, note;
        public readonly List<Prop> props = new List<Prop>();
        public readonly List<Man> men = new List<Man>();
        public readonly List<Fire> fires = new List<Fire>();
        public readonly List<Car> cars = new List<Car>();
        public readonly List<Vector3> pumps = new List<Vector3>();        // x, z, yaw of a fuel and repair point
        public readonly List<Wood> woods = new List<Wood>();
        public readonly List<Way> ways = new List<Way>();
        public readonly List<Landform> forms = new List<Landform>();
        public Vector3 start, exit;                      // x, z, yaw / x, z, radius
        public bool playable;

        public Scene(string name, string text = "") { title = name; note = text; }
        public Scene Put(string key, float x, float z, float yaw = 0, float lift = 0, bool tilt = false, float size = 1) { props.Add(new Prop { key = key, x = x, z = z, yaw = yaw, lift = lift, tilt = tilt, size = size }); return this; }
        public Scene Post(string role, float x, float z, float yaw, string job = null, float lift = 0, bool heavy = false, bool prone = false, params float[] route)
        { men.Add(new Man { role = role, job = job, x = x, z = z, yaw = yaw, lift = lift, heavy = heavy, prone = prone, route = route }); return this; }
        public Scene Park(int model, float x, float z, float yaw) { cars.Add(new Car { model = model, x = x, z = z, yaw = yaw }); return this; }
        public Scene Work(string job, float x, float z, float yaw) => Post("Gorevli", x, z, yaw, job);
        public Scene Draw(LineKind kind, params float[] xz) => Draw(kind, false, xz);
        /// own: belongs to the scene only while it stands alone; a world that has its own road leaves it out.
        public Scene Draw(LineKind kind, bool own, params float[] xz)
        {
            var w = new Way { kind = kind, own = own }; for (int i = 0; i+1 < xz.Length; i += 2) w.p.Add(new Vector2(xz[i], xz[i+1])); ways.Add(w); return this;
        }
        public Scene Shape(Form kind, float x, float z, float a, float b, float h, float rough = .5f, int seed = 1, float yaw = 0)
        { forms.Add(new Landform { kind = kind, x = x, z = z, a = a, b = b, h = h, rough = rough, seed = seed, yaw = yaw }); return this; }
        public Scene Grow(string kind, float x, float z, float a, float b, float dense = 1, int seed = 1) { woods.Add(new Wood { kind = kind, x = x, z = z, a = a, b = b, dense = dense, seed = seed }); return this; }
        public Scene Burn(float x, float z, float lift, float size, float dark, bool flame = true) { fires.Add(new Fire { x = x, z = z, lift = lift, size = size, dark = dark, flame = flame }); return this; }

        public static Vector2 Turn(float x, float z, float yaw) { float t = yaw*MathF.PI/180, c = MathF.Cos(t), s = MathF.Sin(t); return new Vector2(x*c+z*s, -x*s+z*c); }
        /// Everything of another scene, moved and turned.
        public Scene Add(Scene o, float x, float z, float yaw, bool roads = true)
        {
            Vector2 At(float a, float b) => Turn(a, b, yaw)+new Vector2(x, z);
            foreach (var q in o.props) { var p = q; var v = At(p.x, p.z); p.x = v.X; p.z = v.Y; p.yaw += yaw; props.Add(p); }
            foreach (var q in o.men)
            {
                var m = q; var v = At(m.x, m.z); m.x = v.X; m.z = v.Y; m.yaw += yaw; m.route = (float[])m.route.Clone();
                for (int i = 0; i+1 < m.route.Length; i += 2) { v = At(m.route[i], m.route[i+1]); m.route[i] = v.X; m.route[i+1] = v.Y; }
                men.Add(m);
            }
            foreach (var q in o.fires) { var f = q; var v = At(f.x, f.z); f.x = v.X; f.z = v.Y; fires.Add(f); }
            foreach (var q in o.cars) { var c = q; var v = At(c.x, c.z); c.x = v.X; c.z = v.Y; c.yaw += yaw; cars.Add(c); }
            foreach (var q in o.pumps) { var v = At(q.X, q.Y); pumps.Add(new Vector3(v.X, v.Y, q.Z+yaw)); }
            foreach (var q in o.woods) { var w = q; var v = At(w.x, w.z); w.x = v.X; w.z = v.Y; w.yaw += yaw; woods.Add(w); }
            foreach (var q in o.forms) { var f = q; var v = At(f.x, f.z); f.x = v.X; f.z = v.Y; f.yaw += yaw; forms.Add(f); }
            foreach (var q in o.ways) { if (q.own && !roads) continue; var w = new Way { kind = q.kind, own = q.own, closed = q.closed }; foreach (var p in q.p) w.p.Add(At(p.X, p.Y)); ways.Add(w); }
            return this;
        }

        public static IEnumerable<Scene> All() { yield return Crash(); yield return Checkpoint(); yield return Front(); yield return Battery(); yield return Ambush(); yield return Village(); yield return Ruins(); }

        /// A lorry that left the road; its crew repairs it while others keep watch.
        public static Scene Crash()
        {
            const float tx = 6.3f, tz = 1, ty = 14;
            var s = new Scene("Kaza ve araç tamiri", "Yoldan çıkmış kamyon, tekerini ve motorunu onaran askerler, gözcü, nöbetçiler, arkada bekleyen ikinci kamyon.");
            Vector2 L(float a, float b) => Turn(a, b, ty)+new Vector2(tx, tz);
            void Near(string key, float a, float b, float yaw) { var p = L(a, b); s.Put(key, p.X, p.Y, yaw+ty); }
            void Job(string job, float a, float b, float yaw) { var p = L(a, b); s.Work(job, p.X, p.Y, yaw+ty); }
            s.Draw(LineKind.Asphalt, true, 0, -70, 0, -30, 0, 0, 0, 30, 0, 70);
            s.Put("TruckBroken", tx, tz, ty);
            Job("TekerTamiri", 1.66f, 2.27f, 270); Job("MotorTamiri", -.10f, 3.98f, 180); Job("AracAltiTamiri", -1.25f, .32f, 270); Job("Gozetim", 3.3f, 3.5f, 245);
            Near("WheelFlat", 2.7f, 1.1f, 20); Near("WheelLean", 1.42f, -1.6f, 180); Near("Toolbox", 1.75f, 3.45f, 250); Near("Oil", .1f, 2.7f, 30); Near("Jerrycan", -1.55f, 2.9f, 15); Near("Jerrycan", -1.75f, 2.5f, 60);
            s.Put("Skid", .8f, -11.5f, 15).Put("Debris", 3.2f, -3.2f, 10).Put("Triangle", 3.0f, -24, 180).Put("Cone", .3f, -15, 0).Put("Cone", -.2f, -8, 0).Put("Cone", -.3f, -1, 0).Put("Cone", .2f, 6, 0);
            s.Put("Wreck", 9.6f, 12.5f, 62).Burn(9.3f, 13, .7f, 1.1f, .8f, false).Put("Debris", 7.4f, 9.6f, 140);
            s.Put("Truck", 2.1f, -38, 0).Put("Ammo", 6.6f, -36, 90).Put("SignWarn", 4.9f, -52, 180);
            s.Work("Isaret", .4f, -46, 180).Work("Durbun", -6.6f, 5, 300);
            s.Post("Nobetci", 11.2f, -4.5f, 105).Post("Nobetci", 4.8f, -41.5f, 120);
            s.Post("Devriye", -5.6f, -16, 0, route: new[]{-5.6f, 18, -5.2f, -34f});
            s.Post("Komutan", 7.2f, -7.5f, 350, route: new[]{5.6f, -14f, 10.5f, -9f});
            return s;
        }
        public static Scene Checkpoint()
        {
            var s = new Scene("Kontrol noktası", "Çift bariyerli yol kesimi: kulübe, kum torbası mevzisi, çadır, nişancı kulesi.");
            s.Draw(LineKind.Asphalt, true, 0, -60, 0, -20, 0, 20, 0, 60);
            s.Put("Boom", -4.1f, 0, 0).Put("Boom", 4.1f, 2.6f, 180).Put("Booth", -6.6f, -1.4f, 90).Put("SignStop", 4.7f, -6.5f, 180).Put("SignStop", -4.7f, 9, 0);
            s.Put("Jersey", -2.3f, -11, 0).Put("Jersey", -.25f, -11, 0).Put("Jersey", .3f, -19, 0).Put("Jersey", 2.35f, -19, 0).Put("Jersey", 2.3f, 13, 0).Put("Jersey", .25f, 13, 0);
            s.Put("Nest", 8.6f, -5.5f, 180).Put("MachineGun", 8.6f, -6.0f, 180).Post("Nobetci", 8.6f, -4.5f, 180, heavy: true);
            s.Put("Hesco", -6.6f, -6.0f, 0).Put("Hesco", -8.75f, -6.0f, 0).Put("Hesco", 12.6f, -5.5f, 0).Put("Hesco", 14.75f, -5.5f, 0);
            s.Put("Hedgehog", -6.2f, -12, 20).Put("Hedgehog", -8.4f, -13, 55).Put("Hedgehog", 6.4f, -13, 10).Put("Hedgehog", 8.6f, -14, 70).Draw(LineKind.Wire, 11, -16, 30, -19).Draw(LineKind.Wire, -11, -15, -30, -17);
            s.Put("Tent", -14, 6, 90).Put("Antenna", -11.5f, 12.5f, 0).Put("FlagPole", -7.2f, 4.6f, 0).Put("Searchlight", 6.9f, .2f, 180).Put("Barrel", -8.4f, .6f).Put("Barrel", -9.1f, .9f).Put("Pallet", -9.6f, -2.6f, 20).Put("Jerrycan", -8.2f, 1.9f, 40);
            s.Put("Truck", 9.2f, 11, 180).Put("NestTower", 16.5f, 4, 180).Post("Nisanci", 16.5f, 4.2f, 180, lift: 6.02f);
            s.Post("Nobetci", -5.2f, -2.8f, 180).Post("Nobetci", 5.1f, .6f, 180).Work("Sohbet", -9.8f, 5.2f, 40).Work("Gozetim", -9.1f, 6.1f, 220);
            s.Post("Komutan", -9.6f, 8.6f, 90, route: new[]{-7.2f, 17f, 5.6f, 18f}).Post("Devriye", 6, 7, 0, route: new[]{6, 28f, -6, 28f, -6, 14f});
            return s;
        }
        public static Scene Front()
        {
            var s = new Scene("Siper hattı", "Zikzaklı siper, geri bağlantı, sığınak çatısı, mazgal, dikenli tel, top çukurları, dürbünlü gözcü.");
            s.Draw(LineKind.Trench, -46, -4, -32, 3, -16, -3, 0, 3, 16, -3, 32, 4, 46, -2).Draw(LineKind.Trench, 0, 3, 3, -12, -4, -26);
            s.Draw(LineKind.Wire, -48, 17, -20, 20, 6, 18).Draw(LineKind.Wire, 13, 18, 48, 20).Draw(LineKind.Wire, -36, 25, -4, 27, 30, 26);
            foreach (var c in new[]{(-29f, 13f, 3.2f), (-9f, 23f, 4.2f), (9f, 13f, 2.8f), (25f, 22f, 4.6f), (38f, 12f, 3f), (-40f, 32f, 5f), (12f, 34f, 4f)})
            { s.Shape(Form.Crater, c.Item1, c.Item2, c.Item3, c.Item3, c.Item3*.42f, .5f, (int)(c.Item1*3)); s.Put("CraterRim", c.Item1, c.Item2, c.Item1*17, 0, true, c.Item3/2.7f); }
            s.Put("NestTrench", -32, 5.1f, 8).Put("NestTrench", 32, 6.1f, 5).Put("Dugout", -8.1f, 0, 339).Put("Dugout", 24.1f, .6f, 336);
            s.Put("Hedgehog", -14, 31, 30).Put("Hedgehog", -7, 33, 75).Put("Hedgehog", 1, 32, 10).Put("Hedgehog", 20, 32, 50).Put("SignMine", 8.5f, 21.5f, 0).Put("SignMine", -24, 24, 10);
            s.Put("MapTable", -9.5f, -20, 20).Put("Ammo", 6.5f, -19, 80).Put("Ammo", -9, -25.5f, 15).Put("CamoNet", -9.5f, -20, 20).Put("Antenna", 9, -24, 0).Put("Barrel", 8.6f, -18.5f);
            s.Post("Nobetci", -32, 3.0f, 0).Post("Nobetci", -16, -3.0f, 10).Post("Nobetci", 16, -3.0f, 350).Post("Nobetci", 32, 4.0f, 0, heavy: true).Work("Durbun", 0, 3.0f, 0).Post("Nisanci", 40.5f, 1.3f, 0);
            s.Work("Gozetim", -8.3f, -21.5f, 350).Work("Sohbet", -11.3f, -20.6f, 90).Post("Komutan", -6.6f, -17, 200).Post("Devriye", 12, -12, 270, route: new[]{-20, -12f, -34, -8f});
            return s;
        }
        public static Scene Battery()
        {
            var s = new Scene("Topçu ve havan mevzisi", "İki havan çukuru, ağ altında çekili top, cephanelik, harita masası, telsiz direği.");
            s.Put("MortarPit", -9, 4, 0).Put("MortarPit", -1, 6.5f, 8).Put("Howitzer", 10.5f, 3, 0).Put("CamoNet", 10.5f, 2, 0).Put("Ammo", 15.4f, .5f, 90).Put("Ammo", 15.4f, -2.2f, 90).Put("Ammo", -5, -.8f, 10).Put("AmmoBox", -3.2f, 1.5f, 40).Put("AmmoBox", 7.0f, -2.4f, 70);
            s.Put("MapTable", 1.2f, -8, 0).Put("Tent", -8.5f, -11, 0).Put("Antenna", 5.5f, -11.5f, 0).Put("Truck", 14, -12.5f, 90).Put("Barrel", 8.5f, -9.6f).Put("Barrel", 9.2f, -9.2f).Put("Jerrycan", 8.3f, -8.6f, 30).Put("Pallet", -13.5f, -3, 15);
            s.Draw(LineKind.Sandbags, -18, 9, -14, 13, -4, 15, 6, 14, 15, 11, 19, 6).Draw(LineKind.Dirt, true, 30, -18, 14, -17, -4, -18, -30, -24);
            s.Work("Gozetim", -9.7f, .9f, 10).Work("Sohbet", 2.5f, -8.9f, 320).Work("Gozetim", .1f, -9.2f, 30).Work("Isaret", 5.3f, 4.6f, 0).Work("Durbun", 2.5f, 12.2f, 15).Post("Nobetci", -16, 3, 290).Post("Nobetci", 18, 1, 80);
            s.Post("Komutan", -1.5f, -5, 20, route: new[]{6.2f, -4f, 3.5f, 1f}).Post("Devriye", -15, -14, 0, route: new[]{-20, 2f, -16.5f, 15f, 14, 15.5f});
            return s;
        }
        public static Scene Ambush()
        {
            var s = new Scene("Nişancı pususu", "Alçak tepede gizlenmiş iki nişancı ve gözcüsü. Kendi gizlenme yerin olarak da kullanılabilir.");
            s.Shape(Form.Hill, 0, 0, 44, 36, 13, .35f, 4);
            s.Put("NestHide", 0, 6, 0, tilt: true).Post("Nisanci", 0, 5.9f, 0, prone: true).Put("NestNet", -13, 4, 340, tilt: true).Work("Durbun", -12.8f, 3.2f, 340).Put("NestMat", 11, 6, 20, tilt: true).Post("Nisanci", 10.9f, 5.7f, 20, prone: true);
            s.Put("Rock3", 14.5f, 9, 40, -.3f, true).Put("Rock8", -17, 8, 130, -.3f, true).Put("Rock12", 4.5f, 10.5f, 80, -.25f, true).Put("AmmoBox", 2.4f, 3.4f, 50).Put("Jerrycan", -10.2f, .5f, 20);
            s.Grow("Calilik", 0, -2, 30, 22, .8f, 3).Grow("Karisik", 4, -24, 30, 14, .8f, 5).Post("Nobetci", 2.5f, -9, 190);
            return s;
        }
        public static Scene Village()
        {
            var s = new Scene("Köy devriyesi", "Parke yolun iki yanında içine girilebilen evler, lambalar, bahçeler ve devriye.");
            s.Draw(LineKind.Town, true, -48, 0, -20, 0, 10, 0, 48, 0);
            s.Put("House", -31, 10.5f, 0).Put("Market", -16, 10.5f, 0).Put("Farm", 2, 11, 0).Put("Flats", 20, 10.5f, 0).Put("Barn", 36, 12, 0);
            s.Put("House", -24, -10.5f, 180).Put("Chapel", -6, -11, 180).Put("Station", 12, -10.5f, 180).Put("House", 28, -10.5f, 180);
            foreach (float x in new[]{-38f, -8f, 11f, 29f}) s.Put("Lamp", x, 4.1f, 180);
            foreach (float x in new[]{-15f, 3f, 20.5f}) s.Put("Lamp", x, -4.1f, 0);
            s.Put("Bench", -3.5f, 5.6f, 180).Put("Bench", 20, -6.0f, 0).Put("Mail", -26.5f, 5.0f, 180).Put("Bin", 15, 5.2f).Put("Bin", -18, -5.2f).Put("Cart", 8.2f, 9, 25).Put("Barrel", 30.2f, 9.5f).Put("Barrel", 30.9f, 9.0f).Put("Pallet", 43.5f, 6, 10).Put("Wreck", -42, 7.5f, 75);
            s.Draw(LineKind.Fence, -37, 16, -37, 24, -25, 24, -25, 16).Draw(LineKind.Fence, -4, 16, -4, 27, 9, 27, 9, 16).Draw(LineKind.StoneWall, 22, -16, 22, -25, 35, -25, 35, -16).Draw(LineKind.PowerLine, -46, -6.2f, 46, -6.2f);
            s.Put("Campfire", -33, 20, 0).Burn(-33, 20, .05f, .7f, .2f).Put("Bench", -33, 22.3f, 180).Work("Oturma", -33.5f, 22.2f, 180).Work("Sohbet", -30.7f, 19.4f, 280);
            s.Post("Devriye", -40, 1.2f, 90, route: new[]{-10, 1.2f, 24, 1.2f, 42, -1.2f}).Post("Devriye", 34, -2.2f, 270, route: new[]{-12.7f, -2.2f, -12.7f, -17f, -12.7f, -2.2f}).Work("Sohbet", 4.3f, 5.7f, 120).Work("Gozetim", 5.4f, 5.0f, 300);
            s.Post("Nobetci", -10.5f, 5.3f, 180).Post("Nobetci", 17.3f, -5.6f, 0).Post("Komutan", -1, -5.6f, 20, route: new[]{7, -5.6f});
            s.Grow("Yaprakli", -44, 28, 16, 12, .7f, 2).Grow("Yaprakli", 40, -30, 18, 12, .7f, 6);
            return s;
        }
        public static Scene Ruins()
        {
            var s = new Scene("Savaş alanı", "Yıkık duvarlar, yanan araçlar, top çukurları, tank engelleri ve enkaz içinde nişancı yuvası.");
            foreach (var c in new[]{(-20f, 9f, 4f), (-3f, -7f, 3f), (8f, 15f, 5f), (23f, -4f, 3.4f), (-29f, -12f, 3.6f), (16f, 27f, 4.2f)})
            { s.Shape(Form.Crater, c.Item1, c.Item2, c.Item3, c.Item3, c.Item3*.42f, .5f, (int)(c.Item1*3)); s.Put("CraterRim", c.Item1, c.Item2, c.Item1*17, 0, true, c.Item3/2.7f); }
            s.Put("RuinA", -12, 20, 0).Put("RuinB", 1, 23, 90).Put("RuinC", -23, 21, 20).Put("RuinA", 24, 12, 250).Put("Rubble", -17, 1, 40).Put("Rubble", 14, 6, 120).Put("Ruin", -30, 3, 20);
            s.Put("Tank", -6, 3, 320, tilt: true).Burn(-6, 3, 1.6f, 1.9f, 1).Put("TruckBurnt", 15, -12, 70, tilt: true).Burn(15, -12, 1.2f, 1.3f, .9f).Put("Debris", 11, -8, 30).Put("Debris", -9, -2, 200);
            s.Put("NestRubble", 1, -19, 0).Post("Nisanci", .4f, -18.6f, 0, lift: 1.12f).Work("Durbun", -14.5f, -19, 10);
            foreach (float x in new[]{-24f, -19f, -14f, 6.5f, 11.5f, 16.5f}) s.Put("Teeth", x, 33, 0);
            s.Put("Hedgehog", -9, 32, 20).Put("Hedgehog", -5, 33.5f, 65).Put("Hedgehog", -1, 32.5f, 40).Draw(LineKind.Wire, -28, 38, -4, 39, 24, 37);
            s.Put("Grave", 24, -19, 180).Put("Grave", 25.6f, -19, 180).Put("Grave", 27.2f, -19, 180).Put("NestRoof", 6, -17, 0).Put("SignMine", -8, 28.5f, 5);
            s.Put("Nest", -18, -12, 0).Put("MachineGun", -18, -11.5f, 0).Post("Nobetci", -18, -13, 0, heavy: true).Post("Nobetci", 6.2f, -18.2f, 0).Post("Devriye", 20, -17, 270, route: new[]{8, -23f, -10, -22f, -23, -17f}).Post("Komutan", -3, -23, 30, route: new[]{6, -21f});
            return s;
        }
        /// A whole world with everything in it, 800 m, as an example to take apart.
        public static Scene World()
        {
            var s = new Scene("Örnek Dünya", "Kaza yapan konvoyu kurtarmaya çalışan birlik dağılmadan önce bölgeyi temizle.") { playable = true };
            s.Shape(Form.Mountain, -215, 300, 150, 120, 112, .75f, 5, 20).Shape(Form.Mountain, 30, 345, 165, 110, 95, .65f, 9).Shape(Form.Mountain, 280, 290, 125, 130, 82, .7f, 12, -15);
            s.Shape(Form.Ridge, 345, 60, 60, 190, 48, .6f, 8, -8).Shape(Form.Hill, -165, -190, 75, 62, 30, .45f, 3).Shape(Form.Hill, -330, 120, 60, 80, 24, .4f, 6).Shape(Form.Plateau, 270, -260, 85, 70, 24, .6f, 14).Shape(Form.Plain, 20, -125, 60, 80, 0, 0, 1);
            s.Draw(LineKind.Asphalt, -398, -16, -270, -4, -150, -10, -60, -10, 40, -10, 130, -6, 230, -10, 320, -24, 398, -60);
            s.Draw(LineKind.Town, 20, -10, 20, -60, 20, -120, 20, -190, 24, -235).Draw(LineKind.Narrow, 24, -235, -30, -290, -120, -300, -230, -270, -300, -180, -270, -4);
            s.Draw(LineKind.Dirt, 78, -8, 66, 70, 30, 130, -30, 152, -110, 150, -190, 110, -230, 40, -240, -6).Draw(LineKind.Path, -120, -300, -130, -262, -160, -225, -168, -196).Draw(LineKind.Path, 275, -16, 270, -90, 268, -170, 258, -228);
            s.Draw(LineKind.River, 185, 398, 165, 250, 172, 130, 130, 50, 142, -60, 110, -190, 130, -398).Draw(LineKind.Rail, -398, -345, -150, -352, 100, -350, 398, -338).Draw(LineKind.PowerLine, -390, 6, -270, 14, -150, 9, -80, 9);
            s.Add(Crash(), -60, -10, 90, false).Add(Checkpoint(), 245, -11.5f, 90, false).Add(Village(), 20, -130, 90, false).Add(Battery(), 20, 168, 0, false).Add(Front(), -95, 205, 0).Add(Ruins(), -235, -70, 60);
            s.Put("NestTower", 255, -250, 300).Post("Nisanci", 255, -250, 300, lift: 6.02f).Put("NestHide", -165, -182, 28, tilt: true);
            s.Grow("Karisik", -195, -235, 45, 28, .9f, 2).Grow("Karisik", -110, -130, 34, 30, .9f, 3).Grow("Yaprakli", -60, -230, 46, 36, 1, 4).Grow("IgneYaprakli", -310, 190, 50, 50, .9f, 5).Grow("IgneYaprakli", 90, 260, 50, 45, 1, 6)
                .Grow("Karisik", 205, 90, 28, 46, .9f, 7).Grow("IgneYaprakli", 290, 130, 36, 60, .8f, 8).Grow("Yaprakli", 180, -250, 34, 60, .9f, 9).Grow("Kayalik", -230, 190, 50, 34, .8f, 10).Grow("Calilik", -50, 60, 50, 30, .6f, 11).Grow("Karisik", -350, -110, 34, 60, .9f, 12);
            s.Park(4, -168, -194, 100).Park(0, -132, -304.5f, 285).Park(1, 6.5f, -226, 0).Park(2, -288, -22, 90).Park(3, 262, -222, 180); s.pumps.Add(new Vector3(-140, -306, 105));
            s.start = new Vector3(-165, -184, 29); s.exit = new Vector3(-262, -205, 6);
            return s;
        }
    }
}
