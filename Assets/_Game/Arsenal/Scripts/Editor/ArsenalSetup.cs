using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Yeni silahların prefablarını FBX, materyal ve seslerden kurar. Yedi model de aynı tasarım eksenini kullanır:
/// sürgü kolu hepsinde aynı yerdedir, model ona göre yerleştirilir. Birinci şahısta yalnızca en ayrıntılı kademe gerekir.
/// </summary>
public static class ArsenalSetup
{
    const string Dir = "Assets/_Game/Arsenal/";
    const string Out = Dir + "Prefabs/Resources/Arsenal/Built/";
    static readonly Vector3 BoltCenter = new Vector3(0f, 0.034f, -0.2105f);

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            if (Models().Any(i => !AssetDatabase.LoadAssetAtPath<GameObject>(Out + i.model + ".prefab"))) Install();
        };
    }

    static ArmoryItem[] Models() => Armory.InCategory(ArmoryCategory.Weapon).Where(i => !string.IsNullOrEmpty(i.model)).ToArray();

    static T Read<T>(string relative) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(Dir + relative);
        if (!asset) throw new InvalidOperationException("Eksik varlık: " + relative);
        return asset;
    }

    [MenuItem("Tools/Arsenal/Kurulum")]
    public static void Install()
    {
        System.IO.Directory.CreateDirectory(Out);
        AssetDatabase.Refresh();
        ArmoryItem[] items = Models();
        foreach (ArmoryItem item in items) Build(item);
        AssetDatabase.SaveAssets();
        Debug.Log($"Arsenal kuruldu: {items.Length} silah.");
    }

    static void Build(ArmoryItem item)
    {
        string k = item.model;
        var root = new GameObject(k);
        try
        {
            Transform fbx = Object.Instantiate(Read<GameObject>("Models/" + k + ".fbx"), root.transform).transform;
            foreach (LODGroup g in fbx.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(g);
            foreach (MeshRenderer r in fbx.GetComponentsInChildren<MeshRenderer>(true))
                if (r && !r.name.EndsWith("_LOD0")) Object.DestroyImmediate(r.gameObject);
            MeshRenderer[] parts = fbx.GetComponentsInChildren<MeshRenderer>(true);
            if (parts.Length != 14) throw new InvalidOperationException($"{k}: parça sayısı {parts.Length}");
            MeshRenderer Part(string id) => parts.Single(r => r.name == id + "_LOD0");

            Vector3 forward = Axis(Part("FrontAssembly").bounds.center - Part("Buttpad").bounds.center);
            Vector3 up = Axis(Part("Elevation").bounds.center - Part("Trigger").bounds.center);
            fbx.rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, up)) * fbx.rotation;
            fbx.position += BoltCenter - Part("Bolt").bounds.center;

            Bounds front = Part("FrontAssembly").bounds;
            if (front.max.z < 0.4f || front.max.z > 0.9f) throw new InvalidOperationException($"{k}: ölçek hatalı, namlu {front.max.z:F2} m");

            var rig = root.AddComponent<ArsenalRig>();
            rig.exit = Mark(root, "Exit", new Vector3(0f, 0.027f, front.max.z));
            rig.eye = Mark(root, "Eye", new Vector3(0f, 0.118f, -0.300f));
            rig.display = Mark(root, "Display", new Vector3(-0.050f, 0.053f, -0.292f));
            rig.magazine = Part("Magazine").transform;
            rig.bolt = Part("Bolt").transform;
            rig.trigger = Part("Trigger").transform;

            var mat = Read<Material>("Materials/" + k + ".mat");
            foreach (MeshRenderer r in parts) r.sharedMaterial = mat;

            // Karakulak paketinde ses yok: aynı sınıftaki VIPER'ınkini kullanır
            string sounds = "Audio/" + (k == "Karakulak" ? "Viper" : k) + "/";
            rig.fire = Read<AudioClip>(sounds + "Fire.wav");
            rig.quiet = Read<AudioClip>(sounds + "Quiet.wav");
            rig.equip = Read<AudioClip>(sounds + "Equip.wav");

            PrefabUtility.SaveAsPrefabAsset(root, Out + k + ".prefab", out bool ok);
            if (!ok) throw new InvalidOperationException(k + ": prefab kaydedilemedi");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Transform Mark(GameObject root, string name, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(root.transform, false);
        t.localPosition = position;
        return t;
    }

    /// <summary>En yakın ana eksen: modeller eksenlere dik kurulu, parça merkezleri ise yalnızca yaklaşık yön verir.</summary>
    static Vector3 Axis(Vector3 v)
    {
        var a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        if (a.x > a.y && a.x > a.z) return Vector3.right * Mathf.Sign(v.x);
        return a.y > a.z ? Vector3.up * Mathf.Sign(v.y) : Vector3.forward * Mathf.Sign(v.z);
    }
}
