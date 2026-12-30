using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class KuzgunSetup
{
    const string Root = "Assets/_Game/Characters/";
    const string Prefabs = Root + "Prefabs/Resources/" + KuzgunVisual.Library;

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path);
        if (!asset) throw new InvalidOperationException("Eksik varlık " + path);
        return asset;
    }

    static Material[] Materials(string atlas) => KuzgunVisual.Biomes.Select(
        k => Load<Material>("Materials/" + atlas + "_" + k + ".mat")).ToArray();

    const string LegacyMenu = "Tools/Sniper Game/Use Legacy Enemies";
    // A/B checks in this Editor session only. No changes to player saves.
    [InitializeOnLoadMethod]
    static void RestoreChoice() => KuzgunVisual.UseLegacy = SessionState.GetBool(LegacyMenu, false);

    [MenuItem(LegacyMenu)]
    static void ToggleLegacy()
    {
        KuzgunVisual.UseLegacy = !KuzgunVisual.UseLegacy;
        SessionState.SetBool(LegacyMenu, KuzgunVisual.UseLegacy);
    }

    [MenuItem(LegacyMenu,true)]
    static bool LegacyCheck()
    {
        Menu.SetChecked(LegacyMenu, KuzgunVisual.UseLegacy);
        return true;
    }

    [MenuItem("Tools/Sniper Game/Setup Enemy Characters")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Önce Play Mode'dan çıkın.");
        string folder = Root.TrimEnd('/');
        foreach (var child in new[] {"Prefabs","Resources","Kuzgun","Built"})
        {
            if (!AssetDatabase.IsValidFolder(folder + "/" + child))
                AssetDatabase.CreateFolder(folder, child);
            folder += "/" + child;
        }
        var takes = AssetDatabase.LoadAllAssetsAtPath(Root + "Animations/Kuzgun.fbx")
            .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(KuzgunMixer.Key);
        var clips = KuzgunMixer.Required.Select(key => takes.TryGetValue(key, out var clip) ? clip : null).ToArray();
        if (!KuzgunMixer.Complete(clips))
            throw new InvalidOperationException("Kuzgun.fbx klipleri doğrulanamadı. Generic içe aktarmayı kontrol edin.");
        CheckSelection();
        foreach (string role in KuzgunVisual.Roles) Build(role, clips);
        AssetDatabase.SaveAssets();
        Debug.Log("Kuzgun kuruldu. Play Mode içinde eski ve yeni askerlerin isabet ve ragdoll testlerini yapın.");
    }

    static void CheckSelection()
    {
        var spawn = new SoldierSpawn();
        for (int climate=0;climate<KuzgunVisual.Biomes.Length;climate++)
            for (int i=0;i<96;i++)
            {
                spawn.position = new Vector3(i * .71f, 4, i * -3.14f);
                spawn.sniper = (i & 1) != 0;
                spawn.isVip = i % 6 == 0;
                string selected = KuzgunVisual.Select(spawn, climate, i % 5 == 0);
                if (selected.EndsWith("Sniper") != spawn.sniper || !KuzgunVisual.Roles.Contains(selected))
                    throw new InvalidOperationException("Rol seçiminde hata " + selected);
            }
    }

    static void Build(string role, AnimationClip[] clips)
    {
        var root = new GameObject(role);
        try
        {
            bool sniper = role.EndsWith("Sniper");
            var data = root.AddComponent<KuzgunVisual>();
            data.outfit = role;
            var body = Object.Instantiate(Load<GameObject>("Enemies/" + role + ".fbx"), root.transform, false);
            body.name = "Model";
            var bones = body.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name);
            Transform B(string n) => bones[n];
            var forward = Vector3.ProjectOnPlane(B("Toe.L").position - B("Foot.L").position, Vector3.up);
            float span = B("Head_end").position.y - B("Foot.L").position.y;
            if (forward.sqrMagnitude < 1e-8f || span <= 0) throw new InvalidOperationException("FBX eksen hatası " + role);
            body.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(forward)) * body.transform.rotation;
            body.transform.localScale *= 1.705f / span * (role == "Commander" ? 1.028f : 1f);
            body.transform.position += Vector3.up * (.09f - B("Foot.L").position.y);
            data.head = B("Head");
            data.animator = body.GetComponent<Animator>();
            if (!data.animator) data.animator = body.AddComponent<Animator>();
            data.animator.applyRootMotion = false;
            data.clips = clips;
            // Generic clips keep the independent Grip and all auxiliary tracks.
            foreach (var clip in clips)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                foreach (var joint in new[]{"Hips","Grip","Head","Fist.L","Foot.R"})
                    if (!bindings.Any(c => c.type == typeof(Transform) && body.transform.Find(c.path) == B(joint)))
                        throw new InvalidOperationException($"Eksik animasyon yolu {clip.name} / {joint}. preserveHierarchy ayarlarını kontrol edin.");
            }
            data.humanoid = Human(body, role);
            data.cloth = Materials("Cloth");
            data.kit = Materials("Kit");
            if (sniper) data.scrim = Materials("Scrim");

            // The whole carbine is bound to Grip. Keep its rest transform when reparenting
            // so Ragdoll.DropWeapon can detach the mesh without retaining skin weights.
            data.weapon = new GameObject("Rifle").transform;
            data.weapon.position = B("Grip").position + Vector3.forward * .13f;
            data.weapon.SetParent(B("Grip"), true);
            data.muzzle = new GameObject("Muzzle").transform;
            data.muzzle.SetParent(data.weapon, false);
            data.muzzle.localPosition = new Vector3(0,.01f,sniper ? .63f : .44f);
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.name.Contains("_Carbine_"))
                {
                    var bounds = skin.localBounds;
                    bounds.Expand(1.6f / Mathf.Max(.0001f,(skin.rootBone ? skin.rootBone : skin.transform).lossyScale.x));
                    skin.localBounds = bounds;
                    continue;
                }
                var mesh = skin.sharedMesh;
                var go = skin.gameObject;
                Object.DestroyImmediate(skin);
                go.transform.SetParent(data.weapon,true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>();
            }

            if (sniper)
            {
                var trims = Load<GameObject>("Uniforms/Seasonal.fbx").GetComponentsInChildren<SkinnedMeshRenderer>();
                data.trim = KuzgunVisual.Biomes.Select(k =>
                {
                    var src = trims.Single(s => s.name == k);
                    var dst = new GameObject("Trim_" + k + "_D0").AddComponent<SkinnedMeshRenderer>();
                    dst.transform.SetParent(src.transform.parent.parent ?
                        B(src.transform.parent.name) : body.transform, false);
                    dst.transform.localPosition = src.transform.localPosition;
                    dst.transform.localRotation = src.transform.localRotation;
                    dst.transform.localScale = src.transform.localScale;
                    dst.sharedMesh = src.sharedMesh;
                    dst.bones = src.bones.Select(t => B(t.name)).ToArray();
                    dst.rootBone = src.rootBone ? B(src.rootBone.name) : B("Hips");
                    dst.localBounds = src.localBounds;
                    return dst;
                }).ToArray();
            }
            data.Dress(0);
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            data.levels = root.AddComponent<LODGroup>();
            data.levels.SetLODs(KuzgunVisual.Heights.Select((h,i) =>
                new LOD(h, renderers.Where(r => r.name.EndsWith("_D" + i)).ToArray())).ToArray());
            data.levels.localReferencePoint = new Vector3(0,.91f,0);
            data.levels.size = 1.82f;
            if (root.GetComponentInChildren<Collider>(true) || Enumerable.Range(0,8).Any(i => !data.Ready(role,i)))
                throw new InvalidOperationException("Donanım veya LOD hatası " + role);
            Validate(root);
            if (!PrefabUtility.SaveAsPrefabAsset(root, Prefabs + role + ".prefab"))
                throw new InvalidOperationException("Prefab kaydedilemedi " + role);
        }
        finally { Object.DestroyImmediate(root); }
    }

    static void Validate(GameObject template)
    {
        var test = Object.Instantiate(template);
        try
        {
            var view = test.GetComponent<KuzgunVisual>();
            for (int i = 0; i < KuzgunVisual.Biomes.Length; i++)
            {
                view.Dress(i);
                if (view.outfit.EndsWith("Sniper") && view.trim.Count(t => t.gameObject.activeSelf) != 1)
                    throw new InvalidOperationException("Kamuflaj parçası hatası " + view.outfit);
            }
            // Sample a duplicate and check actual imported units, movement and path bindings.
            float Height(string key)
            {
                var clip = view.clips[Array.IndexOf(KuzgunMixer.Required,key)];
                clip.SampleAnimation(view.animator.gameObject, clip.length * .4f);
                return view.head.position.y - test.transform.position.y;
            }
            float upright = Height("RifleIdle"), low = Height("CrouchIdle"), prone = Height("SniperProne");
            if (!(upright > 1.3f && upright < 1.8f && low < upright-.16f && prone < .92f))
                throw new InvalidOperationException($"Klip örneği bozuk {view.outfit} ({upright}, {low}, {prone})");
            Height("RifleIdle");
            var rag = Ragdoll.Build(test, view.transform, view.animator, view.weapon);
            if (!rag || !rag.IsBuilt || rag.HeadBone != view.head || !view.head.CompareTag("Head") ||
                test.GetComponentsInChildren<Collider>(true).Length != 11 ||
                test.GetComponentsInChildren<CharacterJoint>(true).Length != 10 ||
                view.weapon.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Ragdoll bağlantı hatası " + view.outfit);
        }
        finally { Object.DestroyImmediate(test); }
    }

    // Optional retargeting asset. Run the builder on a temporary hierarchy so it
    // cannot modify the generic bind pose used by the Playables graph.
    static Avatar Human(GameObject model, string role)
    {
        var copy = Object.Instantiate(model);
        copy.name = model.name;
        try
        {
            var map = new Dictionary<string,string> {
                {"Hips","Hips"}, {"Spine","Abdomen"}, {"Chest","Torso"}, {"Neck","Neck"}, {"Head","Head"}
            };
            foreach (var side in new[]{"Left","Right"})
            {
                string suffix = side == "Left" ? ".L" : ".R";
                foreach (var key in new[]{"Shoulder","UpperArm","LowerArm","UpperLeg","LowerLeg","Foot"})
                    map[side + key] = key + suffix;
                map[side + "Hand"] = "Fist" + suffix;
                map[side + "Toes"] = "Toe" + suffix;
                foreach (var finger in new[]{"Index","Thumb","Middle","Ring","Little"})
                {
                    int i = 1;
                    foreach (var link in new[]{"Proximal","Intermediate","Distal"})
                        map[side + finger + link] = finger + (i++) + suffix;
                }
            }
            var desc = new HumanDescription {
                human = map.Select(p => new HumanBone {
                    humanName = HumanTrait.BoneName[(int)Enum.Parse(typeof(HumanBodyBones),p.Key)],
                    boneName = p.Value, limit = new HumanLimit {useDefaultValues = true}
                }).ToArray(),
                skeleton = copy.GetComponentsInChildren<Transform>().Where(t => !t.GetComponent<Renderer>())
                    .Select(t => new SkeletonBone {
                        name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
                    }).ToArray(),
                upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f,
                armStretch = .05f, legStretch = .05f
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(copy,desc);
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                if (avatar) Object.DestroyImmediate(avatar);
                Debug.LogWarning(role + " için Humanoid oluşturulamadı. Generic rig korunuyor.");
                return null;
            }
            avatar.name = role + "_Human";
            string path = Root + "Prefabs/" + avatar.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(avatar,path);
                return avatar;
            }
            EditorUtility.CopySerialized(avatar,existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(avatar);
            return existing;
        }
        finally { Object.DestroyImmediate(copy); }
    }
}
