using System.Linq;
using UnityEngine;

// Shared data only. Role and damage decisions stay in SoldierBrain.
public sealed class KuzgunVisual : MonoBehaviour
{
    public static bool UseLegacy;
    public static readonly string[] Roles = { "Rifleman", "Sniper", "Elite", "Heavy", "Scout", "Commander", "Operations", "EliteSniper", "MasterSniper" };
    public static readonly string[] Biomes = { "Woodland", "Desert", "Arctic", "Urban", "Night", "Autumn", "Mountain", "Canyon" };
    public const string Library = "Kuzgun/Built/";
    public string outfit;
    public Animator animator;
    public Transform head, weapon, muzzle;
    public AnimationClip[] clips;
    public LODGroup levels;
    public Material[] cloth, kit, scrim;
    public SkinnedMeshRenderer[] trim;
    public Avatar humanoid;
    public static int Climate(Transform parent)
    {
        string id = LevelSession.Current.theme.ToString();
        for (Transform p = parent; p; p = p.parent)
            if (p.name.StartsWith("World_") || p.name.StartsWith("MenuPreview_"))
            {
                id = p.name.Substring(p.name.IndexOf('_') + 1);
                break;
            }
        switch (id)
        {
            case "Desert": return 1;
            case "Snow": case "Arctic": return 2;
            case "Harbor": case "Urban": return 3;
            case "NightBase": case "Night": return 4;
            case "SilentValley": case "Autumn": case "Frontier": case "Survival": return 5;
            case "Range": case "Mountain": return 6;
            case "Canyon": return 7;
            default: return 0;
        }
    }

    public static string Select(SoldierSpawn spawn, int climate, bool armored)
    {
        // Stable across menu and mission without consuming the game's random stream.
        int seed = unchecked(Mathf.RoundToInt(spawn.position.x * 10) * 397 ^
                             Mathf.RoundToInt(spawn.position.z * 10) * 31) & int.MaxValue;
        if (spawn.sniper)
            return climate == 4 || seed % 11 == 0 ? "MasterSniper" :
                   climate == 3 || seed % 4 == 1 ? "EliteSniper" : "Sniper";
        if (spawn.isVip) return "Commander";
        if (armored) return "Heavy";
        if (climate == 4 && seed % 3 != 0) return "Operations";
        return seed % 7 == 1 ? "Elite" : seed % 5 == 2 ? "Scout" : "Rifleman";
    }

    public bool Ready(string expected, int i)
    {
        if (outfit != expected || !animator || !head || !muzzle || !weapon || !levels || levels.lodCount != 4 ||
            !KuzgunMixer.Complete(clips) || !Valid(cloth,i) || !Valid(kit,i)) return false;
        if (expected.EndsWith("Sniper") && (!Valid(scrim,i) || trim == null || trim.Length <= i || !trim[i])) return false;
        foreach (var level in levels.GetLODs())
        {
            if (level.renderers.Length < 3) return false;
            foreach (var r in level.renderers)
                if (!r || (r is SkinnedMeshRenderer skin && !skin.sharedMesh)) return false;
        }
        return true;
    }

    static bool Valid(Material[] materials,int i) => materials != null && materials.Length > i && materials[i] && materials[i].mainTexture;

    public void Dress(int i)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.sharedMaterial = r.name.Contains("_Cloth_") ? cloth[i] :
                               r.name.Contains("_Scrim_") ? scrim[i] : kit[i];
        if (trim != null)
            for (int n=0;n<trim.Length;n++) if (trim[n]) trim[n].gameObject.SetActive(n == i);
    }

    public void ReleaseWeapon()
    {
        // Detached props cannot remain registered in the body's LODGroup.
        var modes = levels.GetLODs();
        var prop = new LOD[modes.Length];
        for (int i = 0; i < modes.Length; i++)
        {
            var all = modes[i].renderers;
            prop[i] = new LOD(Heights[i],all.Where(r => r.transform.IsChildOf(weapon)).ToArray());
            modes[i].renderers = all.Where(r => !r.transform.IsChildOf(weapon)).ToArray();
        }
        levels.SetLODs(modes);
        var group = weapon.gameObject.AddComponent<LODGroup>();
        group.SetLODs(prop);
        group.localReferencePoint = Vector3.zero;
        group.size = 1;
    }

    int forced = -1;
    void LateUpdate()
    {
        var cam = Camera.main;
        int target = -1;
        if (cam && !cam.orthographic && cam.fieldOfView < 32f)
        {
            Vector3 v = cam.WorldToViewportPoint(transform.TransformPoint(levels.localReferencePoint));
            if (v.z > .01f && v.x >= -.1f && v.x <= 1.1f && v.y >= -.1f && v.y <= 1.1f)
            {
                float height = levels.size / (2 * v.z * Mathf.Tan(.5f * Mathf.Deg2Rad * cam.fieldOfView));
                if (height >= (forced == 0 ? .037f : .045f)) target = 0;
                else if (height >= (forced == 1 ? .014f : .018f)) target = 1;
            }
        }
        if (target != forced) levels.ForceLOD(forced = target);
    }

    void OnDisable()
    {
        if (forced >= 0 && levels) levels.ForceLOD(-1);
        forced = -1;
    }

    // LODGroup uses projected height, evaluated separately for every rendering camera.
    // Set a fixed physical height so the rifle or an extended pose cannot bias the LOD.
    public static readonly float[] Heights = { .155f, .064f, .024f, 0f };
}
