using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Yeni silahların hazır modeli (Resources/Arsenal/Built). Prefabı Tools > Arsenal > Kurulum üretir; kökün ekseni
/// öteki silah modelleriyle aynıdır (z ileri, namlu y = 0,027). Eller, sürgü, alev ve kovan SniperGunNew'in ortak
/// sisteminden gelir; burada yalnızca modelin kendi parçaları (şarjör, tetik, mermi göstergesi) oynar.
/// </summary>
public sealed class ArsenalRig : MonoBehaviour
{
    public Transform eye, exit, display;
    public Transform magazine, bolt, trigger;
    public AudioClip fire, quiet, equip;

    Vector3 magazineHome;
    Quaternion triggerHome;
    TextMeshPro digits;
    int shownAmmo = -1;

    public static ArsenalRig Load(ArmoryItem item, Transform parent)
    {
        if (item == null || string.IsNullOrEmpty(item.model)) return null;
        var asset = Resources.Load<GameObject>("Arsenal/Built/" + item.model);
        if (!asset)
        {
            Debug.LogError($"{item.name} modeli eksik: Tools > Arsenal > Kurulum menüsünü çalıştırın.");
            return null;
        }
        var rig = Instantiate(asset, parent, false).GetComponent<ArsenalRig>();
        rig.magazineHome = rig.magazine.localPosition;
        rig.triggerHome = rig.trigger.localRotation;
        if (item.legendary) rig.BuildCounter();
        return rig;
    }

    /// <summary>Parçanın sınırları (kök uzayında, metre).</summary>
    public Bounds PartBounds(Transform part)
    {
        Bounds local = part.GetComponent<MeshFilter>().sharedMesh.bounds, result = default;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
            corner = transform.InverseTransformPoint(part.TransformPoint(corner));
            if (i == 0) result = new Bounds(corner, Vector3.zero);
            else result.Encapsulate(corner);
        }
        return result;
    }

    /// <summary>Her karede: şarjör sol elle birlikte iner ve geri takılır, gösterge kalan mermiyi yazar.</summary>
    public void Tick(float magazineAway, int ammo)
    {
        Vector3 offset = transform.TransformVector(new Vector3(-0.07f, -0.24f, -0.12f) * magazineAway);
        magazine.localPosition = magazineHome + magazine.parent.InverseTransformVector(offset);
        if (digits && ammo != shownAmmo)
        {
            shownAmmo = ammo;
            digits.text = ammo.ToString("D2");
            digits.color = ammo <= 1 ? new Color(1f, 0.22f, 0.08f) : new Color(1f, 0.76f, 0.29f);
        }
    }

    public void PullTrigger()
    {
        StopAllCoroutines();
        if (isActiveAndEnabled) StartCoroutine(Pull());
    }

    IEnumerator Pull()
    {
        for (float t = 0f; t < 0.16f; t += Time.deltaTime)
        {
            trigger.localRotation = Quaternion.AngleAxis(14f * Mathf.Sin(t / 0.16f * Mathf.PI), trigger.parent.InverseTransformDirection(transform.right)) * triggerHome;
            yield return null;
        }
        trigger.localRotation = triggerHome;
    }

    void BuildCounter()
    {
        digits = new GameObject("Counter").AddComponent<TextMeshPro>();
        digits.transform.SetParent(transform, false);
        digits.transform.localPosition = display.localPosition + Vector3.back * 0.0007f;
        digits.rectTransform.sizeDelta = new Vector2(40f, 22f);
        digits.transform.localScale = Vector3.one * 0.001f;
        digits.enableAutoSizing = true;
        digits.fontSizeMin = 55f;
        digits.fontSizeMax = 192f;
        digits.alignment = TextAlignmentOptions.Center;
        digits.color = new Color(1f, 0.76f, 0.29f);
        digits.text = "--";
    }
}
