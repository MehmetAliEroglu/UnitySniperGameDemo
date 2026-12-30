using System.Linq;
using UnityEngine;

/// <summary>
/// Asker kurar: önce Kuzgun karakterleri (Assets/_Game/Characters), yoksa eski FBX, o da yoksa primitif asker.
/// Primitif: gövde, bacaklar (yürürken sallanır), kollar, kask, tüfek.
/// Kafa ayrı bir collider'dır ve "Head" etiketlidir (kafadan vuruş 2x hasar).
/// Gerçek bir karakter modelin olduğunda sadece "Visual" kısmını değiştirmen yeterli.
/// </summary>
public static class SoldierFactory
{
    public static SoldierBrain Create(SoldierSpawn spawn, SoldierStyle style, Transform parent, float sightRange, bool preview, bool armored = false)
    {
        if (!KuzgunVisual.UseLegacy)
        {
            int climate = KuzgunVisual.Climate(parent);
            string outfit = KuzgunVisual.Select(spawn, climate, armored);
            var prefab = Resources.Load<GameObject>(KuzgunVisual.Library + outfit);
            if (prefab && prefab.TryGetComponent<KuzgunVisual>(out var template) && template.Ready(outfit, climate))
            {
                var soldier = CreateKuzgun(template, spawn, style, parent, sightRange, preview, climate);
                if (soldier) return soldier;
            }
        }

        // Önce hazır karakter modelini dene (CC0 Quaternius), yoksa primitif asker kur
        string character = spawn.isVip
            ? (string.IsNullOrEmpty(style.vipCharacter) ? "Suit_Male" : style.vipCharacter)
            : (string.IsNullOrEmpty(style.character) ? "Soldier_Male" : style.character);
        SoldierBrain modelSoldier = CreateFromModel("Characters/" + character, spawn, style, parent, sightRange, preview);
        if (modelSoldier) return modelSoldier;

        var root = new GameObject(spawn.isVip ? "Soldier_VIP" : "Soldier");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.yaw, 0f));

        // Gövde collider'ı omuza kadar (kafa ayrı)
        var body = root.AddComponent<CapsuleCollider>();
        body.center = new Vector3(0f, 0.78f, 0f);
        body.height = 1.56f;
        body.radius = 0.3f;

        var health = root.AddComponent<EnemyHealth>();
        health.maxHealth = 100f;
        health.destroyDelay = 300f;

        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);

        Color uniform = spawn.isVip ? style.vipCoat : style.uniform;
        Color pants = uniform * 0.85f;
        Color boots = new Color(0.12f, 0.1f, 0.08f);
        Color gun = new Color(0.1f, 0.1f, 0.11f);

        // Bacaklar (kalçadan dönen pivotlar)
        Transform legL = Pivot("LegL", visual, new Vector3(-0.12f, 0.88f, 0f));
        Transform legR = Pivot("LegR", visual, new Vector3(0.12f, 0.88f, 0f));
        foreach (Transform leg in new[] { legL, legR })
        {
            Part(PrimitiveType.Capsule, leg, new Vector3(0f, -0.42f, 0f), new Vector3(0.19f, 0.44f, 0.2f), pants);
            Part(PrimitiveType.Cube, leg, new Vector3(0f, -0.84f, 0.05f), new Vector3(0.17f, 0.1f, 0.3f), boots);
        }

        // Gövde, yelek, kemer
        Part(PrimitiveType.Capsule, visual, new Vector3(0f, 1.2f, 0f), new Vector3(0.46f, 0.36f, 0.3f), uniform);
        if (!spawn.isVip)
        {
            Part(PrimitiveType.Cube, visual, new Vector3(0f, 1.22f, 0f), new Vector3(0.48f, 0.42f, 0.34f), style.vest);
            Part(PrimitiveType.Cube, visual, new Vector3(0f, 1.18f, -0.22f), new Vector3(0.36f, 0.4f, 0.16f), style.vest * 0.85f); // sırt çantası
        }
        Part(PrimitiveType.Cube, visual, new Vector3(0f, 0.92f, 0f), new Vector3(0.44f, 0.08f, 0.3f), boots);

        // Kollar tüfeği tutar
        Part(PrimitiveType.Capsule, visual, new Vector3(0.24f, 1.22f, 0.14f), new Vector3(0.12f, 0.26f, 0.12f), uniform, Quaternion.Euler(-65f, 0f, 0f));
        Part(PrimitiveType.Capsule, visual, new Vector3(-0.17f, 1.24f, 0.26f), new Vector3(0.12f, 0.28f, 0.12f), uniform, Quaternion.Euler(-80f, 25f, 0f));

        // Tüfek
        Transform rifle = new GameObject("Rifle").transform;
        rifle.SetParent(visual, false);
        rifle.localPosition = new Vector3(0.06f, 1.2f, 0.42f);
        BuildRifle(rifle, spawn, gun);
        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(rifle, false);
        muzzle.localPosition = new Vector3(0f, 0.02f, 0.46f);

        // Kafa (ayrı collider, "Head" etiketi)
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.tag = "Head";
        head.transform.SetParent(visual, false);
        head.transform.localPosition = new Vector3(0f, 1.66f, 0f);
        head.transform.localScale = new Vector3(0.24f, 0.27f, 0.25f);
        head.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(style.skin, 0.2f);

        if (spawn.isVip)
        {
            // Bere + omuz apoletleri: dürbünden kolayca ayırt edilsin
            var hat = Part(PrimitiveType.Cylinder, visual, new Vector3(0.03f, 1.79f, 0f), new Vector3(0.27f, 0.035f, 0.27f), style.vipHat);
            hat.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Part(PrimitiveType.Cube, visual, new Vector3(0.22f, 1.38f, 0f), new Vector3(0.12f, 0.03f, 0.16f), new Color(0.85f, 0.7f, 0.2f));
            Part(PrimitiveType.Cube, visual, new Vector3(-0.22f, 1.38f, 0f), new Vector3(0.12f, 0.03f, 0.16f), new Color(0.85f, 0.7f, 0.2f));
        }
        else
        {
            Part(PrimitiveType.Sphere, visual, new Vector3(0f, 1.73f, -0.01f), new Vector3(0.29f, 0.2f, 0.31f), style.helmet);
            if (style.headlamp)
                Part(PrimitiveType.Cube, visual, new Vector3(0f, 1.74f, 0.15f), new Vector3(0.06f, 0.04f, 0.03f), Color.white, Quaternion.identity,
                    new Color(2.5f, 2.4f, 2f));
        }

        if (style.headlamp)
        {
            // Gece: kafa lambası etrafı hafifçe aydınlatır (askeri karanlıkta da görebilesin)
            var lamp = new GameObject("Headlamp").AddComponent<Light>();
            lamp.transform.SetParent(visual, false);
            lamp.transform.localPosition = new Vector3(0f, 1.75f, 0.3f);
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 1.6f;
            lamp.color = new Color(1f, 0.95f, 0.85f);
        }

        var brain = root.AddComponent<SoldierBrain>();
        brain.Setup(spawn, visual, legL, legR, muzzle, head.transform, sightRange, preview);
        return brain;
    }

    // =====================================================================
    static readonly string[] EnemyRifles = { "AssaultRifle_2", "AssaultRifle_5", "AssaultRifle2_2", "SubmachineGun_5" };
    static readonly float[] EnemyRifleLengths = { 0.92f, 0.92f, 0.88f, 0.74f };

    /// <summary>Askerin tüfeği: nişancılarda dürbünlü, diğerlerinde AK / M4 / hafif makineli karışık.</summary>
    static void BuildRifle(Transform rifle, SoldierSpawn spawn, Color gun)
    {
        int pick = Mathf.Abs(Mathf.RoundToInt(spawn.position.x * 7f + spawn.position.z * 13f)) % EnemyRifles.Length;
        string name = spawn.sniper ? "SniperRifle_1" : EnemyRifles[pick];
        Transform model = GunModels.Create(name, spawn.sniper ? 1.15f : EnemyRifleLengths[pick], rifle.gameObject.layer);
        if (model)
        {
            model.SetParent(rifle, false);
            model.localPosition = new Vector3(0f, 0.02f, spawn.sniper ? 0.62f : 0.46f);
            return;
        }
        // Model yoksa basit tüfek
        Part(PrimitiveType.Cube, rifle, Vector3.zero, new Vector3(0.06f, 0.09f, 0.85f), gun);
        Part(PrimitiveType.Cube, rifle, new Vector3(0f, -0.1f, 0.05f), new Vector3(0.05f, 0.14f, 0.08f), gun);
        Part(PrimitiveType.Cube, rifle, new Vector3(0f, -0.04f, -0.36f), new Vector3(0.07f, 0.13f, 0.22f), new Color(0.3f, 0.22f, 0.14f));
    }

    static SoldierBrain CreateFromModel(string path, SoldierSpawn spawn, SoldierStyle style, Transform parent, float sightRange, bool preview)
    {
        GameObject prefab = ModelLibrary.Load(path);
        if (!prefab) return null;

        var root = new GameObject(spawn.isVip ? "Soldier_VIP" : "Soldier");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.yaw, 0f));

        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        GameObject model = Object.Instantiate(prefab, visual);
        model.name = prefab.name;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // Animasyon klipleri (FBX'in alt varlıkları)
        AnimationClip[] all = Resources.LoadAll<AnimationClip>("Models/" + path);
        AnimationClip Find(string n) => all.FirstOrDefault(c => c.name == n || c.name.EndsWith("|" + n));
        AnimationClip idle = Find("Idle"), walk = Find("Walk"), shoot = Find("Shoot_OneHanded");
        AnimationClip hit = Find("RecieveHit"), sit = Find("SitDown");

        // Animator, SampleAnimation'dan ÖNCE eklenmeli: derlenmiş oyunda (exe) bu klipler Animator'sız örneklenemiyor,
        // asker T-pozunda kalıp yönü ve silahı yanlış oturuyordu (editörde fark edilmez)
        Animator animator = model.GetComponent<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;

        // Boyu 1.8 m'ye getir ve ayakları köke oturt
        if (idle) idle.SampleAnimation(model, 0f);
        Bounds b = ModelLibrary.LocalBounds(model);
        if (b.size.y < 0.0001f)
        {
            Object.Destroy(root);
            return null;
        }
        float scale = (spawn.isVip ? 1.85f : 1.8f) / b.size.y;
        Vector3 anchor = new Vector3(b.center.x, b.min.y, b.center.z) * scale;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = -anchor;

        Transform fist = FindDeep(model.transform, "Fist.R");
        Transform shoulder = FindDeep(model.transform, "UpperArm.R") ?? FindDeep(model.transform, "Shoulder.R");
        Transform headBone = FindDeep(model.transform, "Head");

        // Modelin ön yönünü bul: ateş pozunda kol ileri uzanır. En yakın 90°'ye yuvarlayıp köke hizala.
        if (shoot && fist && shoulder)
        {
            Vector3 fistBefore = fist.position;
            shoot.SampleAnimation(model, shoot.length * 0.5f);
            Vector3 arm = fist.position - shoulder.position;
            arm.y = 0f;
            // Örnekleme pozu gerçekten değiştirdiyse yön düzelt (değiştirmediyse T-pozdaki yana açık kol yanıltır)
            bool sampled = (fist.position - fistBefore).sqrMagnitude > 0.05f * 0.05f;
            if (sampled && arm.sqrMagnitude > 1e-6f)
            {
                Vector3 local = visual.InverseTransformDirection(arm.normalized);
                float snapped = Mathf.Round(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 90f) * 90f;
                model.transform.localRotation = Quaternion.Euler(0f, -snapped, 0f);
                model.transform.localPosition = -(model.transform.localRotation * anchor);
            }
        }

        var health = root.AddComponent<EnemyHealth>();
        health.maxHealth = 100f;
        health.destroyDelay = 300f;  // cesetler görev boyunca yerde kalır (devriyeler bulabilir)

        // Tüfek: ateş pozunda sağ elde, karakterin baktığı yöne doğru
        Color gun = new Color(0.1f, 0.1f, 0.11f);
        Transform rifle = new GameObject("Rifle").transform;
        rifle.SetParent(root.transform, false);
        BuildRifle(rifle, spawn, gun);
        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(rifle, false);
        muzzle.localPosition = new Vector3(0f, 0.02f, 0.46f);
        if (fist)
        {
            rifle.SetPositionAndRotation(fist.position + root.transform.forward * 0.1f, Quaternion.LookRotation(root.transform.forward, Vector3.up));
            rifle.SetParent(fist, true);
        }
        else rifle.localPosition = new Vector3(0.06f, 1.2f, 0.42f);

        if (idle) idle.SampleAnimation(model, 0f);

        Transform headParent = headBone ? headBone : visual;
        Vector3 headCenter = headBone ? headBone.position + Vector3.up * 0.12f : root.transform.position + Vector3.up * 1.66f;

        // Ragdoll: kemiklerden fizik parçaları. Canlıyken aynı zamanda isabet kutularıdır (kafa = "Head").
        Ragdoll ragdoll = Ragdoll.Build(root, model.transform, animator, rifle);
        if (!ragdoll)
        {
            // Ragdoll kurulamadıysa: tek gövde kapsülü + kafa küresi (basit devrilme)
            var body = root.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.78f, 0f);
            body.height = 1.56f;
            body.radius = 0.3f;

            var headBox = new GameObject("HeadHitbox");
            headBox.tag = "Head";
            headBox.transform.SetParent(headParent, false);
            headBox.transform.position = headCenter;
            var headSphere = headBox.AddComponent<SphereCollider>();
            headSphere.radius = 0.15f / Mathf.Max(0.0001f, headParent.lossyScale.x);
            if (headBone && Ragdoll.TryFitBoneVolume(model.transform, headBone, out Vector3 hc, out float hr))
            {
                headBox.transform.localPosition = hc;   // kemik uzayındaki gerçek kafa merkezi
                headSphere.radius = hr;
            }
        }

        // Göz noktası (görüş hattı ve "?" "!" işaretleri buradan)
        Transform eye = new GameObject("Eye").transform;
        eye.SetParent(headParent, false);
        eye.position = headCenter;

        // Görünüm: üniforma rengi, subay beresi, gece kafa lambası
        if (!spawn.isVip)
        {
            ModelLibrary.Tint(model, style.uniform * 1.15f, "Main");
            ModelLibrary.Tint(model, style.vest * 1.2f, "DarkGreen");
            ModelLibrary.Tint(model, style.helmet * 1.15f, "Helmet");
        }
        else
        {
            GameObject hat = Part(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.26f, 0.035f, 0.26f), style.vipHat);
            hat.transform.SetPositionAndRotation(headCenter + Vector3.up * 0.13f, Quaternion.Euler(0f, 0f, -12f));
            hat.transform.SetParent(headParent, true);
        }

        if (style.headlamp)
        {
            GameObject lampMesh = Part(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.06f, 0.04f, 0.03f), Color.white, null, new Color(2.5f, 2.4f, 2f));
            lampMesh.transform.position = headCenter + Vector3.up * 0.1f + root.transform.forward * 0.15f;
            lampMesh.transform.SetParent(headParent, true);
            var lamp = new GameObject("Headlamp").AddComponent<Light>();
            lamp.transform.position = headCenter + root.transform.forward * 0.4f;
            lamp.transform.SetParent(headParent, true);
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 1.6f;
            lamp.color = new Color(1f, 0.95f, 0.85f);
        }

        var brain = root.AddComponent<SoldierBrain>();
        brain.Setup(spawn, visual, null, null, muzzle, eye, sightRange, preview);

        if (SoldierAnimator.TryCreate(root, animator, idle, walk, shoot, hit, sit, out SoldierAnimator anim))
            brain.SetAnimator(anim);

        return brain;
    }

    static SoldierBrain CreateKuzgun(KuzgunVisual prefab, SoldierSpawn spawn, SoldierStyle style,
                                      Transform parent, float sightRange, bool preview, int climate)
    {
        var root = new GameObject(spawn.isVip ? "Soldier_VIP" : "Soldier");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.yaw, 0f));
        var look = Object.Instantiate(prefab, root.transform, false);
        look.name = "Visual";
        look.Dress(climate);
        var health = root.AddComponent<EnemyHealth>();
        health.maxHealth = 100f;
        health.destroyDelay = 300f;
        if (!Ragdoll.Build(root, look.transform, look.animator, look.weapon))
        {
            root.SetActive(false);
            Object.Destroy(root);
            return null;
        }
        var eye = Pivot("Eye", look.head, Vector3.zero);
        eye.position = look.head.position + Vector3.up * .12f;
        if (style.headlamp)
        {
            var lamp = Pivot("Headlamp", look.head, Vector3.zero).gameObject.AddComponent<Light>();
            lamp.transform.position = eye.position + root.transform.forward * .4f;
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 1.6f;
            lamp.color = new Color(1f, .95f, .85f);
        }
        var brain = root.AddComponent<SoldierBrain>();
        brain.Setup(spawn, look.transform, null, null, look.muzzle, eye, sightRange, preview);
        brain.SetAnimator(SoldierAnimator.CreateKuzgun(brain, look));
        return brain;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = FindDeep(t.GetChild(i), name);
            if (r) return r;
        }
        return null;
    }

    static Transform Pivot(string name, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color,
                           Quaternion? rotation = null, Color? emission = null)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = rotation ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(color, 0.15f, 0f, emission);
        return go;
    }
}
